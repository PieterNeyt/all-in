using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What the players leave behind in the bedroom, night after night. Every step is one mesh with all that came before it, so only one is ever drawn.
// Everything stands where nobody walks, lies flat or hangs above their heads.
public static partial class Bedroom
{
    static readonly Paint Frayed = Paint.Of("#a0906c", 0.02f), Tinned = Paint.Of("#8b8a86", 0.5f, 0.6f).With(Pattern.Metal, "#5d5b57", 2f), Rusty = Paint.Of("#6b4a35", 0.25f, 0.3f).With(Pattern.Metal, "#3a261b", 2f), Beans = Paint.Of("#a8452c", 0.3f), Fish = Paint.Of("#3c6a86", 0.3f), Peas = Paint.Of("#5f7a3a", 0.3f),
        Page = Paint.Of("#cbbd98", 0.05f), Aged = Paint.Of("#a99768", 0.05f), Pencil = Paint.Of("#1b1a20", 0.1f), Crayon = Paint.Of("#8c1a16", 0.15f), Chalk = Paint.Of("#c9c4b6", 0.02f), Denim = Paint.Of("#2f4560", 0.08f).With(Pattern.Cloth, "#1b2a3d", 1f), Mustard = Paint.Of("#a27a2c", 0.08f).With(Pattern.Cloth, "#6d4f1b", 1f), Enamel = Paint.Of("#c8c3b4", 0.55f), Boot = Paint.Of("#2b2019", 0.35f).With(Pattern.Leather, "#130d0a", 1f);

    static readonly Pen Sharp = new Pen { Lean = 0.1f, Shake = 0.25f, Wide = 1.2f }, Blunt = new Pen { Lean = -0.05f, Shake = 0.35f, Wide = 1.5f };

    public const string HomeStep = "Home step", HomeChange = "Home change", HomeCorner = "Home corner", HomeSketch = "Home sketch", HomeRope = "Home rope", HomeHandle = "Home handle", HomeKnocked = "Home knocked", HomeHat = "Home hat";
    // In the bedroom: the first row of strokes, seen from inside the room.
    public static readonly Vector3 TallyPlace = new Vector3(3.4f, 1.98f, 0.05f - HalfZ);

    public static GameObject[] HomeThings()
    {
        var made = new List<GameObject>();
        void Make(string name, Action<Sculpt> add) => made.Add(Merged(name, add));
        for (int i = 1; i <= LodgeRules.Steps; i++) { int step = i; Make($"{HomeStep} {i}", s => Lived(s, step)); }
        for (int i = 1; i <= LodgeRules.Changes; i++) { int change = i; Make($"{HomeChange} {i}", s => Lately(s, change)); }
        Action<Sculpt, int>[] corners = { BigOnes, Nerds, Tourists, Bros };
        for (int body = 0; body < corners.Length; body++)
            for (int i = 1; i <= LodgeRules.Levels; i++) { (int who, int level) = (body, i); Make($"{HomeCorner} {body} {i}", s => corners[who](s, level)); }
        for (int i = 1; i <= LodgeRules.Sketches; i++) { int upTo = i; Make($"{HomeSketch} {i}", s => { for (int k = 1; k <= upTo; k++) Sketched(s, k); }); }
        for (int i = 0; i < 4; i++) { int body = i; Make($"{HomeRope} {i}", s => CutRope(s, body)); }
        Make(HomeHandle, TiedHandle);
        Make(HomeKnocked, Knocked);
        Make(HomeHat, MushroomHat);
        return made.Concat(HallSigns()).ToArray();
    }

    // One mesh, so one thing to draw.
    static GameObject Merged(string name, Action<Sculpt> add) => Single(name, m =>
    {
        var s = new Sculpt();
        add(s);
        m.Part("Things", null, Vector3.zero, s);
    });

    // ---- Small things

    // Looks at the wall from the room.
    static Quaternion Facing(Face f, float roll = 0f) => Quaternion.LookRotation(-f.Out, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
    static Quaternion Upwards(float turn) => Quaternion.Euler(90f, turn, 0f);

    // What a pen did, on a thing. Turn looks at it from the front.
    static void Inked(Sculpt s, Paint paint, Vector3 at, Quaternion turn, Action<Ink> draw)
    {
        var ink = new Ink(11);
        draw(ink);
        Vector3 to = turn * Vector3.back;
        int first = s.Count;
        foreach (Vector3 point in ink.Points) s.Add(at + turn * point, to, paint);
        for (int i = 0; i < ink.Triangles.Count; i += 3) s.Triangle(first + ink.Triangles[i], first + ink.Triangles[i + 1], first + ink.Triangles[i + 2]);
    }

    static void Says(Sculpt s, Paint paint, Pen pen, Vector3 at, Quaternion turn, string words, float size, float wide) =>
        Inked(s, paint, at, turn, ink => ink.Write(pen, words, H(-wide / 2f, global::Ink.LineHigh * size * global::Ink.Lines(words, wide / size).Count / 2f), size, wide, true));

    // A sheet on a nail. Its lower corners come off the wall.
    static void Pinned(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float halfX, float halfY)
    {
        HallFurniture.Soft(s, paint, 5, 5, (r, c) => at + turn * V((c - 0.5f) * 2f * halfX, (r - 0.5f) * 2f * halfY, -0.004f - 0.018f * Mathf.Pow(1f - r, 3f) * Mathf.Abs(c - 0.4f)), (r, c) => 0.86f + 0.14f * r);
        Vector3 nail = at + turn * V(0f, halfY * 0.88f, -0.003f);
        s.Lathe(Castle.Iron, nail, turn * Vector3.back, 8, H(0.004f, 0f), H(0.004f, 0.008f), H(0.009f, 0.009f), H(0.007f, 0.014f), H(0f, 0.015f));
    }

    static void Tin(Sculpt s, Vector3 foot, Vector3 up, Paint label, float high = 0.1f, bool isOpen = true, float wide = 0.038f)
    {
        up.Normalize();
        if (isOpen) s.Lathe(Tinned, foot, up, 14, H(0f, 0f), H(wide, 0f), H(wide, high), H(wide * 0.93f, high), H(wide * 0.93f, high * 0.25f), H(0f, high * 0.25f));
        else s.Lathe(Tinned, foot, up, 14, H(0f, 0f), H(wide, 0f), H(wide, high), H(wide * 0.92f, high), H(wide * 0.9f, high - 0.004f), H(0f, high - 0.004f));
        s.Lathe(label, foot, up, 14, H(wide * 1.02f, high * 0.16f), H(wide * 1.02f, high * 0.84f));
        if (!isOpen) return;
        // Cut open with something that was not made for it.
        Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
        s.Box(Tinned, foot + up * (high + wide * 0.75f) + side * wide * 1.15f, V(wide * 0.85f, 0.0012f, wide * 0.85f), 0.001f, Quaternion.LookRotation(Vector3.Cross(side, up), side * 0.95f - up * 0.3f), 1);
    }

    static void Mug(Sculpt s, Vector3 foot, float turn, Paint paint, bool isFull)
    {
        s.Lathe(paint, foot, Vector3.up, 16, H(0f, 0f), H(0.036f, 0f), H(0.039f, 0.01f), H(0.041f, 0.085f), H(0.037f, 0.085f), H(0.035f, 0.05f), H(0f, 0.05f));
        if (isFull) s.Lathe(Stain, foot, Vector3.up, 16, H(0.036f, 0.066f), H(0f, 0.066f));
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        s.Tube(paint, 0.0055f, 6, foot + way * V(0.038f, 0.068f, 0f), foot + way * V(0.062f, 0.064f, 0f), foot + way * V(0.064f, 0.035f, 0f), foot + way * V(0.038f, 0.022f, 0f));
    }

    // A cloth over an edge. Outward is where it hangs down, at is on the edge.
    static void Draped(Sculpt s, Paint paint, Vector3 at, float turn, float wide, float lies, float hangs, float phase)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        const float round = 0.045f;
        // Two or three wide folds that wander and grow deeper on the way down, and a hem that hangs askew.
        float Fold(float r, float c) => Mathf.Sin((c + 0.09f * Mathf.Sin(r * 4f + phase)) * wide * 36f + 1.3f * Mathf.Sin(c * 5f + phase * 2f) + phase);
        HallFurniture.Soft(s, paint, 27, 19, (r, c) =>
        {
            float hem = hangs * (1f + 0.2f * (c - 0.5f) * Mathf.Sign(Mathf.Sin(phase * 5f)) + 0.05f * Mathf.Sin(c * 8f + phase));
            float walk = r * (lies + hem) - lies, x = (c - 0.5f) * wide * (1f + 0.06f * Mathf.Sin(walk * 9f + phase)) + 0.1f * walk * Mathf.Sin(phase * 3f);
            float fold = Fold(r, c) * (walk < 0f ? 0.006f : 0.007f + 0.028f * walk) + 0.004f * Mathf.Sin(c * 21f + r * 13f + phase);
            if (walk < 0f) return at + way * V(x, 0.018f + fold + 0.012f * Mathf.Sin(r * 11f + c * 4f + phase), walk);
            float bend = Mathf.Min(walk / round, 1.57f), down = Mathf.Max(0f, walk - round * 1.57f);
            return at + way * V(x, 0.02f - round * (1f - Mathf.Cos(bend)) - down + fold * Mathf.Cos(bend), round * Mathf.Sin(bend) + (fold + 0.012f) * Mathf.Sin(bend));
        }, (r, c) => 0.86f + 0.14f * Fold(r, c));
    }

    // Seen from both sides.
    static void Hung(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at)
    {
        HallFurniture.Soft(s, paint, rows, columns, at, (r, c) => 0.88f + 0.12f * Mathf.Sin(c * 13f));
        HallFurniture.Soft(s, paint, rows, columns, (r, c) => at(r, 1f - c), (r, c) => 0.8f);
    }

    static void Boots(Sculpt s, Vector3 place, float turn, float size)
    {
        int first = s.Count;
        foreach (float side in Sides)
        {
            float tips = side > 0f ? 0f : 1f;
            Vector3 At(float x, float y, float z) => V(side * 0.075f, 0f, side * 0.02f) + Quaternion.Euler(0f, side * 9f, tips * 74f) * V(x, y + tips * 0.03f, z);
            s.Tube(Boot, new[] { At(0f, 0.27f, -0.05f), At(0.002f, 0.18f, -0.055f), At(0f, 0.09f, -0.045f), At(0f, 0.055f, 0f), At(0f, 0.048f, 0.07f), At(0f, 0.042f, 0.12f) }, t => 0.05f - 0.008f * Mathf.Sin(t * Mathf.PI), 12);
            s.Tube(Boot.Times(0.5f), 0.052f, 12, At(0f, 0.262f, -0.05f), At(0f, 0.272f, -0.05f));
            s.Box(Boot.Times(0.6f), At(0f, 0.008f, 0.035f), V(0.05f, 0.011f, 0.125f), 0.01f, Quaternion.Euler(0f, side * 9f, tips * 74f), 2);
        }
        s.Move(first, place, Quaternion.Euler(0f, turn, 0f), size);
    }

    static void Card(Sculpt s, Vector3 at, float turn, bool isRed)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        s.Box(Page.Times(1.1f), at, V(0.029f, 0.0009f, 0.043f), 0.0005f, way, 1);
        Flat(s, isRed ? Crayon : Pencil, Vector3.up, at + way * V(-0.009f, 0.0018f, 0f), at + way * V(0f, 0.0018f, 0.014f), at + way * V(0.009f, 0.0018f, 0f), at + way * V(0f, 0.0018f, -0.014f));
    }

    static void Crate(Sculpt s, Vector3 place, float turn, Vector3 half)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        for (int side = 0; side < 4; side++)
        {
            Quaternion face = way * Quaternion.Euler(0f, side * 90f, 0f);
            float deep = side % 2 == 0 ? half.z : half.x, wide = side % 2 == 0 ? half.x : half.z;
            for (int i = 0; i < 3; i++) s.Box(Plank.Times(R(0.85f, 1.2f)), place + face * V(0f, (i * 2f + 1f) / 3f * half.y, deep - 0.008f), V(wide, half.y / 3f - 0.006f, 0.008f), 0.003f, face, 1);
            foreach (float end in Sides) s.Box(Plank.Times(0.75f), place + face * V(end * (wide - 0.03f), half.y, deep + 0.004f), V(0.025f, half.y, 0.007f), 0.003f, face, 1);
        }
        for (int i = 0; i < 4; i++) s.Box(Plank.Times(R(0.95f, 1.25f)), place + way * V((i - 1.5f) / 2f * half.x, half.y * 2f, 0f), V(half.x / 4f - 0.004f, 0.009f, half.z + 0.01f), 0.003f, way, 1);
    }

    static void Line(Sculpt s, Vector3 from, Vector3 to, float sag, float thick, int points = 17) => s.Tube(Rope, Enumerable.Range(0, points).Select(i => Hanging(from, to, sag, i / (points - 1f))).ToArray(), _ => thick, 6);
    static Vector3 Hanging(Vector3 from, Vector3 to, float sag, float t) => Vector3.Lerp(from, to, t) - Vector3.up * sag * 4f * t * (1f - t);

    // ---- The room of all of them

    static void Lived(Sculpt s, int step)
    {
        Slept(s, step);
        if (step >= 2) SettledIn(s);
        if (step >= 2) House(s, step);
        if (step >= 3) Washing(s, step);
        if (step >= 4) CardTable(s, step);
        if (step >= 5) Towels(s);
        if (step >= 6) Planks(s);
        if (step >= 7) Alarm(s);
        if (step >= 7) Vigil(s);
        if (step >= 8) Banner(s);
        if (step >= 8) Nest(s);
    }

    // Nobody makes a bed that he may not come back to.
    static void Slept(Sculpt s, int step)
    {
        const float top = 0.9f;
        Heap(s, Linen, V(0.62f, top - 0.01f, 2.95f), 24f, 0.62f, 0.42f, 0.14f);
        Heap(s, Faded.Times(0.75f), V(-0.55f, top - 0.012f, 2.45f), -38f, 0.6f, 0.36f, 0.12f);
        Puff(s, Linen.Times(0.9f), V(-1.78f, 0.1f, 3.35f), Quaternion.Euler(8f, 62f, 5f), V(0.33f, 0.1f, 0.22f), 0.03f);
        Draped(s, Shirt, V(-0.72f, top + 0.005f, 1.43f), 180f, 0.4f, 0.3f, 0.36f, 1f);
        Draped(s, Shirt, V(-0.98f, top + 0.012f, 1.44f), 172f, 0.13f, 0.2f, 0.5f, 2.3f);
        Draped(s, Shirt, V(-0.45f, top + 0.012f, 1.44f), 186f, 0.13f, 0.24f, 0.26f, 0.4f);
        // The sheet came along when somebody had to get up at once.
        Draped(s, Linen, V(0.03f, top + 0.004f, 1.43f), 181f, 0.52f, 0.5f, 0.7f, 3.4f);
        Heap(s, Linen.Times(0.9f), V(0.12f, 0f, 1.16f), 12f, 0.44f, 0.2f, 0.09f);
        Stub(s, V(1.7f, 0f, 3.72f), 0.05f, 0.022f);
        Tin(s, V(1.83f, 0f, 3.6f), Vector3.up, Beans);
        if (step < 3) return;
        // Kicked off, and left there.
        Draped(s, Linen.Times(0.85f), V(1.47f, top + 0.005f, 2.75f), 90f, 1.05f, 0.5f, 0.8f, 4f);
        Heap(s, Linen.Times(0.8f), V(1.72f, 0f, 2.7f), 80f, 0.5f, 0.26f, 0.12f);
        if (step < 5) return;
        Heap(s, Denim, V(0.15f, top - 0.005f, 2.0f), 70f, 0.42f, 0.27f, 0.13f);
        Puff(s, Mustard, V(1.02f, top + 0.09f, 3.35f), Quaternion.Euler(-14f, 25f, 8f), V(0.25f, 0.09f, 0.2f), 0.03f);
    }

    static void SettledIn(Sculpt s)
    {
        Draped(s, Denim, V(0.59f, 0.905f, 1.43f), 183f, 0.19f, 0.35f, 0.56f, 2.2f);
        Draped(s, Denim, V(0.79f, 0.908f, 1.43f), 176f, 0.19f, 0.33f, 0.43f, 0.7f);
        Boots(s, V(1.78f, 0f, 1.75f), -28f, 1f);
        Boots(s, V(-1.72f, 0f, 2.75f), 78f, 0.82f);
        Tin(s, V(1.95f, 0.038f, 3.42f), V(0.8f, 0f, -0.6f), Fish);
        Stub(s, V(1.62f, 0f, 3.5f), 0.028f, 0.024f);
        Book(s, Green, V(1.95f, 0f, 3.75f), 24f, 0.016f);
    }

    // The rules of the house, by the ones who live in it. One more every time something went wrong.
    static void House(Sculpt s, int step)
    {
        Quaternion wall = Facing(Front, 2.5f);
        Vector3 at = V(2.47f, 1.66f, 0.055f - HalfZ);
        Pinned(s, Page, at, wall, 0.22f, 0.28f);
        void Rule(float y, Paint paint, string words) => Says(s, paint, Blunt, at + wall * V(0f, y, -0.012f), wall, words, 0.0046f, 0.42f);
        Rule(0.19f, Crayon, "RULES");
        Rule(0.12f, Pencil, "1 BE BACK IN TIME");
        if (step >= 4) Rule(0.035f, Pencil, "2 DO NOT RUN");
        if (step >= 6) Rule(-0.065f, Pencil, "3 WE NEVER KNOCK");
        if (step >= 7) Rule(-0.185f, Crayon, "4 HE DOES");
    }

    // From the bed to the chimney, above everybody's head.
    static void Washing(Sculpt s, int step)
    {
        Vector3 from = V(1.44f, 2.62f, 1.5f), to = V(5.03f, 2.72f, 1.95f), way = (to - from).normalized;
        Line(s, from, to, 0.1f, 0.006f);
        s.Tube(Rope, Enumerable.Range(0, 25).Select(i => V(1.414f + 0.066f * Mathf.Cos(i * 0.8f), 2.58f + i * 0.0035f, 1.5f + 0.066f * Mathf.Sin(i * 0.8f))).ToArray(), _ => 0.007f, 6);
        s.Lathe(Castle.Iron, to + V(0.05f, 0f, 0f), Vector3.left, 8, H(0.007f, 0f), H(0.007f, 0.06f), H(0.014f, 0.062f), H(0f, 0.066f));
        Vector3 across = Vector3.Cross(Vector3.up, way);
        void Sock(float t, Paint paint, float turn)
        {
            Vector3 top = Hanging(from, to, 0.1f, t);
            Quaternion side = Quaternion.LookRotation(across, Vector3.up) * Quaternion.Euler(0f, turn, 0f);
            Vector3 At(float x, float y) => top + side * V(x, y, 0f);
            s.Tube(paint, new[] { At(0f, 0.012f), At(0.002f, -0.08f), At(-0.002f, -0.17f), At(0.01f, -0.215f), At(0.05f, -0.235f), At(0.1f, -0.245f) }, p => p < 0.1f ? 0.034f : p > 0.75f ? 0.031f : 0.027f, 9);
            s.Box(Raw, top + Vector3.up * 0.006f, V(0.005f, 0.028f, 0.007f), 0.002f, side, 1);
        }
        void Shirted(float t, Paint paint, float size)
        {
            Vector3 top = Hanging(from, to, 0.1f, t);
            float Sway(float x, float y) => 0.02f * Mathf.Sin(x * 16f + y * 5f) * Mathf.Clamp01(y * 5f);
            Hung(s, paint, 13, 13, (r, c) => { float y = r * 0.52f * size, x = (c - 0.5f) * (0.4f + 0.06f * r) * size; return top + way * x - Vector3.up * (y + 0.05f * Mathf.Exp(-x * x / 0.003f) * (1f - r)) + across * Sway(x, y); });
            foreach (float side in Sides)
                Hung(s, paint.Times(0.92f), 9, 5, (r, c) => { float x = side * (0.17f * size + (c - 0.5f) * 0.12f * side * size + r * 0.13f * size), y = 0.03f + r * 0.27f * size; return top + way * x - Vector3.up * y + across * (Sway(x, y) + 0.02f * r + 0.004f * side); });
            foreach (float side in Sides) s.Box(Raw, top + way * side * 0.15f * size + Vector3.up * 0.004f, V(0.005f, 0.028f, 0.007f), 0.002f, Quaternion.LookRotation(across), 1);
        }
        Sock(0.2f, Mustard, 8f);
        Sock(0.27f, Mustard, -14f);
        Sock(0.34f, Jumper, 5f);
        Shirted(0.86f, Linen, 0.95f);
        if (step < 5) return;
        Shirted(0.48f, Jumper, 0.98f);
        if (step < 6) return;
        Sock(0.61f, Red, 12f);
        // Pants with hearts. Nobody says whose they are.
        Vector3 pants = Hanging(from, to, 0.1f, 0.71f);
        Hung(s, Enamel, 9, 15, (r, c) => { float x = (c - 0.5f) * 0.36f, y = r * (0.2f + 0.09f * Mathf.Abs(Mathf.Sin(c * Mathf.PI))); return pants + way * x * (1f + 0.12f * r) - Vector3.up * y + across * 0.014f * Mathf.Sin(x * 24f); });
        foreach ((float x, float y) in new[] { (-0.1f, 0.07f), (0.02f, 0.1f), (0.11f, 0.05f), (-0.04f, 0.17f), (0.09f, 0.16f) })
            foreach (float face in Sides)
                Flat(s, Crayon, across * face, new[] { H(0f, -0.022f), H(0.02f, 0.004f), H(0.011f, 0.017f), H(0f, 0.009f), H(-0.011f, 0.017f), H(-0.02f, 0.004f) }.Select(p => pants + way * (x + p.x) + Vector3.up * (p.y - y) + across * (0.014f * Mathf.Sin(x * 24f) + face * 0.012f)).ToArray());
    }

    // A door that leads nowhere is a good wall to sit against.
    static void CardTable(Sculpt s, int step)
    {
        Vector3 crate = V(4.72f, 0f, -0.35f);
        Crate(s, crate, 7f, V(0.3f, 0.19f, 0.22f));
        const float top = 0.39f;
        Card(s, crate + V(-0.1f, top + 0.002f, 0.06f), 12f, true);
        Card(s, crate + V(-0.03f, top + 0.003f, 0.05f), -8f, false);
        Card(s, crate + V(0.02f, top + 0.004f, 0.08f), 31f, true);
        foreach (float side in Sides) for (int i = 0; i < 4; i++) Card(s, crate + V(side * 0.2f + i * 0.014f, top + 0.003f + i * 0.001f, -0.1f * side), side * 60f + i * 13f, i % 2 == 0);
        CandleOn(s, crate + V(0.17f, top, 0.13f), 0.08f, 0.022f);
        Mug(s, crate + V(-0.2f, top, 0.13f), 200f, Enamel, true);
        Mug(s, crate + V(0.09f, top, -0.14f), 40f, Teal, false);
        Puff(s, Red.Times(0.85f), V(4.66f, 0.07f, 0.36f), Quaternion.Euler(0f, 12f, 0f), V(0.25f, 0.07f, 0.23f), 0.04f);
        Puff(s, Teal, V(4.78f, 0.07f, -1.02f), Quaternion.Euler(3f, -20f, 0f), V(0.24f, 0.07f, 0.24f), 0.04f);
        Tin(s, V(5.12f, 0f, 0.05f), Vector3.up, Peas);
        if (step < 5) return;
        // Whoever has the watch sleeps here.
        Heap(s, Faded, V(4.62f, 0f, 0.42f), 14f, 0.62f, 0.44f, 0.13f);
        Puff(s, Linen.Times(0.9f), V(5.05f, 0.13f, 0.58f), Quaternion.Euler(-10f, 80f, 0f), V(0.28f, 0.1f, 0.2f), 0.03f);
        if (step < 6) return;
        for (int i = 0; i < 4; i++) s.Lathe(Enamel.Times(R(0.8f, 1.05f)), V(5.16f + R(-0.012f, 0.012f), i * 0.016f, -0.72f), Vector3.up, 18, H(0f, 0.004f), H(0.06f, 0.004f), H(0.105f, 0.02f), H(0.1f, 0.022f), H(0.058f, 0.009f), H(0f, 0.009f));
        s.Tube(Tinned, 0.003f, 5, V(5.1f, 0.082f, -0.76f), V(5.17f, 0.079f, -0.7f), V(5.25f, 0.084f, -0.65f));
        Tin(s, V(5.2f, 0f, 0.2f), Vector3.up, Beans);
        Tin(s, V(5.16f, 0.1f, 0.12f), Vector3.up, Fish);
    }

    static void Towels(Sculpt s)
    {
        const float cap = HalfWall + 0.071f, edge = BathEnd + 0.145f;
        Draped(s, Linen, V(-4.15f, cap, edge), 0f, 0.5f, 0.26f, 0.62f, 0.5f);
        Draped(s, Faded, V(-4.75f, cap, edge), 0f, 0.42f, 0.26f, 0.5f, 2.6f);
    }

    // Ready to go against the door.
    static void Planks(Sculpt s)
    {
        void Lean(float x, float high, float tilt, float shade)
        {
            Vector3 foot = V(x, 0f, 0.42f - HalfZ), head = V(x + tilt, high, 0.09f - HalfZ);
            s.Beam(Plank.Times(shade), foot, head, 0.15f, 0.028f);
            foreach (float t in new[] { 0.12f, 0.88f }) s.Tube(Rusty, 0.004f, 5, Vector3.Lerp(foot, head, t) + V(0.03f, 0f, 0.01f), Vector3.Lerp(foot, head, t) + V(0.045f, 0.012f, 0.075f));
        }
        Lean(-1.72f, 1.12f, 0.05f, 1.2f);
        Lean(-1.5f, 1.2f, -0.03f, 0.9f);
        Tin(s, V(-1.93f, 0f, 0.24f - HalfZ), Vector3.up, Fish);
        for (int i = 0; i < 6; i++) s.Tube(Rusty, 0.003f, 5, V(-1.93f + R(-0.02f, 0.02f), 0.05f, 0.24f - HalfZ + R(-0.02f, 0.02f)), V(-1.93f + R(-0.03f, 0.03f), 0.13f, 0.24f - HalfZ + R(-0.03f, 0.03f)));
    }

    // Tins on a string by the door: whoever touches it wakes everybody.
    static void Alarm(Sculpt s)
    {
        Vector3 top = V(2.13f, 2.35f, 0.1f - HalfZ), low = V(2.1f, 1.25f, 0.13f - HalfZ);
        Line(s, top, low, 0f, 0.004f, 5);
        Paint[] labels = { Beans, Fish, Peas, Beans };
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = Vector3.Lerp(top, low, 0.22f + i * 0.24f) + V(i % 2 == 0 ? 0.03f : -0.035f, 0f, 0.03f);
            Tin(s, at, V(i % 2 == 0 ? 0.35f : -0.3f, -1f, 0.1f), labels[i], 0.1f, true);
        }
    }

    static void Vigil(Sculpt s)
    {
        for (int i = 0; i < 9; i++)
        {
            Vector3 at = V(-1.72f - 0.11f * (i % 3) + R(-0.03f, 0.03f), 0f, 2.05f + 0.12f * (i / 3) + R(-0.03f, 0.03f));
            float high = R(0.03f, 0.12f), thick = R(0.017f, 0.026f);
            if (i % 3 == 1) CandleOn(s, at, high, thick);
            else Stub(s, at, high, thick);
        }
        foreach ((float x, float high) in new[] { (0.12f, 0.05f), (0.26f, 0.09f), (0.42f, 0.035f) }) Stub(s, V(4.86f, 1.695f, 2.55f - x), high, 0.021f);
    }

    static void Banner(Sculpt s)
    {
        // The end of a sheet, over the strokes.
        Quaternion wall = Facing(Front);
        Vector3 at = V(2.86f, 2.5f, 0.1f - HalfZ);
        const float half = 0.72f, high = 0.21f;
        Vector3 On(float x, float y, float off) => at + wall * V(x, y - 0.05f * (1f - x * x / (half * half)) + 0.02f * Mathf.Sin(x * 5f), -off - 0.012f * Mathf.Sin(x * 11f + y * 3f));
        HallFurniture.Soft(s, Linen.Times(0.95f), 7, 25, (r, c) => On((c - 0.5f) * 2f * half, (r - 0.5f) * 2f * high, 0f), (r, c) => 0.82f + 0.16f * r);
        int first = s.Count;
        Says(s, Crayon, Blunt, Vector3.zero, Quaternion.identity, "HOME SWEET HOME", 0.0125f, 1.4f);
        // Somebody thought about it longer.
        Inked(s, Pencil, Vector3.zero, Quaternion.identity, ink => { ink.Line(Blunt, H(-0.27f, 0.02f), H(0.27f, -0.015f), 0.022f, 0.006f); ink.Line(Blunt, H(-0.26f, -0.02f), H(0.28f, 0.025f), 0.018f, 0.006f); });
        for (int i = first; i < s.Count; i++) s.Points[i] = On(s.Points[i].x, s.Points[i].y, 0.006f);
        s.Shade(first, (p, n, color) => color);
        foreach (float side in Sides) s.Lathe(Castle.Iron, On(side * (half - 0.03f), high - 0.03f, 0f), Vector3.forward, 8, H(0.005f, 0f), H(0.005f, 0.015f), H(0.012f, 0.017f), H(0f, 0.022f));
    }

    // After the tenth night only this still changes.
    // Nobody sleeps alone any more: a second bed on the floor, with the feet to the big one.
    static void Nest(Sculpt s)
    {
        Quaternion turn = Quaternion.Euler(0f, 9f, 0f);
        s.Box(Linen.Times(0.7f), V(-2.45f, 0.055f, 0.95f), V(0.43f, 0.055f, 0.88f), 0.05f, turn, 3);
        Heap(s, Denim, V(-2.4f, 0.09f, 0.72f), 97f, 0.62f, 0.42f, 0.13f);
        Puff(s, Linen, V(-2.55f, 0.18f, 1.55f), Quaternion.Euler(-6f, 14f, 3f), V(0.32f, 0.09f, 0.2f), 0.03f);
        Heap(s, Teal, V(-1.75f, 0f, 0.5f), 40f, 0.3f, 0.2f, 0.08f);
        CandleOn(s, V(-1.82f, 0f, 1.25f), 0.09f, 0.024f);
        Book(s, Red, V(-1.8f, 0.012f, 0.95f), 28f, 0.018f);
    }

    static void Lately(Sculpt s, int change)
    {
        const float top = 0.39f;
        if (change == 1)
        {
            Heap(s, Mustard, V(3.6f, 0.012f, 0.2f), 15f, 0.3f, 0.22f, 0.07f);
            Mug(s, V(4.4f, 0.056f, 3.36f), 80f, Enamel, true);
            Tin(s, V(-1.6f, 0.038f, 1.62f), V(1f, 0f, 0.5f), Peas);
        }
        else if (change == 2)
        {
            Heap(s, Shirt, V(-3.35f, 0f, 0.9f), 140f, 0.32f, 0.2f, 0.08f);
            Boots(s, V(3.95f, 0f, 0.72f), 118f, 0.9f);
            for (int i = 0; i < 7; i++) Card(s, V(4.35f + R(-0.1f, 0.1f), 0.004f + i * 0.0015f, -0.72f + R(-0.12f, 0.12f)), R(0f, 180f), i % 2 == 0);
        }
        else
        {
            Heap(s, Linen, V(-3.3f, 0f, 1.35f), 60f, 0.34f, 0.24f, 0.1f);
            for (int i = 0; i < 3; i++) Tin(s, V(4.86f, top + i * 0.1f, -0.27f), Vector3.up, i == 1 ? Fish : Beans, 0.1f, i == 2);
            Book(s, Red, V(3.55f, 0.012f, 0.75f), 48f, 0.018f);
        }
    }

    // ---- What happened to them

    // Round through all the points, so that it bends as rope does.
    static Vector3[] Smooth(params Vector3[] p) => Enumerable.Range(0, (p.Length - 1) * 6 + 1).Select(k =>
    {
        int i = Mathf.Min(k / 6, p.Length - 2);
        float t = (k - i * 6) / 6f;
        Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
        return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
    }).ToArray();

    // On the floor before his cross, see NightBegin.
    static void CutRope(Sculpt s, int body)
    {
        const float x = -4.6f, low = 0.016f;
        float z = 0.8f - 0.9f * body, side = body % 2 == 0 ? 1f : -1f;
        // Two loops that came off, and the end they cut.
        for (int k = 0; k < 2; k++)
        {
            float turn = body * 1.3f + k * 2f, wide = 0.095f + 0.02f * k;
            s.Tube(Rope, Enumerable.Range(0, 31).Select(i => V(x + 0.14f * k + Mathf.Cos(turn + i * 0.21f) * (wide + 0.0015f * i), low + 0.008f * k + 0.0007f * i, z + 0.05f * k * side + Mathf.Sin(turn + i * 0.21f) * wide * 0.8f)).ToArray(), _ => 0.0135f, 8);
        }
        Vector3 from = V(x - 0.3f, low, z - 0.22f * side), to = V(x + 0.28f, low, z + 0.2f * side);
        s.Tube(Rope, Smooth(from, V(x - 0.2f, low, z - 0.1f * side), V(x - 0.02f, low + 0.03f, z - 0.02f * side), V(x + 0.15f, low, z + 0.06f * side), to), _ => 0.0135f, 8);
        foreach ((Vector3 end, float way) in new[] { (from, -1f), (to, 1f) })
            for (int i = 0; i < 7; i++) s.Tube(Frayed, 0.0028f, 4, end, end + V(way * R(0.03f, 0.06f), R(-0.008f, 0.02f), way * side * R(-0.01f, 0.05f)));
    }

    // On the right leaf, on the side of the room, measured like the scratches: from the hinge of a door in one piece.
    static void TiedHandle(Sculpt s)
    {
        // The ring came loose from all that knocking. Rope holds it on its knob.
        const float x = 1.125f;
        s.Tube(Rope, Enumerable.Range(0, 53).Select(i => { float a = i * 0.36f; return V(x + 0.034f * Mathf.Cos(a) + 0.02f * Mathf.Sin(a * 0.31f), 0.97f + 0.088f * Mathf.Sin(a), -0.056f - 0.016f * Mathf.Sin(a * 0.23f)); }).ToArray(), _ => 0.0105f, 7);
        s.Tube(Rope, Enumerable.Range(0, 27).Select(i => { float a = i * 0.48f; return V(x + 0.058f * Mathf.Cos(a), 0.955f + 0.0012f * i, -0.062f - 0.018f * Mathf.Sin(a)); }).ToArray(), _ => 0.0105f, 7);
        foreach (float side in Sides)
        {
            Vector3 end = V(x + side * 0.05f, side < 0f ? 0.7f : 0.78f, -0.03f);
            s.Tube(Rope, Smooth(V(x, 0.955f, -0.08f), V(x + side * 0.045f, 0.9f, -0.066f), V(x + side * 0.035f, 0.82f, -0.036f), end), _ => 0.0105f, 7);
            for (int i = 0; i < 6; i++) s.Tube(Frayed, 0.0025f, 4, end, end + V(R(-0.025f, 0.025f), -R(0.03f, 0.06f), R(-0.01f, 0.005f)));
        }
    }

    static void Knocked(Sculpt s)
    {
        Quaternion wall = Facing(Front, -3f);
        Says(s, Chalk, Blunt, V(2.86f, 1.12f, 0.052f - HalfZ), wall, "THAT IS NOT US AT THE DOOR", 0.0088f, 1.05f);
        // Nails that came out of the door.
        for (int i = 0; i < 3; i++) s.Tube(Rusty, 0.0035f, 5, V(2.36f + i * 0.05f, 0.004f, 0.27f - HalfZ + i * 0.04f), V(2.4f + i * 0.045f, 0.005f, 0.3f - HalfZ - i * 0.02f));
    }

    // A souvenir of a walk that he does not remember. Hangs over a corner of the mantelpiece.
    static void MushroomHat(Sculpt s)
    {
        int first = s.Count;
        Paint cap = Paint.Of("#a3221c", 0.35f).With(Pattern.Cloth, "#5c0f0d", 1f), under = Paint.Of("#c7b691", 0.1f).With(Pattern.Cloth, "#8c7b58", 1f);
        Vector2[] shape = { H(0.075f, 0f), H(0.15f, 0.012f), H(0.158f, 0.03f), H(0.146f, 0.07f), H(0.112f, 0.112f), H(0.06f, 0.138f), H(0f, 0.146f) };
        s.Lathe(under, Vector3.zero, Vector3.up, 20, H(0.07f, 0.004f), H(0.072f, 0f), H(0.152f, 0.012f));
        s.Lathe(cap, Vector3.zero, Vector3.up, 24, shape.Skip(1).ToArray());
        foreach ((float turn, float at, float size) in new[] { (0f, 0.55f, 0.026f), (75f, 0.42f, 0.02f), (140f, 0.6f, 0.03f), (215f, 0.45f, 0.023f), (290f, 0.62f, 0.024f), (20f, 0.15f, 0.021f), (190f, 0.17f, 0.018f) })
        {
            float angle = Mathf.Lerp(80f, 8f, at) * Mathf.Deg2Rad;
            Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * V(0f, Mathf.Sin(angle), Mathf.Cos(angle));
            s.Lathe(Enamel, V(out_.x * 0.15f, 0.012f + out_.y * 0.132f, out_.z * 0.15f) - out_ * 0.004f, out_, 10, H(size, 0f), H(size * 0.8f, 0.008f), H(0f, 0.011f));
        }
        s.Move(first, V(4.9f, 1.7f, 3.02f), Quaternion.Euler(6f, 35f, 14f), 1f);
    }
}
