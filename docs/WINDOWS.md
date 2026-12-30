# Windows taskbar and Start menu

**For Lite Wallpaper’s native Clear taskbar and Crystal Start menu**, follow [Desktop setup](DESKTOP.md). The Windows preferences below are independent from Lite’s own effects.

[VantaGlass 2.3.0](../README.md) · [Desktop guide](GUIDE.md) · [Shell styles](STYLES.md) · [Comparison with Lite Wallpaper](COMPARISON.md) · [Test results and limits](TEST-REPORT.md) · [Control checks](control-checks.md)

Open **Taskbar & Start** to customize Windows for your current account. You can leave **Start desktop** off and keep your existing wallpaper. The picture at the top is a layout sketch with sample icons and colors. **Preview 30 s** changes real Windows preferences temporarily.

Version 2.3.0 has **15 Windows preferences with 34 choices** across Taskbar, Start menu and Colors & glass. Some need a recent Windows update. For decorative effects, open the separate [Shell styles editor](STYLES.md) using the button beside those tabs.

![Taskbar and Start editor with a layout sketch and controls for the Windows taskbar](windows.png)

## Try one change first

1. Open **Taskbar & Start → Taskbar**. Under **Search**, choose a different style, such as **Icon**. Look for **Draft**. Windows still uses the previous setting.
2. Select **Preview 30 s**. Look at Search on the Windows taskbar. The studio shows the remaining time. Switching tabs or minimizing the studio lets the countdown continue.
3. Select **Restore now** or let the timer expire to return to the previous preference. To keep the preview, select **Apply** before time runs out. This saves immediately.
4. If you prefer to apply a draft directly, select **Apply** before starting a preview. Review the list of changes and choose **Yes** to save. Saved changes survive **Exit and restore**.
5. To go back later, open this page and choose **Undo**. **Undo covers all saved Windows changes the app still tracks**, across all three tabs. It can also restore earlier changes from a previous session.

**Reset** drops one draft row. **Discard** clears the entire draft and reads Windows again. **Refresh** rereads the settings when there is no draft. Switching tabs retains draft choices, so check the total before starting a preview. A draft has no effect on Windows if you exit without previewing or applying it.

## Choose a Windows layout

Under **Windows layouts**, select a preset to stage several related choices together. **Each preset replaces the entire unsaved draft across all three tabs.** Review the rows marked **Draft**, change any of them individually, then select **Preview 30 s**. You can also select **Discard** to clear the preset before testing.

| Preset | Taskbar | Start menu | Colors & glass |
| --- | --- | --- | --- |
| Compact | Small, centered, Search icon, Task View hidden, always combine | Small, Pinned and All apps shown | Dark, transparent, accent off |
| Library | Default size, left aligned, Search box, Task View shown, combine when full | Large, Pinned hidden, All apps shown | Dark, transparent, accent off |
| Focus | Default size, centered, Search and Task View hidden, always combine | Small, Pinned shown, All apps hidden | Dark, transparency and accent off |
| Accent | Default size, centered, Search box, Task View shown, always combine | Automatic, Pinned and All apps shown | Dark, transparent, current Windows accent on |

Presets skip unavailable preferences. They leave auto-hide, badges, flashing, the desktop corner and your chosen Windows accent hue alone. If Windows already has all the requested values, there is no change to preview. Using **Undo** after applying a preset also restores earlier Windows preferences that VantaGlass still tracks.

## Which controls change what?

### Taskbar

| Setting | Choices | What to check |
| --- | --- | --- |
| Taskbar size | Default, Small | On supported top and bottom taskbars, **Small** reduces the bar height and icon size. Choose **Default** to request the usual height. The row is unavailable on a left or right taskbar. |
| Alignment | Left, Center | The Start button and application icons move as a group. The bar stays on its current edge. |
| Auto-hide | Off, On | Move the pointer away from the taskbar, then back to its screen edge to reveal it. |
| Search | Hide, Icon, Box, Icon + label | Check the control beside Start. Available width and taskbar position can limit its size. |
| Task View | Hide, Show | Show or hide the button. You can still press **Win+Tab** to switch windows or desktops. |
| Combine buttons | Always, When full, Never | Open two windows of the same app. Look for grouping on the main taskbar. **When full** depends on how much space is left. |
| Badges | Off, On | Allow counters on supported app icons. A counter appears only when an app supplies one. |
| Flashing | Off, On | Allow an app to flash its button when it requests attention. The switch itself triggers no alert. |
| Show desktop corner | Off, On | Click the far corner of the taskbar to test whether Windows reveals the desktop. |

Use **Taskbar settings** for tray icons, additional displays and other taskbar behaviors. Microsoft documents the [standard taskbar controls](https://support.microsoft.com/en-us/windows/experience/personalization/customize-the-taskbar-in-windows). Newer releases also offer position and size controls on some PCs. Microsoft describes their staged rollout and the limits on vertical bars in [KB5120998](https://support.microsoft.com/en-us/servicing/os/windows-11/2026/08/kb5120998-windows-11-24h2-25h2-update).

For temporary **Clear**, **Frost** or **Tint** effects, choose **Dock & launcher → Windows taskbar** and start the VantaGlass desktop. Choose **Windows** to release the effect. Another taskbar manager can block it, and some versions of Explorer ignore it. The six dock shapes, rounded corners and launcher themes belong to VantaGlass’s separate app strip and library.

### Start menu

| Setting | Choices | What to check |
| --- | --- | --- |
| Start size | Automatic, Small, Large | Close and reopen Start to compare its footprint. Windows decides the dimensions. |
| Pinned | Hide, Show | Change visibility of the pinned section. Your pins and their order stay intact. An empty section can collapse. |
| All apps | Hide, Show | Show or hide the installed-apps section in Windows Start. The VantaGlass library stays separate. |

Keep **Pinned** or **All apps** visible. To switch from one to the other, set the section you want to **Show** and the other to **Hide** in the same draft. VantaGlass requests the replacement first. The layout options depend on the Windows update and feature rollout. If these options are missing, check **Start settings**. [Microsoft’s Start layout release notes](https://support.microsoft.com/en-us/servicing/os/windows-11/2026/08/kb5120998-windows-11-24h2-25h2-update)

VantaGlass leaves individual Windows pins, pin folders, Recent or Recommended items and their history alone. To group apps yourself, open Windows Start, drag one pinned app onto another and name the folder. Use **Folders** for shortcuts beside the power button and **Start settings** for the sections Windows offers. The **VantaGlass library** button opens the app’s own collection. [Microsoft’s Start menu guide](https://support.microsoft.com/en-us/windows/experience/personalization/customize-the-windows-start-menu)

### Colors & glass

| Setting | Choices | What to check |
| --- | --- | --- |
| Windows mode | Dark, Light | Changes the Windows surfaces, including Start and the taskbar. The separate Windows app-mode preference stays untouched. |
| Transparency | Off, On | Compare Start over a contrasting background. Other supported Windows surfaces can also change. |
| Use accent color | Off, On | Uses the current Windows accent on Start and the taskbar. The sketch uses a sample color. |

For a dark crimson desktop, use **Colors** or **Choose accent** to pick a deep red in Windows, then return to the studio. Select **Refresh**, choose **Dark** and turn **Use accent color** on. Try **Transparency** both ways over a bright scene. Choose the version that leaves menu text easiest to read.

Turning on the accent can add **Dark** to the draft. Selecting **Light** can turn the accent off. Review both rows before committing. Microsoft explains the relationship between app mode, Windows mode and accents in [Personalize your colors](https://support.microsoft.com/en-us/windows/experience/personalization/personalize-your-colors-in-windows).

**Changes made inside Windows Settings are separate.** Return there to reverse changes such as a new accent hue, taskbar position or folder shortcut. The buttons open [Microsoft’s Windows Settings pages](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-settings).

## If the result looks different

| What you see | What it means and what to do |
| --- | --- |
| Windows default | Windows has no explicit stored value for this preference. The sketch uses an estimate. Previewing or applying a choice writes an explicit preference even if it looks identical. Restoring the original removes that override. |
| Unavailable | The app could not read a supported value or reach the taskbar. Check the corresponding Windows Settings page, then try **Refresh**. |
| A change was saved but the screen looks the same | Readback verifies the stored preference. Explorer, device policy or the current rollout can delay or ignore it. Reopen Start and check Settings. If you keep the change, check again at your next sign-in. |
| Changed elsewhere | Windows or another tool changed a value after the studio read it. Restore any preview, then **Discard** or **Refresh** and make a new draft. |
| Recovery or retry message | Reopen VantaGlass and use **Retry restore** for a pending preview. If a saved change could not be restored, try **Undo** again once Windows responds. Preserve the undo file if a warning remains. |

## How undo and recovery work

Before each write, the app records the setting ID, previous value and requested value in `%LOCALAPPDATA%\VantaGlass\windows-undo.json`. It checks the current value before writing, reads it back afterward and checks again when you keep a preview. If a write fails, the app tries to restore the pending changes. A normal exit also attempts to restore a running preview. After an interruption, recovery runs the next time you launch VantaGlass. During sleep or a stalled session, restoration can be delayed until the app runs again.

Suppose Search started as **Box**. You apply **Icon** today and **Hide** tomorrow. If nothing else changed Search, **Undo** takes you back to **Box**. If you later choose **Icon + label** in Windows Settings, **Undo** keeps that newer choice and clears the old undo entry. The app compares values. It cannot tell if another tool selected exactly the same value that VantaGlass saved.

Failed restorations keep their entries for retry. An unreadable journal pauses new Windows edits. Keep a private copy for troubleshooting. Avoid manually editing the file or copying it between PCs. The app removes it when there are no pending or saved changes left. Imported looks carry no Windows journal.

## Implementation and compatibility

The editor and recovery logic are implemented in [WindowsStudio.cs](https://github.com/teja-655/VantaGlass/blob/v2.3.0/src/WindowsStudio.cs) and [WindowsPreferences.cs](https://github.com/teja-655/VantaGlass/blob/v2.3.0/src/WindowsPreferences.cs). The shell owns the final rendering. VantaGlass uses no injected shell extension and does not restart Explorer to force an update.

- **Auto-hide** uses the documented Windows shell messages for [reading taskbar state](https://learn.microsoft.com/en-us/windows/win32/shell/abm-getstate) and [setting it](https://learn.microsoft.com/en-us/windows/win32/shell/abm-setstate). The edge label uses [the taskbar position query](https://learn.microsoft.com/en-us/windows/win32/shell/abm-gettaskbarpos).
- **Other controls** use a fixed list of current-account DWORD preferences under `Software\Microsoft\Windows\CurrentVersion` in Start, Explorer, Search and Themes. These value names are implementation details that can change with Windows. VantaGlass sends a [settings change notification](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-settingchange) after a successful batch. The notification cannot guarantee an immediate redraw.
- **Build checks** estimate whether the newer Start controls and taskbar size are available. Version 2.3.0 offers those controls for builds 26300 and above, or builds 26100 through 26299 with an update revision of at least 9000. This threshold is a VantaGlass estimate. A Windows feature can still be unavailable on a qualifying build. Compare your Windows Settings page with the [release test report](TEST-REPORT.md). The [automated recovery tests](https://github.com/teja-655/VantaGlass/blob/v2.3.0/tests/WindowsChecks.cs) use a temporary journal and simulated Windows preferences.
