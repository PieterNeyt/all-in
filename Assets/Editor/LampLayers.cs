using UnityEditor;
using UnityEngine;

// Editor: the rendering layers that carry the slot of a room, see Doorway. URP throws away every layer without a name, and a new project only has names for eight.
public static class LampLayers
{
    [MenuItem("Hotel/Night/Lamp layers")]
    public static string Make()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty names = tags.FindProperty("m_RenderingLayers");
        names.arraySize = Mathf.Max(names.arraySize, Doorway.LampBit + Doorway.LampBits);
        for (int bit = 0; bit < Doorway.LampBit + Doorway.LampBits; bit++) if (names.GetArrayElementAtIndex(bit).stringValue == "") names.GetArrayElementAtIndex(bit).stringValue = $"Light Layer {bit}";
        tags.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return $"rendering layers {RenderingLayerMask.GetDefinedRenderingLayersCombinedMaskValue():x}";
    }
}
