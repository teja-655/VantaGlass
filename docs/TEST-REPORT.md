# VantaGlass 2.3.0 · Windows test report

[Download the portable ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.3.0/VantaGlass-2.3.0-win-x64.zip) · [Release and checksum](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0) · [User guide](GUIDE.md) · [Windows controls and recovery](WINDOWS.md) · [Control coverage](control-checks.md)

[Set up a second PC](DESKTOP.md) · [Comparison with Lite Wallpaper](COMPARISON.md) · [Previous release report](https://github.com/teja-655/VantaGlass/blob/v2.2.0/docs/TEST-REPORT.md)

## What led to this update

A second PC showed a separate decorative layer instead of the expected Windows transparency. The wallpaper needed an extra click, the clock could be difficult to find and the island controls were unreliable. Version 2.3 keeps the extra dock, remote and frames off on a new profile. It separates standalone playback from a direct connection to the original Lite Wallpaper app for native materials.

**Scope of evidence.** Live tests used one Windows 11 x64 laptop. The affected second computer was unavailable. A test on one screen cannot establish startup speed, rendering quality or battery life on another.

## Live observations in 2.3

| Test | Outcome |
| --- | --- |
| Existing desktop | The setup screen detected the running Lite Wallpaper 4.1.3 installation. Refresh returned attached for both the Windows taskbar and Start, using Smooth and Bento. No additional dock was active. |
| Material drafts | Clear both staged Clear and Crystal. Verified the Start tab, current corner value, size and selectable designs. The live Lite profile was left alone. Applying a different pair to the real engine and restoring it still need an authorized live check. |
| Island | An early build reported that Windows was busy and silently hid the window on a manual request. After the fix, Show island opened the actual expanded top-center surface. Verified time, battery, media transport, timeline and shortcut controls visually. No active media or system volume was changed. |
| Quick controls | The same visibility condition hid the temporary remote. After the fix, Open remote displayed a compact media remote on the lower right. The optional dock and pin setting stayed off. |
| Video | Both supplied 1920 × 1080 videos opened muted and advanced on the laptop’s Windows decoder. The test used local media without replacing the running desktop. |
| Processing | Color, sharpening, rotation, fit, reset, animated GIF motion and pause, thumbnail and an 18-second 1280 × 720 conversion passed. The source video checksum stayed unchanged. |
| Original installer | The GitHub release download matched the expected digest. An attempted in-app save failed in Windows Attachment Services during development. The shipped flow uses the default browser and an explicit local Check installer action. No third-party installation was run for this test. |

![Desktop setup using demonstration data](setup.png)

## Automated checks on the release source

- **1,004 general checks** passed. Includes page layouts, clock and wallpaper recovery, background poster preparation, theme validation, rendered edges, native Windows rollback with simulated profiles, folder sources, widget rules and Quick controls.
- **670 editor assertions** passed across 18 pages. The harness raised 530 button events, tested 82 slider endpoints and made 15 text edits. See [editor coverage](control-checks.md).
- Fresh preferences start with the additional dock, remote and borders disabled. Tests covered scene selection, scheduled override expiry, the new installer entry points and rejection of an incorrect installer file. The appearance tests used synthetic data to check both style catalogs, preserving unrelated choices, undo and refusing conflicting changes. They did not install Lite, send appearance commands or perform a reboot.

To repeat the local checks from an extracted release folder on Windows, use PowerShell with a working Windows media stack.

~~~powershell
.\VantaGlass.exe --self-test | Out-Host
.\VantaGlass.exe --test-controls | Out-Host
.\VantaGlass.exe --test-videos | Out-Host
.\VantaGlass.exe --test-effects | Out-Host
~~~

The [release workflow](https://github.com/teja-655/VantaGlass/actions/workflows/release.yml) runs the first two checks on Windows. The two media modes run separately.

## Limits

- Real Lite styles require its separate installation and running engine. They depend on the Windows build and other desktop tools. Only the read path was verified against the live engine. The standalone app still has its own original desktop features and does not reproduce all of Lite.
- Standalone wallpaper placement behind icons, clock recovery after a real Explorer restart, boot timing, multiple physical displays, hardware brightness and media commands require further device tests. The current desktop was preserved.
- No private desktop screenshots, profiles or third-party executables ship in this release. The editor screenshots are generated with demonstration data. The ZIP is unsigned. Check its SHA-256 before opening it.
- If a duplicate layer appears, turn off the optional dock and Shell styles. In Desktop setup, use Undo Lite for the last applied Lite pair. The Windows settings page has a separate undo. See [recovery](DESKTOP.md#separate-controls-and-recovery).

## Historical Windows checks

These earlier observations cover the VantaGlass frames and Windows preferences. They do not test the new Lite connection.

## What was checked live in 2.2

| Area | Observation | What to try on your PC |
| --- | --- | --- |
| Taskbar size | Selected Small in Windows Settings and restored Default. In VantaGlass, staged one change and used Preview 30 s. The Windows taskbar size value changed from 0 to 1. Restore now returned it to 0. The editor reported one restored setting. | Use a supported horizontal taskbar. Check the size in Windows Settings after reopening that page. |
| Start | Confirmed Automatic, Pinned Show and All apps Show in the native editor after the taskbar trial. The system profile agreed. | Use the Start menu tab to stage edits. Use Preview before Apply. |
| Midnight | The crimson Halo followed the main Start panel. The final preview also framed the adjacent phone panel with Companion panel set to Auto. Islands followed the revealed bar. | Choose Midnight, open the Start menu tab, select Companion panel → Auto, then Try 45 s and open Start. |
| Fjord | A blue shelf and corner brackets were visible during development. | Choose Fjord for a thin edge independent of the taskbar button count. |
| Petal | Manual Tiles and Orbit appeared on the actual surfaces. Windows covered most of the tiles. A second pass showed the new short highlights above the icons. | For a comparable 21-button row, try 60% span, −9% offset and 21 tiles. Adjust to your own row. |
| Hide and restore | After dismissing Start and letting the bar hide, the editor returned to waiting. Both End trial and timed expiry restored the previous off state. | Exit and restore removes running frames. Stop styles keeps them off at next launch. |

The application screenshot below is generated from sample data. No live captures of the laptop, account details or pinned apps are included.

![Shell styles with a sample layout](styles.png)

## Native preferences carried forward from 2.1

The [previous live report](https://github.com/teja-655/VantaGlass/blob/v2.1.0/docs/TEST-REPORT.md) records the following 14 preference trials on Windows 11 26H2, build 26300.10253. Those rows are historical evidence. The 2.2 automation rechecked all 34 choices in the draft editor and simulated profile. This release did not repeat every write to the live profile. A readback means Windows returned the saved preference. It does not guarantee an immediate visual update.

| Control | Trial choice | Evidence and restoration |
| --- | --- | --- |
| Alignment | Left | Profile readback. Returned to Windows default. |
| Auto-hide | Off | Explorer app bar state read back. Returned to On. |
| Search | Icon | Windows Settings showed Search icon only. Returned to Box. |
| Task View | Hide | Windows Settings showed Off. Removed the trial override. |
| Combine buttons | When full | Windows Settings showed When taskbar is full. Removed the trial override. |
| Badges | Off | Returned to On. No app notification was generated to trigger a badge. |
| Flashing | Off | Returned to On. No attention alert was forced. |
| Show desktop corner | Off | Removed the trial override. The corner was not clicked. |
| Start size | Large | Windows Settings showed Large. Also inspected Small directly in Windows. Verified Automatic after restoration. |
| Pinned | Hide | Windows Settings showed Off while All stayed on. Returned to Show. |
| All apps | Hide | Kept the change during the Apply test, then used Undo. Windows Settings confirmed All was on afterward. |
| Windows mode | Light | Read back the light system setting, then restored Dark. The app-mode preference was left alone. |
| Transparency | Off | Windows Settings showed Off. Undo restored On. |
| Use accent color | On | Windows Settings showed the accent enabled for Start and taskbar. Undo restored Off. The selected accent hue stayed unchanged. |

The earlier live run also checked timed restoration of eight changes, Apply followed by Undo, the empty menu guard and links to Windows personalization settings. The new Compact, Library, Focus and Accent presets were verified as drafts. They were not committed on the laptop.

For [issue reports](https://github.com/teja-655/VantaGlass/issues), include the Windows build, display scale, player and version, selected control, expected behavior and actual result. Remove account names, paths and private content.
