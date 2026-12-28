using System.Linq;
using UnityEngine;
using static LootModels;

// Steps 5 to 12: what stands on the first ones, and far too high.
public static partial class Bedroom
{
    public static partial class Bomb
    {
        const float BarrelR = 0.225f, BarrelLong = 0.74f, BarrelTilt = 7f;
        static readonly Vector3 BarrelAt = V(-0.03f, 0.888f, -0.12f);

        // The top of the barrel at this place along the door.
        static float OnBarrel(float x) => BarrelAt.y + (x - BarrelAt.x) * Mathf.Tan(BarrelTilt * Mathf.Deg2Rad) + Belly(BarrelR, (x - BarrelAt.x) / BarrelLong + 0.5f);

        // Words on something round that lies along x, tilted around z. Up: how far they are turned over it.
        static void Side(Sculpt s, Paint paint, string words, Vector3 middle, float tilt, float radius, float length, float along, float up, float size, float room, float lean, bool isStruck)
        {
            var ink = new Ink(words.Length + 9);
            ink.Write(Blunt, words, H(-room / 2f, global::Ink.LineHigh * size / 2f), size, room, true);
            if (isStruck) foreach (float off in Sides) ink.Line(Blunt, H(-room * 0.42f, off * 0.012f - 0.012f), H(room * 0.42f, off * 0.02f + 0.012f), 0.009f, 0.003f);
            int first = s.Count;
            Quaternion lies = Quaternion.Euler(0f, 0f, tilt);
            foreach (Vector3 raw in ink.Points)
            {
                Vector3 p = Quaternion.Euler(0f, 0f, lean) * raw;
                float x = along - p.x, r = Belly(radius, x / length + 0.5f) + 0.0042f, a = up + p.y / r;
                s.Add(middle + lies * V(x, Mathf.Sin(a) * r, Mathf.Cos(a) * r), lies * V(0f, Mathf.Sin(a), Mathf.Cos(a)), paint);
            }
            for (int i = 0; i < ink.Triangles.Count; i += 3) s.Triangle(first + ink.Triangles[i], first + ink.Triangles[i + 1], first + ink.Triangles[i + 2]);
        }

        static void BigBarrel(Model m, Transform to)
        {
            var s = new Sculpt();
            Cask(s, Oak, BarrelR, BarrelLong, 20, 0.06f, 0.2f, 0.34f, 0.66f, 0.8f, 0.94f);
            Grime(s, 0, 0.5f, 0.1f);
            Quaternion lies = Quaternion.Euler(0f, 0f, BarrelTilt - 90f);
            s.Move(0, BarrelAt - lies * Vector3.up * BarrelLong / 2f, lies, 1f);
            // It was wine. Somebody changed that.
            Side(s, Tar, "WINE", BarrelAt, BarrelTilt, BarrelR, BarrelLong, 0f, 0.05f, 0.0075f, 0.22f, 0f, true);
            Side(s, White, "BOOM", BarrelAt, BarrelTilt, BarrelR, BarrelLong, 0.01f, 0.58f, 0.0115f, 0.3f, -4f, false);
            // Two ropes over it, down to the poles.
            foreach (float x in new[] { -0.215f, 0.21f })
            {
                Vector3 middle = V(x, BarrelAt.y + (x - BarrelAt.x) * 0.123f, BarrelAt.z);
                float r = Belly(BarrelR, (x - BarrelAt.x) / BarrelLong + 0.5f) + 0.012f;
                Vector3 Over(float a) => middle + V(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r);
                Vector3 front = V(x, Deck - 0.02f, 0.44f), back = V(x, Deck - 0.02f, -0.44f);
                var path = ShopReal.Along(12, t => Vector3.Lerp(front, Over(0.42f), t)).Concat(ShopReal.Along(24, t => Over(Mathf.Lerp(0.5f, Mathf.PI - 0.12f, t)))).Concat(ShopReal.Along(12, t => Vector3.Lerp(Over(Mathf.PI - 0.05f), back, t)));
                Cord(s, 0.0115f, path.ToArray());
                // Wound around itself, and knotted.
                Vector3 knot = Vector3.Lerp(front, Over(0.42f), 0.55f), way = (Over(0.42f) - front).normalized, aside = Vector3.Cross(way, Vector3.right);
                Cord(s, 0.009f, ShopReal.Along(60, t => { float a = t * 2f * Mathf.PI * 5f; return knot + way * (t * 0.085f) + (Vector3.right * Mathf.Cos(a) + aside * Mathf.Sin(a)) * 0.017f; }));
                Cord(s, 0.008f, ShopReal.Curve(20, knot, knot + V(0.03f, -0.01f, 0.03f), knot + V(0.035f, -0.07f, 0.035f), knot + V(0.028f, -0.12f, 0.03f)));
            }
            Fine(m, "Barrel", to, Vector3.zero, s, 4f);
        }

        static readonly Vector3 GaugeAt = V(0.3f, 0.945f, 0.155f), ValveAt = V(0.42f, 0.56f, 0.215f);

        static void Nut(Sculpt s, Vector3 at, Vector3 way, float size) => s.Lathe(Yellow, at - way * size * 0.5f, way, 6, H(size * 0.8f, 0f), H(size, size * 0.12f), H(size, size * 0.88f), H(size * 0.8f, size));

        // Looks along +z.
        static void Gauge(Sculpt s, Vector3 at)
        {
            s.Lathe(Yellow, at - V(0f, 0f, 0.02f), Vector3.forward, 32, H(0f, 0f), H(0.05f, 0.001f), H(0.056f, 0.008f), H(0.056f, 0.026f), H(0.06f, 0.028f), H(0.059f, 0.036f), H(0.05f, 0.036f), H(0.048f, 0.026f));
            s.Lathe(Cream, at, Vector3.forward, 32, H(0.05f, 0.004f), H(0f, 0.0045f));
            for (int i = 0; i <= 10; i++)
            {
                // From the lower left to the lower right of who reads it, red at the end.
                Vector3 way = Quaternion.Euler(0f, 0f, 120f - i * 24f) * Vector3.up;
                way = V(-way.x, way.y, 0f);
                Lean.Stroke(s, i > 6 ? Valve : Black, at + way * 0.034f + V(0f, 0f, 0.0056f), at + way * 0.045f + V(0f, 0f, 0.0054f), Vector3.forward, i > 6 ? 0.0032f : 0.0016f);
            }
        }

        static Sculpt ValveWheel()
        {
            var wheel = new Sculpt();
            Ironwork.Hoop(wheel, Valve, Vector3.zero, Vector3.forward, 0.072f, 0.0095f, 40, 9);
            for (int i = 0; i < 4; i++) wheel.Box(Valve, Quaternion.Euler(0f, 0f, i * 90f + 20f) * V(0.038f, 0f, 0f), V(0.034f, 0.0075f, 0.005f), 0.003f, Quaternion.Euler(0f, 0f, i * 90f + 20f), 1);
            wheel.Lathe(Valve, V(0f, 0f, -0.009f), Vector3.forward, 16, H(0f, 0f), H(0.02f, 0f), H(0.02f, 0.016f), H(0f, 0.018f));
            Bolt(wheel, Yellow, V(0f, 0f, 0.008f), Vector3.forward, 0.011f);
            Spots(wheel, 0, RustDark, 0.45f, 60f);
            return wheel;
        }

        // Out of the chapel. Nobody will miss them.
        static void OrganPipes(Model m, Transform to)
        {
            var s = new Sculpt();
            (float x, float r, float top)[] pipes = { (0.67f, 0.046f, 1.46f), (0.572f, 0.041f, 1.31f), (0.485f, 0.036f, 1.19f), (0.408f, 0.031f, 1.09f) };
            foreach ((float x, float r, float top) in pipes)
            {
                Vector3 foot = V(x, Deck, -0.355f);
                const float cut = 0.19f;
                float high = top - Deck;
                s.Lathe(Pewter.Times(R(0.85f, 1.1f)), foot, Vector3.up, 26, H(0.012f, 0f), H(r * 0.98f, cut - 0.012f), H(r, cut - 0.006f));
                s.Lathe(Pewter.Times(R(0.9f, 1.15f)), foot, Vector3.up, 26, H(r, cut + 0.03f), H(r, high - 0.012f), H(r * 1.06f, high - 0.01f), H(r * 1.06f, high), H(r * 0.9f, high), H(r * 0.88f, high - 0.05f));
                s.Lathe(Black, foot + Vector3.up * (high - 0.05f), Vector3.up, 26, H(r * 0.9f, 0f), H(0f, 0f));
                // Where the air comes out.
                s.Lathe(Black, foot, Vector3.up, 26, H(r * 0.9f, cut - 0.008f), H(r * 0.9f, cut + 0.032f));
                foreach (float side in Sides) s.Box(Pewter, foot + V(side * r * 0.9f, cut + 0.012f, r * 0.35f), V(0.003f, 0.024f, r * 0.55f), 0.001f, null, 1);
            }
            // A rail and iron staples keep them together.
            s.Box(Tarred, V(0.545f, 0.86f, -0.296f), V(0.19f, 0.026f, 0.012f), 0.004f, Quaternion.Euler(0f, 0f, 1.5f), 1);
            foreach ((float x, float r, _) in pipes) s.Tube(Iron, ShopReal.Along(14, t => { float a = Mathf.Lerp(-0.2f, Mathf.PI + 0.2f, t); return V(x + Mathf.Cos(a) * (r + 0.005f), 0.86f, -0.353f - Mathf.Sin(a) * (r + 0.005f)); }), _ => 0.0055f, 6);
            Grime(s, 0, 0.35f, 0.3f);

            // Steam goes where it wants, so somebody bent it a road: out of the lid, round and round, into the dynamite.
            int road = s.Count;
            Vector3 lid = BoilerAt + V(0f, 0.6f, 0f);
            Vector3 Coil(float t) { float a = t * 2f * Mathf.PI * 5f; return V(0.29f - 0.125f * t, 0.70f + Mathf.Cos(a) * 0.058f, 0.215f + Mathf.Sin(a) * 0.058f); }
            s.Tube(Copper, ShopReal.Curve(30, lid, lid + V(0f, 0.07f, 0f), V(0.415f, 0.9f, 0.02f), V(0.39f, 0.905f, 0.13f), V(0.345f, 0.88f, 0.175f), V(0.3f, 0.83f, 0.19f), Coil(0f)), _ => 0.0155f, 14);
            s.Tube(Copper, ShopReal.Along(100, Coil), _ => 0.0125f, 9);
            s.Tube(Copper, ShopReal.Curve(24, Coil(1f), V(0.13f, 0.735f, 0.24f), V(0.115f, 0.66f, 0.25f), V(0.125f, 0.52f, 0.25f), V(0.12f, 0.36f, 0.25f), V(0.11f, 0.33f, 0.25f)), _ => 0.0125f, 9);
            Nut(s, lid + V(0f, 0.03f, 0f), Vector3.up, 0.03f);
            Nut(s, V(0.293f, 0.79f, 0.202f), Vector3.up, 0.025f);
            Nut(s, V(0.12f, 0.57f, 0.25f), Vector3.up, 0.022f);
            Nut(s, V(0.12f, 0.365f, 0.25f), Vector3.up, 0.026f);
            // The stub for the wheel.
            s.Lathe(Yellow, V(0.42f, 0.56f, 0.12f), Vector3.forward, 20, H(0.04f, 0f), H(0.042f, 0.022f), H(0.024f, 0.03f), H(0.022f, 0.06f), H(0.03f, 0.066f), H(0.03f, 0.08f), H(0.01f, 0.082f), H(0.01f, 0.11f), H(0f, 0.111f));
            s.Tube(Yellow, 0.009f, 9, V(0.35f, 0.885f, 0.165f), V(0.32f, 0.915f, 0.15f), GaugeAt - V(0f, 0f, 0.02f));
            Gauge(s, GaugeAt);
            Spots(s, road, Verdigris, 0.35f, 19f, 0.5f);
            Grime(s, road, 0.3f, 0.2f);
            Fine(m, "Pipes", to, Vector3.zero, s, 4f);
            Fine(m, "Valve", to, ValveAt + V(0f, 0f, 0.012f), ValveWheel(), 3f);

            var needle = new Sculpt();
            Hand(needle, 0f, 0.04f, 0.0028f, 0f);
            needle.Lathe(Yellow, Vector3.zero, Vector3.forward, 10, H(0.006f, 0f), H(0.005f, 0.004f), H(0f, 0.005f));
            Fine(m, "Needle", to, GaugeAt + V(0f, 0f, 0.0075f), needle, 3f);
        }

        // Radius and teeth keep one measure, or they do not turn together.
        const float Tooth = 0.2f / 24f, WheelsAt = 0.335f;
        // The way from the first to the second and from the second to the third, in degrees.
        const float ToSecond = 50f, ToThird = 115f;
        public static readonly int[] Teeth = { 24, 10, 15 };
        public static readonly string[] WheelNames = { "Wheel 1", "Wheel 2", "Wheel 3" };

        // A tooth of the one stands before a gap of the other.
        static float[] Meshed()
        {
            float second = ToSecond + 180f + 180f / Teeth[1], part = Mathf.Repeat(ToThird - second, 360f / Teeth[1]) * Teeth[1] / 360f;
            return new[] { ToSecond, second, ToThird + 180f + (part + 0.5f) * 360f / Teeth[2] };
        }

        static Vector3[] Train(Vector3 first, float tooth)
        {
            Vector3 Way(float turn) => Quaternion.Euler(0f, 0f, turn) * Vector3.right;
            Vector3 second = first + Way(ToSecond) * (Teeth[0] + Teeth[1]) * tooth;
            return new[] { first, second, second + Way(ToThird) * (Teeth[1] + Teeth[2]) * tooth };
        }

        static void Spring(Sculpt s, Vector3 at, float wide) => s.Tube(Steel, ShopReal.Along(120, t => { float a = t * 2f * Mathf.PI * 6f, r = wide * Mathf.Lerp(0.23f, 1f, t); return at + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f); }), _ => wide * 0.05f, 5);

        static void Bar(Sculpt s, Vector3 a, Vector3 b, float wide) => s.Box(Iron, (a + b) / 2f, V((b - a).magnitude / 2f + wide * 0.6f, wide, 0.007f), 0.003f, Quaternion.FromToRotation(Vector3.right, b - a), 1);

        // Half the works of a tower clock.
        static void Clockworks(Model m, Transform to)
        {
            var s = new Sculpt();
            Vector3[] at = Train(V(-0.47f, 0.5f, WheelsAt), Tooth);
            Vector3 Behind(int i) => at[i] + V(0f, 0f, -0.06f);
            const float back = WheelsAt - 0.06f;
            Bar(s, V(-0.62f, Deck, back), Behind(0), 0.018f);
            Bar(s, V(-0.32f, Deck, back), Behind(0), 0.018f);
            Bar(s, Behind(0), Behind(1), 0.017f);
            Bar(s, Behind(1), Behind(2), 0.015f);
            Bar(s, Behind(0) + V(0f, 0f, -0.012f), Behind(2) + V(0f, 0f, -0.012f), 0.015f);
            foreach (float x in new[] { -0.62f, -0.32f })
            {
                s.Box(Iron, V(x, Deck + 0.006f, back + 0.02f), V(0.032f, 0.006f, 0.034f), 0.003f, null, 1);
                Bolt(s, Steel, V(x, Deck + 0.011f, back + 0.034f), Vector3.up, 0.012f);
            }
            for (int i = 0; i < 3; i++)
            {
                s.Lathe(Steel, Behind(i) - V(0f, 0f, 0.014f), Vector3.forward, 14, H(0f, 0f), H(0.02f, 0f), H(0.02f, 0.012f), H(0.0095f, 0.014f), H(0.0095f, 0.1f), H(0f, 0.102f));
                Bolt(s, Yellow, Behind(i) + V(0f, 0f, 0.007f), Vector3.forward, 0.024f);
            }
            Spring(s, Behind(0) + V(0f, 0f, 0.026f), 0.085f);
            Grime(s, 0, 0.45f, 0.25f);
            Fine(m, "Frame", to, Vector3.zero, s, 3f);

            float[] turns = Meshed();
            for (int i = 0; i < 3; i++) Fine(m, WheelNames[i], to, at[i], ClockWheel(i, Tooth, i == 0), 4f, Quaternion.Euler(0f, 0f, turns[i]));
        }

        static Sculpt ClockWheel(int i, float tooth, bool hasCrank)
        {
            var wheel = new Sculpt();
            Paint[] paints = { Rust, Yellow, Steel };
            Cog(wheel, paints[i], Teeth[i] * tooth, Teeth[i], i == 1 ? 0.016f : 0.0115f, i == 0 ? 6 : i == 1 ? 4 : 5, i == 1 ? Iron : Yellow);
            if (hasCrank)
            {
                // To wind it up by hand.
                wheel.Box(Iron, V(0.07f, 0f, 0.05f), V(0.09f, 0.013f, 0.006f), 0.003f, null, 1);
                wheel.Lathe(Iron, V(0.15f, 0f, 0.045f), Vector3.forward, 10, H(0.008f, 0f), H(0.008f, 0.02f));
                wheel.Lathe(Oak, V(0.15f, 0f, 0.062f), Vector3.forward, 18, H(0.012f, 0f), H(0.017f, 0.012f), H(0.0145f, 0.035f), H(0.0185f, 0.066f), H(0.012f, 0.078f), H(0f, 0.08f));
            }
            Spots(wheel, 0, RustDark, i == 0 ? 0.4f : 0.3f, 30f, 0.6f);
            Grime(wheel, 0, 0.35f, 0f);
            return wheel;
        }

        static void Sacks(Model m, Transform to)
        {
            var s = new Sculpt();
            void Sack(Vector3 foot, float r, float high, float turn, float lean, Paint inside, string words, float size)
            {
                int first = s.Count;
                float phase = foot.x * 20f;
                // Full below, tied, and open like a flower above the rope.
                float Wide(float t) => t < 0.72f ? r * (0.78f + 0.3f * Mathf.Sin(Mathf.Pow(t / 0.72f, 0.75f) * Mathf.PI * 0.86f) - 0.36f * Mathf.Pow(t / 0.72f, 5f)) : r * Mathf.Lerp(0.42f, 0.66f, ShopReal.Step(0.76f, 1f, t));
                Vector3 At(float t, float c)
                {
                    float a = c * 2f * Mathf.PI, fold = ShopReal.Step(0.4f, 0.74f, t), wide = Wide(Mathf.Max(t, 0f)) * (1f + 0.02f * Mathf.Sin(a * 2f + phase) + 0.03f * Mathf.Sin(a * 5f + phase + t * 5f) + 0.17f * fold * Mathf.Sin(a * 9f + phase));
                    return V(Mathf.Cos(a) * wide, t * high, Mathf.Sin(a) * wide * 0.94f);
                }
                HallFurniture.Soft(s, Jute, 30, 57, (t, c) => At(t, 1f - c), (t, c) => (0.72f + 0.35f * Patches(At(t, 1f - c), 17f)) * (1f - 0.35f * ShopReal.Step(0.4f, 0.74f, t) * (0.5f - 0.5f * Mathf.Sin((1f - c) * 2f * Mathf.PI * 9f + phase))));
                HallFurniture.Soft(s, Jute, 6, 57, (t, c) => { Vector3 p = At(0.99f - t * 0.24f, c); return V(p.x * 0.96f, p.y, p.z * 0.96f); }, (t, c) => 0.6f - 0.35f * t);
                foreach (int k in new[] { 0, 1, 2 }) Cord(s, 0.0055f, ShopReal.Along(30, t => { float a = t * 2f * Mathf.PI; return V(Mathf.Cos(a) * r * 0.5f, high * 0.735f + k * 0.009f + 0.004f * Mathf.Sin(a), Mathf.Sin(a) * r * 0.48f); }));
                Around(s, Tar, Blunt, words, high * 0.33f, y => Wide(y / high) * 1.035f, size, r * 2.2f, 0f, 2f);
                // Dusty with what is in it.
                s.Shade(first, (p, n, c) => ShopReal.Mix(c, inside.Color, 0.5f * ShopReal.Step(0.5f, 0.75f, Patches(p + V(phase, 0f, 0f), 15f))));
                s.Move(first, foot, Quaternion.Euler(0f, turn, lean), 1f);
            }
            Sack(V(0.36f, Deck, 0.3f), 0.128f, 0.36f, 4f, 3f, White, "SALT PETER", 0.0055f);
            Sack(V(0.595f, Deck, 0.27f), 0.112f, 0.31f, 24f, -6f, Sulphur, "SUL PHUR", 0.0052f);
            Grime(s, 0, 0.35f, 0.1f);
            Mound(s, Sulphur, V(0.63f, Deck + 0.001f, 0.385f), 0.06f, 0.018f, 2f);
            Mound(s, White, V(0.45f, Deck + 0.001f, 0.41f), 0.045f, 0.012f, 5f);
            Fine(m, "Sacks", to, Vector3.zero, s, 4f);
        }

        static void ChurchBell(Model m, Transform to)
        {
            var s = new Sculpt();
            Vector3 hangs = V(-0.4f, 1.435f, -0.12f);
            // A bracket of a lantern, square iron, with a curl on it.
            Vector3[] arm = ShopReal.Curve(30, V(-0.655f, Deck, -0.12f), V(-0.665f, 0.6f, -0.12f), V(-0.67f, 1.1f, -0.12f), V(-0.65f, 1.34f, -0.12f), V(-0.56f, 1.475f, -0.12f), V(-0.42f, 1.5f, -0.12f), V(-0.33f, 1.47f, -0.12f), V(-0.3f, 1.42f, -0.12f), V(-0.33f, 1.4f, -0.12f));
            s.Tube(Iron, arm, t => t > 0.8f ? Mathf.Lerp(0.0165f, 0.008f, (t - 0.8f) / 0.2f) : 0.0165f, 6);
            s.Tube(Iron, ShopReal.Along(50, t => { float a = Mathf.Lerp(0f, 4.2f * Mathf.PI, t), r = Mathf.Lerp(0.075f, 0.012f, t); return V(-0.585f, 1.29f, -0.12f) + V(-Mathf.Cos(a) * r, -Mathf.Sin(a) * r, 0f); }), t => Mathf.Lerp(0.009f, 0.0055f, t), 7);
            s.Box(Iron, V(-0.655f, Deck + 0.007f, -0.12f), V(0.035f, 0.007f, 0.05f), 0.003f, null, 1);
            foreach (float z in Sides) Bolt(s, Steel, V(-0.655f, Deck + 0.013f, -0.12f + z * 0.034f), Vector3.up, 0.011f);
            // Tied to the keg, because it fell twice.
            Cord(s, 0.0085f, ShopReal.Along(80, t => { float a = t * 2f * Mathf.PI * 4f; return V(-0.625f + Mathf.Cos(a) * 0.05f, 0.46f + t * 0.05f, -0.12f + Mathf.Sin(a) * 0.027f); }));
            Cord(s, 0.0085f, ShopReal.Curve(24, V(-0.66f, 1.02f, -0.1f), V(-0.55f, 0.98f, -0.06f), V(-0.42f, 0.96f, 0.02f), V(-0.35f, 0.9f, 0.085f)));
            s.Tube(Iron, ShopReal.Curve(14, hangs + V(0f, 0.062f, 0f), hangs + V(0f, 0.035f, 0.018f), hangs + V(0f, 0.008f, 0.012f), hangs, hangs + V(0f, 0.012f, -0.014f)), _ => 0.0065f, 7);
            Grime(s, 0, 0.4f, 0.2f);
            Spots(s, 0, RustDark, 0.4f, 21f, 0.7f);
            Fine(m, "Bracket", to, Vector3.zero, s, 3f);

            var bell = new Sculpt();
            const float mouth = 0.128f, high = 0.215f;
            Vector2[] Smooth(params Vector2[] p) => ShopReal.Curve(26, p.Select(q => (Vector3)q).ToArray()).Select(q => (Vector2)q).ToArray();
            Vector3 foot = V(0f, -0.045f - high, 0f);
            bell.Lathe(Yellow.Times(0.85f), foot, Vector3.up, 52, Smooth(H(mouth, 0f), H(mouth * 0.98f, 0.014f), H(mouth * 0.83f, 0.045f), H(mouth * 0.69f, 0.09f), H(mouth * 0.61f, 0.14f), H(mouth * 0.56f, 0.175f), H(mouth * 0.42f, 0.2f), H(mouth * 0.12f, high)));
            foreach (float y in new[] { 0.028f, 0.036f, 0.15f, 0.158f }) Ironwork.Hoop(bell, Yellow, foot + Vector3.up * y, Vector3.up, mouth * (y < 0.05f ? 0.9f : 0.605f), 0.0032f, 44, 5);
            bell.Lathe(Black, foot + Vector3.up * 0.001f, Vector3.down, 44, H(mouth * 0.95f, 0f), H(0f, -0.06f));
            bell.Lathe(Yellow, foot, Vector3.down, 44, H(mouth, 0f), H(mouth * 0.93f, 0f));
            bell.Lathe(Iron, foot + Vector3.up * 0.06f, Vector3.down, 12, H(0.007f, 0f), H(0.008f, 0.06f), H(0.022f, 0.072f), H(0.024f, 0.086f), H(0.014f, 0.1f), H(0f, 0.103f));
            Ironwork.Hoop(bell, Yellow, V(0f, -0.022f, 0f), Vector3.right, 0.022f, 0.0075f, 20, 8);
            Spots(bell, 0, Verdigris, 0.5f, 16f, 0.65f);
            Grime(bell, 0, 0.35f, 0.3f);
            Fine(m, "Bell", to, hangs, bell, 4f);
        }

        static void Rockets(Model m, Transform to)
        {
            var s = new Sculpt();
            Vector3 tied = V(0.63f, 0.74f, -0.17f);
            (string hex, string band, float side, float ahead, float length, float r)[] all =
            {
                ("#8f2a22", "#cbb477", 13f, -5f, 0.62f, 0.034f), ("#2c4a68", "#c8bfa0", 25f, 7f, 0.55f, 0.031f), ("#b0842f", "#6d1f1a", 36f, -3f, 0.5f, 0.031f), ("#3f6a4a", "#cbb477", 5f, 9f, 0.5f, 0.029f), ("#6b2f5c", "#c8bfa0", 28f, 21f, 0.42f, 0.028f),
            };
            for (int k = 0; k < all.Length; k++)
            {
                var one = all[k];
                Quaternion lean = Quaternion.Euler(one.ahead, 0f, -one.side);
                Vector3 way = lean * Vector3.up, foot = tied + V((k - 2) * 0.012f, 0f, (k % 2) * 0.02f), body = foot + way * one.length, along = lean * Vector3.forward;
                s.Tube(Bare.Times(R(0.8f, 1.1f)), 0.0068f, 7, foot - way * Mathf.Min(0.5f, (foot.y - Deck - 0.01f) / way.y), body + way * 0.16f);
                float r = one.r;
                const float high = 0.2f;
                Vector3 axis = body + along * (r + 0.006f);
                int first = s.Count;
                Paint paper = Paint.Of(one.hex, 0.2f), pale = Paint.Of(one.band, 0.2f);
                s.Lathe(paper, axis, way, 24, Enumerable.Range(0, 15).Select(i => H(r, high * i / 14f)).ToArray());
                s.Shade(first, (p, n, c) => c * (0.75f + 0.4f * Patches(p, 30f)) * (Mathf.Abs(Vector3.Dot(p - axis, way) - high / 2f) > high * 0.44f ? 0.7f : 1f));
                // Stripes go round it.
                for (int turn = 0; turn < 3; turn++)
                    s.Sheet(pale, (t, c) => { float a = t * 1.6f * Mathf.PI + turn * 2f * Mathf.PI / 3f + k, y = Mathf.Lerp(0.012f, high - 0.03f, t) + c * 0.018f; Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)); return (axis + lean * (o * (r + 0.0012f) + Vector3.up * y), lean * o); }, 22, 2);
                s.Lathe(pale.Times(0.9f), axis + way * high, way, 24, H(r * 1.32f, -0.004f), H(r * 1.34f, 0f), H(r * 0.7f, 0.045f), H(0.0015f, 0.092f));
                s.Lathe(Gunpowder, axis, -way, 20, H(r, 0f), H(r * 0.6f, 0f), H(r * 0.35f, 0.012f), H(0f, 0.012f));
                // Their tails come together below.
                Wire(s, Fuse, 0.0032f, axis, axis - way * 0.05f + V(0.02f, 0f, 0.01f), Vector3.Lerp(foot, axis, 0.4f) + V(0.02f, 0f, 0.03f), tied + V(0.01f, 0.03f, 0.05f), tied + V(-0.05f, -0.04f, 0.06f));
            }
            Cord(s, 0.006f, ShopReal.Along(110, t => { float a = t * 2f * Mathf.PI * 7f; return tied + V(Mathf.Cos(a) * 0.045f, (t - 0.5f) * 0.05f, 0.01f + Mathf.Sin(a) * 0.027f); }));
            Grime(s, 0, 0.3f, 0.2f);
            // Turns where it is tied.
            for (int i = 0; i < s.Count; i++) s.Points[i] -= tied;
            Fine(m, "Rockets", to, tied, s, 4f);
        }

        // From the witch room. It was already warm.
        static void Demijohn(Model m, Transform to)
        {
            var s = new Sculpt();
            const float x = 0.135f, r = 0.125f, fill = 0.165f, shoulder = 0.0935f;
            Vector3 foot = V(x, OnBarrel(x) - 0.012f, -0.12f);
            float Wide(float y) => y < 0.2f ? r * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow((y - 0.115f) / 0.128f, 2f))) : Mathf.Lerp(shoulder, 0.027f, ShopReal.Step(0.2f, 0.255f, y));
            Paint glass = Paint.Of("#20382a", 0.92f), brew = Paint.Of("#58b04a", 0.9f, 0f, 0.55f), light = Paint.Of("#b6f07a", 0.9f, 0f, 1.3f);
            Vector2[] Side(float from, float till, int steps) => Enumerable.Range(0, steps + 1).Select(i => { float y = Mathf.Lerp(from, till, i / (float)steps); return H(Wide(y), y); }).ToArray();
            s.Lathe(brew, foot, Vector3.up, 40, Side(0.004f, fill, 14));
            // Thicker where it has sunk.
            s.Shade(0, (p, n, c) => c * Mathf.Lerp(0.45f, 1.25f, Mathf.Clamp01((p.y - foot.y) / fill)) * (0.75f + 0.5f * Patches(p, 21f)));
            s.Lathe(light, foot, Vector3.up, 40, H(Wide(fill) + 0.0008f, fill), H(Wide(fill + 0.006f) + 0.0008f, fill + 0.006f));
            s.Lathe(glass, foot, Vector3.up, 40, Side(fill + 0.006f, 0.33f, 14).Concat(new[] { H(0.034f, 0.332f), H(0.035f, 0.344f), H(0.028f, 0.347f), H(0f, 0.347f) }).ToArray());
            for (int i = 0; i < 16; i++)
            {
                float a = R(0f, 6.28f), y = R(0.05f, fill - 0.01f), size = R(0.0035f, 0.009f);
                Egg(s, light, foot + V(Mathf.Cos(a) * (Wide(y) - size * 0.25f), y, Mathf.Sin(a) * (Wide(y) - size * 0.25f)), Vector3.one * size, null, 6, 8);
            }
            int rest = s.Count;
            // A basket without its upper half.
            for (int i = 0; i < 9; i++)
            {
                float y = 0.012f + i * 0.0105f, phase = i * Mathf.PI;
                s.Tube(Hemp.Times(R(0.75f, 1.05f)), ShopReal.Along(56, t => { float a = t * 2f * Mathf.PI; return foot + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Wide(Mathf.Max(y, 0.03f)) + 0.006f + 0.0032f * Mathf.Sin(a * 14f + phase)) + Vector3.up * y; }), _ => 0.0058f, 5);
            }
            for (int i = 0; i < 14; i++) { float a = i * 2f * Mathf.PI / 14f, end = i % 4 == 1 ? 0.14f : 0.112f; s.Tube(Bare, ShopReal.Along(5, t => { float y = Mathf.Lerp(0.01f, end, t); return foot + V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Wide(Mathf.Max(y, 0.03f)) + 0.009f) + Vector3.up * y; }), _ => 0.0036f, 5); }
            // Tied down, corked, and joined to the steam.
            Cord(s, 0.0062f, ShopReal.Along(30, t => { float a = t * 2f * Mathf.PI; return foot + V(Mathf.Cos(a) * 0.036f, 0.262f, Mathf.Sin(a) * 0.036f); }));
            foreach (float side in Sides) Cord(s, 0.0062f, ShopReal.Curve(26, foot + V(0f, 0.262f, side * 0.036f), foot + V(side * 0.03f, 0.2f, side * 0.105f), foot + V(side * 0.035f, 0.115f, side * 0.139f), foot + V(side * 0.03f, 0f, side * 0.14f), foot + V(side * 0.02f, -0.09f, side * 0.2f)));
            s.Lathe(Bare, foot + Vector3.up * 0.335f, Vector3.up, 14, H(0.024f, 0f), H(0.027f, 0.03f), H(0f, 0.032f));
            Wire(s, Paint.Of("#4a2a20", 0.35f), 0.0088f, foot + V(0f, 0.36f, 0f), foot + V(0.01f, 0.42f, 0f), foot + V(0.09f, 0.455f, 0.01f), foot + V(0.2f, 0.37f, 0.015f), foot + V(0.265f, 0.16f, 0.03f), foot + V(0.3f, -0.08f, 0.04f), BoilerAt + V(-0.03f, 0.58f, 0.03f));
            Grime(s, rest, 0.4f, 0.2f);
            Fine(m, "Demijohn", to, Vector3.zero, s, 5f);
        }

        static readonly Vector3 BoxAt = V(-0.13f, OnBarrel(-0.13f) + 0.062f, -0.115f);
        public const string SparksName = "Sparks fly here";

        // The one thing that everybody wants to push.
        static void BlastingBox(Model m, Transform to)
        {
            var s = new Sculpt();
            Vector3 half = V(0.115f, 0.078f, 0.09f);
            Quaternion lies = Quaternion.Euler(0f, 5f, 4f);
            Vector3 On(float x, float y, float z) => BoxAt + lies * V(x, y, z);
            for (int row = 0; row < 3; row++)
                foreach (float side in Sides)
                {
                    float y = (row - 1f) * half.y * 0.66f;
                    s.Box(Laid.Times(R(0.8f, 1.2f)), On(0f, y, side * half.z), V(half.x, half.y / 3f - 0.0015f, 0.008f), 0.003f, lies, 1);
                    s.Box(Laid.Times(R(0.8f, 1.2f)), On(side * half.x, y, 0f), V(0.008f, half.y / 3f - 0.0015f, half.z + 0.007f), 0.003f, lies, 1);
                }
            s.Box(Laid.Times(0.85f), On(0f, half.y, 0f), V(half.x + 0.014f, 0.0085f, half.z + 0.014f), 0.004f, lies, 1);
            foreach (float a in Sides) foreach (float b in Sides) foreach (float c in Sides)
            {
                s.Box(Yellow, On(a * (half.x + 0.0035f), b * half.y * 0.72f, c * (half.z + 0.0035f)), V(0.018f, 0.018f, 0.007f), 0.003f, lies, 1);
                Bolt(s, Yellow, On(a * (half.x - 0.004f), b * half.y * 0.72f, c * (half.z + 0.0105f)), lies * V(0f, 0f, c), 0.0045f);
            }
            s.Lathe(Yellow, On(0f, half.y + 0.008f, 0f), lies * Vector3.up, 24, H(0.036f, 0f), H(0.036f, 0.007f), H(0.018f, 0.012f), H(0.017f, 0.028f), H(0.0125f, 0.029f));
            Grime(s, 0, 0.45f, 0.25f);
            // Two posts, a hand apart, and what is tied to them.
            foreach (float side in Sides) s.Lathe(Yellow, On(side * 0.045f, 0.012f, half.z + 0.008f), lies * Vector3.forward, 14, H(0.016f, 0f), H(0.016f, 0.004f), H(0.006f, 0.005f), H(0.006f, 0.02f), H(0.013f, 0.021f), H(0.013f, 0.031f), H(0f, 0.034f));
            Vector3 left = On(0.045f, 0.012f, half.z + 0.022f), right = On(-0.045f, 0.012f, half.z + 0.022f);
            Wire(s, RedWire, 0.0058f, left, left + V(0.03f, -0.04f, 0.04f), V(0f, 0.98f, 0.15f), V(0.06f, 0.82f, 0.19f), V(0.075f, 0.68f, 0.21f), ClockAt + V(0.05f, 0.1f, -0.045f));
            Wire(s, BlackWire, 0.0058f, right, right + V(-0.02f, -0.05f, 0.05f), V(-0.17f, 0.96f, 0.17f), V(-0.14f, 0.8f, 0.2f), V(-0.12f, 0.68f, 0.21f), ClockAt + V(-0.05f, 0.09f, -0.045f));
            Wire(s, RedWire, 0.0058f, left, left + V(0.07f, 0f, 0.05f), V(0.12f, 1.05f, 0.14f), V(0.33f, 1.03f, 0.13f), V(0.5f, 0.94f, 0.03f), V(0.6f, 0.76f, -0.1f));
            Wire(s, BlackWire, 0.0058f, right, right + V(-0.09f, 0.02f, 0.03f), V(-0.33f, 1.1f, 0.04f), V(-0.41f, 0.95f, 0.05f), V(-0.42f, 0.72f, 0.04f), V(-0.37f, 0.62f, -0.05f));
            // The long one that somebody will have to light after all.
            Wire(s, Fuse, 0.0068f, V(-0.02f, 1.02f, 0.09f), V(0.03f, 1.0f, 0.15f), V(0.05f, 0.94f, 0.21f), V(0f, 0.86f, 0.225f), V(-0.06f, 0.9f, 0.2f), V(-0.03f, 0.97f, 0.19f), V(0.05f, 0.96f, 0.215f), V(0.08f, 0.88f, 0.23f), V(0.05f, 0.82f, 0.245f), V(0.075f, 0.79f, 0.25f));
            Fine(m, "Box", to, Vector3.zero, s, 4f);
            m.Joint(SparksName, to, On(0f, 0.012f, half.z + 0.034f), lies);

            var plunger = new Sculpt();
            plunger.Tube(Steel, 0.0115f, 12, V(0f, -0.05f, 0f), V(0f, 0.235f, 0f));
            plunger.Lathe(Yellow, V(0f, 0.215f, 0f), Vector3.up, 18, H(0.018f, 0f), H(0.021f, 0.006f), H(0.021f, 0.036f), H(0.016f, 0.042f), H(0f, 0.044f));
            plunger.Tube(Valve, ShopReal.Along(12, t => V(Mathf.Lerp(-0.125f, 0.125f, t), 0.236f, 0f)), t => 0.0165f + 0.004f * Mathf.Sin(t * Mathf.PI) + (t < 0.01f || t > 0.99f ? 0.004f : 0f), 16);
            foreach (float side in Sides) plunger.Tube(Jute, ShopReal.Along(60, t => { float a = t * 2f * Mathf.PI * 6f; return V(side * Mathf.Lerp(0.045f, 0.1f, t), 0.236f + Mathf.Cos(a) * 0.0205f, Mathf.Sin(a) * 0.0205f); }), _ => 0.0052f, 5);
            Spots(plunger, 0, RustDark, 0.35f, 44f, 0.6f);
            Grime(plunger, 0, 0.3f, 0.2f);
            Fine(m, "Plunger", to, On(0f, half.y + 0.02f, 0f), plunger, 4f, lies);

            // From the door of a guest who has checked out.
            var card = new Sculpt();
            Vector3 middle = V(0f, -0.105f, 0f);
            card.Box(Cream.Times(0.92f), middle, V(0.043f, 0.083f, 0.0016f), 0.0014f, null, 1);
            foreach (float side in Sides) card.Tube(Cream.Times(0.92f), ShopReal.Along(18, t => { float a = Mathf.Lerp(-0.2f, Mathf.PI * 0.5f, t); return V(side * Mathf.Cos(a) * 0.026f, Mathf.Sin(a) * 0.027f, 0f); }), _ => 0.0072f, 5);
            Inked(card, Valve, middle + V(0f, 0f, 0.0025f), Quaternion.Euler(0f, 180f, 0f), ink =>
            {
                foreach (float edge in Sides) ink.Line(Sharp, H(-0.036f, edge * 0.074f), H(0.036f, edge * 0.074f), 0.0022f, 0.0004f);
                ink.Write(Sharp, "PLEASE DO NOT DISTURB", H(-0.04f, 0.068f), 0.00265f, 0.08f, true);
            });
            Grime(card, 0, 0.3f, 0f);
            Fine(m, "Hanger", to, On(-0.085f, half.y + 0.02f + 0.236f - 0.004f, 0.004f), card, 4f, lies);
        }
    }
}
