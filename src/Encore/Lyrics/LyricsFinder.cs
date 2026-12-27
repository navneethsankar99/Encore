using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Encore.Lyrics;

/// <summary>One answer from lrclib.net.</summary>
public sealed record LrclibTrack(double? Duration, string? SyncedLyrics, bool HasWordSync = false, string? Lyricsfile = null);

/// <summary>Finds timed lyrics for a song on lrclib.net.</summary>
public sealed partial class LyricsFinder(HttpClient http)
{
    private const string Api = "https://lrclib.net/api/";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [GeneratedRegex(@"\s*[\(\[][^\)\]]*(official|video|audio|lyric|feat|ft\.|remaster|visuali[sz]er)[^\)\]]*[\)\]]", RegexOptions.IgnoreCase)]
    private static partial Regex TitleExtras();

    [GeneratedRegex(@"\s+- Topic$|VEVO$", RegexOptions.IgnoreCase)]
    private static partial Regex ChannelSuffix();

    public static HttpClient CreateHttpClient()
    {
        var client = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All })
        {
            Timeout = TimeSpan.FromSeconds(60),      // searches can be large and the service slow
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Encore/1.0");
        return client;
    }

    /// <summary>
    /// Yields the best lyrics known so far. Lyrics converted to English letters may come first,
    /// followed by a version someone typed in English letters.
    /// </summary>
    /// <exception cref="HttpRequestException">Nothing was found and at least one request failed.</exception>
    public async IAsyncEnumerable<IReadOnlyList<LyricLine>> FindAsync(
        string title, string artist, double duration, [EnumeratorCancellation] CancellationToken cancel = default)
    {
        bool failed = false, found = false;
        foreach (var url in SearchUrls(title, artist, duration))
        {
            IReadOnlyList<LrclibTrack> tracks;
            try
            {
                tracks = await FetchAsync(url, cancel);
            }
            catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException && !cancel.IsCancellationRequested)
            {
                failed = true;
                continue;
            }

            if (Select(tracks, duration) is not { } best) continue;
            var typed = EnglishLetters.IsEnglish(best.SyncedLyrics!);
            if (typed || !found)
            {
                found = true;
                yield return Parse(best);
            }
            if (typed) yield break;
        }
        if (failed && !found) throw new HttpRequestException("lrclib.net could not be reached");
    }

    /// <summary>Searches to try, best first.</summary>
    public static IEnumerable<string> SearchUrls(string title, string artist, double duration)
    {
        var song = TitleExtras().Replace(title, "").Trim();
        if (song.Length == 0) song = title;
        var singer = Regex.Split(ChannelSuffix().Replace(artist, ""), @",|&|\u2022")[0].Trim();

        if (singer.Length > 0)
        {
            var query = $"track_name={Escape(song)}&artist_name={Escape(singer)}";
            // Exact match first: one small answer, where a search can be 500 KB.
            if (duration > 0) yield return $"{Api}get?{query}&duration={Math.Round(duration)}";
            yield return $"{Api}search?{query}";
            // "Song | Album | Label" titles
            if (song.IndexOf('|') is > 0 and var bar)
                yield return $"{Api}search?track_name={Escape(song[..bar].Trim())}&artist_name={Escape(singer)}";
        }
        // Music videos are often titled "Artist - Song" by an unrelated channel.
        if (Regex.IsMatch(song, @"\s-\s")) yield return $"{Api}search?q={Escape(Regex.Replace(song, @"\s-\s", " "))}";
        else if (singer.Length == 0) yield return $"{Api}search?q={Escape(song)}";
    }

    /// <summary>
    /// Picks the version that fits the recording. A different length means a different recording, whose
    /// timing would be wrong. Within that, English letters come first, then word-by-word timing.
    /// </summary>
    public static LrclibTrack? Select(IEnumerable<LrclibTrack> tracks, double duration)
    {
        double Gap(LrclibTrack t) => duration > 0 ? Math.Abs((t.Duration ?? double.MaxValue) - duration) : 0;
        return tracks
            .Where(t => !string.IsNullOrEmpty(t.SyncedLyrics) && Gap(t) <= 10)
            .OrderByDescending(t => Gap(t) <= 2 && EnglishLetters.IsEnglish(t.SyncedLyrics!))
            .ThenByDescending(t => Gap(t) <= 2 && t.HasWordSync)
            .ThenBy(Gap)
            .FirstOrDefault();
    }

    private async Task<IReadOnlyList<LrclibTrack>> FetchAsync(string url, CancellationToken cancel)
    {
        using var response = await http.GetAsync(url, cancel);
        if (response.StatusCode == HttpStatusCode.NotFound) return [];      // the exact lookup has no such song
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
        return json.RootElement.ValueKind == JsonValueKind.Array
            ? json.RootElement.Deserialize<LrclibTrack[]>(Json)!
            : [json.RootElement.Deserialize<LrclibTrack>(Json)!];
    }

    private static IReadOnlyList<LyricLine> Parse(LrclibTrack track)
    {
        var lines = track is { HasWordSync: true, Lyricsfile: { } file } ? LyricsParser.FromLyricsFile(file) : [];
        if (lines.Count == 0) lines = LyricsParser.FromLrc(track.SyncedLyrics!);
        return [.. lines.Select(InEnglishLetters)];
    }

    private static LyricLine InEnglishLetters(LyricLine line)
    {
        if (line.Words.Count == 0) return line with { Text = EnglishLetters.Convert(line.Text) };
        LyricWord[] words = [.. line.Words.Select(w => w with { Text = EnglishLetters.Convert(w.Text) })];
        return line with { Text = string.Concat(words.Select(w => w.Text)).Trim(), Words = words };
    }

    private static string Escape(string value) => Uri.EscapeDataString(value);
}
