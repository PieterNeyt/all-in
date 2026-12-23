# Block for ExeTour (not my file): which quality, at which size it is drawn, and how long the dark lasts

Assets/Scripts/ExeTour.cs

OLD
```
        Settings.Volume.Value = 0;
```
NEW
```
        Settings.Volume.Value = 0;
        // QUALITY=2 bash AgentScripts/exe.sh ...: 0 Low, 1 Medium, 2 High. Without it Auto.
        string quality = Environment.GetEnvironmentVariable("QUALITY");
        Settings.Quality.Value = string.IsNullOrEmpty(quality) ? Settings.Quality.High : int.Parse(quality);
```

OLD
```
        float begun = Time.realtimeSinceStartup, worst = 0f;
```
NEW
```
        float begun = Time.realtimeSinceStartup, worst = 0f, dark = begun - asked;
```

OLD
```
        Say("to " + scene);
        bool hasBodies
```
NEW
```
        Say("to " + scene);
        float asked = Time.realtimeSinceStartup;
        bool hasBodies
```

OLD
```
{Profiler.GetAllocatedMemoryForGraphicsDriver() / Mega} MB"
```
NEW
```
{Profiler.GetAllocatedMemoryForGraphicsDriver() / Mega} MB, {QualitySettings.names[QualitySettings.GetQualityLevel()]} at {((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale:0.00}, {Screen.width}x{Screen.height}, there after {dark:0.0} s"
```
