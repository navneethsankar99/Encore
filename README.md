# Encore

Synced lyrics and a small music island for Windows. Encore follows whatever is playing on the PC, such as YouTube
Music in a browser, and shows its lyrics in time with the song.

![The Turntable look: a spinning record beside scrolling lyrics](docs/images/turntable.jpg)

- **Island** at the top of the screen: cover, title and moving sound bars. Point at it for previous, pause, next
  and progress. Click it to open the lyrics screen.
- **Lyrics screen** with eight animated looks: Turntable, Sleeve, Aura, Stars, Lens, Terminal, Big cover and Waves.
- **English letters:** lyrics in Hindi, Malayalam, Korean and other scripts are spelled in English letters.
- **Optional extras**, off by default: a lyrics bar, a corner turntable and an edge glow that follows the beat.

## Screenshots

**The island**, opened by pointing at it:

![The island showing the song, progress and playback buttons](docs/images/island.jpg)

**The looks:**

| | |
|---|---|
| <img src="docs/images/turntable.jpg" alt="A spinning record beside scrolling lyrics"><br>Turntable | <img src="docs/images/sleeve.jpg" alt="A record sliding out of its cover, beside the lyrics"><br>Sleeve |
| <img src="docs/images/aura.jpg" alt="The cover with a glow behind it, beside the lyrics"><br>Aura | <img src="docs/images/stars.jpg" alt="Each word of a line as a star, joined into a constellation"><br>Stars |
| <img src="docs/images/lens.jpg" alt="Blurred words coming into focus as they are sung"><br>Lens | <img src="docs/images/terminal.jpg" alt="Lyrics typed out like a computer terminal"><br>Terminal |
| <img src="docs/images/big-cover.jpg" alt="A large cover above the current line"><br>Big cover | <img src="docs/images/waves.jpg" alt="The current line above rolling waves"><br>Waves |

**Optional extras:** the lyrics bar and corner turntable.

![A floating lyrics bar and a small turntable in the corner](docs/images/extras.jpg)

The song in these pictures is made up.

## Install it

Download `Encore-win-x64.zip` from the repository's Releases page, extract it to a folder you can write to, and open
`Encore.exe`. It needs 64-bit Windows 10 (2004) or 11 and nothing else. The app is not signed, so Windows may warn you
the first time.

## Use it

Open Encore, then play a song. Encore lives near the clock, possibly behind the
`^` arrow. Right-click its icon to turn parts on or off, correct the timing, or exit.

| Key on the lyrics screen | Does |
|---|---|
| Up / Down | Change look |
| Space | Play or pause |
| Left / Right | Previous or next song |
| Esc | Leave |

## Build it

Needs Windows 10 (2004) or 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Exit Encore, then run:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This runs the tests and builds into `app`. To add Encore to the Start menu, run `add-to-start-menu.ps1` the same way.
Add `-StartWithWindows` to open it at sign-in, or `-Remove` to undo both.

## Good to know

- **Lyrics** come from [LRCLIB](https://lrclib.net), a free community library. Some songs are missing or badly timed.
- **Word effects** follow each word exactly only when LRCLIB has word timing. Otherwise they are estimated.
- **English letters are not a translation.** Japanese kanji come out as Chinese readings, and Urdu lacks many vowels.
- **Timing** relies on the player telling Windows its position. If it does not, Encore assumes the song began when it
  first saw it.
- **Screens:** Encore uses the main display only.

## Privacy

- The title, artist and length of anything you play, not just music, are sent to lrclib.net to look up lyrics.
- While something plays, Encore measures the loudness of the PC's sound output for the beat effects. The sound is never
  recorded or sent, and the microphone is not used.
- Settings and an error log (`settings.json`, `encore.log`) stay in the `app` folder. The log can contain song searches.

## Problems

| What you see | Try |
|---|---|
| Nothing appears | Play a song first. Check that **Island** is ticked in the icon's menu. |
| Lyrics are early or late | Shift them by half a second from the icon's menu. |
| "No timed lyrics found" | LRCLIB has none for this recording. You can add them on its website. |
| "Could not reach the lyrics service" | Check the internet connection, then replay the song. |
| Anything else | Look at the end of `app\encore.log`. |

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for how the code works.

## Licence

[MIT](LICENSE)
