using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Makes the quality level "Auto" once: a copy of High that can be drawn smaller, with the FSR of Medium.
public static class AutoLevel
{
    const string High = "Assets/Settings/PC_RPAsset.asset", Medium = "Assets/Settings/Medium_RPAsset.asset", Auto = "Assets/Settings/Auto_RPAsset.asset";

    public static string Make()
    {
        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        SerializedProperty levels = quality.FindProperty("m_QualitySettings");
        int last = levels.arraySize - 1;
        string name = levels.GetArrayElementAtIndex(last).FindPropertyRelative("name").stringValue;
        if (name != "High") return $"Nothing done, the last level is {name}.";
        if (!AssetDatabase.CopyAsset(High, Auto)) return "Nothing done, the copy failed.";

        var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Auto);
        SerializedObject to = new SerializedObject(asset), from = new SerializedObject(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Medium));
        foreach (string field in new[] { "m_ScalingMode", "m_UpscalerPriority", "m_UpscalingFilter" }) to.CopyFromSerializedProperty(from.FindProperty(field));
        to.ApplyModifiedPropertiesWithoutUndo();

        // A new one is a copy of the last one.
        levels.InsertArrayElementAtIndex(levels.arraySize);
        SerializedProperty level = levels.GetArrayElementAtIndex(last + 1);
        level.FindPropertyRelative("name").stringValue = "Auto";
        level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = asset;
        quality.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return $"{string.Join(", ", QualitySettings.names)}; Auto draws at {to.FindProperty("m_RenderScale").floatValue} with {to.FindProperty("m_UpscalerPriority").GetArrayElementAtIndex(0).FindPropertyRelative("upscalerId").stringValue}, vsync {level.FindPropertyRelative("vSyncCount").intValue}";
    }
}
