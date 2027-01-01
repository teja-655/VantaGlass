# Standalone feature comparison

VantaGlass 2.6.0 runs its own desktop. Version 2.3 opened a separate editor and sent it appearance commands. Those routes were removed. The settings on the new home page work without another customization app.

The comparison uses the original project's [published features and architecture](https://github.com/HM-dev3/lite-wallpaper#core-engineering-capabilities) and [version history](https://github.com/HM-dev3/lite-wallpaper/blob/main/CHANGELOG.md). The table describes what is implemented here, including limits. It does not imply identical Windows results or benchmark scores.

| Area | VantaGlass 2.6.0 | What is still different |
| --- | --- | --- |
| First launch | One x64 EXE, built-in videos and looks, desktop toggles, optional sign-in, profile export and import. | Portable. No installer, automatic updater, or always-running separate service. |
| Local scenes | Images, animated GIFs and Windows-supported videos. Folder watching, playlists, schedules, per-screen choices, adjustments, 720p or 1080p conversion and recovery. | WPF and Windows media codecs. Codec availability varies. Scene changes fade in. No two-stream crossfade or load-based frame-rate controller. |
| Browser | Solar drift, Polar veil, Violet hour and opt-in public HTTPS pages. Direct HTTPS media downloads are a separate action. | Requires a suitable WebView2 runtime. Strict request and navigation filters limit third-party content. No dedicated video-site integration or untrusted local HTML imports. |
| Dashboard | Pop-up panel with a live scene card, battery, media, focus, five editable shortcuts and up to six indexed pins. Shortcut through the tray, studio, wheel, island or optional Ctrl + Alt + D. | A dedicated VantaGlass panel. It leaves Windows widgets and Quick Settings alone. |
| Windows taskbar | Five timed shapes with auto-hide variants. Nine layout preferences including size on compatible builds, alignment, button grouping and auto-hide. Native Clear, Frost and Tint requests, color and strength, 20-second test and restore. | Explorer can ignore material requests. Six decorative frames and six optional dock designs are separate. No full recreation of internal XAML shapes, per-button styling or embedded metrics. |
| Start menu | Native size, Pinned and All apps on compatible builds. Shared glass presets, timed comparison and 75–99% real window opacity with optional recall. | The opacity effect fades text and icons along with the background. Lite can style internal parts separately. Windows controls the search box, app templates, recommendations and account controls. |
| Finishes | Six effects combine Windows dark/light mode, transparency and system accent use. Match scene analyzes the edge of the poster. Preview, apply and undo in the real Windows profile. | These are combinations of Windows preferences. A selected glass finish cannot guarantee a fully transparent shell. |
| Explorer and shell panels | Optional click-through edge treatments and accent frames. | No changes to internal Explorer panes, drive meters, notification templates or Quick Settings controls. |
| Island, clock and wheel | Five island shapes, six presets, artwork and seeking for supported players, six clock faces, separate day and night styling, calendar, nine wheel slots. | Different graphics, notifications, artwork and media capabilities. Windows and the media app determine which commands work. |
| Widgets, mouse and tools | 55 widget types, time and power conditions, eight pointer packs, launcher, live stats and focus tasks. | Different widget catalog and placements. Device support and counters vary. |
| Lock screen | Live standby, optional Windows screen saver export, automatic slideshow album, video frame picker, one-time export and still sync. | Live video plays before Windows locks. The secure Windows lock screen shows pictures. A separate sign-in service is outside this app. |
| Power | Covered-window, foreground, full-screen, focus and battery rules. Browser suspension and reduced offline motion. | No claim of identical idle RAM, battery life, startup speed or GPU behavior. |

## What the reference project does differently

[Lite’s Start styles](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.3/crates/litewall-taskbar-tap/src/start_menu.rs#L2944-L3067) target the menu’s internal background and borders. VantaGlass changes the opacity of the verified Start window. [Lite’s picture sync](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.3/crates/litewall-win/src/lock_screen.rs#L1-L13) and [its optional native live-lock service](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.3/CHANGELOG.md#L55-L61) are separate paths. VantaGlass uses the existing [Windows lock screen options](https://support.microsoft.com/en-us/windows/experience/personalization/customize-the-lock-screen-in-windows) and leaves the sign-in process untouched.

## Why a taskbar can look different

[Windows finishes](WINDOWS.md) change Windows preferences. Taskbar shapes change the real Explorer window region. Compatibility materials request a color or blur on that bar. [Shell styles](STYLES.md) draw extra edges only if you enable them. The optional app dock can be left off. Windows decides how it draws protected or version-specific surfaces. VantaGlass does not load a styling module into Explorer or Start.

[Setup and transfer](DESKTOP.md) · [Test evidence](TEST-REPORT.md) · [Previous version](https://github.com/teja-655/VantaGlass/tree/v2.3.0)
