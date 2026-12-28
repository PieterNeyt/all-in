using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: what falls and is thrown on the way back, in the scene Night. After HunterSetup.
public static class FinaleSetup
{
    public static void Add()
    {
        var pieces = new GameObject("What falls on him").AddComponent<LordPieces>();
        (pieces.Kinds, pieces.Broken) = (FinaleModels.Kinds.Select(Load).ToArray(), FinaleModels.Broken.Select(Load).ToArray());
        var acts = pieces.gameObject.AddComponent<LordActs>();
        (acts.Chair, acts.Planks, acts.Lump, acts.Rubble, acts.Money) = (Load(FinaleModels.Chair), Load(FinaleModels.Planks), pieces.Kinds[1], pieces.Broken[1], Load(FinaleModels.Money));
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");

    // The models, and on the cabinet what makes it solid and lets it be pulled.
    public static string Models()
    {
        string said = Model.Report(TrolleyModel.Build(), 4000) + "\n" + FinaleModels.All(), path = $"{Model.Folder}/{FinaleModels.Kinds[0]}.prefab";
        GameObject cabinet = PrefabUtility.LoadPrefabContents(path);
        var solid = cabinet.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new Vector3(0f, 1.07f, 0f), new Vector3(1.24f, 2.14f, PieceRope.Deep * 2f));
        cabinet.AddComponent<PieceRope>().Solid = solid;
        PrefabUtility.SaveAsPrefabAsset(cabinet, path);
        PrefabUtility.UnloadPrefabContents(cabinet);
        return said;
    }
}
