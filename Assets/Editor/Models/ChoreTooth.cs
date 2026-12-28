using UnityEngine;
using static DrugParts;
using static Stonework;

// For the vampire with a rotten tooth: his bed, the tooth, the pliers and the cork. His head is the one of VampireModel.
public static class ChoreTooth
{
    public const string Bed = "Chore patient bed", Tooth = "Chore rotten tooth", Pliers = "Chore pliers", Cork = "Chore mouth cork";
    // On his chest in the coffin, where the tools lie.
    public const float ChestHigh = 0.8f;

    static readonly Paint Sheet = Paint.Of("#8f8876", 0.03f).With(Pattern.Cloth, "#4d4738", 1f), Rotten = Paint.Of("#4a3414", 0.4f), Hole = Paint.Of("#080403", 0.05f), Root = Paint.Of("#8b7a4c", 0.35f), Steel = Paint.Of("#5c5a57", 0.5f, 0.65f).With(Pattern.Metal, "#33291f", 3f), Bark = Paint.Of("#a47a4a", 0.05f).With(Pattern.Leather, "#5e4226", 9f);

    public static GameObject[] All() => new[] { BedModel(), ToothModel(), PliersModel(), CorkModel() };

    // In ChoreCoffins.LyingBox: a pillow, and a sheet over his body up to his neck. The feet are at +z.
    static GameObject BedModel()
    {
        Seed(1241);
        var model = new Model(Bed);
        var s = new Sculpt();
        Egg(s, Sheet.Times(0.8f), V(0f, 0.7f, -0.72f), V(0.21f, 0.08f, 0.15f), null, 4, 10);
        HallFurniture.Soft(s, Sheet, 11, 9, (r, c) =>
        {
            float z = Mathf.Lerp(-0.5f, 0.94f, r), x = Mathf.Lerp(-1f, 1f, c), half = z < -0.45f ? 0.24f : Mathf.Lerp(0.34f, 0.26f, Mathf.InverseLerp(-0.45f, 0.94f, z));
            float chest = Mathf.Exp(-(z + 0.18f) * (z + 0.18f) / 0.1f), feet = Mathf.Exp(-(z - 0.84f) * (z - 0.84f) / 0.006f);
            return V(x * half, 0.62f + (0.07f + 0.1f * chest + 0.09f * feet) * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x)) + 0.006f * Mathf.Sin(z * 19f + x * 6f) * (1f - Mathf.Abs(x)), z);
        }, (r, c) => Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(c * Mathf.PI)));
        model.Part("Bed", null, Vector3.zero, s);
        return model.Save();
    }

    // Its origin is where it comes out of the gum: a crown with a hole in it, and two roots that are only seen when it is out.
    static GameObject ToothModel()
    {
        var model = new Model(Tooth);
        var s = new Sculpt();
        s.Lathe(Rotten, Vector3.zero, Vector3.up, 7, H(0.0052f, -0.002f), H(0.0066f, 0.007f), H(0.0058f, 0.013f), H(0.0032f, 0.0125f));
        s.Lathe(Hole, Vector3.zero, Vector3.up, 7, H(0.0032f, 0.0125f), H(0f, 0.008f));
        foreach (float side in Sides) s.Lathe(Root, V(side * 0.0026f, -0.001f, 0f), V(side * 0.14f, -1f, 0f), 5, H(0.0029f, 0f), H(0.0021f, 0.011f), H(0f, 0.018f));
        model.Part("Tooth", null, Vector3.zero, s);
        return model.Save();
    }

    // Its beak is at the origin, the handles go up along y.
    static GameObject PliersModel()
    {
        var model = new Model(Pliers);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            Lean.Cord(s, Steel, new[] { V(side * 0.0065f, -0.004f, 0f), V(side * 0.0095f, 0.012f, 0f), V(side * 0.009f, 0.04f, 0f), V(-side * 0.006f, 0.062f, side * 0.003f), V(-side * 0.02f, 0.1f, 0f), V(-side * 0.022f, 0.17f, 0f), V(-side * 0.012f, 0.225f, 0f) }, t => Mathf.Lerp(0.0042f, 0.0062f, Mathf.Sin(t * Mathf.PI)), 6);
            s.Lathe(Steel, V(0f, 0.052f, 0f), V(0f, 0f, side), 7, H(0.008f, 0.004f), H(0.007f, 0.0095f), H(0f, 0.0105f));
        }
        model.Part("Pliers", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject CorkModel()
    {
        var model = new Model(Cork);
        var s = new Sculpt();
        s.Lathe(Bark, V(0f, -0.019f, 0f), Vector3.up, 10, H(0f, 0f), H(0.0115f, 0f), H(0.0135f, 0.038f), H(0f, 0.038f));
        model.Part("Cork", null, Vector3.zero, s);
        return model.Save();
    }
}
