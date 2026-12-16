# Changelog

## 3.4 — 2026-12-16

- Tíc now comments on the day itself from the first day, no history needed: what the day was mostly about, praise when it was mostly study / work, a gentle reminder to take breaks when games / entertainment dominate, and praise for regular breaks.
- Week tab: weekly total and main category.
- Tíc no longer shows its learning progress ("learned N days"); it only gives insights about usage.
- Week chart: the scale follows real usage (short days are no longer squashed at the bottom), "PC on" time is a faded bar behind each day, and days before Screen Time was installed show "not recorded" instead of a tall bar.
- "Times turned on" is folded to one line by default (count and total, click to open). It opens by itself, with the period marked in red, when the PC was used at an hour it is rarely used (learned from history; before 5 days of history: 00:00–05:00).
- The "Times turned on" tile is replaced by "Longest stretch" (longest continuous use of the day).
- Watching a video (or playing with a gamepad) without touching the mouse or keyboard now counts as use: after 90 s without input, the tracker checks every 5 s whether the app in front is playing sound. Music from another app while you are away still counts as idle.
- Fixed: when the PC stayed on past midnight, "Turned on at" showed 00:00. It now shows "On since yesterday" with the real time.
- Fixed: "Last used" showed 00:00 on past days when use went on past midnight. Past days now show "Used until" with the time use really stopped, marked "next day" if it was after midnight.
- The panel background follows the time of day: peach in the morning, sky blue at midday, sunset in the late afternoon, violet at night (light and dark versions).
- Dark mode redesigned: richer background colors and frosted-glass cards that take on the background's tint, instead of flat gray cards.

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
