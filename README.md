<p align="center">
  <img src="assets/banner.png" alt="SongIsland: music controls at the top of your screen" width="100%">
</p>

<p align="center">
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-8b5cf6?style=flat-square&logo=windows&logoColor=white">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-6d28d9?style=flat-square&logo=dotnet&logoColor=white">
  <img alt="MIT license" src="https://img.shields.io/badge/license-MIT-22c55e?style=flat-square">
</p>

<p align="center">
  <a href="#why-i-made-it">Why</a> ·
  <a href="#install">Install</a> ·
  <a href="#using-it">Using it</a> ·
  <a href="#designs">Designs</a> ·
  <a href="#settings">Settings</a> ·
  <a href="#when-something-is-off">Troubleshooting</a> ·
  <a href="#build-it-yourself">Build it</a>
</p>

---

## Why I made it

On an iPhone, the song you are playing sits in a little black island at the top of the screen. You tap it, it opens, you skip a track, it shrinks again. On Windows the nearest thing is the small media popup that appears when you press a volume key and disappears a few seconds later.

SongIsland puts a permanent, quiet version of that island at the top of your screen. It shows up when a song plays, stays out of the way, and opens into real controls when you hover over it.

![The island resting, peeking when a song starts, and opened into its controls](docs/img/states.png)

## What it does

- Reads what is playing from the media controls Windows already has, so there is no login and no account. Spotify and Apple Music work out of the box.
- Rests as a small pill with the album cover and an animated equalizer.
- Slides open for a few seconds when a new song starts, so you see the title and artist. You can also keep the name showing all the time, or never show it.
- Opens into a card when you hover over it: previous, play or pause, next, a progress bar you can click to jump around, and the time.
- Hides when you pause, and comes back when you press play.
- Moves to another monitor when you drag it there, and remembers where you left it.
- Never takes keyboard focus, so it does not interrupt what you are typing.

## Install

1. Download `SongIsland-Setup-x.y.z.exe` from the [latest release](https://github.com/PhoenixGoDdev/songisland/releases/latest).
2. Run it. It installs for your user only, so it does not ask for administrator rights, and you do not need .NET.
3. Choose whether SongIsland should start when you sign in to Windows. You can change this later with **Start with Windows** in Settings.

The setup file is not code-signed, so Windows SmartScreen may warn you. Choose **More info**, then **Run anyway**. To remove SongIsland, use Apps in Windows Settings.

I built and tested it on Windows 10. Windows 11 should behave the same, but I have not tried it there.

## Using it

Play a song in Spotify or Apple Music. The island slides down from the top edge of the screen.

| You do this | This happens |
|---|---|
| Hover over it | It opens into the card with the controls |
| Click the progress bar | The song jumps to that point |
| Drag it to another monitor | It glides to the top centre of that monitor and stays there |
| Click the small x on the card | It hides until you bring it back |
| Press `Ctrl+Alt+M` | It hides, or comes back, even while the music is paused |
| Double-click the tray icon | Same as the shortcut |

After a pause the island hides on its own (5 seconds by default), which keeps it from sitting on your screen all day. If SongIsland starts while something is already paused, it stays hidden. When you bring it back with the shortcut while the music is paused, it stays up so you can press play.

If you hide it with the x or the shortcut, it stays hidden through later songs. It comes back when you use the shortcut, or when you close and reopen the music app.

A full-screen video or game on the same monitor hides it too. A full-screen app on a different monitor does not.

## Designs

Four shapes, picked in Settings. The two at the top hang from the screen edge, the two below float a little below it.

![The four designs: Notch, Tab, Floating pill and Floating card](docs/img/designs.png)

- Notch hangs from the top edge with a small curve where it meets the screen.
- Tab hangs from the top edge with straight sides.
- Floating pill is a rounded pill with a gap above it.
- Floating card is the same idea with squarer corners.

Each one can be solid or translucent, so a little of whatever is behind it shows through. There are three strengths. The background can be black, graphite, or tinted with the color of the album cover, and the equalizer and progress bar can use the cover's colors too. The translucency is a see-through tint, not a frosted blur.

## Settings

Right-click the tray icon and choose Settings, or start SongIsland a second time. Every change applies straight away, and the island pops up with a pretend song so you can see what you changed even when nothing is playing.

![The Settings window](docs/img/settings.png)

What is in there:

- The design, translucency on or off and how strong, the background, album colors, and when the song name shows: never, when a new song starts, or always.
- Which apps to show: Spotify, Apple Music, browsers, and other media apps. Spotify and Apple Music are on, the other two are off.
- How long to wait before hiding after a pause (never, 5 seconds, 30 seconds, 2 minutes), whether to hide for full-screen apps, which display the island lives on, the shortcut, and Start with Windows.

The Browsers switch picks up Chrome, Edge, Brave, Firefox and similar. That includes Spotify Web and YouTube, and also any video you happen to watch, so I left it off by default. Other media apps covers things like VLC.

Settings are stored in plain text in `%APPDATA%\SongIsland\settings.ini`.

## When something is off

<details>
<summary>The island never shows up</summary>

Check that the right app is switched on under What to show. Then quit SongIsland from the tray (a second copy would only open Settings), run this, and look at the file it writes:

```powershell
SongIsland.exe --probe
type $env:TEMP\songisland-probe.txt
```

Each line is a media session Windows knows about, with the status, the song, and whether SongIsland is set to show it. If your player is missing from the list, it does not report what it is playing to Windows, and SongIsland cannot see it.
</details>

<details>
<summary>The shortcut does nothing</summary>

Another app probably already owns `Ctrl+Alt+M`. SongIsland shows a notification when that happens at startup. Open Settings and pick a different shortcut.
</details>

<details>
<summary>The island is not on the screen I want</summary>

Drag it to the other monitor, or pick the display in Settings. If a monitor is unplugged, the island goes to your main one and returns when the monitor comes back.
</details>

<details>
<summary>"Your Windows doesn't fully support CET" when starting a .NET 10 app</summary>

Some Windows 10 builds do not fully support CET (hardware shadow stacks), and .NET 10 turns it on by default, so apps refuse to start. SongIsland already opts out with `<CETCompat>false</CETCompat>`. If you build other .NET 10 apps and hit this, add that line to their `.csproj`. Installing the latest Windows updates also fixes it.
</details>

<details>
<summary>Something crashed</summary>

Errors are written to `%APPDATA%\SongIsland\error.log`. If you open an issue, please attach it.
</details>

## Limits

- It shows one song at a time. If Spotify and a browser are both playing, the music app wins.
- It reads what apps tell Windows. If an app sends no cover art or no track length, the island shows a note icon or no progress bar.
- The island is on one monitor at a time.
- Apple Music is supported through the same Windows media controls as Spotify. I have mostly run it with Spotify, so tell me if the Apple Music app behaves differently.

## Build it yourself

```powershell
git clone https://github.com/PhoenixGoDdev/songisland
cd songisland
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

That needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and gives you `artifacts\publish\SongIsland.exe`, which needs the .NET 10 Desktop Runtime to run. To build the setup program, install [Inno Setup 6](https://jrsoftware.org/isdl.php) and run `scripts\build-installer.ps1`.

To run from source instead: `dotnet run --project src\SongIsland`.

<details>
<summary>Project layout and command-line switches</summary>

```
src/SongIsland/   the app (C#, WPF, and a little WinForms for the tray icon)
scripts/          build.ps1 publishes a single-file exe, build-installer.ps1 builds the setup
installer/        the Inno Setup script
tools/            make-icon.ps1, make-banner.ps1, make-screenshots.ps1
assets/           icon, logo, banner
docs/img/         the pictures in this README
```

The main files:

- `MediaService.cs` talks to the Windows media controls and sends play, pause, skip and seek.
- `IslandWindow.cs` is the island itself: the shapes, the spring animation, hover, dragging, and hiding.
- `SettingsWindow.cs` builds the Settings window.
- `Settings.cs` reads and writes `settings.ini`.

Switches, mostly for trying things out: `--demo` runs with a pretend song, `--state compact|peek|card` pins the island open or closed, `--design 0-3` tries a design without saving it, `--paused` starts the demo paused, `--settings` opens Settings, `--probe` lists media sessions, and `--background` skips the first-run notification.

`tools\make-screenshots.ps1` regenerates the pictures in `docs\img` by running the built app over a plain colored backdrop, so no real desktop ends up in them.
</details>

## Ideas I have not built

- A real frosted blur behind the island.
- Scrolling long song titles instead of cutting them off.
- A size option, and more designs.
- A click on the cover that brings the music app to the front.

## License

[MIT](LICENSE). Use it, change it, ship it.
