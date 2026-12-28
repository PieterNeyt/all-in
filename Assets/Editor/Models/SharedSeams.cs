using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Where two rooms meet. Each of them tore loose from another place and was pressed against the next one here, and somebody has kept them together since.
// The same origin, opening, threshold and leaf as Doorway. What crosses to the neighbour does so on its own right side only, so two of them never lie in each other.
public static partial class Shared
{
    enum Mend { Cramped, Propped, Sewn, Rooted, Piped }
    const int Mends = 5;

    // The door of the dining hall is a landmark of its own.
    const string OwnDoor = "Dining hall";

    static readonly Paint Brick = Paint.Of("#8a4a34", 0.08f).With(Pattern.Metal, "#5a2f26", 0.8f), Depth = Paint.Of("#1d1716", 0.03f), Render = Paint.Of("#8b7a66", 0.05f).With(Pattern.Plaster, "#5c4e3e", 1f), Chalk = Paint.Of("#c9bda6", 0.04f), Lath = Paint.Of("#8a6a48", 0.12f).With(Pattern.Wood, "#4a3420", 1f),
        Pine = Paint.Of("#a5804f", 0.18f).With(Pattern.Wood, "#6c4c2a", 1f), OldOak = Paint.Of("#4d3625", 0.2f).With(Pattern.Wood, "#24170e", 1f), Rope = Paint.Of("#a08a62", 0.08f).With(Pattern.Cloth, "#6a5638", 0.6f), RedThread = Paint.Of("#6e2028", 0.1f),
        RootBark = Paint.Of("#5b4433", 0.14f).With(Pattern.Metal, "#33241a", 1.4f), Lead = Paint.Of("#5f636b", 0.5f, 0.55f).With(Pattern.Metal, "#3b3d44", 2f), Copper = Paint.Of("#8a5236", 0.55f, 0.7f).With(Pattern.Metal, "#3f6a5c", 1.2f), Rubber = Paint.Of("#1b1a1e", 0.35f),
        Linen = Paint.Of("#b8ac94", 0.05f).With(Pattern.Cloth, "#8b7f69", 1f), Enamel = Paint.Of("#d8cfb8", 0.7f), Ink = Paint.Of("#1d1a1c", 0.3f), ColdLight = Paint.Of("#9fb6c8", 0f, 0f, 1.5f);

    // The paint of the room it once was a part of.
    static Paint Coat(Mend mend) => mend switch
    {
        Mend.Cramped => Paint.Of("#a98a4e", 0.08f),
        Mend.Propped => Paint.Of("#6f8a84", 0.08f),
        Mend.Sewn => Paint.Of("#8d5a52", 0.08f),
        Mend.Rooted => Paint.Of("#7d8562", 0.08f),
        _ => Paint.Of("#8b94a0", 0.1f),
    };

    // Which one a port gets, always the same. The three ports of a room all differ.
    public static string DoorwayOf(string room, int port) => room == OwnDoor ? "Doorway" : room == RitualRoom.Plan.Name ? RitualStair.DoorwayName : $"Doorway {(room.Sum(c => c) + port * 2) % Mends + 1}";

    public static GameObject[] TornDoorways() => Enumerable.Range(0, Mends).Select(i => TornDoorway((Mend)i)).ToArray();

    static GameObject TornDoorway(Mend mend)
    {
        random = new System.Random(700 + (int)mend * 13);
        var model = new Model($"Doorway {(int)mend + 1}");
        Sculpt walls = new Sculpt(), loose = new Sculpt();
        TornArch(walls, (int)mend);
        foreach (float side in Sides) Corner(walls, side, mend);
        Teeth(walls);
        Rubble(walls);
        switch (mend)
        {
            case Mend.Cramped: Cramps(walls, loose); break;
            case Mend.Propped: Props(walls, loose); break;
            case Mend.Sewn: Sews(walls, loose); break;
            case Mend.Rooted: Roots(walls, loose); break;
            default: Pipes(walls, loose); break;
        }
        model.Part("Arch", null, Vector3.zero, walls);
        model.Part("Threshold", null, Vector3.zero, Spare.Rough(Threshold()));
        model.Part("Leaf", null, Hinge, Leaf());
        var seam = model.Root.AddComponent<TornSeam>();
        seam.Loose = model.Part("Loose", null, LooseAt, loose);
        seam.Dust = model.Part("Dust", null, V(0f, 3.2f, 0f), Falling());
        Filth.Over(model, Smoked);
        return model.Save();
    }

    // The plaster beside the arch goes over into the dark wall around it, or it is a bright square with a cut edge. The stones of the arch stay pale: they show the way out.
    static Color Smoked(Vector3 at, Vector3 way, Color color)
    {
        float far = H(Mathf.Abs(at.x) - RoundX, at.y - Spring).magnitude - Round - 0.29f, edge = Mathf.Min(1.5f - Mathf.Abs(at.x), 3.795f - at.y);
        if (at.y < Spring || far < 0f || at.z > -0.3f || Mathf.Abs(at.x) < 0.35f) return color;
        return Color.Lerp(Filth.Dull(color, 0.6f, 0.5f), new Color(0.034f, 0.033f, 0.031f), 0.9f * (1f - Mathf.SmoothStep(0f, 1f, (edge - 0.03f - 0.2f * Stonework.Field(at, 0.3f, 164)) / 0.3f)));
    }

    // Everything loose hangs from here, just above the shoulder of the arch on the right.
    static readonly Vector3 LooseAt = new Vector3(1.12f, 2.98f, -0.5f);

    // ---- The arch, with stones that did not survive it

    static void TornArch(Sculpt s, int which)
    {
        foreach (float side in Sides)
        {
            // On the left the stones with the hinges stay whole.
            int broken = side < 0f ? 5 + which % 2 : 4 + which % 3, cracked = side < 0f ? 3 : 1 + which % 2;
            for (int i = 0; i < Cuts.Length - 1; i++)
            {
                float from = Cuts[i] + 0.006f * R(0.6f, 1.6f), to = Cuts[i + 1] - 0.006f * R(0.6f, 1.6f);
                Paint paint = (i % 3 == 1 ? DarkBlock.Times(1.25f) : Block).Times(R(0.82f, 1.1f) * (i == 0 ? 0.72f : i == 1 ? 0.9f : 1f));
                float held = i == 1 || i == 2 ? side > 0f ? 1f : 0.5f : 0f, bevel = Mathf.Lerp(0.008f, 0.026f, Mathf.Max(held, R(0f, 1f)));
                if (i == broken)
                {
                    Sheared(s, paint, side, from, to);
                    continue;
                }
                // Pushed out of line, but never into the way of the leaf.
                float lift = R(-0.003f, 0.009f), ahead = i > 3 ? R(-0.012f, 0.02f) : R(-0.004f, 0.006f), end = -R(0.1f, 0.17f);
                Vector2[] own = ArchStone.Where((_, k) => k != 15 && k != 16).Select(p => p + H(lift, p.y > -0.1f ? end : ahead)).ToArray();
                if (i == cracked)
                {
                    float middle = Mathf.Lerp(from, to, R(0.35f, 0.65f));
                    Swept(s, paint, side, from, middle - 0.006f, bevel, own);
                    Swept(s, paint.Times(0.93f), side, middle + 0.006f, to, bevel, own.Select(p => p + H(0.006f, p.y > -0.4f ? 0f : 0.013f)).ToArray());
                }
                else Swept(s, paint.Times(1f - 0.18f * held), side, from, to, bevel, own);
                if (i >= 4) Swept(s, DarkBlock.Times(R(0.85f, 1.1f)), side, from, to, 0.008f, Hood.Select(p => p + H(lift, ahead)).ToArray());
            }
            Vector2[] mortar = { H(0.03f, -0.2f), H(0.03f, -0.47f), H(0.09f, -0.52f), H(0.11f, -0.578f), H(0.28f, -0.578f), H(0.28f, -0.2f) };
            Swept(s, Block.Times(0.42f), side, -0.02f, Spring, 0.002f, mortar);
            // Behind the broken one there is none.
            if (broken > 4) Swept(s, Joint, side, Spring - 0.002f, Cuts[broken] + 0.012f, 0.002f, mortar);
            Swept(s, Joint, side, Cuts[broken + 1] - 0.012f, ArchLength - Key + 0.05f, 0.002f, mortar);
            Vector3 foot = OnArch(side, Spring, 0.355f).at;
            s.Box(DarkBlock.Times(1.1f), foot + V(0f, -0.045f, -0.565f), V(0.065f, 0.045f, 0.09f), 0.014f, null, 1);
            s.Prism(DarkBlock, foot + V(0f, -0.2f, -0.53f), H(0.012f, 0.03f), foot + V(0f, -0.08f, -0.555f), H(0.05f, 0.075f));
            // Dark behind the teeth, all the way to the neighbour.
            for (int i = 0; i < 14; i++)
            {
                (Vector3 a, Vector3 outward) = OnArch(side, ArchLength * i / 14f, 0.075f);
                Vector3 b = OnArch(side, ArchLength * (i + 1f) / 14f, 0.075f).at;
                Flat(s, Black, -outward, a + Vector3.back * 0.24f, b + Vector3.back * 0.24f, b, a);
            }
            // The outside of the wall, against the light.
            Shield(s, Joint, side, -0.03f, 1f);
        }
        KeyStone(s, Key);
        HingeHooks(s);
    }

    // Fills the corner beside the arch, seen from one side.
    static void Shield(Sculpt s, Paint paint, float side, float z, float way)
    {
        const int pieces = 8;
        const float edge = 1.499f, top = 3.795f;
        Vector3 On(int i) => OnArch(side, Mathf.Lerp(Spring, ArchLength, i / (float)pieces), 0.27f).at;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 a = On(i), b = On(i + 1);
            Flat(s, paint, Vector3.forward * way, V(a.x, a.y, z), V(b.x, b.y, z), V(side * edge, b.y, z), V(side * edge, a.y, z));
        }
        float high = On(pieces).y;
        Flat(s, paint, Vector3.forward * way, V(0f, high, z), V(side * edge, high, z), V(side * edge, top, z), V(0f, top, z));
    }

    // A stone whose face came off: rough steps, pale where they are fresh.
    static void Sheared(Sculpt s, Paint paint, float side, float from, float to)
    {
        int count = Mathf.RoundToInt((to - from) / 0.11f);
        float at = from, lost = 0.02f;
        for (int i = 0; i < count; i++)
        {
            float next = i == count - 1 ? to : Mathf.Lerp(from, to, (i + R(0.75f, 1.25f)) / count), middle = 1f - Mathf.Abs((i + 0.5f) / count - 0.5f) * 2f;
            lost = Mathf.Lerp(lost, 0.02f + 0.13f * middle + R(-0.02f, 0.03f), 0.7f);
            float inner = 0.066f + 0.05f * middle * R(0.4f, 1f), outer = 0.3f - 0.11f * middle * R(0.2f, 1f);
            Vector2[] rough = { H(0.006f, -0.16f), H(0.004f, -0.47f), H(0.02f, -0.5f), H(inner, -0.51f), H(inner + 0.012f, InnerFace + lost * 0.8f), H(Mathf.Lerp(inner, outer, 0.5f), InnerFace + lost * R(0.7f, 1f)), H(outer, InnerFace + lost * 1.25f), H(0.3f, -0.42f), H(0.3f, -0.16f) };
            Swept(s, Paint.Of("#a59c97", 0.06f).Times(R(0.8f, 1.08f) * (0.75f + 0.25f * middle)), side, at + 0.0008f, next - 0.0008f, 0.004f, rough);
            at = next;
        }
        for (int i = 0; i < 7; i++)
        {
            Vector3 place = OnArch(side, Mathf.Lerp(from, to, R(0.1f, 0.9f)), R(0.1f, 0.26f)).at;
            Grit(s, paint.Times(R(0.8f, 1.2f)), V(place.x, place.y, InnerFace + 0.07f + R(0f, 0.04f)), R(0.012f, 0.03f));
        }
    }

    // ---- The corners between the arch and the hole in the wall: plaster of another house, torn, and what it was made of

    static readonly (Vector2 at, float size) LeftHole = (new Vector2(1.06f, 3.32f), 0.33f), RightHole = (new Vector2(1.13f, 3.2f), 0.44f);

    // How far a place is from the tear; below 0 the plaster is gone. X is counted from the middle to either side.
    static float Tear(Vector2 p, float side, float seed)
    {
        (Vector2 at, float size) = side < 0f ? LeftHole : RightHole;
        // It runs on along the edge of the wall.
        float hole = (p - at).magnitude - size, crack = Mathf.Abs(p.x - 1.44f - 0.03f * Mathf.Sin(p.y * 9f + seed)) - 0.05f * Mathf.Clamp01((p.y - 1.7f) / 0.6f);
        float rough = 0.34f * (Stonework.Field(V(p.x, p.y, seed), 0.21f, 11) - 0.5f) + 0.12f * (Stonework.Field(V(p.x, p.y, seed), 0.07f, 12) - 0.5f);
        return Mathf.Min(hole + rough, crack + rough * 0.35f);
    }

    static void Corner(Sculpt s, float side, Mend mend)
    {
        float seed = (int)mend * 3.7f + side;
        const float top = 3.795f, edge = 1.5f, step = 0.105f;
        float Inner(float y) => y > 3.585f ? 0.16f : Mathf.Max(0f, RoundX + Mathf.Sqrt(Mathf.Max(0f, (Round + 0.29f) * (Round + 0.29f) - (y - Spring) * (y - Spring))));

        Shield(s, Depth, side, -0.3f, -1f);

        // Rough mortar first, over it the paint.
        Layer(0.165f, -0.462f, 0.05f, Render, Render.Times(0.62f));
        Layer(0f, -0.51f, 0f, Coat(mend).Stained("#7a7068", 0.45f).Times(0.8f), Chalk);
        void Layer(float shift, float z, float more, Paint face, Paint broken)
        {
            int columns = Mathf.CeilToInt(edge / step), rows = Mathf.CeilToInt((top - Spring) / step);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    float x0 = edge - (c + 1) * step, x1 = edge - c * step, y0 = Mathf.Lerp(Spring, top, r / (float)rows), y1 = Mathf.Lerp(Spring, top, (r + 1f) / rows);
                    if (x0 < 0.1f || x1 < Inner(y1)) continue;
                    Vector2[] corner = { H(x0, y0), H(x1, y0), H(x1, y1), H(x0, y1) };
                    float[] kept = corner.Select(p => Tear(p, side, seed + shift) + more).ToArray();
                    if (kept.All(k => k <= 0f)) continue;
                    var shape = new List<Vector2>();
                    var cut = new List<Vector2>();
                    for (int i = 0; i < 4; i++)
                    {
                        int next = (i + 1) % 4;
                        if (kept[i] > 0f) shape.Add(corner[i]);
                        if (kept[i] > 0f == kept[next] > 0f) continue;
                        Vector2 at = Vector2.Lerp(corner[i], corner[next], kept[i] / (kept[i] - kept[next]));
                        shape.Add(at);
                        cut.Add(at);
                    }
                    Vector2 middle = shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / shape.Count));
                    float Out(Vector2 p) => z - 0.007f * Stonework.Field(V(p.x, p.y, seed), 0.3f, 13);
                    // Dirty towards the tear, faded in stretches.
                    float tone = Mathf.Lerp(0.72f, 1.12f, Stonework.Field(V(middle.x, middle.y, seed), 0.45f, 14)) * Mathf.Lerp(0.72f, 1f, kept.Max() / 0.12f);
                    Flat(s, face.Times(tone), Vector3.back, shape.Select(p => V(side * p.x, p.y, Out(p))).ToArray());
                    if (cut.Count != 2) continue;
                    // The broken edge lies slanted, so that it catches the light.
                    Vector2 inwards = middle - (cut[0] + cut[1]) * 0.5f, slant = inwards.normalized * -0.012f;
                    Vector3 Deep(Vector2 p) => V(side * (p.x + slant.x), p.y + slant.y, z + 0.034f);
                    Flat(s, broken.Times(R(0.82f, 1.08f)), V(-side * inwards.x, -inwards.y, -0.02f), V(side * cut[0].x, cut[0].y, Out(cut[0])), V(side * cut[1].x, cut[1].y, Out(cut[1])), Deep(cut[1]), Deep(cut[0]));
                }
        }

        // Brick, with gaps through which it is only dark.
        const float high = 0.078f, wide = 0.22f;
        for (int r = 0; Spring + r * high < top - 0.02f; r++)
            for (int c = -1; c < 8; c++)
            {
                float y = Spring + r * high, x = edge - (c + r % 2 * 0.5f) * wide, from = Mathf.Max(x - wide + 0.006f, 0.1f), to = Mathf.Min(x - 0.006f, edge);
                var middle = H((from + to) / 2f, y + high / 2f);
                if (to - from < 0.03f || to < Inner(y + high) || Mathf.Min(Tear(middle, side, seed), Mathf.Min(Tear(H(from, middle.y), side, seed), Tear(H(to, middle.y), side, seed))) > 0.03f) continue;
                float inside = -Tear(middle, side, seed);
                if (inside > 0.09f && R(0f, 1f) < 0.42f) continue;
                bool isLoose = inside > 0.05f;
                float z = -0.44f + R(-0.012f, 0.018f) + (isLoose ? R(0f, 0.05f) : 0f), tilt = isLoose ? R(-7f, 7f) : R(-1f, 1f);
                Paint paint = (R(0f, 1f) < 0.12f ? Brick.Stained("#c9bda6", 0.5f) : Brick).Times(R(0.62f, 1.18f));
                Stub(s, paint, V(side * middle.x, Mathf.Min(middle.y, top - high / 2f), z), Turn(0f, R(-3f, 3f), tilt), H((to - from) / 2f, high / 2f - 0.006f), -0.31f - z);
            }

        // Laths over a part of it, most of them snapped.
        (Vector2 heart, float size) = side < 0f ? LeftHole : RightHole;
        for (int i = 0; i < 7; i++)
        {
            float y = heart.y - size * 0.62f + i * 0.062f + R(-0.006f, 0.006f), reach = size * 0.55f + R(0.12f, 0.3f), droop = R(-5f, 9f);
            Vector3 from = V(side * (edge - 0.01f), y, -0.468f), to = from + Turn(0f, 0f, side * droop) * V(-side * reach, 0f, -R(0f, 0.022f));
            if (Mathf.Max(from.y, to.y) < 3.76f) Bar(s, Lath.Times(R(0.7f, 1.15f)), from, to, Vector3.back, 0.015f, R(0.004f, 0.015f), 0.0035f);
        }
    }

    // A brick with only the faces that can be seen: its front looks along -z of its turn.
    static void Stub(Sculpt s, Paint paint, Vector3 front, Quaternion turn, Vector2 half, float deep)
    {
        Vector3 On(Vector2 c, float z) => front + turn * V(c.x * half.x, c.y * half.y, z);
        Vector2[] corner = { H(-1f, -1f), H(1f, -1f), H(1f, 1f), H(-1f, 1f) };
        Flat(s, paint, turn * Vector3.back, corner.Select(c => On(c, 0f)).ToArray());
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = corner[i], b = corner[(i + 1) % 4], away = (a + b) * 0.5f;
            Flat(s, paint.Times(0.75f), turn * V(away.x, away.y, 0f), On(a, 0f), On(b, 0f), On(b, deep), On(a, deep));
        }
    }

    // The torn end of the wall inside the opening: bricks of all lengths, and the dark between this room and the next.
    static void Teeth(Sculpt s)
    {
        const float high = 0.088f;
        foreach (float side in Sides)
            for (float along = 0.045f; along < ArchLength - 0.3f; along += high)
            {
                (Vector3 at, Vector3 away) = OnArch(side, along + high / 2f, 0f);
                float far = R(0f, 1f) < 0.16f ? R(0.09f, 0.12f) : R(0.012f, 0.07f);
                Paint paint = (R(0f, 1f) < 0.25f ? Block : Brick).Times(R(0.6f, 1.15f));
                // Its front looks to the neighbour.
                Quaternion turn = Quaternion.LookRotation(Vector3.back, Vector3.Cross(Vector3.back, away)) * Turn(R(-3f, 3f), 0f, R(-2.5f, 2.5f));
                Stub(s, paint, at + away * R(0.056f, 0.066f) + Vector3.back * far, turn, H(0.05f, high / 2f - R(0.003f, 0.008f)), 0.24f - far);
            }
    }

    // Beside the frame, where the leaf never comes.
    static void Rubble(Sculpt s)
    {
        foreach (float side in Sides)
        {
            float middle = side < 0f ? -1.4f : 1.41f;
            HallFurniture.Soft(s, Dust.Times(0.62f), 5, 13, (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, far = (1f - 0.98f * r) * (1f + 0.2f * Mathf.Sin(angle * 4f + side));
                return V(middle - Mathf.Cos(angle) * 0.125f * far, -0.008f + 0.05f * Mathf.Sin(r * Mathf.PI / 2f), -0.7f - Mathf.Sin(angle) * 0.13f * far);
            }, (r, c) => 0.8f + 0.25f * Mathf.Sin(c * 31f + r * 9f));
            for (int i = 0; i < 8; i++)
            {
                float size = R(0.007f, 0.02f) * (i % 7 == 0 ? 1.6f : 1f), far = R(0f, 1f);
                Grit(s, (i % 3 == 0 ? Brick : i % 3 == 1 ? Chalk : Block).Times(R(0.55f, 1f)), V(middle + R(-0.11f, 0.11f), 0.04f - 0.032f * far + size * 0.4f, -0.68f - 0.14f * far), size);
            }
            s.Box(Brick.Times(R(0.7f, 0.95f)), V(middle + side * 0.03f, 0.058f, -0.685f), V(0.06f, 0.03f, 0.045f), 0.008f, Turn(R(-12f, 12f), R(20f, 70f), R(8f, 20f)), 1);
            for (int i = 0; i < 5; i++)
            {
                float size = R(0.005f, 0.014f);
                Grit(s, (i % 2 == 0 ? Brick : Chalk).Times(R(0.5f, 0.9f)), V(side * R(1.1f, 1.18f), FloorTop + size * 0.3f, -R(0.03f, 0.4f)), size);
            }
        }
    }

    // One cloud of grit that falls as a whole, each grain from its own height.
    static Sculpt Falling()
    {
        var s = new Sculpt();
        for (int i = 0; i < 14; i++)
        {
            float side = i % 2 * 2f - 1f;
            Vector3 from = i % 4 < 2 ? V(side * R(1.27f, 1.46f), R(-0.1f, 0.5f), -R(0.66f, 0.72f)) : V(side * R(0.1f, 1.1f), R(-0.1f, 0.4f), -R(0.02f, 0.14f));
            Grit(s, (i % 3 == 0 ? Chalk : Dust).Times(R(0.7f, 1.1f)), from, R(0.0025f, 0.007f));
        }
        return s;
    }

    // ---- Tools of whoever keeps it together

    // A cord with open ends: those always lie in something.
    static void Cord(Sculpt s, Paint paint, Vector3[] path, Func<float, float> thick, int sides = 5)
    {
        Vector3 Along(int i) => (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
        Vector3 aside = Vector3.Cross(Along(0), Mathf.Abs(Along(0).y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        int first = s.Count;
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 along = Along(i);
            aside = (aside - along * Vector3.Dot(aside, along)).normalized;
            Vector3 up = Vector3.Cross(along, aside);
            for (int k = 0; k <= sides; k++)
            {
                float angle = 2f * Mathf.PI * k / sides;
                Vector3 outward = aside * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                s.Add(path[i] + outward * thick(i / (path.Length - 1f)), outward, paint.Times(0.92f + 0.16f * (i % 2)));
            }
        }
        for (int i = 0; i < path.Length - 1; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = first + i * (sides + 1) + k, b = a + sides + 1;
                s.Triangle(a, b, b + 1);
                s.Triangle(a, b + 1, a + 1);
            }
    }

    // Over a crack and into the wall on both sides.
    static void Stitch(Sculpt s, Paint paint, Vector3 a, Vector3 b, Vector3 face, float thick)
    {
        Vector3 up = face * (thick * 1.5f);
        Cord(s, paint, new[] { a - face * (thick * 2f), a + up * 0.55f, Vector3.Lerp(a, b, 0.3f) + up, Vector3.Lerp(a, b, 0.7f) + up, b + up * 0.55f, b - face * (thick * 2f) }, _ => thick, 4);
    }

    // A flat iron with its ends driven into the wall.
    static void Cramp(Sculpt s, Vector3 a, Vector3 b, Vector3 face, float wide)
    {
        Paint iron = (R(0f, 1f) < 0.35f ? Rust.Times(1.5f) : WornIron).Times(R(0.8f, 1.1f));
        Vector3 along = (b - a).normalized;
        Bar(s, iron, a, b, face, wide, wide * R(0.8f, 1f), 0.008f);
        foreach ((Vector3 end, float way) in new[] { (a, -1f), (b, 1f) })
        {
            Bar(s, iron, end + along * (way * -0.004f) + face * 0.007f, end + along * (way * 0.012f) - face * 0.075f, along * way, wide * 0.98f, wide * 0.7f, 0.008f);
            Rivet(s, Iron, end - along * (way * 0.035f) + face * 0.007f, face, 0.011f);
        }
    }

    // Driven in with a hammer: its head is split and stands out.
    static void Wedge(Sculpt s, Vector3 tip, Vector3 head, Vector3 flat, float wide, float thick)
    {
        Vector3 along = (head - tip).normalized, across = Vector3.Cross(along, flat).normalized;
        Paint paint = Pine.Times(R(0.75f, 1.1f));
        Vector3 At(float t, float x, float y, float more = 0f) => Vector3.Lerp(tip, head, t) + along * more + across * (x * wide) + flat * (y * Mathf.Lerp(0.003f, thick, t));
        const float crown = 0.006f, less = 0.8f;
        foreach (float k in Sides)
        {
            Flat(s, paint, flat * k, At(0f, -1f, k), At(0f, 1f, k), At(1f, 1f, k), At(1f, -1f, k));
            Flat(s, paint.Times(0.8f), across * k, At(0f, k, -1f), At(0f, k, 1f), At(1f, k, 1f), At(1f, k, -1f));
            Flat(s, paint.Times(1.1f), along + flat * k, At(1f, -1f, k), At(1f, 1f, k), At(1f, less, k * less, crown), At(1f, -less, k * less, crown));
            Flat(s, paint.Times(1.1f), along + across * k, At(1f, k, -1f), At(1f, k, 1f), At(1f, k * less, less, crown), At(1f, k * less, -less, crown));
        }
        Flat(s, paint.Times(1.25f), along, At(1f, -less, -less, crown), At(1f, less, -less, crown), At(1f, less, less, crown), At(1f, -less, less, crown));
    }

    // On its own right side of the opening, this far in front of the stones.
    static Vector3 OnJamb(float along, float z, float thick)
    {
        (Vector3 at, Vector3 away) = OnArch(1f, along, 0f);
        return at - away * thick + Vector3.forward * z;
    }

    static Vector3 IntoOpening(float along) => -OnArch(1f, along, 0f).away;

    static Vector3 OnFace(float side, float along, float away, float z) => OnArch(side, along, away).at + Vector3.forward * z;

    // Lines from point to point.
    static readonly Dictionary<char, Vector2[][]> Letters = new Dictionary<char, Vector2[][]>
    {
        ['M'] = new[] { new[] { H(0f, 0f), H(0f, 1f), H(0.4f, 0.35f), H(0.8f, 1f), H(0.8f, 0f) } },
        ['I'] = new[] { new[] { H(0.06f, 0f), H(0.06f, 1f) } },
        ['N'] = new[] { new[] { H(0f, 0f), H(0f, 1f), H(0.6f, 0f), H(0.6f, 1f) } },
        ['D'] = new[] { new[] { H(0f, 0f), H(0f, 1f), H(0.38f, 0.94f), H(0.6f, 0.68f), H(0.6f, 0.32f), H(0.38f, 0.06f), H(0f, 0f) } },
        ['T'] = new[] { new[] { H(0f, 1f), H(0.64f, 1f) }, new[] { H(0.32f, 1f), H(0.32f, 0f) } },
        ['H'] = new[] { new[] { H(0f, 0f), H(0f, 1f) }, new[] { H(0.6f, 0f), H(0.6f, 1f) }, new[] { H(0f, 0.52f), H(0.6f, 0.52f) } },
        ['E'] = new[] { new[] { H(0.54f, 1f), H(0f, 1f), H(0f, 0f), H(0.54f, 0f) }, new[] { H(0f, 0.52f), H(0.44f, 0.52f) } },
        ['J'] = new[] { new[] { H(0.5f, 1f), H(0.5f, 0.25f), H(0.34f, 0.02f), H(0.14f, 0.04f), H(0.02f, 0.26f) } },
        ['O'] = new[] { new[] { H(0.2f, 0f), H(0f, 0.28f), H(0f, 0.72f), H(0.2f, 1f), H(0.46f, 1f), H(0.66f, 0.72f), H(0.66f, 0.28f), H(0.46f, 0f), H(0.2f, 0f) } },
    };

    // The host is polite about it.
    static void JoinPlate(Sculpt s, Vector3 at, float tilt)
    {
        Quaternion turn = Turn(0f, 0f, tilt) * Turn(0f, 180f, 0f);
        Vector2[] shape = { H(-0.082f, -0.075f), H(-0.07f, -0.087f), H(0.07f, -0.087f), H(0.082f, -0.075f), H(0.082f, 0.075f), H(0.07f, 0.087f), H(-0.07f, 0.087f), H(-0.082f, 0.075f) };
        Carved(s, Gold, at, turn, shape, -0.004f, 0.008f, 0.004f);
        Carved(s, Enamel, at, turn, shape.Select(p => p * 0.9f).ToArray(), 0.002f, 0.0105f, 0.002f);
        string[] lines = { "MIND", "THE", "JOIN" };
        for (int i = 0; i < lines.Length; i++)
        {
            float high = i == 1 ? 0.022f : 0.036f, gap = high * 0.32f;
            float Wide(char c) => Letters[c].Max(line => line.Max(p => p.x)) * high;
            float x = -(lines[i].Sum(c => Wide(c) + gap) - gap) / 2f, y = new[] { 0.026f, -0.01f, -0.062f }[i], lift = 0.0112f;
            foreach (char letter in lines[i])
            {
                foreach (Vector2[] line in Letters[letter])
                    for (int k = 0; k < line.Length - 1; k++, lift += 0.00012f)
                    {
                        // Its own right is the left of whoever reads it.
                        Vector3 On(Vector2 p) => at + turn * V(-(x + p.x * high), y + p.y * high, lift);
                        Vector3 a = On(line[k]), b = On(line[k + 1]), along = (b - a).normalized * 0.0022f, across = Vector3.Cross(along, Vector3.back);
                        Flat(s, Ink, Vector3.back, a - along + across, b + along + across, b + along - across, a - along - across);
                    }
                x += Wide(letter) + gap;
            }
        }
        foreach (float way in Sides) Rivet(s, WornIron, at + turn * V(way * 0.066f, 0.071f, 0.0105f), Vector3.back, 0.006f);
    }

    // ---- 1: iron. As a mason does it, and he was in a hurry.

    static void Cramps(Sculpt s, Sculpt loose)
    {
        foreach ((float side, float a, float b) in new[] { (1f, 1.88f, 2.2f), (-1f, 2.36f, 2.72f), (1f, 3f, 3.3f) })
            Cramp(s, OnFace(side, a, 0.235f, -0.622f), OnFace(side, b, 0.25f, -0.62f), Vector3.back, 0.024f);
        Cramp(s, V(0.72f, 3.42f, -0.52f), V(1.38f, 3.62f, -0.525f), Vector3.back, 0.027f);
        Cramp(s, V(1f, 3.05f, -0.522f), V(1.47f, 2.74f, -0.52f), Vector3.back, 0.027f);
        Cramp(s, V(-0.78f, 3.62f, -0.52f), V(-1.4f, 3.34f, -0.52f), Vector3.back, 0.027f);
        // Through the opening into the room behind it.
        foreach (float along in new[] { 0.42f, 1f, 1.72f, 2.4f, 3.05f }) Cramp(s, OnJamb(along, -0.27f, 0.006f), OnJamb(along + R(-0.05f, 0.05f), 0.2f, 0.006f), IntoOpening(along), 0.026f);
        JoinPlate(s, V(-1.375f, 1.56f, -0.608f), 3f);
        // One came off and hangs by its last nail.
        Vector3 nail = V(1.16f, 3.22f, -0.54f) - LooseAt;
        Bar(loose, Rust.Times(1.5f), nail, nail + V(0.05f, -0.3f, -0.012f), Vector3.back, 0.02f, 0.017f, 0.007f);
        Rivet(loose, Iron, nail + V(0.005f, -0.025f, -0.007f), Vector3.back, 0.013f);
    }

    // ---- 2: wood. The host has propped it up until the mason comes.

    static void Props(Sculpt s, Sculpt loose)
    {
        // Short posts between the arch and the top of the hole, each on two wedges.
        foreach ((float x, float low, float lean) in new[] { (1.36f, 2.75f, 2.5f), (0.98f, 3.17f, -3f), (-1.2f, 2.93f, -2f) })
        {
            Vector3 foot = V(x, low, -0.565f), top = V(x + 0.014f * lean, 3.71f, -0.56f);
            s.Beam(Pine.Times(R(0.8f, 1.05f)), foot, top, 0.042f, 0.042f);
            s.Box(OldOak.Times(1.2f), V(Mathf.Clamp(top.x, -1.34f, 1.34f), 3.737f, -0.56f), V(0.14f, 0.026f, 0.062f), 0.006f, Turn(0f, 0f, lean), 1);
            Wedge(s, foot + V(-0.07f, -0.012f, 0f), foot + V(0.1f, -0.022f, 0f), Vector3.up, 0.036f, 0.018f);
            Wedge(s, foot + V(0.07f, -0.05f, 0f), foot + V(-0.1f, -0.042f, 0f), Vector3.up, 0.036f, 0.018f);
        }
        s.Beam(Pine.Times(0.8f), V(0.95f, 3.62f, -0.619f), V(1.4f, 3.06f, -0.619f), 0.034f, 0.011f);
        foreach (Vector3 nail in new[] { V(0.968f, 3.6f, -0.629f), V(1.38f, 3.085f, -0.629f), V(0.985f, 3.577f, -0.629f) }) Rivet(s, Iron, nail, Vector3.back, 0.007f);
        // In every joint that opened.
        foreach ((float side, float along) in new[] { (1f, 2f), (1f, 2.52f), (-1f, 2.52f), (-1f, 3.04f), (1f, 3.04f), (1f, 1.2f) })
        {
            Vector3 at = OnFace(side, along, 0.24f, -0.55f);
            Wedge(s, at, at + V(0f, 0.004f, -0.1f), (OnArch(side, along + 0.01f, 0f).at - OnArch(side, along, 0f).at).normalized, 0.032f, 0.013f);
        }
        foreach (float along in new[] { 0.3f, 0.86f, 1.45f, 2.1f, 2.75f }) Wedge(s, OnJamb(along, 0.07f, -0.012f), OnJamb(along + 0.01f, -0.11f, 0.006f), IntoOpening(along), 0.034f, 0.012f);
        // Boards over the crack, with too many nails.
        foreach (float along in new[] { 0.6f, 1.2f, 2.42f })
        {
            Vector3 a = OnJamb(along, -0.3f, 0.009f), b = OnJamb(along + R(-0.04f, 0.04f), 0.18f, 0.009f), into = IntoOpening(along);
            Bar(s, Pine.Times(R(0.75f, 1.05f)), a, b, into, 0.052f, 0.05f, 0.009f);
            foreach (float t in new[] { 0.07f, 0.13f, 0.86f, 0.94f }) Rivet(s, Iron, Vector3.Lerp(a, b, t) + into * 0.008f + Vector3.up * R(-0.025f, 0.025f), into, 0.006f);
        }
        JoinPlate(s, V(-1.375f, 1.56f, -0.608f), -5f);
        // A spare wedge on a string.
        Vector3 hook = V(1.12f, 3.02f, -0.64f) - LooseAt;
        Cord(loose, Rope, Bent(hook + V(0f, 0.02f, 0.06f), hook, hook + V(0.006f, -0.1f, -0.004f), hook + V(0f, -0.24f, -0.005f)), _ => 0.0035f);
        Wedge(loose, hook + V(0.004f, -0.39f, -0.006f), hook + V(0f, -0.23f, -0.005f), Vector3.right, 0.026f, 0.017f);
    }

    // ---- 3: thread. Whoever did this had only learned to mend clothes.

    static void Sews(Sculpt s, Sculpt loose)
    {
        for (int i = 0; i < 17; i++)
        {
            float along = 0.3f + i * 0.2f;
            Stitch(s, (i % 6 == 4 ? RedThread : Rope).Times(R(0.85f, 1.1f)), OnJamb(along - 0.045f, -R(0.2f, 0.23f), 0.002f), OnJamb(along + 0.045f, R(0.13f, 0.16f), 0.002f), IntoOpening(along), 0.0105f);
        }
        foreach ((float side, float a) in new[] { (1f, 2f), (1f, 2.13f), (1f, 2.26f), (1f, 2.39f), (-1f, 3.1f), (-1f, 2.98f), (-1f, 2.52f) })
            Stitch(s, Rope.Times(R(0.85f, 1.1f)), OnFace(side, a, 0.17f, -0.607f), OnFace(side, a + 0.06f, 0.43f, -0.55f), Vector3.back, 0.0115f);
        Patch(s, 1f, H(1.2f, 3.32f), 0.22f, Paint.Of("#4d5a4a", 0.06f).With(Pattern.Cloth, "#2d372d", 0.8f));
        Patch(s, -1f, H(1.1f, 3.42f), 0.17f, Linen.Times(0.8f));
        Skirting(s);
        // The needle still hangs on its thread.
        Vector3 from = V(1.12f, 2.99f, -0.575f) - LooseAt, end = from + V(0.05f, -0.42f, -0.06f);
        Cord(loose, RedThread.Times(1.5f), Bent(from, from + V(-0.02f, -0.14f, -0.06f), from + V(0.03f, -0.3f, -0.06f), end), _ => 0.0045f);
        Cord(loose, Lead.Times(1.4f), new[] { end + V(0f, 0.012f, 0f), end + V(0.004f, -0.06f, 0f), end + V(0.012f, -0.17f, 0f) }, t => Mathf.Lerp(0.006f, 0.0008f, t * t), 6);
    }

    // A piece of a blanket over the hole, cut without a ruler.
    static void Patch(Sculpt s, float side, Vector2 at, float half, Paint cloth)
    {
        Vector3 Rim(float t)
        {
            float angle = t * 2f * Mathf.PI, big = half / Mathf.Max(Mathf.Abs(Mathf.Cos(angle)), Mathf.Abs(Mathf.Sin(angle)));
            return Turn(0f, 0f, 11f * side) * (V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (Mathf.Min(big, half * 1.27f) * (1f + 0.06f * Mathf.Sin(angle * 5f + side))));
        }
        HallFurniture.Soft(s, cloth, 5, 25, (r, c) =>
        {
            // The outline goes the other way round on the other side, so that it keeps looking into the room.
            Vector3 p = Rim(side > 0f ? c : 1f - c) * (1f - 0.98f * r);
            return V(side * (at.x + p.x), at.y + p.y, -0.522f - 0.03f * Mathf.Sin(r * Mathf.PI / 2f) - 0.007f * Mathf.Sin(p.x * 34f + p.y * 21f) * r);
        }, (r, c) => r < 0.1f ? 0.7f : 0.95f + 0.12f * Mathf.Sin(c * 12f * Mathf.PI + r * 6f));
        for (int i = 0; i < 11; i++)
        {
            Vector3 p = Rim((i + 0.4f) / 11f), inner = p * 0.8f, outer = p * 1.14f;
            if (at.y + outer.y > 3.78f || at.x + outer.x > 1.49f) outer = p * 0.99f;
            Stitch(s, RedThread.Times(1.5f), V(side * (at.x + inner.x), at.y + inner.y, -0.522f), V(side * (at.x + outer.x), at.y + outer.y, -0.508f), Vector3.back, 0.0055f);
        }
    }

    // Two skirtings of two houses. They do not meet, and are laced together where they should.
    static void Skirting(Sculpt s)
    {
        void Board(Paint paint, float z0, float z1, float high, float thick, float lift)
        {
            Vector2[] profile = { H(0f, 0f), H(-thick, 0f), H(-thick, high * 0.7f), H(-thick * 0.55f, high * 0.78f), H(-thick * 0.55f, high * 0.94f), H(-thick * 0.2f, high), H(0f, high) };
            Vector3 At(Vector2 p, float z) => V(Half + 0.004f + p.x, FloorTop + lift + p.y, z);
            for (int i = 1; i < profile.Length - 1; i++) Flat(s, paint, V(-1f, i > 1 ? 0.6f : 0f, 0f), At(profile[i], z0), At(profile[i + 1], z0), At(profile[i + 1], z1), At(profile[i], z1));
            foreach ((float z, Vector3 way) in new[] { (z0, Vector3.back), (z1, Vector3.forward) }) Flat(s, paint.Times(0.6f), way, profile.Select(p => At(p, z)).ToArray());
        }
        Board(OldOak, -0.47f, -0.13f, 0.2f, 0.022f, -0.01f);
        Board(Paint.Of("#8f9c86", 0.25f), -0.105f, 0.26f, 0.155f, 0.02f, 0.004f);
        for (int i = 0; i < 3; i++) Stitch(s, Rope, V(Half - 0.02f, FloorTop + 0.035f + i * 0.042f, -0.165f), V(Half - 0.018f, FloorTop + 0.045f + i * 0.042f, -0.07f), Vector3.left, 0.0055f);
    }

    // ---- 4: roots. They came along from outside, and hold on better than anything the host tried.

    static void Roots(Sculpt s, Sculpt loose)
    {
        void Grow(float side, float thick, float wild, params Vector3[] points)
        {
            Vector3[] path = Bent(points.Select(p => V(side * p.x, p.y, p.z)).ToArray());
            float shift = R(0f, 9f);
            for (int i = 1; i < path.Length - 1; i++) path[i] += V(Mathf.Sin(i * 1.7f + shift), Mathf.Sin(i * 2.3f + shift * 2f), -0.3f * Mathf.Abs(Mathf.Sin(i * 1.1f + shift))) * (wild * thick);
            Cord(s, RootBark.Times(R(0.8f, 1.2f)), path, t => Mathf.Lerp(thick, thick * 0.16f, Mathf.Pow(t, 1.3f)) * (1f + 0.13f * Mathf.Sin(t * 37f + shift)), thick > 0.02f ? 6 : 4);
        }
        Vector3 On(float along, float away, float z) => OnFace(1f, along, away, z);
        // Out of the hole, over the hood and along the stones.
        Grow(1f, 0.05f, 0.35f, V(1.36f, 3.6f, -0.4f), V(1.2f, 3.42f, -0.5f), On(2.95f, 0.5f, -0.57f), On(2.7f, 0.33f, -0.66f), On(2.35f, 0.21f, -0.635f), On(2.02f, 0.3f, -0.65f), On(1.86f, 0.24f, -0.625f), On(1.8f, 0.17f, -0.612f));
        Grow(1f, 0.034f, 0.4f, V(1.1f, 3.66f, -0.4f), V(0.96f, 3.56f, -0.52f), V(0.76f, 3.42f, -0.6f), On(3.5f, 0.3f, -0.66f), On(3.3f, 0.16f, -0.625f), On(3.02f, 0.13f, -0.62f), On(2.82f, 0.19f, -0.612f));
        Grow(1f, 0.028f, 0.5f, V(1.44f, 3.34f, -0.42f), V(1.42f, 3.1f, -0.53f), V(1.46f, 2.8f, -0.545f), V(1.43f, 2.45f, -0.55f), V(1.47f, 2.1f, -0.55f), V(1.5f, 1.86f, -0.545f));
        Grow(1f, 0.019f, 0.6f, V(1.3f, 3.2f, -0.44f), V(1.22f, 3f, -0.545f), V(1.29f, 2.82f, -0.55f), V(1.24f, 2.68f, -0.59f), V(1.32f, 2.56f, -0.585f));
        Grow(1f, 0.016f, 0.8f, V(1.2f, 3.48f, -0.46f), V(1.36f, 3.5f, -0.53f), V(1.42f, 3.62f, -0.53f), V(1.33f, 3.72f, -0.525f));
        Grow(-1f, 0.036f, 0.4f, V(1.16f, 3.56f, -0.4f), V(1.02f, 3.44f, -0.52f), On(3.12f, 0.45f, -0.6f), On(2.95f, 0.28f, -0.645f), On(2.6f, 0.16f, -0.622f), On(2.4f, 0.24f, -0.618f), On(2.2f, 0.17f, -0.61f));
        Grow(-1f, 0.022f, 0.5f, V(1.26f, 3.4f, -0.42f), V(1.36f, 3.14f, -0.53f), V(1.4f, 2.86f, -0.54f), V(1.46f, 2.5f, -0.545f), V(1.44f, 2.24f, -0.55f));
        Grow(-1f, 0.015f, 0.7f, V(1f, 3.44f, -0.46f), V(0.8f, 3.58f, -0.525f), V(0.62f, 3.6f, -0.53f), V(0.5f, 3.7f, -0.52f));
        // Through the crack, from one room into the other.
        for (int i = 0; i < 8; i++)
        {
            float along = 0.34f + i * 0.4f + R(-0.06f, 0.06f), climb = R(0.15f, 0.34f) * (i % 2 * 2 - 1), thick = R(0.009f, 0.018f), end = i % 2 == 0 ? 0.21f : -0.4f;
            Vector3[] path = Enumerable.Range(0, 8).Select(k => k / 7f).Select(t => OnJamb(Mathf.Clamp(along + climb * t + 0.03f * Mathf.Sin(t * 9f + i), 0.06f, 3.5f), Mathf.Lerp(-0.03f, end, t), t == 0f ? -0.05f : 0.006f + 0.004f * Mathf.Sin(t * 8f))).ToArray();
            Cord(s, RootBark.Times(R(0.75f, 1.1f)), path, t => thick * (1f - 0.85f * t), 4);
        }
        // Tied up neatly by the host.
        foreach ((float along, float away) in new[] { (2.28f, 0.222f), (2.6f, 0.29f) })
        {
            Vector3 heart = On(along, away, -0.64f), way = (OnArch(1f, along + 0.01f, 0f).at - OnArch(1f, along, 0f).at).normalized;
            for (int k = 0; k < 3; k++) Ring(s, Rope.Times(R(0.85f, 1.1f)), heart + way * (k * 0.013f), Quaternion.FromToRotation(Vector3.up, way), 0.05f, 0.05f, 0.0065f, 10, 4);
        }
        // Thin ends hang into the light.
        for (int i = 0; i < 3; i++)
        {
            Vector3 from = V(1.02f + i * 0.09f, 3f - i * 0.12f, -R(0.585f, 0.605f)) - LooseAt;
            float far = R(0.16f, 0.34f);
            Cord(loose, RootBark.Times(R(0.7f, 1.05f)), Bent(from, from + V(R(-0.02f, 0.02f), -far * 0.35f, -0.06f), from + V(R(-0.03f, 0.03f), -far * 0.7f, -0.055f), from + V(R(-0.04f, 0.04f), -far, -0.05f)), t => 0.0065f * (1f - 0.8f * t), 4);
        }
    }

    // ---- 5: pipes and wires that once went somewhere. A cold light comes through where they were.

    static void Pipes(Sculpt s, Sculpt loose)
    {
        Glimmer(s);
        void Pipe(Paint paint, float thick, params Vector3[] points) => Cord(s, paint, Bent(points), _ => thick, 6);
        // Lead, down beside the arch into the floor.
        Pipe(Lead, 0.024f, V(1.28f, 3.42f, -0.4f), V(1.33f, 3.38f, -0.52f), V(1.42f, 3.24f, -0.565f), V(1.462f, 2.9f, -0.58f), V(1.505f, 2.3f, -0.638f), V(1.528f, 1.75f, -0.65f), V(1.528f, 1.2f, -0.648f), V(1.53f, 0.6f, -0.648f), V(1.528f, 0f, -0.648f));
        foreach (float y in new[] { 1.28f, 0.4f }) s.Lathe(Lead.Times(0.8f), V(1.529f, y, -0.648f), Vector3.up, 10, H(0.024f, 0f), H(0.035f, 0.004f), H(0.035f, 0.04f), H(0.024f, 0.044f));
        // Copper, bent over the arch and broken. The two ends do not fit, so they were bandaged.
        Pipe(Copper, 0.017f, V(1.06f, 3.6f, -0.4f), V(1f, 3.52f, -0.53f), V(0.85f, 3.36f, -0.655f), V(0.98f, 3.17f, -0.66f), V(1.13f, 2.96f, -0.66f), V(1.19f, 2.85f, -0.66f));
        Pipe(Copper.Times(0.8f), 0.02f, V(1.2f, 2.83f, -0.655f), V(1.27f, 2.67f, -0.655f), V(1.36f, 2.44f, -0.655f), V(1.43f, 2.2f, -0.64f), V(1.44f, 2.05f, -0.6f), V(1.44f, 2f, -0.5f));
        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f, wide = 0.023f + 0.006f * Mathf.Sin(t * Mathf.PI);
            Ring(s, Linen.Times(R(0.75f, 1.05f)), Vector3.Lerp(V(1.155f, 2.915f, -0.658f), V(1.238f, 2.745f, -0.656f), t), Quaternion.FromToRotation(Vector3.up, V(0.083f, -0.17f, 0f)) * Turn(R(-14f, 14f), 0f, R(-14f, 14f)), wide, wide, 0.013f, 8, 4);
        }
        // Wires over the left shoulder, tied where they were in the way.
        for (int i = 0; i < 3; i++)
        {
            float x = i * 0.02f, sag = R(0f, 0.03f);
            Cord(s, (i == 1 ? RedThread : i == 2 ? Linen.Times(0.7f) : Rubber).Times(R(0.9f, 1.2f)), Bent(V(x - 1.16f, 3.52f, -0.42f), V(x - 1.1f, 3.44f - sag, -0.53f), V(x - 1.18f, 3.2f - sag, -0.55f), V(x - 1.33f, 2.9f, -0.545f), V(x - 1.415f, 2.55f, -0.548f), V(x - 1.46f, 2.24f, -0.545f), V(x - 1.475f, 1.98f, -0.545f), V(x - 1.48f, 1.8f, -0.48f)), _ => 0.0085f, 4);
        }
        foreach (Vector3 at in new[] { V(-1.305f, 2.9f, -0.545f), V(-1.39f, 2.55f, -0.547f), V(-1.437f, 2.2f, -0.546f) })
            Ring(s, Rope, at, Turn(0f, 0f, 14f), 0.042f, 0.022f, 0.008f, 10, 4);
        // Through the crack to the neighbour.
        foreach ((float along, float thick) in new[] { (0.5f, 0.009f), (0.56f, 0.009f), (1.36f, 0.017f), (2.3f, 0.009f) })
            Cord(s, thick > 0.01f ? Copper : Rubber.Times(1.3f), Bent(OnJamb(along, -0.4f, -0.03f), OnJamb(along, -0.34f, thick + 0.003f), OnJamb(along + R(-0.03f, 0.03f), -0.08f, thick + 0.006f), OnJamb(along + 0.01f, 0.18f, thick + 0.003f), OnJamb(along, 0.25f, -0.03f)), _ => thick, 5);
        // One that was never tied to anything.
        Vector3 from = V(1.14f, 3.05f, -0.56f) - LooseAt, end = from + V(0.03f, -0.43f, -0.14f);
        Cord(loose, Rubber.Times(1.2f), Bent(from, from + V(0.03f, -0.06f, -0.12f), from + V(-0.02f, -0.28f, -0.13f), end), _ => 0.0075f);
        foreach (float way in Sides) Cord(loose, Copper.Times(1.6f), new[] { end + V(0f, 0.005f, 0f), end + V(way * 0.008f, -0.025f, -0.002f), end + V(way * 0.02f, -0.045f, 0f) }, _ => 0.0022f, 4);
    }

    // Through a crack between the bricks on the right: a jagged line of light from a place that is not here.
    static void Glimmer(Sculpt s)
    {
        const int pieces = 9;
        Vector3 Edge(int i, float way)
        {
            float t = i / (float)pieces, open = 0.024f * Mathf.Sin(t * Mathf.PI) + 0.001f;
            return V(RightHole.at.x + 0.04f + (t - 0.5f) * 0.26f + 0.03f * Mathf.Sin(i * 2.4f) + way * open * (1f + 0.4f * Mathf.Sin(i * 3.7f + way)), RightHole.at.y + (t - 0.5f) * RightHole.size * 1.7f, -0.463f);
        }
        for (int i = 0; i < pieces; i++)
        {
            Flat(s, ColdLight, Vector3.back, Edge(i, -1f), Edge(i, 1f), Edge(i + 1, 1f), Edge(i + 1, -1f));
            // The edges of the crack catch it.
            foreach (float way in Sides)
            {
                Vector3 Lip(int k) => Edge(k, way) + V(way * 0.016f, 0f, -0.012f);
                Vector3 Far(int k) => Edge(k, way) + V(way * 0.05f, 0f, 0.02f);
                Flat(s, Paint.Of("#8a98a6", 0.05f, 0f, 0.22f), V(-way, 0f, -0.6f), Edge(i, way), Edge(i + 1, way), Lip(i + 1), Lip(i));
                Flat(s, Brick.Times(0.8f), V(way * 0.5f, 0f, -1f), Lip(i), Lip(i + 1), Far(i + 1), Far(i));
            }
        }
        // And along the seam itself.
        const float step = 0.11f;
        for (int i = 0; i < 26; i++)
        {
            float a = 0.5f + i * step, b = a + step, wide = 0.004f + 0.007f * Stonework.Own(V(i, 1f, 0f), 5);
            Vector3 On(float along, float z) => OnJamb(along, -0.012f - z, -0.055f);
            Flat(s, ColdLight.Times(0.55f), IntoOpening(a), On(a, 0f), On(b, 0f), On(b, wide), On(a, wide));
        }
    }
}
