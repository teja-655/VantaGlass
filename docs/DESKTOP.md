# Desktop setup on Windows 11

[Download VantaGlass 2.3.0](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0) · [User guide](GUIDE.md) · [Live test evidence](TEST-REPORT.md) · [Feature comparison](COMPARISON.md)

## Choose one wallpaper engine

**For the Lite Wallpaper experience, use the original Lite Wallpaper engine.** VantaGlass can send wallpaper and appearance choices to that installation. Use **Open full Lite editor** to reach the rest of its features, including its own Dynamic Island, cursors, widgets and startup settings. The Lite program remains a separate download from [HM-dev3](https://github.com/HM-dev3/lite-wallpaper). VantaGlass does not redistribute it.

**For VantaGlass alone**, choose **VantaGlass wallpapers** and click a scene. This starts the standalone wallpaper player with its own clock and island on a new profile. The extra dock, Quick controls and Shell styles stay off. On a PC already running Lite, exit the original player first if you want to test standalone playback. A bundled scene can also be sent to Lite with confirmation.

![Desktop setup with sample Lite controls](setup.png)

## Set up a second laptop

1. Extract the entire VantaGlass ZIP. Open **VantaGlass.exe**. Keep the extracted folder at a stable path.
2. In **Desktop setup**, choose **Get Lite Wallpaper**. Your browser opens the original [4.1.4 Windows installer download](https://github.com/HM-dev3/lite-wallpaper/releases/download/v4.1.4/LiteWallpaper-4.1.4-Setup.exe). The [official release page](https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.4) lists the original publisher and files.
3. Choose **Check installer** in VantaGlass and select the completed download. This checks the expected file size and SHA-256 below. If there is a mismatch, stop. Keep Windows security checks in place. A matching checksum alone cannot prove the app is safe.
4. If you trust the publisher, run the downloaded setup and keep its default location. Open Lite, apply a wallpaper, and save its taskbar and Start designs once to initialize the settings. Select startup in Lite if you want its desktop after sign-in.
5. In VantaGlass select **Refresh**. Check the version, current taskbar and Start names, and attachment status. The integration looks for a running Lite 4 installation under **%LOCALAPPDATA%\Programs\LiteWallpaper**. Custom and portable paths are outside this integration.
6. Set **Clear both → Apply in Lite**. Reveal the real taskbar and open the Windows Start menu. The style is applied through the existing Lite runtime. VantaGlass does not draw another bar for this action. If the computer uses a different Windows build or a competing styler, the result may vary.

The expected Windows setup is **17,475,072 bytes** and its SHA-256 is `06ace108dbb1a82ce285921605dd41bdf17a4b81648f035677c903bad9987b57`. This value is only for Lite Wallpaper 4.1.4 Setup. Verify the VantaGlass ZIP separately with the checksum attached to [our release](https://github.com/teja-655/VantaGlass/releases/tag/v2.3.0).

## Choose a look

| Preset | Taskbar | Windows Start |
| --- | --- | --- |
| Clear both | Clear, zero opacity and edge light | Crystal, zero opacity |
| Midnight Glass | Smooth, subtle rim, zero opacity | Compact Bento, rounded corners, zero opacity |
| Nightfall | Tiles with a brighter edge | Dark Obsidian with a stronger tint |

Use **Taskbar** to choose Clear, Unified, Tiles, Smooth, Shelf or Notch and adjust opacity, corners and edge light. Use **Start menu** to choose Crystal, Frosted, Bento, Docked, Wireframe or Obsidian. Choose Compact, Standard or Wide, then tune opacity and corners. Both tabs edit one draft. Refresh discards the draft. Other settings such as the individual Start visibility choices remain in Lite.

**Apply in Lite** writes the pair through the installed application's command interface. It saves a local undo record for the last changed pair. It may ask to release active VantaGlass layers first. Changing or closing VantaGlass does not stop the Lite runtime. Choose **Undo Lite** to restore the previous pair. If another tool has changed the same fields, undo stops to protect those edits. Use Lite’s full editor to correct them. The integration requires readable Lite style profiles. It has no access to an unrelated PC.

The display status describes the engine's report. A saved style, an attached styling component and a visible transparent background are three different checks. Open Start to verify the result. If an older Lite profile has disabled its native effects, use the full editor to enable them.

## Separate controls and recovery

- **Taskbar & Start** handles [Windows preferences](WINDOWS.md). Use its own Undo for saved Windows preferences.
- **Shell styles** draws [optional edges](STYLES.md). Select Stop styles to keep them off.
- **Dock & launcher** controls a separate dock. Disable VantaGlass dock and unpin Quick controls if a second strip appears. Leave them off when using Lite for the native taskbar.
- If two clocks or islands appear, stop VantaGlass desktop and turn off Clock only. Or use the Lite editor to disable the corresponding Lite tool. Running two wallpaper engines can waste battery.
- When using Lite for a bundled scene, leave VantaGlass's media folder in place. Lite receives the path to the local media. It keeps its own playback and schedule settings. To switch back, choose your previous scene inside Lite.
- If you only want to use Lite, install [Lite Wallpaper directly](https://github.com/HM-dev3/lite-wallpaper/releases/tag/v4.1.4). VantaGlass is optional.

## Implementation references

The integration uses the [published runtime interface](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.4/crates/litewall-core/src/config.rs), [taskbar options](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.4/crates/litewall-core/src/taskbar.rs) and [Start options](https://github.com/HM-dev3/lite-wallpaper/blob/v4.1.4/crates/litewall-core/src/start_menu.rs). Newer versions may change these interfaces. See [VantaGlass connection code](https://github.com/teja-655/VantaGlass/blob/v2.3.0/src/LiteDesktop.cs).
