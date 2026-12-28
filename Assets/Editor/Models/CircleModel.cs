using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;

// What stands and lies around the magic circle on the platform of the witch room: bones that reach up, each with a candle in its fingers, a ring of small stones and teeth, and the blood. The platform and its lines are of WitchCircle.
// Origin on the platform in the middle. Whoever lies in it has his head at -z.
public static class CircleModel
{
    public const string Name = "Ritual circle", Films = "Ritual circle films";
    public const float Size = 1.5f;
    // The line of the circle, where the hands stand and the candles between them.
    const float Line = 1.3f, Hands = 1.4f, Between = 1.17f, Wet = 0.005f;
    const int Points = 7;

    static readonly float[] Sides = { -1f, 1f };
    static readonly Paint Slab = Weathered("#26242a", "#0c0b0e", 0.45f), Bone = Paint.Of("#8b8067", 0.25f).With(Pattern.Stone, "#4a3f2c", 3f), Tooth = Paint.Of("#9c8f6d", 0.5f),
        Wax = Paint.Of("#786a50", 0.4f), Warm = Paint.Of("#b4642a", 0.4f, 0f, 0.7f), Wick = Paint.Of("#0a0807", 0.05f), Flame = Paint.Of("#ff7a1c", 0.4f, 0f, 3f);

    [MenuItem("Hotel/Models/Ritual circle")]
    static void Make() => Debug.Log(All());

    public static string All() => Model.Report(Build(), 60000) + "\n" + Model.Report(Wetness(), 20000);

    static Vector2 Out(float angle, float far) => H(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * far;
    static Vector3 On(float angle, float far, float high = 0f)
    {
        Vector2 at = Out(angle, far);
        return V(at.x, high, at.y);
    }

    // Whoever comes up the stair walks in at +z.
    static bool IsWay(float angle) => Mathf.Abs(Mathf.DeltaAngle(angle, 0f)) < 24f;

    static GameObject Build()
    {
        Seed(66);
        var model = new Model(Name);
        model.Joint("Top", null, Vector3.zero);
        var bones = new Sculpt();
        var wax = new Sculpt();
        int candle = 0;
        for (int i = 0; i < Points; i++)
        {
            float next = i * 360f / Points, angle = next + 180f / Points;
            Vector3 foot = On(angle, Hands, 0.022f);
            Hand(bones, foot, angle, i % 2 == 0 ? 1f : -1f);
            AddCandle(model, wax, candle++, foot, R(0.26f, 0.36f), 0.021f);
            if (!IsWay(next)) AddCandle(model, wax, candle++, On(next, Between), R(0.1f, 0.2f), R(0.024f, 0.031f));
        }
        AddLoose(bones, wax);
        model.Part("Stones", null, Vector3.zero, Stones());
        model.Part("Bones", null, Vector3.zero, bones);
        model.Part("Wax", null, Vector3.zero, wax);
        return model.Save();
    }

    // Small standing ones between the hands, no two the same.
    static Sculpt Stones()
    {
        var s = new Sculpt();
        for (int i = 0; i < 42; i++)
        {
            float angle = i * 360f / 42f + R(-1.5f, 1.5f), off = Mathf.Abs(Mathf.DeltaAngle(angle, (Mathf.Floor(angle * Points / 360f) + 0.5f) * 360f / Points));
            if (IsWay(angle) || off < 6f) continue;
            float wide = R(0.022f, 0.045f), high = R(0.03f, 0.085f);
            s.Prism(Slab.Times(R(0.7f, 1.2f)), On(angle, Size - 0.03f, -0.005f), H(wide, R(0.018f, 0.03f)), On(angle + R(-0.6f, 0.6f), Size - 0.03f + R(-0.012f, 0.012f), high), H(wide * R(0.4f, 0.75f), 0.011f), Quaternion.Euler(0f, angle + R(-14f, 14f), 0f));
        }
        return s;
    }

    // ---- Blood

    // Apart, because a film keeps every corner that it has.
    static GameObject Wetness()
    {
        var root = new GameObject(Films);
        AddFilm("Stain", root.transform, DeadFriends.Sheet("Stain", H(-1f, -1f), H(1f, 1f), 0.03f, 0.8f, Old, p => (V(p.x, 0.003f, p.y), Vector3.up)));
        AddFilm("Blood", root.transform, Runs());
        return DollMesh.Save(root);
    }

    static void AddFilm(string name, Transform root, Mesh mesh)
    {
        MeshRenderer film = DollMesh.Show(name, root, mesh);
        (film.sharedMaterial, film.shadowCastingMode) = (Gore.Blood(), ShadowCastingMode.Off);
    }

    // It goes round in the line of the circle first, and then creeps from every hand to whoever lies in the middle.
    static Mesh Runs()
    {
        var s = new Sculpt();
        Run(s, Enumerable.Range(0, 121).Select(i => Out(i * 3f, Line)).ToArray(), _ => 0.011f);
        for (int i = 0; i < Points; i++)
        {
            float angle = (i + 0.5f) * 360f / Points, seed = i * 1.9f;
            Run(s, Enumerable.Range(0, 41).Select(k => Out(angle + (5f * Mathf.Sin(k * 0.31f + seed) + 2.5f * Mathf.Sin(k * 0.83f + seed * 2f)) * Mathf.Min(1f, k / 8f), Mathf.Lerp(Hands - 0.05f, 0.3f, k / 40f))).ToArray(), k => 0.011f + 0.005f * Mathf.Sin(k * 0.7f + seed));
        }
        return s.ToMesh("Blood");
    }

    // A strip along a line, half as wide as given, that begins at the edge and is in the middle last.
    static void Run(Sculpt s, Vector2[] line, System.Func<int, float> half)
    {
        const float beyond = 0.006f;
        int first = s.Count;
        for (int i = 0; i < line.Length; i++)
        {
            Vector2 along = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, aside = H(along.y, -along.x);
            for (int k = -1; k <= 1; k++)
            {
                Vector2 at = line[i] + aside * (k * (half(i) + beyond));
                DeadFriends.Drop(s, V(at.x, Wet, at.y), Vector3.up, k == 0 ? half(i) : -beyond, 1f - line[i].magnitude / Hands, Hands);
            }
        }
        for (int i = 0; i < line.Length - 1; i++)
            for (int k = 0; k < 2; k++)
            {
                int a = first + i * 3 + k;
                // Aside is to the right of the way it goes, so seen from above this is the front.
                s.Exactly(a, a + 3, a + 4);
                s.Exactly(a, a + 4, a + 1);
            }
    }

    // Whoever lay here before: a pool that dried, and two places where heels went to and fro.
    static (float, float) Old(Vector2 p)
    {
        Vector2 at = p - H(0.03f, -0.22f);
        float inside = 0.42f * DeadFriends.Lobes(Mathf.Atan2(at.y, at.x), 4.1f) - at.magnitude;
        foreach (float side in Sides)
        {
            float off = Mathf.Abs(p.x - side * 0.17f - 0.03f * Mathf.Sin(p.y * 14f));
            inside = Mathf.Max(inside, Mathf.Min(0.035f + 0.012f * Mathf.Sin(p.y * 31f + side) - off, 0.28f - Mathf.Abs(p.y - 0.6f)));
        }
        return (inside, 0f);
    }

    // ---- What reaches up

    // Two bones of an arm out of the platform, and five fingers around a candle. Angle is the way it stands from the middle.
    static void Hand(Sculpt s, Vector3 candle, float angle, float side)
    {
        Quaternion turn = Quaternion.Euler(0f, angle, 0f);
        Vector3 At(float aside, float high, float away) => candle + turn * V(aside * side, high, away);
        Paint bone = Bone.Times(R(0.75f, 1.1f));
        foreach (float x in Sides) RitualThings.Knuckle(s, bone, At(x * 0.022f, -0.12f, 0.17f), At(x * 0.014f, 0f, 0.075f), 0.0085f);
        for (int i = 0; i < 5; i++) s.Box(bone, At(-0.02f + 0.01f * i, 0.006f + 0.004f * (i % 2), 0.068f + 0.005f * (i % 3)), V(0.0065f, 0.006f, 0.007f), 0.004f, turn);
        // The thumb comes from the other side.
        foreach ((float way, float longer) in new[] { (-62f, 0.86f), (-24f, 1f), (12f, 1.06f), (47f, 0.95f), (128f, 0.72f) })
        {
            Vector3 Around(float far, float high, float twist) => candle + Quaternion.Euler(0f, angle + (way + twist) * side, 0f) * V(0f, high * longer, far);
            Vector3 wrist = At(way * 0.0003f, 0.004f, 0.066f), palm = Around(0.056f, 0.022f, 0f), first = Around(0.06f, 0.072f, 6f), second = Around(0.046f, 0.108f, 14f), tip = Around(0.028f, 0.129f, 24f);
            RitualThings.Knuckle(s, bone, wrist, palm, 0.0055f);
            RitualThings.Knuckle(s, bone, palm, first, 0.005f);
            RitualThings.Knuckle(s, bone, first, second, 0.0045f);
            RitualThings.Knuckle(s, bone, second, tip, 0.0038f);
        }
    }

    // Teeth just outside the line, pieces of fingers that nobody put back, and stumps of the times before.
    static void AddLoose(Sculpt bones, Sculpt wax)
    {
        for (int i = 0; i < 64; i++)
        {
            Vector3 lies = On(i * 360f / 64f + R(-1.5f, 1.5f), Line + 0.035f + R(-0.008f, 0.008f), 0.004f), way = Quaternion.Euler(0f, R(0f, 360f), 0f) * V(0f, 0.15f, 1f);
            bones.Lathe(Tooth.Times(R(0.6f, 1.05f)), lies, way, 6, H(0f, -0.004f), H(0.0042f, -0.002f), H(0.0045f, 0.002f), H(0.003f, 0.006f), H(0f, R(0.012f, 0.017f)));
        }
        for (int i = 0; i < 15; i++)
        {
            float thick = R(0.004f, 0.006f);
            Vector3 lies = On(R(0f, 360f), R(1.05f, 1.24f), thick * 1.7f);
            RitualThings.Knuckle(bones, Bone.Times(R(0.6f, 1f)), lies, lies + Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * R(0.025f, 0.055f), thick);
        }
        for (int i = 0; i < 16; i++)
        {
            Vector3 foot = On(R(30f, 330f), R(1.36f, 1.42f));
            float thick = R(0.014f, 0.026f), high = R(0.012f, 0.045f);
            Pool(wax, foot, thick * 2f);
            wax.Lathe(Wax.Times(R(0.5f, 0.9f)), foot, V(R(-0.15f, 0.15f), 1f, R(-0.15f, 0.15f)), 9, H(thick * 1.3f, 0f), H(thick, high * 0.5f), H(thick * 0.95f, high), H(thick * 0.4f, high * 0.8f), H(0f, high * 0.75f));
            Lean.Cord(wax, Wick, 0.0016f, 3, foot + Vector3.up * high * 0.75f, foot + V(0.002f, high + 0.006f, 0.001f));
        }
    }

    // ---- Candles

    static void Pool(Sculpt s, Vector3 foot, float wide)
    {
        for (int i = 0; i < 3; i++) s.Lathe(Wax.Times(R(0.7f, 1f)), foot + V(R(-0.4f, 0.4f), 0f, R(-0.4f, 0.4f)) * wide, Vector3.up, 11, H(wide * R(0.7f, 1f), 0f), H(wide * 0.6f, 0.005f), H(0f, 0.007f));
    }

    // In two halves with a joint between them, because it can bend. RitualCircle does that, and lets the flame go out.
    static void AddCandle(Model model, Sculpt wax, int number, Vector3 foot, float high, float thick)
    {
        Pool(wax, foot, thick * 1.7f);
        float half = high * 0.5f;
        var lower = new Sculpt();
        var upper = new Sculpt();
        lower.Lathe(Wax, Vector3.zero, Vector3.up, 12, H(thick * 1.5f, 0f), H(thick * 1.12f, 0.014f), H(thick * 1.03f, half * 0.6f), H(thick, half), H(thick * 0.7f, half + thick * 0.4f), H(0f, half + thick * 0.5f));
        upper.Lathe(Wax, Vector3.zero, Vector3.up, 12, H(0f, -thick * 0.5f), H(thick * 0.7f, -thick * 0.4f), H(thick, 0f), H(thick * 0.98f, half * 0.55f));
        upper.Lathe(Warm, Vector3.zero, Vector3.up, 12, H(thick * 0.98f, half * 0.55f), H(thick * 0.92f, half), H(thick * 0.6f, half - 0.006f), H(0f, half - 0.009f));
        Lean.Cord(upper, Wick, 0.0018f, 4, V(0f, half - 0.01f, 0f), V(0.001f, half + 0.012f, 0f));
        // What ran down it.
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 1.05f + R(-0.3f, 0.3f), from = half * R(0.7f, 1f), to = Mathf.Max(0f, half * R(-0.1f, 0.5f));
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * thick;
            Lean.Cord(upper, Wax.Times(R(0.85f, 1.1f)), new[] { way * 0.94f + Vector3.up * from, way * 1.02f + Vector3.up * Mathf.Lerp(from, to, 0.5f), way * 1.04f + Vector3.up * to }, t => Mathf.Lerp(0.0025f, 0.0052f, t), 5);
        }
        Transform joint = model.Part($"Candle {number}", null, foot, lower), bend = model.Part($"Bend {number}", joint, V(0f, half, 0f), upper);
        var fire = new Sculpt();
        fire.Lathe(Flame, Vector3.zero, Vector3.up, 7, H(0f, 0.002f), H(0.0105f, 0.018f), H(0.0125f, 0.03f), H(0.008f, 0.058f), H(0f, 0.095f));
        model.Part($"Flame {number}", bend, V(0f, half + 0.006f, 0f), fire).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }
}
