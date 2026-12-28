using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;

// What Gerald lost, and two warnings. The four parts stand on their origin and look along +z.
public static class GeraldParts
{
    public static readonly Paint Green = Paint.Of("#66744c", 0.22f), Tan = Paint.Of("#94694c", 0.22f), Meat = Paint.Of("#7a1a18", 0.45f), Fat = Paint.Of("#b09a68", 0.3f), Bone = Paint.Of("#b5a57e", 0.15f), Hair = Paint.Of("#241a14", 0.1f), Thread = Paint.Of("#120c0a", 0.1f),
        Wood = Paint.Of("#4a2e1e", 0.25f).Worn(Pattern.Wood, 0.5f, 3f), Brass = Paint.Of("#94702f", 0.45f, 0.5f), Gold = Paint.Of("#d0a546", 0.75f, 0.9f), Silver = Paint.Of("#8d8c86", 0.6f, 0.6f), Hollow = Paint.Of("#0b0203", 0.1f), Enamel = Paint.Of("#b3a473", 0.35f),
        Velvet = Paint.Of("#6b1420", 0.05f).With(Pattern.Cloth, "#30070d", 2f), Plaster = Paint.Of("#b98a68", 0.08f), Page = Paint.Of("#a8986f", 0.05f);

    [MenuItem("Hotel/Parts/Gerald parts")]
    static void MakeAll() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 25000))));

    public static GameObject[] All() => new[] { PartsInner.Brain(), PartsOuter.Leg(), PartsInner.Heart(), PartsOuter.Behind(), PartsOuter.VelvetCushion(), ThroneBarriers.Pedestal(), ThroneBarriers.Cords(), PortraitGallery.GeraldPortrait(), Words() };

    // In somebody's arms they have to fit through every door: no wider than the golden chair.
    static GameObject Shrunk(GameObject prefab, float size)
    {
        foreach (Mesh mesh in prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Distinct())
        {
            mesh.vertices = mesh.vertices.Select(v => v * size).ToArray();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
        foreach (Transform part in prefab.GetComponentsInChildren<Transform>(true)) part.localPosition *= size;
        foreach (BoxCollider box in prefab.GetComponentsInChildren<BoxCollider>(true)) (box.center, box.size) = (box.center * size, box.size * size);
        PrefabUtility.SavePrefabAsset(prefab);
        return prefab;
    }

    public static void Ball(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion? turn = null, int rows = 8, int sides = 12)
    {
        Quaternion way = turn ?? Quaternion.identity;
        s.Sheet(paint, (r, c) =>
        {
            float up = (r - 0.5f) * Mathf.PI, a = c * 2f * Mathf.PI;
            Vector3 n = V(Mathf.Cos(up) * Mathf.Cos(a), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Sin(a));
            return (middle + way * Vector3.Scale(n, half), way * V(n.x / half.x, n.y / half.y, n.z / half.z).normalized);
        }, rows, sides + 1);
    }

    public static Color Mix(Color from, Paint to, float part) { Color c = Color.Lerp(from, to.Color, part); return new Color(c.r, c.g, c.b, from.a); }

    public static float Spots(Vector3 p, float size) => Mathf.PerlinNoise(p.x * size + 31f, p.y * size + p.z * size * 0.7f + 17f);

    public static void Curly(Sculpt s, Volume skin, Vector3 from, Vector3 way, float length, Vector3 shift)
    {
        Vector3 root = skin.Touch(from, way), n = skin.Normal(root), aside = Vector3.Cross(n, V(0.3f, 0.9f, 0.2f)).normalized * length;
        Lean.Cord(s, Hair, new[] { root - n * 0.004f, root + n * length * 0.45f, root + n * length * 0.6f + aside * R(-0.4f, 0.4f) - Vector3.up * length * 0.5f, root + n * length * 0.4f + aside * R(-0.5f, 0.5f) - Vector3.up * length }.Select(p => p + shift).ToArray(), t => 0.0024f * (1f - 0.8f * t), 3);
    }

    public static Material Glass()
    {
        const string path = Model.Folder + "/Gerald glass.mat";
        var glass = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (glass != null) return glass;
        glass = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.55f, 0.75f, 0.7f, 0.12f), renderQueue = (int)RenderQueue.Transparent };
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.SetFloat("_Surface", 1f);
        glass.SetFloat("_SrcBlend", (float)BlendMode.One);
        glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0f);
        glass.SetFloat("_Smoothness", 0.92f);
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        AssetDatabase.CreateAsset(glass, path);
        return glass;
    }

    // ---- Repeats what the books say. 54 x 80 x 40 cm.

    // ---- It was in the bath with its boot on. 24 x 88 x 40 cm.

    // ---- Served. 77 x 49 x 68 cm with the cover shut.

    // ---- It takes the throne, see BehindModel. 41 x 50 x 29 cm.

    // ---- On a wall: its origin is the middle of the words on the face of the wall, +z goes into the room. 112 x 95 cm.

    static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
    {
        ['D'] = "0 0,0 1|0 1,.7 .8,.95 .45,.6 .1,0 0", ['O'] = ".5 1,.05 .7,.1 .2,.5 0,.9 .25,.9 .75,.45 1", ['N'] = "0 0,.05 1|0 1,.9 0|.9 0,.95 1", ['T'] = "0 .95,1 1|.5 1,.45 0", ['F'] = "0 0,.05 1|0 1,.9 .95|0 .5,.7 .55",
        ['E'] = "0 0,.05 1|0 1,.9 .95|0 .5,.7 .55|0 0,.95 .05", ['H'] = "0 0,.05 1|.9 0,.95 1|0 .5,.95 .45", ['I'] = ".5 1,.45 0", ['M'] = "0 0,.1 1|.1 1,.5 .35|.5 .35,.9 1|.9 1,1 0",
    };

    static GameObject Words()
    {
        Seed(45);
        var model = new Model("Scratched words");
        var s = new Sculpt();
        Paint raw = Paint.Of("#a89f88", 0.03f), deep = Paint.Of("#0d0a09", 0.03f), dried = Paint.Of("#4a0f0b", 0.2f);
        void Scratch(Paint paint, Vector2 a, Vector2 b, float wide, float z)
        {
            Vector2 aside = H(a.y - b.y, b.x - a.x).normalized * wide, middle = Vector2.Lerp(a, b, 0.35f);
            // Whoever reads it looks to -z, and then right is -x.
            Vector3 At(Vector2 p) => V(-p.x, p.y, z);
            Flat(s, paint, Vector3.forward, At(a), At(middle - aside), At(b), At(middle + aside));
        }
        // Three nails at once, never quite beside each other.
        void Nails(Vector2 a, Vector2 b, float bloody)
        {
            Vector2 across = H(a.y - b.y, b.x - a.x).normalized, along = (b - a).normalized;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 from = a + across * (i * 0.0125f + R(-0.003f, 0.003f)) - along * R(-0.008f, 0.02f), to = b + across * (i * 0.0125f + R(-0.004f, 0.004f)) + along * R(-0.012f, 0.03f);
                float wide = R(0.0035f, 0.006f);
                Scratch(deep, from + H(0.003f, -0.004f), to + H(0.003f, -0.004f), wide * 1.5f, 0.003f);
                Scratch(R(0f, 1f) < bloody ? dried : raw, from, to, wide, 0.005f);
            }
        }
        string[] lines = { "DO NOT", "FEED", "HIM" };
        float[] high = { 0.23f, 0.27f, 0.3f }, foot = { 0.23f, -0.1f, -0.44f };
        for (int l = 0; l < lines.Length; l++)
        {
            float wide = high[l] * 0.58f, step = high[l] * 0.82f, left = -(lines[l].Length * step - (step - wide)) / 2f;
            for (int i = 0; i < lines[l].Length; i++)
            {
                if (lines[l][i] == ' ') continue;
                Vector2 corner = H(left + i * step + R(-0.008f, 0.008f), foot[l] + R(-0.015f, 0.015f));
                float lean = R(-0.02f, 0.03f);
                foreach (string line in Letters[lines[l][i]].Split('|'))
                {
                    Vector2[] at = line.Split(',').Select(p => p.Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).Select(p => corner + H(p[0] * wide + lean * p[1], p[1] * high[l])).ToArray();
                    for (int k = 1; k < at.Length; k++) Nails(at[k - 1], at[k], l * 0.22f);
                }
            }
        }
        // Here somebody was pulled away. One nail stayed.
        for (int i = 0; i < 4; i++) Scratch(i % 2 == 0 ? dried : raw, H(0.36f + i * 0.024f, -0.33f + 0.012f * Mathf.Sin(i * 2f)), H(0.47f + i * 0.03f, -0.5f - 0.03f * Mathf.Sin(i * 1.3f)), 0.0055f, 0.005f);
        Lean.Slab(s, Bone, V(-0.475f, -0.485f, 0.008f), V(0.0065f, 0.01f, 0.0025f), 0.002f, Quaternion.Euler(-25f, 0f, 30f));
        model.Part("Words", null, Vector3.zero, s);
        return model.Save();
    }
}

public static partial class PortraitGallery
{
    // How he was before: well fed. Its origin is the middle of the painting, on the wall. 1.4 x 1.9 m.
    public static GameObject GeraldPortrait()
    {
        Seed(46);
        var model = new Model("Gerald portrait");
        var s = new Sculpt();
        Vector2 half = H(0.34f, 0.43f);
        const float size = 1.5f;
        Paint green = Paint.Of("#6f8050", 0.3f), tan = Paint.Of("#b07c58", 0.3f), beard = Paint.Of("#2e2119", 0.2f), fur = Paint.Of("#b5ac96", 0.08f);
        Canvas(s, Paint.Of("#5a2a1c", 0.3f), Outline(Shape.Square, half), H(0f, 0.1f));
        Frame(s, Shape.Square, half, Gold.Times(1.4f), 0.13f, true);
        s.Box(Clean, V(0f, -half.y - 0.075f, 0.075f), V(0.12f, 0.024f, 0.02f), 0.006f, null, 1);
        // The castle is small behind him.
        foreach (float side in Sides)
        {
            Cut(s, "#2b1714", 1, H(side * 0.335f, -0.2f), H(side * 0.335f, 0f), H(side * 0.2f, -0.03f), H(side * 0.16f, -0.2f));
            foreach ((float x, float high) in new[] { (0.3f, 0.12f), (0.245f, 0.05f) })
            {
                Bar(s, "#1d1012", 2, side * x - 0.02f, side * x + 0.02f, -0.1f, high);
                Cut(s, "#1d1012", 2, H(side * x - 0.028f, high), H(side * x + 0.028f, high), H(side * x, high + 0.055f));
                Bar(s, "#e08a2c", 3, side * x - 0.006f, side * x + 0.006f, high - 0.04f, high - 0.015f);
            }
        }
        // As wide as the frame, in ermine.
        Apply(s, new Volume().Ball(V(0f, -0.4f, 0.03f), V(0.33f, 0.29f, 0.07f)).Cut(V(0f, -0.425f, 0f), Vector3.down), Velvet.Times(1.5f), 0.026f);
        var collar = new Volume();
        for (int i = 0; i <= 12; i++) { float a = Mathf.Lerp(-1.25f, 1.25f, i / 12f); collar.Ball(V(Mathf.Sin(a) * 0.25f, -0.28f + 0.135f * (1f - Mathf.Cos(a)), 0.085f - 0.03f * Mathf.Abs(Mathf.Sin(a))), V(0.045f, 0.058f, 0.028f), 0.012f); }
        Apply(s, collar, fur, 0.017f);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Lerp(-1.1f, 1.1f, i / 8f);
            s.Lathe(Ink, collar.Touch(V(Mathf.Sin(a) * 0.25f, -0.28f + 0.135f * (1f - Mathf.Cos(a)) + 0.02f * (i % 2 * 2f - 1f), 0.5f), Vector3.back), Vector3.forward, 6, H(0.0085f, -0.002f), H(0f, 0.006f));
        }
        Vector3[] chain = Enumerable.Range(0, 13).Select(i => Mathf.Lerp(-1.1f, 1.1f, i / 12f)).Select(a => V(Mathf.Sin(a) * 0.19f, -0.24f - Mathf.Cos(a) * 0.12f, 0.118f)).ToArray();
        foreach (Vector3 link in chain) s.Lathe(Clean, link, Vector3.forward, 8, H(0.016f, -0.02f), H(0.015f, 0.004f), H(0f, 0.01f));
        s.Lathe(Clean, V(0f, -0.38f, 0.1f), Vector3.forward, 16, H(0.036f, -0.02f), H(0.034f, 0.014f), H(0.024f, 0.018f), H(0.023f, 0.012f), H(0f, 0.013f));
        s.Lathe(Lips.Times(2f), V(0f, -0.38f, 0.111f), Vector3.forward, 10, H(0.019f, 0f), H(0.01f, 0.012f), H(0f, 0.013f));

        Volume face = new Volume().Ball(V(0f, -0.16f, 0.02f), V(0.12f, 0.13f, 0.05f)).Ball(V(0f, 0.09f, 0.04f), V(0.13f, 0.14f, 0.065f), 0.03f).Ball(V(0f, -0.035f, 0.05f), V(0.137f, 0.09f, 0.062f), 0.04f)
            .Limb(V(-0.09f, 0.115f, 0.093f), V(-0.02f, 0.095f, 0.108f), 0.014f, 0.017f, 0.015f).Limb(V(0.09f, 0.115f, 0.093f), V(0.02f, 0.095f, 0.108f), 0.014f, 0.017f, 0.015f)
            .Limb(V(0f, 0.085f, 0.11f), V(0.01f, 0.05f, 0.13f), 0.013f, 0.016f, 0.012f).Limb(V(0.01f, 0.05f, 0.13f), V(0.002f, 0.022f, 0.137f), 0.016f, 0.024f, 0.012f);
        foreach (float side in Sides) face.Ball(V(side * 0.137f, 0.055f, 0.035f), V(0.02f, 0.042f, 0.018f), 0.01f).Ball(V(side * 0.075f, 0.025f, 0.09f), V(0.034f, 0.028f, 0.022f), 0.02f);
        Vector2[] eyes = { H(-0.05f, 0.075f), H(0.05f, 0.075f) };
        const float wide = 0.023f, black = wide * 0.3f;
        foreach (Vector3 front in On(face, 0.004f, eyes)) face.CarveBall(front, V(wide * 1.3f, wide * 0.95f, 0.034f), 0.01f);
        int from = s.Count;
        Apply(s, face, green, 0.013f);
        s.Shade(from, (p, n, c) => { Color own = p.x < 0f ? green.Color : tan.Color; return new Color(own.r, own.g, own.b, c.a); });

        // The seam of his two halves, the beard and the grin.
        Vector3[] seam = On(face, 0.001f, Enumerable.Range(0, 6).Select(i => H(0f, 0.2f - i * 0.018f)).ToArray());
        Lean.Cord(s, Ink, seam, _ => 0.0026f, 4);
        foreach (Vector3 at in seam) Lean.Cord(s, Ink, 0.0024f, 4, at + V(-0.014f, 0.003f, 0.001f), at + V(0f, 0f, 0.003f), at + V(0.014f, -0.003f, 0.001f));
        var mane = new Volume();
        for (int i = 0; i <= 14; i++) { float a = Mathf.Lerp(-1.75f, 1.75f, i / 14f); mane.Ball(V(Mathf.Sin(a) * 0.132f, -0.05f - Mathf.Cos(a) * 0.105f, 0.09f), V(0.036f, 0.05f, 0.04f), 0.012f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg)); }
        Apply(s, mane, beard, 0.014f);
        float Low(float u) => -0.078f + 0.036f * u * u;
        float High(float u) => Low(u) + 0.052f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.55f);
        const float mouth = 0.088f;
        Vector3 Lip(float u, float y, float lift) => face.Touch(V(u * mouth, y, 0.5f), Vector3.back) + V(0f, 0f, lift);
        s.Sheet(Ink, (r, c) => { float u = c * 2f - 1f; return (Lip(u, Mathf.Lerp(Low(u), High(u), r), 0.003f), Vector3.forward); }, 4, 23);
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 9; i++)
            {
                float u = ((i + 0.5f) / 4.5f - 1f) * 0.92f, tall = (High(u) - Low(u)) * 0.235f;
                bool isGold = row == 0 && i == 5;
                Lean.Slab(s, isGold ? Clean.Times(1.3f) : Ivory, Lip(u, row == 0 ? High(u) - tall : Low(u) + tall, 0.006f), V(mouth / 9f * 0.93f, tall * (isGold ? 1.15f : 0.94f), isGold ? 0.007f : 0.005f), 0.0018f);
            }
        Lean.Cord(s, Lips, Enumerable.Range(0, 33).Select(i => { float a = i / 32f * 2f * Mathf.PI, u = Mathf.Cos(a); return Lip(u, Mathf.Sin(a) > 0f ? High(u) : Low(u), 0.004f); }).ToArray(), _ => 0.0065f, 6);
        // A star on the tooth.
        Vector3 star = Lip(0.24f, High(0.24f) - 0.01f, 0.016f);
        for (int i = 0; i < 4; i++) { Vector3 way = Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up * (i % 2 == 0 ? 0.017f : 0.008f); Lean.Stroke(s, White, star - way, star + way, Vector3.forward, 0.0014f); }
        foreach (float side in Sides)
        {
            s.Tube(beard, new[] { V(side * 0.004f, 0f, 0.142f), V(side * 0.05f, -0.004f, 0.138f), V(side * 0.1f, 0.012f, 0.122f), V(side * 0.128f, 0.045f, 0.112f), V(side * 0.118f, 0.062f, 0.112f) }, t => Mathf.Lerp(0.014f, 0.003f, t), 7);
            // He frowns at whoever looks up to him.
            s.Tube(beard, On(face, 0.004f, H(side * 0.018f, 0.1f), H(side * 0.055f, 0.122f), H(side * 0.1f, 0.13f)), t => 0.013f * (1f - 0.55f * t), 7);
        }
        Vector3 brow = V(0f, 0.185f, 0.045f);
        Hat(s, Clean, brow, 0f, H(0.128f, 0f), H(0.133f, 0.008f), H(0.128f, 0.016f), H(0.133f, 0.055f));
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(8f, 172f, i / 6f) * Mathf.Deg2Rad;
            Vector3 foot = brow + V(Mathf.Cos(a) * 0.131f, 0.05f, Mathf.Sin(a) * 0.05f);
            s.Lathe(Clean, foot, Vector3.up, 6, H(0.017f, 0f), H(0.003f, i % 2 == 1 ? 0.06f : 0.042f));
            s.Lathe(i % 2 == 1 ? Lips.Times(2f) : Ivory, foot + V(0f, i % 2 == 1 ? 0.058f : 0.04f, 0f), Vector3.up, 7, H(0f, 0f), H(0.009f, 0.008f), H(0f, 0.017f));
            if (i > 0 && i < 6) s.Lathe(i % 2 == 0 ? Paint.Of("#1f7050", 0.8f) : Lips.Times(2f), foot + V(0f, -0.024f, 0.001f), V(Mathf.Cos(a) * 0.4f, 0f, 1f), 8, H(0.01f, 0f), H(0f, 0.008f));
        }
        // Little people hold up what they have for him.
        for (int i = 0; i < 8; i++)
        {
            float x = -0.29f + i * 0.083f, y = -0.425f + 0.006f * (i % 3), z = 0.128f;
            Paint cloth = Paint.Of("#8a7850", 0.2f);
            Flat(s, cloth, Vector3.forward, V(x - 0.021f, y, z), V(x + 0.021f, y, z), V(x + 0.01f, y + 0.045f, z), V(x - 0.01f, y + 0.045f, z));
            s.Lathe(cloth, V(x, y + 0.054f, z), Vector3.forward, 9, H(0.0125f, 0f), H(0f, 0.003f));
            foreach (float side in Sides) Lean.Stroke(s, cloth, V(x + side * 0.009f, y + 0.04f, z), V(x + side * 0.015f, y + 0.082f, z), Vector3.forward, 0.0036f);
            s.Box(i % 2 == 0 ? Clean : Lips, V(x, y + 0.087f, z), V(0.014f, 0.008f, 0.003f), 0.002f, null, 1);
        }

        var pupils = new Sculpt();
        foreach (Vector3 floor in On(face, 0f, eyes))
        {
            s.Lathe(White, floor, Vector3.forward, 18, H(wide * 1.2f, 0.001f), H(wide * 0.95f, 0.009f), H(wide * 0.5f, 0.014f), H(0f, 0.015f));
            pupils.Lathe(Paint.Of("#a8781c", 0.8f), floor + V(0f, 0f, 0.0145f), Vector3.forward, 14, H(black * 1.8f, 0f), H(black * 1.5f, 0.004f), H(0f, 0.005f));
            pupils.Lathe(Ink, floor + V(0f, 0f, 0.019f), Vector3.forward, 12, H(black, 0f), H(black * 0.8f, 0.003f), H(0f, 0.004f));
        }
        Grow(s, size);
        Grow(pupils, size);
        Quaternion hang = Quaternion.Euler(0f, 0f, -1.5f);
        model.Part("Painting", null, Vector3.zero, s, hang);
        model.Part("Eyes", null, Vector3.zero, pupils, hang);
        return model.Save();
    }
}
