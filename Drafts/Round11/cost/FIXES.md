# cost

Against the files in Assets of 24-12, 15.45. Two changes, each works without the other. No new files.

## 1. At the full size nothing is enlarged any more

FSR 1 also ran at 100%: a conversion and an enlarging over the whole screen that enlarge nothing. Only its sharpening stays, equally strong.

Assets/Scripts/AutoQuality.cs
OLD
```
using UnityEngine;
using UnityEngine.Rendering.Universal;
```
NEW
```
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
```
OLD
```
        UniversalRenderPipeline.asset.renderScale = size.Share;
```
NEW
```
        UniversalRenderPipeline.asset.renderScale = size.Share;
        // FSR works at the full size too, for nothing. There is no pipeline before the first frame and after another level; Fit comes back every second.
        if (RenderPipelineManager.currentPipeline is UniversalRenderPipeline drawing) drawing.SetUpscaler(size.Share == 1f ? "unity.bilinear" : "amd.fsr1");
```
Assets/Editor/HallScene.cs
OLD
```
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.TemporalAntiAliasing, AntialiasingQuality.High);
```
NEW
```
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.TemporalAntiAliasing, AntialiasingQuality.High);
        // As strong as FSR does it, for when that is off (AutoQuality).
        data.taaSettings.contrastAdaptiveSharpening = 0.92f;
```
Assets/Editor/MenuScene.cs
OLD
```
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.TemporalAntiAliasing, AntialiasingQuality.High);
```
NEW
```
        (data.antialiasing, data.antialiasingQuality) = (AntialiasingMode.TemporalAntiAliasing, AntialiasingQuality.High);
        // As strong as FSR does it, for when that is off (AutoQuality).
        data.taaSettings.contrastAdaptiveSharpening = 0.92f;
```

