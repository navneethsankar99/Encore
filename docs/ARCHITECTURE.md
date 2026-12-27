# How Encore works

Encore is a C# / WPF app. Windows Forms is used only for the icon near the clock.

```
Windows media controls ──> MediaWatcher ──┐
lrclib.net ──────────────> LyricsFinder ──┼──> Conductor ──> windows (ISongView)
PC sound output ─────────> SoundMeter ────┘
```

`Conductor` is the centre. Ten times a second it asks what is playing. On a new song it starts a lyrics search and looks
for the cover. It redraws the lyrics only when the line changes, the player reports a new position (pause, resume, skip),
or a window asks for it. Thirty times a second it also passes the beat to the windows. It all runs on the UI thread, so
there is no locking. Waiting for the network and Windows is asynchronous.

## Folders

| Path | Holds |
|---|---|
| `src/Encore` | Startup, `Conductor`, `Settings`, `TrayIcon`, `Log` |
| `src/Encore/Lyrics` | Finding, reading, timing and respelling lyrics. No UI. |
| `src/Encore/Media` | Song information, playback control, sound loudness and beat. No UI. |
| `src/Encore/Views` | Windows, looks and animation helpers |
| `tests/Encore.Tests` | Automated tests for everything that works without a screen or a player |
| `app` | The built app and the user's settings. Not source code. |

## Decisions worth knowing

- **Finding lyrics.** The exact lookup (`/api/get`) comes first because a search can be 500 KB and take half a minute.
  Versions more than 10 seconds off the song's length are rejected: they are other recordings, with other timing.
- **English letters.** The finder can answer twice: first with lyrics converted by Windows' ICU library, then with a
  version a person typed in English letters, which reads better.
- **Beat.** `SoundMeter` listens to the output itself because Windows' volume meter stays at maximum all through loud
  music. `BeatLevel` compares loudness with its recent average, so quiet songs move too.
- **Core Audio interfaces.** In `CoreAudio.cs` the order of the methods is the contract with Windows. Do not reorder them.
- **Edge glow** is four thin windows. One see-through window over the whole screen is far more costly to redraw.
- **Cover blur** is drawn once per song into a small picture, not live.
- **Animations** go through `Motion`, which respects Windows' "Animation effects" setting.

## Adding a look

1. Add a name to the `Look` enum in `Settings.cs`. It then appears when stepping through the looks.
2. For a one-line look, add a method to `LyricStage` and a case in `ShowLine`. For artwork beside scrolling lyrics, add the
   artwork to `Art` in `PlayerWindow.xaml` and the look to `IsList`.
3. Show or hide its parts in `PlayerWindow.ApplyLook`.

## Testing

`dotnet test` covers the parsers, timing, lyric choice, respelling, beat and settings. The windows, the media controls and the
sound meter need a real desktop, so check those by playing a song and stepping through the looks.
