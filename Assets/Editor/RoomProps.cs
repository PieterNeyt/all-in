using UnityEditor;
using UnityEngine;

// The few things the rooms need for their games and did not have yet.
public static class RoomProps
{
    public const string Paper = "Rooms paper", Plug = "Rooms plug", Crate = "Rooms crate", Cord = "Rooms cord", Herbs = "Rooms herbs", Sheet = "Rooms sheet of water";
    public const float CrateHalf = 0.4f;

    static readonly Paint Page = Paint.Of("#b8a888", 0.15f), Iron = Paint.Of("#2a272b", 0.4f, 0.6f), Rubber = Paint.Of("#1b181b", 0.5f), Brass = Paint.Of("#9a7238", 0.6f, 0.8f),
        Wood = Paint.Of("#5a4230", 0.25f).With(Pattern.Wood, "#35261b", 0.8f), Edge = Paint.Of("#3f2e22", 0.25f).With(Pattern.Wood, "#241a13", 0.8f), Rope = Paint.Of("#7c1d22", 0.2f), Thread = Paint.Of("#a8803a", 0.4f),
        Thyme = Paint.Of("#5d6a48", 0.2f), Bay = Paint.Of("#3f4f30", 0.35f), Clear = Paint.Of("#4a6a68", 0.8f);

    [MenuItem("Hotel/Parts/Rooms, props")]
    public static void Build()
    {
        PaperModel();
        PlugModel();
        CrateModel();
        CordModel();
        HerbsModel();
        SheetModel();
        NoteModel();
    }

    public static GameObject Load(string name)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new System.IO.FileNotFoundException($"There is no model {name}. Run Hotel/Parts/Rooms, props first.");
        return prefab;
    }

    // One by one, to be scaled. The front looks along -z.
    static void PaperModel()
    {
        var model = new Model(Paper);
        var s = new Sculpt();
        s.Box(Page, Vector3.forward * 0.004f, new Vector3(0.5f, 0.5f, 0.003f), 0.001f, null, 1);
        model.Part("Paper", null, Vector3.zero, s);
        model.Save();
    }

    // Under the door of the bedroom (EventSetup). The front looks along -z.
    static void NoteModel()
    {
        var model = new Model("Secret note");
        var s = new Sculpt();
        s.Box(Page, Vector3.zero, new Vector3(0.09f, 0.105f, 0.001f), 0.0005f, null, 1);
        model.Part("Paper", null, Vector3.zero, s);
        model.Save();
    }

    static void PlugModel()
    {
        var model = new Model(Plug);
        var s = new Sculpt();
        s.Lathe(Rubber, Vector3.zero, Vector3.up, 24, new Vector2(0.13f, 0f), new Vector2(0.16f, 0.05f), new Vector2(0.15f, 0.07f), new Vector2(0f, 0.075f));
        s.Tube(Brass, 0.012f, 8, new Vector3(-0.07f, 0.07f, 0f), new Vector3(-0.07f, 0.15f, 0f), new Vector3(0f, 0.18f, 0f), new Vector3(0.07f, 0.15f, 0f), new Vector3(0.07f, 0.07f, 0f));
        model.Part("Plug", null, Vector3.zero, s);
        model.Save();
    }

    static void CrateModel()
    {
        var model = new Model(Crate);
        var s = new Sculpt();
        const float half = CrateHalf, board = 0.02f;
        s.Box(Wood, Vector3.up * half, Vector3.one * (half - board), 0.01f, null, 1);
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
            {
                s.Box(Edge, new Vector3(x * (half - 0.04f), half, z * (half - 0.04f)), new Vector3(0.045f, half, 0.045f), 0.008f, null, 1);
                foreach (float y in new[] { 0.045f, half * 2f - 0.045f })
                {
                    s.Box(Edge, new Vector3(0f, y, z * (half - 0.03f)), new Vector3(half - 0.08f, 0.045f, 0.03f), 0.008f, null, 1);
                    s.Box(Edge, new Vector3(x * (half - 0.03f), y, 0f), new Vector3(0.03f, 0.045f, half - 0.08f), 0.008f, null, 1);
                }
            }
        model.Part("Crate", null, Vector3.zero, s);
        model.Save();
    }

    // The tassel is at the origin, the rope goes up into the dark.
    static void CordModel()
    {
        var model = new Model(Cord);
        var s = new Sculpt();
        s.Tube(Rope, 0.012f, 7, Vector3.up * 0.2f, Vector3.up * 1.5f, Vector3.up * 5f);
        s.Lathe(Thread, Vector3.zero, Vector3.up, 14, new Vector2(0.03f, 0f), new Vector2(0.045f, 0.1f), new Vector2(0.02f, 0.17f), new Vector2(0.035f, 0.2f), new Vector2(0f, 0.24f));
        model.Part("Cord", null, Vector3.zero, s);
        model.Save();
    }

    // For the soup. They hang down from the origin.
    static void HerbsModel()
    {
        var model = new Model(Herbs);
        var s = new Sculpt();
        for (int i = 0; i < 14; i++)
        {
            Quaternion way = Quaternion.Euler(0f, i * 137f, 0f);
            Vector3 end = way * new Vector3(0.05f + i % 3 * 0.015f, -0.3f - i % 4 * 0.03f, 0f);
            s.Tube(Thyme, 0.003f, 4, Vector3.zero, new Vector3(0f, -0.08f, 0f), end);
            for (int leaf = 1; leaf < 5; leaf++) s.Box(i % 2 == 0 ? Bay : Thyme, Vector3.Lerp(new Vector3(0f, -0.08f, 0f), end, leaf / 4f), i % 2 == 0 ? new Vector3(0.012f, 0.028f, 0.002f) : new Vector3(0.006f, 0.009f, 0.002f), 0.001f, way * Quaternion.Euler(20f * leaf, 0f, 25f), 1);
        }
        s.Tube(Rope, 0.008f, 6, new Vector3(-0.012f, -0.08f, 0f), new Vector3(0.012f, -0.08f, 0f));
        model.Part("Herbs", null, Vector3.zero, s);
        model.Save();
    }

    // Lies over the whole floor of the bath house when nobody looks for too long.
    static void SheetModel()
    {
        var model = new Model(Sheet);
        var s = new Sculpt();
        s.Sheet(Clear, (r, c) => (new Vector3(Mathf.Lerp(-7.4f, 7.4f, c), 0f, Mathf.Lerp(-5.4f, 5.4f, 1f - r)), Vector3.up), 12, 16);
        model.Part("Water", null, Vector3.zero, s).GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Model.Folder + "/BathHouse water.mat");
        model.Save();
    }
}
