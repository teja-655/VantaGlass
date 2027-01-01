# Windows taskbar and Start menu

Open **Taskbar & Start** in VantaGlass 2.6.0 to change your Windows account’s own preferences. The wallpaper player can stay off. To keep a single bar on screen, leave **Dock & launcher → VantaGlass dock** and **Shell styles** off.

[VantaGlass 2.6.0](../README.md) · [Desktop guide](GUIDE.md) · [Shell styles](STYLES.md) · [Feature comparison](COMPARISON.md) · [Test results and limits](TEST-REPORT.md) · [Control checks](control-checks.md)

Choose the control that matches your goal.

| Goal | Where to go | Test and reverse |
| --- | --- | --- |
| Shape the real taskbar | [Live styles](#live-styles) | Select a tile, then **Try shape 30 s**. Choose **Restore shape** or wait. |
| Choose a Windows Start finish | **Live styles** or **Colors & glass** | Choose a glass preset, review the shared Windows draft and use **Preview 30 s**. |
| Adjust the Windows layout, color or transparency | **Taskbar & Start**. Open **Colors & glass** for [six finishes](#colors--glass). | **Preview 30 s** tests all draft Windows preferences. **Restore now** cancels the trial. **Undo** reverses tracked saved changes. |
| Request a clear, frosted or tinted taskbar | **Taskbar → Explorer taskbar material**. [See the material controls](#taskbar-material). | **Try 20 s** tests the material only. Use **End test** or let the trial expire. Choose **Windows → Save material** to remove a saved request. |
| Draw an edge around the taskbar or Start | [Shell styles](STYLES.md). This is an optional decorative layer. | **Try 45 s** tests the frames. Use **Stop styles** to remove them. |

The layout sketch uses sample icons. Open the real taskbar and Start menu to judge the effects. Windows determines the amount of transparency and can ignore a material request.

There are **15 Windows preferences with 34 choices** across Taskbar, Start menu and Colors & glass. Some depend on recent Windows updates. The material controls are separate from those preferences.

![Taskbar and Start editor with a layout sketch and controls for the Windows taskbar](windows.png)

## Live styles

![Native taskbar shapes, Start glass and Midnight Glass](native.png)

**Soft**, **Rounded**, **Capsule**, **Bevel** and **Shelf** trim the taskbar corners that face the desktop. With auto-hide enabled, VantaGlass uses smaller side notches under a continuous reveal strip. Changes are deliberately small. Buttons stay where Windows put them. Leave the separate dock and frames off for a single bar.

1. Exit other stylers. Open **Taskbar & Start → Live styles**. Choose a shape and select **Try shape 30 s**. Move to the screen edge if auto-hide is on.
2. Keep a shape only if the controls remain easy to reach. **Keep shape** lasts until you restore it or exit the app. Close the studio to leave it running in the tray. To try another shape, restore the first one.
3. Use **Restore shape** or the tray action **Restore taskbar shape and Start opacity**. After a crash the next launch checks the local recovery record against the same Explorer process, window and region. If you change monitors, change auto-hide or another tool takes over, the app releases its shape. Ambiguous layouts and preexisting custom regions can block the test.

### Start menu glass

**Taskbar & Start → Start menu** offers a 30-second comparison of the Windows transparency switch. **Try solid 30 s** or **Try glass 30 s** changes the shared preference. Open Start to see it. **Restore now** undoes it immediately, or let it time out. Clear other drafts and stop active native effects before comparing. Energy saver, accessibility settings and policy can affect the result. **Dark glass**, **Light glass** and **Accent glass** use Windows’ own drawing and keep text sharp.

![Start menu comparison and opacity](start.png)

For stronger transparency, exit any existing Start styler and use **Start menu** or **Live styles**. The desktop player can stay off.

1. Set opacity to 75–99%. Try **88%** first. Lower settings reveal more of the window behind Start and fade icons and text too.
2. Select **Try Start 30 s** and press the Windows key. Check readability on your own background. Close Start while time remains. Opening the menu is required before saving.
3. Choose **Keep opacity** for the current session or **Remember** to reapply whenever VantaGlass runs on this PC. Enabling automatic Windows sign-in launch is a separate choice under Settings. Without a choice the trial expires.
4. **Stop opacity**, **Restore both** or the tray action **Restore taskbar shape and Start opacity** clears the saved opacity. Exiting the app releases the current effect but preserves a remembered choice. If the trial is unavailable, use **Colors & glass**. No changes are made to Start content or Windows authentication.

**Draft Midnight Glass** selects dark Windows mode, transparency on, accent fill off, centered alignment and a Search icon where supported. It preserves unrelated draft items, including auto-hide and Start size. Restore live effects first, then review every pending tab before applying. **Restore both** and **Reset live shape** release temporary effects. **Undo** on a Windows preferences tab handles saved changes.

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

### Taskbar material

1. Select **Taskbar & Start → Taskbar → Explorer taskbar material**. Choose **Clear** for a transparent bar, **Frost** for an acrylic effect or **Tint** for a colored bar. Each makes a request to the actual Explorer taskbar. The app leaves the existing buttons and tray in place.
2. For **Tint**, choose **Scene**, **Crimson**, **Indigo**, **Ice** or **Jade**. Scene follows the active wallpaper accent. The **Tint intensity** slider is available for Frost and Tint, from 1 to 100%. Selecting a material resets its intensity to that material’s default.
3. Choose **Try 20 s**. Inspect the actual bar while the countdown runs. **End test** or the end of the countdown releases the test and reinstates any saved VantaGlass material for an active desktop. Finish an existing Windows preferences preview before starting this test.
4. Choose **Save material** to remember the request. If the desktop is stopped, the material waits until you select **Start desktop**. Stopping the desktop or exiting releases the effect. To stop requesting it on future launches, choose **Windows** in the material panel and then **Save material**.
5. On some Windows 11 builds, Explorer can accept a request while leaving its own background visible. High contrast or another shell styling tool can also block the effect. If the appearance stays unchanged, try **Colors & glass**. The bar’s **Clear** button cannot change the Start menu.

The **Taskbar materials** button in **Dock & launcher** opens the same Taskbar tab. The six dock shapes and launcher themes belong to the optional VantaGlass strip and app library. **Undo** on the Windows preferences page does not remove a saved material, dock or frame.

### Start menu

| Setting | Choices | What to check |
| --- | --- | --- |
| Start size | Automatic, Small, Large | Close and reopen Start to compare its footprint. Windows decides the dimensions. |
| Pinned | Hide, Show | Change visibility of the pinned section. Your pins and their order stay intact. An empty section can collapse. |
| All apps | Hide, Show | Show or hide the installed-apps section in Windows Start. The VantaGlass library stays separate. |

Keep **Pinned** or **All apps** visible. To switch from one to the other, set the section you want to **Show** and the other to **Hide** in the same draft. VantaGlass requests the replacement first. The layout options depend on the Windows update and feature rollout. If these options are missing, check **Start settings**. [Microsoft’s Start layout release notes](https://support.microsoft.com/en-us/servicing/os/windows-11/2026/08/kb5120998-windows-11-24h2-25h2-update)

VantaGlass leaves individual Windows pins, pin folders, Recent or Recommended items and their history alone. To group apps yourself, open Windows Start, drag one pinned app onto another and name the folder. Use **Folders** for shortcuts beside the power button and **Start settings** for the sections Windows offers. The **VantaGlass library** button opens the app’s own collection. [Microsoft’s Start menu guide](https://support.microsoft.com/en-us/windows/experience/personalization/customize-the-windows-start-menu)

### Colors & glass

Select **Desktop setup → Taskbar & Start → Colors & glass**. **Taskbar and Start finish** offers six combinations. **Dark glass** and **Light glass** pair the corresponding Windows mode with transparency and no accent. **Accent glass** uses dark mode, transparency and the current Windows accent. **Dark solid**, **Light solid** and **Accent solid** use the same combinations with transparency turned off.

![Windows finishes with scene matching and current accent display](finishes.png)

Choose a finish or select **Match scene** to stage one automatically. Match scene samples the part of the current VantaGlass poster closest to the taskbar. It weighs brightness, contrast and similarity to the Windows accent. It makes a one-time suggestion and does not capture your screen or change the finish continuously.

The three color choices enter the Windows draft. Existing layout edits remain in place. Check the full draft before **Preview 30 s** or **Apply**. The check mark shows the selected combination. The effects status and Windows accent swatch reflect what Windows reports, which can differ from a pending draft. Finish presets pause in high contrast.

| Setting | Choices | What to check |
| --- | --- | --- |
| Windows mode | Dark, Light | Changes the Windows surfaces, including Start and the taskbar. The separate Windows app-mode preference stays untouched. |
| Transparency | Off, On | Compare Start over a contrasting background. Other supported Windows surfaces can also change. |
| Use accent color | Off, On | Uses the current Windows accent on Start and the taskbar. The studio reads the current Windows accent when available. Windows determines intensity. |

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

The [taskbar shape engine](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/NativeTaskbarShape.cs) sets and reads back the [window region](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowrgn). The [Start trial](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/StartGlass.cs) checks class, owner, session, system image, visibility and [extended styles](https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles). Search can take keyboard focus, so the app looks for one eligible visible Start window. It preserves the existing rendering flags and verifies [whole-window opacity](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setlayeredwindowattributes). Closing the menu releases the added style. Check the result visually before keeping it.

The [Windows editor](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/WindowsStudio.cs) and [preference journal](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/WindowsPreferences.cs) manage the preview and recovery cycle. [Windows finishes](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/WindowsFinishes.cs) use this same journal. [Taskbar materials](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/TaskbarMaterial.cs) use the separate temporary [native appearance controls](https://github.com/teja-655/VantaGlass/blob/v2.6.0/src/NativeStyle.cs). The shell owns the final rendering. VantaGlass does not inject an extension or restart Explorer.

- **Auto-hide** uses the documented Windows shell messages for [reading taskbar state](https://learn.microsoft.com/en-us/windows/win32/shell/abm-getstate) and [setting it](https://learn.microsoft.com/en-us/windows/win32/shell/abm-setstate). The edge label uses [the taskbar position query](https://learn.microsoft.com/en-us/windows/win32/shell/abm-gettaskbarpos).
- **Other controls** use a fixed list of current-account DWORD preferences under `Software\Microsoft\Windows\CurrentVersion` in Start, Explorer, Search and Themes. These value names are implementation details that can change with Windows. VantaGlass sends a [settings change notification](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-settingchange) after a successful batch. The notification cannot guarantee an immediate redraw.
- **Build checks** estimate whether the newer Start controls and taskbar size are available. Version 2.6.0 offers those controls for builds 26300 and above, or builds 26100 through 26299 with an update revision of at least 9000. This threshold is a VantaGlass estimate. A Windows feature can still be unavailable on a qualifying build. Compare your Windows Settings page with the [release test report](TEST-REPORT.md). The [automated recovery tests](https://github.com/teja-655/VantaGlass/blob/v2.6.0/tests/WindowsChecks.cs) use a temporary journal and simulated Windows preferences.
