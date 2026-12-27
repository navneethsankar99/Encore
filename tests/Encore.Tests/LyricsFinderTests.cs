using System.Net;
using System.Net.Http;
using Encore.Lyrics;

namespace Encore.Tests;

public class LyricsFinderTests
{
    private const string Hindi = "[00:01.00]इश्क़", Typed = "[00:01.00]Ishq";

    [Fact]
    public void Tries_the_exact_song_first_then_shorter_titles()
    {
        string[] urls = [.. LyricsFinder.SearchUrls("Song | Show", "X, Y", 293.6)];

        Assert.Equal(3, urls.Length);
        Assert.EndsWith("get?track_name=Song%20%7C%20Show&artist_name=X&duration=294", urls[0]);
        Assert.Contains("search?track_name=Song&", urls[2]);
    }

    [Fact]
    public void Cleans_up_music_video_titles()
    {
        string[] urls = [.. LyricsFinder.SearchUrls("Coldplay - Yellow (Official Video)", "ColdplayVEVO", 0)];

        Assert.EndsWith("track_name=Coldplay%20-%20Yellow&artist_name=Coldplay", urls[0]);
        Assert.EndsWith("search?q=Coldplay%20Yellow", urls[1]);
    }

    [Fact]
    public void Picks_the_closest_length_and_rejects_other_recordings()
    {
        LrclibTrack[] tracks = [new(200, "far"), new(101, "near"), new(100, null), new(null, "unknown")];

        Assert.Equal("near", LyricsFinder.Select(tracks, 100)?.SyncedLyrics);
        Assert.Null(LyricsFinder.Select(tracks, 400));
        Assert.Equal("far", LyricsFinder.Select(tracks, 0)?.SyncedLyrics);
    }

    [Fact]
    public void Prefers_english_letters_then_word_timing_for_the_same_recording()
    {
        Assert.Equal(Typed, LyricsFinder.Select([new(100, Hindi, HasWordSync: true), new(101, Typed)], 100)?.SyncedLyrics);
        Assert.Equal(Hindi, LyricsFinder.Select([new(100, Hindi), new(105, Typed)], 100)?.SyncedLyrics);
        Assert.True(LyricsFinder.Select([new(100, Typed), new(101, Typed, HasWordSync: true)], 100)?.HasWordSync);
    }

    [Fact]
    public async Task Shows_converted_lyrics_until_a_typed_version_turns_up()
    {
        var finder = Finder(url => url.Contains("/get?")
            ? Json($$"""{"duration":100,"syncedLyrics":"{{Hindi}}"}""")
            : Json($$"""[{"duration":100,"syncedLyrics":"{{Typed}}"}]"""));

        var found = await Collect(finder);

        Assert.Equal(["ishq", "Ishq"], found.Select(lines => lines[0].Text));
    }

    [Fact]
    public async Task An_unknown_song_finds_nothing() =>
        Assert.Empty(await Collect(Finder(url => url.Contains("/get?") ? new(HttpStatusCode.NotFound) : Json("[]"))));

    [Fact]
    public async Task A_failing_service_is_reported() =>
        await Assert.ThrowsAsync<HttpRequestException>(() => Collect(Finder(_ => new(HttpStatusCode.InternalServerError))));

    private static async Task<List<IReadOnlyList<LyricLine>>> Collect(LyricsFinder finder)
    {
        var found = new List<IReadOnlyList<LyricLine>>();
        await foreach (var lines in finder.FindAsync("Song", "Singer", 100)) found.Add(lines);
        return found;
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static LyricsFinder Finder(Func<string, HttpResponseMessage> answer) => new(new HttpClient(new FakeService(answer)));

    private sealed class FakeService(Func<string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(answer(request.RequestUri!.AbsoluteUri));
    }
}
