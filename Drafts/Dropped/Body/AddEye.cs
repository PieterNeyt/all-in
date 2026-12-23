using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Once, after the files are in Assets: adds the blurred eye to the one renderer that all quality levels share.
public static class AddEye
{
    const string Renderer = "Assets/Settings/PC_Renderer.asset", Look = "Assets/Shaders/BlurredEye.shader";

    public static string Add()
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer);
        if (data.rendererFeatures.Exists(f => f is BlurredEye)) return "It was there already.";
        var eye = ScriptableObject.CreateInstance<BlurredEye>();
        (eye.name, eye.Shader) = ("Blurred eye", AssetDatabase.LoadAssetAtPath<Shader>(Look));
        AssetDatabase.AddObjectToAsset(eye, data);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(eye, out _, out long id);

        var saved = new SerializedObject(data);
        SerializedProperty features = saved.FindProperty("m_RendererFeatures"), map = saved.FindProperty("m_RendererFeatureMap");
        features.arraySize++;
        features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = eye;
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
        saved.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssetIfDirty(data);
        return $"Added {eye.name} with {eye.Shader.name}.";
    }
}
