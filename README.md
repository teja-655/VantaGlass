# VantaGlass 2.6.0

**Give Windows 11 a desktop that changes with your day.**

VantaGlass is an all-in-one desktop customization studio with animated wallpapers, a glass clock, a dynamic island and a configurable dashboard. One portable EXE runs your wallpaper, clock and widgets. No Rainmeter, Lite Wallpaper, administrator setup or account required.

**[Download for Windows 11 x64](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe)** · [Portable ZIP and all files](https://github.com/teja-655/VantaGlass/releases/tag/v2.6.0) · [Verify EXE SHA-256](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe.sha256)

![VantaGlass showing Crimson Eclipse with daytime and nighttime playback shortcuts](docs/setup.png)

## What makes it different?

- **Schedule your desktop.** Set separate day and night wallpapers and clock designs, or choose a scene manually.
- **Keep your tools within reach.** Customize a dynamic island, app dock, dashboard, widgets and focus timer.
- **Make Windows your own.** Preview taskbar shapes, Start transparency, glass finishes and pointer packs, with controls to restore supported changes.
- **Take your look with you.** Export and import your desktop as a `.vglasspack`.

![VantaGlass dashboard with wallpaper, focus, media and app controls](docs/dashboard.png)

VantaGlass is free to use. The original project code is [MIT-licensed](LICENSE). Developed with AI assistance. Windows 11 x64, .NET Framework 4.8 and working Windows media playback are required. Browser wallpapers also need WebView2. **The EXE is unsigned**, so Windows may show a security warning. Verify the release checksum and only run software you trust. [Test report and compatibility](docs/TEST-REPORT.md).

If VantaGlass is useful to you, a GitHub star is appreciated. Found a bug or have a feature idea? [Share feedback here](https://github.com/teja-655/VantaGlass/issues).

[Quick start and transfer](docs/DESKTOP.md) · [Full guide](docs/GUIDE.md) · [Windows controls](docs/WINDOWS.md) · [All editors](#explore-all-18-editors) · [Test report](docs/TEST-REPORT.md) · [Comparison and limits](docs/COMPARISON.md)

## Start in three steps

1. Put the EXE in a permanent folder and open it. For an upgrade, choose **Exit and restore** from the old tray icon first. Quit any other active live wallpaper player.
2. Choose **Start desktop** to follow local time or **Play** on a scene to use it immediately. The two 1080p videos and a still are included. Minimize the studio to see your desktop.
3. Turn on **Start at sign-in** if you want it to resume after login. Use **Stop desktop** to pause the suite, or **Exit and restore** in the tray to close it. Changes saved to Windows have separate undo controls.

## New in 2.6

**See through the real Start menu.** Exit any other Start styler. Open **Taskbar & Start → Start menu**, choose **88%** for readability or **80%** for a clearer view through the menu, then select **Try Start 30 s**. Open Windows Start, inspect it and close it. Select **Keep opacity** for this session or **Remember** for future launches. **Stop opacity** clears it. The entire menu fades, including text, apps and the phone panel. [Live results and limits](docs/TEST-REPORT.md).

![Windows transparency comparison and Start opacity controls](docs/start.png)

Prefer sharper text? Use **Colors & glass** for Windows’ own background blur. The **Start menu** tab has a 30-second comparison with automatic restoration. **Live styles** includes five taskbar shapes and **Draft Midnight Glass**. It prepares dark Windows glass, centered buttons and compact Search for review.

**Motion before lock, changing pictures while locked.** Try **Lock & standby → Standby → Play here** or **Full screen** for muted live video with a clock. The standalone EXE also exports a Windows screen saver. For Win + L, select **Windows lock screen → Follow scene**, then choose the generated **LockAlbum** folder under Windows’ **Slideshow** setting once. VantaGlass refreshes the pictures with your schedule. [Setup and privacy](docs/GUIDE.md#standby-and-the-windows-lock-screen).

![Automatic Windows slideshow album](docs/album.png)

## Desktop features

### A dashboard you can rearrange

Open **Dashboard** at the top of the studio or from the tray. Use the pencil to pick five tools, set the size, choose an accent and place the panel. Jump between wallpapers, control compatible Windows media, start a focus session and open pinned apps. The panel dismisses when you click away.

![Shortcut and appearance editor](docs/dashboard-edit.png)

### Browser wallpapers

Open **Desktop setup → Browser wallpaper**. Solar drift, Polar veil and Violet hour animate offline. Choose one, select **Add to library**, then click its gallery tile. You can also preview a trusted public HTTPS page. Web scenes use a muted private browser. A page that needs another domain, login, redirects or embedded frames may fail. Direct downloads of videos and images are under **Wallpapers → From URL**.

### Move your desktop

**Export desktop** combines two scheduled scenes, visual settings, clock, island and playback preferences in a `.vglasspack`. Custom local media requires confirmation. Choose **Import desktop** on the other computer. Browser URLs and Windows settings stay local. [See what transfers](docs/DESKTOP.md).

### Windows finishes

**Taskbar & Start → Colors & glass** offers six combinations of Windows appearance preferences. **Match scene** recommends one from the selected wallpaper. Review it for 30 seconds or apply it permanently. Under **Taskbar**, test Clear, Frost or Tint for 20 seconds. Windows ultimately controls the surface. Full taskbar transparency and replacement Start menu templates are not guaranteed.

![Windows finishes with scene matching](docs/finishes.png)

## Windows and desktop tools

**Shell styles** draws click-through frames around the Windows taskbar and Start menu. Choose a matched pair, try it for 45 seconds and fine-tune the color, glow, corners and spacing. Optional accents follow the foreground File Explorer window and supported shell panels. Windows keeps its buttons, layout and blur. VantaGlass draws in its own windows and runs no styling code inside Explorer. [See how the frames work](docs/STYLES.md).

![Shell styles preview with a taskbar frame and matching Start frame](docs/styles.png)

**Folder rotation** watches a local folder for wallpapers and can include subfolders. **Widgets** includes a three-zone meeting planner, five starter packs and per-widget rules for local hours and power source.

**Taskbar & Start** offers 15 Windows preferences, including a smaller taskbar on supported builds. The editor works with the VantaGlass desktop off. Choose a change and try the 30-second preview. Let the countdown expire to go back, or use **Apply** to keep your choices. Saved Windows changes can persist after you exit. Use **Undo** on the same page to reverse them. [See the supported settings and limits](docs/WINDOWS.md).

**Dock & launcher** styles the optional VantaGlass app strip and library. Your Windows pins stay in place.

![Taskbar and Start editor with controls for Windows](docs/windows.png)

## Customize the clock

In **Glass clock → Edit full screen**, try day and night, drag the time and use the wheel or the zoom buttons. Save the layout or press Esc to discard changes. Click the desktop clock to open its calendar. **Clock only** lets you keep your existing wallpaper.

![Choose a large clock and customize day and night independently](docs/clock.png)

### Three ready-made looks

Go to **Settings → Your data → Load look**. Choose **Midnight Glass** for the large glass day clock, deep crimson night clock, Aurora island and grouped app dock. **Crimson Hours** pairs two silent live scenes with a 24-hour clock. **Quiet Glass** uses still images, a small pearl clock and later weekend hours.

Use **Save look** to make a .vglass file. Version 2 includes clock faces, sizes, colors, built-in scene IDs, schedule, island styling, named shortcuts and dock preferences. It leaves out local media paths, captions, widget data, app targets, tasks, pins and system permissions. Custom scene slots fall back to included art with confirmation. Importing a look ends manual scene overrides and resumes a scheduled pair. Existing lock sync will follow the new schedule.

## Explore all 18 editors

| Editor | What to try |
| --- | --- |
| [Desktop setup](docs/setup.png) | Start a scene, check the schedule and transfer a desktop. [Setup guide](docs/DESKTOP.md). |
| [Wallpapers](docs/studio.png) | Drag several local files into Studio, use Import, or enter a direct HTTPS media URL. Filter, search, favorite, pin, reorder and preview scenes. Removing an import removes its link only. |
| [Display & audio](docs/display.png) | Choose Fill, Fit, Stretch or Center. Rotate, adjust speed from 0.1× to 4× and set brightness, contrast, saturation, hue and sharpness. Set wallpaper volume and auto-mute. Create a 720p or 1080p H.264 copy of a selected video. |
| [Playlists](docs/playlist.png) | Watch a local folder, order scenes in a playlist, match the Windows app theme or follow the day and night schedule. Set a rotation interval and shuffle. |
| [Schedule](docs/schedule.png) | Set local day and night times and optional separate weekend hours. An applied scene overrides them until the next switch. Resume schedule ends the override. |
| [App rules](docs/rules.png) | Pause on battery, in full screen, during focus or while selected apps have focus. Choose applications by name or browse to their executable. |
| [Glass clock](docs/clock.png) | Choose Glass, Cinema, Analog, Flip, Stack or Outline, with separate day and night faces and colors. Scale from 45% to 275%, constrained to the available screen. Adjust opacity, fonts, seconds, date, caption, secondary time zone, calendar visibility, position and shortcuts. |
| [Widgets](docs/widgets.png) | Choose from 55 widget types and five starter packs. Compare time zones, edit each card, drag unlocked headers and show widgets only during selected hours or on the right power source. |
| [Dynamic island](docs/island.png) | Configure five shapes, surface, motif, glow, size, position, reveal behavior, application exceptions and shortcuts. Use the real media, speaker and supported display brightness controls. |
| [Shell styles](docs/styles.png) | Combine six taskbar frames with six Start frames. Try automatic button spacing, a scene-linked accent or a custom tint. |
| [Taskbar & Start](docs/windows.png) | Preview a change on Windows, check the result, then apply or undo it. See [Windows controls](docs/WINDOWS.md) for build-specific behavior. |
| [Dock & launcher](docs/dock.png) | Pick from six dock shapes, adjust corners, tint, size, opacity and auto-hide. Style the separate VantaGlass launcher. |
| [Mouse pointers](docs/pointers.png) | Pick from eight original packs with 17 roles each. Set color, size and animation speed. The arrow, busy and working pointers have 12-frame animations. Try optional click ripples and movement trails. Apply temporarily or export .ani and .cur files. |
| [Lock & standby](docs/lock.png) | Choose motion, clock, dimming and idle delay. Sync a still, pick a video frame, refresh a slideshow or export a screen saver from the standalone app. |
| [Action wheel](docs/wheel.png) | Customize nine slots with app, folder and system shortcuts. Adjust radius, click or dwell behavior and delay. |
| [Live stats](docs/stats.png) | Select CPU, RAM, GPU, network, disk, power and time. Choose a layout, placement and refresh interval. Unavailable counters are identified. |
| [Focus board](docs/focus.png) | Add tasks with Enter, undo a deletion and run a 15–90 minute session. Show a desktop countdown, pause wallpaper motion and track completed sessions today. |
| [Settings](docs/settings.png) | Adjust battery behavior, enable sign-in or keyboard shortcuts, reload the desktop, manage looks and open the local preferences folder. |

![Wallpaper library and scene controls](docs/studio.png)

## Keyboard and launcher

Open **App library** to find Desktop shortcuts, Start menu items and supported Store apps. Type to search. Enter opens a selection, Ctrl+D toggles a pin, Ctrl+F shows the search field and F5 refreshes the catalog. The dock displays up to 16 pins, depending on button size and available space.

Enable global shortcuts in Settings. Hold **Ctrl + Alt** and press a key below while the desktop is active. The tray remains available if a combination is taken.

| Key | Action | Key | Action |
| --- | --- | --- | --- |
| Space | Action wheel | I | Island |
| P | Play or pause | M | Mute |
| Left or Right | Previous or next scene | A | App library |
| F | Focus board | V | Studio |
| L | Decorative standby | D | Dashboard |

**Standby is a visual display. Use Win + L for actual security.** Windows can use a still image or a slideshow, subject to device policy. The latest image stays after exiting. You can change it under Windows Settings → Personalization → Lock screen.

## Playback and compatibility

Midnight Sakura runs from 07:00 to 20:00 and Crimson Eclipse from 20:00 to 07:00 by default. Both are 18-second silent loops at 1920 × 1080 and 20 frames per second. Sakura Crossing is a still. Standard imports include PNG, JPEG, BMP and GIF. MP4, M4V, WMV, MOV, MKV, WebM and AVI depend on available Windows codecs. Local H.264 MP4 is recommended. Windows N may need the Media Feature Pack.

- Target system is Windows 11 x64 with Explorer, .NET Framework 4.8 and Windows media support. Choose the primary monitor, mirror a scene, span the desktop or set an alternate scene for secondary displays. Additional video surfaces use more resources.
- Half speed is the default on battery. Choose Pause or Still images only for less motion. The player masks the outermost video rows to reduce edge artifacts, recovers from a stalled decoder and can fall back to a poster. No screen recording is needed. For a missing desktop host, wait for Explorer and try Reload.
- The studio uses Windows playback and local shader adjustments. Codec support, playback rate, HDR, brightness, GPU counters and media transport vary by device. The optimizer produces a separate copy at up to the requested size, targeting 30 fps. A scene change fades in the new surface. There is no independent live frame-rate limiter or dual-stream crossfade.
- The six dock shapes and four launcher themes style **VantaGlass**. Clear, Frost and Tint request temporary native taskbar effects. Some Windows builds ignore or reset them. Changes saved in **Taskbar & Start** have their own undo controls. Check the [test report](docs/TEST-REPORT.md) before relying on a specific effect.

## Privacy and removal

Local settings and widget content are readable files in **%LOCALAPPDATA%\VantaGlass**. The app has no account or telemetry. App rules check the foreground executable name. The optional pointer trail and ripple use the current pointer position and left-button state without logging them. Auto-mute reads output level information. The studio does not record audio.

The optional weather widget sends a user-entered city to [Open-Meteo](https://open-meteo.com/) and uses the resulting coordinates for a forecast. Review the [provider terms](https://open-meteo.com/en/terms) before enabling it. Direct web imports contact the displayed HTTPS host after you click Download. Use media you have permission to use. A website link, redirect, login page or unsupported format may be refused. Files imported from disk remain in their original locations.

Web scenes store the address and a local preview in the current Windows profile. A saved site can connect whenever selected. Never use private links or credentials. Desktop packs can contain complete original media and metadata. Share only what you have permission to distribute.

Before removal, use **Stop styles** in Shell styles. Turn off sign-in, pointer startup and lock-picture sync. Restore your Windows pointer scheme and use **Taskbar & Start → Taskbar → Undo** for Windows changes you want to reverse. Choose **Exit and restore** before removing the EXE or extracted folder. Keep your preferences and original media if you might use them again. [Read the cleanup and recovery steps](docs/GUIDE.md#restore-windows-or-remove-vantaglass).

## Build and verify

On Windows 11 x64, open PowerShell at the root of a source checkout. The build uses the installed .NET Framework compiler and Windows metadata. The first build fetches a pinned Microsoft WebView2 SDK from NuGet and checks its SHA-256. The loader and interop library are embedded with the Microsoft notice. Find the notice in Browser wallpaper → SDK license.

~~~powershell
.\build.ps1 -Test
.\build\2.6.0\VantaGlass\VantaGlass.exe --test-controls | Out-Host
.\build\2.6.0\VantaGlass\VantaGlass.exe --test-videos | Out-Host
.\build\2.6.0\VantaGlass\VantaGlass.exe --test-effects | Out-Host
.\build\VantaGlass-2.6.0-win-x64.exe --test-standalone | Out-Host
.\build\VantaGlass-2.6.0-win-x64.exe --test-web | Out-Host
.\build.ps1 -Preview -Package
~~~

The tests use temporary files, synthetic data, private cursor handles and offscreen WPF layouts. The optional media checks use the local Windows decoder, thumbnail extractor and transcoder. A restricted session may prevent media access. The package command writes a single EXE, a portable ZIP and both SHA-256 files in **build**.

See the [source](https://github.com/teja-655/VantaGlass/tree/v2.6.0/src), [test suite](https://github.com/teja-655/VantaGlass/tree/v2.6.0/tests), [frame renderer and artwork guide](https://github.com/teja-655/VantaGlass/blob/v2.6.0/artwork/README.md) and [release workflow](https://github.com/teja-655/VantaGlass/blob/v2.6.0/.github/workflows/release.yml). The project is an independent C# and WPF implementation developed with AI assistance. The studio screenshots use demonstration data. [MIT](LICENSE) covers the original project code. The embedded Microsoft WebView2 SDK components carry their own terms. The [artwork terms](MEDIA.md) apply separately to the original AI-generated illustrations and custom motion renders.
