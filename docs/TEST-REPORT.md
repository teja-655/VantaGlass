# VantaGlass 2.2.0 · Windows test report

[Download the portable ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.2.0/VantaGlass-2.2.0-win-x64.zip) · [Release and checksum](https://github.com/teja-655/VantaGlass/releases/tag/v2.2.0) · [User guide](GUIDE.md) · [Windows controls and recovery](WINDOWS.md) · [Control coverage](control-checks.md)

[How to use Shell styles](STYLES.md) · [Comparison with Lite Wallpaper](COMPARISON.md) · [Edit and build the source](GUIDE.md#edit-the-source)

## Result

VantaGlass 2.2 adds **Shell styles** for live decoration and expands **Taskbar & Start** to 15 Windows preferences. These work with the VantaGlass wallpaper player off. The studio also adds watched folders, conditional widgets, five widget packs and a three-zone meeting planner.

On a Windows 11 x64 laptop, the live trial showed colored outlines on the open Start menu, a separate phone panel and the visible taskbar. Windows was set to hide the taskbar automatically. The trial disappeared on expiry, and ending a trial manually also worked. The native taskbar size trial went from **Default → Small → Default**. Start remained **Automatic** with **Pinned** and **All apps** shown. Lite Wallpaper runtime 4.0.6 remained active. No permanent style was selected on the laptop.

**Important limit.** Windows still draws its own menus, buttons and blur. It can hide the center of the frames. On the test laptop, Auto could not reliably identify the app row. The editor used the manual spacing fallback. The visual trial confirmed placement on this screen. It cannot establish pixel-perfect alignment across different desktop configurations.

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

## Reproducible checks

| Check | Result | Scope |
| --- | --- | --- |
| Self-test | 743 checks passed | Includes 17 studio layouts, scenes, looks, clock and schedule, widget rendering, playback rules, cursor behavior, the native preference journal and both suites below. |
| Shell styles | 82 checks included above | Frame pixel and transparency checks, all six pairs, horizontal and vertical bars, simulated button positions, hidden taskbars, full-monitor Start hosts and neighboring panels. |
| Watched folders | 43 checks included above | Temporary fixtures for filtering, nested folders, poster pairing, limits, cancellation, fallback, power rules and lock picture selection across schedule boundaries. |
| Studio controls | 610 assertions passed | 485 routed button clicks, 72 slider endpoints and 15 text edits in 17 editors. See the [per-editor coverage](control-checks.md). |
| Playback | Both bundled videos passed | Windows decoded each 1920 × 1080 clip with audio muted. Both playback positions advanced. |
| Media processing | Passed | Color, sharpening, rotation, fit, reset, GIF motion and pause, thumbnail extraction and an 18-second conversion to 1280 × 720. The source video checksum stayed unchanged. |

From the extracted ZIP, open PowerShell in the folder containing VantaGlass.exe and run one check at a time. A successful check returns exit code zero.

~~~powershell
.\VantaGlass.exe --self-test | Out-Host
.\VantaGlass.exe --test-controls | Out-Host
.\VantaGlass.exe --test-videos | Out-Host
.\VantaGlass.exe --test-effects | Out-Host
~~~

The [release workflow](https://github.com/teja-655/VantaGlass/actions/workflows/release.yml) runs the first two checks on Windows before creating a ZIP. The last two require a working Windows media stack and were run separately on the laptop.

## Issues found and fixes

- **Start appeared to occupy a whole monitor.** Some builds use a transparent host. VantaGlass measures the smaller main column and accounts for search and footer rows. If the menu cannot be located, the frame is skipped.
- **The phone card exposed only its inner section.** The companion option matches the main header and includes nearby footer controls. Rechecked both edges in Midnight.
- **Taskbar button coordinates were incomplete.** Manual span, offset and tile count stay available. Tiles have highlights outside the region Windows can cover. Counts can change as applications open and close.
- **One folder wallpaper could remain active across a schedule boundary.** Lock picture selection now checks the scheduled slot independently. The studio preview uses the same source. Tests cover both boundaries, a fixed choice and an override without changing the laptop’s lock picture.

## Limits and safety

- The Windows preference editor uses current-account settings and the shell app bar API. Availability varies with Windows updates. Windows can defer changes until sign-in. Use **Taskbar & Start → Undo** for saved layout changes. See [recovery instructions](WINDOWS.md).
- File Explorer corners and shell flyout frames are experimental. Their drawings were tested in isolation. The live trial focused on the main taskbar, Start and companion. Multiple physical monitors, every DPI setting and every possible panel layout were not tested.
- Control tests use a hidden editor and sample settings. They do not prove every control is reachable by touch or operates every hardware device. There was no forced crash, reboot, lock screen change, account change, pointer installation, startup change or battery runtime benchmark in this pass.
- A still picture can sync to the secure Windows lock screen when the user enables it. Video standby is decorative. Use **Win+L** to lock the computer. See the [remaining feature differences](COMPARISON.md).
- The portable build is unsigned. Verify the matching SHA-256 file and follow the [download guide](GUIDE.md#download-and-check-the-app). Source code and demonstration assets are public. Personal wallpaper folders, Windows restore data and user settings are excluded.

For [issue reports](https://github.com/teja-655/VantaGlass/issues), include the Windows build, display scale, VantaGlass version, editor, selected choice, expected behavior and actual result. Remove account names, paths and private content.
