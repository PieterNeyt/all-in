# Assets/Scripts/Settings.cs

old
```
        // The last level is Auto: AutoQuality.
```
new
```
        // On every level AutoQuality chooses how large the picture is drawn.
```
old
```
        // The whole screen always as sharp as the screen is, a window always three quarters of it.
        (int wide, int high) = (Display.main.systemWidth, Display.main.systemHeight);
        if (Screen.fullScreen != FullScreen.IsOn && FullScreen.IsOn) Screen.SetResolution(wide, high, FullScreenMode.FullScreenWindow);
        else if (Screen.fullScreen != FullScreen.IsOn) Screen.SetResolution(wide * 3 / 4, high * 3 / 4, FullScreenMode.Windowed);
```
new
```
        // The whole screen always as sharp as the screen is, also when the last game was on another screen. A window always three quarters of it.
        DisplayInfo screen = Screen.mainWindowDisplayInfo;
        (int wide, int high) = (screen.width, screen.height);
        if (FullScreen.IsOn && (!Screen.fullScreen || Screen.width != wide || Screen.height != high)) Screen.SetResolution(wide, high, FullScreenMode.FullScreenWindow);
        else if (!FullScreen.IsOn && Screen.fullScreen) Screen.SetResolution(wide * 3 / 4, high * 3 / 4, FullScreenMode.Windowed);
```

# Assets/Scripts/SettingsPage.cs

old
```
        if (tab == 4) Paper.Button(sheet, "BRIGHTNESS WITH A PICTURE", new Vector2(0f, First - rows.Length * RowHigh - 6f), new Vector2(420f, 40f), () => Cover(BrightnessPage.Open));
```
new
```
        if (tab != 4) return;
        Paper.Button(sheet, "BRIGHTNESS WITH A PICTURE", new Vector2(0f, First - rows.Length * RowHigh - 6f), new Vector2(420f, 40f), () => Cover(BrightnessPage.Open));
        SizeLine.Add(sheet, First - rows.Length * RowHigh - 46f);
```

# Assets/Scripts/DevTools.cs

old
```
    readonly Dictionary<UniversalRenderPipelineAsset, float> scales = new Dictionary<UniversalRenderPipelineAsset, float>();
```
new
```
```
old
```
        // A share of what the quality level asks for.
```
new
```
        // Anything but 1 stops AutoQuality.
```
old
```
    // It is written into the settings of the project, so what it was is remembered.
    void SetScale(float share)
    {
        scale = share;
        UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
        if (!scales.TryGetValue(asset, out float own)) scales[asset] = own = asset.renderScale;
        asset.renderScale = own * share;
    }
```
new
```
    void SetScale(float share)
    {
        scale = share;
        AutoQuality.IsHeld = share != 1f;
        UniversalRenderPipeline.asset.renderScale = share;
    }
```

# Assets/Scripts/ExeTour.cs

old
```
        // QUALITY=2 bash AgentScripts/exe.sh ...: 0 Low, 1 Medium, 2 High. Without it Auto.
```
new
```
        // QUALITY=1 bash AgentScripts/exe.sh ...: 0 Low, 1 Medium, 2 High. Without it High.
```

# Assets/Scripts/PerfTour.cs

old
```
        QualitySettings.vSyncCount = 0;
```
new
```
        AutoQuality.IsHeld = true;
        QualitySettings.vSyncCount = 0;
```
old
```
        float scale = pipeline.renderScale;
```
new
```
        float scale = pipeline.renderScale = 1f;
        AntialiasingMode smooth = data.antialiasing;
```
old
```
        yield return Against(scene, "no smoothing", () => data.antialiasing = AntialiasingMode.None, () => data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing);
```
new
```
        yield return Against(scene, "soft shadows medium", () => Soft(2), () => Soft(0));
        yield return Against(scene, "no smoothing", () => data.antialiasing = AntialiasingMode.None, () => data.antialiasing = smooth);
        var renderer = (UniversalRendererData)pipeline.rendererDataList[0];
        void Once(bool isOnce) { renderer.depthPrimingMode = isOnce ? DepthPrimingMode.Disabled : DepthPrimingMode.Auto; shade.SetActive(!isOnce); }
        void Enlarge(string upscaler) => ((UniversalRenderPipeline)RenderPipelineManager.currentPipeline).SetUpscaler(upscaler);
        var glow = new GameObject("Glow").AddComponent<Volume>();
        (glow.enabled, glow.priority, glow.sharedProfile) = (false, 1000f, ScriptableObject.CreateInstance<VolumeProfile>());
        var bloom = glow.sharedProfile.Add<Bloom>();
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);
        foreach (float share in new[] { 1f, 0.61f })
        {
            pipeline.renderScale = share;
            Enlarge("amd.fsr1");
            yield return Against(scene, $"STP at {share:0.00}", () => Enlarge("unity.stp"), () => Enlarge("amd.fsr1"));
            yield return Against(scene, $"STP, glow 1/4 at {share:0.00}", () => { Enlarge("unity.stp"); glow.enabled = true; }, () => { Enlarge("amd.fsr1"); glow.enabled = false; });
            yield return Against(scene, $"drawn once at {share:0.00}", () => Once(true), () => Once(false));
        }
        pipeline.renderScale = scale;
        UnityEngine.Object.Destroy(glow.gameObject);
```
