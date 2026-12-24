using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// The three quality levels, all with a size that AutoQuality chooses. Can run as often as you like. Make(true) enlarges with STP, Make(false) with FSR 1.
public static class PictureLevels
{
    const string Folder = "Assets/Settings/", Main = Folder + "PC_Renderer.asset", Light = Folder + "Low_Renderer.asset", Glow = Folder + "Glow.asset";

    public static string Make(bool isStp)
    {
        if (AssetDatabase.LoadMainAssetAtPath(Light) == null && !AssetDatabase.CopyAsset(Main, Light)) return "Nothing done, the copy failed.";
        // Without shade in corners and without drawing everything once more before: on Low every thing is drawn once.
        Change(AssetDatabase.LoadMainAssetAtPath(Light), o => o.FindProperty("m_DepthPrimingMode").intValue = (int)DepthPrimingMode.Disabled);
        Change(AssetDatabase.LoadAllAssetsAtPath(Light).Single(a => a.name == "ScreenSpaceAmbientOcclusion"), o => o.FindProperty("m_Active").boolValue = false);

        VolumeProfile glow = isStp ? MakeGlow() : null;
        // 1 is 3x3, 2 is 5x5, 3 is 7x7.
        Level("PC_RPAsset", Main, 2, glow, isStp, true);
        Level("Medium_RPAsset", Main, 1, glow, isStp, true);
        Level("Low_RPAsset", Light, 1, null, false, false);

        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        SerializedProperty levels = quality.FindProperty("m_QualitySettings");
        for (int i = levels.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            // AutoQuality sets it.
            level.FindPropertyRelative("vSyncCount").intValue = 0;
            if (level.FindPropertyRelative("name").stringValue == "Auto") levels.DeleteArrayElementAtIndex(i);
        }
        quality.FindProperty("m_CurrentQuality").intValue = levels.arraySize - 1;
        quality.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.DeleteAsset(Folder + "Auto_RPAsset.asset");
        AssetDatabase.SaveAssets();
        return $"{string.Join(", ", QualitySettings.names)}, enlarged with {(isStp ? "STP" : "FSR 1")}";
    }

    // With STP the glow is made after enlarging. A quarter of the screen looks the same there as half of the smaller picture, for a quarter of the work.
    static VolumeProfile MakeGlow()
    {
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Glow);
        if (profile != null) return profile;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Glow);
        var bloom = profile.Add<Bloom>();
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        bloom.maxIterations.Override(5);
        AssetDatabase.AddObjectToAsset(bloom, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static void Level(string name, string renderer, int softness, VolumeProfile profile, bool isStpFirst, bool hasStp) => Change(AssetDatabase.LoadMainAssetAtPath($"{Folder}{name}.asset"), o =>
    {
        o.FindProperty("m_RenderScale").floatValue = 1f;
        // Enlarging, also at the full size.
        o.FindProperty("m_ScalingMode").intValue = 1;
        o.FindProperty("m_SoftShadowQuality").intValue = softness;
        o.FindProperty("m_VolumeProfile").objectReferenceValue = profile;
        o.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadMainAssetAtPath(renderer);
        (string id, string name) stp = ("unity.stp", "Spatial-Temporal Post-Processing"), fsr = ("amd.fsr1", "FidelityFX Super Resolution 1.0");
        // The first one is used. The other one is in the build as well, for measuring.
        (string id, string name)[] order = !hasStp ? new[] { fsr } : isStpFirst ? new[] { stp, fsr } : new[] { fsr, stp };
        SerializedProperty list = o.FindProperty("m_UpscalerPriority");
        list.arraySize = order.Length;
        for (int i = 0; i < order.Length; i++)
        {
            list.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerId").stringValue = order[i].id;
            list.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerName").stringValue = order[i].name;
        }
    });

    static void Change(Object asset, Action<SerializedObject> how)
    {
        var inside = new SerializedObject(asset);
        how(inside);
        inside.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
    }
}
