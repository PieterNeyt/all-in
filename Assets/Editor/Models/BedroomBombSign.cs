using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LootModels;

// What hangs above the bomb: two boards in a V with the numbers of hotel rooms on hooks, one for who comes in and one for who gets out of bed. And the loose part that is carried to it.
public static partial class Bedroom
{
    public static partial class Bomb
    {
        public const string SwingName = "Swing", SlotName = "Slot", LampName = "Lamp of the sign";
        // Below its hook in the vault. The faces look this far to the left and to the right of its front.
        public const float SignDrop = 3.2f, SignTurn = 46f;
        const float BoardHalf = 0.5f, BoardHigh = 0.2f, Nose = 0.35f, HookHigh = 0.155f;
        // Seen by who reads it, from left to right.
        static readonly float[] Slots = { -0.355f, -0.125f, 0.105f };

        static readonly Paint Navy = Paint.Of("#141b2c", 0.6f), Plate = Paint.Of("#e3dac0", 0.6f, 0f, 0.05f);

        static GameObject Sign() => Single(SignName, m =>
        {
            Transform swing = m.Joint(SwingName, null, Vector3.zero);
            var s = new Sculpt();
            Vector3 middle = V(0f, -SignDrop, 0f), ring = middle + V(0f, 0.62f, 0f);
            s.Lathe(Iron, V(0f, 0.02f, 0f), Vector3.down, 18, H(0.075f, 0f), H(0.07f, 0.03f), H(0.02f, 0.045f), H(0f, 0.045f));
            Ironwork.Chain(s, Iron, V(0f, -0.03f, 0f), ring + V(0f, 0.03f, 0f), 0.05f, 0.0075f);
            Ironwork.Hoop(s, Iron, ring, Vector3.forward, 0.036f, 0.0085f, 24, 7);
            foreach (float side in Sides)
            {
                Quaternion looks = Quaternion.Euler(0f, side * SignTurn, 0f);
                // Along the board, away from the nose.
                Vector3 along = looks * Vector3.right * side, board = middle + V(0f, 0f, Nose) + along * (BoardHalf + 0.012f);
                int first = s.Count;
                for (int i = 0; i < 3; i++)
                    s.Box(Laid.Times(R(0.75f, 1.1f)), V(R(-0.008f, 0.008f), (i - 1f) * BoardHigh * 0.667f, 0f), V(BoardHalf - R(0f, 0.01f), BoardHigh / 3f - 0.003f, 0.012f), 0.005f, Quaternion.Euler(0f, 0f, R(-0.4f, 0.4f)), 1);
                foreach (float x in new[] { -0.482f, 0.482f })
                {
                    s.Box(Iron, V(x, 0f, 0.0135f), V(0.016f, BoardHigh + 0.012f, 0.003f), 0.002f, null, 1);
                    foreach (float y in new[] { -0.165f, 0.165f }) Bolt(s, Iron, V(x, y, 0.016f), Vector3.forward, 0.008f);
                }
                Grime(s, first, 0.5f, 0.3f);
                foreach (float x in Slots)
                {
                    // Two hooks each. Pale where a plate has always hung.
                    foreach (float off in Sides) s.Tube(Yellow, 0.0036f, 6, ShopReal.Curve(10, V(-x + off * 0.055f, HookHigh + 0.022f, 0.012f), V(-x + off * 0.055f, HookHigh + 0.014f, 0.028f), V(-x + off * 0.055f, HookHigh - 0.004f, 0.036f), V(-x + off * 0.055f, HookHigh + 0.003f, 0.046f)));
                }
                // The sign itself was painted by hand.
                Paint paint = Plate.Times(0.95f);
                Vector3 On(float x, float y) => V(-x, y, 0.0132f);
                void Ribbon(float wide, params Vector3[] path) => Stroked(s, paint, path, wide);
                Ribbon(0.0155f, On(0.265f, -0.115f), On(0.425f, 0.115f));
                foreach (float k in Sides) Ribbon(0.0125f, ShopReal.Along(24, t => { float a = t * 2f * Mathf.PI; return On(0.345f - k * 0.075f + Mathf.Cos(a) * 0.036f, k * 0.075f + Mathf.Sin(a) * 0.046f); }));
                s.Move(first, board, looks, 1f);
                // Hung by its two ends.
                foreach (float x in new[] { 0.06f, 0.94f }) Ironwork.Chain(s, Iron, middle + V(0f, BoardHigh, Nose) + along * x, ring - V(0f, 0.03f, 0f), 0.034f, 0.0048f);
                for (int i = 0; i < Slots.Length; i++) m.Joint($"{SlotName} {(side < 0f ? i : i + 3)}", swing, board + looks * V(-Slots[i], HookHigh, 0.04f), looks);
            }
            // The corner is held by two old hinges.
            foreach (float y in new[] { -0.13f, 0.13f }) s.Tube(Iron, 0.013f, 10, middle + V(0f, y - 0.035f, Nose + 0.012f), middle + V(0f, y + 0.035f, Nose + 0.012f));
            // Somebody wanted to read it at night.
            Vector3 bulb = middle + V(0f, -0.235f, Nose + 0.3f);
            s.Tube(Yellow, ShopReal.Curve(24, middle + V(0f, -0.16f, Nose), middle + V(0f, -0.24f, Nose + 0.02f), middle + V(0f, -0.315f, Nose + 0.1f), middle + V(0f, -0.33f, Nose + 0.22f), bulb + V(0f, -0.075f, 0f), bulb + V(0f, -0.05f, 0f)), _ => 0.008f, 9);
            s.Lathe(Yellow, bulb + V(0f, -0.055f, 0f), Vector3.up, 18, H(0f, 0f), H(0.02f, 0f), H(0.022f, 0.008f), H(0.017f, 0.012f), H(0.017f, 0.03f), H(0f, 0.031f));
            s.Lathe(Paint.Of("#ffc070", 0.5f, 0f, 3f), bulb + V(0f, -0.026f, 0f), Vector3.up, 18, H(0.01f, 0f), H(0.022f, 0.02f), H(0.026f, 0.035f), H(0.022f, 0.05f), H(0.009f, 0.06f), H(0f, 0.062f));
            for (int i = 0; i < 4; i++) { Vector3 way = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward; s.Tube(Iron, 0.0022f, 5, ShopReal.Curve(10, bulb + V(0f, -0.045f, 0f) + way * 0.021f, bulb + way * 0.038f, bulb + V(0f, 0.03f, 0f) + way * 0.03f, bulb + V(0f, 0.05f, 0f))); }
            Fine(m, "Boards", swing, Vector3.zero, s, 3f);
            m.Joint(LampName, swing, bulb + V(0f, 0.06f, 0.05f));
        });

        // A flat line of paint through these points, on a surface that looks along +z. Its ends are round.
        static void Stroked(Sculpt s, Paint paint, Vector3[] path, float wide)
        {
            int last = path.Length - 1;
            bool isRound = (path[0] - path[last]).sqrMagnitude < 1e-8f;
            Vector3 Aside(int i)
            {
                Vector3 before = i > 0 ? path[i] - path[i - 1] : isRound ? path[last] - path[last - 1] : path[1] - path[0], after = i < last ? path[i + 1] - path[i] : isRound ? path[1] - path[0] : before;
                Vector3 way = (before.normalized + after.normalized).normalized;
                return V(way.y, -way.x, 0f) * wide;
            }
            for (int i = 0; i < last; i++) Flat(s, paint, Vector3.forward, path[i] - Aside(i), path[i] + Aside(i), path[i + 1] + Aside(i + 1), path[i + 1] - Aside(i + 1));
            if (!isRound) foreach (Vector3 end in new[] { path[0], path[last] }) Flat(s, paint, Vector3.forward, Enumerable.Range(0, 12).Select(i => end + V(Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f), 0f) * wide).ToArray());
        }

        // Ten plates of enamel, as on the doors of the guests. Origin between the two holes, the front looks along +z.
        static GameObject Digits() => Single(DigitsName, m =>
        {
            for (int digit = 0; digit < 10; digit++) m.Part($"{digit}", null, V(digit * 0.25f, 0f, 0f), DigitPlate(digit));
        });

        static Sculpt DigitPlate(int digit)
        {
            var s = new Sculpt();
            const float halfX = 0.098f, halfY = 0.14f, down = -0.128f, scale = 0.128f;
            Vector3 middle = V(0f, down, 0f);
            s.Box(Navy, middle, V(halfX, halfY, 0.004f), 0.004f, null, 2);
            s.Box(Plate, middle + V(0f, 0f, 0.0018f), V(halfX - 0.009f, halfY - 0.009f, 0.0034f), 0.003f, null, 2);
            foreach (float side in Sides) Ironwork.Hoop(s, Yellow, V(side * 0.055f, 0f, 0.0045f), Vector3.forward, 0.0075f, 0.0022f, 14, 5);
            // Hit, and rusted from there.
            var random = new System.Random(digit + 3);
            float Off(float most) => ((float)random.NextDouble() * 2f - 1f) * most;
            for (int i = 0; i < 4; i++)
            {
                bool isSide = i % 2 == 0;
                Vector3 at = middle + V(isSide ? Mathf.Sign(Off(1f)) * (halfX - 0.007f) : Off(halfX * 0.8f), isSide ? Off(halfY * 0.8f) : Mathf.Sign(Off(1f)) * (halfY - 0.007f), 0f);
                float size = 0.006f + Mathf.Abs(Off(0.007f)), phase = Off(3f);
                foreach ((float more, Paint paint, float z) in new[] { (1.5f, Rust.Times(1.3f), 0.0056f), (1f, Black, 0.006f) })
                    Flat(s, paint, Vector3.forward, Enumerable.Range(0, 9).Select(k => { float a = k * 2f * Mathf.PI / 9f; Vector3 p = at + V(Mathf.Cos(a), Mathf.Sin(a), 0f) * size * more * (1f + 0.35f * Mathf.Sin(k * 2.7f + phase)); return V(Mathf.Clamp(p.x, -halfX + 0.001f, halfX - 0.001f), Mathf.Clamp(p.y, down - halfY + 0.001f, down + halfY - 0.001f), z); }).ToArray());
            }
            foreach (Vector2[] stroke in Strokes(digit)) Stroked(s, Navy, stroke.Select(p => V(-(p.x - 0.5f) * scale, down + (p.y - 0.8f) * scale - 0.006f, 0.0063f)).ToArray(), 0.0165f);
            s.Shade(0, (p, n, c) => c * (0.82f + 0.3f * Patches(p + V(digit, 0f, 0f), 19f)));
            return s;
        }

        // In a field of 1 wide and 1.6 high.
        static IEnumerable<Vector2[]> Strokes(int digit)
        {
            Vector2[] Bent(params Vector2[] p) => ShopReal.Curve(26, p.Select(q => (Vector3)q).ToArray()).Select(q => (Vector2)q).ToArray();
            Vector2[] Oval(float x, float y, float wide, float high) => Enumerable.Range(0, 31).Select(i => H(x + Mathf.Cos(i * Mathf.PI / 15f) * wide, y + Mathf.Sin(i * Mathf.PI / 15f) * high)).ToArray();
            Vector2[] six = Bent(H(0.8f, 1.5f), H(0.5f, 1.45f), H(0.2f, 1.08f), H(0.06f, 0.55f), H(0.2f, 0.12f), H(0.5f, 0f), H(0.84f, 0.14f), H(0.95f, 0.5f), H(0.8f, 0.86f), H(0.47f, 0.94f), H(0.13f, 0.7f));
            switch (digit)
            {
                case 0: return new[] { Oval(0.5f, 0.8f, 0.42f, 0.8f) };
                case 1: return new[] { new[] { H(0.22f, 1.25f), H(0.58f, 1.6f) }, new[] { H(0.58f, 1.6f), H(0.58f, 0f) } };
                case 2: return new[] { Bent(H(0.06f, 1.18f), H(0.18f, 1.48f), H(0.5f, 1.6f), H(0.84f, 1.46f), H(0.91f, 1.14f), H(0.7f, 0.74f), H(0.36f, 0.38f), H(0.06f, 0f)), new[] { H(0.06f, 0f), H(0.95f, 0f) } };
                case 3: return new[] { Bent(H(0.08f, 1.34f), H(0.3f, 1.57f), H(0.62f, 1.57f), H(0.87f, 1.32f), H(0.78f, 1.0f), H(0.42f, 0.86f)), Bent(H(0.42f, 0.86f), H(0.83f, 0.74f), H(0.95f, 0.42f), H(0.74f, 0.08f), H(0.36f, 0f), H(0.05f, 0.24f)) };
                case 4: return new[] { new[] { H(0.72f, 0f), H(0.72f, 1.6f) }, new[] { H(0.72f, 1.6f), H(0.02f, 0.5f) }, new[] { H(0.02f, 0.5f), H(0.98f, 0.5f) } };
                case 5: return new[] { new[] { H(0.88f, 1.6f), H(0.2f, 1.6f) }, new[] { H(0.2f, 1.6f), H(0.13f, 0.86f) }, Bent(H(0.13f, 0.86f), H(0.47f, 1.01f), H(0.82f, 0.88f), H(0.95f, 0.5f), H(0.78f, 0.12f), H(0.42f, 0f), H(0.05f, 0.2f)) };
                case 6: return new[] { six };
                case 7: return new[] { new[] { H(0.05f, 1.6f), H(0.95f, 1.6f) }, new[] { H(0.95f, 1.6f), H(0.36f, 0f) } };
                case 8: return new[] { Oval(0.5f, 1.22f, 0.35f, 0.38f), Oval(0.5f, 0.42f, 0.44f, 0.42f) };
                default: return new[] { six.Select(p => H(1f - p.x, 1.6f - p.y)).ToArray() };
            }
        }

        // ---- What is carried to it

        public const int Kinds = 4;

        // As wide as two arms. One kind at a time is on, see BombPartLook.
        static GameObject Part() => Single(PartName, m =>
        {
            Stonework.Seed(11);
            Action<Model, Transform>[] kinds = { LooseSticks, LooseKeg, LooseWorks, LooseFlask };
            var look = m.Root.AddComponent<BombPartLook>();
            look.Kinds = new GameObject[Kinds];
            for (int i = 0; i < Kinds; i++)
            {
                Transform kind = m.Joint($"Kind {i}", null, Vector3.zero);
                kinds[i](m, kind);
                look.Kinds[i] = kind.gameObject;
                kind.gameObject.SetActive(i == 0);
            }
        });

        static void LooseSticks(Model m, Transform to)
        {
            Sculpt s = ShopReal.Dynamite();
            s.Move(0, V(-0.02f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 2.45f);
            foreach (float x in new[] { -0.045f, 0.015f }) Wire(s, x < 0f ? RedWire : BlackWire, 0.005f, V(0.2f, 0.2f, 0.02f + x), V(0.14f, 0.262f, 0.01f + x), V(0f, 0.258f, x), V(-0.13f, 0.265f, -0.01f), V(-0.24f, 0.2f, x), V(-0.27f, 0.12f, x));
            Fine(m, "Sticks", to, Vector3.zero, s, 6f);
        }

        static void LooseKeg(Model m, Transform to)
        {
            var s = new Sculpt();
            const float radius = 0.15f, length = 0.5f;
            Cask(s, Tarred, radius, length, 14, 0.07f, 0.23f, 0.77f, 0.93f);
            Grime(s, 0, 0.55f, 0.1f);
            Vector3 middle = V(0f, radius, 0f);
            Quaternion lies = Quaternion.Euler(0f, 0f, -90f);
            s.Move(0, middle - lies * Vector3.up * length / 2f, lies, 1f);
            Side(s, White, "BOOM", middle, 0f, radius, length, 0f, 0.25f, 0.0095f, 0.26f, 3f, false);
            foreach (float x in new[] { -0.085f, 0.085f }) Cord(s, 0.0085f, ShopReal.Along(70, t => { float a = t * 4f * Mathf.PI; return middle + V(x + (t - 0.5f) * 0.03f, Mathf.Sin(a) * (radius + 0.007f), Mathf.Cos(a) * (radius + 0.007f)); }));
            s.Lathe(Bare, middle + V(0f, radius * 0.97f, 0f), Vector3.up, 12, H(0.024f, 0f), H(0.02f, 0.03f), H(0f, 0.031f));
            Wire(s, Fuse, 0.0052f, middle + V(0f, radius + 0.03f, 0f), middle + V(0.02f, radius + 0.07f, 0.01f), middle + V(0.07f, radius + 0.06f, 0.05f), middle + V(0.1f, radius + 0.015f, 0.07f), middle + V(0.14f, radius - 0.02f, 0.1f));
            Fine(m, "Keg", to, Vector3.zero, s, 4f);
        }

        // A drawer full of time.
        static void LooseWorks(Model m, Transform to)
        {
            var s = new Sculpt();
            const float half = 0.245f, tooth = 0.0048f;
            s.Box(Tarred, V(0f, 0.016f, 0f), V(half, 0.016f, 0.13f), 0.005f, null, 1);
            foreach (float z in Sides)
            {
                Paint plate = Yellow.Times(z < 0f ? 0.8f : 0.7f);
                // Two plates of brass with their pillars, and the wheels in between.
                if (z < 0f) s.Box(plate, V(0f, 0.165f, -0.085f), V(0.225f, 0.135f, 0.006f), 0.004f, null, 1);
                foreach (float x in Sides) s.Box(plate, V(x * 0.205f, 0.165f, z * 0.085f), V(0.024f, 0.135f, 0.006f), 0.003f, null, 1);
                s.Box(plate, V(0f, 0.045f, z * 0.085f), V(0.225f, 0.017f, 0.006f), 0.003f, null, 1);
                s.Box(plate, V(0f, 0.287f, z * 0.085f), V(0.225f, 0.013f, 0.006f), 0.003f, null, 1);
            }
            foreach (float x in Sides) foreach (float y in new[] { 0.045f, 0.287f })
            {
                s.Tube(Yellow, 0.0095f, 10, V(x * 0.205f, y, -0.09f), V(x * 0.205f, y, 0.09f));
                Bolt(s, Steel, V(x * 0.205f, y, 0.091f), Vector3.forward, 0.012f);
            }
            Vector3[] at = Train(V(-0.045f, 0.15f, 0.02f), tooth);
            float[] turns = Meshed();
            Spring(s, at[0] + V(0f, 0f, -0.045f), 0.09f);
            foreach (Vector3 axle in at) s.Tube(Steel, 0.0065f, 8, V(axle.x, axle.y, -0.09f), V(axle.x, axle.y, 0.075f));
            Grime(s, 0, 0.45f, 0.2f);
            Fine(m, "Case", to, Vector3.zero, s, 3f);
            for (int i = 0; i < 3; i++) Fine(m, WheelNames[i], to, at[i], ClockWheel(i, tooth, false), 3f, Quaternion.Euler(0f, 0f, turns[i]));
        }

        static void LooseFlask(Model m, Transform to)
        {
            var s = new Sculpt();
            const float r = 0.118f, half = 0.17f;
            Vector3 middle = V(-0.01f, r + 0.012f, 0f);
            foreach (float side in Sides)
            {
                Vector3 way = Vector3.right * side;
                s.Lathe(Copper, middle, way, 40, Enumerable.Range(0, 7).Select(i => H(r, half * i / 6f)).Concat(Enumerable.Range(1, 9).Select(i => { float a = i / 9f * 80f * Mathf.Deg2Rad; return H(r * Mathf.Cos(a), half + 0.055f * Mathf.Sin(a)); })).ToArray());
                s.Lathe(Copper.Times(0.8f), middle + way * half * 0.92f, way, 40, H(r, -0.013f), H(r + 0.004f, -0.012f), H(r + 0.004f, 0.012f), H(r, 0.013f));
                for (int i = 0; i < 18; i++) { Vector3 o = Quaternion.Euler(i * 20f, 0f, 0f) * Vector3.up; Bolt(s, Copper.Times(1.15f), middle + way * half * 0.92f + o * (r + 0.003f), o, 0.0062f); }
                // Two feet of a bath tub.
                foreach (float z in Sides) s.Prism(Iron, V(side * 0.12f, 0f, z * 0.075f), H(0.014f, 0.014f), V(side * 0.115f, 0.045f, z * 0.07f), H(0.02f, 0.02f));
            }
            s.Lathe(Yellow, middle + V(half + 0.05f, 0f, 0f), Vector3.right, 20, H(0.03f, 0f), H(0.032f, 0.008f), H(0.018f, 0.014f), H(0.018f, 0.03f), H(0.026f, 0.031f), H(0.026f, 0.043f), H(0f, 0.044f));
            // A pipe that ends too soon, bent shut with a hammer.
            s.Tube(Copper, ShopReal.Curve(22, middle + V(-0.09f, r - 0.005f, 0f), middle + V(-0.09f, r + 0.05f, 0f), middle + V(-0.07f, r + 0.085f, 0f), middle + V(-0.02f, r + 0.09f, 0f), middle + V(0.03f, r + 0.088f, 0f)), t => t > 0.93f ? 0.006f : 0.0135f, 12);
            Nut(s, middle + V(-0.09f, r + 0.016f, 0f), Vector3.up, 0.026f);
            s.Lathe(Yellow, middle + V(0.09f, r - 0.006f, 0f), Vector3.up, 18, H(0.026f, 0f), H(0.026f, 0.012f), H(0.013f, 0.016f), H(0.013f, 0.05f), H(0f, 0.051f));
            Gauge(s, middle + V(0.02f, 0.02f, r + 0.016f));
            Hand(s, -60f, 0.038f, 0.0028f, 0f);
            for (int i = s.Count - 5; i < s.Count; i++) s.Points[i] += middle + V(0.02f, 0.02f, r + 0.0235f);
            Spots(s, 0, Verdigris, 0.4f, 17f, 0.5f);
            Grime(s, 0, 0.4f, 0.2f);
            Fine(m, "Flask", to, Vector3.zero, s, 4f);
            Fine(m, "Valve", to, middle + V(0.09f, r + 0.05f, 0f), ValveWheel(), 3f, Quaternion.Euler(-90f, 0f, 0f));
        }
    }
}
