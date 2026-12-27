using System.Net.Http;
using System.Windows;
using System.Windows.Threading;
using Encore.Lyrics;
using Encore.Media;
using Encore.Views;

namespace Encore;

/// <summary>
/// Keeps everything in step: reads what is playing, finds its lyrics and cover, and tells the windows what to show.
/// Runs entirely on the UI thread.
/// </summary>
public sealed class Conductor : IDisposable
{
    private static readonly TimeSpan CoverWait = TimeSpan.FromSeconds(12), MessageTime = TimeSpan.FromSeconds(5), WelcomeTime = TimeSpan.FromSeconds(8);

    private readonly Settings _settings;
    private readonly MediaWatcher _media;
    private readonly HttpClient _http = LyricsFinder.CreateHttpClient();
    private readonly LyricsFinder _finder;
    private readonly SoundMeter _sound = new();
    private readonly BeatLevel[] _beats = [new(), new(), new()];
    private readonly DispatcherTimer _beatTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly CancellationTokenSource _stop = new();
    private readonly DateTime _started = DateTime.UtcNow;

    private readonly IslandWindow _island = new();
    private readonly LyricsBarWindow _bar = new();
    private readonly RecordWindow _record = new();
    private readonly EdgeGlow _glow = new();
    private readonly PlayerWindow _player;
    private readonly ISongView[] _views;
    private readonly TrayIcon _tray;

    private CancellationTokenSource _search = new();
    private IReadOnlyList<LyricLine> _lines = [];
    private string? _song, _message;
    private string _title = "";
    private DateTime _songSeen, _messageShown, _nextCoverCheck;
    private DateTimeOffset _updatedAt;
    private int _coverSize, _shownIndex;
    private bool? _wasPlaying;
    private bool _redraw = true;

    /// <summary>Timing correction in seconds, set from the tray menu. Positive shows lyrics earlier.</summary>
    private double _offset;

    private Conductor(Settings settings, MediaWatcher media)
    {
        _settings = settings;
        _media = media;
        _finder = new LyricsFinder(_http);
        _player = new PlayerWindow(settings);
        _views = [_island, _bar, _record, _glow, _player];

        _island.Controls.Pressed += OnControl;
        _island.OpenRequested += _player.Open;
        _player.Controls.Pressed += OnControl;
        _player.RedrawNeeded += () => _redraw = true;
        _tray = new TrayIcon(settings, _player.Open, change => _offset = change is { } seconds ? _offset + seconds : 0);
        _beatTimer.Tick += (_, _) => ShowBeat();
    }

    public static async Task<Conductor> CreateAsync(Settings settings) => new(settings, await MediaWatcher.CreateAsync());

    public async void Start()
    {
        _beatTimer.Start();
        while (!_stop.IsCancellationRequested)
        {
            // A player can vanish while it is being read, when its tab closes. The next round recovers.
            try { await UpdateAsync(); }
            catch (Exception e) { Log.Error(e); }
            await Task.Delay(100);
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _search.Cancel();
        _beatTimer.Stop();
        _sound.Close();
        _tray.Dispose();
        _http.Dispose();
    }

    private async Task UpdateAsync()
    {
        var now = await _media.ReadAsync();
        if (_stop.IsCancellationRequested) return;

        var isWelcome = now is null && DateTime.UtcNow - _started < WelcomeTime;
        if (isWelcome) _island.ShowSong("Encore - waiting for a song", "");
        var isDesktop = !_player.IsVisible;
        _island.SetShown(isDesktop && _settings.Island && (now is not null || isWelcome));
        _record.SetShown(isDesktop && _settings.CornerRecord && now is not null);
        _bar.SetShown(isDesktop && _settings.LyricsBar && now is { IsPlaying: true } && (_lines.Count > 0 || !IsMessageOld));
        _glow.SetShown(_settings.EdgeGlow);
        if (now is null) { SetPlaying(false); return; }

        SetPlaying(now.IsPlaying);
        // The length is part of the key because it can arrive a moment after the title.
        var song = $"{now.Title}|{now.Artist}|{Math.Round(now.Duration)}";
        if (song != _song) { _song = song; StartSong(now); }
        await UpdateCoverAsync(now);
        if (now.Duration > 0) foreach (var view in _views) view.ShowProgress(now.Position / now.Duration);
        ShowLyrics(now);
    }

    private bool IsMessageOld => _message is not null && DateTime.UtcNow - _messageShown > MessageTime;

    private void SetPlaying(bool isPlaying)
    {
        if (_wasPlaying == isPlaying) return;
        _wasPlaying = isPlaying;
        if (!isPlaying) _sound.Close();
        foreach (var view in _views) view.ShowPlaying(isPlaying);
        _redraw = true;
    }

    private void StartSong(NowPlaying now)
    {
        _title = EnglishLetters.Convert(now.Title);
        foreach (var view in _views) view.ShowSong(_title, EnglishLetters.Convert(now.Artist));
        _lines = [];
        _message = null;
        _redraw = true;
        _songSeen = _nextCoverCheck = DateTime.UtcNow;
        _search.Cancel();       // a slow download for the last song must not hold up this one
        _search = new CancellationTokenSource();
        _ = FindLyricsAsync(now, _search.Token);
    }

    private async Task FindLyricsAsync(NowPlaying now, CancellationToken cancel)
    {
        try
        {
            await foreach (var lines in _finder.FindAsync(now.Title, now.Artist, now.Duration, cancel))
            {
                if (cancel.IsCancellationRequested) return;
                _lines = lines;
                _redraw = true;
            }
            if (_lines.Count == 0) ShowMessage("No timed lyrics found");
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
        catch (Exception e)
        {
            Log.Error(e);
            if (!cancel.IsCancellationRequested) ShowMessage("Could not reach the lyrics service");
        }
    }

    private void ShowMessage(string message)
    {
        _message = message;
        _messageShown = DateTime.UtcNow;
        _redraw = true;
    }

    /// <summary>The cover can arrive seconds after the title, so this keeps looking for a while.</summary>
    private async Task UpdateCoverAsync(NowPlaying now)
    {
        if (now.Cover is null || DateTime.UtcNow < _nextCoverCheck || DateTime.UtcNow - _songSeen > CoverWait) return;
        _nextCoverCheck = DateTime.UtcNow.AddSeconds(1);
        var bytes = await MediaWatcher.ReadCoverAsync(now.Cover);
        if (bytes.Length == 0 || bytes.Length == _coverSize) return;
        var cover = CoverArt.Load(bytes);
        _coverSize = bytes.Length;
        foreach (var view in _views) view.ShowCover(cover);
        _redraw = true;
    }

    private void ShowLyrics(NowPlaying now)
    {
        if (_lines.Count == 0)
        {
            if (!_redraw) return;
            _redraw = false;
            _bar.ShowMessage(_title, _message ?? "");
            _player.ShowMessage(_message ?? "Looking for lyrics...");
            return;
        }

        var position = now.Position + _offset;
        var index = LineTiming.IndexAt(_lines, position);
        if (!_redraw && index == _shownIndex && now.UpdatedAt == _updatedAt) return;
        _redraw = false;
        _shownIndex = index;
        _updatedAt = now.UpdatedAt;
        var moment = new LyricMoment(_lines, index, position, now.IsPlaying, _title);
        _bar.ShowLine(moment);
        _player.ShowLine(moment);
    }

    private void ShowBeat()
    {
        var bands = _wasPlaying == true ? _sound.Read() : new double[3];
        double[] levels = [_beats[0].Update(bands[0]), _beats[1].Update(bands[1]), _beats[2].Update(bands[2])];
        foreach (var view in _views) view.ShowBeat(levels);
    }

    private async void OnControl(MediaControl control)
    {
        try
        {
            switch (control)
            {
                case MediaControl.Play: await _media.TogglePlayAsync(); break;
                case MediaControl.Previous: await _media.PreviousAsync(); break;
                case MediaControl.Next: await _media.NextAsync(); break;
                case MediaControl.FullScreen: _player.Toggle(); break;
                case MediaControl.Look: _player.StepLook(1); break;
            }
        }
        catch (Exception e) { Log.Error(e); }
    }
}
