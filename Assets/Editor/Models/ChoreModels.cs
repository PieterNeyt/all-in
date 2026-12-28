using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What stands in the rooms for the tasks of the night. The clock movement: cast iron, z goes away from whoever works on it.
public static class ChoreModels
{
    public const string Movement = "Clock movement", Giant = "Giant clock hand", PoseFrame = "Pose frame", PoseSketch = "Pose sketch", PoseCanvas = "Pose canvas";

    // The wheels of the movement, on their axles seen from the front. Ratio: how it turns along with the second.
    public readonly struct Cog
    {
        public readonly string Name;
        public readonly int Teeth;
        public readonly Vector2 At;
        public readonly float Phase, Ratio;
        public float Radius => Teeth * Small * 0.05f;
        public Cog(string name, int teeth, Vector2 at, float phase, float ratio) => (Name, Teeth, At, Phase, Ratio) = (name, teeth, at, phase, ratio);
    }

    // The wheels of the room, but so much smaller.
    const float Small = 0.16f, WheelsAt = -0.17f, DialAt = 1.94f;
    const float PostX = 0.66f, PostZ = 0.26f, Top = 1.7f, Low = 0.24f;

    public static readonly Cog[] Cogs = Train();
    // Those that can fall out, and from where a brass needle on the frame points at their mark, in degrees.
    public static readonly (int cog, float way)[] Fallen = { (0, 180f), (4, 0f) };

    static readonly Paint Iron = Paint.Of("#2b2c30", 0.4f, 0.6f).With(Pattern.Metal, "#15161a", 0.5f), Green = Paint.Of("#24352f", 0.45f, 0.35f).With(Pattern.Painted, "#131d1b", 0.4f), Brass = Paint.Of("#9a743a", 0.55f, 0.75f).With(Pattern.Metal, "#5a4220", 0.4f), Steel = Paint.Of("#7d8088", 0.6f, 0.8f), Oak = Paint.Of("#3a281a", 0.25f).With(Pattern.Wood, "#23170e", 0.5f), Rope = Paint.Of("#7a6547", 0.1f).With(Pattern.Strands, "#4c3c28", 0.2f), Enamel = Paint.Of("#cfc6ae", 0.6f).With(Pattern.Enamel, "#a89c80", 0.5f), Ink = Paint.Of("#15120f", 0.4f), Mark = Paint.Of("#e8dfc4", 0.5f), Needle = Paint.Of("#d8a848", 0.6f, 0.6f), Grip = Paint.Of("#5a3a20", 0.5f).With(Pattern.Wood, "#38220f", 0.3f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    static Cog[] Train()
    {
        var all = new List<Cog> { new Cog("Cog 1", 40, H(-0.22f, 0.72f), 0f, 0.6f) };
        void Add(int teeth, int from, float way)
        {
            Cog driver = all[from];
            Vector2 at = driver.At + H(Mathf.Cos(way * Mathf.Deg2Rad), Mathf.Sin(way * Mathf.Deg2Rad)) * (driver.Teeth + teeth) * Small * 0.05f;
            all.Add(new Cog("Cog " + (all.Count + 1), teeth, at, Mathf.Repeat(way + 180f - 180f / teeth + driver.Teeth * (way - driver.Phase) / teeth, 360f), -driver.Ratio * driver.Teeth / teeth));
        }
        Add(24, 0, 35f);
        Add(30, 1, 125f);
        Add(16, 0, -20f);
        Add(20, 2, 8f);
        return all.ToArray();
    }

    public static GameObject[] All() => new[] { ClockMovement(), GiantHand(), PoseFrameModel(), PoseSketchModel(), PoseCanvasModel() };

    // ---- The clock

    static Sculpt Toothed(Cog cog)
    {
        var s = ClockRoom.Gear(new ClockRoom.Wheel(cog.Name, cog.Teeth, V(0f, 0f, -6.5f), 0f, 0f, 1f));
        s.Move(0, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Small);
        foreach ((int fallen, float way) in Fallen)
        {
            if (Cogs[fallen].Name != cog.Name) continue;
            // White enamel, let into the rim.
            Quaternion turn = Quaternion.Euler(0f, 0f, way - cog.Phase);
            float rim = cog.Radius - 0.012f;
            Stonework.Flat(s, Mark, Vector3.back, turn * V(rim, 0f, -0.021f), turn * V(rim - 0.05f, 0.02f, -0.021f), turn * V(rim - 0.05f, -0.02f, -0.021f));
        }
        return s;
    }

    static GameObject ClockMovement()
    {
        var model = new Model(Movement);
        model.Part("Frame", null, Vector3.zero, Frame());
        foreach (Cog cog in Cogs) model.Part(cog.Name, null, V(cog.At.x, cog.At.y, WheelsAt), Toothed(cog), Quaternion.Euler(0f, 0f, cog.Phase));
        model.Part("Little dial", null, V(0f, DialAt, -0.1f), Dial());
        model.Part("Little hour hand", null, V(0f, DialAt, -0.128f), Hand(0.075f, 0.011f));
        model.Part("Little minute hand", null, V(0f, DialAt, -0.134f), Hand(0.115f, 0.007f));
        return model.Save();
    }

    static Sculpt Frame()
    {
        var s = new Sculpt();
        // Two oak beams on the floor, and on them four cast columns.
        foreach (float z in new[] { -PostZ, PostZ }) s.Box(Oak, V(0f, 0.08f, z), V(0.82f, 0.08f, 0.075f), 0.012f);
        foreach (float x in new[] { -PostX, PostX })
        {
            s.Box(Oak, V(x, 0.185f, 0f), V(0.07f, 0.03f, 0.36f), 0.01f);
            foreach (float z in new[] { -PostZ, PostZ })
                s.Lathe(Green, V(x, 0.21f, z), Vector3.up, 20, H(0.062f, 0f), H(0.062f, 0.03f), H(0.042f, 0.045f), H(0.05f, 0.075f), H(0.03f, 0.11f), H(0.026f, 0.45f), H(0.034f, 0.66f), H(0.036f, 0.7f), H(0.034f, 0.74f), H(0.026f, 0.95f), H(0.028f, 1.36f), H(0.046f, 1.39f), H(0.046f, 1.48f), H(0.03f, 1.5f), H(0.02f, 1.52f), H(0.038f, 1.555f), H(0.03f, 1.59f), H(0.0005f, 1.61f));
            foreach (float y in new[] { Low + 0.06f, Top - 0.03f }) s.Box(Green, V(x, y, 0f), V(0.018f, 0.035f, PostZ), 0.006f);
        }
        foreach (float z in new[] { -PostZ, PostZ })
            foreach (float y in new[] { Low + 0.06f, Top - 0.03f })
            {
                s.Box(Green, V(0f, y, z), V(PostX, 0.035f, 0.016f), 0.006f);
                s.Box(Brass, V(0f, y, z), V(PostX * 0.9f, 0.006f, 0.019f), 0.003f);
            }
        // The bars that carry the axles, behind the wheels.
        const float bars = -0.05f;
        foreach (Cog cog in Cogs)
        {
            s.Lathe(Brass, V(cog.At.x, cog.At.y, bars - 0.03f), Vector3.forward, 20, H(0.0005f, 0f), H(0.03f, 0.001f), H(0.045f, 0.01f), H(0.045f, 0.055f), H(0.0005f, 0.056f));
            s.Tube(Steel, 0.013f, 12, V(cog.At.x, cog.At.y, WheelsAt - 0.03f), V(cog.At.x, cog.At.y, 0.05f));
        }
        void Bar(Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            s.Prism(Green, V(from.x, from.y, bars), H(0.03f, 0.014f), V(to.x, to.y, bars), H(0.03f, 0.014f), Quaternion.identity);
            foreach (Vector2 end in new[] { from + along * 0.02f, to - along * 0.02f }) s.Lathe(Iron, V(end.x, end.y, bars - 0.014f), Vector3.back, 6, H(0.016f, 0f), H(0.016f, 0.01f), H(0.0005f, 0.013f));
        }
        foreach (Cog cog in Cogs) Bar(H(cog.At.x, Low + 0.03f), H(cog.At.x, Top - 0.02f));
        // From the back to the bars.
        foreach (float y in new[] { Low + 0.06f, Top - 0.03f }) s.Box(Green, V(0f, y, bars), V(PostX, 0.03f, 0.012f), 0.005f);
        foreach ((int fallen, float way) in Fallen)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, way);
            Vector3 middle = V(Cogs[fallen].At.x, Cogs[fallen].At.y, WheelsAt - 0.03f);
            float rim = Cogs[fallen].Radius + 0.018f;
            s.Tube(Needle, new[] { middle + turn * V(rim, 0f, 0f), middle + turn * V(rim + 0.05f, 0f, 0f), middle + turn * V(rim + 0.06f, 0f, 0.03f), middle + turn * V(rim + 0.06f, 0f, 0.13f) }, t => t < 0.15f ? 0.0035f : 0.008f, 8);
        }
        // The barrel with the rope of the weight, that goes down through the floor.
        Vector3 drum = V(Cogs[0].At.x, Cogs[0].At.y, 0f);
        s.Lathe(Oak, drum + Vector3.forward * 0.0f, Vector3.forward, 28, H(0.02f, 0f), H(0.19f, 0f), H(0.19f, 0.025f), H(0.14f, 0.03f), H(0.14f, 0.2f), H(0.19f, 0.205f), H(0.19f, 0.23f), H(0.02f, 0.235f));
        var coil = Enumerable.Range(0, 7 * 16 + 1).Select(i => drum + V(Mathf.Cos(i * Mathf.PI / 8f) * 0.15f, Mathf.Sin(i * Mathf.PI / 8f) * 0.15f, 0.045f + i / 112f * 0.14f)).ToList();
        coil.Add(drum + V(0.15f, -0.3f, 0.185f));
        coil.Add(V(drum.x + 0.15f, 0f, 0.185f));
        s.Tube(Rope, coil, _ => 0.0105f, 7);
        // The fan that keeps it from running away.
        Vector3 fan = V(0.42f, Top + 0.12f, 0.1f);
        s.Tube(Steel, 0.009f, 8, V(0.42f, Top - 0.05f, 0.1f), fan + Vector3.up * 0.1f);
        foreach (float side in new[] { -1f, 1f }) s.Box(Iron, fan + V(side * 0.1f, 0.03f, 0f), V(0.09f, 0.055f, 0.003f), 0.002f, Quaternion.Euler(12f * side, 0f, 0f));
        // What carries the little dial.
        s.Tube(Green, 0.016f, 10, V(0f, Top - 0.03f, -PostZ), V(0f, DialAt - 0.1f, -0.16f), V(0f, DialAt, -0.09f));
        return s;
    }

    // As high as a hip, on an iron post that goes down through the floor to the great dial. It points along z.
    static GameObject GiantHand()
    {
        const float high = 0.95f, far = 1.5f;
        var model = new Model(Giant);
        var post = new Sculpt();
        post.Lathe(Iron, Vector3.zero, Vector3.up, 12, H(0.17f, 0f), H(0.17f, 0.03f), H(0.07f, 0.06f), H(0.055f, 0.8f), H(0.09f, 0.84f), H(0.09f, 1.06f), H(0.05f, 1.1f), H(0f, 1.13f));
        model.Part("Post", null, Vector3.zero, post);
        var s = new Sculpt();
        // Half across, half high.
        void Along(float from, Vector2 a, float to, Vector2 b) => s.Prism(Ink, V(0f, high, from), a, V(0f, high + to - from, from), b, Quaternion.Euler(90f, 0f, 0f));
        Along(-0.45f, H(0.02f, 0.05f), 0f, H(0.03f, 0.08f));
        Along(0f, H(0.03f, 0.08f), far - 0.35f, H(0.022f, 0.055f));
        // The spade at its end, and a disc that weighs against it.
        Along(far - 0.35f, H(0.022f, 0.055f), far - 0.24f, H(0.022f, 0.17f));
        Along(far - 0.24f, H(0.022f, 0.17f), far, H(0.012f, 0.008f));
        s.Lathe(Ink, V(-0.03f, high, -0.5f), Vector3.right, 12, H(0f, 0f), H(0.13f, 0f), H(0.13f, 0.06f), H(0f, 0.06f));
        // Bright where so many hands pushed.
        foreach (float side in Sides) s.Box(Brass, V(side * 0.0265f, high, 1.02f), V(0.003f, 0.03f, 0.3f), 0.002f, null, 1);
        model.Part("Hand", null, Vector3.zero, s);
        return model.Save();
    }

    static Sculpt Dial()
    {
        var s = new Sculpt();
        s.Lathe(Brass, V(0f, 0f, 0.02f), Vector3.back, 40, H(0.02f, 0f), H(0.15f, 0.002f), H(0.165f, 0.012f), H(0.165f, 0.035f), H(0.158f, 0.046f), H(0.148f, 0.042f), H(0.146f, 0.03f));
        s.Lathe(Enamel, V(0f, 0f, 0.02f), Vector3.back, 40, H(0.147f, 0.034f), H(0.0005f, 0.037f));
        for (int i = 0; i < 60; i++)
        {
            float turn = i * 6f;
            bool isHour = i % 5 == 0;
            Quaternion way = Quaternion.Euler(0f, 0f, -turn);
            float half = i == 0 ? 0.007f : isHour ? 0.0042f : 0.0012f, deep = isHour ? 0.014f : 0.005f;
            s.Box(Ink, way * V(0f, 0.137f - deep, 0f) + Vector3.back * 0.016f, V(half, deep, 0.0012f), 0.0004f, way, 1);
        }
        return s;
    }

    static Sculpt Hand(float far, float wide)
    {
        var s = new Sculpt();
        s.Prism(Ink, V(0f, -far * 0.25f, 0f), H(wide * 0.8f, 0.0015f), V(0f, far, 0f), H(wide * 0.15f, 0.0015f));
        s.Lathe(Ink, V(0f, 0f, 0.002f), Vector3.back, 14, H(wide * 1.5f, 0f), H(wide * 1.5f, 0.004f), H(0.0005f, 0.006f));
        return s;
    }

    // ---- The painting without its model

    static readonly Paint Gilt = Paint.Of("#7a5a26", 0.5f, 0.6f).With(Pattern.Metal, "#3d2c14", 0.4f), GiltDark = Paint.Of("#4a3616", 0.4f, 0.5f), Linen = Paint.Of("#8f8468", 0.05f).With(Pattern.Cloth, "#6f654e", 0.5f), Paper = Paint.Of("#b8aa86", 0.04f).With(Pattern.Paper, "#8d7c55", 1f), Shroud = Paint.Of("#6b6452", 0.03f).With(Pattern.Cloth, "#38342a", 1f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector2[] Round(Vector2 at, float wide, float high, int sides = 12) => Enumerable.Range(0, sides).Select(i => at + H(Mathf.Cos(i * 2f * Mathf.PI / sides) * wide, Mathf.Sin(i * 2f * Mathf.PI / sides) * high)).ToArray();

    static void Lay(Sculpt s, Paint paint, float z, params Vector2[] shape) => Stonework.Flat(s, paint, Vector3.forward, shape.Select(p => V(p.x, p.y, z)).ToArray());

    static Paint Oil(string hex) => Paint.Of(hex, 0.25f);

    // From the shoulder along x: a sleeve, a cuff and a hand.
    static Sculpt PaintedArm(float side, float z)
    {
        var s = new Sculpt();
        Lay(s, Oil("#231c22"), z, H(0f, -0.045f), H(side * 0.27f, -0.028f), H(side * 0.27f, 0.028f), H(0f, 0.045f));
        Lay(s, Oil("#c4b494"), z + 0.001f, H(side * 0.265f, -0.024f), H(side * 0.29f, -0.024f), H(side * 0.29f, 0.024f), H(side * 0.265f, 0.024f));
        Lay(s, Oil("#b39a7a"), z + 0.001f, H(side * 0.29f, -0.02f), H(side * 0.35f, -0.026f), H(side * 0.37f, 0f), H(side * 0.35f, 0.026f), H(side * 0.29f, 0.02f));
        return s;
    }

    // As high as somebody, against the wall. He stepped out: only his shape is left in the paint. Under a sheet waits what takes his place.
    static GameObject PoseFrameModel()
    {
        const float half = 0.5f, low = 0.1f, high = 2.2f;
        var model = new Model(PoseFrame);
        var s = new Sculpt();
        foreach (float side in Sides)
        {
            s.Box(Gilt, V(side * (half + 0.05f), (low + high) / 2f, 0.06f), V(0.05f, (high - low) / 2f + 0.1f, 0.06f), 0.02f, null, 1);
            s.Box(GiltDark, V(side * (half - 0.012f), (low + high) / 2f, 0.045f), V(0.012f, (high - low) / 2f, 0.045f), 0.004f, null, 1);
        }
        foreach (float y in new[] { low - 0.05f, high + 0.05f }) s.Box(Gilt, V(0f, y, 0.06f), V(half + 0.1f, 0.05f, 0.06f), 0.02f, null, 1);
        s.Prism(Gilt, V(0f, high + 0.1f, 0.05f), H(0.26f, 0.04f), V(0f, high + 0.24f, 0.05f), H(0.06f, 0.03f));
        Lay(s, Oil("#2c2a22"), 0.012f, H(-half, low), H(half, low), H(half, high), H(-half, high));
        Lay(s, Oil("#1d1a16"), 0.014f, H(-half, low), H(half, low), H(half, 0.62f), H(-half, 0.74f));
        // Bare linen where he stood.
        Lay(s, Linen, 0.016f, H(-0.17f, low), H(0.17f, low), H(0.24f, 0.9f), H(0.24f, 1.36f), H(0.08f, 1.5f), H(-0.08f, 1.5f), H(-0.24f, 1.36f), H(-0.24f, 0.9f));
        Lay(s, Linen, 0.017f, Round(H(0f, 1.62f), 0.105f, 0.14f));
        model.Part("Frame", null, Vector3.zero, s);

        Transform doll = model.Joint("Doll", null, V(0f, 0f, 0.42f));
        var body = new Sculpt();
        Shrouded.Cover(body, Shroud, new[]
        {
            (V(0f, 1.78f, 0f), 0.002f, 0.002f, 0.002f), (V(0f, 1.74f, 0f), 0.085f, 0.09f, 0.09f), (V(0f, 1.62f, 0f), 0.11f, 0.12f, 0.11f), (V(0f, 1.48f, 0f), 0.09f, 0.085f, 0.09f),
            (V(0f, 1.38f, 0f), 0.23f, 0.13f, 0.12f), (V(0f, 1f, 0f), 0.24f, 0.17f, 0.15f), (V(0f, 0.02f, 0f), 0.36f, 0.3f, 0.27f),
        }, 13, 2f, 0.09f);
        model.Part("Doll body", doll, Vector3.zero, body);
        for (int i = 0; i < 2; i++)
        {
            var arm = new Sculpt();
            // The sheet hangs below the arm, and hides what is at its end.
            arm.Lathe(Shroud, Vector3.zero, V(Sides[i], 0f, 0f), 6, H(0.075f, -0.04f), H(0.06f, 0.3f), H(0.055f, 0.6f), H(0f, 0.66f));
            model.Part($"Doll arm {i}", doll, V(Sides[i] * 0.19f, 1.38f, 0f), arm);
        }
        return model.Save();
    }

    // On a music stand, so that he sees it from the frame. In charcoal how it has to be, in red how it is.
    static GameObject PoseSketchModel()
    {
        var model = new Model(PoseSketch);
        var s = new Sculpt();
        s.Beam(Iron, V(0f, 0.02f, -0.03f), V(0f, 1.1f, -0.03f), 0.011f, 0.011f);
        for (int i = 0; i < 3; i++) s.Beam(Iron, V(0f, 0.2f, -0.03f), Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 0.012f, 0.24f), 0.009f, 0.009f);
        s.Box(Iron, V(0f, 1f, 0f), V(0.3f, 0.008f, 0.03f), 0.003f, null, 1);
        const float middle = 1.36f;
        Lay(s, Paper, 0.004f, H(-0.29f, middle - 0.35f), H(0.29f, middle - 0.35f), H(0.29f, middle + 0.35f), H(-0.29f, middle + 0.35f));
        Stonework.Flat(s, Paper.Times(0.5f), Vector3.back, V(-0.29f, middle - 0.35f, 0.002f), V(0.29f, middle - 0.35f, 0.002f), V(0.29f, middle + 0.35f, 0.002f), V(-0.29f, middle + 0.35f, 0.002f));
        Lay(s, Ink, 0.006f, Round(H(0f, middle + 0.16f), 0.05f, 0.062f));
        Lay(s, Ink, 0.006f, H(-0.075f, middle + 0.08f), H(-0.05f, middle - 0.28f), H(0.05f, middle - 0.28f), H(0.075f, middle + 0.08f));
        model.Part("Stand", null, Vector3.zero, s);
        for (int i = 0; i < 2; i++)
        {
            float side = -Sides[i];
            var goal = new Sculpt();
            Lay(goal, Ink, 0.007f, H(0f, -0.022f), H(side * 0.2f, -0.013f), H(side * 0.2f, 0.013f), H(0f, 0.022f));
            model.Part($"Goal {i}", null, V(side * 0.066f, middle + 0.062f, 0f), goal);
            var line = new Sculpt();
            Lay(line, Paint.Of("#b3202a", 0.1f, 0f, 0.3f), 0.009f, H(0f, -0.005f), H(side * 0.21f, -0.004f), H(side * 0.21f, 0.004f), H(0f, 0.005f));
            model.Part($"Line {i}", null, V(side * 0.066f, middle + 0.062f, 0f), line);
        }
        return model.Save();
    }

    // The origin on the floor; Picture is the middle of the canvas. What is painted lies under three blank strips that go away from top to bottom.
    static GameObject PoseCanvasModel()
    {
        const float half = 0.6f, tall = 0.5f, middle = 1.21f;
        var model = new Model(PoseCanvas);
        var s = new Sculpt();
        foreach (float side in Sides) s.Beam(Oak, V(side * 0.5f, 0f, 0.06f), V(side * 0.12f, 1.85f, -0.06f), 0.026f, 0.018f);
        s.Beam(Oak, V(0f, 0f, -0.55f), V(0f, 1.8f, -0.08f), 0.024f, 0.018f);
        s.Box(Oak, V(0f, middle - tall - 0.025f, 0.02f), V(half * 0.9f, 0.022f, 0.05f), 0.008f, null, 1);
        s.Box(Linen, V(0f, middle, -0.02f), V(half, tall, 0.018f), 0.004f, null, 1);
        model.Part("Easel", null, Vector3.zero, s);

        Transform picture = model.Joint("Picture", null, V(0f, middle, 0f));
        var paint = new Sculpt();
        Lay(paint, Oil("#3b3326"), 0.001f, H(-half, -tall), H(half, -tall), H(half, tall), H(-half, tall));
        Lay(paint, Oil("#4b4130"), 0.002f, Round(H(0f, 0.12f), 0.4f, 0.34f));
        // The one too many: behind his shoulder, taller than he is.
        Lay(paint, Oil("#0d0b0d"), 0.003f, H(0.17f, -tall), H(0.47f, -tall), H(0.43f, 0.2f), H(0.36f, 0.3f), H(0.28f, 0.3f), H(0.2f, 0.2f));
        Lay(paint, Oil("#8d8878"), 0.004f, Round(H(0.32f, 0.37f), 0.05f, 0.085f));
        foreach (float side in Sides) Lay(paint, Oil("#060505"), 0.005f, Round(H(0.32f + side * 0.02f, 0.385f), 0.012f, 0.02f, 6));
        // And the model.
        Lay(paint, Oil("#231c22"), 0.008f, H(-0.1f, -tall), H(0.1f, -tall), H(0.13f, -0.1f), H(0.12f, 0.13f), H(0.04f, 0.18f), H(-0.04f, 0.18f), H(-0.12f, 0.13f), H(-0.13f, -0.1f));
        Lay(paint, Oil("#c4b494"), 0.009f, H(-0.03f, 0.17f), H(0f, 0.06f), H(0.03f, 0.17f));
        Lay(paint, Oil("#b39a7a"), 0.009f, Round(H(0f, 0.25f), 0.055f, 0.08f));
        Lay(paint, Oil("#2a1c14"), 0.01f, H(-0.058f, 0.25f), H(-0.045f, 0.3f), H(0.045f, 0.3f), H(0.058f, 0.25f), H(0.05f, 0.34f), H(-0.05f, 0.34f));
        foreach (float side in Sides) Lay(paint, Oil("#120e0c"), 0.01f, Round(H(side * 0.021f, 0.26f), 0.006f, 0.006f, 6));
        model.Part("Painted", picture, Vector3.zero, paint);
        for (int i = 0; i < 2; i++) model.Part($"Painted arm {i}", picture, V(Sides[i] * 0.1f, 0.1f, 0f), PaintedArm(Sides[i], 0.006f));
        for (int i = 0; i < PoseChore.Columns; i++)
        {
            var blank = new Sculpt();
            const float wide = half / PoseChore.Columns;
            Lay(blank, Linen, 0.014f, H(-wide, 0f), H(wide, 0f), H(wide, 2f * tall), H(-wide, 2f * tall));
            model.Part($"Blank {i}", picture, V((i - 1) * 2f * wide, -tall, 0f), blank);
        }
        for (int i = 0; i < 3; i++)
        {
            var splash = new Sculpt();
            Vector2 at = new[] { H(-0.33f, 0.28f), H(0.2f, -0.3f), H(-0.12f, -0.22f) }[i];
            Lay(splash, Oil("#7d1c1c"), 0.018f, Enumerable.Range(0, 14).Select(k => at + H(Mathf.Cos(k * Mathf.PI / 7f), Mathf.Sin(k * Mathf.PI / 7f)) * (k % 2 == 0 ? 0.035f : 0.06f + 0.012f * (k * 5 % 4))).ToArray());
            Lay(splash, Oil("#7d1c1c"), 0.018f, at + H(-0.008f, -0.04f), at + H(0.008f, -0.04f), at + H(0.005f, -0.19f), at + H(-0.005f, -0.19f));
            model.Part($"Splash {i}", picture, Vector3.zero, splash);
        }
        var brush = new Sculpt();
        brush.Lathe(Grip, V(0f, 0.05f, 0f), Vector3.up, 6, H(0.008f, 0f), H(0.011f, 0.12f), H(0.007f, 0.46f), H(0f, 0.465f));
        brush.Box(Steel, V(0f, 0.045f, 0f), V(0.02f, 0.014f, 0.007f), 0.002f, null, 1);
        brush.Prism(Oil("#7d1c1c"), Vector3.zero, H(0.012f, 0.002f), V(0f, 0.034f, 0f), H(0.02f, 0.007f));
        model.Part("Brush", picture, V(0.45f, -tall + 0.02f, 0.05f), brush);
        return model.Save();
    }
}
