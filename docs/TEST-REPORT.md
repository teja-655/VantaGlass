# VantaGlass 2.4.0 · Windows test report

[Standalone EXE](https://github.com/teja-655/VantaGlass/releases/download/v2.4.0/VantaGlass-2.4.0-win-x64.exe) · [Checksums and ZIP](https://github.com/teja-655/VantaGlass/releases/tag/v2.4.0) · [Setup](DESKTOP.md) · [Control coverage](control-checks.md) · [Comparison](COMPARISON.md)

## What prompted the work

A second laptop exposed problems with setup, playback, extra desktop layers and the difference between a separate panel and the real Windows shell. The previous version also directed people to an external wallpaper program. This release removes that integration, includes a single-file distribution, adds a dashboard and browser wallpapers, and supports moving a scheduled pair to another PC.

## Evidence and limits

The local release candidate ran on one Windows 11 x64 laptop. Existing desktop customization was left running. The studio was opened on screen. Wallpaper tests used VantaGlass rendering surfaces under an isolated hidden parent. No personal screenshots or desktop packs are included in the release. Documentation images are generated from example data.

| Test | Result |
| --- | --- |
| Single EXE | Extracted its own built-in media in a fresh temporary profile. Repaired a deliberately damaged copy of a bundled poster. |
| General checks | 1,316 passed in the standalone and folder builds. Includes schedule boundaries, clock and widget options, native draft and rollback tests with simulated shell data, dashboard layout, transfer and browser validation. |
| WPF control suite | 674 assertions across 18 pages. 535 button events, 74 slider endpoints and 15 text edits. Some actions repeat. These are automated checks, not a count of unique features. |
| Studio live | Opened the standalone EXE from an otherwise empty review folder. Checked the home page, live dashboard, Solar drift and Polar veil browser previews on the laptop. The desktop player stayed off during studio review. |
| Windows live | Read existing transparency and Start size. Match scene staged Accent glass. Checked native taskbar material controls and the Start layout tab, then discarded the draft. Verified Apply was disabled. No live preference or Explorer material write was used to obtain this result. |
| Windows wallpaper host | Read the Raised Progman layout. Fixed a layered-window creation failure. Verified compositing on the isolated child window for both videos. |
| Moving pixels | Compared rendered frames on a 320 × 180 sample surface. One release-candidate run showed 14,485 changed pixels for Crimson Eclipse and 22,803 for Midnight Sakura out of 57,600 samples each. Counts change with timing. |
| Decoder and recovery | Both silent H.264 videos opened at 1920 × 1080. Checked initial poster, moving frames, pause, resume, loop, still, rapid switches, reload, missing media and stop. |
| Web scenes | Verified distinct moving previews for all three offline canvases, saving and reloading a scene, pause, resume, production browser playback and teardown. A separate opt-in test loaded https://example.com/ and verified nonblank pixels. |
| Transfer | Checked corruption handling, metadata allowances, settings validation, media extraction and duplicate scene references. Windows validated the included MP4 and poster and the imported bytes matched. A separate private pair also passed a local export and import round trip. |
| Media tools | Color, sharpening, rotation, fit, reset, moving GIF, pause, thumbnail and 18-second 1280 × 720 conversion passed. Original file hash unchanged. |

## Problems found during the checks

- A child window could appear active without a working composited surface. VantaGlass now requests per-pixel composition when creating the window. The test checks rendered pixels as well as elapsed time.
- An early web test fell back to a poster. The browser now starts with a WPF dispatcher context and recognizes the internal offline document. All three scenes and a public test page passed after the fix.
- A second wallpaper player could cause the enabled preference to be lost. The session now defers startup while preserving that saved preference. The dashboard uses the same start path as the studio.
- The two taskbar editors could disagree. The dock editor now links to the material editor. A refused request cannot start a successful preview timer.

## What is not verified

This run did not test the affected second laptop, apply live native materials over another styler, restart Windows, measure battery life, drive a real media session, or verify every monitor, device, website and Windows build. A successful request for transparency does not demonstrate visible transparency. The isolated video test cannot verify how a particular Explorer session stacks its windows. The editor and controls tests do not exercise every native dialog or every physical click.

## Reproduce the tests

Run from a source checkout on Windows 11 x64 with Windows media support. The build downloads the pinned Microsoft WebView2 SDK on first use. Web rendering requires the WebView2 runtime.

~~~powershell
.\build.ps1 -Test -Preview -Package
$app = '.\build\VantaGlass-2.4.0-win-x64.exe'
foreach ($option in '--self-test','--test-controls','--test-standalone','--test-videos','--test-effects','--test-web') {
    & $app $option | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$option failed" }
}
~~~

For an optional network test run `& $app --test-web-site | Out-Host`. That command requests the public example.com site. The normal build does not open a website as wallpaper. The media tests require local Windows temporary storage and codecs. A restricted test environment may prevent decoding or conversion.

[Full guide](GUIDE.md) · [Windows preferences](WINDOWS.md) · [2.3 report](https://github.com/teja-655/VantaGlass/blob/v2.3.0/docs/TEST-REPORT.md)
