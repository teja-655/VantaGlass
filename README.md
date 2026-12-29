# VantaGlass 2.0

A Windows desktop studio with large glass clocks, moving wallpapers, a widget library and a customizable island for music and shortcuts. Built in C# and WPF for Windows 11 x64.

**[Download the Windows ZIP](https://github.com/teja-655/VantaGlass/releases/latest)** · [See the studio](#explore-all-15-editors) · [Build it yourself](#build-and-verify)

![Choose a large clock and customize day and night independently](docs/clock.png)

## Start here

1. Download **VantaGlass-2.0.0-win-x64.zip** from the release assets. It is a portable, unsigned build. Windows may display a publisher warning. A SHA-256 checksum is included on the release page.
2. Right-click the ZIP, choose **Extract All**, and open **VantaGlass.exe**. Keep the media and looks folders beside it. Move the extracted folder to a permanent location before enabling sign-in.
3. Open **Glass clock → Edit full screen**. Try Day and Night, drag the time and use the wheel or the + and − buttons to resize it. Save the layout, or press Esc to discard changes.
4. **Clock only** places the clock over your existing wallpaper. **Start desktop** runs the desktop tools together. To keep a separate wallpaper player, turn off **Settings → Wallpaper player** first or accept the tools-only prompt. Avoid running two taskbar or cursor managers together.
5. Minimize the studio to see the result. Click the desktop clock for the calendar, drag to reposition it or right-click it to reopen settings. Close the studio while an effect runs to keep its tray icon.
6. Use **Stop desktop** to stop the suite. If Clock only was enabled independently, switch it off on the clock page. **Exit and restore** in the tray ends the session and releases temporary effects.

### Three ready-made looks

Go to **Settings → Your data → Load look**. Choose **Midnight Glass** for the large glass day clock, deep crimson night clock, Aurora island and grouped app dock. **Crimson Hours** pairs two silent live scenes with a 24-hour clock. **Quiet Glass** uses still images, a small pearl clock and later weekend hours.

Use **Save look** to make a .vglass file. Version 2 includes clock faces, sizes, colors, built-in scene IDs, schedule, island styling, named shortcuts and dock preferences. It leaves out local media paths, captions, widget data, app targets, tasks, pins and system permissions. Custom scene slots fall back to included art with confirmation. Importing a look ends manual scene overrides and resumes a scheduled pair. Existing lock sync will follow the new schedule.

## Explore all 15 editors

| Editor | What to try |
| --- | --- |
| [Wallpapers](docs/studio.png) | Drag several local files into Studio, use Import, or enter a direct HTTPS media URL. Filter, search, favorite, pin, reorder and preview scenes. Removing an import removes its link only. |
| [Display & audio](docs/display.png) | Choose Fill, Fit, Stretch or Center. Rotate, adjust speed from 0.1× to 4× and set brightness, contrast, saturation, hue and sharpness. Set wallpaper volume and auto-mute. Create a 720p or 1080p H.264 copy of a selected video. |
| [Playlists](docs/playlist.png) | Order scenes, choose a rotation interval, shuffle or match the light and dark Windows app theme. |
| [Schedule](docs/schedule.png) | Set local day and night times and optional separate weekend hours. An applied scene overrides them until the next switch. Resume schedule ends the override. |
| [App rules](docs/rules.png) | Pause on battery, in full screen, during focus or while selected apps have focus. Choose applications by name or browse to their executable. |
| [Glass clock](docs/clock.png) | Choose Glass, Cinema, Analog, Flip, Stack or Outline, with separate day and night faces and colors. Scale from 45% to 275%, constrained to the available screen. Adjust opacity, fonts, seconds, date, caption, secondary time zone, calendar visibility, position and shortcuts. |
| [Widgets](docs/widgets.png) | Browse 54 widget types in six groups. Add multiple copies, customize each, drag unlocked headers and hide or remove individual widgets. Try notes, progress, weather, countdowns, habits, a calculator, photos or live system information. |
| [Dynamic island](docs/island.png) | Configure five shapes, surface, motif, glow, size, position, reveal behavior, application exceptions and shortcuts. Use the real media, speaker and supported display brightness controls. |
| [Taskbar & Start](docs/dock.png) | Pick from six independent dock shapes, adjust corners, tint, size, opacity and auto-hide. Style the VantaGlass launcher and choose an optional native taskbar effect. |
| [Mouse pointers](docs/pointers.png) | Pick from eight original packs with 17 roles each. Set color, size and animation speed. The arrow, busy and working pointers have 12-frame animations. Try optional click ripples and movement trails. Apply temporarily or export .ani and .cur files. |
| [Lock & standby](docs/lock.png) | Pick four clock designs, a fixed scene or the current scene, video or still standby, dimming and an idle timer. Confirm separately to synchronize a Windows lock picture. |
| [Action wheel](docs/wheel.png) | Customize nine slots with app, folder and system shortcuts. Adjust radius, click or dwell behavior and delay. |
| [Live stats](docs/stats.png) | Select CPU, RAM, GPU, network, disk, power and time. Choose a layout, placement and refresh interval. Unavailable counters are identified. |
| [Focus board](docs/focus.png) | Add tasks with Enter, undo a deletion and run a 15–90 minute session. Show a desktop countdown, pause wallpaper motion and track completed sessions today. |
| [Settings](docs/settings.png) | Adjust battery behavior, enable sign-in or keyboard shortcuts, reload the desktop, manage looks and open the local preferences folder. |

![Wallpaper library and scene controls](docs/studio.png)

## Keyboard and launcher

Open **App library** to find Desktop shortcuts, Start menu items and supported Store apps. Type to search. Enter opens a selection, Ctrl+D toggles a pin, Ctrl+F shows the search field and F5 refreshes the catalog. The dock displays up to twelve pins.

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
- The six dock shapes and four launcher themes style **VantaGlass**. Windows controls its native Start menu, Explorer and system panels. Clear, Frost and Tint request temporary native taskbar effects. Some Windows builds ignore or reset them. The app leaves shell processes and the Windows sign-in interface intact.

## Privacy and removal

Local settings and widget content are readable files in **%LOCALAPPDATA%\\VantaGlass**. The app has no account or telemetry. App rules check the foreground executable name. The optional pointer trail and ripple use the current pointer position and left-button state without logging them. Auto-mute reads output level information. The studio does not record audio.

The optional weather widget sends a user-entered city to [Open-Meteo](https://open-meteo.com/) and uses the resulting coordinates for a forecast. Review the [provider terms](https://open-meteo.com/en/terms) before enabling it. Direct web imports contact the displayed HTTPS host after you click Download. Use media you have permission to use. A website link, redirect, login page or unsupported format may be refused. Files imported from disk remain in their original locations.

For removal, turn off sign-in and pointer startup, restore the Windows pointer scheme and native taskbar, then choose **Exit and restore**. Remove the extracted folder. Keep your preference folder to reuse it or remove it separately when you no longer need the data. Windows choices you saved manually and exported pointers have their own lifetime.

## Build and verify

On Windows 11 x64, open PowerShell at the root of a source checkout. The build uses the installed .NET Framework compiler and Windows metadata.

~~~powershell
.\\build.ps1 -Test
.\\build\\2.0.0\\VantaGlass\\VantaGlass.exe --test-videos | Out-Host
.\\build\\2.0.0\\VantaGlass\\VantaGlass.exe --test-effects | Out-Host
.\\build.ps1 -Preview -Package
~~~

The tests use temporary files, synthetic data, private cursor handles and offscreen WPF layouts. The optional media checks use the local Windows decoder, thumbnail extractor and transcoder. A restricted session may prevent media access. The package command writes a portable ZIP and SHA-256 file in **build**.

See the [source](src), [test suite](tests), [frame renderer and artwork guide](artwork/README.md) and [release workflow](.github/workflows/release.yml). The project is an independent C# and WPF implementation developed with AI assistance. The studio screenshots use demonstration data. [MIT](LICENSE) covers the code. The [artwork terms](MEDIA.md) apply separately to the original AI-generated illustrations and custom motion renders.
