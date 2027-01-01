# VantaGlass 2.6.0 · Windows test report

[Standalone EXE](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe) · [Checksums and ZIP](https://github.com/teja-655/VantaGlass/releases/tag/v2.6.0) · [Setup](DESKTOP.md) · [Control coverage](control-checks.md) · [Comparison](COMPARISON.md)

## What prompted the work

This release addresses a visible failure on Windows 11. Opening Start in version 2.5 could leave the menu unchanged, even when Windows transparency was enabled. Version 2.6 adds a verified window opacity trial and optional recall. It also separates motion before lock from pictures on the Windows lock screen. No external styling app is required.

## Evidence and limits

The local release candidate ran on one Windows 11 x64 laptop. The active styling app was briefly stopped for native tests and restarted. All 12 backed-up settings files matched afterward. Both shell effects reattached and the scheduled wallpaper decoded video. The studio was opened on screen. Wallpaper tests used VantaGlass rendering surfaces under an isolated hidden parent. No personal screenshots or desktop packs are included in the release. Documentation images are generated from example data.

| Test | Result |
| --- | --- |
| Single EXE | Extracted its own built-in media in a fresh temporary profile. Repaired a deliberately damaged copy of a bundled poster. |
| General checks | 1,617 passed in the standalone and folder builds. Includes schedule boundaries, clock and widget options, native draft and rollback tests with simulated shell data, dashboard layout, transfer and browser validation. |
| WPF control suite | 707 assertions across 18 pages. 581 button events, 76 slider endpoints and 15 text edits. The suite includes repeated actions and isolated control events. |
| Studio live | Opened the standalone build. Confirmed an active Lite session blocked Start opacity. With Lite closed, opened Start from the Start menu tab, used Keep opacity and opened Start again. Stop opacity ended the effect. |
| Explorer on build 26300, previously verified in 2.5 | The first trial refused an active styler and then refused auto-hide. After adding auto-hide handling, Soft, Rounded, Capsule, Bevel and Shelf applied to the real taskbar. Windows region readback matched. The first four were restored manually. Shelf restored at timeout. The app left no pending shape recovery record. No pixel comparison of the taskbar was made. |
| Materials, previously verified in 2.5 | Clear, Frost and Tint requests reached the real Explorer bar and were released. Windows may retain its own background. No claim of full visual transparency. |
| Start on Windows 11 build 26300 | At 80% opacity, the studio graphics and text were visible through the actual Start menu and phone pane on both openings. Windows readback matched. Icons and text also faded. A separate shared Windows transparency trial changed the appearance to solid and was restored to on. The Start size setting was left alone. |
| Remember | Saved, loaded and cleared the preference in a temporary profile. Checked repeat opening and refusal when another styler is present on an isolated window. No persistent Start preference was applied to the test user. |
| Native isolation | Tests cover geometry, multiple displays, recovery, incompatible classes, read failures and real Win32 reads and writes on hidden local test windows. These are included in the general checks. |
| Standby | Viewed Crimson Eclipse in the editor and full screen on battery with the clock and charge visible. The preview position advanced. A hidden standby instance verified muted 1080p playback, moving ember pixels, half speed, simulated battery pause, AC resume and decoder shutdown. |
| Screen saver | Checked argument handling, local export restrictions, schedules, overrides and fallback selection. Verified that the standalone edition showed the export control. No screen saver was registered or launched through Windows. |
| Automatic album | Built photo crops, verified cache reuse, cancelled a job, created different 1920 × 1080 frames from the same video at 6, 12 and 6 frames per set, and switched back to a photo. Unrelated and externally edited files were preserved. The tests use a temporary folder. |
| Lock pictures | Live frame editor on Crimson Eclipse loaded a 1920 × 1080 picture at 25%. Automated tests sought to 0%, 43% and 100% on both videos, wrote 12 JPEGs, checked dimensions and differences, and cancelled a second export without disturbing the first. Windows lock settings stayed untouched. |
| Windows wallpaper host | Read the Raised Progman layout. Fixed a layered-window creation failure. Verified compositing on the isolated child window for both videos. |
| Moving pixels | Compared rendered frames on a 320 × 180 sample surface. One release-candidate run showed 14,466 changed pixels for Crimson Eclipse and 22,803 for Midnight Sakura out of 57,600 samples each. Counts change with timing. |
| Decoder and recovery | Both silent H.264 videos opened at 1920 × 1080. Checked initial poster, moving frames, pause, resume, loop, still, rapid switches, reload, missing media and stop. |
| Web scenes | Verified distinct moving previews for all three offline canvases, saving and reloading a scene, pause, resume, production browser playback and teardown. A separate opt-in test loaded https://example.com/ and verified nonblank pixels. |
| Transfer | Checked corruption handling, metadata allowances, settings validation, media extraction and duplicate scene references. Windows validated the included MP4 and poster and the imported bytes matched. |
| Media tools | Color, sharpening, rotation, fit, reset, moving GIF, pause, thumbnail and 18-second 1280 × 720 conversion passed. Original file hash unchanged. |

## Problems found during the checks

- A JPEG encoder used the source decoder from the wrong thread. Export now hands a pixel buffer to the worker. Frame, export and cancellation checks passed after the fix.
- A hidden taskbar initially blocked all shape changes. Auto-hide now uses shallow side cutouts with a continuous reveal strip. Ambiguous display edges still block the action.
- Testing a Windows backdrop changed the area around Start while its panel stayed opaque. That prototype was removed. The shipped trial verifies one visible Start window even when Search has focus and preserves its rendering flags. A second live check confirmed the panel itself faded.
- The album cache originally ignored the frame budget. Power changes now settle for 20 seconds before the app checks whether the number of pictures needs to change. A manual refresh can run sooner if battery policy permits it.
- A combined local media run exceeded the previous two-minute limit under concurrent load. The suite now includes additional album generation. With a four-minute limit and separate runs, the local tests passed.

### Earlier playback fixes covered by regression checks

- A child window could appear active without a working composited surface. VantaGlass now requests per-pixel composition when creating the window. The test checks rendered pixels as well as elapsed time.
- An early web test fell back to a poster. The browser now starts with a WPF dispatcher context and recognizes the internal offline document. All three scenes and a public test page passed after the fix.
- A second wallpaper player could cause the enabled preference to be lost. The session now defers startup while preserving that saved preference. The dashboard uses the same start path as the studio.
- The two taskbar editors could disagree. The dock editor now links to the material editor. A refused request cannot start a successful preview timer.

## What is not verified

One laptop was checked. No second PC, Windows reboot, measured battery-life run or every-monitor test was performed. Windows lock preferences remained untouched. Secure Win + L video is unsupported. The isolated video tests cannot verify every Explorer stacking arrangement, and the control tests do not exercise every native dialog or physical click. Visible Start opacity on build 26300 does not guarantee the same result on every Windows update.

## Reproduce the tests

Run from a source checkout on Windows 11 x64 with Windows media support. The build downloads the pinned Microsoft WebView2 SDK on first use. Web rendering requires the WebView2 runtime.

~~~powershell
.\build.ps1 -Test -Preview -Package
$app = '.\build\VantaGlass-2.6.0-win-x64.exe'
foreach ($option in '--self-test','--test-controls','--test-standalone','--test-videos','--test-effects','--test-web') {
    & $app $option | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$option failed" }
}
~~~

For an optional network test run `& $app --test-web-site | Out-Host`. That command requests the public example.com site. The normal build does not open a website as wallpaper. The media tests require local Windows temporary storage and codecs. A restricted test environment may prevent decoding or conversion.

[Full guide](GUIDE.md) · [Windows preferences](WINDOWS.md) · [2.3 report](https://github.com/teja-655/VantaGlass/blob/v2.3.0/docs/TEST-REPORT.md)
