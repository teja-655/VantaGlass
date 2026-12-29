# VantaGlass 2.1.0 · Windows test report

[Download the portable ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.1.0/VantaGlass-2.1.0-win-x64.zip) · [Release and checksum](https://github.com/teja-655/VantaGlass/releases/tag/v2.1.0) · [User guide](GUIDE.md) · [Windows controls and recovery](WINDOWS.md) · [Control coverage](control-checks.md)

## Result

Tested on a Windows 11 x64 laptop running 26H2, build 26300.10253. The native settings editor ran with the VantaGlass desktop off. An existing wallpaper and taskbar manager stayed installed. The studio was able to write, read back and restore **all 14 native preferences**. After the trials, Windows Settings showed **Automatic (default)** for Start size and both **Pinned** and **All** on. The original dark Windows mode, transparency, accent preference and taskbar settings were restored.

The live checks used the 2.1 development build. Follow-up changes fixed a missing preview glyph, updated the countdown in the header, refreshed the editor after recovery and cleared stale draft warnings. The automated checks below were rerun after these changes. The [release workflow](https://github.com/teja-655/VantaGlass/actions/workflows/release.yml) rebuilds the tagged source on Windows.

**What the result establishes.** A preference passed readback when Windows returned the requested value through the profile or shell API. Some were also checked independently in Windows Settings. The test did not capture the bare Explorer taskbar or the open Start flyout. A successful readback does not establish immediate pixel changes on every build. Another shell styling tool may obscure the result. Windows can defer a change until the next sign-in.

## What changed and why

Version 2.0 styled a separate dock and launcher and offered temporary taskbar surface effects. Users looking for the Windows Start layout and taskbar behavior could easily change the wrong surface. Version 2.1 separates **Dock & launcher** from **Taskbar & Start**. It adds an explicit draft, a 30-second Windows trial and a recovery file for the current account. It also makes the timer widget's accessibility name follow its displayed action.

![Windows editor using demonstration data](windows.png)

## Live checks on the laptop

Every preference in this table was sent to Windows through VantaGlass. The studio verified both the changed value and the restoration. The original value was sometimes an absent override. The rollback removed those temporary overrides.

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

### Recovery and navigation

- Staged eight taskbar choices, switched to Windows Settings and let the preview expire. The studio reported eight restored settings. Rechecked the previous search style, badges, flashing and auto-hide.
- Tried Large with Pinned hidden, checked both in Settings and selected **Restore now**. Both values reverted. Resetting a draft affects one choice.
- Selected Hide for both Pinned and All apps. Preview refused the draft and asked to keep an app section visible.
- Selected **Apply** during a preview of All apps, transparency and accent. Reopened the native Colors page, then selected **Undo**. All three values reverted. Applied changes persist independently of the wallpaper player.
- Opened **Taskbar settings**, **Start settings**, **Folders** and **Colors** from the app. Verified their Windows destinations. Left file history, individual pins, folder shortcuts, account settings and security preferences alone.

## Reproducible checks

| Check | Result | Scope |
| --- | --- | --- |
| General self-test | 592 passed | Includes all 16 page layouts, built-in scenes and looks, clock and schedule behavior, widget rendering, engine and cursor checks and 191 Windows preference checks. |
| Windows preference suite | 191 passed, included above | Real temporary journal files, simulated profile. Covered every value, missing overrides, conflicting edits, partial failure, retries, interruption recovery and malformed files. |
| Studio controls | 511 assertions passed | 16 editors, 412 routed button clicks, 54 slider endpoints and 15 text edits. Includes all 32 native editor choices in draft mode. See the [editor-by-editor table](control-checks.md). |
| Video playback | Both passed | The local Windows decoder opened both bundled 1920 × 1080 videos and playback time advanced with audio muted. |
| Media processing | Passed | Color, sharpening, rotation, fit, reset, GIF motion and pause, thumbnail extraction and an 18-second 1280 × 720 conversion. The original video checksum stayed unchanged. |

From an extracted Windows ZIP, open PowerShell in the folder containing VantaGlass.exe. Each command returns zero on success. The media checks need working Windows codecs.

~~~powershell
.\VantaGlass.exe --self-test | Out-Host
.\VantaGlass.exe --test-controls | Out-Host
.\VantaGlass.exe --test-videos | Out-Host
.\VantaGlass.exe --test-effects | Out-Host
~~~

The first two commands run during the release build. The video and media checks run separately on a desktop PC. To reproduce the live checks, use **Taskbar & Start**, change one choice, preview it and compare the result in Windows Settings. Close and reopen the Settings page to refresh its values. Let the trial expire before trying the next choice.

## Issues fixed during validation

| Issue | Resolution |
| --- | --- |
| A partial recovery entry could be interpreted as a default value. | Validate both lists, every field, value type, range and known setting ID before rollback. Reject corrupt data without changing Windows. |
| Undo could target a later option even if a second program changed it before the app attempted the write. | Recheck each option and save recovery data incrementally, immediately before attempting that option. |
| An interrupted preview could leave an outdated recovery notice. | Reload the page after restoring a pending preview on startup. |
| Resetting a choice could leave an earlier validation error visible. | Replace that message with the current draft status. |
| The preview used an unavailable font symbol on this laptop. | Draw the four panes using WPF shapes. |

## Limits and open checks

- Some Windows layout controls depend on the build and feature rollout. The native editor uses per-user preferences and the shell app bar API. Position, size of the taskbar, Recent content and individual Start pins remain in Windows. The custom dock's six shapes belong to VantaGlass.
- The timed preview, immediate restore and Apply during preview followed by Undo were exercised live. Repeated commits, crash recovery, storage failures and concurrent changes were simulated. A forced crash, sign-out, reboot or power interruption was not performed.
- The checks do not cover every physical monitor, touch interaction, codec, media provider or brightness controller. They do not establish a battery-life figure or guarantee that a driver-specific wallpaper artifact cannot recur.
- Pointer replacement, shell surface effects, lock-picture sync, startup registration, external downloads and live hotkeys were not applied as part of this native Windows trial. The existing desktop setup was preserved. The [control coverage](control-checks.md) distinguishes local tests from physical actions.
- The portable app is unsigned. Compare the published ZIP with its matching checksum and follow the [download instructions](GUIDE.md#download-and-check-the-app). The package contains sample screenshots. No private laptop screenshots, Windows undo files, personal layouts or custom media are distributed.

For a problem report, include the Windows build, VantaGlass version, the exact editor and choice, whether you used Preview or Apply, the expected result and what you saw after reopening Settings. Remove personal details before posting to the [project issue tracker](https://github.com/teja-655/VantaGlass/issues).
