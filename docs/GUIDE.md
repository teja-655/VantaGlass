# VantaGlass 2.6.0 · A practical desktop guide

**[Download the Windows EXE](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe)** · [Verify your download](#download-and-check-the-app) · [Desktop setup](DESKTOP.md) · [Browser wallpapers](#browser-wallpapers) · [Dashboard](#dashboard) · [Transfer a desktop](#move-a-desktop-to-another-pc) · [Restore Windows](#restore-windows-or-remove-vantaglass) · [Edit the source](#edit-the-source)

VantaGlass runs its own wallpaper player, glass clock, island and dashboard. On a new Windows 11 x64 PC, put the EXE in a folder you plan to keep, open it, and choose **Desktop setup → Start desktop**. No separate wallpaper utility is required. If another player is running, exit that player from its tray menu first.

![Desktop setup with the day and night scenes, Dashboard, Browser wallpaper and Taskbar & Start](setup.png)

With fresh settings, **Midnight Sakura** runs from 07:00 to 20:00 and **Crimson Eclipse** runs overnight. Minimize the studio to see the desktop. The clock and island start with it. The extra dock and shell frames start off. Select **Dashboard** for the compact controls, or **Taskbar & Start** to preview changes to the real Windows surfaces.

Opening a second copy can bring an older version to the front. If the sidebar does not show **2.6.0**, [exit the old copy](#update-an-older-copy) and open the new file again.

The screenshots use demonstration data. A preview shows a design. For the checks actually run on this release and the remaining limitations, read the [test report](TEST-REPORT.md) and [control checks](control-checks.md). See [Windows integration](WINDOWS.md) for the Windows-specific controls and compatibility notes.

For the visual frames around Windows controls, read [Shell styles](STYLES.md). The [feature comparison](COMPARISON.md) distinguishes native preferences, decorative frames and the separate VantaGlass launcher.

## Why these tools live together

The project grew from a desktop setup where a video player, clock, shortcut collection and Windows appearance settings all had different controls. The wallpaper could be visible after a restart while the moving parts were missing. A large clock looked right over one picture and covered the subject in the next. Finding apps meant hunting through shortcuts. Playing a high-resolution video behind a maximized window spent power on motion nobody could see.

VantaGlass brings those decisions into one studio. A shared schedule changes the visual scene and clock style. A separate switch controls video playback. A local app index lets you launch and pin programs without moving your desktop files. You can turn most of these tools off individually.

Some parts still depend on Windows. Explorer hosts the desktop. Windows supplies video decoding, audio sessions, brightness support and the sign-in screen. A graphics driver, codec, organizational policy or different version of Explorer can change what works. The recovery controls below are useful when a preview works but the desktop behaves differently.

## Download and check the app

Use Windows 11 x64 with .NET Framework 4.8. Choose **one** download from the [2.6.0 release](https://github.com/teja-655/VantaGlass/releases/tag/v2.6.0). Choose the standalone EXE if you want to [export a Windows screen saver](#optional-windows-screen-saver). The browser scenes use the Windows WebView2 runtime. The local pictures and movies work independently of the browser.

| Download | How to start | SHA-256 |
| --- | --- | --- |
| [Single EXE](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe) | Save the file in a permanent folder and run it. The app prepares its included media and looks under `%LOCALAPPDATA%\VantaGlass\Bundled\2.6.0`. | [EXE checksum](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe.sha256) |
| [Portable ZIP](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.zip) | Select **Extract All**, then open `VantaGlass.exe` in the extracted folder. Keep `media` and `looks` beside it. The ZIP also includes the guides. | [ZIP checksum](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.zip.sha256) |

The automatic GitHub **Source code** downloads are for [building the app](#edit-the-source). You can run the release without Git or a compiler.

To verify the file, download its matching checksum into the same folder. In File Explorer, right-click the folder background and choose **Open in Terminal**. Use the PowerShell block below. For the ZIP, change the extension on the first line inside the block to `.zip`.

~~~powershell
& {
    $file = 'VantaGlass-2.6.0-win-x64.exe'
    $expected = ((Get-Content -LiteralPath "$file.sha256" -Raw -ErrorAction Stop).Trim() -split '\s+')[0]
    $actual = (Get-FileHash -LiteralPath $file -Algorithm SHA256 -ErrorAction Stop).Hash
    if ($expected -notmatch '^[0-9a-fA-F]{64}$' -or $actual -ne $expected) {
        throw 'Checksum mismatch. Stop and check both downloads.'
    }
    'Checksum matches'
}
~~~

A matching digest confirms that the file matches that release’s checksum. The application is unsigned. This check cannot establish the publisher’s identity. Leave Windows protection in place if it blocks a file you do not trust. Choose **Start at sign-in** only once you are happy with the result and file location.

### Update an older copy

Before upgrading, turn off **Start at sign-in** in the old copy if enabled. Use **Exit and restore** in the tray. Back up your local settings and imported media as described [below](#keep-the-setup-after-a-restart). Place the new EXE or extract the new ZIP in a separate folder. Open the new executable and check your clock, saved scenes and widgets. Re-enable sign-in from the copy you intend to keep.

Both versions use the same local settings folder. Starting a second copy can bring the first one to the front. Check the version in the studio sidebar if the new editors are missing.

### Choose how much to turn on

| What you want | What to choose | What you should see |
| --- | --- | --- |
| Windows glass | In **Taskbar & Start → Colors & glass**, stage **Dark glass** and try **Preview 30 s**. | Windows controls blur and opacity. For the bar itself, try [Explorer taskbar material](WINDOWS.md#taskbar-material). |
| Dashboard only | Choose **Dashboard** in the studio. Press **Esc** or click away to dismiss it. | Focus, Windows media and shortcuts work even with wallpaper playback off. |
| Decorative frames only | Open **Shell styles**, select a pair and choose **Try 45 s**. | Frames follow supported Windows surfaces without starting wallpaper playback. |
| Windows layout preferences | Open **Taskbar & Start** with the desktop off. Try a reversible change. | Windows handles the result. The VantaGlass wallpaper player stays off. |
| Just the clock | Leave the desktop stopped. In **Glass clock**, enable **Clock only**. | Your existing background with a VantaGlass clock. |
| Tools over a different wallpaper player | In **Settings**, turn **Wallpaper player** off, then choose **Start desktop** on that same page. The start button on Desktop setup instead requests wallpaper playback. | Widgets, dock or island according to your settings. The status says **Player off**. |
| The complete setup | Exit any other wallpaper player, enable **Wallpaper player**, then choose **Start desktop**. | A scene and the desktop tools you have enabled. |

Minimize the studio and use **Win+D** to inspect the desktop. Double-click the tray icon to come back. Look under the hidden icons arrow if needed. Closing the studio can keep it running in the tray when a desktop tool, focus timer or conversion is active. Use **Exit and restore** when you want the program to stop.

### One player per desktop

If VantaGlass detects a competing player, it can hold back its own saved playback at launch. It keeps your schedule. Exit the other player, then select **Desktop setup → Start desktop**. To keep the other wallpaper and use only the clock, enable **Glass clock → Clock only** with the VantaGlass desktop stopped.

To recover the ordinary day and night setup, select **Desktop setup → Reload schedule**. This starts the scheduled scene, enables motion and clears manual overrides, folder rotation, playlist rotation and theme switching. It preserves the time slots. Check the next switch time on the setup page.

## Build a day and night desktop

This walkthrough uses the included art. It pairs a cooler daytime scene with a darker crimson night and keeps the clock readable through the change. You can do this without importing any personal files.

### 1. Choose the scenes

These steps use VantaGlass as the active player. In [**Wallpapers**](studio.png), **one click on a scene starts it**. Try **Midnight Sakura** or **Crimson Eclipse**. If **Still images only** is enabled, the app asks before turning motion back on. **Sakura Crossing** is the still alternative. The bundled movies are silent 18-second loops rendered at 1920 × 1080 and 20 frames per second.

To inspect a video first, choose **Browse** before clicking a tile. Select the scene, then **Preview** for a muted preview. Choose **Apply now** or **Start with this scene** when ready. **Enable click to play** brings back one-click playback.

A manual VantaGlass choice lasts until the next scheduled switch. To use the same scene every day, assign it in **Schedule**.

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

### Browser wallpapers

1. Select **Desktop setup → Browser wallpaper** or **Wallpapers → Web**. The **Web wallpapers** window opens a local animated canvas. Try **Solar drift**, **Polar veil** or **Violet hour**. Move the pointer over the preview to shift the light. The three built-in canvases work offline with WebView2.
2. To try your own website instead, enter a trusted **public HTTPS page** and select **Preview site**. Check the host and confirm the connection. This runs the site’s scripts and sends the site your IP address and requested URL. Avoid credentials, private links and addresses with tokens. A saved website can load again whenever the scene runs.
3. Once you see the preview, choose **Add to library**. VantaGlass stores the scene and preview under `%LOCALAPPDATA%\VantaGlass\WebScenes` and opens Wallpapers. Select the scene to play it, or set it in **Schedule**. Use **Browse** first if you prefer to apply it manually.
4. Web scenes stay muted. The browser uses a separate InPrivate profile. VantaGlass blocks downloads, popups, permission requests, redirects, embedded frames and off-site resource requests. Pages that need other domains, account sign-in or interactive navigation may load incompletely. Use a simple, self-contained page.
5. If the browser runtime is unavailable, choose a bundled 1080p video or local picture. To import a direct media file, use [From URL](#bring-in-a-web-image-or-clip).

## Put everyday tools within reach

### Dashboard

Open **Dashboard** at the top of the studio, on Desktop setup, or from the tray. The pop-up sits inside your primary work area and closes on **Esc** or when you click away. Leave the optional dock disabled to keep just the Windows taskbar.

![Dashboard with the Crimson Eclipse scene, active focus timer and sample media](dashboard.png)

- **Wallpaper** shows the current scene and player status. **Start wallpaper** starts the active setup. Once it is running, step backward or forward, pause moving scenes, mute a video or open **Gallery**. With another wallpaper player running, exit it before using these controls.
- **Focus timer** starts, pauses, resumes or resets a session. **Focus board** opens your tasks. The battery and time at the top use the Windows power status and your clock format.
- **Windows media** reads the current supported player. Play, pause, previous and next depend on what it exposes. When no supported session is active, **Open apps** opens the app library. The separate Quick controls remote has its own system mute button.
- **Shortcuts** open five tools. Press the pencil, select a slot, then choose one of twelve actions. Choosing an action already present swaps the slots. Set the color, position, size and whether to show up to six pinned apps from your library. Changes save as you edit. **Reset layout** restores the dashboard defaults. **Done** returns to the controls.

![Dashboard editor with five slots, twelve actions, accent, position, size and pinned app controls](dashboard-edit.png)

To reach the dashboard without opening the studio, assign **Dashboard** to an island shortcut or an action wheel slot.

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

For a small playback remote, open **Dock & launcher → Quick controls → Open remote** or right-click the tray icon and choose **Quick controls**. It appears above the taskbar on your primary display. Move the pointer away for 15 seconds or press **Esc** to close it. The dock can stay off. Opening the Dashboard temporarily hides this remote.

- **Wallpaper** steps between VantaGlass scenes. Moving scenes have a pause button. Videos also have a wallpaper audio button. Still pictures offer links to the gallery and display settings.
- **Windows media** sends previous, play/pause and next commands to the active Windows player. Its mute button changes **system sound**. When VantaGlass wallpaper playback is off, this is the available source. With wallpaper playback on, use the source button to switch.
- **Customize** sets the initial source, color, position, size and two shortcuts. Choose from **Apps**, **Focus**, **Files**, **Stats** and **Studio**. Choosing the other shortcut swaps their positions. Select the time to open the clock editor.
- **Keep on desktop** pins the remote while the VantaGlass desktop runs. It hides during detected full-screen activity and standby. Choose **Unpin** or close the remote to release it.

### Dock & launcher

Open **App library** from the studio or tray. Search for a program, then choose its star or press **Ctrl+D**. Repeat for your daily apps. Pinning changes the VantaGlass collection and dock. Your desktop shortcuts, files and Windows Start pins stay where they are.

In [**Dock & launcher**](dock.png), turn on **VantaGlass dock**. Try **Islands** for grouped controls, **Unified** for one bar or **Clear** for icons without a plate. Pick an edge and alignment, then size the buttons. Auto-hide leaves a small handle you can hover over. If the dock covers other programs, turn off **Keep above apps**.

Adjust the launcher theme, scale and corners, then close the app library and choose **Open launcher** to inspect it. Type to search, use the arrow keys and **Enter** to open a selection, or press **Ctrl+F** to reveal a hidden search field. **F5** refreshes the catalog. **Esc** clears the search or closes the library. The dock can fit up to 16 pins. If an app appears in the library but has no room on the dock, reduce the button size or hide the dock clock.

The **Taskbar materials** button opens [Taskbar & Start → Taskbar](WINDOWS.md#taskbar-material) for a timed test, tint colors and intensity on Explorer’s existing bar. Keep the VantaGlass dock off if you want one bar.

### Shell styles

![Shell styles editor with a taskbar and Start sample](styles.png)

Use these controls for optional decorative borders. For Windows transparency or the taskbar material itself, go to [Taskbar & Start](#taskbar--start).

1. Open **Shell styles**. Pick **Midnight** for a crimson Islands and Halo pair, or **Noir** for a slim Rail and Sill with your scene accent. Other pairs are **Ember**, **Fjord**, **Petal** and **Pearl**.
2. Select **Try 45 s**. Reveal the Windows taskbar and open the Windows Start menu. Check the placement status below the preview when you return. The sample uses demonstration icons. **End trial** restores the previous styles early.
3. Under **Taskbar**, try **Auto** spacing with **Islands** or **Tiles** on a horizontal bar. Button matching is approximate. Use **Manual** and adjust **Center span**, **Center offset** and **Tile count** if the frame misses the buttons. Adjust **Edge gap** for space around the bar. Under **Start menu**, choose a frame and adjust **Menu clearance**. Enable **Companion panel → Auto** if you also want to frame a visible phone panel.
4. Under **Color & glow**, choose **Scene** or a custom color. Adjust **Rim glow**, **Tint strength**, **Stroke** and **Corner radius**. For thinner outlines, try a 1 px stroke and reduce the tint until labels read easily.
5. **Other windows** offers corner accents for a foreground, unmaximized File Explorer window and frames for supported shell panels. **Battery saver** reduces how often VantaGlass checks placement while unplugged.
6. Select **Apply styles** to keep the settings for future launches. **Reset draft** loads the saved choices. **Stop styles** turns off the frames. You can also choose **Stop shell styles** in the tray.

The visual layer is click-through. VantaGlass draws in separate windows without injecting code into Explorer. Windows decides how its controls are arranged and blurred. The frames disappear when VantaGlass exits. For compatibility details, see [Shell styles](STYLES.md).

### Taskbar & Start

Use [Live styles](WINDOWS.md#live-styles) for a timed taskbar shape, Windows Start glass or **Draft Midnight Glass**. The latter stages five Windows choices for review. Close other stylers before a live trial, then release any temporary effects before applying saved Windows preferences.

This editor has 15 Windows preferences and can run with the desktop off. Try **Taskbar → Taskbar size → Small** on a supported horizontal taskbar. Use **Colors & glass → Dark glass** to stage a dark Start menu and taskbar with Windows transparency. **Match scene** uses the current poster to suggest one of six finishes. It leaves other layout drafts intact. Windows controls the final amount of blur and opacity.

For a more transparent Start menu, open **Start menu** and choose **80%** or **88%**. Select **Try Start 30 s**, open Windows Start and check the result. Close it and select **Remember** before the timer expires to use the effect on future launches. **Keep opacity** lasts for the current session. **Stop opacity** forgets the choice. The whole menu fades, including text and icons. See [Windows controls](WINDOWS.md#start-menu-glass) for alternatives.

![Colors and glass editor with six Windows finishes and Match scene](finishes.png)

For the bar alone, open **Taskbar → Explorer taskbar material**. Pick **Clear**, **Frost** or **Tint**. Try **Tint → Crimson**, then adjust **Tint intensity**. Choose **Try 20 s** to inspect the actual taskbar. **End test** returns to the previous material. **Save material** stores the choice for use while the VantaGlass desktop runs. To stop requesting it, choose **Windows → Save material** in that panel. Explorer can ignore or redraw a material. For more details, read [Windows controls](WINDOWS.md).

The Windows preference preview has separate controls.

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

Choose **Dashboard** as an island shortcut to open the controls even when the studio is minimized.

In [**Action wheel**](wheel.png), assign the center and surrounding slots. Try **Apps**, **Focus**, **Day** and **Night** first. Use **Choose app** or **Choose folder** for a trusted local destination. Test the wheel in click mode before turning on **Launch on dwell**, which opens an outer action when the pointer rests there. The center remains click-only.

### Mouse pointers

Open [**Mouse pointers**](pointers.png) and preview a pack. Choose a color and size, then try its animation speed. **Apply pack** changes the current pointer roles. **Restore** reloads your saved Windows scheme. Try this once before enabling **Apply with desktop**.

**Export pack** writes cursor files for use in Mouse Properties. If you manually save a Windows pointer scheme using them, keep those files in a permanent location. Windows continues to use that scheme until you select another one. If motion becomes distracting, turn off trails and click ripples before changing packs.

### Standby and the Windows lock screen

Use **Lock & standby** to pick what moves before lock and which pictures Windows can show after lock. **Press Win+L to secure the computer.** Standby and the optional screen saver run in a signed-in session. Neither locks the PC itself. Windows manages lock, sleep, sign-in and any policy restrictions.

| Goal | Tab | First action |
| --- | --- | --- |
| Watch the background and clock move | **Standby** | Select **Play here** for a silent 30-second preview. |
| Use changing pictures while Windows is locked | **Windows lock screen** | Choose **Follow scene**, then add the album to Windows once. |
| Show one cover or a favorite video frame | **Windows lock screen** | Choose **Set lock image** or **Choose frame**. |
| Let Windows start the animation after inactivity | **Screen saver** | Export the optional saver from the standalone EXE. |

#### Preview motion

1. In [**Standby**](lock.png), choose **Follow** for the active scene or **Fixed** for a single scene such as Crimson Eclipse. During folder playback, Follow uses the normal schedule.
2. Enable **Play video scenes** for a silent loop. A photo can move visually with **Embers**, **Snow** or **Fireflies**. Choose **None** to remove the effect. Set the clock layout, size, dimming, time, date and battery indicators.
3. **Play here** becomes **Stop preview** during playback. The button needs an available video or an atmosphere. If motion is paused, check **Play only on AC** and the battery policy. Try **Full screen** for the full-size version. Move the pointer or press a key to return.
4. To use the app’s timer, choose **Open after inactivity** and run **Start desktop**. Leave it **Off** if you use the Windows screen saver timer.

#### Follow the scene on the Windows lock screen

![Windows lock screen tab with the automatic album and still image controls](album.png)

1. In **Windows lock screen → Automatic lock slideshow**, select **Follow scene** and confirm. This disables automatic still-picture sync. The app writes pictures under `%LOCALAPPDATA%\VantaGlass\LockAlbum`. It leaves the Windows slideshow setting unchanged.
2. Wait for the album to finish. Choose **Open album** to inspect it. Use **Windows slideshow** to open Windows Settings. Under **Personalize your lock screen**, choose **Slideshow** and add the **LockAlbum** folder. Windows controls image order, timing, cropping and when it picks up changes. [Microsoft lock screen options](https://support.microsoft.com/en-us/windows/experience/personalization/customize-the-lock-screen-in-windows).
3. Keep VantaGlass running, including in the tray, to update the folder when the source changes. A video supplies 12 stills, or six when generated on battery with **Half** selected. A photo supplies three crops. **Pause** on battery and **Play only on AC** defer generation until AC power returns. **Refresh album** rebuilds the current selection. After a power change, VantaGlass waits 20 seconds for the power source to settle before rebuilding a different frame count.
4. Browser scenes are excluded. Imported local scenes require **Allow imports**. This covers current and future imports. Anyone at the lock screen could see these pictures. **Exclude imports** prevents new private pictures from being added. For a public replacement, select a bundled scene and refresh the album.
5. **Stop updates** leaves the existing pictures on disk. To stop Windows showing them, remove that folder from the Windows slideshow or select another picture or Windows Spotlight. Keep personal files outside the managed folder. Updates stop if an unrecognized or modified file is found.

#### Pick a picture or export a one-time slideshow

- **Set lock image** asks before applying the cover. **Sync the Windows picture** follows source changes while the desktop runs and switches off album updates. Turning off sync leaves the last picture in Windows.
- To choose a specific moment, stop automatic album updates, select a video and open **Choose frame**. Drag the slider, wait for the image to load and select **Use this frame**. Confirm the change. Success switches off automatic still-picture sync. Standby text and effects stay out of the image.
- To keep a separate set of pictures, choose **Choose frame → Export slideshow** and a destination. The app creates a new folder with 12 JPEGs. Use **Open folder** to check them, turn off picture sync and add the folder to the Windows slideshow. A one-time export stays the same when scenes switch.

#### Optional Windows screen saver

1. Open the standalone EXE and set up **Standby**. In **Screen saver**, choose **Save VantaGlass.scr**. Review the confirmation. Save it in an existing folder on a fixed local drive without folder links. Keep the suggested name. The app declines to overwrite an existing file.
2. The `.scr` is an executable copy of this build with its bundled media. Exporting it leaves Windows settings alone. Keep it in a permanent location. To use it, right-click your own exported file, choose **Show more options** if needed, then **Install**. Review the Windows screen saver selection and wait time. Use **Preview** for a full-screen test. The small thumbnail stays blank. [Windows screen saver settings](https://support.microsoft.com/en-us/windows/experience/configure-a-screen-saver-in-windows).
3. At each launch the saver reads this Windows account’s saved scene and clock preferences. It runs on the primary display using the fixed scene or the saved schedule at launch. It cannot continue the running player’s exact playlist position. Unavailable or unsupported sources can fall back to Sakura Crossing. Use **Edit standby** to change the appearance.
4. Before removing or replacing the exported file, select a different saver or **None** in Windows. An update to the main EXE leaves the exported copy on its original version.

## Keep the setup after a restart

1. In [**Settings**](settings.png), choose **Save look** if you want a reusable style. Then start the desktop or turn on **Clock only**, depending on how you want the next session to look.
2. Turn on **Start at sign-in** after moving the single EXE or extracted app to its permanent location. Sign-in starts the app for your Windows account. If Settings indicates that another VantaGlass file is registered, enable the option in the copy you want to keep. Manual Windows preferences and running VantaGlass effects have separate lifetimes.
3. At the next sign-in, look for the tray icon. If motion is missing, open the studio and check the status under its navigation panel before changing the schedule.

### Move a desktop to another PC

A **desktop pack** transfers the two scheduled scenes and your chosen appearance. A **look** is a smaller preset using the built-in scenes. Both formats keep startup, Windows preferences and app pins local.

1. Check both slots in **Schedule**. Export uses those two slots, even if a different scene is playing temporarily. Choose video or picture scenes first. Websites and web canvases stay on the original PC.
2. Choose **Desktop setup → Export desktop**. Pick a location for a `.vglasspack` file. Bundled scenes travel by name. If a slot uses local media, the app asks before including the original media and any video posters. Review your permission to share the images, video, audio and embedded metadata. Each picture may be up to 32 MiB and each video up to 256 MiB.
3. Transfer the pack privately with the VantaGlass EXE or ZIP. On the other PC, open **Desktop setup → Import desktop**, choose the pack, and review the scenes and times. The integrity check detects file damage. Only open a pack from a trusted source.
4. Confirm to load the schedule, clock appearance, island design and selected visual and power settings. Import clears manual scene overrides, folder rotation, playlist mode and Windows theme switching. Local media is saved under `%LOCALAPPDATA%\VantaGlass\Packs`. An active player can change scenes immediately. If lock picture sync or album updates are active, importing can also change the pictures displayed while locked.
5. If playback is off, choose **Start desktop**. Check the clock position on the new screen. The pack preserves its anchor and resets absolute coordinates. Configure the new PC’s start-at-sign-in choice, app pins, pointer changes, Windows appearance and dashboard separately.

### Share a look or make a private backup

A `.vglass` look is a portable selection of style settings. It can carry built-in scene choices, schedule, face colors, a pointer design, island styling and dock preferences. Custom media falls back to bundled scenes with confirmation. Loading a look returns to scheduled switching and can change which cover an existing lock sync uses.

Try **Settings → Your data → Load look → Midnight Glass** for a 150% clock with a glass day face and crimson Cinema night face. Review the schedule in the confirmation dialog. After applying, check the clock position again because loading this preset resets its anchor to the upper left. The preset leaves Windows preferences and the power policy alone.

For a private backup, exit the app, then copy `%LOCALAPPDATA%\VantaGlass` and any original media you imported from other folders. Your settings can include task text, widget content, web addresses, local paths, imported media and pins. Keep that folder private. The **Open folder** button in Settings helps locate it. A look file leaves out this personal content.

## Troubleshooting by symptom

| What you see | What to check first |
| --- | --- |
| A competing player warning appears | Exit the other wallpaper app from its own tray menu. Return to Desktop setup and select **Start desktop**. The saved schedule stays intact. |
| The Dashboard has no track controls | Open a supported media app and play a track. Available controls depend on what the active media session reports. |
| A browser scene shows a still or blank preview | Test an offline canvas first. WebView2 is required. A live page may redirect, request resources from other sites or need sign-in. Try a simpler public page or an included video. |
| Start still looks opaque | Choose **Taskbar & Start → Colors & glass → Dark glass**, then **Preview 30 s**. Open Start and inspect the result. Windows determines the transparency. **Clear** in the taskbar panel applies to the bar only. |
| Clicking a gallery tile changed the desktop | Use **Schedule → Resume schedule**. Choose **Browse** before selecting another scene. |
| The island preview shows a song but the desktop has no controls | Start playback in a Windows media app, check **Content → Now playing** and allow several seconds. Some players do not report media information or support seeking. |
| Wallpaper visible but no clock or widgets after restart | Check the tray, **Start at sign-in**, the desktop state, the two clock switches and **My widgets → Show**. If you moved the folder, re-enable startup from its new location. |
| Windows changes stayed after closing the studio | Use **Taskbar & Start → Taskbar → Undo**. An applied change has a different lifetime from a timed preview. See [Windows controls](WINDOWS.md) for recovery details. |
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

1. Turn off **Start at sign-in**, **Apply with desktop** and any lock-picture sync you enabled. Choose **Stop updates** if you started an automatic album. Switch Windows away from that slideshow and any exported VantaGlass screen saver before removing the files.
2. In **Taskbar & Start → Taskbar**, choose **Windows → Save material** if you saved a material for Explorer’s taskbar.
3. In **Shell styles**, select **Stop styles**. In **Mouse pointers**, choose **Restore**. In **Taskbar & Start**, use **Undo** for Windows changes you want to reverse. Restore any other Windows preferences you set manually, including a prior lock picture or pointer scheme.
4. Choose **Stop desktop** if active, then disable **Clock only** if the independent clock remains. Use **Exit and restore** in the tray or Settings.
5. After exiting, remove the standalone EXE or the extracted program folder. Review your local VantaGlass preferences directory separately. It can hold downloaded media, web addresses, desktop packs, generated posters and optimized videos you may want to keep. Do not remove cursor files that an active Windows scheme still uses.

## Edit the source

Download and extract the [v2.6.0 source ZIP](https://github.com/teja-655/VantaGlass/archive/refs/tags/v2.6.0.zip) or check out the [tagged source](https://github.com/teja-655/VantaGlass/tree/v2.6.0). Open PowerShell in the directory containing `build.ps1`. Keep the source, tests, scenes and looks together. Use the x64 .NET Framework compiler and Windows metadata installed with Windows. On the first build, `src/WebViewBuild.ps1` downloads the pinned Microsoft WebView2 SDK package from NuGet and verifies its SHA-256 before extracting the build references. The release bundles the managed SDK, x64 loader and SDK license. If script execution is managed by your organization, use its approved build process.

~~~powershell
.\build.ps1 -Test
.\build\2.6.0\VantaGlass\VantaGlass.exe --test-controls | Out-Host
.\build\VantaGlass-2.6.0-win-x64.exe --test-standalone | Out-Host
.\build\VantaGlass-2.6.0-win-x64.exe --test-web | Out-Host
.\build.ps1 -Preview
.\build.ps1 -Package
~~~

**Test** builds the folder app and standalone EXE, runs self-checks for both and exercises the standalone editor controls. Use **--test-controls** to repeat the interactions in [control checks](control-checks.md). Run **--test-standalone** and **--test-web** on a Windows PC to check desktop playback and the browser renderer separately. **Preview** also renders editor screenshots under `docs`, so run it in a working copy. **Package** produces the standalone EXE, portable ZIP and matching checksums in `build`. See the [test report](TEST-REPORT.md) for the media diagnostics. A successful layout check cannot establish Explorer, decoder or display compatibility.

### How the pieces fit together

| Where to look in the source | What it controls |
| --- | --- |
| `src/Program.cs`, `src/Studio.cs` and `src/Studio.xaml` | Startup, tray controls, the navigation frame and the shared update loop. A change saves preferences, refreshes running tools and redraws the relevant page. |
| `src/DesktopSetup.cs`, `src/BundledScenes.cs` and `src/DesktopPack.cs` | First launch, scene recovery, standalone assets and portable day and night packs. |
| `src/CommandDeck*.cs` | Dashboard controls, live media capabilities, shortcut layout and the local app index connection. |
| `src/WebStudio.cs`, `src/WebScene.cs`, `src/WebArt.cs` and `src/WebViewSurface.cs` | Browser scene authoring, local animation, URL validation and the WebView2 renderer. |
| `src/DashboardCard.cs` and `src/DashboardStudio.cs` | Quick controls appearance, shortcuts, Windows media commands and automatic dismissal. |
| `src/Model.cs` and the option files | Local schedules, temporary overrides, scene IDs, validation and saving. `src/Look.cs` defines which settings can travel in a shared look. |
| `src/Playback.cs`, `src/WallpaperEngine.cs` and `src/WallpaperNative.cs` | Scene selection, play and pause decisions, Windows desktop attachment and recovery. |
| `src/MediaTools.cs` and `src/ColorGrade.cs` | Local poster extraction, conversion, GIF playback and visual adjustments. |
| `src/GlassClock.cs`, `src/Widget*.cs` and `src/Island*.cs` | Drawing the clock, independent widget instances and interactive island controls. |
| `src/Launcher.cs`, `src/Dock*.cs` and `src/Pointer*.cs` | The local program catalog, dock construction, original pointer drawing and export. |
| `src/FolderRotation.cs` | Folder selection, file filtering, posters, changes and rotation timing. |
| `src/SurfaceStudio.cs`, `src/SurfaceArt.cs` and `src/SurfaceHost.cs` | Frame editor, drawing routines and placement over supported Windows surfaces. |
| `src/NativeShellStudio.cs`, `src/NativeTaskbarShape.cs`, `src/StartGlass.cs` | Live trials, compatible Start controls and recovery. |
| `src/LockStandby.cs`, `src/StandbyPreview.cs`, `src/WindowsScreenSaver.cs` | Pre-lock video, particles, motion preview and optional `.scr` export. |
| `src/LockAlbum*.cs`, `src/LockFrameStudio.cs`, `src/LockFrames.cs` | Automatic album, lock pictures and one-time slideshow export. |
| `src/WindowsStudio.cs`, `src/WindowsFinishes.cs` and `src/TaskbarMaterial.cs` | Windows preference previews, scene matching and Explorer material trials. See [Windows controls](WINDOWS.md) for recovery. |
| `tests` and [the artwork guide](https://github.com/teja-655/VantaGlass/blob/v2.6.0/artwork/README.md) | Diagnostics and the offline renderers for rebuilding the bundled loops and icon. |

### Try one small change

1. Open `src/WidgetActions.cs` in a text editor and find `case "quote":`. The seven strings in `thoughts` correspond to Sunday through Saturday. Replace today's line inside its quotation marks and save the file as UTF-8.
2. Close any running copy with **Exit and restore**. Run `.\build.ps1 -Test` from the source folder. Wait for the test result before continuing.
3. Open `build\2.6.0\VantaGlass\VantaGlass.exe` and go to **Widgets → Personal → Thought of the day**. Check the preview for your line. The app uses your regular preferences, so you can inspect the sample without adding a widget.
4. Close the program before building again. Keep your changes in a separate working copy or a Git branch. If you publish them, include only the source and artwork you intend to share.

The [code license](../LICENSE) and [artwork terms](../MEDIA.md) cover different material. If you distribute a custom version, review both and include only media you have permission to share.
