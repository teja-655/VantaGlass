# VantaGlass

A dark desktop studio for Windows 11. Schedule a pair of moving landscapes, blend a glass clock into the scene and reach your apps or music controls without leaving the desktop.

**[Download for Windows x64](https://github.com/teja-655/VantaGlass/releases/latest)** · [First launch](#first-launch) · [Customize](#customize-your-desktop) · [Build from source](#build-from-source)

![VantaGlass desktop studio with the Crimson Eclipse wallpaper](docs/studio.png)

## First launch

1. Choose **VantaGlass-1.0.0-win-x64.zip** in the release assets. This is a portable, unsigned build. Windows may show a publisher warning. Review the source or build it yourself if you prefer. The release includes a SHA-256 checksum.
2. Right-click the ZIP, choose **Extract All** and keep the folder in a permanent location. Open **VantaGlass.exe** beside the **media** and **looks** folders. No administrator account or separate wallpaper app is required.
3. Click a scene and use **Preview** to watch it inside the studio. Your first launch opens with the desktop off. Exit other wallpaper players before starting the desktop. Avoid using two taskbar or pointer managers together.
4. **Start desktop** follows the schedule. **Start with this scene** shows your selection until the next switch. Minimize the studio to see the result. Close it while the desktop is running to keep the tray icon.
5. To run automatically, turn on **Settings → Start at sign-in** after choosing a permanent location. Use **Stop desktop** for a break. Right-click the tray icon and choose **Exit and restore** to leave the app entirely.

The included scene pair uses local time. Midnight Sakura plays from 07:00 to 20:00 and Crimson Eclipse from 20:00 to 07:00. Both are silent 18-second loops at 1920 × 1080 and 20 frames per second. Sakura Crossing is a static alternative.

## Customize your desktop

| Open | Try this |
| --- | --- |
| [Wallpapers](docs/studio.png) | Select a scene and apply it temporarily. Import a local MP4, M4V or WMV with a matching still, or choose a PNG, BMP or JPEG. Keep the originals in place. Removing a scene removes only its link. |
| [Schedule](docs/schedule.png) | Use the arrows on the day and night cards to cycle through scenes. Enter times in 24-hour format, optionally add weekend hours, then select **Save hours**. **Resume schedule** ends an override early. |
| [Glass clock](docs/clock.png) | Drag the clock, click the time for a calendar, or right-click to open Studio. Pick a size and accent or follow the scene. Enable a small CPU, RAM and battery monitor on the right. |
| [Island & taskbar](docs/island.png) | Hover over the top strip or click **Show island**. See the current media session, adjust system volume, open Display settings or jump to apps, focus and the wheel. Choose a glass or solid surface. |
| [Mouse pointers](docs/pointers.png) | Apply a temporary seven-role set or export multi-size .cur files. Choose **Restore** to reload your saved scheme. For permanent changes, save a scheme yourself in Mouse Properties. |
| [Focus board](docs/focus.png) | Add tasks with Enter, mark them done and undo a removal. Start a 15–90 minute session. The clock shows the countdown and the wallpaper can automatically pause. Completed sessions reset daily. |
| [Settings](docs/settings.png) | Tune power use, control sign-in and shortcuts, sync a still lock picture and save or load a look. Choose the inactivity timeout for decorative standby. |

![Expanded island with volume, media transport and shortcuts in the studio preview](docs/island.png)

### Make it yours in one step

Open **Settings → Your data → Load look** and select a file from the included **looks** folder.

- **Crimson Hours** uses both live scenes, a 24-hour glass clock, an expandable island and a floating dock.
- **Quiet Glass** keeps motion off, scales the clock to 75%, uses a pearl accent and starts weekends later.

Use **Save look** to make a shareable .vglass file. It carries built-in scene IDs, schedule times, color and widget choices. It omits personal files, task text, pins, startup preferences and Windows permissions. Custom scene slots are replaced with their bundled defaults after confirmation. Applying a look ends any manual scene override. Existing lock sync, if turned on, follows the new schedule.

### App library and action wheel

The library picks up visible Desktop shortcuts, Start menu items and supported Store apps in the background. Search, press Enter to launch or press **Ctrl+D** to pin. A floating dock can show up to twelve pins. The library leaves files and shortcuts where they are.

Optional global shortcuts work while the desktop is running. The tray remains available if another program owns a combination.

| Shortcut | Action |
| --- | --- |
| Ctrl + Alt + Space | Open the nine-action wheel near the pointer |
| Ctrl + Alt + I | Expand or collapse the island |
| Ctrl + Alt + P | Pause or resume wallpaper playback |
| Ctrl + Alt + L | Show decorative standby |
| Win + L | Lock Windows using the built-in security screen |

**Standby is visual only.** Move the mouse or press a key to leave it. Windows handles sign-in and security. The optional lock screen feature applies a still picture through Windows after confirmation. The last picture stays in place after exit. You can change it under **Windows Settings → Personalization → Lock screen**.

## Performance and compatibility

- Target system is Windows 11 x64 with Explorer, .NET Framework 4.8 and Windows media support. Live wallpaper covers the primary monitor. Windows N editions may need the Media Feature Pack. Use a local H.264 MP4 for the most predictable playback.
- Half speed on battery is the default. **Pause** reduces playback further. **Still images only** skips the desktop video decoder. Playback also pauses for sleep, session lock and an app covering the work area. Actual energy use depends on the device.
- A small video overscan hides the outermost decoder rows. The player detects stalled playback, retries and can fall back to the poster. **Reload** recreates the wallpaper surface. Windows desktop hosting is version-dependent. If the app reports an unavailable host, wait until Explorer is ready and reload.
- **Clear**, **Frost** and **Tint** request temporary effects from Explorer. Some Windows 11 builds ignore or reset them. Use the floating dock for a consistent independent surface. VantaGlass leaves the Start menu and Explorer files intact.
- Media controls depend on player support. Volume changes affect the Windows output device. The island hides during supported full-screen and presentation states. The cursor set is static and uses three sizes, 32, 48 and 64 pixels.
- VantaGlass is an independent implementation. It does not import settings from other wallpaper tools or attempt to replace every shell extension, third-party widget, animated cursor pack or player backend.

## Privacy and removal

Preferences, local media references, pins and tasks are stored as readable JSON under **%LOCALAPPDATA%\VantaGlass**. The app has no account, advertising or telemetry. It reads desktop shortcuts and Windows media information locally for the relevant features. Opening an internet shortcut may open your browser.

To remove it, switch off sign-in startup, restore temporary pointers, select **Windows** for the taskbar, then **Exit and restore**. Delete the extracted folder when finished. You can keep the preferences for later. Exported pointers are separate. If you used them in a Windows scheme, switch to another scheme before removing the files. A Windows lock picture and any scheme you saved in Windows persist until you change them.

## Build from source

On Windows 11 x64, open PowerShell at the project root. The build uses the installed .NET Framework compiler and Windows metadata. No package restore is needed.

~~~powershell
.\build.ps1 -Test
.\build\VantaGlass\VantaGlass.exe --test-videos | Out-Host
.\build.ps1 -Preview -Package
~~~

The first command compiles the app and runs isolated policy, scheduling, storage, pointer, theme and layout checks. The optional second command verifies that both silent videos advance in the local Windows decoder. The last command renders seven studio screenshots from sample data and creates the portable ZIP and checksum in **build**. These checks leave the active desktop alone.

The source lives in [src](src). [Tests](tests) cover local behavior. The [artwork guide](artwork/README.md) explains the frame renderer, motion controls and icon generator. A tagged v1.0.0 build publishes the Windows package using [GitHub Actions](.github/workflows/release.yml).

## Credits and reuse

VantaGlass was developed as an original C# and WPF project with AI assistance. It includes original AI-generated illustrations, custom procedural animation and drawn cursor shapes. The studio screenshots use demonstration data.

[MIT license](LICENSE) for the code and [separate artwork terms](MEDIA.md) for bundled scenes.
