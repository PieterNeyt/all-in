using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The throat of WoodsThroatFlesh and the mouth that hangs in the woods, as prefabs. After the Glutton: the lips are his.
public static class WoodsThroatModel
{
    public const string Inside = "Woods throat", Mouth = "Woods mouth", Awake = "Awake", Jaw = "Jaw", Gullet = "Gullet";
    const string FleshPath = Model.Folder + "/Woods flesh.mat", LipsPath = Model.Folder + "/Woods mouth lips.asset";
    // Everybody walks up to him here, and he is twice as large as in the castle.
    const float Fine = 1.3f;
    // So deep in the ground that the lower lip of the open mouth lies on the path.
    const float Sunk = 1.35f;

    static readonly Paint
        Sinew = Paint.Of("#7a2a30", 0.82f).With(Pattern.Meat, "#2a0a14", 1f), Hide = Paint.Of("#6f4a46", 0.6f).With(Pattern.Skin, "#3a1a1a", 4f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 6.5f), 1f);

    public static GameObject[] All() => new[] { BuildInside(), BuildMouth() };

    [MenuItem("Hotel/Woods/Throat")]
    static void Again() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 110000))));

    static Material Wet()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(FleshPath);
        if (material != null) return material;
        material = new Material(Shader.Find("All In/Woods flesh"));
        AssetDatabase.CreateAsset(material, FleshPath);
        return material;
    }

    static MeshRenderer Show(string name, Transform parent, Sculpt s, bool hasShadow)
    {
        MeshRenderer look = DollMesh.Show(name, parent, DollMesh.Made(name, s));
        look.sharedMaterial = Wet();
        look.shadowCastingMode = hasShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return look;
    }

    static GameObject BuildInside()
    {
        var root = new GameObject(Inside);
        for (int i = 0; i < WoodsThroatFlesh.Pieces; i++)
        {
            Show($"Wall {i}", root.transform, WoodsThroatFlesh.Wall(i), false);
            Show($"Arms {i}", root.transform, WoodsThroatFlesh.Arms(i), true);
            Show($"Strands {i}", root.transform, WoodsThroatFlesh.Strands(i), true);
            Show($"Teeth {i}", root.transform, WoodsThroatFlesh.Teeth(i), true);
        }
        for (int i = 1; i < WoodsThroatFlesh.Guests.Length; i++) Show($"Guest {i}", root.transform, WoodsThroatFlesh.Eaten(i), true);

        (Vector3 place, Quaternion turn) = WoodsThroatFlesh.PlaceOf(WoodsThroatFlesh.Guests[0]);
        Transform awake = DollMesh.Joint(Awake, root.transform, place);
        awake.localRotation = turn;
        awake.localScale = Vector3.one * WoodsThroatFlesh.Large;
        Show("Face", awake, WoodsThroatGuest.Head(WoodsThroatFlesh.Guests[0].Look), true);
        foreach (float side in new[] { -1f, 1f })
        {
            string which = side < 0f ? " L" : " R";
            Transform eye = DollMesh.Joint("Eye" + which, awake, WoodsThroatGuest.EyeAt(side)), lids = DollMesh.Joint("Lids" + which, awake, WoodsThroatGuest.EyeAt(side));
            lids.localRotation = WoodsThroatGuest.LidTurn(side);
            Show("Ball" + which, eye, WoodsThroatGuest.LooseBall(), false);
            Show("Upper" + which, lids, WoodsThroatGuest.LooseLid(true), false);
            Show("Lower" + which, lids, WoodsThroatGuest.LooseLid(false), false);
        }
        return DollMesh.Save(root);
    }

    // Everything in the measure of the Glutton, and as much larger as he is.
    static GameObject BuildMouth()
    {
        var root = new GameObject(Mouth);
        Transform large = DollMesh.Joint("Large", root.transform, V(0f, -Sunk, 0f));
        large.localScale = Vector3.one * Glutton.Big;
        var his = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Glutton.Name}.prefab").GetComponent<GluttonMouth>().Face;
        Mesh skin = SkinOnly(new GluttonFace().ToMesh("Lips", Fine));
        AssetDatabase.DeleteAsset(LipsPath);
        AssetDatabase.CreateAsset(skin, LipsPath);
        var lips = DollMesh.Joint("Lips", large).gameObject.AddComponent<SkinnedMeshRenderer>();
        (lips.sharedMesh, lips.sharedMaterial, lips.localBounds) = (skin, his.sharedMaterial, his.localBounds);
        DollMesh.Show("Sack", large, DollMesh.Made("Sack", Sack()));
        DollMesh.Show("Sinews", large, DollMesh.Made("Sinews", Sinews()));
        Show("Cavity", root.transform, WoodsThroatLining.Cavity(), false);
        Show(Gullet, root.transform, WoodsThroatLining.Gullet(), false);
        Show(Jaw, root.transform, WoodsThroatLining.Jaw(), false);
        return DollMesh.Save(root);
    }

    // His teeth, gums and tongue have no back, because nobody sees that in the castle. Here WoodsThroatLining takes their place.
    static Mesh SkinOnly(Mesh skin)
    {
        var corners = new List<int>();
        skin.GetIndices(corners, 0, 0);
        List<Vector4> seconds = DollMesh.Channel(skin, 2);
        var left = new List<int>();
        for (int i = 0; i < corners.Count; i += 3) if ((Pattern)Mathf.RoundToInt(seconds[corners[i]].w) is not (Pattern.Meat or Pattern.Enamel)) left.AddRange(corners.GetRange(i, 3));
        skin.lodCount = 1;
        skin.SetTriangles(left, 0);
        Vector3[] still = skin.vertices;
        Slim.Levels(skin, Fine, Enumerable.Range(0, skin.blendShapeCount).Select(i =>
        {
            var moves = new Vector3[still.Length];
            skin.GetBlendShapeFrameVertices(i, 0, moves, null, null);
            return still.Select((p, k) => p + moves[k]).ToArray();
        }).ToArray());
        return skin;
    }

    // The edge where his skin ends, as GluttonFace makes it.
    static Vector3 Rim(float angle, float beyond, float deep) => V(Mathf.Cos(angle) * 0.86f * beyond, 1.45f + Mathf.Sin(angle) * (Mathf.Sin(angle) > 0f ? 1.66f : 1.2f) * beyond, -0.03f - deep);

    // Torn off the wall he lived in: the skin goes on into rags, and behind it hangs what else there is of him.
    static Sculpt Sack()
    {
        var s = new Sculpt();
        s.Hide(Hide, 34, 90, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, back = Flesh.Step(0.18f, 1f, r), rough = Flesh.Noise(V(Mathf.Cos(angle) * 3f, Mathf.Sin(angle) * 3f, r * 5f), 1f), roll = Mathf.Abs(Mathf.Sin(r * 9f + 3f * rough));
            float beyond = 1f + 0.12f * Mathf.Sin(Mathf.Min(1f, r / 0.18f) * Mathf.PI) + 0.1f * roll * Mathf.Min(1f, r * 8f) + 0.12f * (rough - 0.5f) * Mathf.Min(1f, r * 8f);
            return Rim(angle, beyond * Mathf.Sqrt(Mathf.Max(0.0001f, 1f - back * back)), 1.35f * back);
        }, (p, n, r, c) =>
        {
            float rough = Flesh.Noise(p, 9f);
            Color now = Color.Lerp(Hide.Color, Sinew.Color, Flesh.Step(0.35f, 0.65f, Flesh.Noise(p, 2.4f)));
            return Color.Lerp(now, Flesh.Of("#1c0a0c"), 0.6f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p, 5f))) * (0.5f + rough);
        });
        Sculpt.Lighten(1.2f, s);
        return s;
    }

    // Cords that hold him between the trees, thicker where they come out of him, with rags of skin in between.
    static Sculpt Sinews()
    {
        var s = new Sculpt();
        for (int i = 0; i < 30; i++)
        {
            float angle = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, (i + 0.8f * Own(i, 1)) / 30f), far = Mathf.Lerp(1.5f, 2.6f, Own(i, 2)), thick = Mathf.Lerp(0.012f, 0.05f, Own(i, 3) * Own(i, 4) * 1.8f);
            Vector3 from = Rim(angle, 0.97f, 0.05f), to = Rim(angle + 0.25f * (Own(i, 5) - 0.5f), far, 0.1f + 0.7f * Own(i, 6));
            var path = new Vector3[14];
            for (int k = 0; k < path.Length; k++)
            {
                float t = k / 13f;
                path[k] = Vector3.Lerp(from, to, t) + V(0f, -0.22f * Mathf.Sin(t * Mathf.PI) * Own(i, 7), 0f) + 0.05f * V(Mathf.Sin(t * 8f + i), Mathf.Cos(t * 7f + 2f * i), Mathf.Sin(t * 6f + 3f * i));
            }
            s.Tube(Sinew, path, t => thick * (0.45f + 1.3f * Mathf.Pow(1f - t, 3f) + 0.5f * Mathf.Pow(t, 4f) + 0.12f * Mathf.Sin(t * 40f + i)), 7);
        }
        // Slack rags, seen from both sides.
        for (int i = 0; i < 16; i++)
        {
            float angle = Mathf.Lerp(-0.2f, Mathf.PI + 0.2f, (i + 0.7f * Own(i, 11)) / 16f), wide = Mathf.Lerp(0.06f, 0.2f, Own(i, 12)), length = Mathf.Lerp(0.25f, 1.1f, Own(i, 13));
            Vector3 from = Rim(angle, 1.05f, 0f), aside = Rim(angle + 0.01f, 1.05f, 0f) - from;
            aside = aside.normalized;
            Vector3 On(float r, float c)
            {
                float edge = 1f - 0.75f * r * Flesh.Noise(V(i, c * 3f, r * 4f), 1f);
                return from + aside * (wide * (c * 2f - 1f) * edge) + V(0f, -length * r, 0.05f + 0.1f * r + 0.05f * Mathf.Sin(c * 7f + r * 4f + i) * r);
            }
            foreach (bool isOver in new[] { false, true }) s.Hide(Hide, 9, 6, On, (p, n, r, c) => Color.Lerp(Hide.Color, Flesh.Of("#3a0c0e"), r) * (0.5f + Flesh.Noise(p, 20f)), isOver);
        }
        s.Shade(0, (p, n, c) => c * (0.6f + 0.7f * Flesh.Noise(p, 11f)));
        Sculpt.Lighten(1.5f, s);
        return s;
    }
}
