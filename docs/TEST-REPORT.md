# VantaGlass 2.5.0 · Windows test report

[Standalone EXE](https://github.com/teja-655/VantaGlass/releases/download/v2.5.0/VantaGlass-2.5.0-win-x64.exe) · [Checksums and ZIP](https://github.com/teja-655/VantaGlass/releases/tag/v2.5.0) · [Setup](DESKTOP.md) · [Control coverage](control-checks.md) · [Comparison](COMPARISON.md)

## What prompted the work

The focus for 2.5 is the actual Explorer taskbar, Start transparency and video in standby. The checks cover clean setup, reversal, the difference between Windows settings and optional overlays, and playback on battery. No external styling tool is required.

## Evidence and limits

The local release candidate ran on one Windows 11 x64 laptop. The active styling app was briefly stopped for native tests and restarted. All 12 backed-up settings files matched afterward. Both shell effects reattached and the scheduled wallpaper decoded video. The studio was opened on screen. Wallpaper tests used VantaGlass rendering surfaces under an isolated hidden parent. No personal screenshots or desktop packs are included in the release. Documentation images are generated from example data.

| Test | Result |
| --- | --- |
| Single EXE | Extracted its own built-in media in a fresh temporary profile. Repaired a deliberately damaged copy of a bundled poster. |
| General checks | 1,555 passed in the standalone and folder builds. Includes schedule boundaries, clock and widget options, native draft and rollback tests with simulated shell data, dashboard layout, transfer and browser validation. |
| WPF control suite | 699 assertions across 18 pages. 570 button events, 76 slider endpoints and 15 text edits. Some actions repeat. These are automated checks, not a count of unique features. |
| Studio live | Opened the standalone EXE from a separate review folder. Verified the auto-hide preview icons and automatic Start capability selection. Midnight Glass staged two changes on this profile. Accent glass staged one. Both drafts were discarded. Start size remained Automatic, with Pinned and All apps visible. |
| Explorer on Windows 11 build 26300 | The first trial refused an active styler and then refused auto-hide. After adding auto-hide handling, Soft, Rounded, Capsule, Bevel and Shelf applied to the real taskbar. Windows region readback matched. The first four were restored manually. Shelf restored at timeout. The app left no pending shape recovery record. No pixel comparison of the taskbar was made. |
| Materials | Clear, Frost and Tint requests reached the real Explorer bar and were released. Windows may retain its own background. No claim of full visual transparency. |
| Start on this build | Opened the Windows Start menu during an 88% trial. The real Start host used a renderer without a redirection bitmap. VantaGlass declined whole-window opacity. The revised app identified the renderer and showed the shared Windows glass presets on launch. Windows transparency was already enabled. |
| Native isolation | 182 shape checks and 41 Start checks included geometry, multi-display handling, recovery, incompatible renderers and real Win32 reads and writes on hidden local test windows. These are included in the general checks. |
| Standby | A hidden instance of the actual standby window played a muted 1080p video and revealed it. Checked advancing time at half speed, moving ember pixels, simulated battery pause, AC resume and decoder shutdown. |
| Lock pictures | Live frame editor on Midnight Sakura loaded 1920 × 1080 at 25% and 84.3%. Automated tests sought to 0%, 43% and 100% on both videos, wrote 12 JPEGs, checked dimensions and differences, and cancelled a second export without disturbing the first. Windows lock settings stayed untouched. |
| Windows wallpaper host | Read the Raised Progman layout. Fixed a layered-window creation failure. Verified compositing on the isolated child window for both videos. |
| Moving pixels | Compared rendered frames on a 320 × 180 sample surface. One release-candidate run showed 14,466 changed pixels for Crimson Eclipse and 22,803 for Midnight Sakura out of 57,600 samples each. Counts change with timing. |
| Decoder and recovery | Both silent H.264 videos opened at 1920 × 1080. Checked initial poster, moving frames, pause, resume, loop, still, rapid switches, reload, missing media and stop. |
| Web scenes | Verified distinct moving previews for all three offline canvases, saving and reloading a scene, pause, resume, production browser playback and teardown. A separate opt-in test loaded https://example.com/ and verified nonblank pixels. |
| Transfer | Checked corruption handling, metadata allowances, settings validation, media extraction and duplicate scene references. Windows validated the included MP4 and poster and the imported bytes matched. |
| Media tools | Color, sharpening, rotation, fit, reset, moving GIF, pause, thumbnail and 18-second 1280 × 720 conversion passed. Original file hash unchanged. |

## Problems found during the checks

- A JPEG encoder used the source decoder from the wrong thread. Export now hands a pixel buffer to the worker. Frame, export and cancellation checks passed after the fix.
- A hidden taskbar initially blocked all shape changes. Auto-hide now uses shallow side cutouts with a continuous reveal strip. Ambiguous display edges still block the action.
- On the test build Start opened but the opacity trial found no eligible foreground window. The app now examines the Start renderer and offers the Windows finishes when the renderer owns its background.

### Earlier playback fixes covered by regression checks

- A child window could appear active without a working composited surface. VantaGlass now requests per-pixel composition when creating the window. The test checks rendered pixels as well as elapsed time.
- An early web test fell back to a poster. The browser now starts with a WPF dispatcher context and recognizes the internal offline document. All three scenes and a public test page passed after the fix.
- A second wallpaper player could cause the enabled preference to be lost. The session now defers startup while preserving that saved preference. The dashboard uses the same start path as the studio.
- The two taskbar editors could disagree. The dock editor now links to the material editor. A refused request cannot start a successful preview timer.

## What is not verified

This run did not test another laptop, change the actual lock screen, play video during secure sign-in, restart Windows, measure battery life, drive a real media session, or verify every monitor, device, website and Windows build. A successful request for transparency does not demonstrate visible transparency. The isolated video test cannot verify how a particular Explorer session stacks its windows. The editor and controls tests do not exercise every native dialog or every physical click.

## Reproduce the tests

Run from a source checkout on Windows 11 x64 with Windows media support. The build downloads the pinned Microsoft WebView2 SDK on first use. Web rendering requires the WebView2 runtime.

~~~powershell
.\build.ps1 -Test -Preview -Package
$app = '.\build\VantaGlass-2.5.0-win-x64.exe'
foreach ($option in '--self-test','--test-controls','--test-standalone','--test-videos','--test-effects','--test-web') {
    & $app $option | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$option failed" }
}
~~~

For an optional network test run `& $app --test-web-site | Out-Host`. That command requests the public example.com site. The normal build does not open a website as wallpaper. The media tests require local Windows temporary storage and codecs. A restricted test environment may prevent decoding or conversion.

[Full guide](GUIDE.md) · [Windows preferences](WINDOWS.md) · [2.3 report](https://github.com/teja-655/VantaGlass/blob/v2.3.0/docs/TEST-REPORT.md)
