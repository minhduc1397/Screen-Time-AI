<p align="center"><img src="assets/icon.png" width="96" alt="Screen Time"></p>

<p align="center"><b>English</b> · <a href="README.vi.md">Tiếng Việt</a></p>

<h1 align="center">Screen Time for Windows</h1>

<p align="center">See when your PC was turned on, how long it was used and which apps were used, like Screen Time on iPhone.<br>
One small installer, a very light background tracker, and all data stays on your PC.</p>

---

Available in **Tiếng Việt, English, 中文, 日本語, 한국어, Español, Français**, with **light and dark** mode.

## Download and install

1. Download [**`dist/ScreenTime-Setup.exe`**](dist/ScreenTime-Setup.exe) (~900 KB).
2. Run it and click the install button.

- No admin rights and nothing else to install. It uses .NET Framework 4, which is built into Windows 10/11.
- Installs to `%LOCALAPPDATA%\Programs\ScreenTime`, adds Desktop and Start Menu shortcuts, and starts in the background when you sign in.
- Uninstall: **Settings → Apps → Screen Time → Uninstall**.
- Update: run the new Setup file and click update. Your data is kept.

## Usage

Click the Screen Time icon in the system tray (next to the clock) or the Desktop shortcut. A small panel opens right above the clock.

| Tab | Contents |
|---|---|
| **Day** | Total usage (ring chart by category: study/work, web, entertainment, games…), first turned on, last used, how long the PC was on, number of times it was turned on · app list with real icons (click an app to see each session and window title) · every time the PC was turned on |
| **Week** | Daily average, 7-day chart with an average line (click a bar to open that day), most used apps of the week |

- Change day: **‹ ›** buttons or **← →** keys. Click the date label to go back to today.
- Close: **✕** button, **Esc**, or click outside. The panel doesn't show in Alt+Tab or the taskbar, and the tracker keeps running.
- Top-right of the panel: language picker (e.g. **EN ▾**) and the **light / dark** switch (moon / sun) next to ✕. Both are remembered.
- Language is chosen automatically (Vietnamese if Vietnamese is installed in Windows, otherwise the Windows display language, otherwise English) and can also be changed from the tray icon menu.
- Right-click the tray icon → quit Screen Time to stop tracking.

### Tíc, the AI assistant

At the top of each tab, **Tíc**, a little alarm-clock mascot, gives 1–2 short insights (click for more). Tíc **learns your usage habits** from up to the last 28 days and compares them with the day you're viewing:

- From day one: **what the day was mostly about**, praise for study / work or regular breaks, and a gentle reminder to take breaks when games dominate.
- The PC was used at an **unusual time**, an hour when it normally isn't used. Tíc learns the chance of use for each hour of the day, with weekdays and weekends weighted separately.
- Today's usage is **higher or lower** than usual, compared at the **same time of day**.
- An app is used **several times more** than usual, or an app shows up **for the first time**.
- Gentle tips: late-night use, or sitting too long without a break.
- Week tab: comparison with last week, busiest hours, busiest day.

Tíc's face changes with the insight: happy, calm, surprised, sleepy or thinking. Everything runs **on your PC**: no internet, and no data is sent anywhere. Comparisons with your usual start after 3 days of data and get better up to about 7 days.

### Catching sneaky use

- If Screen Time is killed (e.g. in Task Manager) while the PC is still on, the Day tab shows a red warning with the time range.
- No false alarms when the PC is shut down, put to sleep, signed out, loses power or restarts.
- On/off/sleep history comes from the Windows event log, so it covers days before the app was installed.

### Limitations

- Only the Windows account where the app is installed is tracked. Other accounts on the same PC are not.
- Someone with admin rights can still uninstall the app or delete its data folder.

## Lightweight

| | RAM | CPU |
|---|---|---|
| Background tracker | ~2 MB | ~0.01% (low priority, EcoQoS power saving) |
| Panel (only while open) | ~45 MB | 0 when idle |

## Source layout

```
src/
  App.cs        Startup, install / uninstall, paths
  Lang.cs       Languages: detection + translation table
  Tracker.cs    Background tracker (every 2 seconds) + tray icon
  Audio.cs      Is the app in front playing sound? (video / gamepad counts as use)
  Data.cs       Reads recorded data + Windows power on/off events
  Insights.cs   AI analysis: learns habits, finds unusual usage, gives tips
  View.cs       Panel UI (WinForms + hand-drawn GDI+, light Windows 11 style) + Tíc mascot
tests/
  Tests.cs      Automated tests for recording, reading and analysis (48 checks, incl. a check that every text is translated)
tools/
  build.ps1     Builds dist/ScreenTime-Setup.exe
  test.ps1      Runs the automated tests
  make_icon.py  Draws the icon (assets/icon.ico, icon.png) in pure Python
assets/         Icon
dist/           Built installer
```

### Data

Stored in `%LOCALAPPDATA%\Programs\ScreenTime\data\`:

| File | Contents |
|---|---|
| `yyyy-MM-dd.tsv` | One segment per line: start, end (Unix seconds), state (`active` / `idle` / `locked`), category, exe, app name, window title |
| `current.tsv` | Segment being recorded (updated every 15 seconds, used for recovery after a power loss) |
| `runs.tsv` | Tracker run times (used to detect it being killed) |
| `apps.tsv` | Exe path of each app (for icons) |

## Building

```powershell
.\tools\test.ps1          # run the tests
.\tools\build.ps1         # draw the icon + build -> dist\ScreenTime-Setup.exe
.\tools\build.ps1 -NoIcon # build only, reuse the existing icon
```

Requires `csc.exe` from .NET Framework 4 (built into Windows) and Python 3 (only to redraw the icon).
