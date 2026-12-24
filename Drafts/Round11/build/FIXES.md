# Fixes for the build

Against Drafts/Round11/Merged. One real problem; what was looked at and found right is in CHECKED.md.

## The goggles have no grain in the built game
URP leaves the film grain out of a build when no VolumeProfile in the project has it on (ShaderBuildPreprocessor.cs 482, FilmGrainResourcesStripper.cs 17). Tools makes its profile while playing, so URP never sees it, and in DefaultVolumeProfile the grain is 0. No crash: the goggles are only green and clean. The profile becomes an asset. The scene has to be made again after this (night.sh scene).

### Assets/Scripts/Night/Tools.cs

OLD
```
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
```
NEW
```
using UnityEngine.Rendering;
```

OLD
```
NightLight = 2.5f, NightExposure = 1.6f;
```
NEW
```
NightLight = 2.5f;
    // What the goggles make of the picture. An asset, because URP leaves out of a build what no asset uses.
    public VolumeProfile Green;
```

OLD
```
    VolumeProfile greenProfile;
```
NEW
```
```

OLD
```
        greenProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        (green.isGlobal, green.priority, green.weight, green.sharedProfile) = (true, 40f, 0f, greenProfile);
        var color = greenProfile.Add<ColorAdjustments>();
        color.saturation.Override(-100f);
        color.colorFilter.Override(new Color(0.28f, 1f, 0.34f));
        color.postExposure.Override(NightExposure);
        var ring = greenProfile.Add<Vignette>();
        ring.intensity.Override(0.52f);
        ring.smoothness.Override(0.35f);
        var grain = greenProfile.Add<FilmGrain>();
        grain.intensity.Override(0.8f);
        grain.response.Override(0.3f);
```
NEW
```
        (green.isGlobal, green.priority, green.weight, green.sharedProfile) = (true, 40f, 0f, Green);
```

OLD
```
        Tune.Slider("Gerald/Goggles exposure", () => NightExposure, v => NightExposure = v, 0f, 5f);
```
NEW
```
```

OLD
```
        Destroy(greenProfile);
```
NEW
```
```

### Assets/Editor/GeraldSetup.cs

OLD
```
using UnityEngine;

// Editor: Gerald at the window
```
NEW
```
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Editor: Gerald at the window
```

OLD
```
        new GameObject("Tools").AddComponent<Tools>().transform.SetParent(crew.transform, false);
```
NEW
```
        var tools = new GameObject("Tools").AddComponent<Tools>();
        tools.transform.SetParent(crew.transform, false);
        tools.Green = Green();
```

OLD
```
    static void AddShop(Room bedroom, GameObject[] goods)
```
NEW
```
    static VolumeProfile Green()
    {
        const string path = "Assets/Settings/Goggles.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        var color = Effect<ColorAdjustments>();
        color.saturation.Override(-100f);
        color.colorFilter.Override(new Color(0.28f, 1f, 0.34f));
        color.postExposure.Override(1.6f);
        var ring = Effect<Vignette>();
        ring.intensity.Override(0.52f);
        ring.smoothness.Override(0.35f);
        var grain = Effect<FilmGrain>();
        grain.intensity.Override(0.8f);
        grain.response.Override(0.3f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static void AddShop(Room bedroom, GameObject[] goods)
```
