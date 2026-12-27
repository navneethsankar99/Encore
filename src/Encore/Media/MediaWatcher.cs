using System.Diagnostics;
using System.IO;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Encore.Media;

/// <summary>What is playing at one moment. <see cref="Duration"/> is 0 when the player does not report it.</summary>
/// <param name="UpdatedAt">Changes when the song is paused, resumed or skipped through.</param>
public sealed record NowPlaying(
    string Title, string Artist, double Duration, double Position, bool IsPlaying, DateTimeOffset UpdatedAt, IRandomAccessStreamReference? Cover);

/// <summary>Reads and controls whatever is playing, through Windows' own media controls.</summary>
public sealed class MediaWatcher
{
    private readonly GlobalSystemMediaTransportControlsSessionManager _manager;
    private readonly Stopwatch _clock = new();      // song position when the player reports none
    private Session? _session;
    private string? _lastPlayer, _clockSong;

    private MediaWatcher(GlobalSystemMediaTransportControlsSessionManager manager) => _manager = manager;

    public static async Task<MediaWatcher> CreateAsync() =>
        new(await GlobalSystemMediaTransportControlsSessionManager.RequestAsync());

    /// <summary>The current song, or null when no player has one.</summary>
    public async Task<NowPlaying?> ReadAsync()
    {
        var sessions = _manager.GetSessions();
        _session = sessions.FirstOrDefault(s => StatusOf(s) == Status.Playing);
        var isPlaying = _session is not null;
        if (isPlaying) _lastPlayer = _session!.SourceAppUserModelId;
        // Stay with the player that was just paused rather than jumping to another one.
        else _session = sessions.Where(s => StatusOf(s) == Status.Paused).OrderByDescending(s => s.SourceAppUserModelId == _lastPlayer).FirstOrDefault();
        if (_session is not { } session) return null;

        var song = await session.TryGetMediaPropertiesAsync();
        if (string.IsNullOrEmpty(song?.Title)) return null;
        var time = session.GetTimelineProperties();
        var duration = time.EndTime.TotalSeconds;
        return new NowPlaying(song.Title, song.Artist ?? "", duration,
            duration > 0 ? ReportedPosition(time, isPlaying) : EstimatedPosition(song.Title, isPlaying),
            isPlaying, time.LastUpdatedTime, song.Thumbnail);
    }

    public Task TogglePlayAsync() => _session?.TryTogglePlayPauseAsync().AsTask() ?? Task.CompletedTask;
    public Task PreviousAsync() => _session?.TrySkipPreviousAsync().AsTask() ?? Task.CompletedTask;
    public Task NextAsync() => _session?.TrySkipNextAsync().AsTask() ?? Task.CompletedTask;

    public static async Task<byte[]> ReadCoverAsync(IRandomAccessStreamReference cover)
    {
        using var stream = (await cover.OpenReadAsync()).AsStreamForRead();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        return copy.ToArray();
    }

    private static Status? StatusOf(Session session) => session.GetPlaybackInfo()?.PlaybackStatus;

    /// <summary>Players only report now and then, so the time since the last report is added.</summary>
    private static double ReportedPosition(GlobalSystemMediaTransportControlsSessionTimelineProperties time, bool isPlaying) =>
        time.Position.TotalSeconds + (isPlaying ? (DateTimeOffset.Now - time.LastUpdatedTime).TotalSeconds : 0);

    /// <summary>Known limit: assumes the song started when it was first seen.</summary>
    private double EstimatedPosition(string title, bool isPlaying)
    {
        if (_clockSong != title) { _clockSong = title; _clock.Reset(); }
        if (isPlaying) _clock.Start(); else _clock.Stop();
        return _clock.Elapsed.TotalSeconds;
    }
}
