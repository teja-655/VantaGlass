# Your first VantaGlass desktop

[Standalone download](https://github.com/teja-655/VantaGlass/releases/download/v2.6.0/VantaGlass-2.6.0-win-x64.exe) · [Release files](https://github.com/teja-655/VantaGlass/releases/tag/v2.6.0) · [User guide](GUIDE.md) · [Windows editor](WINDOWS.md) · [Test report](TEST-REPORT.md)

## One file on a new PC

1. Use Windows 11 x64. Download the **EXE** and its matching checksum. [Check the file](GUIDE.md#download-and-check-the-app). Both downloadable versions are unsigned. Leave Windows protections enabled.
2. Save it in a permanent location such as a VantaGlass folder in Documents. Moving the app later can break sign-in. You can also use the ZIP by extracting the whole folder.
3. If you used a previous release, exit it from its tray menu. If another program controls the wallpaper, quit its player before starting VantaGlass. It can remain installed. Turn off conflicting sign-in entries in the corresponding apps if you switch permanently.
4. Open the EXE. Use **Preview** to watch the current scene in the studio. **Start desktop** starts the schedule. A fresh profile has the glass clock and Dynamic Island enabled. The secondary dock, remote, frames and automatic sign-in start off.
5. Minimize the studio. Select **Dashboard** in the tray for playback, media and quick actions. Enable **Start at sign-in** only if you want automatic playback on this PC.

The EXE carries two videos, their posters, Sakura Crossing and three looks. It prepares those files under **%LOCALAPPDATA%\\VantaGlass\\Bundled** and repairs a damaged bundled file at the next launch. It does not download another wallpaper player. Optional web scenes use WebView2 on supported Windows installations.

![The central controls with sample scenes](setup.png)

## Choose the scene

The default schedule shows Midnight Sakura from 07:00 and Crimson Eclipse from 20:00 until the next day. **Play day** or **Play night** temporarily changes the scene until the next boundary. The two buttons are labeled **Play** on the corresponding cards. To restore the timed pair now, choose **Reload schedule**. This stops folder, playlist and Windows-theme rotation, clears manual overrides, turns live playback on and reloads the scheduled item.

Open **Schedule** to change both items and their times or set separate weekend hours. In **Wallpapers**, clicking a tile applies it. Choose **Browse** to select without applying.

### Browser and URL

- Choose **Browser wallpaper** for an offline scene or a single public HTTPS page. The offline choices animate a sunset, a polar sky and a violet night. A browser preview can respond to the pointer. Desktop interaction depends on Windows icon and input layers.
- Enter the complete HTTPS address, select **Preview site**, read the host name and approve the connection. Only use a site you trust. The site receives your request and can run scripts. Pages that rely on redirects, logins, frames or other origins may appear blank or incomplete. Downloads, popups and permissions are blocked. There is no account sign-in flow or dedicated video-site player.
- Choose **Add to library**. Select the new scene under Wallpapers. Its address and poster are saved locally. A saved site reloads when the schedule selects it. For offline or missing browser support, select a bundled video or still.
- For a direct file link use **Wallpapers → From URL**. This is a media import. It does not load the page as a website.

## Send a desktop to a second PC

On the source PC, open **Desktop setup → Export desktop**. Review both time slots. A folder, playlist, theme rule or temporary manual selection is separate from this pair. If custom local items are scheduled, VantaGlass asks before including the originals. Only share trusted media you have permission to distribute.

On the destination PC, open the EXE, choose **Import desktop** and select the `.vglasspack` file. You can also drop that file on the studio. Review the summary before accepting. If your desktop is running, importing changes it immediately. Existing lock picture sync or automatic slideshow updates can follow a changed scene. Otherwise choose **Start desktop**. Keep a pack of your old pair if you want to switch back later.

| Included | Stays on each PC |
| --- | --- |
| Scheduled day and night scenes, hours and weekend times | Startup, system preferences, native materials, lock sync, album, screen saver and pointer activation |
| Named bundled scenes or approved original local media and posters | Browser addresses, folders, playlist queues, app paths, pins, documents and tasks |
| Clock face, font, anchor, opacity, time format and scale | Exact screen coordinates, personal clock caption, private shortcuts and per-app exceptions |
| Island appearance, named actions, power, motion and color settings | Device audio choices, active media, launcher layout and widget data |

Videos are limited to 256 MiB each and images to 32 MiB each. Video imports need a valid poster. Browser scenes cannot be included. A hash helps detect changes, but cannot establish trust in the source. The app verifies the format and media, then stores extracted items under a new **Packs** folder inside the local app profile. Imported scenes do not require the sending computer.

## Personalize Windows on the new computer

Open **Taskbar & Start → Live styles** on the destination. Try a shape, or select **Draft Midnight Glass** for dark glass, centered icons and a compact Search button. These settings stay on the device. [Windows guide](WINDOWS.md#live-styles). To use a video on standby or export its pictures for Windows, follow the [lock screen steps](GUIDE.md#standby-and-the-windows-lock-screen).

## Choose what appears when you step away

- For motion before locking, open **Lock & standby → Standby** and choose **Play here** or **Full screen**. **Win+L** secures your computer.
- For changing pictures while locked, open **Windows lock screen → Follow scene**. Once the pictures are ready, use **Windows slideshow** to add `%LOCALAPPDATA%\VantaGlass\LockAlbum` to Windows Slideshow. The folder follows your selected scene while VantaGlass runs. Imported scenes need separate permission.
- For an optional Windows idle timer, the standalone EXE offers **Screen saver → Save VantaGlass.scr**. Review the [setup and removal steps](GUIDE.md#optional-windows-screen-saver).

## First things to check if you see a still

1. Minimize the studio and any covering windows. Fullscreen pause and covered-window pause can stop playback intentionally.
2. Check **Settings** for Still images only, battery pause and wallpaper playback. Check **App rules** for a foreground-app pause. Try **Reload schedule** if you want the timed scenes.
3. If a custom video still fails, try Crimson Eclipse. If that works, test an H.264 MP4 and confirm Windows can play the file. If no video plays, check Windows media support.
4. If another player owns the desktop, stop it from its own tray menu. VantaGlass leaves the other app alone.

See [how to restore Windows](GUIDE.md#restore-windows-or-remove-vantaglass), [Windows support by feature](WINDOWS.md) and [what remains different from Lite Wallpaper](COMPARISON.md).
