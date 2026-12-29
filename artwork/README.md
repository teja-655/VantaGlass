# Making the VantaGlass wallpapers

The desktop plays the finished videos. This folder contains the offline C# tools that make them. You only need these tools to change the animation or rebuild the icon.

## Render a preview

Use PowerShell from the root of a source checkout on x64 Windows with .NET Framework 4.8. The script uses the Windows C# compiler and System.Drawing. Leave the full-resolution PNGs in [media](../media). No API keys, downloads or administrator privileges are required.

~~~powershell
.\artwork\render.ps1
~~~

Open the new folder printed under `build\rendered`. Each run gets a timestamped directory with the compiled tool and two PNGs per selected scene. Compare frame 000 at the start with frame 090 at 4.5 seconds. The console reports the number of pixels that moved and any differences between the beginning and the exact loop boundary. The renderer stops if motion is missing or the boundary differs.

## Make a live wallpaper

~~~powershell
.\artwork\render.ps1 -Scene Crimson-Eclipse -Encode
.\artwork\render.ps1 -Scene Midnight-Sakura -Encode
~~~

To render both videos in one run, use `.\artwork\render.ps1 -Encode`. Wait for the final filenames `Crimson-Eclipse-Live.mp4` and `Midnight-Sakura-Live.mp4`. A file ending in `-in-progress.mp4` is incomplete. The script leaves all source images and shipped videos alone.

View your MP4 in a loop and check the transition at 18 seconds. To ship a variation, make a separate project copy, replace the corresponding MP4 in its `media` directory, and build that copy with `.\build.ps1 -Package`. Preserve the filenames so the app can locate the scenes. If you change the underlying image, update the corresponding still too.

| Scene | Source image | Where to change motion |
| --- | --- | --- |
| Crimson Eclipse | [Crimson-Eclipse.png](../media/Crimson-Eclipse.png) | [Eclipse.cs](Eclipse.cs) simulates 183 cinders with shared wind, two depths of mist, falling water and lights sampled from painted windows. |
| Midnight Sakura | [Midnight-Sakura.png](../media/Midnight-Sakura.png) | [Sakura.cs](Sakura.cs) draws 40 turning petals, 137 ripple events, city lights and a breathing glow. |
| Sakura Crossing | [Sakura-Crossing.png](../media/Sakura-Crossing.png) | This is a still image with no animation pass. |

## Fine-tune the motion

1. Begin with one change. For quieter Sakura motion, reduce `PetalCount` from 40 to 24 in `Sakura.cs`. Run `.\artwork\render.ps1 -Scene Midnight-Sakura` and compare the previews. The fixed random seed makes repeated renders of the same settings predictable.
2. Keep the clock region clear. Each scene places the artwork on a 1920 × 1080 canvas before drawing. When replacing the source, use a 16∶9 image and adjust the areas that locate windows, water and silhouettes. These coordinates follow the supplied pictures.
3. Compute motion from normalized time `t = frame / 360.0`. Wrap a particle's age with `Unit` or `Frac` and fade it out before its age resets. For a continuous pulse, use whole cycles, such as `Math.Sin(2 * Math.PI * 3 * t)`. Avoid sampling new random numbers inside the per-frame draw function.
4. Inspect the MP4 at normal speed. The loop test detects an exact boundary mismatch but cannot tell whether a petal crosses a roof unnaturally or a flash distracts from the clock.

[Renderer.cs](Renderer.cs) checks frame 360 against frame 0 and encodes only frames 0 through 359. This keeps the loop at 18 seconds with 20 distinct sample times per second. [NightEncoder.cs](NightEncoder.cs) converts the frames to BT.709 NV12 and writes silent H.264 video through Windows Media Foundation with a target bitrate of 3.8 Mbps. Encoder or container metadata can differ between machines and runs.

If PNG previews work but encoding fails, check that Windows Media Foundation and H.264 encoding are available. Windows N users may need the [Media Feature Pack](https://support.microsoft.com/en-us/windows/experience/platform-variants/media-feature-pack-for-windows-n). Check free disk space and try a fresh run. Rendering runs at below-normal process priority and can still use considerable CPU time. You can use the bundled MP4s without rendering.

## Rebuild the Windows icon

[Icon.cs](Icon.cs) draws the V and orbit from the studio logo on a rounded charcoal tile. The ICO holds ten sizes from 16 to 256 pixels. To create a copy for inspection, run these commands from the repository root.

~~~powershell
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -Path build\rendered -ItemType Directory -Force | Out-Null
& $compiler /nologo /optimize+ /platform:x64 /reference:System.Drawing.dll /out:build\rendered\IconBuilder.exe artwork\Icon.cs
if ($LASTEXITCODE -ne 0) { throw 'Icon compilation failed.' }
.\build\rendered\IconBuilder.exe build\rendered\VantaGlass.ico
~~~

If you want your build to use the new design, replace `src\VantaGlass.ico` with the inspected copy before running `.\build.ps1`.
