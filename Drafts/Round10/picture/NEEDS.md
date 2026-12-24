# The picture as a whole: how to put it in

## Order
1. Delete `AgentScripts/AutoLevel.cs` (it made the level Auto). The asset of Auto goes by itself in step 4.
2. Copy `Assets/` (`AutoQuality.cs` replaces the old one, `PictureSize.cs` and `SizeLine.cs` are new) and `AgentScripts/PictureLevels.cs`.
3. `node AgentScripts/fixes.js Drafts/Round10/picture/FIXES.md really`, then compile. Fits before or after `surface`, `watch` and `small`. In `surface` the fourth number of `plain` (Auto) can go.
4. Run `PictureLevels.Make(false)` in the Editor: three levels (Low, Medium, High), all at size 1 with enlarging on, softer shadows cheaper, `Low_Renderer.asset`, Auto away. No scene has to be rebuilt.
5. Make the test build and measure (below). Is STP cheap enough: `PictureLevels.Make(true)` and build again.

Saved choices need no code: 3 (Auto) becomes 2 because there is no 3 any more, and 2 (High) is the new High.

## The screen
Windows says that the laptop's own screen is 2048 x 1280 at 120 Hz, not 2560 x 1600: that is the preferred size in the data of the screen itself, and there is no larger one in its list. The measurements at 2560 x 1280 drew a quarter more pixels than the game does there. Measure with `WIDE=2048 HIGH=1280`.
A second screen (1920 x 1080, 60 Hz) is attached, and the last game of the players ran on a 60 Hz screen of that size. There 60 is the most anybody can see.

## Measure (`PERF=1 QUALITY=2 WIDE=2048 HIGH=1280 bash AgentScripts/exe.sh solo Dinner`, only on High, because it turns the shade in corners back on)
`PerfTour` had a fault: after "no smoothing" it left SMAA on instead of the TAA of the game, so in every scene all rows below that one were measured with other smoothing. Repaired in the blocks.
| Row | Decides |
|---|---|
| `STP at 0.61`, `STP, glow 1/4 at 0.61` | below +1.2 ms against FSR: take STP (`Make(true)`), it keeps more detail from few pixels. Above: stay with FSR |
| `STP at 1.00`, `STP, glow 1/4 at 1.00` | what STP costs in light rooms |
| `drawn once at 1.00` and `0.61` | URP draws all triangles twice on Windows (once only for depth), also without shade in corners, so "no occlusion" never showed this. Is it 2 ms or more in the hall, then ask for shade that is made after drawing (AfterOpaque, Source Depth, depth priming off) |
| `soft shadows medium` | High goes from 7x7 to 5x5 |
| `no smoothing` | again, now against TAA |
Also: play normally (without PERF) and read the lines "Auto quality:" in the log.

## Look at by hand
- Picture tab of the settings: the line below the button fits and changes.
- The moment the size changes: the smoothing starts over, so thin lines are rough for a few frames. Is it visible while walking?
- Webs, railings and candles at 0.61, FSR against STP.
- F11 twice, and the game once on each screen: full screen must be the size of that screen.

## Not proven
- Nothing ran in Unity. `PictureLevels.cs` compiles, but it has not touched an asset.
- That `gpuFrameTime` stays honest with vsync on. If the card slows its clock in light rooms, the size stays lower than needed.
- That a late frame with vsync costs one turn and not half the pace. If the hall falls to 40 or 30, that is why.
- The simulation uses costs estimated from the noisy measurements.

## For the other parts
- Size cannot save the hall: at a tenth of the size it still took 13 ms. What does not depend on pixels (triangles, shadow maps) has to come down to about 3 ms for 120.
- The opaque copy is only for `Water.shader` (bath house and the basin of `RoomProps`). Measured about 0, so it stays.
- The shadow map for lamps is too small in the Castle: "Reduced additional punctual light shadows resolution by 2 to make 26 shadow maps fit". Fewer lamps with shadows makes the others sharper.
