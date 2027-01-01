# Optional shell frames in VantaGlass 2.5.0

**Leave Shell styles off for a single Windows bar with no extra outline.** Use [Live styles](WINDOWS.md#live-styles) for real Explorer corners or auto-hide notches. Use [Colors & glass](WINDOWS.md#colors--glass) for the Windows taskbar and Start finish, or [Explorer taskbar material](WINDOWS.md#taskbar-material) for a 20-second trial of Clear, Frost or Tint on the bar itself. These controls work in VantaGlass without a separate styling utility.

[Desktop guide](GUIDE.md) · [Native Windows controls](WINDOWS.md) · [Feature comparison](COMPARISON.md) · [Test report](TEST-REPORT.md)

Open **Shell styles** to draw a colored edge around the Windows taskbar or the open Start menu. You can keep your current wallpaper and leave **Start desktop** off. VantaGlass uses transparent, click-through windows. Windows still draws the icons and text, handles clicks, and controls layout and background blur. The frames do not move buttons, change the taskbar’s hit area or inject styling code into Explorer.

![Shell styles editor with the taskbar and Start preview, paired styles and placement controls](styles.png)

## Try a frame in 45 seconds

1. Select **Midnight** under **Paired styles**. The editor shows sample icons. You can still change the taskbar and Start frames independently.
2. Choose **Try 45 s**. If your taskbar hides automatically, move the pointer to its edge and wait for the bar to slide out. Open the Windows Start menu and leave it open for a few seconds.
3. Return to the editor. **Showing** identifies surfaces currently tracked. **Placed on** lists surfaces where VantaGlass verified the position and click-through flags of its own frame during this run. Check the visible result too. Windows can draw a panel above the frame.
4. Adjust the draft during the trial. **Apply styles** saves the current choices and keeps the frames running. **End trial** or letting the 45 seconds expire restores the previously active styles. If styles were off before the trial, they turn off again.

For Windows settings such as a smaller taskbar, left alignment or a larger Start menu, choose **Windows layout**. These settings have a separate [30-second preview and Undo](WINDOWS.md). **Dock & launcher** styles the optional VantaGlass app strip and library. For quick controls without a permanent strip, open [Dashboard](GUIDE.md#dashboard) from the studio or tray. Press **Esc** or click away to dismiss it.

In **Start menu**, set **Companion panel** to **Auto** to extend the selected style to a separate phone card next to Start. The companion option defaults to **Off**. It only looks for a neighboring panel inside the Start window. It does not set up a phone, read messages or change which panels Windows opens. Some Windows versions expose only part of the panel, so an edge can be shorter or hidden.

## Six starting pairs

| Pair | Taskbar | Start menu | Color |
| --- | --- | --- | --- |
| Midnight | Islands groups the central row and outer sections | Halo outlines the menu | Crimson |
| Ember | Cove curves inward at the center | Velvet adds a wash at the top and a short line below | Orange-red |
| Fjord | Shelf draws one long edge | Brackets marks the four corners | Ice blue |
| Petal | Tiles divides the middle into small frames | Orbit adds an inner outline | Rose |
| Pearl | Ribbon draws two multicolor lines | Spectrum surrounds the menu with a gradient | Pale blue |
| Noir | Rail outlines the full bar | Sill draws a short top line and a long bottom line | Active scene accent |

Choosing a new pair resets the visual sliders, including manual placement. Pick a pair before calibrating. To change just one frame afterward, use **Taskbar frame** or **Start frame**. Select **Off** on either tab to keep only the other effect.

## Line up the taskbar

**Auto can miss some buttons.** On a horizontal taskbar, **Auto** looks for a continuous row of at least three app-sized controls. A wide Search box, text labels, gaps or an unusual Windows layout can break that row. A button count describes the detected group. It can be smaller than the number of visible icons. **Manual spacing fallback** means the editor is using your manual settings because no usable row was found.

For predictable placement, try these steps while the bar is visible.

1. Select **Islands → Manual** in the Taskbar tab. Set **Center offset** to 0% if the icons are centered. A negative offset moves the group left and a positive offset moves it right on a horizontal bar.
2. Adjust **Center span** until the middle frame covers the app row. Check both ends. If both need to move in the same direction, adjust **Center offset**. If one needs to move left and the other right, increase **Center span**.
3. For separate outlines, switch to **Tiles** and set **Tile count** to the number of equally spaced buttons you want to surround. Manual tiles have equal widths. Their short highlights can remain visible above the taskbar even when Windows covers the rest of the frame. With a wide Search box or variable-width labels, **Islands** usually fits better.
4. Open another app and check again. Manual spacing stays fixed as the row changes. Use **Rail**, **Shelf** or **Ribbon** if you prefer a frame independent of button positions. Vertical bars use manual spacing for the grouped styles.

| Control | Range | Effect |
| --- | --- | --- |
| Edge gap | 0–9 px | Changes spacing around the taskbar decoration. |
| Center span | 30–80% | Sets the width of the manual middle group relative to the whole bar. |
| Center offset | −35 to +35% | Shifts that group along the bar. The frame stays inside the ends. |
| Tile count | 3–32 | Splits the middle section in manual Tiles mode. Very narrow sections can fit fewer tiles. |
| Menu clearance | 0–32 px | Expands the Start outline outward. Try a few extra pixels if Windows covers the stroke. |
| Corner radius | 0–32 px | Rounds supported corners. Small frames limit the radius. |
| Rim glow | 0–100% | Softens the light around the stroke. |
| Tint strength | 0–20% | Adds color inside filled shapes. Set it to zero if icons lose contrast. |
| Stroke | 1–4 px | Sets the width of the outline. |

Under **Color & glow**, choose **Scene** for the active VantaGlass scene accent, a swatch for a fixed color, or **Custom** to pick your own. The scene accent comes from VantaGlass and may differ from a wallpaper supplied by another app.

## Other windows and troubleshooting

- **File Explorer** adds corner marks to the foreground folder window when it is unmaximized. Keep the window on one monitor and bring it to the front.
- **Shell panels** outlines supported foreground Windows flyouts. Availability and stacking vary by Windows build. The panel’s own controls and blur stay under Windows control.
- **Battery saver** checks placement less frequently while unplugged. A frame may take longer to follow a moved window.
- **Waiting for a visible surface** can appear while the taskbar is hidden, covered or moving. If Start fills a monitor-sized transparent window, VantaGlass looks for the smaller menu inside it. If it cannot establish the menu bounds, it skips the frame.
- **Paused for high contrast** means VantaGlass has suspended the frames to respect Windows accessibility settings.

## Stop and restore

**Reset draft** reloads your saved choices. **Stop styles** removes the frames immediately and keeps them off on the next launch. The tray menu has the same action under **Stop shell styles**. To use the saved design again, choose **Reset draft → Apply styles**.

Closing the studio while frames are running can leave VantaGlass active in the tray. **Exit and restore** removes the frames for the session. Applied styles resume when you next launch VantaGlass unless you stopped them first. To reverse saved Windows layout changes separately, use **Taskbar & Start → Taskbar → Undo**. To release a saved bar material, go to **Taskbar & Start → Taskbar → Explorer taskbar material** and select **Windows → Save material**.
