using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

// Editor: puts the texture of GritCells in a file and in the one material. Again only after GritCells changed.
public static class Grit
{
    const string GritPath = "Assets/Textures/Grit.asset";

    [MenuItem("Hotel/Grit of all surfaces")]
    public static void Make()
    {
        var grit = new Texture3D(GritCells.Size, GritCells.Size, GritCells.Size, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.MipChain) { name = "Grit", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 0 };
        byte[] cells = GritCells.Make();
        int from = 0;
        for (int level = 0, size = GritCells.Size; size > 0; level++, size /= 2)
        {
            grit.SetPixelData(cells, level, from);
            from += size * size * size * 4;
        }
        grit.Apply(false);
        AssetDatabase.DeleteAsset(GritPath);
        AssetDatabase.CreateAsset(grit, GritPath);
        Material clay = Model.Clay();
        clay.SetTexture("_Grit", grit);
        EditorUtility.SetDirty(clay);
        AssetDatabase.SaveAssets();
    }
}
