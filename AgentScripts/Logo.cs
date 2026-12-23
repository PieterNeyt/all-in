using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class Logo
{
    public static string Set()
    {
        const string path = "Assets/Textures/Logo.png";
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        (importer.textureType, importer.npotScale, importer.alphaIsTransparency, importer.mipmapEnabled) = (TextureImporterType.Default, TextureImporterNPOTScale.None, true, true);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var logo = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { logo }, IconKind.Any);
        AssetDatabase.SaveAssets();
        return PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any)[0].name;
    }
}
