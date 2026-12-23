# speed: changes in existing files

Assets/Scripts/Settings.cs: Auto is the last quality level (AutoLevel.cs makes it), and the standard.

OLD
```
        Quality = new Setting("Quality", 0, QualitySettings.names.Length - 1, 1, QualitySettings.GetQualityLevel(), v => QualitySettings.names[v]),
```
NEW
```
        // The last level is Auto: AutoQuality.
        Quality = new Setting("Quality", 0, QualitySettings.names.Length - 1, 1, QualitySettings.names.Length - 1, v => QualitySettings.names[v]),
```

Assets/Editor/HallPlaces.cs: the 20 shadow maps of the hall fit in the atlas.

OLD
```
            if (light == great || light.name == "Great clock light" || light.name == "Cloak light") light.shadows = LightShadows.Soft;
        foreach (Collider wall in walls) Object.DestroyImmediate(wall);
        return hall;
    }
```
NEW
```
            if (light == great || light.name == "Great clock light" || light.name == "Cloak light") light.shadows = LightShadows.Soft;
        SizeShadows(parent);
        foreach (Collider wall in walls) Object.DestroyImmediate(wall);
        return hall;
    }

    // 14 maps of 512 and 6 of 256 just fit in the atlas of 2048. One larger and URP halves them all. The clock hangs high, so it gets the small ones.
    public static string SizeShadows(Transform parent)
    {
        Light[] lights = parent.GetComponentsInChildren<Light>().Where(l => l.shadows != LightShadows.None).ToArray();
        foreach (Light light in lights)
        {
            var data = new SerializedObject(light.GetUniversalAdditionalLightData());
            data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = light.name == "Great clock light" ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        return string.Join(", ", lights.Select(l => $"{l.name} {l.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier}"));
    }
```

Assets/Editor/HallPlaces.cs

OLD
```
using UnityEngine;
using Object = UnityEngine.Object;
```
NEW
```
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
```
