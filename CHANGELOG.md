# Changelog

## 3.3.1 — 2026-12-16

- Fixed: League of Legends (and Riot Client) was counted as "Other" instead of "Games", because its exe name contains spaces. Older days are corrected automatically.

## 3.3 — 2026-12-16

- **7 languages**: Tiếng Việt, English, 中文, 日本語, 한국어, Español, Français. Picked automatically, changeable from the panel or the tray menu.
- **Dark mode**: light / dark switch next to the close button, remembered between openings.
- Each CJK language uses its own Windows font; Chinese / Japanese text wraps per character.
- Silent install (`--install`) no longer opens the panel.
- Added 6 tests, including one that fails if any text is missing a translation (48 in total).

## 3.2 — 2026-12-16

- Added **Tíc**, an on-device AI assistant with a mascot whose face changes with each insight.
- Learns usage habits from the last 28 days: detects use at unusual hours, higher/lower usage than usual, app spikes and new apps.
- Gentle tips for late-night use and long sessions without a break; the Week tab compares with the previous week.
- Added 12 tests for the analysis (42 in total).

## 3.1 — 2026-12-15

### Fixes
- PC sleeping, then losing power: the time before sleep was counted twice after restarting.
- Clicking "Cancel" when Windows asks to shut down stopped the tracker for good (tray icon disappeared).
- False "Screen Time was turned off" warnings after a power loss, a forced power-off or signing out.
- A write error in the middle of saving could record some segments twice.
- Switching days quickly with ‹ › while loading could show the previous day's numbers.
- Opening the panel just as it was closing did nothing.
- Time rounding (2 min 30 s showed as "2m" instead of "3m").

### Other
- Added 30 automated tests (`tools/test.ps1`).
- Reorganized folders: `src/`, `tests/`, `tools/`, `assets/`, `dist/`.

## 3.0 — 2026-12-15

- Rewritten in C#: a single installer, no Python needed.
- Small panel fixed above the taskbar clock, light Windows 11 look, white icon.
- Day / Week tabs, real app icons, every time the PC was turned on.
- Background tracker uses ~2 MB of RAM and is hidden from Alt+Tab and the taskbar.
