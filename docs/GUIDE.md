# VantaGlass 2.3.0 · A practical desktop guide

VantaGlass puts a clock, moving scenes and optional desktop tools in one Windows app. You can start with the clock, keep a wallpaper you already use, or build a complete day and night setup. This guide follows a laptop through all three choices.

**[Download v2.3.0](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0)** · [Check the ZIP](#download-and-check-the-app) · [Desktop setup](DESKTOP.md) · [Build a day and night desktop](#build-a-day-and-night-desktop) · [Save power](#keep-motion-on-a-laptop) · [Restore Windows](#restore-windows-or-remove-vantaglass) · [Edit the source](#edit-the-source)

![Desktop setup showing the optional Lite Wallpaper controls for the Windows taskbar and Start menu](setup.png)

On first launch, **Desktop setup** offers two routes. Choose **VantaGlass wallpapers** for the built-in player, clock, island and schedule. For Lite’s transparent Windows taskbar and Start menu, [connect a separate Lite Wallpaper installation](#use-lite-wallpaper-for-the-windows-taskbar-and-start-menu). Use one wallpaper player at a time.

The screenshots use demonstration data. A preview shows a design. For the checks actually run on this release and the remaining limitations, read the [test report](TEST-REPORT.md) and [control checks](control-checks.md). See [Windows integration](WINDOWS.md) for the Windows-specific controls and compatibility notes.

For the visual frames around Windows controls, read [Shell styles](STYLES.md). The [feature comparison](COMPARISON.md) distinguishes native preferences, decorative frames and the separate VantaGlass launcher.

## Why these tools live together

The project grew from a desktop setup where a video player, clock, shortcut collection and Windows appearance settings all had different controls. The wallpaper could be visible after a restart while the moving parts were missing. A large clock looked right over one picture and covered the subject in the next. Finding apps meant hunting through shortcuts. Playing a high-resolution video behind a maximized window spent power on motion nobody could see.

VantaGlass brings those decisions into one studio. A shared schedule changes the visual scene and clock style. A separate switch controls video playback. A local app index lets you launch and pin programs without moving your desktop files. You can turn most of these tools off individually.

Some parts still depend on Windows. Explorer hosts the desktop. Windows supplies video decoding, audio sessions, brightness support and the sign-in screen. A graphics driver, codec, organizational policy or different version of Explorer can change what works. The recovery controls below are useful when a preview works but the desktop behaves differently.

## Download and check the app

Use a Windows 11 x64 PC with .NET Framework 4.8. The portable ZIP contains VantaGlass and its media. Its own desktop tools work without Git, a compiler or another wallpaper app. Lite Wallpaper is an optional separate download.

1. Open the [v2.3.0 release](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0) and expand **Assets**. Download the [Windows ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.3.0/VantaGlass-2.3.0-win-x64.zip) and the [matching checksum](https://github.com/teja-655/VantaGlass/releases/download/v2.3.0/VantaGlass-2.3.0-win-x64.zip.sha256). The automatic **Source code** downloads are for building the app yourself.
2. Save both files in the same folder. In File Explorer, open that folder, right-click empty space and choose **Open in Terminal**. In PowerShell, run the block below.
3. Continue only if it prints **Checksum matches**. If the names differ, check whether your browser added a duplicate suffix or you downloaded files from different versions. A checksum compares the ZIP with that release’s published digest. The app is unsigned, so this check cannot establish the publisher’s identity.
4. Right-click the ZIP, choose **Extract All**, and select a permanent folder you control. Keep `VantaGlass.exe`, `media` and `looks` together. Open the extracted executable. If Windows blocks an app you do not trust, leave the protection in place.
5. Leave **Start at sign-in** off until you like the result. Moving or renaming the program later can break its saved startup path.

~~~powershell
& {
    $zip = 'VantaGlass-2.3.0-win-x64.zip'
    $expected = ((Get-Content -LiteralPath "$zip.sha256" -Raw -ErrorAction Stop).Trim() -split '\s+')[0]
    $actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256 -ErrorAction Stop).Hash
    if ($expected -notmatch '^[0-9a-fA-F]{64}$' -or $actual -ne $expected) {
        throw 'Checksum mismatch. Stop and check both downloads.'
    }
    'Checksum matches'
}
~~~

### Update an older copy

Before upgrading, turn off **Start at sign-in** in the old copy if enabled. Use **Exit and restore** in the tray. Back up your local settings and imported media as described [below](#keep-the-setup-after-a-restart). Extract the new version into a separate folder. Open the new executable and check your clock, saved scenes and widgets. Re-enable sign-in from the copy you intend to keep.

Both versions use the same local settings folder. Starting a second copy can bring the first one to the front. Check the version in the studio sidebar if the new editors are missing.

### Choose how much to turn on

| What you want | What to choose | What you should see |
| --- | --- | --- |
| Lite’s transparent taskbar and Start | Connect Lite in **Desktop setup**, choose **Clear both**, then **Apply in Lite**. | Lite styles the actual Windows surfaces where supported. |
| Decorative frames only | Open **Shell styles**, select a pair and choose **Try 45 s**. | Frames follow supported Windows surfaces without starting wallpaper playback. |
| Windows layout preferences | Open **Taskbar & Start** with the desktop off. Try a reversible change. | Windows handles the result. The VantaGlass wallpaper player stays off. |
| Just the clock | Leave the desktop stopped. In **Glass clock**, enable **Clock only**. | Your existing background with a VantaGlass clock. |
| Tools over a different wallpaper player | In **Settings**, turn **Wallpaper player** off. Choose **Start desktop**. | Widgets, dock or island according to your settings. The status says **Player off**. |
| The complete setup | Exit any other wallpaper player, enable **Wallpaper player**, then choose **Start desktop**. | A scene and the desktop tools you have enabled. |

Minimize the studio and use **Win+D** to inspect the desktop. Double-click the tray icon to come back. Look under the hidden icons arrow if needed. Closing the studio can keep it running in the tray when a desktop tool, focus timer or conversion is active. Use **Exit and restore** when you want the program to stop.

### Use Lite Wallpaper for the Windows taskbar and Start menu

Open [**Desktop setup**](DESKTOP.md). If Lite Wallpaper 4 is already installed in its default location, choose **Open Lite** and continue at step 2.

1. Choose **Get Lite Wallpaper** to open the original installer link in your default browser. Save `LiteWallpaper-4.1.4-Setup.exe` and wait for the download to finish. Back in VantaGlass, choose **Check installer** and select the downloaded file. VantaGlass checks its size and SHA-256 checksum locally. If either differs, leave it unopened and check the [official Lite Wallpaper 4.1.4 release](https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.4). If the checksum matches and you trust the installer, run it yourself and keep the default installation location.
2. In Lite, apply a wallpaper and save both taskbar and Start styles. Return to VantaGlass and choose **Refresh**. If VantaGlass asks to stop its own desktop tools, accepting turns off its desktop, independent clock, frames and active pointer effects. Saved designs and applied Windows preferences remain.
3. Choose **Clear both** for a Clear taskbar and Crystal Start menu. This creates a draft. For a different look, try **Midnight Glass** or **Nightfall**. Under **Taskbar** adjust opacity, corners and edge light. Under **Start menu** adjust material, size, opacity and corners.
4. Choose **Apply in Lite** to save both styles together. Look at the Windows taskbar and press the Windows key to inspect Start. **Refresh** rereads the saved settings and live status, replacing any unapplied draft. The actual effect depends on Windows and other styling tools.
5. To reverse the last pair, choose **Undo Lite** while Lite is running. VantaGlass keeps one previous pair. If someone has since edited a managed style in Lite, undo can stop to preserve that edit. Use **Open full Lite editor** to review it. Undo covers these styles only. It leaves the wallpaper, Windows preferences and other desktop tools alone.

**Play with Lite** offers the three bundled scenes. Confirming replaces the Lite wallpaper selection. Keep the VantaGlass media folder in place. **Lite playback** includes **Pause** and **Resume**. **Previous** and **Next** need a Lite playlist. Set Lite schedules, widgets, clocks and island options in its own editor.

To switch back, exit Lite using its tray menu, choose **Refresh** in Desktop setup, then open **VantaGlass wallpapers**. Enable sign-in in just the player you want to run. The optional VantaGlass dock and [Shell styles borders](#shell-styles) are independent of Lite and start off.

## Build a day and night desktop

This walkthrough uses the included art. It pairs a cooler daytime scene with a darker crimson night and keeps the clock readable through the change. You can do this without importing any personal files.

### 1. Choose the scenes

These steps use VantaGlass as the active player. In [**Wallpapers**](studio.png), **one click on a scene starts it**. Try **Midnight Sakura** or **Crimson Eclipse**. If **Still images only** is enabled, the app asks before turning motion back on. **Sakura Crossing** is the still alternative. The bundled movies are silent 18-second loops rendered at 1920 × 1080 and 20 frames per second.

To inspect a video first, choose **Browse** before clicking a tile. Select the scene, then **Preview** for a muted preview. Choose **Apply now** or **Start with this scene** when ready. **Enable click to play** brings back one-click playback. If Lite is running, applying a bundled scene can instead prompt you to **Play in Lite**.

A manual VantaGlass choice lasts until the next scheduled switch. To use the same scene every day, assign it in **Schedule**. Lite follows its own schedule.

![Wallpaper library with the active scene, preview and gallery controls](studio.png)

### 2. Set the hours

Open [**Schedule**](schedule.png). Press the arrow beside **Day scene** until it shows Midnight Sakura. Set **Night scene** to Crimson Eclipse. The arrows save scene choices immediately.

Enter `07:00` for day and `20:00` for night, then choose **Save hours**. These are local 24-hour times even if your clock displays AM and PM. Day must start earlier than night. The night period crosses midnight. Turn on **Weekend hours** if Saturday and Sunday should begin later.

Test both sides immediately with **Use day** and **Use night**. Choose **Resume schedule** afterward. At 19:55, for example, a temporary scene normally lasts five minutes. At 20:05, the next regular switch is tomorrow morning.

### 3. Blend the clock into both backgrounds

In [**Glass clock**](clock.png), choose **Day** and try **Glass** with **Scene** color. For **Night**, try **Cinema** with a pale rose tint. For a custom crimson, type `#FF3559` into the color field and choose **Set**. Check the numerals against the brightest area of each picture. If the time vanishes over a highlight, move it toward a quieter part of the image before increasing opacity.

Use **Edit full screen**. Drag the time, scroll or use **+** and **−** to resize, then switch the preview between **Day** and **Night**. **Move toolbar** clears the area beneath the controls. Choose **Save layout** or press **Esc** to discard layout edits.

The faces and colors can differ by profile. Both share size and position, so check both before saving. Turn on **Lock position** when the placement looks right. If you lose the clock, use **Reset clock** in the studio. Use **Clock with live desktop** for the full suite and **Clock only** for the stopped-desktop mode.

Click the desktop clock to show its calendar. Select **Pinned** to open the calendar automatically or **Off** for a cleaner layout. Right-click the clock to return to its editor. **Second time zone** shows another location under the main time. For a city outside that short list, add a **World clock** widget.

### 4. Decide what changes the scene

[**Playlists**](playlist.png) offers four switching modes. Choose **Schedule** for the setup above. **Windows theme** pairs your day and night scenes with the Windows app theme. **Playlist** rotates through a queue. **Folder** rotates through the media in one local directory.

To try a rotation, add a few scenes with **+ Playlist** in Wallpapers. In Playlists, use **Up** and **Down**, set the interval and choose **Next scene** to test. **Shuffle** avoids consecutive repeats when several scenes are available. An empty queue can be populated from available scenes when you enter playlist mode.

### 5. Rotate a local folder

1. Go to **Playlists → Folder → Choose folder**. Pick a folder on a local drive containing pictures or videos. Turn on **Include subfolders** if you also want nested folders. This starts off and resets when you switch to another folder. One scan visits up to 256 folders including the root, 10,000 entries and 2,000 supported media files. It skips links, offline items and hidden or system entries.
2. Choose **All media**, **Images** or **Videos**. With All media, a matching image such as `Night.jpg` supplies the still poster for `Night.mp4` in the same folder and stays out of the rotation as a separate picture. Videos without matching posters use Sakura Crossing for still playback.
3. Choose **Time on each scene** and optionally enable **Shuffle**. Use **Previous** and **Next scene** to check the sequence. **Start desktop** with the wallpaper player enabled to see playback.
4. Add a picture to the folder. VantaGlass normally checks for changes every 30 seconds while active. Choose **Rescan** to check now. When no matching media is available, the day and night schedule takes over. Lock and standby use the scheduled or fixed scene during folder playback.
5. Choose **Forget** to clear the folder reference and return to the schedule. Your files stay where they are. Folder scenes remain separate from your gallery and shared looks.

A temporary scene takes precedence until its next boundary. **Resume schedule** returns to timed switching and ends theme, folder or playlist mode. You can use the same image in both slots and still have a different clock face at night.

## Keep motion on a laptop

Start with one screen, muted playback and one or two widgets. Compare your normal workload before adding more tools. Performance depends on the graphics hardware, codec, display count and which windows are covering the desktop.

| Situation | Settings to try |
| --- | --- |
| Plugged in | Use an included 1080p scene. Keep **Pause behind a window** and **Pause in full screen** enabled. |
| On battery, motion still wanted | In **Settings → On battery**, try **Half**. Leave **Play only on AC** off. Half changes playback speed. It does not promise half the power draw. |
| Long travel day | Choose **Pause** on battery or **Still images only**. Disable clock seconds, pointer trails and animated edge glow. Lengthen the stats refresh interval. |
| Meeting, game or video editor | In **App rules**, select the relevant executable with **Browse** or enter comma-separated names and choose **Save rules**. Playback pauses while a matched app is in the foreground. |

### Make a lighter copy of a video

1. In **Wallpapers**, choose **Browse** to inspect scenes without applying them. Drag in a local file or choose **+ Import**. The library keeps a reference to the source. Leave it in its permanent location. If Windows cannot extract a thumbnail, the studio may ask for a matching still picture.
2. Select the video and open [**Display & audio**](display.png). **Fit** keeps the entire picture. **Fill** fills the screen by cropping. **Center** keeps the image at its original scale, and **Stretch** can change its proportions.
3. In **Local video optimizer**, select **1080p** for a high-resolution source or **720p** for a smaller copy. Allow the conversion to finish. A new H.264 copy is added to the library. The target is a maximum size, with the original aspect ratio preserved.
4. Return to **Wallpapers** and compare the new item with the original. Assign the copy to the desired schedule slot or playlist. Creating a copy alone leaves existing assignments in place.
5. Use **App rules** and [**Live stats**](stats.png) to compare. In Live stats, select CPU, memory and graphics, choose a corner, then **Test readings**. GPU counters depend on the driver. An unavailable reading is different from zero load.

![Display settings with the preview, framing and playback controls](display.png)

For multiple displays, try **Primary** first. **Mirror** repeats the scene, **Separate** selects another scene for secondary screens, and **Span** uses the combined area. Mirror and Separate can need additional decoders. Return to Primary if playback or app switching slows.

Brightness, contrast, saturation, hue, sharpening and rotation here affect the wallpaper. The island’s display brightness control can change supported display hardware. Wallpaper volume affects imported video on the primary display. **Mute under other audio** checks output-session level meters on the default device. It does not capture a recording.

### Bring in a web image or clip

Use **Wallpapers → From URL** only with a direct HTTPS media link you trust and have permission to use. Read the displayed host before choosing **Download**. The host receives a network request. A webpage, sign-in page, shortened link or redirect can fail. The importer limits images to 32 MiB and videos to 256 MiB. A supported extension still needs a working Windows decoder. A local H.264 MP4 is a good first test.

## Put everyday tools within reach

### Widgets and focus

Start with **Widgets → Packs**. Choose **Essentials**, **Study desk**, **Remote work**, **System monitor** or **Quick access**. Each pack shows its contents and how many cards it would add. Existing cards count even when hidden. Choose **My widgets → Undo pack** before editing the new cards if you want to remove the latest batch.

To choose from the 55 individual types in [**Widgets**](widgets.png), pick a group, choose **+ Add** and give the widget a short title. Preview the color, size and background opacity. Save it and choose **Start desktop** if the desktop is off. Minimize the studio and drag the widget title. Use the edit button or **My widgets** to lock it, enter X and Y positions or return to automatic placement.

![Widget catalog with digital and analog clocks, calendar and countdown previews](widgets.png)

Try a practical set of three.

- **Time → World clock** can show another work location. Duplicate it, choose a second Windows time zone and change its title.
- **Personal → Checklist** accepts up to eight lines. It has its own checkmarks. **Personal → Task board** reads the tasks you keep in the focus editor.
- **Goals → Focus goal** shows how many sessions you completed today. In [**Focus board**](focus.png), type a task and press **Enter**, choose a session length, then start. Turn on **Pause during focus sessions** in [**App rules**](rules.png) if motion is distracting. Daily totals reset at the local date change.

For a time-zone comparison, select **Time → Meeting planner**. Choose two Windows zones to display beside local time. On the desktop card, step forward or back in 30-minute increments for up to 24 hours. Check the date alongside the time for each city, then select **Now**. The planner does not send invitations.

In each widget editor, set **Power source** to **Always**, **Plugged in** or **Battery**. Check **Limit hours** for a local time range. For example, `20:00` to `07:00` runs overnight. The end time is excluded. Both conditions must match for a scheduled card to appear.

**Hide** keeps a widget’s settings. **Remove** offers an undo for the latest removal. Use **Duplicate** when you want another instance with its own position and content.

The weather widget is optional. If you enable city lookup, VantaGlass sends the entered city to `geocoding-api.open-meteo.com` and the matched coordinates to `api.open-meteo.com`. It uses the first match, so check the displayed city and country. The widget refreshes about every 30 minutes while visible. It uses [Open-Meteo](https://open-meteo.com/) and [GeoNames](https://www.geonames.org/). Review the [provider’s noncommercial terms](https://open-meteo.com/en/terms). Clear the lookup checkbox, hide the widget or remove it to stop new requests.

### Quick controls

For a small playback dashboard, open **Dock & launcher → Quick controls → Open remote** or right-click the tray icon and choose **Quick controls**. It appears above the taskbar on your primary display. Move the pointer away for 15 seconds or press **Esc** to close it. The dock can stay off.

- **Wallpaper** steps between VantaGlass scenes. Moving scenes have a pause button. Videos also have a wallpaper audio button. Still pictures offer links to the gallery and display settings.
- **Windows media** sends previous, play/pause and next commands to the active Windows player. Its mute button changes **system sound**. When VantaGlass wallpaper playback is off, this is the available source. With wallpaper playback on, use the source button to switch.
- **Customize** sets the initial source, color, position, size and two shortcuts. Choose from **Apps**, **Focus**, **Files**, **Stats** and **Studio**. Choosing the other shortcut swaps their positions. Select the time to open the clock editor.
- **Keep on desktop** pins the remote while the VantaGlass desktop runs. It hides during detected full-screen activity and standby. Choose **Unpin** or close the remote to release it.

### Dock & launcher

Open **App library** from the studio or tray. Search for a program, then choose its star or press **Ctrl+D**. Repeat for your daily apps. Pinning changes the VantaGlass collection and dock. Your desktop shortcuts, files and Windows Start pins stay where they are.

In [**Dock & launcher**](dock.png), turn on **VantaGlass dock**. Try **Islands** for grouped controls, **Unified** for one bar or **Clear** for icons without a plate. Pick an edge and alignment, then size the buttons. Auto-hide leaves a small handle you can hover over. If the dock covers other programs, turn off **Keep above apps**.

Adjust the launcher theme, scale and corners, then close the app library and choose **Open launcher** to inspect it. Type to search, use the arrow keys and **Enter** to open a selection, or press **Ctrl+F** to reveal a hidden search field. **F5** refreshes the catalog. **Esc** clears the search or closes the library. The dock can fit up to 16 pins. If an app appears in the library but has no room on the dock, reduce the button size or hide the dock clock.

For the optional **Windows taskbar** effects, start the VantaGlass desktop first. Try **Clear**, **Frost** or **Tint** and select **Windows** to release the effect. Another taskbar manager can prevent the effect from applying. The VantaGlass dock works independently.

### Shell styles

![Shell styles editor with a taskbar and Start sample](styles.png)

Use these controls for optional decorative borders. For Lite’s taskbar and Start materials, go to [Desktop setup](DESKTOP.md). For built-in Windows preferences, go to [Taskbar & Start](#taskbar--start).

1. Open **Shell styles**. Pick **Midnight** for a crimson Islands and Halo pair, or **Noir** for a slim Rail and Sill with your scene accent. Other pairs are **Ember**, **Fjord**, **Petal** and **Pearl**.
2. Select **Try 45 s**. Reveal the Windows taskbar and open the Windows Start menu. Check the placement status below the preview when you return. The sample uses demonstration icons. **End trial** restores the previous styles early.
3. Under **Taskbar**, try **Auto** spacing with **Islands** or **Tiles** on a horizontal bar. Button matching is approximate. Use **Manual** and adjust **Center span**, **Center offset** and **Tile count** if the frame misses the buttons. Adjust **Edge gap** for space around the bar. Under **Start menu**, choose a frame and adjust **Menu clearance**. Enable **Companion panel → Auto** if you also want to frame a visible phone panel.
4. Under **Color & glow**, choose **Scene** or a custom color. Adjust **Rim glow**, **Tint strength**, **Stroke** and **Corner radius**. For thinner outlines, try a 1 px stroke and reduce the tint until labels read easily.
5. **Other windows** offers corner accents for a foreground, unmaximized File Explorer window and frames for supported shell panels. **Battery saver** reduces how often VantaGlass checks placement while unplugged.
6. Select **Apply styles** to keep the settings for future launches. **Reset draft** loads the saved choices. **Stop styles** turns off the frames. You can also choose **Stop shell styles** in the tray.

The visual layer is click-through. VantaGlass draws in separate windows without injecting code into Explorer. Windows decides how its controls are arranged and blurred. The frames disappear when VantaGlass exits. For compatibility details, see [Shell styles](STYLES.md).

### Taskbar & Start

This editor offers 15 Windows preferences and works while the VantaGlass desktop is off or on. On supported horizontal taskbars, try **Taskbar → Taskbar size → Small** to reduce bar height. For the separate VantaGlass app strip and library, use **Dock & launcher** above. Read [Windows integration](WINDOWS.md) for supported controls and compatibility notes before changing Windows or combining shell tools.

![Taskbar & Start with the Windows preview, apply and undo controls](windows.png)

1. Open **Taskbar & Start**. Choose one change so you can see its effect clearly.
2. Choose **Preview 30 s** where available. Check the real Windows taskbar and Start menu while the countdown runs. Let the preview expire to return to your previous configuration.
3. Choose **Apply** only for changes you intend to keep. Check the result in Windows. Explorer can ignore or reset some appearance effects.
4. To reverse a committed change, return to **Taskbar & Start** and use **Undo**. Manually applied Windows changes can survive **Exit and restore**. Undo them here before removing the app.

The **Windows Settings** buttons take you to the system’s own editors. **Start settings** opens layout and section options. **Folders** controls shortcuts beside the power button. **Taskbar settings** opens the system tray and taskbar options. **Colors** opens the Windows palette. Available choices vary by Windows version. If you change a value inside Windows Settings, return there to undo it.

### Dynamic island and action wheel

1. In [**Dynamic island → Style**](island.png), try **Cinema** for a crimson pill, a steady glow and a compact media title. Use **Preview expanded** to see a sample. In **Position**, choose an anchor and adjust the offsets to leave room for your apps.
2. Turn on **Show on desktop**, start the VantaGlass desktop and play a track in a compatible Windows player. Choose **Show island** to try the live controls. The island can show a compact play button and expanded previous, play/pause and next controls. Volume and brightness can affect the device.
3. Under **Content**, choose **Now playing**, **Cover art** and **Track position**. Artwork, duration and seeking depend on what the player shares with Windows. A progress bar can be read-only. The studio preview uses sample data.
4. Enable **Expanded shelf** and **Quick banks** to switch between **Shortcuts**, **Desktop** and **Settings**. Assign four actions under **Shortcuts**. **Desktop** offers day and night scenes, wallpaper pause and decorative standby. **Settings** opens network, Bluetooth, power or display controls.
5. Under **Behavior**, choose how the controls open, adjust **Panel motion** and set foreground-app exceptions to hide the island or move it to the opposite edge. With an animated glow, **Save power** holds the edge still on battery.

If Lite runs the desktop, use **Desktop setup → Open full Lite editor** for its island.

In [**Action wheel**](wheel.png), assign the center and surrounding slots. Try **Apps**, **Focus**, **Day** and **Night** first. Use **Choose app** or **Choose folder** for a trusted local destination. Test the wheel in click mode before turning on **Launch on dwell**, which opens an outer action when the pointer rests there. The center remains click-only.

### Mouse pointers

Open [**Mouse pointers**](pointers.png) and preview a pack. Choose a color and size, then try its animation speed. **Apply pack** changes the current pointer roles. **Restore** reloads your saved Windows scheme. Try this once before enabling **Apply with desktop**.

**Export pack** writes cursor files for use in Mouse Properties. If you manually save a Windows pointer scheme using them, keep those files in a permanent location. Windows continues to use that scheme until you select another one. If motion becomes distracting, turn off trails and click ripples before changing packs.

### Standby and the Windows lock screen

Open [**Lock & standby**](lock.png). Choose a fixed scene or follow the active wallpaper. Adjust dimming, clock layout, size and the time, date and battery indicators. Use **Try standby** to inspect the full-screen scene before setting an idle interval.

**Standby is decorative. Press Win+L when you need to secure the computer.** Windows manages locking, sleep and sign-in. VantaGlass can request a still cover for the Windows lock picture with separate confirmation. **Sync the Windows picture** updates it when the selected source changes while the desktop runs. Turning sync off stops future updates. The last picture remains until you change it in Windows.

## Keep the setup after a restart

1. In [**Settings**](settings.png), choose **Save look** if you want a reusable style. Then start the desktop or turn on **Clock only**, depending on how you want the next session to look.
2. Turn on **Start at sign-in** after moving the extracted app to its permanent location. Sign-in starts the app for your Windows account. If you use Lite for playback, enable sign-in there instead. Manually saved Windows settings and running VantaGlass effects have separate lifetimes.
3. At the next sign-in, look for the tray icon. If motion is missing, open the studio and check the status under its navigation panel before changing the schedule.

### Share a look or make a private backup

A `.vglass` look is a portable selection of style settings. It can carry built-in scene choices, schedule, face colors, a pointer design, island styling and dock preferences. Custom media falls back to bundled scenes with confirmation. Loading a look returns to scheduled switching and can change which cover an existing lock sync uses.

Try **Settings → Your data → Load look → Midnight Glass** for a 150% clock with a glass day face and crimson Cinema night face. Review the schedule in the confirmation dialog. After applying, check the clock position again because loading this preset resets its anchor to the upper left. The preset leaves Windows preferences and the power policy alone.

For a private backup, exit the app, then copy `%LOCALAPPDATA%\VantaGlass` and any original media you imported from other folders. Your settings can include task text, widget content, local paths and pins. Keep that folder private. The **Open folder** button in Settings helps locate it. A look file leaves out this personal content.

## Troubleshooting by symptom

| What you see | What to check first |
| --- | --- |
| **Apply in Lite** is missing or disabled | Check for Lite Wallpaper 4 in its default location. Open Lite, apply a scene, save both styles and choose **Desktop setup → Refresh**. Selecting a preset alone creates a draft. |
| Start still looks opaque | Confirm **Clear both → Apply in Lite**, open Start once, then choose **Refresh** to inspect both statuses. Check Lite’s editor and any competing taskbar tools. **Shell styles** only changes borders. |
| Clicking a gallery tile changed the desktop | Use **Schedule → Resume schedule** for VantaGlass. Choose **Browse** before selecting another scene. If you confirmed a Lite change, reselect your previous wallpaper in Lite. |
| The island preview shows a song but the desktop has no controls | Start playback in a Windows media app, check **Content → Now playing** and allow several seconds. Some players do not report media information or support seeking. |
| Wallpaper visible but no clock or widgets after restart | Check the tray, **Start at sign-in**, the desktop state, the two clock switches and **My widgets → Show**. If you moved the folder, re-enable startup from its new location. |
| Windows changes stayed after closing the studio | Use **Taskbar & Start → Undo**. An applied change has a different lifetime from a timed preview. See [Windows controls](WINDOWS.md) for recovery details. |
| A frame seems missing | Open **Shell styles**, select **Try 45 s**, reveal the taskbar or open Start, then check placement status. High contrast pauses the frames. |
| A widget appears to be missing | Open **My widgets** and check Show, Power source and Limit hours. An overnight card may be outside its active hours. |
| The folder falls back to the schedule | Check for a matching local file. If it is in a nested folder, turn on **Include subfolders**. Choose **Rescan**. |
| The dock changed but Start still looks the same | **Dock & launcher** controls the VantaGlass strip and library. Use **Shell styles** for a frame and **Taskbar & Start** for native preferences. Check for another app managing the same effect. |
| A still picture when motion is expected | Uncover the desktop for several seconds. Check the selected scene, **Wallpaper player**, **Still images only**, Play/Pause, battery mode, focus sessions and app rules. A photo or fallback poster has no motion. |
| Wrong image or clock at night | Check Windows local time, weekend hours, manual overrides and **Playlists → Switch scenes**. Choose **Resume schedule** for predictable hours. |
| Green line, frozen frames or an empty desktop after Explorer restarts | Use **Settings → Wallpaper recovery → Reload**. Try the bundled MP4, one screen, standard speed and neutral visual adjustments. The player retries stalls. It cannot diagnose a colored line in otherwise advancing video. |
| Imported clip shows a poster or no sound | Preview it in a Windows player. Try H.264 MP4. Check the source for audio, then check wallpaper mute, volume and full-screen or other-audio rules. Both supplied loops are silent. |
| App missing from the library | Refresh with **F5** and search **All apps**. The catalog reads supported shortcuts and Store apps. An executable without a registered shortcut may be absent. |
| Shortcut or system control does nothing | Check **Global shortcuts** and whether another app owns the same keys. Use the tray as a fallback. Media controls, brightness and graphics readings depend on Windows support. |
| A settings warning appears | Open the local preferences folder. Preserve `settings.json`, any `.bak` and `unreadable-*.json` copies before making recovery changes. Close the app before restoring your own backup. |

## Restore Windows or remove VantaGlass

1. Turn off **Start at sign-in**, **Apply with desktop** and any lock-picture sync you enabled.
2. If you changed Lite’s appearance and want the previous pair back, use **Desktop setup → Undo Lite** while Lite is running. Removing VantaGlass leaves the separate Lite installation and any saved Lite changes in place.
3. In **Shell styles**, select **Stop styles**. In **Mouse pointers**, choose **Restore**. In **Taskbar & Start**, use **Undo** for Windows changes you want to reverse. Restore any other Windows preferences you set manually, including a prior lock picture or pointer scheme.
4. Choose **Stop desktop** if active, then disable **Clock only** if the independent clock remains. Use **Exit and restore** in the tray or Settings.
5. If Lite still uses a bundled VantaGlass scene, choose another wallpaper in Lite before deleting the media. To uninstall the portable app, remove its extracted program folder after exiting. Review the local preferences directory separately. It can hold downloads, generated posters and optimized videos you may want to keep. Do not remove cursor files that an active Windows scheme still uses.

## Edit the source

Download and extract the [v2.3.0 source ZIP](https://github.com/teja-655/VantaGlass/archive/refs/tags/v2.3.0.zip) or check out the [tagged source](https://github.com/teja-655/VantaGlass/tree/v2.3.0). Open PowerShell in the directory containing `build.ps1`. Keep the source, tests, scenes and looks together. Use the x64 .NET Framework compiler and Windows metadata installed with Windows. If script execution is managed by your organization, use its approved build process.

~~~powershell
.\build.ps1 -Test
.\build\2.3.0\VantaGlass\VantaGlass.exe --test-controls | Out-Host
.\build.ps1 -Preview
.\build.ps1 -Package
~~~

**Test** compiles and runs the built-in checks and control suite. Use **--test-controls** separately to repeat the interactions listed in [control checks](control-checks.md). **Preview** also renders editor screenshots under `docs`, so run it in a working copy. **Package** produces a versioned portable ZIP and checksum in `build`. Use the [test report](TEST-REPORT.md) for the separate Windows media diagnostics. Passing a layout test does not prove that Explorer, a video driver or a particular laptop display supports an effect.

### How the pieces fit together

| Where to look in the source | What it controls |
| --- | --- |
| `src/Program.cs`, `src/Studio.cs` and `src/Studio.xaml` | Startup, tray controls, the navigation frame and the shared update loop. A change saves preferences, refreshes running tools and redraws the relevant page. |
| `src/DesktopSetup.cs`, `src/LiteDesktop.cs` and `src/LiteSetup.cs` | Desktop selection, optional Lite installer verification, playback commands, style drafts and undo. |
| `src/DashboardCard.cs` and `src/DashboardStudio.cs` | Quick controls appearance, shortcuts, Windows media commands and automatic dismissal. |
| `src/Model.cs` and the option files | Local schedules, temporary overrides, scene IDs, validation and saving. `src/Look.cs` defines which settings can travel in a shared look. |
| `src/Playback.cs`, `src/WallpaperEngine.cs` and `src/WallpaperNative.cs` | Scene selection, play and pause decisions, Windows desktop attachment and recovery. |
| `src/MediaTools.cs` and `src/ColorGrade.cs` | Local poster extraction, conversion, GIF playback and visual adjustments. |
| `src/GlassClock.cs`, `src/Widget*.cs` and `src/Island*.cs` | Drawing the clock, independent widget instances and interactive island controls. |
| `src/Launcher.cs`, `src/Dock*.cs` and `src/Pointer*.cs` | The local program catalog, dock construction, original pointer drawing and export. |
| `src/FolderRotation.cs` | Folder selection, file filtering, posters, changes and rotation timing. |
| `src/SurfaceStudio.cs`, `src/SurfaceArt.cs` and `src/SurfaceHost.cs` | Frame editor, drawing routines and placement over supported Windows surfaces. |
| `src/WindowsStudio.cs` | The Taskbar & Start editor and links to Windows Settings. For changes to this page, also review the recovery steps in [Windows controls](WINDOWS.md). |
| `tests` and [the artwork guide](https://github.com/teja-655/VantaGlass/blob/v2.3.0/artwork/README.md) | Diagnostics and the offline renderers for rebuilding the bundled loops and icon. |

### Try one small change

1. Open `src/WidgetActions.cs` in a text editor and find `case "quote":`. The seven strings in `thoughts` correspond to Sunday through Saturday. Replace today's line inside its quotation marks and save the file as UTF-8.
2. Close any running copy with **Exit and restore**. Run `.\build.ps1 -Test` from the source folder. Wait for the test result before continuing.
3. Open `build\2.3.0\VantaGlass\VantaGlass.exe` and go to **Widgets → Personal → Thought of the day**. Check the preview for your line. The app uses your regular preferences, so you can inspect the sample without adding a widget.
4. Close the program before building again. Keep your changes in a separate working copy or a Git branch. If you publish them, include only the source and artwork you intend to share.

The [code license](../LICENSE) and [artwork terms](../MEDIA.md) cover different material. If you distribute a custom version, review both and include only media you have permission to share.
