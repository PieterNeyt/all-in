# cost: needs

After all of parts3.txt. `HallScene.Build()`, then `NightSetup.Build()` (the look and the camera are written in the scenes); `MenuScene` too, or the menu is a little less sharp at the full size. No models, no new files.
A copy of the present Assets with both changes, and HallCost with the two pairs below, compiles without errors. Nothing ran in Unity: every gain here is a GUESS.

## Correct first: three rows of hall_cost_post.txt measured nothing
"STP instead of simple upscaling" (100% and 77%) and "STP instead of FSR" set `pipeline.upscalingFilter`. URP 6.7 no longer reads that (`UniversalRenderPipelineAsset.cs` 1171: replaced; `UniversalRenderPipeline.cs` 505 and 2040: the list `m_UpscalerPriority`, chosen once when the pipeline is made). First in that list is FSR 1, so all rows ran on FSR 1 and never on STP. "Without STP: smoothing" is right as a number, but it is TAA with FSR. The real switch is `SetUpscaler`.

## Why "all post effects" is more than the sum
FSR 1 says that it sharpens, so URP enlarges at 100% too (`UniversalRenderPipeline.cs` 2046 to 2055). Every frame then has, after TAA, glow and the last effects pass: a conversion, EASU (enlarging) and RCAS (sharpening), each over the whole screen. Without post all of them go, together with TAA, motion vectors, the colour table and the last effects pass. No single row switched these off. This is proven as passes, not as milliseconds; how the rest of the gap divides is unknown. The measurement itself was between 4.4 and 9.6 ms.

## 1. No enlarging at the full size
- Does: at size 1 `unity.bilinear` in place of FSR, so the conversion and EASU go. RCAS stays, with the same strength (0.92, the default of URP), as the sharpening of TAA. Below size 1 all stays as it was.
- Gain, guess: 0.5 to 1.5 ms at 1080 lines, ONLY while AutoQuality draws at size 1. On a screen or in a room where it has gone to 0.9 or less: nothing.
- Looks: nearly the same. EASU at 1:1 can change thin edges a little. Compare webs and railings.
- Only in the exe: AutoQuality is not there in the Editor. Without new scenes the game runs, but is less sharp at size 1.
- DevTools and PerfTour set the size themselves; they keep the upscaler that was on last.

## 2. Glow from a quarter
- Does: first step 480x270 in place of 960x540, 5 steps in place of 6. About a quarter of the pixels of the glow.
- Gain, guess: 0.2 to 0.6 ms. The whole glow measured 0.4 and 0.9 ms, so it can never be more than that and may drown in the noise.
- Looks: the small sharp halo right around a flame gets a little wider and softer. On all levels, High too, and in all scenes with Hall.asset. Compare the chandelier and candles; leave it out when the pair stays below the noise.

## Measure
In `AgentScripts/HallCost.cs`, method `Post`, right before the line `await Pair("all post effects", ...)`. Needs neither change to be in:
```
        var drawing = (UniversalRenderPipeline)RenderPipelineManager.currentPipeline;
        await Pair("FSR at the full size (change 1)", isOn => { drawing.SetUpscaler(isOn ? "amd.fsr1" : "unity.bilinear"); eye.taaSettings.contrastAdaptiveSharpening = isOn ? 0f : 0.92f; });
        drawing.SetUpscaler("amd.fsr1");
        Bloom[] glows = effects.OfType<Bloom>().ToArray();
        await Pair("glow from half instead of a quarter (change 2)", isOn => { foreach (Bloom b in glows) { b.downscale.Override(isOn ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter); b.maxIterations.Override(isOn ? 6 : 5); } });
```
Keep a change only when its middle is clearly above the row "nothing". The method makes 8 pairs; 20 (`i < 20`, and `order[9] + order[10]`, `order[3]`, `order[16]`) make it quieter. `STP` for real: the same pair with "unity.stp".

## Looked at and left alone
- Shade in corners: already at HALF size with 8 samples on Medium. URP reads only the volume (`DefaultVolumeProfile`, quality Medium), not PC_Renderer.asset, where it says full size. From depth alone (no normals written) might save something; not proven, and the shader variant may be missing in a build.
- Overdraw: depth is drawn first (priming Auto on Medium), so every solid pixel is coloured once. Low has no priming.
- Formats: HDR is already the small one (B10G11R11), no MSAA, the opaque copy is at half size and measured nothing.
- `_Plain`: 1 on Low, 0.5 on Medium, 0 on High. On Medium it only matters within 2.75 m; further away it is already gone, so 1 would hardly help in the hall. Small patterns stop at about 8 to 13 m; masonry, plaster and paper stay on purpose.
- Clay: detail textures are read only near by, every pattern behind a real branch, lamps that do not arrive stop early. Four 3D reads per room for thrown back light. No safe saving found; 12.6 ms for the hall is not explained by one thing.
- TAA High to Medium: measured 0.25 ms, within the noise.
