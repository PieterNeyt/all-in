using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: teeth, gums, tongue, uvula and slime of ThroatAct, in one file.
public static class ThroatModels
{
    const string Path = "Assets/Resources/Trip/Throat.asset";
    // Indoors.hlsl leaves this one alone and TripFlesh keeps it wet (TRIP_OWN).
    const Pattern Own = (Pattern)(-1);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Paint Wet(string hex) => Paint.Of(hex, 0.95f).With(Own, hex, 1f);

    [MenuItem("Hotel/Trip/Throat models")]
    public static void Make()
    {
        Directory.CreateDirectory("Assets/Resources/Trip");
        AssetDatabase.DeleteAsset(Path);
        var things = ScriptableObject.CreateInstance<ThroatThings>();
        (things.Teeth, things.Gum, things.Tongue, things.Uvula, things.Slime, things.Clay) = (new[] { Tooth(0), Tooth(1), Tooth(2) }, Gum(), Tongue(), Uvula(), Slime(), Model.Clay());
        AssetDatabase.CreateAsset(things, Path);
        foreach (Mesh mesh in things.Teeth.Concat(new[] { things.Gum, things.Tongue, things.Uvula, things.Slime })) AssetDatabase.AddObjectToAsset(mesh, things);
        EditorUtility.SetDirty(things);
        AssetDatabase.SaveAssets();
    }

    // On an object of its own; the scene builder gives it to Tripping.Parts. Make comes first.
    public static ThroatAct Add(Transform parent)
    {
        var act = new GameObject("Throat").AddComponent<ThroatAct>();
        act.transform.SetParent(parent, false);
        act.Things = AssetDatabase.LoadAssetAtPath<ThroatThings>(Path);
        return act;
    }

    static Color Mix(string a, string b, float t) => Color.Lerp(Flesh.Of(a), Flesh.Of(b), Mathf.Clamp01(t));

    // One metre high and one wide, so that its place decides its size. 0 is a fang, 1 a flat one, 2 a broken stump.
    static Mesh Tooth(int kind)
    {
        var s = new Sculpt();
        float flat = kind == 1 ? 0.6f : 0.85f;
        s.Hide(Wet("#cdb98a"), 15, 13, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, noise = Flesh.Noise(V(Mathf.Cos(angle), r * 5f, Mathf.Sin(angle) + kind * 9f), 1.7f) - 0.5f;
            float wide = kind == 0 ? 0.5f * Mathf.Pow(1f - r, 0.72f) * (1f + 0.25f * Mathf.Sin(r * 3f)) : kind == 1 ? 0.5f * Mathf.Pow(1f - Mathf.Pow(r, 3.2f), 0.5f) * (0.85f + 0.3f * r) : 0.52f * Mathf.Pow(1f - Mathf.Pow(r, 7f), 0.5f) * (1f - 0.25f * r);
            // A ring of nothing has no way it looks.
            wide = Mathf.Max(wide, 0.02f);
            float high = r * (kind == 2 ? 0.62f + 0.3f * noise + 0.12f * Mathf.Cos(angle) : 1f), bent = (kind == 0 ? -0.35f : -0.08f) * r * r;
            return V(Mathf.Cos(angle) * wide * (1f + 0.25f * noise), high, Mathf.Sin(angle) * wide * flat * (1f + 0.25f * noise) + bent);
        }, (p, n, r, c) =>
        {
            Color bone = Color.Lerp(Mix("#4a2a14", "#c9b27c", r * 3f), Flesh.Of("#e6dcc0"), Flesh.Step(0.45f, 1f, r));
            float dirt = Flesh.Step(0.55f, 0.85f, Flesh.Noise(V(p.x * 4f, p.y * 1.3f, p.z * 4f), 3f)) * (0.75f - 0.5f * r) + (kind == 2 ? Flesh.Step(0.85f, 1f, r) * 0.7f : 0f);
            return Color.Lerp(bone, Flesh.Of("#3a2412"), dirt);
        });
        return s.ToMesh("Tooth " + kind);
    }

    // A swollen lip all around the hole.
    static Mesh Gum()
    {
        var s = new Sculpt();
        s.Hide(Wet("#7a1f24"), 150, 13, (r, c) =>
        {
            float v = (r * 2f - 1f) * ThroatAct.ArchLength, angle = c * 2f * Mathf.PI;
            Vector3 middle = ThroatAct.OnArch(v < 0f ? -1f : 1f, ThroatAct.ArchLength - Mathf.Abs(v), out Vector3 away);
            float fat = 0.1f + 0.13f * Flesh.Noise(middle, 5.5f) + 0.05f * Flesh.Noise(middle, 13f);
            return middle + away * 0.1f + (away * (Mathf.Cos(angle) * 1.25f) + Vector3.back * Mathf.Sin(angle) * 1.15f) * fat;
        }, (p, n, r, c) => Color.Lerp(Mix("#5a0f16", "#b04a48", Flesh.Noise(p, 9f) * 0.7f + 0.3f * Flesh.Step(0.15f, 0.3f, -p.z)), Flesh.Of("#3a0a20"), Flesh.Step(0.05f, 0f, Mathf.Abs(Flesh.Noise(p + Vector3.one * 7f, 6f) - 0.5f)) * 0.8f));
        return s.ToMesh("Gum");
    }

    // Only its colours and rows count: ThroatTongue gives it its shape.
    static Mesh Tongue()
    {
        var s = new Sculpt();
        s.Hide(Wet("#a8484a"), ThroatTongue.Rows, ThroatTongue.Sides + 1, (r, c) => V(Mathf.Cos(c * 2f * Mathf.PI), Mathf.Sin(c * 2f * Mathf.PI), r * 9f), (p, n, r, c) =>
        {
            float top = Flesh.Step(0f, 0.6f, p.y), bumps = Flesh.Noise(V(p.x * 5f, 0f, p.z * 2.5f), 3f), coat = top * Flesh.Step(1f, 0.1f, Mathf.Abs(p.x)) * Flesh.Step(1f, 0.6f, r);
            Color skin = Color.Lerp(Mix("#8a2630", "#cf6a72", 0.3f + 0.7f * bumps * top), Flesh.Of("#c9a088"), coat * (0.25f + 0.55f * bumps));
            return Color.Lerp(skin, Flesh.Of("#4a0f18"), Flesh.Bell(p.x, 0.07f) * top * 0.4f);
        }, true);
        return s.ToMesh("Tongue");
    }

    // Hangs down from the origin, for a room of 4.4 metres.
    static Mesh Uvula()
    {
        var s = new Sculpt();
        s.Hide(Wet("#a03a3e"), 26, 15, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.5f, 0.1f, Flesh.Step(0f, 0.42f, r)) + 0.13f * Flesh.Bell(r - 0.84f, 0.17f);
            wide *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.InverseLerp(0.86f, 1f, r), 2f)));
            return V(Mathf.Cos(angle) * wide * (1f + 0.12f * Mathf.Sin(r * 9f)), 0.15f - r * 1.75f, Mathf.Sin(angle) * wide);
        }, (p, n, r, c) => Color.Lerp(Mix("#6a161c", "#c0585a", r), Flesh.Of("#3a0a20"), Flesh.Step(0.05f, 0f, Mathf.Abs(Flesh.Noise(p, 7f) - 0.5f)) * 0.7f), true);
        return s.ToMesh("Uvula");
    }

    // One metre down from the origin: a thread with drops in it.
    static Mesh Slime()
    {
        var s = new Sculpt();
        s.Hide(Wet("#b7a184"), 22, 7, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, wide = (0.006f + 0.016f * Mathf.Pow(1f - r, 6f) + 0.02f * Flesh.Bell(r - 0.96f, 0.02f) + 0.01f * Flesh.Bell(r - 0.7f, 0.03f)) * (r >= 1f ? 0.05f : 1f);
            return V(Mathf.Cos(angle) * wide, -r, Mathf.Sin(angle) * wide);
        }, (p, n, r, c) => Mix("#8c5a50", "#d8caa4", r), true);
        return s.ToMesh("Slime");
    }
}
