# fast: what the picture costs and what to do about it

## Order
1. `FIXES.md` (one line in `PictureSize.cs`). Nothing to rebuild.
2. `AgentScripts/NightCost.cs` replaces the one of `speed`. Run it as before, `trial.sh Night NightCost NightCost.Run "[6, 1]" 420`, and again with level 0.
There is no SHADERS.md, see below.

## What each level really does now (read in the assets and URP 17 sources; not seen in a frame debugger)
| | Low | Medium | High |
|---|---|---|---|
| Drawn first for depth | no | yes, with normals | yes, with normals |
| Shade in corners | off | on, HALF size, 8 samples, Gaussian blur | same as Medium |
| Smoothing | TAA High | TAA High | TAA High |
| Enlarging | FSR 1 | FSR 1 | FSR 1 |
| Shadows of lamps | 3x3, map 1024 | 3x3, map 2048 | 5x5, map 2048 |
| Fine detail (`_Plain`) | none | half | all |
| Fewest lines | 510 | 640 | 780 |
All three: forward+, HDR, glow from half size with 6 steps, copy of the picture at half size, depth texture, motion vectors.
- The shade is NOT at full size. URP 17 asks only the volumes (`ScreenSpaceAmbientOcclusion.cs`: "the feature settings are an inert data reference"). `DefaultVolumeProfile` says quality Medium, which means half size. The strength is therefore 0.4 and not the 0.9 that stands in the renderer. The rows about shade in `PerfTour` and the old `NightCost` changed the dead settings and measured nothing. `PerfTour` still does.
- STP is never used: FSR 1 stands first in the list of every level. `m_UpscalingFilter: 4` is a leftover.
- FSR 1 works at size 1 as well: a conversion, enlarging and sharpening on the whole screen, after TAA.

## AutoQuality
- It chooses the size only, never the level. A new player begins on High.
- No proof yet from an exe: the logs that exist are of the build of 23-12, from before it wrote "Auto quality:". Look for that line after the next game.
- Fault, repaired in FIXES.md: on a 120 or 144 Hz screen a ring room stayed at the smallest size and was still late. Tried outside Unity in `Check/Pace.txt`.
- Not repaired: when even the smallest size is too slow it stays there. A computer four times slower gets about 20 fps on Medium.

## Clay (compiled with d3dcompiler_47, `bash Check/run.sh`, table in `Check/Clay.txt`)
- 3,230 instructions, 123 texture reads, 25 registers written down for the night, but the patterns exclude each other with real branches. Bare 1,310, masonry 1,726, paper 1,637 with everything around them. A pixel does only part of that: most reads are the kinds of soft shadow, of which one is taken.
- Reading the lamp once instead of twice gave the same number of instructions: the compiler had already joined them. Dropped.
- `half` is `float` for this compiler on Windows, so writing half gains nothing.
- The rest (early out for lamps that do not arrive, less detail far away, no detail below a pixel) is already there.
- INFERENCE: about 1,000 instructions on 1.44 million pixels is around 1 ms on this card at full speed, some more with the texture reads. So Clay cannot explain the fixed 12 ms by itself. The row "clay without its patterns" has to confirm that. The Editor's own drawing and a card that slows down when it has little to do are suspects: see the row "camera off".

## To be measured, best first. All gains are GUESSES at 1080 lines on Medium.
| | Change | Row in NightCost | Gain | Picture |
|---|---|---|---|---|
| 1 | Size 0.67 to 0.82 on Medium (AutoQuality does this in the exe) | size 0.67 | 3 to 6 ms | a little softer |
| 2 | No FSR when the size is 1 | no FSR | 0.5 to 1.5 ms | a little less sharp |
| 3 | Shade from depth alone: no normals to write | shade from depth alone | 0.3 to 1 ms | edges of the shade differ slightly |
| 4 | Glow from a quarter, 5 steps | glow from a quarter of the size | 0.2 to 0.6 ms | hardly visible |
| 5 | Shade with 4 samples | shade with half the samples | 0.1 to 0.3 ms | a little grain, TAA hides most |
| 6 | TAA one step lower | smoothing one step lower | 0.1 to 0.4 ms | thin things shimmer sooner |
| 7 | Low: depth first | depth first, then the colours (level 0) | either way | the same |
| 8 | STP | STP in place of FSR and TAA | probably costs more | sharper from few pixels |
Unity advises a lower render scale, low soft shadows and a small copy of the picture. It publishes no milliseconds for STP or FSR on this kind of card. Native render pass helps cards that draw in tiles, not this one.

## Choices for the owner
- Begin on Medium instead of High: in `Settings.cs` the standard of `Quality` from `QualitySettings.names.Length - 1` to `1`. I advise it, but it is a visible change for new players.
- For an old laptop: let AutoQuality go one level down when the smallest size is too slow for some seconds. Not built.

## Not proven
- Nothing ran in Unity. That the new NightCost measures well is not tried, only compiled.
- The shares in the simulation (35% does not depend on pixels) are a guess.

Sources: https://docs.unity.com/en-us/engine/6000.6/manual/analysis/graphics-performance-profiling/in-urp/optimize-for-better-performance.md, https://docs.unity3d.com/Manual/urp/universalrp-asset.html, https://docs.unity3d.com/Manual/urp/stp/stp-upscaler.html
