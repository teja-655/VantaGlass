# VantaGlass 2.3.0

Build a day and night desktop on Windows 11 x64. Pair a large clock with a moving wallpaper, keep your apps in one launcher and adjust the Windows taskbar and Start menu.

**[Download the Windows ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.3.0/VantaGlass-2.3.0-win-x64.zip)** · [SHA-256 checksum](https://github.com/teja-655/VantaGlass/releases/download/v2.3.0/VantaGlass-2.3.0-win-x64.zip.sha256) · [Release page](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0)

[Full guide](docs/GUIDE.md) · [Windows controls](docs/WINDOWS.md) · [Test report](docs/TEST-REPORT.md) · [Control checks](docs/control-checks.md) · [All 18 editors](#explore-all-18-editors) · [Edit the source](docs/GUIDE.md#edit-the-source)

[Shell styles](docs/STYLES.md) · [Comparison with Lite Wallpaper](docs/COMPARISON.md)

## Choose the right desktop

**Want the real Lite Wallpaper taskbar and Start menu?** Open **Desktop setup**. Choose **Get Lite Wallpaper** on a new PC or **Refresh** if the official app is already running. Select **Clear both → Apply in Lite** for Clear and Crystal, or **Midnight Glass** for Smooth and Bento. Use **Undo Lite** to restore the last pair. [Setup, compatibility and recovery](docs/DESKTOP.md).

![Choosing the desktop engine and editing native styles](docs/setup.png)

This is an optional connection to [Lite Wallpaper by HM-dev3](https://github.com/HM-dev3/lite-wallpaper). It requires the separate app, installed in the default location. Open its full editor for the original island, wallpapers, widgets and other Lite features. VantaGlass does not include or rebrand Lite’s binaries. The two standalone players differ.

**Want VantaGlass on its own?** Choose **VantaGlass wallpapers**, then click a live scene. Use **Browse** to inspect scenes before applying them. The extra dock, remote and decorative frames start off. Avoid running two wallpaper players or two taskbar managers.

## What's new in 2.3

- A first-launch setup page with six Lite taskbar materials, six Start materials, matching pairs, sliders, live attachment status and last-pair undo.
- One-click wallpaper selection, background preparation, poster fallback during video startup and recovery when Explorer takes time to initialize.
- Clock placement above the desktop icon host, resynchronization after Show Desktop and clock edits without restarting unrelated widgets.
- An updated island with a Cinema preset, media artwork, supported seeking, and shortcut, desktop and settings groups.
- Optional **Quick controls** in Dock & launcher. Open a small temporary media remote or pin it deliberately. It does not replace the taskbar.

## Windows and desktop tools

**Shell styles** draws click-through frames around the Windows taskbar and Start menu. Choose a matched pair, try it for 45 seconds and fine-tune the color, glow, corners and spacing. Optional accents follow the foreground File Explorer window and supported shell panels. Windows keeps its buttons, layout and blur. VantaGlass draws in its own windows and runs no styling code inside Explorer. [See how the frames work](docs/STYLES.md).

![Shell styles preview with a taskbar frame and matching Start frame](docs/styles.png)

**Folder rotation** watches a local folder for wallpapers and can include subfolders. **Widgets** now includes a three-zone meeting planner, five starter packs and per-widget rules for local hours and power source.

**Taskbar & Start** offers 15 Windows preferences, including a smaller taskbar on supported builds. The editor works with the VantaGlass desktop off. Choose a change and try the 30-second preview. Let the countdown expire to go back, or use **Apply** to keep your choices. Saved Windows changes can persist after you exit. Use **Undo** on the same page to reverse them. [See the supported settings and limits](docs/WINDOWS.md).

**Dock & launcher** styles the optional VantaGlass app strip and library. Your Windows pins stay in place.

![Taskbar and Start editor with controls for Windows](docs/windows.png)

## Start here

1. Download **VantaGlass-2.3.0-win-x64.zip** and its checksum. The app is portable and unsigned. Windows may display a publisher warning. [Check the download](docs/GUIDE.md#download-and-check-the-app) before opening it.
2. Right-click the ZIP, choose **Extract All**, and open **VantaGlass.exe**. Keep the media and looks folders beside it. Move the extracted folder to a permanent location before enabling sign-in.
3. Choose one engine on **Desktop setup**. The following controls apply to the standalone VantaGlass desktop. Open **Glass clock → Edit full screen**. Try Day and Night, drag the time and use the wheel or the + and − buttons to resize it. Save the layout, or press Esc to discard changes.
4. **Clock only** places the clock over your existing wallpaper. **Start desktop** runs the desktop tools together. To keep a separate wallpaper player, turn off **Settings → Wallpaper player** first or accept the tools-only prompt. Avoid running two taskbar or cursor managers together.
5. Minimize the studio to see the result. Click the desktop clock for the calendar, drag to reposition it or right-click it to reopen settings. Close the studio while an effect runs to keep its tray icon.
6. Use **Stop desktop** to stop the suite. If Clock only was enabled independently, switch it off on the clock page. **Exit and restore** in the tray ends the session and releases temporary effects.

![Choose a large clock and customize day and night independently](docs/clock.png)

### Three ready-made looks

Go to **Settings → Your data → Load look**. Choose **Midnight Glass** for the large glass day clock, deep crimson night clock, Aurora island and grouped app dock. **Crimson Hours** pairs two silent live scenes with a 24-hour clock. **Quiet Glass** uses still images, a small pearl clock and later weekend hours.

Use **Save look** to make a .vglass file. Version 2 includes clock faces, sizes, colors, built-in scene IDs, schedule, island styling, named shortcuts and dock preferences. It leaves out local media paths, captions, widget data, app targets, tasks, pins and system permissions. Custom scene slots fall back to included art with confirmation. Importing a look ends manual scene overrides and resumes a scheduled pair. Existing lock sync will follow the new schedule.

## Explore all 18 editors

| Editor | What to try |
| --- | --- |
| [Desktop setup](docs/setup.png) | Connect a separately installed Lite engine or choose standalone playback. [Setup guide](docs/DESKTOP.md). |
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
| [Lock & standby](docs/lock.png) | Pick four clock designs, a fixed scene or the current scene, video or still standby, dimming and an idle timer. Confirm separately to synchronize a Windows lock picture. |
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
| L | Decorative standby | Win + L by itself | Secure Windows lock |

**Standby is a visual display. Use Win + L for actual security.** The Windows lock image is a still and may be restricted by your edition or policy. The latest image stays after exiting. You can change it under Windows Settings → Personalization → Lock screen.

## Playback and compatibility

Midnight Sakura runs from 07:00 to 20:00 and Crimson Eclipse from 20:00 to 07:00 by default. Both are 18-second silent loops at 1920 × 1080 and 20 frames per second. Sakura Crossing is a still. Standard imports include PNG, JPEG, BMP and GIF. MP4, M4V, WMV, MOV, MKV, WebM and AVI depend on available Windows codecs. Local H.264 MP4 is recommended. Windows N may need the Media Feature Pack.

- Target system is Windows 11 x64 with Explorer, .NET Framework 4.8 and Windows media support. Choose the primary monitor, mirror a scene, span the desktop or set an alternate scene for secondary displays. Additional video surfaces use more resources.
- Half speed is the default on battery. Choose Pause or Still images only for less motion. The player masks the outermost video rows to reduce edge artifacts, recovers from a stalled decoder and can fall back to a poster. No screen recording is needed. For a missing desktop host, wait for Explorer and try Reload.
- The studio uses Windows playback and local shader adjustments. Codec support, playback rate, HDR, brightness, GPU counters and media transport vary by device. The optimizer produces a separate copy at up to the requested size, targeting 30 fps. A scene change fades in the new surface. There is no independent live frame-rate limiter or dual-stream crossfade.
- The six dock shapes and four launcher themes style **VantaGlass**. Clear, Frost and Tint request temporary native taskbar effects. Some Windows builds ignore or reset them. Changes saved in **Taskbar & Start** have their own undo controls. Check the [test report](docs/TEST-REPORT.md) before relying on a specific effect.

## Privacy and removal

Local settings and widget content are readable files in **%LOCALAPPDATA%\VantaGlass**. The app has no account or telemetry. App rules check the foreground executable name. The optional pointer trail and ripple use the current pointer position and left-button state without logging them. Auto-mute reads output level information. The studio does not record audio.

The optional weather widget sends a user-entered city to [Open-Meteo](https://open-meteo.com/) and uses the resulting coordinates for a forecast. Review the [provider terms](https://open-meteo.com/en/terms) before enabling it. Direct web imports contact the displayed HTTPS host after you click Download. Use media you have permission to use. A website link, redirect, login page or unsupported format may be refused. Files imported from disk remain in their original locations.

To revert a native Lite pair, use **Desktop setup → Undo Lite** while its runtime is running. Lite stays installed and keeps its own settings. Before removal, use **Stop styles** in Shell styles. Turn off sign-in, pointer startup and lock-picture sync. Restore your Windows pointer scheme and use **Taskbar & Start → Undo** for Windows changes you want to reverse. Choose **Exit and restore** before removing the extracted folder. Keep your preferences and original media if you might use them again. [Read the cleanup and recovery steps](docs/GUIDE.md#restore-windows-or-remove-vantaglass).

## Build and verify

On Windows 11 x64, open PowerShell at the root of a source checkout. The build uses the installed .NET Framework compiler and Windows metadata.

~~~powershell
.\build.ps1 -Test
.\build\2.3.0\VantaGlass\VantaGlass.exe --test-controls | Out-Host
.\build\2.3.0\VantaGlass\VantaGlass.exe --test-videos | Out-Host
.\build\2.3.0\VantaGlass\VantaGlass.exe --test-effects | Out-Host
.\build.ps1 -Preview -Package
~~~

The tests use temporary files, synthetic data, private cursor handles and offscreen WPF layouts. The optional media checks use the local Windows decoder, thumbnail extractor and transcoder. A restricted session may prevent media access. The package command writes a portable ZIP and SHA-256 file in **build**.

See the [source](https://github.com/teja-655/VantaGlass/tree/v2.3.0/src), [test suite](https://github.com/teja-655/VantaGlass/tree/v2.3.0/tests), [frame renderer and artwork guide](https://github.com/teja-655/VantaGlass/blob/v2.3.0/artwork/README.md) and [release workflow](https://github.com/teja-655/VantaGlass/blob/v2.3.0/.github/workflows/release.yml). The project is an independent C# and WPF implementation developed with AI assistance. The studio screenshots use demonstration data. [MIT](LICENSE) covers the code. The [artwork terms](MEDIA.md) apply separately to the original AI-generated illustrations and custom motion renders.
