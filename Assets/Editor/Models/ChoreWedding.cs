using System.Linq;
using UnityEngine;
using static Stonework;

// For the two tasks of the wedding hall: a knife, what comes out of the cake and what looks out of it, and the bride with her torn veil.
public static class ChoreWedding
{
    public const string Knife = "Chore cake knife", Pool = "Chore cake pool", Runs = "Chore cake runs", Eye = "Chore cake eye", Bride = "Chore wax bride", Needle = "Chore veil needle";
    // Of the bride.
    public const string Head = "Head", Arm = "Arm", Tear = "Tear", Gap = "Gap ", Stitch = "Stitch ";

    static readonly Paint Steel = Paint.Of("#6d7076", 0.7f, 0.8f).With(Pattern.Metal, "#33363c", 1f), Horn = Paint.Of("#2a1c12", 0.4f), Blood = Paint.Of("#3a0406", 0.9f), White = Paint.Of("#857a67", 0.95f), Iris = Paint.Of("#3f4a2c", 0.9f), Black = Paint.Of("#040303", 0.95f),
        Silk = Paint.Of("#5c5345", 0.2f).With(Pattern.Cloth, "#352f26", 1f), Tulle = Paint.Of("#6a6050", 0.05f).With(Pattern.Weave, "#443c31", 7f), Rose = Paint.Of("#4d1417", 0.08f), Stem = Paint.Of("#25281a", 0.05f), Thread = Paint.Of("#5a1014", 0.2f), Wood = Paint.Of("#3a2619", 0.2f);

    public static GameObject[] All() => new[] { KnifeModel(), PoolModel(), RunsModel(), EyeModel(), BrideModel(), NeedleModel() };

    // ---- The cake

    // Origin on the edge, in the middle of the blade, which points along +z.
    static GameObject KnifeModel()
    {
        var model = new Model(Knife);
        var s = new Sculpt();
        Vector2[] shape = { H(-0.15f, 0f), H(0.12f, 0f), H(0.17f, 0.022f), H(0.15f, 0.038f), H(-0.15f, 0.038f) };
        foreach (float side in Sides) Flat(s, Steel, V(side, 0f, 0f), shape.Select(p => V(side * 0.0016f, p.y, p.x)).ToArray());
        Joinery.Board(s, Steel.Times(0.7f), -0.01f, 0.01f, 0.004f, 0.036f, -0.165f, -0.15f);
        Lean.Cord(s, Horn, new[] { V(0f, 0.02f, -0.162f), V(0f, 0.018f, -0.18f), V(0f, 0.014f, -0.25f), V(0f, 0.006f, -0.29f) }, t => 0.012f + 0.004f * Mathf.Sin(t * 5f + 0.4f), 8);
        model.Part("Knife", null, Vector3.zero, s);
        return model.Save();
    }

    // Lies on the table before the slices; grows from its middle.
    static GameObject PoolModel()
    {
        var model = new Model(Pool);
        var s = new Sculpt();
        Flat(s, Blood, Vector3.up, Enumerable.Range(0, 36).Select(i => i * 10f).Select(a => WeddingThings.Round(a, 1f + 0.12f * Mathf.Sin(a * 0.087f) + 0.09f * Mathf.Sin(a * 0.157f + 2f), 0f)).Select(p => V(p.x * 0.24f, 0f, p.z * 0.07f)).ToArray());
        model.Part("Pool", null, Vector3.zero, s);
        return model.Save();
    }

    // From the edge of the table down along the cloth. Origin on that edge, so that it grows by its height.
    static GameObject RunsModel()
    {
        var model = new Model(Runs);
        var s = new Sculpt();
        foreach ((float turn, float ends, float half) in new[] { (-17f, 0.42f, 0.9f), (-6f, 0.78f, 1.5f), (3f, 0.55f, 1f), (13f, 0.9f, 1.3f), (21f, 0.3f, 0.8f) })
        {
            Vector3 On(float aside, float down) => WeddingThings.OnCloth(turn + aside, down, 0.006f) + Vector3.down * WeddingThings.TableHigh;
// Thin on its way, and thick where the last drop stopped.
            float Half(float r) => half * (r < 0.86f ? Mathf.Lerp(1.3f, 0.45f, Mathf.Sqrt(r / 0.86f)) : 0.85f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((r - 0.93f) / 0.075f, 2f))) + 0.05f);
            float Sway(float r) => 0.9f * Mathf.Sin(r * 7f + turn) * r;
            HallFurniture.Soft(s, Blood, 15, 3, (r, c) => On(Sway(r) + Half(Mathf.Clamp01(r)) * (2f * c - 1f), r * ends) + WeddingThings.Round(turn, 0.004f * (1f - Mathf.Abs(1f - 2f * c)), 0f), (r, c) => 1f);
        }
        model.Part("Runs", null, Vector3.zero, s);
        return model.Save();
    }

    // Looks along +z.
    static GameObject EyeModel()
    {
        var model = new Model(Eye);
        var s = new Sculpt();
        const float size = 0.042f;
        s.Lathe(White, Vector3.zero, Vector3.forward, 18, H(size, 0f), H(size * 0.82f, size * 0.57f), H(size * 0.42f, size * 0.9f), H(size * 0.4f, size * 0.905f));
        s.Lathe(Iris, Vector3.zero, Vector3.forward, 18, H(size * 0.42f, size * 0.9f), H(size * 0.18f, size));
        s.Lathe(Black, Vector3.zero, Vector3.forward, 12, H(size * 0.2f, size * 0.99f), H(0f, size * 1.01f));
        // Red comes in from the sides.
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.12f, 0.012f, 0.01f), 0.75f * Mathf.Clamp01(1.2f - 1.5f * at.z / size)));
        model.Part("Eye", null, Vector3.zero, s);
        return model.Save();
    }

    // ---- The bride

    // Where the cloth of her veil is, straight behind her: down from the shoulders, and then it drags.
    static readonly (float high, float back, float half)[] Fall = { (1.37f, 0.1f, 0.15f), (0.86f, 0.2f, 0.27f), (0.4f, 0.32f, 0.38f), (0.012f, 0.5f, 0.5f) };
    public static readonly Vector3 TearAt = V(0f, 1.1f, -0.159f);
    const float TearLeans = 11.1f;

    // Origin on the floor, looks along +z. Her head and one arm turn by themselves; the tear has its own origin, seen from behind her: x to the right, y up, -z out of the cloth.
    static GameObject BrideModel()
    {
        var model = new Model(Bride);
        var s = new Sculpt();
        WeddingWax.Standing(s, Silk);
        for (int i = 0; i < 6; i++)
        {
            Vector3 to = V(-0.02f + 0.075f * Mathf.Sin(i * 1.9f), 1.11f - 0.03f * i, 0.24f + 0.045f * Mathf.Cos(i * 1.9f));
            Lean.Cord(s, Stem, new[] { V(0f, 0.9f, 0.2f), V(0f, 1f, 0.2f), to }, _ => 0.003f, 5);
            WeddingThings.Bloom(s, Rose.Times(0.7f + 0.1f * i), to, (to - V(0f, 0.98f, 0.13f)).normalized, 0.038f);
        }
        model.Part("Dress", null, Vector3.zero, s);

        // Her other arm holds flowers that died with the rest.
        s = new Sculpt();
        var held = new Volume().Limb(V(-0.158f, 1.325f, -0.005f), V(-0.225f, 1.07f, 0.03f), 0.038f, 0.029f).Limb(V(-0.225f, 1.07f, 0.03f), V(-0.07f, 0.99f, 0.165f), 0.029f, 0.0215f, 0.012f);
        WeddingWax.Hand(held, -1f, V(-0.07f, 0.99f, 0.165f), V(0.85f, -0.05f, 0.45f), V(-0.2f, 1f, 0.3f), 38f, 0.03f);
        WeddingWax.Hands(s, held);
        model.Part("Left arm", null, Vector3.zero, s);

        s = new Sculpt();
        const int columns = 41;
        Vector3 Cloth(float r, float c)
        {
            float step = Mathf.Clamp01(r) * (Fall.Length - 1), across = c * 2f - 1f;
            int i = Mathf.Min((int)step, Fall.Length - 2);
            float high = Mathf.Lerp(Fall[i].high, Fall[i + 1].high, step - i), back = Mathf.Lerp(Fall[i].back, Fall[i + 1].back, step - i), half = Mathf.Lerp(Fall[i].half, Fall[i + 1].half, step - i);
            // Around her sides, and flat where somebody sews.
            return V(across * half, high, -back * Mathf.Sqrt(Mathf.Max(0.02f, 1f - 0.75f * across * across)) - 0.045f * Mathf.Clamp01(r * 1.6f - 0.5f) * Mathf.Sin(across * 21f + 2f * Mathf.Sin(across * 5f + r * 3f)) - 0.012f * Flesh.Step(0.35f, 0.7f, Mathf.Abs(across)) * Mathf.Sin(across * 44f));
        }
        float Light(float r, float c) => Mathf.Lerp(0.95f, 0.6f, r * r) * (1f - 0.25f * Mathf.Clamp01(r * 1.6f - 0.5f) * Mathf.Sin((c * 2f - 1f) * 21f + 2f * Mathf.Sin((c * 2f - 1f) * 5f + r * 3f)));
        HallFurniture.Soft(s, Tulle, 14, columns, (r, c) => Cloth(r, c), Light);
        HallFurniture.Soft(s, Tulle, 14, columns, (r, c) => Cloth(r, 1f - c), (r, c) => 0.7f * Light(r, 1f - c));
        s.Shade(0, (at, way, color) => Color.Lerp(color * Mathf.Lerp(0.6f, 1.15f, Flesh.Noise(at, 8f)), Flesh.Of("#1d0907"), 0.9f * Flesh.Step(0.5f, 0.05f, at.y + 0.4f * Flesh.Noise(at, 7f))));
        model.Part("Veil", null, Vector3.zero, s);

        Transform tear = model.Joint(Tear, null, TearAt, Quaternion.Euler(TearLeans, 0f, 0f));
        for (int i = 0; i < SewVeil.Stitches; i++)
        {
            float high = SewVeil.HighOf(i), up = high + SewVeil.Apart / 2f, down = high - SewVeil.Apart / 2f, way = i % 2 == 0 ? 1f : -1f, half = SewVeil.HalfOf(i);
            s = new Sculpt();
            Flat(s, Black, Vector3.back, V(-SewVeil.HalfOf(i - 0.5f), up, -0.004f), V(SewVeil.HalfOf(i - 0.5f), up, -0.004f), V(SewVeil.HalfOf(i + 0.5f), down, -0.004f), V(-SewVeil.HalfOf(i + 0.5f), down, -0.004f));
            model.Part(Gap + i, tear, Vector3.zero, s);
            s = new Sculpt();
            Lean.Stroke(s, Thread, V(-way * 0.016f, up, -0.006f), V(way * 0.016f, down, -0.006f), Vector3.back, 0.0022f);
            model.Part(Stitch + i, tear, Vector3.zero, s);
        }

        s = new Sculpt();
        WeddingWax.Head(s, WeddingWax.Look.Bride);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Lerp(-115f, 115f, i / 8f);
            WeddingThings.Bloom(s, Rose.Times(0.6f + 0.06f * i), WeddingThings.Round(a, 0.08f, 0.232f) + V(0f, 0f, -0.012f), WeddingThings.Round(a, 1f, 0.7f), 0.026f);
        }
        model.Part(Head, null, V(0f, 1.42f, 0f), s);

        // Hangs down beside her. Swung back it holds out a reel of thread.
        s = new Sculpt();
        var arm = new Volume().Limb(Vector3.zero, V(0.05f, -0.26f, -0.01f), 0.038f, 0.029f).Limb(V(0.05f, -0.26f, -0.01f), V(0.015f, -0.5f, 0.05f), 0.029f, 0.0215f, 0.012f);
        WeddingWax.Hand(arm, 1f, V(0.015f, -0.5f, 0.05f), V(-0.15f, -1f, 0.2f), V(0f, 0.2f, 1f), 26f, 0.05f);
        WeddingWax.Hands(s, arm);
        s.Lathe(Thread, V(-0.03f, -0.575f, 0.05f), Vector3.forward, 16, H(0.018f, 0f), H(0.018f, 0.045f), H(0f, 0.045f));
        model.Part(Arm, null, V(0.16f, 1.31f, 0f), s);
        return model.Save();
    }

    // Origin at its eye, points along +z.
    static GameObject NeedleModel()
    {
        var model = new Model(Needle);
        var s = new Sculpt();
        Lean.Cord(s, Steel, new[] { V(0f, 0f, -0.004f), V(0f, 0f, 0.05f), V(0f, 0f, 0.075f) }, t => 0.0024f * (1f - t * 0.9f), 4);
        Lean.Stroke(s, Thread, Vector3.zero, V(0.02f, -0.07f, -0.03f), Vector3.back, 0.002f);
        model.Part("Needle", null, Vector3.zero, s);
        return model.Save();
    }
}
