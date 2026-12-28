using UnityEditor;
using UnityEngine;

// What only the scene of the return needs. Out of the body: the end of a bone, a socket, raw flesh around them and a piece of the spine, which RitualSceneBody hangs on the joints, made for a limb of 5 cm.
// Around it: what floats and flies, a ghost, and one ring of the shaft that has no end.
public static class RitualBones
{
    static readonly Paint Bone = Paint.Of("#ffffff", 0.5f);
    static readonly Color Pale = Flesh.Of("#b3a482"), Marrow = Flesh.Of("#4a0a08");
    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Parts/Ritual bones")]
    static void MakeAll() => Debug.Log(Model.Report(Make(), 16000));

    public static GameObject Make()
    {
        var model = new Model("Ritual bones");
        model.Part("Knob", null, Vector3.zero, Knob());
        model.Part("Socket", null, Vector3.zero, Socket());
        model.Part("Stump", null, Vector3.zero, Stump());
        model.Part("Vertebra", null, Vector3.zero, Vertebra());
        model.Part("Shard", null, Vector3.zero, Shard());
        model.Part("Chip", null, Vector3.zero, Chip());
        model.Part("Page", null, Vector3.zero, Page());
        model.Part("Ghost", null, Vector3.zero, Ghost());
        model.Part("Ring", null, Vector3.zero, Ring());
        return model.Save();
    }

    // The light that stands up out of the lines of the circle; RitualSceneLight gives it its colour.
    public static Material Beam() => Haze("Ritual beam", 0f, 1f);

    // The dust that the shock wave drives before it.
    public static Material Cloud() => Haze("Ritual cloud", 0.35f, 0f);

    static Material Haze(string name, float thick, float beam)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/Haze")) { enableInstancing = true }, path);
        material.SetFloat("_Thick", thick);
        material.SetFloat("_Beam", beam);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Old ivory with blood in its pores, red where the flesh begins.
    static void Stain(Sculpt sculpt, int from, System.Func<Vector3, float> meat) => sculpt.Shade(from, (p, n, now) =>
    {
        Color bone = Color.Lerp(Pale, Pale * 0.5f, Flesh.Noise(p, 60f));
        Color bloody = Color.Lerp(bone, DemonHead.Blood, 0.75f * Flesh.Step(0.5f, 0.75f, Flesh.Noise(p, 42f)));
        return Color.Lerp(bloody, Marrow * (0.5f + 0.7f * Flesh.Noise(p, 90f)), meat(p));
    });

    // Up out of the limb, with the round head that belongs in the socket.
    static Sculpt Knob()
    {
        var sculpt = new Sculpt();
        new Volume().Limb(V(0f, -0.03f, 0f), V(0.004f, 0.05f, 0f), 0.0125f, 0.0115f).Limb(V(0.004f, 0.05f, 0f), V(-0.008f, 0.066f, 0.002f), 0.0115f, 0.012f, 0.012f)
            .Ball(V(-0.011f, 0.073f, 0.003f), V(0.0185f, 0.018f, 0.0185f), 0.008f).Ball(V(0.015f, 0.058f, -0.002f), V(0.01f, 0.013f, 0.011f), 0.01f).Skin(sculpt, Bone, 0.0065f);
        Stain(sculpt, 0, p => 1f - Flesh.Step(0.004f, 0.03f, p.y + 0.012f * Flesh.Noise(p, 60f)));
        return sculpt;
    }

    // Down out of what it belongs to: two knuckles with a hollow in between.
    static Sculpt Socket()
    {
        var sculpt = new Sculpt();
        new Volume().Limb(V(0f, 0.03f, 0f), V(0f, -0.03f, 0f), 0.013f, 0.015f).Ball(V(0.014f, -0.04f, 0f), V(0.014f, 0.015f, 0.018f), 0.012f).Ball(V(-0.014f, -0.038f, 0.001f), V(0.0135f, 0.014f, 0.017f), 0.012f)
            .CarveBall(V(0f, -0.056f, 0f), V(0.012f, 0.014f, 0.022f), 0.005f).Skin(sculpt, Bone, 0.0065f);
        Stain(sculpt, 0, p => 1f - Flesh.Step(0.002f, 0.024f, -p.y + 0.012f * Flesh.Noise(p, 60f)));
        return sculpt;
    }

    // Closes the limb: a wet hollow with a torn edge that stands up.
    static Sculpt Stump()
    {
        var sculpt = new Sculpt();
        sculpt.Hide(DemonHead.Wet, 9, 33, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, ragged = Flesh.Noise(V(Mathf.Cos(angle) * 3f, Mathf.Sin(angle) * 3f, 1f), 1.2f), wide = 0.048f * r;
            float lumps = 0.006f * Flesh.Noise(V(Mathf.Cos(angle) * wide, 0f, Mathf.Sin(angle) * wide), 70f);
            float high = 0.006f + lumps - 0.012f * Mathf.Sin(r * Mathf.PI) + (0.004f + 0.017f * ragged) * Flesh.Step(0.7f, 1f, r);
            return V(Mathf.Cos(angle) * wide, high, Mathf.Sin(angle) * wide);
        }, (p, n, r, c) => Color.Lerp(Marrow, DemonHead.Meat, r) * (0.45f + 0.8f * Flesh.Noise(p, 85f)), true);
        // The outside of the edge, down along the limb.
        sculpt.Hide(DemonHead.Wet, 4, 33, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, ragged = Flesh.Noise(V(Mathf.Cos(angle) * 3f, Mathf.Sin(angle) * 3f, 1f), 1.2f), wide = Mathf.Lerp(0.048f, 0.052f, r);
            return V(Mathf.Cos(angle) * wide, Mathf.Lerp(0.01f + 0.017f * ragged, -0.03f - 0.02f * ragged, r), Mathf.Sin(angle) * wide);
        }, (p, n, r, c) => Color.Lerp(DemonHead.Meat, DemonHead.Blood, r) * (0.5f + 0.7f * Flesh.Noise(p, 80f)), true);
        return sculpt;
    }

    // One piece of the spine, its thorn to the back (-z), with the stubs of two ribs.
    static Sculpt Vertebra()
    {
        var sculpt = new Sculpt();
        var volume = new Volume().Ball(V(0f, 0f, 0.012f), V(0.024f, 0.017f, 0.02f)).Limb(V(0f, 0.002f, -0.002f), V(0f, -0.014f, -0.052f), 0.011f, 0.006f, 0.01f);
        foreach (float side in Sides) volume.Limb(V(side * 0.012f, 0f, 0f), V(side * 0.043f, 0.006f, -0.012f), 0.0085f, 0.0065f, 0.01f);
        volume.Skin(sculpt, Bone, 0.0062f);
        foreach (float side in Sides)
        {
            float broken = side > 0f ? 0.082f : 0.066f;
            sculpt.Tube(Bone, new[] { V(side * 0.038f, 0.004f, -0.006f), V(side * 0.058f, 0f, -0.004f), V(side * broken, -0.008f, 0.012f) }, t => 0.0062f - 0.0042f * t * t, 8);
        }
        Stain(sculpt, 0, p => Flesh.Step(-0.004f, 0.014f, p.z + 0.01f * Flesh.Noise(p, 60f)));
        // Tendons up and down, to the next ones.
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 0.011f;
            sculpt.Cord(DemonHead.Wet, 7, 5, u => V(x + 0.004f * Mathf.Sin(u * 4f + x * 300f), Mathf.Lerp(0.05f, -0.05f, u), -0.004f - 0.012f * Mathf.Sin(u * Mathf.PI)), (r, c) => 0.0032f * (0.5f + 0.7f * Mathf.Sin(r * Mathf.PI)), Vector3.forward, (p, n, r, c) => Marrow * (0.6f + 0.6f * Flesh.Noise(p, 80f)));
        }
        return sculpt;
    }

    // ---- Around it

    // Thick green glass of a jar, bent as the jar was.
    static Sculpt Shard()
    {
        var sculpt = new Sculpt();
        Paint glass = Paint.Of("#4c5a48", 0.95f, 0.15f);
        Vector3 At(float r, float c) => V((c - 0.5f) * 0.075f * (1f - 0.65f * r), (r - 0.4f) * 0.09f + 0.012f * c, -5f * (c - 0.5f) * (c - 0.5f) * 0.012f);
        foreach (bool isOver in new[] { false, true }) sculpt.Hide(glass, 4, 5, (r, c) => At(r, c) + V(0f, 0f, isOver ? 0.002f : -0.002f), (p, n, r, c) => glass.Color * (0.8f + 0.5f * Flesh.Noise(p, 40f)), isOver);
        return sculpt;
    }

    static Sculpt Chip()
    {
        var sculpt = new Sculpt();
        new Volume().Ball(Vector3.zero, V(0.04f, 0.022f, 0.03f)).Cut(V(0.02f, 0f, 0f), V(1f, 0.4f, 0.2f)).Cut(V(-0.018f, 0.008f, 0f), V(-0.6f, 1f, 0.3f)).Cut(V(0f, -0.012f, 0.01f), V(0.1f, -1f, 0.6f)).Skin(sculpt, Paint.Of("#4a4844", 0.15f).With(Pattern.Stone, "#1c1b1a", 1f), 0.014f);
        return sculpt;
    }

    // Out of the great book, curled, and written on both sides.
    static Sculpt Page()
    {
        var sculpt = new Sculpt();
        Paint paper = Paint.Of("#ffffff", 0.05f);
        Color sheet = Flesh.Of("#a89468"), ink = Flesh.Of("#2a1712");
        foreach (bool isOver in new[] { false, true })
            sculpt.Hide(paper, 17, 13, (r, c) => V((c - 0.5f) * 0.17f, 0.022f * Mathf.Sin(c * 3f + r * 1.5f) + (isOver ? -0.0008f : 0.0008f), (r - 0.5f) * 0.24f), (p, n, r, c) =>
            {
                bool isLine = Mathf.RoundToInt(r * 16f) % 2 == 1 && r > 0.1f && r < 0.9f && c > 0.12f && c < 0.88f;
                return Color.Lerp(sheet, ink, isLine ? 0.35f + 0.5f * Flesh.Noise(p, 130f) : 0f) * (1f - 0.55f * Flesh.Step(0.42f, 0.5f, Mathf.Max(Mathf.Abs(r - 0.5f), Mathf.Abs(c - 0.5f))));
            }, isOver);
        return sculpt;
    }

    // A shroud with nobody in it, 1.7 m from the crown to where it frays out, and a mouth that is far too long. It looks along z.
    static Sculpt Ghost()
    {
        var sculpt = new Sculpt();
        Paint veil = Paint.Of("#ffffff", 0.25f, 0f, 0.5f), hole = Paint.Of("#020102", 0f);
        Color pale = Flesh.Of("#8d98a0"), deep = Flesh.Of("#1b2228");
        Vector3 At(float r, float c)
        {
            float angle = c * 2f * Mathf.PI, down = r * 1.75f;
            // Head, neck, shoulders, and then it only gets thinner.
            float wide = r < 0.16f ? 0.125f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(1f - r / 0.1f, 2f))) * (r < 0.1f ? 1f : 1f - 0.25f * Flesh.Step(0.1f, 0.16f, r)) : Mathf.Lerp(0.094f, 0.235f, Flesh.Step(0.16f, 0.3f, r)) * (1f - 0.72f * Flesh.Step(0.4f, 1f, r));
            float folds = 1f + 0.16f * Flesh.Step(0.2f, 0.5f, r) * Mathf.Sin(angle * 7f + r * 5f), ragged = 0.2f * Flesh.Step(0.75f, 1f, r) * Flesh.Noise(V(Mathf.Cos(angle) * 3f, 0f, Mathf.Sin(angle) * 3f), 1.4f);
            // Trails behind it, as if it is always on its way.
            return V(Mathf.Sin(angle) * wide * folds, 0.85f - down - ragged, Mathf.Cos(angle) * wide * folds * 0.8f - 0.3f * r * r);
        }
        sculpt.Hide(veil, 41, 57, At, (p, n, r, c) =>
        {
            float fold = 0.5f + 0.5f * Mathf.Sin(c * 14f * Mathf.PI + r * 5f);
            return Color.Lerp(pale, deep, Mathf.Clamp01(0.75f * r + 0.4f * fold * Flesh.Step(0.2f, 0.5f, r))) * (0.7f + 0.5f * Flesh.Noise(p, 24f));
        });
        // Two holes and a third one that pulls the cloth down.
        foreach (float side in Sides) Hollow(sculpt, hole, V(side * 0.043f, 0.705f, 0.083f), V(0.021f, 0.029f, 0.02f), side * -10f);
        Hollow(sculpt, hole, V(0f, 0.585f, 0.055f), V(0.024f, 0.068f, 0.022f), 0f);
        return sculpt;
    }

    static void Hollow(Sculpt sculpt, Paint hole, Vector3 at, Vector3 size, float leans) => new Volume().Ball(Vector3.zero, size).Skin(sculpt, hole, 0.012f, at, Quaternion.Euler(0f, 0f, leans));

    // Six beams of stone with glowing signs on the inside, 5 m from the middle to a wall. Corners as in RitualRoom.
    static Sculpt Ring()
    {
        var sculpt = new Sculpt();
        const float far = 5f;
        float half = far * Mathf.Tan(Mathf.PI / 6f);
        Paint stone = Paint.Of("#3a3840", 0.2f).With(Pattern.Masonry, "#111015", 0.8f), sign = Paint.Of("#d8341c", 0f, 0f, 2.2f);
        for (int wall = 0; wall < 6; wall++)
        {
            Quaternion turn = Quaternion.Euler(0f, wall * 60f, 0f);
            sculpt.Box(stone, turn * V(0f, 0f, far + 0.2f), V(half + 0.2f, 0.2f, 0.22f), 0.03f, turn, 1);
            for (int i = 0; i < 7; i++)
            {
                Vector3 middle = V((i - 3) * half * 0.27f, 0f, far - 0.03f);
                // An upright with one or two strokes that lean, never twice the same.
                sculpt.Box(sign, turn * middle, V(0.014f, 0.12f, 0.008f), 0.004f, turn, 1);
                for (int k = 0; k <= (i + wall) % 2; k++) sculpt.Box(sign, turn * (middle + V(k == 0 ? 0.05f : -0.045f, 0.05f - 0.08f * k, 0f)), V(0.012f, 0.062f, 0.008f), 0.004f, turn * Quaternion.Euler(0f, 0f, (k == 0 ? -42f : 47f) + 11f * ((i * 3 + wall) % 4)), 1);
            }
        }
        return sculpt;
    }
}
