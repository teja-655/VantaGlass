# VantaGlass and Lite Wallpaper on Windows

## 2.3.0 update

The largest difference is the engine. VantaGlass 2.3 can control a **separately installed** [Lite Wallpaper](https://github.com/HM-dev3/lite-wallpaper) runtime for native taskbar and Start materials. It offers six taskbar and six Start choices, opacity and corner adjustments, a taskbar edge setting, three Start sizes, paired looks, status, basic playback and last-pair undo. [Follow the connection guide](DESKTOP.md).

To use the whole original feature set, select **Open full Lite editor**. That opens the original program. VantaGlass does not implement every Lite feature internally. It adds its own schedule, optional controls, clock, island and wallpaper player, with standalone startup and recovery work in 2.3. Lite and VantaGlass keep separate profiles. Settings do not automatically migrate between PCs.

The 2.2 comparison below describes standalone behavior before this connection was introduced. See the [2.3 test report](TEST-REPORT.md) for current evidence and limits.

## What changed in VantaGlass 2.2.0

Compare this release with [Lite Wallpaper 4.1.2](https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.2) using its [feature overview](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/README.md) and [version history](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/CHANGELOG.md). The laptop had Lite Wallpaper runtime 4.0.6 installed. We tested VantaGlass without replacing the active wallpaper setup. The later sections preserve the 2.1 starting point.

| Area | What you can do in VantaGlass 2.2 | Where the two apps still differ |
| --- | --- | --- |
| Windows taskbar | Change the native size on supported builds, try four layouts and adjust nine taskbar preferences. Draw Rail, Islands, Tiles, Cove, Shelf or Ribbon on the visible bar. | Windows can cover part of a frame. The highlight above the icons may be the only visible part of a tile. VantaGlass has no replacement tray or embedded stats. Use the independent Live stats panel. |
| Windows Start | Adjust native size, Pinned and All apps. Use one of six frames around Start and optionally match the phone panel. Adjust the shared Windows accent switch, system mode and transparency. | Click-through decorations and Windows preferences leave the background material, app tile templates, search, account controls, recommendations, phone content and footer design to Windows. |
| Other Windows surfaces | Add corners to an active unmaximized Explorer window and a frame to supported visible Windows flyouts. | These depend on window geometry and stacking. There is no internal Explorer pane styling or notification, calendar or Quick Settings redesign. |
| Wallpaper folders | Rotate a local folder with optional subfolders, filters, poster matching, shuffle and a schedule fallback. Switching folders resets nested access. | A scan is bounded. Files stay at their original paths. There is no embedded web browser or HTML and video-site wallpaper player. |
| Widgets | Choose from 55 types, including a three-zone meeting planner, five starter packs and per-widget hours and power rules. | The two catalogs differ. Matching counts do not imply matching audio tools, automatic layouts or alignment guides. |
| Other areas | Use the dark studio, animated pointer packs, island, wheel, day and night clock, standby and still lock picture. | No Windows lock screen video service, automatic quality governor, two-stream crossfade, light studio mode or complete match for Lite Wallpaper’s island and setup features. |

**Use [Taskbar & Start](WINDOWS.md) for changes that Windows remembers. Use [Shell styles](STYLES.md) for live edges.** The optional dock and launcher have separate appearance controls. See [the test report](TEST-REPORT.md) for the controls observed on the real desktop, the simulated checks and Windows build limits. No program files or styling modules from Lite Wallpaper are required.

## Baseline for the 2.2 work

This comparison fixes the starting point at [VantaGlass 2.1.0](https://github.com/teja-655/VantaGlass/tree/v2.1.0) and [Lite Wallpaper 4.1.2](https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.2). It compares the two projects’ published features. The [VantaGlass 2.1 test report](https://github.com/teja-655/VantaGlass/blob/v2.1.0/docs/TEST-REPORT.md) records the laptop checks. Lite Wallpaper’s features here come from its [tagged overview](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/README.md) and [version history](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/CHANGELOG.md). Some overview illustrations show 4.1.0, so the version history is the reference for later changes.

**The most visible gap was where a style appeared.** In VantaGlass 2.1, choosing a dock shape changed the separate VantaGlass app strip. Choosing a launcher theme changed its app library. Windows still drew its own taskbar buttons, system tray and Start menu. The Windows preferences editor changed their behavior, visibility and shared colors.

### Windows taskbar and Start

| What you want to change | Lite Wallpaper 4.1.2 | VantaGlass 2.1.0 baseline |
| --- | --- | --- |
| Shape around open apps | A continuous surface, separate groups, frosted tiles, a shelf or a curved notch on the Windows taskbar. | Six shapes on the optional dock. The native bar accepted requests for Clear, Frost or Tint, subject to Explorer support. |
| Tray and right-hand controls | Styles tray groups, the hidden-icons flyout and the input switcher. | Windows draws these controls. The editor opens Taskbar settings for tray choices. |
| Edge lighting, height and contrast | Controls for the rim, compact height and contrast against the wallpaper. | The separate dock has rounding, spacing, opacity and edge lighting. Native Windows settings cover system mode, transparency and the accent switch. |
| Statistics in the taskbar | Fits readings into available taskbar space and accounts for nearby buttons. | Live stats appears as a separate panel. It does not reserve space between Windows taskbar buttons. |
| The menu opened from the Windows Start button | Surface themes include Clear, Minimal, Obsidian, Bento, Docked and Frame. The project documents layout handling for its footer and Phone Link panel. | Start size, Pinned and All apps visibility on supported Windows builds. Four themes style the VantaGlass app library. Windows retains its own menu background, footer and companion panel. |
| Taskbar behavior and recovery | The project describes compatibility checks and fallback behavior for shell styling. | Adjust alignment, auto-hide, Search, Task View, grouping, badges, flashing and the desktop corner. Try the real preferences for 30 seconds, restore immediately or save with Undo. |

For the native controls, see the [VantaGlass Windows guide at 2.1](https://github.com/teja-655/VantaGlass/blob/v2.1.0/docs/WINDOWS.md). Lite Wallpaper describes its shell surfaces in the [4.1.2, 4.1.0 and 4.0.0 release entries](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/CHANGELOG.md). Availability varies with the Windows build and other desktop tools.

### Other parts of the desktop

| Area | Lite Wallpaper 4.1.2 | VantaGlass 2.1.0 baseline |
| --- | --- | --- |
| Explorer and Windows flyouts | Blur and styling for File Explorer, its panes, drive bars, Quick Settings, notifications and calendar. | File Explorer and system shortcuts open Windows tools. Their surfaces remain under Windows control. |
| Wallpaper sources | Media files, recursive folder import, web pages, local HTML and embedded video sites. | Multi-file picker, drag and drop, and direct HTTPS media downloads. No recursive import, folder monitoring or browser player. |
| Rotation and displays | Scheduled and theme-driven changes, startup rotation and separate display layouts. | Weekday and weekend schedules, day and night profiles, interval and shuffle playlists, app-theme switching, primary, mirror, span and alternate display modes. |
| Playback and power | Live frame-rate choices, two-stream fades and automatic quality adjustments based on load. | Single-scene fade-in, playback speed, 720p or 1080p conversion, pauses for selected apps, focus or full screen, and battery choices. A converted file’s frame rate is separate from a live frame-rate cap. |
| Widgets | 55 types, including audio tools, wallpaper-linked layouts, conditional display and alignment guides while dragging. | 54 types, including clocks, planners, trackers, calculators and system readings. Manual placement, visibility, duplication and removal. The catalogs differ even where the totals are close. |
| Island and wheel | Multiple silhouettes, animated characters, eight glow choices, a multi-tab hub and a top control bar. | Five shapes, six motifs, four glow settings, six anchors, app exceptions, media and supported hardware controls, plus a configurable nine-slot wheel. |
| Pointers | Eight animated sets. | Eight original sets with adjustable color, size and speed. Includes pointer export, trails and click feedback. Pack counts say little about the actual designs. |
| Lock and standby | Documents video on the Windows lock screen through an optional service, plus a standby display. | Synchronizes a still lock picture where supported. Video runs in a decorative standby window. **Use Win+L to secure the computer.** |
| Setup and appearance | A setup wizard, separate background runtime, light and dark studio modes, and optional snowfall. | Portable unsigned Windows x64 ZIP, dark studio, tray operation, optional launch at sign-in, and three shareable looks. |

These rows summarize the [VantaGlass 2.1 editor guide](https://github.com/teja-655/VantaGlass/blob/v2.1.0/docs/GUIDE.md), [2.1 widget catalog](https://github.com/teja-655/VantaGlass/blob/v2.1.0/src/WidgetOptions.cs), [2.1 island options](https://github.com/teja-655/VantaGlass/blob/v2.1.0/src/IslandOptions.cs), [Lite Wallpaper capabilities](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/README.md#core-engineering-capabilities) and [Lite Wallpaper changes through 4.1.2](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.2/CHANGELOG.md).

### How to check a style on your PC

1. Keep one styling tool active for the surface you are checking. Start with the optional VantaGlass dock hidden.
2. Open the Windows Start button and compare its menu with **App library**. Look at the edge, the background behind the pins and the footer separately.
3. Open two app windows and check the Windows taskbar, the system tray and its overflow menu. Try auto-hide and a maximized window. Check that buttons remain readable and clickable.
4. Restore the trial and check the same surfaces again. A selected option in an editor confirms a preference. Seeing the effect on the real surface is a separate check.

No matched performance benchmark was run for this comparison. Battery life and startup speed depend on the same media, hardware, Windows build, power mode and visible windows being used in both tests.
