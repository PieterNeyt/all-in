using System.Linq;
using UnityEditor;
using UnityEngine;

// High and Auto read each soft shadow nine times instead of sixteen, as Medium already does.
public static class ShadowQuality
{
    public static string Make() => string.Join("\n", new[] { "PC", "Auto" }.Select(name =>
    {
        string path = $"Assets/Settings/{name}_RPAsset.asset";
        var asset = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path));
        asset.FindProperty("m_SoftShadowQuality").intValue = 2;
        asset.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return $"{path}: {asset.FindProperty("m_SoftShadowQuality").intValue}";
    }));
}
