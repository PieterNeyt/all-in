using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The stair from the low door under the stairs of the hall down to the witch room, in places of that room: it comes down along -z.
// At the top it is the stone of the hall, at the bottom that of the cellar, and nowhere a line where the one ends.
public static class RitualStair
{
    public const string DoorwayName = "Low doorway";
    // The inside: half as wide, and as high above the ground everywhere. Two people go down beside each other, also with a body on a shoulder.
    public const float Half = 1.2f, Head = 2.95f;
    const int Steps = 32;
    const float Going = 0.28f, Rise = RitualRoom.Deep / Steps, Spring = 1.95f, Landing = 1.1f, LeafIn = 0.605f, Flush = 0.007f;
    // Where the wall of the room ends, where the last step lies, and the outer face of the wall under the stairs of the hall.
    public const float From = RitualRoom.MiddleZ + RitualRoom.Far + RitualRoom.DoorThick, To = From + Steps * Going, Port = To + Landing;

    public static readonly Arch Section = new Arch(0f, Half, 0f, Spring, Head);

    // The ground below everything that runs along: the corners in which the steps lie.
    public static float Level(float z) => Mathf.Clamp((z - From) / Going * Rise, 0f, RitualRoom.Deep);

    // Low on the one wall and then on the other, all the way down.
    static readonly (float side, float z)[] Torches = { (1f, 8.3f), (-1f, 5.6f), (1f, 2.9f) };
    static Vector3 TorchAt((float side, float z) torch, float away) => V(torch.side * (Half - away), Level(torch.z) + 1.4f, torch.z);

    public static IEnumerable<RoomPlan.Spot> TorchThings() => Torches.Select(t => new RoomPlan.Spot(RitualThings.TorchName, TorchAt(t, 0f), t.side > 0f ? 270f : 90f));
    public static IEnumerable<RoomPlan.Lamp> TorchLamps() => Torches.Select((t, i) => new RoomPlan.Lamp($"Stair torch {i}", "#ff8f3c", TorchAt(t, 0.25f) + Vector3.up * 0.4f, 7f, 10f));

    // ---- Solids

    public static IEnumerable<RoomPlan.Box> Solids()
    {
        const float deep = RitualRoom.Deep, wall = 0.35f, start = From - Going / 2f, end = To - Going / 2f;
        float angle = Mathf.Atan2(deep, end - start) * Mathf.Rad2Deg, length = H(deep, end - start).magnitude;
        Vector3 up = Quaternion.Euler(-angle, 0f, 0f) * Vector3.up, middle = V(0f, deep / 2f, (start + end) / 2f);
        yield return new RoomPlan.Box("Stair", middle - up * 0.15f, V(2f * (Half + wall), 0.3f, length), V(-angle, 0f, 0f));
        yield return new RoomPlan.Box("Stair head", V(0f, deep - 0.15f, (end + Port) / 2f), V(2f * (Half + wall), 0.3f, Port - end));
        yield return new RoomPlan.Box("Stair vault", middle + V(0f, Head + 0.12f, 0f), V(2f * (Half + wall), 0.16f, length), V(-angle, 0f, 0f));
        yield return new RoomPlan.Box("Stair vault", V(0f, deep + Head + 0.1f, (end + Port) / 2f), V(2f * (Half + wall), 0.16f, Port - end));
        yield return new RoomPlan.Box("Low lintel", V(0f, deep + (Hall.LowHigh + Head) / 2f, Port - 0.45f), V(2f * Half, Head - Hall.LowHigh, 0.1f));
        // Never higher than the vault: above it are the stairs of the hall.
        const int pieces = 8;
        const float whole = Port - From + RitualRoom.DoorThick;
        for (int i = 0; i < pieces; i++)
        {
            float a = From - RitualRoom.DoorThick + whole * i / pieces, b = a + whole / pieces, low = Level(a) - 0.3f, high = Level(b) + Head + 0.1f;
            foreach (float side in Sides) yield return new RoomPlan.Box("Stair wall", V(side * (Half + wall / 2f), (low + high) / 2f, (a + b) / 2f), V(wall, high - low, b - a));
        }
    }

    // ---- What is seen

    public static Sculpt Ground()
    {
        var s = new Sculpt();
        for (int i = 0; i < Steps; i++)
        {
            // Three slabs beside each other, and the joints never above those of the step below.
            float[] ends = { -Half - 0.02f, R(-0.62f, -0.2f), R(0.2f, 0.62f), Half + 0.02f };
            var f = new WallFace(V(0f, (i + 1) * Rise, From + i * Going), Vector3.right, Vector3.forward, Vector3.up);
            for (int k = 1; k < ends.Length; k++)
                Block(s, Hall.LowFlag.Times(R(0.82f, 1.05f)), f, ends[k - 1] + 0.004f, ends[k] - 0.004f, 0f, Going + 0.02f, -Rise - 0.03f, i == Steps - 1 ? Flush : R(-0.007f, 0.002f), 0.017f);
        }
        // Level with the hall, and the last stone is the first one that lies there.
        var head = new WallFace(V(0f, RitualRoom.Deep, To), Vector3.right, Vector3.forward, Vector3.up);
        Flat(s, Hall.LowFlag.Times(0.3f), head, -Half, Half, 0f, Landing, -0.02f);
        foreach (float side in Sides) Block(s, Hall.LowFlag.Times(R(0.93f, 1.03f)), head, side < 0f ? -Half - 0.02f : 0.138f, side < 0f ? 0.13f : Half + 0.02f, 0.025f, Landing - 0.505f, -0.03f, Flush, 0.008f);
        Flat(s, Hall.LowFlag, head, -Half, Half, Landing - 0.5f, Landing, Flush);
        // The threshold of the room below.
        var foot = new WallFace(V(0f, 0f, From - RitualRoom.DoorThick), Vector3.right, Vector3.forward, Vector3.up);
        Flat(s, Hall.LowFlag.Times(0.3f), foot, -Half, Half, -0.05f, RitualRoom.DoorThick, -0.02f);
        foreach (float side in Sides) Block(s, Hall.LowFlag.Times(R(0.85f, 1f)), foot, side < 0f ? -Half - 0.02f : 0.024f, side < 0f ? 0.016f : Half + 0.02f, 0f, RitualRoom.DoorThick, -0.03f, 0.004f, 0.014f);
        return s;
    }

    public static Sculpt Shell()
    {
        var s = new Sculpt();
        const float start = From - RitualRoom.DoorThick, whole = Port - start;
        // Courses that go down with the steps. Every stone is slanted like the stair.
        foreach (float side in Sides)
        {
            var f = new WallFace(V(side * Half, 0f, start), Vector3.forward, V(-side, 0f, 0f));
            Vector2 At(float u, float up) => H(u, Level(start + u) + up);
            Vector3 Behind(float u, float up) => f.At(u, Level(start + u) + up, -0.03f);
            float[] bends = { 0f, From - start, To - start, whole };
            for (int i = 1; i < bends.Length; i++)
            {
                float a = bends[i - 1], b = bends[i];
                Flat(s, Hall.LowStone.Times(0.25f), f.Out, Behind(a, -0.25f), Behind(b, -0.25f), Behind(b, Spring + 0.03f), Behind(a, Spring + 0.03f));
                const int rows = 5;
                for (int r = 0; r < rows; r++)
                {
                    float low = r == 0 ? -0.2f : Spring * r / rows + 0.005f, high = Spring * (r + 1f) / rows - 0.005f;
                    for (float u = a, next; u < b - 0.001f; u = next)
                    {
                        next = u + R(0.34f, 0.72f);
                        if (b - next < 0.25f) next = b;
                        // Smooth where hands went along it, and flat beside the door.
                        float rough = i == bends.Length - 1 ? 0f : R(-0.008f, 0.014f) * (r == 2 || r == 3 ? 0.6f : 1f);
                        Stone(s, Hall.LowStone.Times(R(0.8f, 1.04f) * (r == 0 ? 0.8f : 1f)), f, -0.04f, rough, 0.014f, At(u + 0.004f, low), At(next - 0.004f, low), At(next - 0.004f, high), At(u + 0.004f, high));
                    }
                }
            }
        }
        // The vault, with a cut where it bends.
        const int across = 10, along = 22;
        Vector2[] curve = Section.Curve(across);
        float[] cuts = Enumerable.Range(0, along + 1).Select(i => start + whole * i / along).Where(z => Mathf.Abs(z - From) > 0.15f && Mathf.Abs(z - To) > 0.15f).Append(From).Append(To).OrderBy(z => z).ToArray();
        for (int i = 1; i < cuts.Length; i++)
            for (int k = 0; k < across; k++)
            {
                Vector3 On(int c, float z) => V(curve[c].x, curve[c].y + Level(z), z);
                Vector2 middle = (curve[k] + curve[k + 1]) / 2f;
                // What is left between the arch and the square way through the wall of the hall.
                if (i == 1)
                {
                    float edge = middle.x < 0f ? -Half : Half;
                    Flat(s, Hall.LowStone.Times(0.8f), Vector3.forward, V(edge, RitualRoom.Deep + curve[k].y, Port - 0.004f), On(k, Port - 0.004f), On(k + 1, Port - 0.004f), V(edge, RitualRoom.Deep + curve[k + 1].y, Port - 0.004f));
                }
                Flat(s, Hall.LowStone.Times(R(0.72f, 0.95f)), V(-middle.x, Spring - 0.3f - middle.y, 0f), On(k, cuts[i - 1]), On(k + 1, cuts[i - 1]), On(k + 1, cuts[i]), On(k, cuts[i]));
            }
        return s;
    }

    // The deeper, the darker and the colder. White at the top, so that it is the same stone as in the hall.
    public static Color Deeper(Vector3 at, Color color)
    {
        float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((RitualRoom.Deep - at.y) / RitualRoom.Deep));
        float wet = down * Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 4f, at.y * 0.5f, at.z * 3f), 0.8f, 321) - 0.5f) / 0.25f);
        Color cold = Color.Lerp(Color.white, new Color(0.3f, 0.36f, 0.45f), down) * (1f - 0.55f * wet);
        return new Color(color.r * cold.r, color.g * cold.g, color.b * cold.b, color.a);
    }

    // ---- The door at the top, seen from the stair. The origin of a port: on the floor, on the outer face of the wall, +z goes to the hall.

    public static GameObject Doorway()
    {
        Seed(71);
        var model = new Model(DoorwayName);
        var s = new Sculpt();
        Paint oak = Paint.Of("#2c1d14", 0.2f).With(Pattern.Wood, "#120a06", 1f);
        // The leaves shut against it.
        foreach (float side in Sides) s.Box(oak, V(side * (Half + 0.005f), Hall.LowHigh / 2f, -0.45f), V(0.045f, Hall.LowHigh / 2f, 0.045f), 0.008f);
        s.Box(oak.Times(1.1f), V(0f, Hall.LowHigh + 0.07f, -0.45f), V(Half + 0.04f, 0.075f, 0.05f), 0.01f);
        Vector2[] curve = Section.Curve(10);
        foreach (float way in Sides)
            for (int i = 0; i < 10; i++)
            {
                Vector3 On(int c, bool isTop) => V(curve[c].x, isTop ? Mathf.Max(Hall.LowHigh, curve[c].y) : Hall.LowHigh, -0.45f + way * 0.03f);
                Flat(s, Hall.LowStone.Times(0.6f), Vector3.forward * way, On(i, false), On(i + 1, false), On(i + 1, true), On(i, true));
            }
        model.Part("Frame", null, Vector3.zero, s);
        Hall.LowLeaves(model, null, -LeafIn);
        return model.Save();
    }
}
