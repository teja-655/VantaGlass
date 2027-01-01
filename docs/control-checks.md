# How VantaGlass tests its controls

The 2.6.0 interaction suite passed **707 assertions** across 18 studio editors on a Windows laptop. It raised **581 button clicks**, exercised **76 slider endpoints** and made **15 text edits**. These counts include repeated actions such as toggling a preference twice or using a calculator keypad. The counts measure interactions. Several clicks can belong to one feature.

The **Shell styles** and **Taskbar & Start** UI tests stop at the draft. A separate drawing suite checks rendered pixels and simulated Windows panel positions. A separate suite checks undo with simulated Windows preferences. See [Windows integration](WINDOWS.md) and the [release test report](TEST-REPORT.md) for the Windows tests and live observations.

## Repeat the checks

1. Download the [Windows release](https://github.com/teja-655/VantaGlass/releases/tag/v2.6.0), verify it and extract the entire ZIP as described in the [setup guide](GUIDE.md#download-and-check-the-app).
2. Open PowerShell in the directory containing the extracted executable. Run the following commands.

~~~powershell
.\VantaGlass.exe --test-controls | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Control checks failed' }
~~~

The app prints a summary on success. A failing assertion stops the run and gives the page and control or behavior involved. Check that the app and media came from the same release. When reporting an issue, include your Windows build, the app version and the failure message. Remove your account name, file paths and personal content first.

## What the suite does

The [test source](https://github.com/teja-655/VantaGlass/blob/v2.6.0/tests/InteractionChecks.cs) creates a hidden WPF studio with fresh sample settings. It locates controls by their accessibility names and raises WPF events in the app. It checks the resulting settings, labels, navigation, validation messages and command callbacks. The settings round trip uses a private temporary directory that the test removes on exit.

| Editor | Behaviors exercised |
| --- | --- |
| Desktop setup | Check scene selection, clock and island switches, controls for moving a desktop, gallery and browser entry points, schedule navigation and collision handling with a simulated second wallpaper player. |
| Dashboard | Separate layout and command checks cover five slots, pins, all supported positions, sizes, colors, playback and focus states. |
| Native finishes | Exercise the six appearance combinations, automatic scene matching, materials, color choices and slider endpoints. Verify the current Windows layout draft survives. |
| Wallpapers | Check Browse and direct play modes. Choose a scene, favorite, pin, queue and reverse each action. Check five filters, search, clearing, reordering, an edge boundary and links to other editors. |
| Schedule | Reject invalid and equal times. Save 00:00 and 23:59, preserve draft edits when enabling weekends, set weekend hours, change both scenes and resume the schedule. |
| Glass clock | Select six faces, copy styles in both directions, check independent day and night colors, reject invalid hex, select fonts, date formats, time zones and nine anchors. Check scale limits, step buttons, caption, calendar, position lock, shortcut strip, visibility and reset. |
| Dynamic island | Select six presets, shapes, motifs, surface, color and power options. Check six anchors, offset limits, placement on a small screen, content switches, shortcuts, delays and visibility rules. Check quick banks, idle actions, artwork options, timeline and the compact media action. A recorder captures media, volume, brightness and shortcut requests without commanding devices. |
| Mouse pointers | Select eight packs, color, smallest and largest sizes, three speeds, animation, click ripple and trail preferences. Confirm the pointer scheme stays inactive. |
| Focus board | Select durations, start, pause, resume, reset and simulate completion. Reject blank tasks, complete, reopen, delete and undo after inserting another item. Preserve an unsent draft when the timer expires. |
| Settings | Test an inactive wallpaper reload, playback preferences, all three battery modes, shortcuts preference and standby navigation. |
| Shell styles | Check six pairs, six frames for each surface, Off, Auto and manual fitting, the companion option, eight accent choices, all nine sliders, optional windows, battery mode, reset, empty styles and navigation to the Windows layout. |
| Taskbar & Start | Choose every real shape draft, test the shared Start opacity slider and presets, verify Remember is unavailable before a real preview, stage the shared transparency comparison, check three system glass alternatives and confirm Midnight Glass preserves a separate auto-hide draft. Select all 34 choices across 15 preferences. Stage and compare the four layout presets. Check the draft, associated previous values, reset and discard, mode and accent dependencies, the empty menu guard and the states of the Preview and Apply buttons. |
| Dock & launcher | Select six shapes, edge, alignment, accent and four launcher themes. Exercise size, opacity, rounding, spacing, glow, compact mode, outline, floating, clock, search, stacking, auto-hide, maximized behavior and folder visibility. The general self-test separately exercises Quick controls including source selection, layout and button assignments. |
| Widgets | Verify gallery counts by group, hide, show, remove and undo. Add a Remote work pack, check for duplicates, undo the pack and exercise the meeting planner. Test tally, checklist, timer completion and restart, stopwatch, calculator error recovery, flashcards, habit check-in and recorded shortcut commands. |
| Lock & standby | Navigate the Standby, Windows lock screen and Screen saver tabs. Check fixed and following scenes, idle delay, video preference, preview and frame controls, album defaults, atmosphere choices, four clock layouts, size, dimming, time, date and battery. Verify lock-picture synchronization stays off. |
| Action wheel | Select each of nine slots, reassign the center, adjust radius and dwell behavior, then reset. |
| Display & audio | Test framing, rotations, fade times, speed, five image adjustments, reset, four monitor modes, secondary scene choice, mute options and wallpaper volume. |
| Playlists | Clear, add, remove, select all, reorder, guard against invalid movement, set interval limits, toggle shuffle, advance once and switch between playlist, Windows theme and schedule. Check folder mode, nested folder consent, all media filters, disabled navigation for an empty folder and Forget. The folder scanner has separate tests with temporary files. |
| Live stats | Enable and disable the monitor preference. Select display styles, positions, update rates and each reading. Verify the snapshot button disables when no readings are selected. |
| App rules | Exercise full-screen, covered-window, battery and focus switches. Save and trim sample application names. |

The final checks reload the saved preferences and verify that out-of-range values and missing data fall back to usable settings. They also confirm the studio remained hidden, with no running desktop, live widgets, tray icon or registered shortcuts.

## What still needs physical or live checks

Routed WPF events can reach controls below the fold. This suite cannot prove that every button is visible, reachable by touch or correctly positioned at every screen scale. It does not open file or color pickers, launch apps, install pointers, change sign-in or lock settings, use the network, register shortcuts or operate real playback devices. A recorded command verifies the request through the UI, while the receiving app or device still needs its own test.

For additional diagnostics use one switch per run. The general self-test checks layouts, models, media entries and widget previews. The video checks exercise the local decoder. The effects checks invoke the image filter, thumbnail and video conversion paths. These depend on Windows media support.

~~~powershell
.\VantaGlass.exe --self-test | Out-Host
.\VantaGlass.exe --test-web | Out-Host
.\VantaGlass.exe --test-standalone | Out-Host
.\VantaGlass.exe --test-videos | Out-Host
.\VantaGlass.exe --test-effects | Out-Host
~~~

For a physical review, check keyboard focus and scrolling at your normal display scale, verify that your monitor arrangement matches the selected wallpaper layout, and confirm that an active player handles the island commands. Test one personalization effect at a time and restore the previous setting after each check. The [setup guide](GUIDE.md) explains how to stop each effect.
