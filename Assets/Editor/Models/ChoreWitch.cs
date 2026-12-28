using System;
using System.Linq;
using UnityEngine;
using static DrugParts;
using static Stonework;

// For the two tasks of the witch room: a doll of every friend on a stool, with a needle and thread, and a table with letters and a glass.
public static class ChoreWitch
{
    public const string Stool = "Chore doll stool", Needle = "Chore doll needle", Thread = "Chore doll thread", Board = "Chore spirit table", Tumbler = "Chore spirit glass", Glow = "Chore spirit glow";
    public static string Doll(int body) => $"Chore doll {body}";

    // The top of the stool with its cushion, the middle of a doll that lies on it, and the top of the board.
    public const float StoolHigh = 0.82f, DollHigh = StoolHigh + 0.045f, BoardHigh = 0.8f;

    static readonly Paint Timber = Paint.Of("#2c1d14", 0.2f).With(Pattern.Wood, "#120a06", 1f), Plank = Paint.Of("#8a6b44", 0.3f).With(Pattern.Wood, "#57401f", 1.4f), Velvet = Paint.Of("#3a1218", 0.06f).With(Pattern.Cloth, "#1b070b", 1f), Steel = Paint.Of("#a9a59c", 0.75f, 0.8f), Red = Paint.Of("#6e1010", 0.1f), Wound = Paint.Of("#120405", 0.05f), Stuffing = Paint.Of("#a89a78", 0.03f), Button = Paint.Of("#0c0a09", 0.6f), Yarn = Paint.Of("#1a0f0c", 0.05f), Lit = Paint.Of("#8fffd8", 0f, 0f, 2.2f);

    public static GameObject[] All() => Enumerable.Range(0, Crew.Most).Select(DollModel).Concat(new[] { StoolModel(), NeedleModel(), ThreadModel(), BoardModel(), TumblerModel(), GlowModel() }).ToArray();

    // The middle of its belly is the origin, its head at +y, and it looks along z. All bellies are the same, for the needle.
    static GameObject DollModel(int body)
    {
        Person who = TripBodies.Of((Speaker)body);
        Paint Sewn(Paint of) => of.With(Pattern.Cloth, "#" + ColorUtility.ToHtmlStringRGB(of.Color * 0.55f), 1.6f);
        Paint skin = Sewn(who.Skin), shirt = Sewn(who.Shirt), pants = Sewn(who.Pants), hair = Sewn(who.Hair);
        float thick = 0.022f * Mathf.Lerp(1f, who.Arms, 0.6f), leg = 0.13f * who.Tall, wide = 0.05f * Mathf.Lerp(1f, who.Legs, 0.4f);
        var model = new Model(Doll(body));
        var s = new Sculpt();
        Egg(s, shirt, Vector3.zero, V(DollChore.HalfWide, DollChore.HalfHigh, DollChore.Deep), null, 7, 12);
        foreach (float side in Sides)
        {
            Lean.Cord(s, shirt, new[] { V(side * 0.055f, 0.062f, 0f), V(side * 0.105f, 0.03f, 0.004f), V(side * 0.135f, -0.012f, 0.006f) }, t => thick * Mathf.Lerp(1f, 0.85f, t), 6);
            Egg(s, skin, V(side * 0.142f, -0.026f, 0.006f), Vector3.one * (thick * 1.05f), null, 4, 6);
            Lean.Cord(s, pants, new[] { V(side * 0.036f, -0.075f, 0f), V(side * wide, -0.09f - leg * 0.5f, 0.004f), V(side * wide * 1.15f, -0.09f - leg, 0.002f) }, t => 0.03f * Mathf.Lerp(1f, 0.8f, t) * Mathf.Lerp(1f, who.Legs, 0.4f), 6);
            Egg(s, Sewn(who.Shoes), V(side * wide * 1.15f, -0.1f - leg, 0.014f), V(0.026f, 0.02f, 0.034f), null, 4, 6);
        }
        // The wound, what comes out of it, and the line to follow.
        Vector3 On(Vector2 at, float over) => V(-at.x, at.y, DollChore.High(at) + over);
        Lean.Stroke(s, Wound, On(H(0f, 0.058f), 0.0006f), On(H(0f, 0f), 0.0006f), Vector3.forward, 0.011f);
        Lean.Stroke(s, Wound, On(H(0f, 0f), 0.0006f), On(H(0f, -0.058f), 0.0006f), Vector3.forward, 0.011f);
        foreach (float y in new[] { 0.036f, 0.004f, -0.03f }) Egg(s, Stuffing, On(H(0f, y), -0.0005f), V(0.0045f, 0.009f, 0.003f), null, 3, 5);
        for (int i = 0; i < DollChore.Stitches; i++)
        {
            Vector2 a = DollChore.Hole(i), b = DollChore.Hole(i + 1), middle = (a + b) / 2f;
            Lean.Stroke(s, Paint.Of("#c8bfa4", 0.02f), On(a, 0.0012f), On(middle, 0.0012f), Vector3.forward, 0.0016f);
            Lean.Stroke(s, Paint.Of("#c8bfa4", 0.02f), On(middle, 0.0012f), On(b, 0.0012f), Vector3.forward, 0.0016f);
        }
        for (int i = 0; i <= DollChore.Stitches; i++) s.Lathe(Wound, On(DollChore.Hole(i), 0.0014f), Vector3.forward, 6, H(0.003f, 0f), H(0f, 0.0004f));
        model.Part("Doll", null, Vector3.zero, s);

        s = new Sculpt();
        float big = 0.062f * who.Head;
        Vector3 skull = V(0f, big * 0.9f, 0f);
        Egg(s, skin, skull, V(big * 0.92f, big, big * 0.8f), null, 7, 10);
        // Wool: over the top and the back, not over the face.
        Egg(s, hair, skull + V(0f, big * 0.16f, -big * 0.14f), V(big * 0.98f, big * 0.95f, big * 0.8f), null, 5, 10);
        foreach (float side in Sides)
        {
            Vector3 eye = skull + V(side * big * 0.36f, big * 0.02f, big * 0.74f);
            s.Lathe(Button, eye, V(side * 0.3f, 0f, 1f), 7, H(big * 0.15f, 0f), H(big * 0.13f, 0.003f), H(0f, 0.0025f));
        }
        for (int i = 0; i < 4; i++)
        {
            float a = i / 4f - 0.5f, b = (i + 1f) / 4f - 0.5f;
            Vector3 Mouth(float t) => skull + V(t * big * 0.85f, big * (-0.42f + 0.35f * who.Smile * t * t), big * 0.8f * Mathf.Sqrt(1f - 0.72f * t * t - 0.18f) + 0.0015f);
            Lean.Stroke(s, Yarn, Mouth(a), Mouth(b), Vector3.forward, 0.0028f);
        }
        model.Part("Head", null, V(0f, DollChore.HalfHigh * 0.93f, 0f), s);
        return model.Save();
    }

    static GameObject StoolModel()
    {
        Seed(1301);
        var model = new Model(Stool);
        var s = new Sculpt();
        s.Lathe(Timber, Vector3.up * (StoolHigh - 0.07f), Vector3.up, 16, H(0f, 0f), H(0.23f, 0f), H(0.24f, 0.015f), H(0.23f, 0.035f), H(0f, 0.035f));
        s.Lathe(Velvet, Vector3.up * (StoolHigh - 0.04f), Vector3.up, 16, H(0.2f, 0f), H(0.225f, 0.02f), H(0.18f, 0.038f), H(0f, 0.04f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward;
            s.Prism(Timber, way * 0.2f, H(0.017f, 0.017f), way * 0.13f + Vector3.up * (StoolHigh - 0.06f), H(0.023f, 0.023f));
        }
        model.Part("Stool", null, Vector3.zero, s);
        return model.Save();
    }

    // The point is the origin, the eye at 6.8 cm.
    static GameObject NeedleModel()
    {
        var model = new Model(Needle);
        var s = new Sculpt();
        s.Lathe(Steel, Vector3.zero, Vector3.up, 5, H(0f, 0f), H(0.0014f, 0.016f), H(0.0018f, 0.062f), H(0f, 0.074f));
        s.Box(Yarn, V(0f, 0.068f, 0f), V(0.0005f, 0.003f, 0.0022f), 0f);
        model.Part("Needle", null, Vector3.zero, s);
        return model.Save();
    }

    // One metre along z; DollChore makes it as long as it has to be.
    static GameObject ThreadModel()
    {
        var model = new Model(Thread);
        var s = new Sculpt();
        s.Lathe(Red, Vector3.zero, Vector3.forward, 4, H(0.0014f, 0f), H(0.0014f, 1f));
        model.Part("Thread", null, Vector3.zero, s);
        return model.Save();
    }

    // The letters are ink of SpiritBoard.
    static GameObject BoardModel()
    {
        Seed(1311);
        var model = new Model(Board);
        var s = new Sculpt();
        Joinery.Board(s, Plank, -0.47f, 0.47f, BoardHigh - 0.02f, BoardHigh, -0.28f, 0.28f);
        Joinery.Board(s, Timber, -0.5f, 0.5f, BoardHigh - 0.06f, BoardHigh - 0.02f, -0.31f, 0.31f);
        foreach (float x in Sides) foreach (float z in Sides) s.Prism(Timber, V(x * 0.44f, 0f, z * 0.25f), H(0.02f, 0.02f), V(x * 0.44f, BoardHigh - 0.06f, z * 0.25f), H(0.028f, 0.028f));
        // A line around it: beyond that the glass falls.
        Vector3[] corners = { V(-0.45f, BoardHigh, -0.26f), V(0.45f, BoardHigh, -0.26f), V(0.45f, BoardHigh, 0.26f), V(-0.45f, BoardHigh, 0.26f) };
        for (int i = 0; i < 4; i++) Lean.Stroke(s, Wound, corners[i] + Vector3.up * 0.0008f, corners[(i + 1) % 4] + Vector3.up * 0.0008f, Vector3.up, 0.004f);
        // Two candle ends at the far side.
        foreach (float x in Sides) s.Lathe(Paint.Of("#8a7c60", 0.4f), V(x * 0.4f, BoardHigh, -0.235f), Vector3.up, 8, H(0.024f, 0f), H(0.017f, 0.012f), H(0.016f, 0.055f), H(0f, 0.058f));
        model.Part("Table", null, Vector3.zero, s);
        return model.Save();
    }

    // Upside down: its mouth is on the board.
    static GameObject TumblerModel()
    {
        var model = new Model(Tumbler);
        var s = new Sculpt();
        s.Lathe(Paint.Of("#c8d6d0", 0.95f), Vector3.zero, Vector3.up, 12, H(0.036f, 0f), H(0.034f, 0.05f), H(0.028f, 0.084f), H(0f, 0.086f));
        s.Lathe(Paint.Of("#c8d6d0", 0.95f), Vector3.zero, Vector3.up, 12, H(0.032f, 0f), H(0.036f, 0f));
        model.Part("Glass", null, Vector3.zero, s).GetComponent<MeshRenderer>().sharedMaterial = LootRare.Clear("Spirit glass", new Color(0.62f, 0.8f, 0.74f, 0.2f), 0.95f, 0);
        return model.Save();
    }

    // Lies under a letter, as a ring of light.
    static GameObject GlowModel()
    {
        var model = new Model(Glow);
        var s = new Sculpt();
        s.Lathe(Lit, Vector3.zero, Vector3.up, 14, H(0.034f, 0f), H(0.028f, 0.0003f));
        model.Part("Glow", null, Vector3.zero, s);
        return model.Save();
    }
}
