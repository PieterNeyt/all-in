using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// VIII, the clock room: you stand inside the clock. A round shaft with one gigantic pendulum, wheels up along the wall and the light of the dial, seen from behind.
// Origin on the floor in the middle. The dial is at +z, the hall door at -z, the pendulum swings along x.
public static class ClockRoom
{
    // A flat place to build on: u to the side, v up, d out of the surface.
    readonly struct Face
    {
        public readonly Vector3 Origin, Right, Up, Out;

        public Face(Vector3 origin, Vector3 right, Vector3 outward) => (Origin, Right, Up, Out) = (origin, right.normalized, Vector3.up, outward.normalized);

        public Vector3 At(float u, float v, float d = 0f) => Origin + Right * u + Up * v + Out * d;
    }

    // One toothed wheel. Its joint stands at At with Euler(0, Turn, 0) * Euler(0, 0, Phase + angle * Ratio); angle is how far the great wheel has turned, in degrees.
    // Wheels that touch turn against each other, and the phase puts every tooth in a gap.
    public readonly struct Wheel
    {
        public readonly string Name;
        public readonly int Teeth;
        public readonly Vector3 At;
        public readonly float Turn, Phase, Ratio;
        public Wheel(string name, int teeth, Vector3 at, float turn, float phase, float ratio) => (Name, Teeth, At, Turn, Phase, Ratio) = (name, teeth, at, turn, phase, ratio);
    }

    // One small clock on the wall. Its minute hand is a part with the joint in the middle: Euler(0, Turn, 0) * Euler(0, 0, -6 * minutes).
    public readonly struct SmallClock
    {
        public readonly Vector3 At;
        public readonly float Turn, Size, Minutes;
        public readonly int Kind;
        public SmallClock(Vector3 at, float turn, float size, float minutes, int kind) => (At, Turn, Size, Minutes, Kind) = (at, turn, size, minutes, kind);
    }

    // The pendulum swings this many degrees to both sides around z. There and back takes a real pendulum of this length 6.9 s.
    public const float Swing = 22f, Period = 6.9f;
    // How far the great wheel turns with every beat: two teeth.
    public const float TurnPerBeat = 2f * 360f / GreatTeeth;
    const int GreatTeeth = 44;
    static readonly Vector3 PendulumJoint = new Vector3(0f, 13.1f, 0f);
    const float PendulumLength = 11.7f, BobRadius = 0.9f;

    // Inside; the wall around it is half a metre thick. The walls beside a door are flat for a bit.
    const float Radius = 7f, Outer = RoomPlan.WallThick, Top = 14f, HoleHalf = RoomPlan.HoleWide / 2f, FlatHalf = 1.9f;
    const float LowTop = 4.2f, WallTop = 11f, DomeTop = 13.95f;
    const float DialHigh = 7.95f, DialHole = 2.5f, DialGlass = 7.2f, PatchHalf = 2.8f;
    const int Steps = 15;
    const float StairStart = -63f, StairEnd = -25f, PlatformEnd = 10f, StairIn = 5.95f, StairOut = 6.75f, StepHigh = 0.2f, Platform = Steps * StepHigh;
    const float LeverAngle = -4f, LeverHigh = Platform + 1.78f;

    static readonly float[] Sides = { -1f, 1f }, Doors = { 90f, 180f, 270f }, Pillars = { 67.5f, 112.5f, 157.5f, 202.5f, 247.5f, 292.5f }, WallLamps = { 148f, 212f, 32f }, Weights = { 48f, 55f, 62f };
    // Where something as high as a man stands against the wall: no small clock behind it.
    static readonly float[] Tall = { 17f, 48f, 59f, 151f, 218.5f, 239f };
    static readonly float DoorAngle = Mathf.Asin(FlatHalf / Radius) / Mathf.Deg2Rad;

    static readonly Paint Stone = Paint.Of("#4d464a", 0.18f).With(Pattern.Stone, "#322c30", 0.55f), Pale = Paint.Of("#62585a", 0.18f).With(Pattern.Stone, "#433b3d", 0.55f), Joint = Paint.Of("#1b181b", 0.1f), Ashlar = Paint.Of("#494248", 0.16f).With(Pattern.Masonry, "#201c21", 0.72f), Cells = Paint.Of("#3b353b", 0.16f).With(Pattern.Masonry, "#1b181d", 0.9f), Flag = Paint.Of("#474045", 0.3f).With(Pattern.Stone, "#2e292d", 0.55f),
        Copper = Paint.Of("#b3683c", 0.55f, 0.8f).With(Pattern.Metal, "#4f4034", 0.7f), Dark = Paint.Of("#7a4a30", 0.45f, 0.75f).With(Pattern.Metal, "#33302b", 0.8f), Green = Paint.Of("#8a6a48", 0.4f, 0.6f).With(Pattern.Metal, "#4a6a5c", 1.1f), Iron = Paint.Of("#1f1d21", 0.45f, 0.6f), Plate = Paint.Of("#2a272b", 0.4f, 0.55f), Worn = Paint.Of("#d08a58", 0.75f, 0.9f),
        Glass = Paint.Of("#e6b976", 0.4f, 0f, 1.5f), Enamel = Paint.Of("#b9ad93", 0.45f), Ink = Paint.Of("#151216", 0.35f), Pit = Paint.Of("#0e0c0f", 0.2f), Grip = Paint.Of("#8a1c1c", 0.5f);

    static System.Random random;

    public static readonly Wheel[] Wheels = Train();
    public static readonly SmallClock[] SmallClocks = Clocks();

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Clock room",
        Size = V(2f * (Radius + Outer), Top, 2f * (Radius + Outer)),
        Ports = new[]
        {
            new RoomPlan.Port("Hall", V(0f, 0f, -Radius - Outer), 180f),
            new RoomPlan.Port("Previous", V(-Radius - Outer, 0f, 0f), 270f),
            new RoomPlan.Port("Next", V(Radius + Outer, 0f, 0f), 90f),
        },
        Solid = Solids(),
        Lamps = new[]
        {
            // Close to the glass, so that the wheels throw their shadows through the whole room.
            new RoomPlan.Lamp("Dial light", "#ffcf8c", V(0f, DialHigh, 6.55f), 20f, 130f, true),
            new RoomPlan.Lamp("Wall lamp 1", "#ff9a52", On(WallLamps[0], 6.45f, 2.75f), 7f, 7f),
            new RoomPlan.Lamp("Wall lamp 2", "#ff9a52", On(WallLamps[1], 6.45f, 2.75f), 7f, 7f),
            new RoomPlan.Lamp("Wall lamp 3", "#ff9a52", On(WallLamps[2], 6.45f, 2.75f), 7f, 7f),
            new RoomPlan.Lamp("Fill", "#a06a48", V(0f, 5.5f, 0f), 16f, 8f),
        },
        Spots = new[]
        {
            // 2.1 m above the platform: only the tall one reaches it.
            new RoomPlan.Spot("Lever", On(LeverAngle, 6.45f, Platform + 2.1f), LeverAngle),
            new RoomPlan.Spot("At the lever", On(LeverAngle, 6.35f, Platform), LeverAngle),
            new RoomPlan.Spot("Before the pendulum", V(0f, 0f, -1.4f)),
            new RoomPlan.Spot("Behind the pendulum", V(0f, 0f, 1.4f), 180f),
            // The only small clock that says the same as the dial.
            new RoomPlan.Spot("The clock that is right", SmallClocks[0].At, SmallClocks[0].Turn),
            new RoomPlan.Spot("Under the platform", On(-15f, 6.2f, 0f), 165f),
        },
        Things = new[]
        {
            new RoomPlan.Spot("Wall lamp", On(WallLamps[0], Radius - 0.1f, 2.6f), WallLamps[0] + 180f),
            new RoomPlan.Spot("Wall lamp", On(WallLamps[1], Radius - 0.1f, 2.6f), WallLamps[1] + 180f),
            new RoomPlan.Spot("Wall lamp", On(WallLamps[2], Radius - 0.1f, 2.6f), WallLamps[2] + 180f),
            new RoomPlan.Spot("Cobweb wide", On(62f, 6.7f, 9.4f), 242f),
            new RoomPlan.Spot("Cobweb strands", On(112.5f, 6.4f, 10.6f)),
            new RoomPlan.Spot("Cobweb strands", On(247.5f, 6.4f, 10.6f), 70f),
        },
    }.With(Pieces().ToArray());

    static IEnumerable<RoomPlan.Piece> Pieces()
    {
        const float back = Radius - 0.18f;
        RoomPlan.Piece Wall(float angle, System.Func<Vector3, float, RoomPlan.Piece> piece) => piece(On(angle, back, 0f), angle + 180f);
        RoomPlan.Piece Open(int number, Size most, Vector3 at, float turn) => new RoomPlan.Piece { Loots = new[] { new RoomPlan.Loot(number, StashKind.Open, most, at, turn) } };

        yield return Wall(2f, (at, turn) => Hideouts.SideTable(1, 2, at, turn));
        yield return Wall(17f, Hideouts.Cupboard);
        yield return Wall(27f, (at, turn) => Hideouts.LowCabinet(3, at, turn));
        yield return Hideouts.Box(4, On(27f, back - 0.24f, 0.72f), 207f);
        yield return Wall(37f, (at, turn) => Hideouts.Console(5, 6, at, turn));
        yield return Wall(48f, Hideouts.Curtain);
        yield return Wall(59f, (at, turn) => Hideouts.ShowCase(7, at, turn));

        yield return Wall(119.5f, (at, turn) => Hideouts.Chest(8, at, turn));
        yield return Wall(130.5f, Hideouts.StoneBench);
        yield return Wall(142f, (at, turn) => Hideouts.SideTable(9, 10, at, turn));
        yield return Wall(151f, (at, turn) => Hideouts.ShowCase(11, at, turn));

        yield return Wall(208.5f, (at, turn) => Hideouts.LowCabinet(12, at, turn));
        yield return Hideouts.Box(13, On(208.5f, back - 0.24f, 0.72f), 28.5f);
        yield return Wall(218.5f, Hideouts.Cupboard);
        yield return Wall(228f, (at, turn) => Hideouts.Console(14, 15, at, turn));
        yield return Wall(239f, Hideouts.Curtain);

        // Loose on the floor, next to where the pendulum comes.
        yield return Hideouts.Column(16, On(36f, 4.4f, 0f), 216f);
        yield return Hideouts.Column(17, On(214f, 4.1f, 0f), 34f);
        yield return Hideouts.Plinth(18, On(325f, 4.1f, 0f), 145f);
        yield return Hideouts.Plinth(19, On(140f, 4.1f, 0f), 320f);
        yield return Hideouts.FallenChair(20, On(306f, 4.7f, 0f), 100f);
        yield return Hideouts.Mat(21, V(0f, 0f, -5.7f), 0f);
        yield return Hideouts.Mat(22, On(-14f, 5.2f, 0f), 166f);
        yield return Hideouts.Hatch(23, V(0.9f, 0f, -3.4f), 0f);
        yield return Hideouts.Hatch(24, V(0.9f, 0f, 4.9f), 180f);
        yield return Open(25, Size.Medium, On(4f, 6.4f, Platform + 0.013f), 190f);
        yield return Open(26, Size.Small, On(-15f, 6.4f, Platform + 0.013f), 150f);
        yield return Open(27, Size.Large, V(3.1f, 0.003f, -1.7f), 330f);
        yield return Open(28, Size.Medium, V(-3f, 0.003f, 1.7f), 140f);
        yield return Open(29, Size.Small, On(72f, 5.6f, 0.003f), 240f);
        yield return Open(30, Size.Medium, On(250f, 5.7f, 0.003f), 80f);
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    static float Sin(float degrees) => Mathf.Sin(degrees * Mathf.Deg2Rad);
    static float Cos(float degrees) => Mathf.Cos(degrees * Mathf.Deg2Rad);

    // Around the room: 0 degrees is the dial, 90 is +x.
    static Vector3 On(float angle, float radius, float y) => V(Sin(angle) * radius, y, Cos(angle) * radius);

    // The wall as a flat place at this angle, seen from inside.
    static Face WallAt(float angle) => new Face(On(angle, Radius, 0f), On(angle - 90f, 1f, 0f), On(angle + 180f, 1f, 0f));

    static bool IsNear(float angle, float other, float degrees) => Mathf.Abs(Mathf.Repeat(angle - other + 180f, 360f) - 180f) < degrees;

    static float Dome(float radius) => WallTop + (DomeTop - WallTop) * Mathf.Pow(Mathf.Clamp01(1f - radius / Radius), 1.15f);

    public static GameObject Build()
    {
        random = new System.Random(8);
        var model = new Model("Clock room");
        model.Part("Floor", null, Vector3.zero, Floor());
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Dome", null, Vector3.zero, Ceiling());
        model.Part("Stairs", null, Vector3.zero, Stairs());
        model.Part("Dial", null, V(0f, DialHigh, 0f), Dial());
        // Seen from behind, so the hands turn the other way: Euler(0, 0, 0.5 * minutes) and Euler(0, 0, 6 * minutes). It is twenty to twelve.
        model.Part("Dial hour hand", null, V(0f, DialHigh, 7.08f), DialHand(1.35f, 0.13f), Quaternion.Euler(0f, 0f, 350f));
        model.Part("Dial minute hand", null, V(0f, DialHigh, 7.02f), DialHand(2.15f, 0.09f), Quaternion.Euler(0f, 0f, 240f));
        model.Part("Pendulum", null, PendulumJoint, Pendulum());
        foreach (Wheel wheel in Wheels) model.Part(wheel.Name, null, wheel.At, Gear(wheel), Quaternion.Euler(0f, wheel.Turn, 0f) * Quaternion.Euler(0f, 0f, wheel.Phase));
        // Up. Pulled down is its turn * Euler(80, 0, 0).
        model.Part("Lever", null, WallAt(LeverAngle).At(0f, LeverHigh, 0.3f), Lever(), Quaternion.Euler(0f, LeverAngle + 180f, 0f));
        for (int i = 0; i < Weights.Length; i++) model.Part("Weight " + (i + 1), null, On(Weights[i], 6.25f, Dome(6.25f) - 0.05f), Weight(4.1f + 0.75f * i, 0.24f - 0.03f * i));
        model.Part("Small clocks", null, Vector3.zero, ClockBodies());
        for (int i = 0; i < SmallClocks.Length; i++)
        {
            SmallClock clock = SmallClocks[i];
            var hand = new Sculpt();
            Hand(hand, clock.Size * 0.72f, clock.Size * 0.055f, Quaternion.identity, Vector3.zero);
            Quaternion turn = Quaternion.Euler(0f, clock.Turn, 0f);
            model.Part("Small minute hand " + (i + 1), null, clock.At + turn * V(0f, 0f, clock.Size * 0.4f + 0.024f), hand, turn * Quaternion.Euler(0f, 0f, -6f * clock.Minutes));
        }
        return model.Save();
    }

    // Everything that is its own belongs to the shell, because it moves together.
    public static GameObject[] Things() => new GameObject[0];

    // ---- The wheels

    // Two metres of radius have 2 / Module * 2 teeth. Wheels that touch must have the same.
    const float Module = 0.1f, Addendum = 0.085f, Dedendum = 0.115f, GearHalf = 0.1f, Pressure = 20f * Mathf.PI / 180f;

    // How far behind the wheels the strap lies.
    const float StrapBack = 0.42f;

    static float PitchRadius(int teeth) => Module * teeth / 2f;

    static Wheel[] Train()
    {
        var wheels = new List<Wheel>();
        // Every group lies in one flat plane, at this angle and distance from the middle. Right is the local x of a joint that looks into the room: to the left for who looks at that wall.
        // The others follow with their number of teeth, which one drives them, and in which direction from it they stand.
        void Group(float angle, float far, string first, int teeth, float right, float up, float ratio, params (string name, int teeth, int from, float way)[] rest)
        {
            var own = new List<(int teeth, Vector2 at, float phase, float ratio)>();
            void Add(string name, int count, Vector2 at, float phase, float speed)
            {
                own.Add((count, at, phase, speed));
                wheels.Add(new Wheel(name, count, On(angle, far, at.y) + Quaternion.Euler(0f, angle + 180f, 0f) * V(at.x, 0f, 0f), angle + 180f, phase, speed));
            }
            Add(first, teeth, H(right, up), 0f, ratio);
            foreach ((string name, int count, int from, float way) in rest)
            {
                var (driver, at, phase, speed) = own[from];
                Vector2 place = at + H(Cos(way), Sin(way)) * (PitchRadius(driver) + PitchRadius(count));
                Add(name, count, place, Mathf.Repeat(way + 180f - 180f / count + driver * (way - phase) / count, 360f), -speed * driver / count);
            }
        }
        Group(0f, 4.7f, "Great wheel", GreatTeeth, 2.55f, 8.3f, 1f, ("Wheel 2", 16, 0, 145f), ("Wheel 3", 28, 1, 200f), ("Wheel 4", 36, 2, 260f));
        Group(135f, 5.2f, "Wheel 5", 36, 1.2f, 6.5f, GreatTeeth / 36f, ("Wheel 6", 24, 0, 125f), ("Wheel 7", 14, 0, 200f));
        Group(225f, 5.2f, "Wheel 8", 48, -0.3f, 7.2f, -GreatTeeth / 48f, ("Wheel 9", 18, 0, 55f), ("Wheel 10", 20, 0, 215f));
        return wheels.ToArray();
    }

    // Half the angle of a tooth at this distance from the middle: an involute, so that two wheels really roll over each other.
    static float ToothHalf(int teeth, float radius)
    {
        float Involute(float angle) => Mathf.Tan(angle) - angle;
        float pitch = PitchRadius(teeth), foot = pitch * Mathf.Cos(Pressure), play = 0.006f / pitch;
        return Mathf.PI / (2f * teeth) - play + Involute(Pressure) - (radius > foot ? Involute(Mathf.Acos(foot / radius)) : 0f);
    }

    // Turns around z, the front looks along +z, the axle goes back into the wall.
    static Sculpt Gear(Wheel wheel)
    {
        var s = new Sculpt();
        int teeth = wheel.Teeth;
        float pitch = PitchRadius(teeth), root = pitch - Dedendum, tip = pitch + Addendum, hub = 0.1f + pitch * 0.1f;
        bool hasSpokes = teeth > 18;
        float inner = hasSpokes ? pitch - 0.34f : hub * 0.9f;
        Paint paint = teeth % 3 == 0 ? Dark : teeth % 8 == 0 ? Green : Copper;

        var line = new List<(float radius, float angle)>();
        float[] flank = { root, Mathf.Lerp(root, pitch, 0.5f), pitch, Mathf.Lerp(pitch, tip, 0.55f), tip };
        for (int i = 0; i < teeth; i++)
        {
            float middle = 2f * Mathf.PI * i / teeth;
            // The foot is a little wider.
            float Half(int k) => ToothHalf(teeth, flank[k]) * (k == 0 ? 1.12f : 1f);
            for (int k = 0; k < flank.Length; k++) line.Add((flank[k], middle - Half(k)));
            for (int k = flank.Length - 1; k >= 0; k--) line.Add((flank[k], middle + Half(k)));
        }
        const float bevel = 0.014f;
        Vector3 P(float radius, float angle, float z) => V(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, z);
        for (int i = 0; i < line.Count; i++)
        {
            var (ra, a) = line[i];
            var (rb, b) = line[(i + 1) % line.Count];
            Vector3 along = P(rb, b, 0f) - P(ra, a, 0f), side = V(along.y, -along.x, 0f).normalized;
            Flat(s, paint, side, P(ra, a, bevel - GearHalf), P(rb, b, bevel - GearHalf), P(rb, b, GearHalf - bevel), P(ra, a, GearHalf - bevel));
            // The inside of the rim.
            if (hasSpokes) Flat(s, paint, -P(1f, a, 0f), P(inner, a, -GearHalf), P(inner, b, -GearHalf), P(inner, b, GearHalf), P(inner, a, GearHalf));
            foreach (float face in Sides)
            {
                Vector3 front = Vector3.forward * face;
                Flat(s, paint, side + front, P(ra, a, face * (GearHalf - bevel)), P(rb, b, face * (GearHalf - bevel)), P(rb - bevel, b, face * GearHalf), P(ra - bevel, a, face * GearHalf));
                Flat(s, paint, front, P(ra - bevel, a, face * GearHalf), P(rb - bevel, b, face * GearHalf), P(inner, b, face * GearHalf), P(inner, a, face * GearHalf));
            }
        }
        // A raised ring on both sides.
        int sides = Mathf.Max(28, teeth);
        foreach (float face in Sides)
            s.Lathe(paint.Times(0.8f), Vector3.zero, Vector3.forward * face, sides, H(root - 0.03f, GearHalf - 0.01f), H(root - 0.045f, GearHalf + 0.018f), H(root - 0.075f, GearHalf + 0.022f), H(root - 0.09f, GearHalf - 0.01f));
        if (hasSpokes)
        {
            int spokes = teeth > 30 ? 6 : 5;
            for (int i = 0; i < spokes; i++)
            {
                float angle = 2f * Mathf.PI * i / spokes;
                Spoke(s, paint.Times(0.92f), t => P(Mathf.Lerp(hub * 0.8f, inner + 0.02f, t), angle + 0.22f * Mathf.Sin(t * Mathf.PI), 0f), t => 0.05f + 0.035f * Mathf.Pow(2f * t - 1f, 2f) + 0.012f * pitch, 0.055f);
                s.Lathe(Iron, P(inner + 0.115f, angle, GearHalf - 0.005f), Vector3.forward, 10, H(0.035f, 0f), H(0.033f, 0.015f), H(0.02f, 0.026f), H(0.0005f, 0.03f));
            }
        }
        s.Lathe(Iron, Vector3.zero, Vector3.forward, 28, H(hub, -GearHalf - 0.05f), H(hub, GearHalf + 0.04f), H(hub * 0.94f, GearHalf + 0.06f), H(hub * 0.6f, GearHalf + 0.065f), H(hub * 0.55f, GearHalf + 0.12f), H(hub * 0.4f, GearHalf + 0.15f), H(0.0005f, GearHalf + 0.16f));
        s.Lathe(Iron, Vector3.zero, Vector3.back, 28, H(hub, GearHalf + 0.05f), H(hub * 0.5f, GearHalf + 0.06f), H(hub * 0.45f, AxleLength(wheel)));
        return s;
    }

    // Behind these is the glass, so they hang in an iron strap from their neighbours.
    static bool IsBeforeDial(Wheel wheel) => wheel.At.z > 0f && H(wheel.At.x, wheel.At.y - DialHigh).magnitude < DialHole;

    // From the plane of the wheel straight on to the round wall.
    static float AxleLength(Wheel wheel)
    {
        if (IsBeforeDial(wheel)) return StrapBack + 0.12f;
        Vector3 way = Quaternion.Euler(0f, wheel.Turn, 0f) * Vector3.back, at = V(wheel.At.x, 0f, wheel.At.z);
        float along = Vector3.Dot(at, way);
        return Mathf.Sqrt(Radius * Radius - at.sqrMagnitude + along * along) - along + 0.05f;
    }

    // A bar with six sides that follows a line in the plane of the wheel.
    static void Spoke(Sculpt s, Paint paint, System.Func<float, Vector3> line, System.Func<float, float> half, float thick)
    {
        const int pieces = 7;
        Vector3[] Ring(float t)
        {
            Vector3 along = (line(t + 0.01f) - line(t - 0.01f)).normalized, side = V(-along.y, along.x, 0f) * half(t), front = Vector3.forward * thick;
            return new[] { line(t) - side * 0.75f + front, line(t) + side * 0.75f + front, line(t) + side, line(t) + side * 0.75f - front, line(t) - side * 0.75f - front, line(t) - side };
        }
        for (int i = 0; i < pieces; i++)
        {
            Vector3[] a = Ring(i / (float)pieces), b = Ring((i + 1f) / pieces);
            for (int k = 0; k < 6; k++) Flat(s, paint, (a[k] + a[(k + 1) % 6]) / 2f - line(i / (float)pieces), a[k], a[(k + 1) % 6], b[(k + 1) % 6], b[k]);
        }
    }

    // ---- Tools

    static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross(corners[i] - corners[0], corners[i + 1] - corners[0]);
        if (normal.sqrMagnitude < 1e-12f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }

    static Stonework.WallFace On(Face f) => new Stonework.WallFace(f.Origin, f.Right, f.Up, f.Out);

    // One hewn stone in a wall, with a worn edge in two steps.
    static void Block(Sculpt s, Paint paint, Face f, float u0, float u1, float v0, float v1, float d)
    {
        Stonework.Block(s, paint, On(f), u0, u1, v0, v1, -0.01f, d, 0.03f);
    }

    // A part of a turned shape around the middle of the room. Walked downwards the profile looks inwards.
    static void Ring(Sculpt s, Paint paint, float from, float to, params Vector2[] profile)
    {
        int columns = Mathf.Max(1, Mathf.CeilToInt((to - from) / 5f));
        for (int i = 0; i < profile.Length - 1; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1], slope = H(b.y - a.y, a.x - b.x).normalized;
            s.Sheet(paint, (r, c) =>
            {
                float angle = Mathf.Lerp(from, to, c);
                Vector2 p = Vector2.Lerp(a, b, r);
                return (On(angle, p.x, p.y), On(angle, slope.x, slope.y));
            }, 2, columns + 1);
        }
    }

    // ---- Floor

    const float GrooveHalf = 0.17f, GrooveLong = 5.6f, GrooveDeep = 0.22f;

    static Sculpt Floor()
    {
        var s = new Sculpt();
        void Stones(float x0, float x1, float z0, float z1)
        {
            for (float x = x0 - R(0f, 0.6f), next; x < x1; x = next)
            {
                next = x + R(0.7f, 1.3f);
                float left = Mathf.Max(x, x0), right = Mathf.Min(next, x1);
                if (right - left < 0.02f) continue;
                Paint paint = Flag.Times(R(0.75f, 1.12f));
                float high = R(0f, 0.008f), inset = Mathf.Min(0.02f, (right - left) / 3f);
                Vector3[] low = { V(left, -0.014f, z0), V(right, -0.014f, z0), V(right, -0.014f, z1), V(left, -0.014f, z1) };
                Vector3[] top = { V(left + inset, high, z0 + 0.02f), V(right - inset, high, z0 + 0.02f), V(right - inset, high, z1 - 0.02f), V(left + inset, high, z1 - 0.02f) };
                Vector3[] away = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
                for (int i = 0; i < 4; i++) Flat(s, paint.Times(0.5f), away[i] + Vector3.up, low[i], low[(i + 1) % 4], top[(i + 1) % 4], top[i]);
                Flat(s, paint, Vector3.up, top);
            }
        }
        // The joints fall on the sides of the doors. Under the wall the stones simply go on.
        float[] lines = Enumerable.Range(0, 4).Select(i => Mathf.Lerp(GrooveHalf, HoleHalf, i / 3f)).Concat(Enumerable.Range(1, 10).Select(i => HoleHalf + i * 0.6f)).ToArray();
        for (int i = 0; i < lines.Length - 1; i++)
        {
            float half = lines[i] < HoleHalf - 0.01f ? Radius + Outer : Mathf.Sqrt(7.4f * 7.4f - lines[i] * lines[i]);
            Stones(-half, half, lines[i], lines[i + 1]);
            Stones(-half, half, -lines[i + 1], -lines[i]);
        }
        foreach (float side in Sides)
        {
            Stones(side < 0f ? -Radius - Outer : GrooveLong, side < 0f ? -GrooveLong : Radius + Outer, -GrooveHalf, GrooveHalf);
            // The groove below the pendulum, with a copper lip.
            Flat(s, Pit, Vector3.back * side, V(-GrooveLong, 0f, side * GrooveHalf), V(GrooveLong, 0f, side * GrooveHalf), V(GrooveLong, -GrooveDeep, side * GrooveHalf), V(-GrooveLong, -GrooveDeep, side * GrooveHalf));
            Flat(s, Pit, Vector3.left * side, V(side * GrooveLong, 0f, -GrooveHalf), V(side * GrooveLong, 0f, GrooveHalf), V(side * GrooveLong, -GrooveDeep, GrooveHalf), V(side * GrooveLong, -GrooveDeep, -GrooveHalf));
            s.Box(Copper, V(0f, 0f, side * (GrooveHalf + 0.035f)), V(GrooveLong + 0.07f, 0.024f, 0.04f), 0.012f);
            s.Box(Copper, V(side * (GrooveLong + 0.035f), 0f, 0f), V(0.04f, 0.023f, GrooveHalf), 0.012f);
        }
        Flat(s, Pit, Vector3.up, V(-GrooveLong, -GrooveDeep, -GrooveHalf), V(GrooveLong, -GrooveDeep, -GrooveHalf), V(GrooveLong, -GrooveDeep, GrooveHalf), V(-GrooveLong, -GrooveDeep, GrooveHalf));
        s.Box(Worn, V(0f, -GrooveDeep, 0f), V(GrooveLong - 0.2f, 0.03f, 0.035f), 0.015f);
        for (int i = -10; i <= 10; i++) s.Box(Iron, V(i * 0.52f, -GrooveDeep + 0.02f, 0f), V(0.03f, 0.03f, GrooveHalf), 0.01f, null, 1);

        // The floor is a dial too: a mark for every minute, open where the groove runs.
        for (int minute = 0; minute < 60; minute++)
        {
            if (minute % 30 == 15) continue;
            bool isHour = minute % 5 == 0;
            float angle = minute * 6f, wide = isHour ? 0.055f : 0.018f;
            Vector3 near = On(angle, isHour ? 4.9f : 5.35f, 0.021f), far = On(angle, 5.62f, 0.021f), side = On(angle + 90f, wide, 0f);
            Flat(s, Copper, Vector3.up, near - side, near + side, far + side, far - side);
        }
        foreach (float radius in new[] { 2.6f, 5.75f })
        {
            float open = Mathf.Asin(0.3f / radius) / Mathf.Deg2Rad;
            foreach (float start in new[] { -90f, 90f }) Ring(s, Copper, start + open, start + 180f - open, H(radius + 0.05f, 0f), H(radius + 0.045f, 0.022f), H(radius - 0.045f, 0.022f), H(radius - 0.05f, 0f));
        }
        return s;
    }

    // ---- Walls

    static Sculpt Walls()
    {
        var s = new Sculpt();
        // Between the doors: loose stones low, masonry above.
        for (int i = 0; i < Doors.Length; i++)
        {
            float from = Doors[i] + DoorAngle, to = NextDoor(i) - DoorAngle;
            Ring(s, Joint, from, to, H(Radius, LowTop + 0.05f), H(Radius, -0.05f));
            const int rows = 10;
            for (int r = 0; r < rows; r++)
            {
                float low = LowTop * r / rows, up = LowTop * (r + 1f) / rows;
                for (float a = from, next; a < to - 0.01f; a = next)
                {
                    next = a + R(4.4f, 8f) * (a == from && r % 2 == 1 ? 0.6f : 1f);
                    if (next > to - 3f) next = to;
                    float half = Radius * Sin((next - a) / 2f);
                    Stonework.WallFace wall = On(WallAt((a + next) / 2f));
                    Stonework.Laid(s, (random.NextDouble() < 0.16 ? Pale : Stone).Times(R(0.75f, 1.12f)), wall, -half, half, low, up, -0.01f, R(0.055f, 0.1f), 0.05f, 0.032f, a == from || next == to ? 0.4f : 0f, p => Mathf.Lerp(0.6f, 1f, p.y / 0.4f));
                    if (r == 0) Stonework.Drift(s, Stone, wall, -half, half, 0.055f);
                }
            }
        }
        foreach (float door in Doors) Door(s, door);

        float patch = Mathf.Asin(PatchHalf / Radius) / Mathf.Deg2Rad;
        Ring(s, Ashlar, patch, 360f - patch, H(Radius, WallTop + 0.1f), H(Radius, LowTop));
        Ring(s, Ashlar, -patch, patch, H(Radius, WallTop + 0.1f), H(Radius, DialHigh + PatchHalf));
        Ring(s, Ashlar, -patch, patch, H(Radius, DialHigh - PatchHalf), H(Radius, LowTop));
        Embrasure(s);

        // Copper bands hold the shaft together.
        foreach (float y in new[] { LowTop, WallTop - 0.14f })
        {
            Ring(s, Dark, 0f, 360f, H(Radius, y + 0.3f), H(Radius - 0.07f, y + 0.27f), H(Radius - 0.14f, y + 0.24f), H(Radius - 0.16f, y + 0.19f), H(Radius - 0.12f, y + 0.15f), H(Radius - 0.12f, y + 0.06f), H(Radius - 0.17f, y + 0.03f), H(Radius - 0.17f, y - 0.02f), H(Radius, y - 0.03f));
            for (int i = 0; i < 48; i++) s.Lathe(Copper, On(i * 7.5f + 2f, Radius - 0.115f, y + 0.105f), On(i * 7.5f + 182f, 1f, 0f), 10, H(0.03f, 0f), H(0.027f, 0.014f), H(0.015f, 0.024f), H(0.0005f, 0.027f));
        }
        foreach (float angle in Pillars) Pillar(s, WallAt(angle));
        // Bearings where the axles go into the wall.
        foreach (Wheel wheel in Wheels)
        {
            if (IsBeforeDial(wheel)) continue;
            Vector3 back = Quaternion.Euler(0f, wheel.Turn, 0f) * Vector3.back, at = wheel.At + back * (AxleLength(wheel) - 0.05f);
            float size = 0.2f + 0.1f * PitchRadius(wheel.Teeth);
            s.Lathe(Iron, at + back * 0.35f, -back, 24, H(size, 0f), H(size, 0.42f), H(size * 0.93f, 0.46f), H(size * 0.6f, 0.47f), H(size * 0.55f, 0.55f), H(size * 0.3f, 0.57f));
        }
        // The strap runs along the axles of the four wheels before the dial.
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = Wheels[i].At + Vector3.forward * StrapBack;
            s.Lathe(Iron, at + Vector3.forward * 0.07f, Vector3.back, 24, H(0.0005f, 0f), H(0.13f, 0.005f), H(0.15f, 0.02f), H(0.15f, 0.12f), H(0.13f, 0.14f), H(0.05f, 0.145f));
            if (i < 3) s.Beam(Iron, at, Wheels[i + 1].At + Vector3.forward * StrapBack, 0.06f, 0.03f);
        }
        LeverBox(s);
        return s;
    }

    static float NextDoor(int i) => i < Doors.Length - 1 ? Doors[i + 1] : Doors[0] + 360f;

    // Leaves the hole for the door that all rooms share, in a flat piece of wall.
    static void Door(Sculpt s, float angle)
    {
        const float high = RoomPlan.HoleHigh;
        const int rows = 8, wedges = 9, pieces = 8;
        Face f = WallAt(angle);
        // How far the round wall stands before the flat piece.
        float Bow(float u) => Radius - Mathf.Sqrt(Radius * Radius - u * u);
        foreach (float side in Sides)
        {
            float u0 = side < 0f ? -FlatHalf : HoleHalf, u1 = side < 0f ? -HoleHalf : FlatHalf, bow = Bow(FlatHalf) + 0.1f;
            Flat(s, Joint, f.Out, f.At(u0, -0.05f, 0.012f), f.At(u1, -0.05f, 0.012f), f.At(u1, LowTop, 0.012f), f.At(u0, LowTop, 0.012f));
            for (int r = 0; r < rows; r++) Block(s, Pale.Times(R(0.75f, 1.05f)), f, u0 + 0.004f, u1 - 0.004f, high * r / rows + 0.007f, high * (r + 1f) / rows - 0.007f, R(0.06f, 0.09f));
            Flat(s, Joint, f.Right * -side, f.At(side * FlatHalf, -0.05f, bow), f.At(side * FlatHalf, LowTop, bow), f.At(side * FlatHalf, LowTop, 0f), f.At(side * FlatHalf, -0.05f, 0f));
            // Cornerstones, where the round wall begins.
            for (int r = 0; r < rows; r++) s.Box(Pale.Times(R(0.75f, 1.05f)), f.At(side * (FlatHalf + 0.07f), LowTop * (r + 0.5f) / rows, bow / 2f), V(0.08f + 0.012f * (r % 2), LowTop / rows / 2f - 0.003f, bow / 2f + 0.03f), 0.025f, Quaternion.LookRotation(f.Out), 1);
            Flat(s, Stone.Times(0.7f), f.Right * -side, f.At(side * HoleHalf, -0.05f, 0.012f), f.At(side * HoleHalf, high, 0.012f), f.At(side * HoleHalf, high, -Outer), f.At(side * HoleHalf, -0.05f, -Outer));
        }
        Flat(s, Joint, f.Out, f.At(-HoleHalf, high, 0.012f), f.At(HoleHalf, high, 0.012f), f.At(HoleHalf, LowTop, 0.012f), f.At(-HoleHalf, LowTop, 0.012f));
        Flat(s, Stone.Times(0.6f), Vector3.down, f.At(-HoleHalf, high, 0.012f), f.At(HoleHalf, high, 0.012f), f.At(HoleHalf, high, -Outer), f.At(-HoleHalf, high, -Outer));
        for (int i = 0; i < wedges; i++) Block(s, Pale.Times(R(0.75f, 1.05f)), f, Mathf.Lerp(-FlatHalf, FlatHalf, i / (float)wedges) + 0.005f, Mathf.Lerp(-FlatHalf, FlatHalf, (i + 1f) / wedges) - 0.005f, high + 0.007f, LowTop, i == wedges / 2 ? 0.13f : 0.09f);
        for (int i = 0; i < pieces; i++)
        {
            float a = Mathf.Lerp(-FlatHalf, FlatHalf, i / (float)pieces), b = Mathf.Lerp(-FlatHalf, FlatHalf, (i + 1f) / pieces);
            Flat(s, Stone.Times(0.6f), Vector3.down, f.At(a, LowTop, 0f), f.At(b, LowTop, 0f), f.At(b, LowTop, Bow(b) + 0.02f), f.At(a, LowTop, Bow(a) + 0.02f));
        }
    }

    // Loose rounded stones up to the dome.
    static void Pillar(Sculpt s, Face f)
    {
        Quaternion turn = Quaternion.LookRotation(f.Out);
        float v = 0f;
        for (int i = 0; v < WallTop - 0.75f; i++)
        {
            float high = i == 0 ? 0.55f : R(0.42f, 0.62f), wide = i == 0 ? 0.33f : i % 2 == 0 ? 0.25f : 0.22f, deep = i == 0 ? 0.33f : i % 2 == 0 ? 0.27f : 0.24f;
            s.Box(Stone.Times(R(0.8f, 1.15f)), f.At(R(-0.012f, 0.012f), v + high / 2f, deep / 2f - 0.02f), V(wide, high / 2f - 0.004f, deep / 2f), 0.028f, turn, 1);
            v += high;
        }
        s.Box(Pale, f.At(0f, v + 0.06f, 0.15f), V(0.3f, 0.07f, 0.17f), 0.03f, turn);
        s.Box(Pale, f.At(0f, v + 0.2f, 0.2f), V(0.36f, 0.08f, 0.24f), 0.03f, turn);
    }

    // The deep round hole in which the dial stands. Its edge lies on the round wall.
    static void Embrasure(Sculpt s)
    {
        const int around = 64, rows = 3, studs = 24;
        const float glass = DialHole - 0.06f, rim = DialHole + 0.08f;
        Vector3 OnWall(float x, float y) => V(x, DialHigh + y, Mathf.Sqrt(Radius * Radius - x * x));
        for (int i = 0; i < around; i++)
        {
            Vector2 a = H(Cos(360f * i / around), Sin(360f * i / around)), b = H(Cos(360f * (i + 1f) / around), Sin(360f * (i + 1f) / around));
            // From the round edge to the square that the wall leaves open.
            Vector3 At(Vector2 way, float t)
            {
                Vector2 p = Vector2.Lerp(way * DialHole, way * (PatchHalf / Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y))), t);
                return OnWall(p.x, p.y);
            }
            for (int r = 0; r < rows; r++)
            {
                int first = s.Count;
                foreach (Vector3 corner in new[] { At(a, r / (float)rows), At(b, r / (float)rows), At(b, (r + 1f) / rows), At(a, (r + 1f) / rows) }) s.Add(corner, V(-corner.x, 0f, -corner.z).normalized, Ashlar);
                s.Triangle(first, first + 1, first + 2);
                s.Triangle(first, first + 2, first + 3);
            }
            Flat(s, (i % 4 < 2 ? Stone : Pale).Times(0.85f), V(-a.x, -a.y, -0.1f), At(a, 0f), At(b, 0f), V(b.x * glass, DialHigh + b.y * glass, DialGlass + 0.03f), V(a.x * glass, DialHigh + a.y * glass, DialGlass + 0.03f));
        }
        s.Tube(Copper, Enumerable.Range(0, 73).Select(k => OnWall(Cos(k * 5f) * rim, Sin(k * 5f) * rim) + Vector3.back * 0.03f).ToArray(), _ => 0.1f, 12);
        for (int i = 0; i < studs; i++)
            s.Lathe(Iron, OnWall(Cos(i * 15f) * rim, Sin(i * 15f) * rim) + Vector3.back * 0.11f, Vector3.back, 10, H(0.045f, 0f), H(0.042f, 0.025f), H(0.02f, 0.04f), H(0.0005f, 0.043f));
    }

    // ---- The dome, a witch hat from inside

    static Sculpt Ceiling()
    {
        var s = new Sculpt();
        Ring(s, Cells, 0f, 360f, new[] { 0.35f, 1f, 1.8f, 2.8f, 3.8f, 4.8f, 5.8f, 6.5f, Radius }.Select(r => H(r, Dome(r))).ToArray());
        for (int i = 0; i < 8; i++)
        {
            float angle = 22.5f + i * 45f;
            Rib(s, angle);
            // Beside the dial there is no pillar, but a stone in the wall.
            if (!Pillars.Any(p => IsNear(p, angle, 1f))) s.Lathe(Pale, WallAt(angle).At(0f, WallTop - 0.75f, 0.02f), Vector3.up, 16, H(0.01f, 0f), H(0.09f, 0.03f), H(0.13f, 0.12f), H(0.12f, 0.16f), H(0.2f, 0.24f), H(0.27f, 0.4f), H(0.28f, 0.5f), H(0.01f, 0.51f));
        }
        // The pendulum hangs from an iron yoke in the point.
        s.Lathe(Iron, V(0f, 13.32f, 0f), Vector3.up, 32, H(0.0005f, 0f), H(0.3f, 0.01f), H(0.42f, 0.06f), H(0.42f, 0.14f), H(0.36f, 0.18f), H(0.55f, 0.24f), H(0.62f, 0.32f), H(0.62f, 0.42f), H(0.5f, 0.46f));
        foreach (float side in Sides) s.Box(Iron, V(0f, 13.2f, side * 0.2f), V(0.13f, 0.24f, 0.045f), 0.03f);
        s.Lathe(Copper, PendulumJoint + Vector3.back * 0.3f, Vector3.forward, 24, H(0.0005f, 0f), H(0.05f, 0.01f), H(0.07f, 0.03f), H(0.07f, 0.57f), H(0.05f, 0.59f), H(0.0005f, 0.6f));
        return s;
    }

    static void Rib(Sculpt s, float angle)
    {
        const int stones = 15;
        const float thick = 0.15f, start = 6.8f, end = 0.4f;
        Vector2[] shape = { H(-1f, 0.4f), H(-1f, -0.35f), H(-0.8f, -0.8f), H(-0.35f, -1.05f), H(0.35f, -1.05f), H(0.8f, -0.8f), H(1f, -0.35f), H(1f, 0.4f) };
        Vector3 side = On(angle + 90f, 1f, 0f);
        for (int i = 0; i < stones; i++)
        {
            float near = Mathf.Lerp(start, end, i / (float)stones), far = Mathf.Lerp(start, end, (i + 1f) / stones), size = thick * R(0.92f, 1.05f);
            Vector3 from = On(angle, near, Dome(near) - 0.03f), to = On(angle, far, Dome(far) - 0.03f), up = Vector3.Cross(to - from, side).normalized;
            if (up.y < 0f) up = -up;
            Vector3[] Loop(float t, float narrow) => shape.Select(p => Vector3.Lerp(from, to, t) + side * (p.x * size * narrow) + up * (p.y * size * narrow)).ToArray();
            Vector3[][] loops = { Loop(0f, 0.86f), Loop(0.07f, 1f), Loop(0.93f, 1f), Loop(1f, 0.86f) };
            Paint paint = Pale.Times(R(0.78f, 1.05f));
            for (int k = 0; k < 3; k++)
                for (int n = 0; n < shape.Length - 1; n++)
                {
                    Vector2 step = shape[n + 1] - shape[n];
                    Flat(s, paint, side * step.y - up * step.x, loops[k][n], loops[k][n + 1], loops[k + 1][n + 1], loops[k + 1][n]);
                }
        }
    }

    // ---- The dial from behind: everything is the wrong way round. Its part stands at the height of the middle.

    static Sculpt Dial()
    {
        var s = new Sculpt();
        Vector3 At(float radius, float hour, float before = 0f) => V(-Sin(hour * 30f) * radius, Cos(hour * 30f) * radius, DialGlass - before);
        float[] rings = { 0f, 0.42f, 1f, 1.55f, 2.35f, DialHole + 0.03f };
        const int pieces = 5, numerals = 3;
        for (int r = 0; r < rings.Length - 1; r++)
            for (int hour = 0; hour < 12; hour++)
            {
                // Old glass: no pane is like the next, and dust lies in the bottom ones.
                Paint pane = Glass.Times(R(0.6f, 1.05f) * (r == numerals ? 1f : 0.82f) * Mathf.Lerp(0.6f, 1f, (Cos(hour * 30f) + 1f) / 2f));
                for (int k = 0; k < pieces; k++)
                {
                    float a = hour - 0.5f + k / (float)pieces, b = hour - 0.5f + (k + 1f) / pieces;
                    if (r == 0) Flat(s, pane, Vector3.back, At(0f, 0f), At(rings[1], a), At(rings[1], b));
                    else Flat(s, pane, Vector3.back, At(rings[r], a), At(rings[r + 1], a), At(rings[r + 1], b), At(rings[r], b));
                }
            }
        for (int r = 1; r < rings.Length - 1; r++) s.Tube(Iron, Enumerable.Range(0, 61).Select(i => At(rings[r], i / 5f)).ToArray(), _ => r == 1 ? 0.045f : 0.03f, 6);
        for (int hour = 0; hour < 12; hour++)
        {
            s.Tube(Iron, 0.022f, 6, At(0.42f, hour + 0.5f), At(DialHole, hour + 0.5f));
            Numeral(s, hour, At(1.95f, hour, 0.012f));
        }
        for (int minute = 0; minute < 60; minute++) s.Beam(Iron, At(2.36f, minute / 5f), At(DialHole, minute / 5f), minute % 5 == 0 ? 0.03f : 0.01f, 0.02f);
        s.Lathe(Iron, V(0f, 0f, DialGlass), Vector3.back, 28, H(0.3f, 0f), H(0.28f, 0.04f), H(0.12f, 0.06f), H(0.07f, 0.09f), H(0.07f, 0.24f), H(0.05f, 0.26f), H(0.0005f, 0.265f));
        return s;
    }

    static void Numeral(Sculpt s, int hour, Vector3 place)
    {
        const float half = 0.27f, bold = 0.042f, fine = 0.022f;
        string signs = new[] { "XII", "I", "II", "III", "IIII", "V", "VI", "VII", "VIII", "IX", "X", "XI" }[hour];
        Vector3 up = V(-Sin(hour * 30f), Cos(hour * 30f), 0f), right = V(-up.y, up.x, 0f);
        float Wide(char sign) => sign == 'I' ? 0.13f : 0.29f;
        float x = -signs.Sum(Wide) / 2f, before = 0f;
        void Stroke(float low, float high, float thick)
        {
            Vector3 P(float a, float b) => place + right * a + up * b + Vector3.back * before;
            Flat(s, Ink, Vector3.back, P(low - thick, -half), P(low + thick, -half), P(high + thick, half), P(high - thick, half));
            // The next one crosses it, so it lies a little before it.
            before += 0.006f;
        }
        foreach (char sign in signs)
        {
            float middle = x + Wide(sign) / 2f;
            if (sign == 'I') Stroke(middle, middle, bold);
            else if (sign == 'V') { Stroke(middle, middle - 0.1f, bold); Stroke(middle, middle + 0.1f, fine); }
            else { Stroke(middle + 0.1f, middle - 0.1f, bold); Stroke(middle - 0.1f, middle + 0.1f, fine); }
            x += Wide(sign);
        }
    }

    // Points up along y.
    static Sculpt DialHand(float length, float wide)
    {
        var s = new Sculpt();
        foreach (float face in Sides)
        {
            float z = face * 0.012f;
            Flat(s, Ink, Vector3.forward * face, V(-wide * 0.6f, -length * 0.18f, z), V(wide * 0.6f, -length * 0.18f, z), V(wide * 0.3f, length * 0.62f, z), V(-wide * 0.3f, length * 0.62f, z));
            Flat(s, Ink, Vector3.forward * face, V(-wide * 0.8f, length * 0.78f, z), V(-wide * 0.3f, length * 0.62f, z), V(wide * 0.3f, length * 0.62f, z), V(wide * 0.8f, length * 0.78f, z), V(0f, length, z));
        }
        s.Lathe(Iron, V(0f, 0f, 0.02f), Vector3.back, 24, H(0.075f, -0.001f), H(wide * 1.3f, 0f), H(wide * 1.3f, 0.04f), H(0.075f, 0.045f));
        s.Tube(Ink, Enumerable.Range(0, 17).Select(i => i * 22.5f).Select(a => V(Sin(a) * wide * 1.15f, length * 0.5f + Cos(a) * wide * 1.15f, 0f)).ToArray(), _ => 0.022f, 6);
        return s;
    }

    // ---- The pendulum: the joint is at the top, straight down is the middle of the swing.

    static Sculpt Pendulum()
    {
        var s = new Sculpt();
        s.Lathe(Iron, V(0f, 0f, -0.13f), Vector3.forward, 28, H(0.08f, 0f), H(0.17f, 0.01f), H(0.19f, 0.03f), H(0.19f, 0.23f), H(0.17f, 0.25f), H(0.08f, 0.26f));
        Vector3 bob = V(0f, -PendulumLength, 0f);
        // Three rods next to each other, held by plates, as in an old regulator.
        const float first = -1f, last = 1.35f - PendulumLength;
        s.Tube(Iron, 0.05f, 12, V(0f, -0.15f, 0f), bob + Vector3.up * 0.7f);
        foreach (float side in Sides) s.Tube(Copper, 0.028f, 10, V(side * 0.13f, first, 0f), V(side * 0.13f, last, 0f));
        for (int i = 0; i < 6; i++) s.Box(i % 5 == 0 ? Copper : Iron, V(0f, Mathf.Lerp(first, last, i / 5f), 0f), V(0.21f, 0.06f, 0.06f), 0.025f);
        s.Lathe(Copper, bob + Vector3.up * 0.8f, Vector3.up, 24, H(0.06f, 0f), H(0.13f, 0.03f), H(0.15f, 0.1f), H(0.1f, 0.18f), H(0.12f, 0.24f), H(0.07f, 0.32f));
        foreach (float face in Sides)
        {
            Vector3 way = Vector3.forward * face;
            s.Lathe(Copper, bob, way, 64, H(BobRadius, 0f), H(BobRadius, 0.045f), H(BobRadius - 0.03f, 0.075f), H(BobRadius - 0.09f, 0.085f), H(BobRadius - 0.11f, 0.075f), H(0.66f, 0.15f), H(0.63f, 0.185f), H(0.58f, 0.195f), H(0.55f, 0.18f), H(0.4f, 0.215f), H(0.2f, 0.235f));
            s.Lathe(Iron, bob, way, 40, H(0.21f, 0.22f), H(0.21f, 0.25f), H(0.17f, 0.275f), H(0.1f, 0.285f), H(0.0005f, 0.29f));
            for (int i = 0; i < 12; i++) s.Lathe(Iron, bob + V(Sin(i * 30f) * 0.72f, Cos(i * 30f) * 0.72f, face * 0.115f), way, 12, H(0.045f, 0f), H(0.04f, 0.03f), H(0.02f, 0.045f), H(0.0005f, 0.049f));
        }
        return s;
    }

    // ---- Stairs, platform and lever

    static float StepAngle(float step) => StairStart + (StairEnd - StairStart) * step / Steps;

    static Sculpt Stairs()
    {
        var s = new Sculpt();
        const float thick = 0.035f;
        // A tread: a frame with bars across it, and a copper edge.
        void Tread(float from, float to, float y)
        {
            const int bars = 7;
            void Bar(Paint paint, float a0, float a1, float r0, float r1, float high)
            {
                Vector3[] top = { On(a0, r0, y + high), On(a1, r0, y + high), On(a1, r1, y + high), On(a0, r1, y + high) }, low = { On(a0, r0, y - thick), On(a1, r0, y - thick), On(a1, r1, y - thick), On(a0, r1, y - thick) };
                Vector3 middle = (top[0] + top[2]) / 2f;
                Flat(s, paint, Vector3.up, top);
                Flat(s, paint, Vector3.down, low);
                for (int i = 0; i < 4; i++) Flat(s, paint, (top[i] + top[(i + 1) % 4]) / 2f - middle, top[i], top[(i + 1) % 4], low[(i + 1) % 4], low[i]);
            }
            float nose = Mathf.Min(0.45f, (to - from) * 0.2f);
            Bar(Dark, from, from + nose, StairIn, StairOut, 0.006f);
            Bar(Plate, to - nose, to, StairIn, StairOut, 0f);
            for (int i = 0; i < bars; i++)
            {
                float near = Mathf.Lerp(StairIn, StairOut, i / (float)bars), share = i == 0 || i == bars - 1 ? 1f : 0.62f;
                Bar(Plate, from + nose, to - nose, near, near + (StairOut - StairIn) / bars * share, -0.004f);
            }
        }
        for (int i = 0; i < Steps; i++) Tread(StepAngle(i), StepAngle(i + 0.98f), (i + 1) * StepHigh);
        const int floors = 9;
        for (int i = 0; i < floors; i++) Tread(Mathf.Lerp(StairEnd, PlatformEnd, i / (float)floors), Mathf.Lerp(StairEnd, PlatformEnd, (i + 0.99f) / floors), Platform);

        // Along both sides, from the first step over the whole platform.
        float Height(float angle) => Mathf.Min(Platform, StepHigh + (angle - StairStart) / (StairEnd - StairStart) * (Platform - StepHigh));
        Vector3[] Along(float radius, float up, float from) => Enumerable.Range(0, 41).Select(i => Mathf.Lerp(from, PlatformEnd, i / 40f)).Select(a => On(a, radius, Height(a) + up)).ToArray();
        foreach (float radius in new[] { StairIn - 0.02f, StairOut + 0.02f })
        {
            Vector3[] line = Along(radius, -0.09f, StairStart);
            for (int i = 0; i < line.Length - 1; i++)
            {
                Vector3 up = Vector3.up * 0.13f, across = On(Mathf.Lerp(StairStart, PlatformEnd, (i + 0.5f) / 40f), 0.014f, 0f);
                foreach (float side in Sides) Flat(s, Iron, across * side, line[i] - up + across * side, line[i + 1] - up + across * side, line[i + 1] + up + across * side, line[i] + up + across * side);
                Flat(s, Iron, Vector3.up, line[i] + up - across, line[i + 1] + up - across, line[i + 1] + up + across, line[i] + up + across);
                Flat(s, Iron, Vector3.down, line[i] - up - across, line[i + 1] - up - across, line[i + 1] - up + across, line[i] - up + across);
            }
        }
        const float railHigh = 0.98f, railLow = 0.52f;
        s.Tube(Copper, Along(StairIn, railHigh, StairStart - 1f), _ => 0.026f, 10);
        s.Tube(Iron, Along(StairIn, railLow, StairStart), _ => 0.013f, 6);
        // The end of the platform is closed.
        s.Tube(Copper, 0.026f, 10, On(PlatformEnd, StairIn, Platform + railHigh), On(PlatformEnd, StairOut + 0.15f, Platform + railHigh));
        s.Tube(Iron, 0.013f, 6, On(PlatformEnd, StairIn, Platform + railLow), On(PlatformEnd, StairOut + 0.15f, Platform + railLow));
        void Baluster(Vector3 foot, bool isPost)
        {
            float r = isPost ? 0.026f : 0.011f;
            s.Lathe(Iron, foot, Vector3.up, isPost ? 12 : 7, H(r, -0.05f), H(r, 0.3f), H(r * 1.9f, 0.34f), H(r * 1.9f, 0.38f), H(r, 0.42f), H(r, railHigh));
            if (isPost) s.Lathe(Copper, foot + Vector3.up * railHigh, Vector3.up, 14, H(0.026f, 0f), H(0.035f, 0.03f), H(0.02f, 0.05f), H(0.045f, 0.08f), H(0.05f, 0.11f), H(0.035f, 0.145f), H(0.0005f, 0.16f));
        }
        const int balusters = 42;
        for (int i = 0; i <= balusters; i++)
        {
            float angle = Mathf.Lerp(StairStart, PlatformEnd, i / (float)balusters);
            Baluster(On(angle, StairIn, Height(angle)), i % 7 == 0);
        }
        for (int i = 1; i < 5; i++) Baluster(On(PlatformEnd, Mathf.Lerp(StairIn, StairOut, i / 5f), Platform), false);
        // Curled brackets in the wall carry the platform.
        foreach (float angle in new[] { -23f, -12.5f, -2f, 8.5f })
        {
            Vector3 P(float radius, float down) => On(angle, radius, Platform - down);
            s.Tube(Iron, Enumerable.Range(0, 13).Select(i => i * 7.5f).Select(a => P(Radius - 0.95f * (1f - Cos(a)), 1.02f - 0.92f * Sin(a))).ToArray(), _ => 0.028f, 8);
            s.Tube(Iron, Enumerable.Range(0, 19).Select(i => i / 18f).Select(t => P(6.7f + Cos(t * 540f) * 0.17f * (1f - 0.8f * t), 0.32f + Sin(t * 540f) * 0.17f * (1f - 0.8f * t))).ToArray(), _ => 0.014f, 6);
        }
        return s;
    }

    static void LeverBox(Sculpt s)
    {
        Face f = WallAt(LeverAngle);
        Quaternion turn = Quaternion.LookRotation(f.Out);
        s.Box(Iron, f.At(0f, LeverHigh, 0.13f), V(0.17f, 0.27f, 0.14f), 0.03f, turn);
        foreach (float side in Sides)
        {
            s.Box(Copper, f.At(side * 0.075f, LeverHigh, 0.29f), V(0.022f, 0.13f, 0.07f), 0.015f, turn);
            foreach (float up in Sides) s.Lathe(Copper, f.At(side * 0.13f, LeverHigh + up * 0.22f, 0.265f), f.Out, 10, H(0.022f, 0f), H(0.019f, 0.013f), H(0.0005f, 0.019f));
        }
        // A pipe takes the pull up into the frame of the dial.
        s.Tube(Dark, 0.035f, 10, f.At(0.1f, LeverHigh + 0.2f, 0.1f), f.At(0.1f, DialHigh - DialHole - 0.05f, 0.1f));
    }

    // Looks along +z, the arm stands up and forward.
    static Sculpt Lever()
    {
        var s = new Sculpt();
        Vector3 way = V(0f, 0.75f, 0.66f).normalized;
        s.Lathe(Iron, V(-0.1f, 0f, 0f), Vector3.right, 16, H(0.0005f, 0f), H(0.035f, 0.005f), H(0.035f, 0.195f), H(0.0005f, 0.2f));
        s.Lathe(Iron, Vector3.zero, way, 14, H(0.045f, -0.05f), H(0.04f, 0.02f), H(0.02f, 0.06f), H(0.017f, 0.36f), H(0.03f, 0.37f));
        s.Lathe(Grip, way * 0.37f, way, 18, H(0.03f, 0f), H(0.036f, 0.03f), H(0.033f, 0.1f), H(0.045f, 0.13f), H(0.04f, 0.17f), H(0.0005f, 0.19f));
        return s;
    }

    // Hangs from its joint on a chain.
    static Sculpt Weight(float length, float radius)
    {
        var s = new Sculpt();
        const float link = 0.115f;
        int links = Mathf.RoundToInt(length / link);
        for (int i = 0; i < links; i++)
        {
            Vector3 middle = Vector3.down * ((i + 0.5f) * link), wide = i % 2 == 0 ? Vector3.right : Vector3.forward;
            s.Tube(Iron, Enumerable.Range(0, 9).Select(k => k * 45f).Select(a => middle + wide * (Sin(a) * 0.032f) + Vector3.up * (Cos(a) * 0.068f)).ToArray(), _ => 0.011f, 5);
        }
        s.Lathe(Copper, Vector3.down * (links * link + 1.35f), Vector3.up, 36, H(0.0005f, 0f), H(radius * 0.35f, 0.02f), H(radius * 0.5f, 0.08f), H(radius * 0.9f, 0.12f), H(radius, 0.17f), H(radius, 0.26f), H(radius * 0.94f, 0.28f), H(radius * 0.94f, 1.02f), H(radius, 1.04f), H(radius, 1.12f), H(radius * 0.85f, 1.18f), H(radius * 0.3f, 1.24f), H(radius * 0.2f, 1.32f), H(0.0005f, 1.36f));
        return s;
    }

    // ---- The small clocks

    static SmallClock[] Clocks()
    {
        random = new System.Random(12);
        const int most = 38;
        var clocks = new List<SmallClock>();
        for (int tries = 0; tries < 3000 && clocks.Count < most; tries++)
        {
            int kind = clocks.Count % 3;
            float angle = R(24f, 256f), size = kind == 0 ? R(0.13f, 0.2f) : kind == 1 ? R(0.15f, 0.19f) : R(0.24f, 0.33f), y = R(1.25f, 3.75f);
            // A degree along the wall is 12 cm.
            if (Doors.Any(d => IsNear(d, angle, DoorAngle + 3f)) || Pillars.Any(p => IsNear(p, angle, 2.2f + size * 9f)) || y < 2.8f && Tall.Any(t => IsNear(t, angle, 6f + size * 9f)) || y > 1.7f && WallLamps.Any(l => IsNear(l, angle, 3.7f + size * 8f))) continue;
            Vector3 at = On(angle, Radius - 0.09f, y);
            if (clocks.Any(c => (c.At - at).magnitude < (c.Size + size) * 1.25f + (kind == 1 || c.Kind == 1 ? 0.2f : 0.03f))) continue;
            // The first one is right: twenty to twelve, as on the great dial.
            clocks.Add(new SmallClock(at, angle + 180f, size, clocks.Count == 0 ? 11f * 60f + 40f : R(0f, 719f), kind));
        }
        return clocks.ToArray();
    }

    // A flat pointer up along y that looks along +z.
    static void Hand(Sculpt s, float length, float wide, Quaternion turn, Vector3 at) =>
        Flat(s, Ink, turn * Vector3.forward, new[] { V(-wide * 0.7f, -length * 0.2f, 0f), V(wide * 0.7f, -length * 0.2f, 0f), V(wide, length * 0.7f, 0f), V(0f, length, 0f), V(-wide, length * 0.7f, 0f) }.Select(p => at + turn * p).ToArray());

    static Sculpt ClockBodies()
    {
        var s = new Sculpt();
        random = new System.Random(3);
        for (int i = 0; i < SmallClocks.Length; i++)
        {
            SmallClock clock = SmallClocks[i];
            Quaternion turn = Quaternion.Euler(0f, clock.Turn, 0f);
            Vector3 front = turn * Vector3.forward;
            float r = clock.Size, deep = r * 0.4f;
            Vector3 P(float x, float y, float z) => clock.At + turn * V(x, y, z);
            Paint body = clock.Kind == 1 ? Plate : i % 2 == 0 ? Copper : Dark;
            s.Lathe(body, clock.At, front, 32, H(r * 0.9f, -0.03f), H(r * 0.95f, deep * 0.5f), H(r * 1.08f, deep * 0.7f), H(r * 1.12f, deep), H(r * 1.08f, deep + 0.025f), H(r, deep + 0.03f), H(r * 0.96f, deep));
            s.Lathe(Enamel.Times(R(0.65f, 1f)), clock.At, front, 32, H(r * 0.97f, deep + 0.001f), H(0.0005f, deep + 0.004f));
            for (int hour = 0; hour < 12; hour++) Hand(s, r * (hour % 3 == 0 ? 0.16f : 0.1f), r * 0.03f, turn * Quaternion.Euler(0f, 0f, -hour * 30f), P(Sin(hour * 30f) * r * 0.76f, Cos(hour * 30f) * r * 0.76f, deep + 0.009f));
            Hand(s, r * 0.48f, r * 0.075f, turn * Quaternion.Euler(0f, 0f, -0.5f * clock.Minutes), P(0f, 0f, deep + 0.014f));
            s.Lathe(Copper, P(0f, 0f, deep + 0.004f), front, 10, H(r * 0.07f, 0f), H(r * 0.07f, 0.026f), H(0.0005f, 0.032f));
            if (clock.Kind == 0) s.Tube(body, Enumerable.Range(0, 11).Select(k => k * 36f).Select(a => P(Sin(a) * r * 0.22f, r * 1.3f + Cos(a) * r * 0.22f, deep * 0.6f)).ToArray(), _ => r * 0.05f, 6);
            if (clock.Kind != 1) continue;
            // A little house with a pointed roof and a pendulum that stopped long ago.
            s.Box(Plate, P(0f, -r * 0.9f, deep * 0.3f), V(r * 0.8f, r * 1.5f, deep * 0.42f), 0.02f, turn, 1);
            s.Prism(Dark, P(0f, r * 0.85f, deep * 0.35f), H(r * 1.35f, deep * 0.62f), P(0f, r * 2.3f, deep * 0.35f), H(0.004f, deep * 0.3f), turn);
            s.Box(Dark, P(0f, -r * 2.45f, deep * 0.35f), V(r * 0.95f, r * 0.09f, deep * 0.6f), 0.012f, turn, 1);
            s.Lathe(Copper, P(0f, -r * 1.15f, deep * 0.72f + 0.005f), Vector3.down, 6, H(0.004f, 0f), H(0.004f, r * 0.75f));
            s.Lathe(Worn, P(0f, -r * 1.95f, deep * 0.72f), front, 18, H(r * 0.2f, 0f), H(r * 0.18f, 0.012f), H(0.0005f, 0.018f));
        }
        return s;
    }

    // ---- What stops people. The pendulum is not in here: it moves.

    static RoomPlan.Box[] Solids()
    {
        var boxes = new List<RoomPlan.Box>();
        void Add(string name, float angle, float radius, float y, Vector3 size) => boxes.Add(new RoomPlan.Box(name, On(angle, radius, y), size, V(0f, angle, 0f)));
        const float whole = 2f * (Radius + Outer), wallMiddle = Radius + Outer / 2f;
        // As wide as the pieces have to be to close at the outside.
        float Wide(float radius, float degrees) => 2f * radius * Mathf.Tan(degrees / 2f * Mathf.Deg2Rad);
        Add("Floor", 0f, 0f, -0.25f, V(whole, 0.5f, whole));
        Add("Ceiling", 0f, 0f, Top + 0.25f, V(whole, 0.5f, whole));
        for (int i = 0; i < Doors.Length; i++)
        {
            float from = Doors[i] + DoorAngle, to = NextDoor(i) - DoorAngle;
            int pieces = Mathf.CeilToInt((to - from) / 10f);
            float each = (to - from) / pieces;
            for (int k = 0; k < pieces; k++) Add("Wall", from + (k + 0.5f) * each, wallMiddle, Top / 2f, V(Wide(Radius + Outer, each), Top, Outer));
            Face f = WallAt(Doors[i]);
            foreach (float side in Sides) boxes.Add(new RoomPlan.Box("Beside the door", f.At(side * (HoleHalf + FlatHalf) / 2f, Top / 2f, -Outer / 2f), V(FlatHalf - HoleHalf, Top, Outer), V(0f, Doors[i], 0f)));
            Add("Above the door", Doors[i], wallMiddle, (RoomPlan.HoleHigh + Top) / 2f, V(RoomPlan.HoleWide, Top - RoomPlan.HoleHigh, Outer));
        }
        foreach (float angle in Pillars) Add("Pillar", angle, Radius - 0.12f, WallTop / 2f, V(0.5f, WallTop, 0.24f));
        const float middle = (StairIn + StairOut) / 2f + 0.06f, wide = StairOut - StairIn + 0.12f, rail = 0.05f, railHigh = 1f;
        const int floors = 5;
        float step = (StairEnd - StairStart) / Steps, part = (PlatformEnd - StairEnd) / floors;
        for (int i = 0; i < Steps; i++)
        {
            Add("Step", StepAngle(i + 0.5f), middle, (i + 0.5f) * StepHigh, V(Wide(StairOut, step), StepHigh, wide));
            Add("Railing", StepAngle(i + 0.5f), StairIn - rail / 2f, (i + 1) * StepHigh + railHigh / 2f - 0.1f, V(Wide(StairOut, step), railHigh + 0.2f, rail));
        }
        for (int i = 0; i < floors; i++)
        {
            float angle = StairEnd + (i + 0.5f) * part;
            Add("Platform", angle, middle, Platform - 0.05f, V(Wide(StairOut, part), 0.1f, wide));
            Add("Railing", angle, StairIn - rail / 2f, Platform + railHigh / 2f, V(Wide(StairOut, part), railHigh, rail));
        }
        // Across the end of the platform.
        Add("Railing", PlatformEnd, middle, Platform + railHigh / 2f, V(rail, railHigh, wide));
        return boxes.ToArray();
    }
}
