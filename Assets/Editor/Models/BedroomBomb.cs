using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// The bomb in the bedroom: an old door on two poles, and on it whatever the castle had. Twelve steps, each a thing of its own that stands on or against the ones before it.
// Origin on the floor in the middle, the front looks along +z, the poles run along x. BombLook moves it.
public static partial class Bedroom
{
    public static partial class Bomb
    {
        public const string Name = "Bomb", SignName = "Bomb sign", DigitsName = "Bomb digits", PartName = "Bomb part", LoadName = "Load", StepName = "Step";
        // The top of the door that everything stands on.
        public const float Deck = 0.17f;

        static readonly Paint
            Oak = Paint.Of("#6b4a2f", 0.24f).With(Pattern.Wood, "#24160d", 1.4f), Tarred = Paint.Of("#4a3020", 0.3f).With(Pattern.Wood, "#170d08", 1.4f), Laid = Paint.Of("#6b4a2f", 0.2f).With(Pattern.Wood, "#24160d", -1.4f),
            DoorPaint = Paint.Of("#4c6152", 0.22f).With(Pattern.Wood, "#33241a", -1.6f), Bare = Paint.Of("#8a6a48", 0.15f).With(Pattern.Wood, "#3d2918", -1.6f),
            Iron = Paint.Of("#45413f", 0.42f, 0.55f).With(Pattern.Metal, "#2c1a12", 7f), Rust = Paint.Of("#6a3f28", 0.2f, 0.25f).With(Pattern.Metal, "#2c160c", 8f), Steel = Paint.Of("#8d8c88", 0.5f, 0.6f).With(Pattern.Metal, "#4a3a2e", 8f),
            Yellow = Paint.Of("#b08a3e", 0.55f, 0.65f).With(Pattern.Metal, "#4c3a18", 7f), Copper = Paint.Of("#b5673c", 0.55f, 0.65f).With(Pattern.Metal, "#54291a", 5f), Pewter = Paint.Of("#a3a29c", 0.5f, 0.55f).With(Pattern.Metal, "#5c5850", 6f),
            Hemp = Paint.Of("#9a8154", 0.05f), Jute = Paint.Of("#a08a62", 0.04f).With(Pattern.Cloth, "#5f4d31", 0.7f), Belt = Paint.Of("#5a3420", 0.3f).With(Pattern.Leather, "#26120a", 4f), Tar = Paint.Of("#17110d", 0.15f),
            Cream = Paint.Of("#dcd2b6", 0.6f), Black = Paint.Of("#0d0b0b", 0.35f), Valve = Paint.Of("#9c241b", 0.45f), RedWire = Paint.Of("#8e211b", 0.2f).With(Pattern.Cloth, "#4a0f0c", 3f), BlackWire = Paint.Of("#1f1c1b", 0.2f).With(Pattern.Cloth, "#0b0909", 3f),
            Gunpowder = Paint.Of("#1b1a1c", 0.12f), Sulphur = Paint.Of("#b7a03a", 0.08f), White = Paint.Of("#cfcabd", 0.04f), Fuse = Paint.Of("#6b6048", 0.06f);
        static readonly Color Soot = Paint.Of("#0d0a08").Color, Dusty = Paint.Of("#8b7f6c").Color, Verdigris = Paint.Of("#4f7d68").Color, RustDark = Paint.Of("#3a1c0f").Color;

        public static GameObject[] Things() => new[] { Whole(), Sign(), Digits(), Part() };

        public static string Report() => string.Join("\n", new[] { Name, SignName, DigitsName, PartName }.Select(n => Model.Report(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{n}.prefab"), 200000)));

        static GameObject Whole() => Single(Name, m =>
        {
            Stonework.Seed(7);
            Fine(m, "Litter", null, Vector3.zero, Litter());
            Transform load = m.Joint(LoadName, null, Vector3.up * Deck);
            Action<Model, Transform>[] steps = { Bundle, Keg, AlarmClock, Boiler, BigBarrel, OrganPipes, Clockworks, Sacks, ChurchBell, Rockets, Demijohn, BlastingBox };
            for (int i = 0; i < steps.Length; i++) steps[i](m, m.Joint($"{StepName} {i + 1}", load, Vector3.down * Deck));
        });

        // ---- Tools

        // Everybody stands with his nose on it, so more triangles than Model.Part leaves.
        static Transform Fine(Model m, string name, Transform parent, Vector3 at, Sculpt s, float worth = 3f, Quaternion? turn = null)
        {
            Sculpt.Lighten(worth, s);
            Transform part = m.Living(name, parent, s, s);
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            MeshUtility.Optimize(mesh);
            Slim.Begin(mesh, worth)();
            EditorUtility.SetDirty(mesh);
            part.SetLocalPositionAndRotation(at, turn ?? Quaternion.identity);
            return part;
        }

        // Dirt in spots and below, dust on top.
        static void Grime(Sculpt s, int from, float dirt = 0.6f, float dust = 0.35f) => s.Shade(from, (p, n, c) =>
        {
            float spots = Patches(p, 14f) * 0.6f + Patches(p + V(2f, 5f, 1f), 47f) * 0.4f;
            c = ShopReal.Mix(c, Soot, Mathf.Clamp01(dirt * (ShopReal.Step(0.45f, 0.75f, spots) + 0.5f * Mathf.Clamp01(-n.y))));
            return ShopReal.Mix(c, Dusty, dust * ShopReal.Step(0.5f, 1f, n.y) * Patches(p + V(7f, 1f, 3f), 21f));
        });

        static void Spots(Sculpt s, int from, Color color, float part, float size, float most = 0.85f) => s.Shade(from, (p, n, c) => ShopReal.Mix(c, color, most * ShopReal.Step(1f - part, 1.12f - part, Patches(p + V(size * 0.01f, 4f, 2f), size))));

        static void Cord(Sculpt s, float thick, params Vector3[] path) => ShopReal.Rope(s, Hemp, path, thick, Length(path) / (thick * 7f), 8);

        static float Length(Vector3[] path) => Enumerable.Range(1, path.Length - 1).Sum(i => (path[i] - path[i - 1]).magnitude);

        static void Wire(Sculpt s, Paint paint, float thick, params Vector3[] through) => s.Tube(paint, ShopReal.Curve(through.Length * 6, through), _ => thick, 7);

        static void Bolt(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size) => s.Lathe(paint, at, outward, 10, H(size, 0f), H(size * 0.92f, size * 0.45f), H(size * 0.55f, size * 0.8f), H(0f, size * 0.9f));

        // Words around something round that stands up, wide is how far from the axis they lie at a height.
        static void Around(Sculpt s, Paint paint, Pen pen, string words, float high, Func<float, float> wide, float size, float room, float turn = 0f, float lean = 0f)
        {
            var ink = new Ink(words.Length + 3);
            ink.Write(pen, words, H(-room / 2f, global::Ink.LineHigh * size * global::Ink.Lines(words, room / size).Count / 2f), size, room, true);
            int first = s.Count;
            foreach (Vector3 raw in ink.Points)
            {
                Vector3 p = Quaternion.Euler(0f, 0f, lean) * raw;
                float r = wide(high + p.y) + 0.0012f, a = turn * Mathf.Deg2Rad - p.x / r;
                s.Add(V(Mathf.Sin(a) * r, high + p.y, Mathf.Cos(a) * r), V(Mathf.Sin(a), 0f, Mathf.Cos(a)), paint);
            }
            for (int i = 0; i < ink.Triangles.Count; i += 3) s.Triangle(first + ink.Triangles[i], first + ink.Triangles[i + 1], first + ink.Triangles[i + 2]);
        }

        static float Belly(float radius, float t) => radius * (1f - 0.15f * Mathf.Pow(2f * t - 1f, 2f));

        // Stands on its foot along +y. Hoops from 0 to 1.
        static void Cask(Sculpt s, Paint wood, float radius, float high, int staves, params float[] hoops)
        {
            for (int i = 0; i < staves; i++)
            {
                float stands = R(0f, 0.012f) * radius;
                s.Sheet(wood.Times(R(0.72f, 1.25f)), (r, c) =>
                {
                    float edge = Mathf.Abs(c * 2f - 1f), a = (i + 0.015f + c * 0.97f) * 2f * Mathf.PI / staves, deep = edge > 0.85f ? 0.022f * radius : 0f;
                    Vector3 outward = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), along = V(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    return (outward * (Belly(radius, r) + stands - deep) + Vector3.up * (r * high), (outward + Vector3.up * (0.6f * radius * (2f * r - 1f) / high) + along * (edge > 0.85f ? (c - 0.5f) * 1.2f : 0f)).normalized);
                }, 9, 7);
            }
            foreach (float t in hoops)
            {
                float half = 0.032f * high, a = Belly(radius, t - 0.032f), b = Belly(radius, t + 0.032f), thick = 0.022f * radius + 0.0015f, turn = R(0f, 6f);
                s.Lathe((R(0f, 1f) < 0.4f ? Rust : Iron).Times(R(0.85f, 1.2f)), Vector3.up * (t * high), Vector3.up, 40, H(a, -half), H(a + thick, -half * 0.9f), H(b + thick, half * 0.9f), H(b, half));
                foreach (float side in Sides)
                {
                    Vector3 outward = V(Mathf.Cos(turn + side * 0.05f), 0f, Mathf.Sin(turn + side * 0.05f));
                    Bolt(s, Iron, outward * (Belly(radius, t) + thick) + Vector3.up * (t * high), outward, 0.006f);
                }
            }
            float rim = Belly(radius, 0f), inner = rim * 0.92f;
            foreach (float side in Sides)
            {
                Vector3 face = Vector3.up * (side < 0f ? 0f : high), way = Vector3.up * side, sunk = face - way * (0.04f * high);
                s.Lathe(wood.Times(0.85f), face, way, 40, H(rim, 0f), H(inner, 0f));
                s.Sheet(wood.Times(0.4f), (r, c) => { float a = c * 2f * Mathf.PI; Vector3 o = V(Mathf.Cos(a), 0f, Mathf.Sin(a)); return (o * inner + Vector3.Lerp(face, sunk, r), -o); }, 2, 41);
                // The lid is made of boards.
                const int boards = 5;
                for (int i = 0; i < boards; i++)
                {
                    float x0 = inner * (i / (boards / 2f) - 1f), x1 = inner * ((i + 0.96f) / (boards / 2f) - 1f);
                    s.Sheet(wood.Times(R(0.7f, 1.15f)), (r, c) => { float x = Mathf.Lerp(x0, x1, c), z = Mathf.Sqrt(Mathf.Max(0f, inner * inner - x * x)); return (sunk + V(x, 0f, Mathf.Lerp(-z, z, r)), way); }, 2, 5);
                }
            }
        }

        // Around z, with spokes. Teeth of all wheels fit when radius / teeth is the same.
        static void Cog(Sculpt s, Paint paint, float radius, int teeth, float half, int spokes, Paint hub)
        {
            float step = 2f * radius / teeth, root = radius - step * 1.05f, tip = radius + step * 0.8f, inner = root * 0.8f;
            (float at, float r)[] tooth = { (-0.27f, root), (-0.15f, tip), (0.15f, tip), (0.27f, root) };
            Vector3 Way(float a) => V(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 On(int i) => Way((i / 4 + tooth[i % 4].at) * 2f * Mathf.PI / teeth) * tooth[i % 4].r;
            Vector3 In(int i) => On(i).normalized * inner;
            Vector3 deep = V(0f, 0f, half);
            for (int i = 0; i < teeth * 4; i++)
            {
                Vector3 a = On(i), b = On(i + 1), c = In(i + 1), d = In(i);
                foreach (float side in Sides) Flat(s, paint, Vector3.forward * side, a + deep * side, b + deep * side, c + deep * side, d + deep * side);
                Vector3 outward = Vector3.Cross(b - a, Vector3.forward);
                Flat(s, paint.Times(i % 4 == 1 ? 1.35f : 0.8f), Vector3.Dot(outward, a) < 0f ? -outward : outward, a - deep, b - deep, b + deep, a + deep);
                Flat(s, paint.Times(0.7f), -(c + d), c - deep, d - deep, d + deep, c + deep);
            }
            s.Lathe(hub, Vector3.back * half * 1.5f, Vector3.forward, 24, H(0f, 0f), H(radius * 0.17f, 0f), H(radius * 0.2f, half * 0.5f), H(radius * 0.2f, half * 2.5f), H(radius * 0.17f, half * 3f), H(radius * 0.08f, half * 3f), H(radius * 0.08f, half * 3.8f), H(0f, half * 4f));
            for (int i = 0; i < spokes; i++)
            {
                float a = (i + 0.5f) * 2f * Mathf.PI / spokes;
                s.Box(paint, Way(a) * (inner + radius * 0.17f) / 2f, V((inner - radius * 0.13f) / 2f, radius * 0.055f, half * 0.7f), 0.003f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), 1);
            }
        }

        static void Mound(Sculpt s, Paint paint, Vector3 at, float wide, float high, float phase)
        {
            float Wide(float a) => wide * (1f + 0.16f * Mathf.Sin(a * 3f + phase) + 0.08f * Mathf.Sin(a * 7f + phase * 2f));
            HallFurniture.Soft(s, paint, 7, 25, (r, c) => { float a = c * 2f * Mathf.PI; return at + V(Mathf.Cos(a) * Wide(a) * (1f - r), high * Mathf.Sin(r * Mathf.PI / 2f) - 0.002f, Mathf.Sin(a) * Wide(a) * (1f - r)); }, (r, c) => 0.8f + 0.4f * Patches(V(c * 3f, r, phase), 9f));
        }

        // ---- What it stands on

        // Somebody's door. Half of its paint is still on it.
        static Sculpt Litter()
        {
            var s = new Sculpt();
            const float half = 0.7f, deep = 0.43f;
            const int boards = 6;
            for (int i = 0; i < boards; i++)
            {
                float z = Mathf.Lerp(-deep, deep, (i + 0.5f) / boards);
                s.Box((i == 3 ? Bare : DoorPaint).Times(R(0.8f, 1.15f)), V(R(-0.012f, 0.012f), Deck - 0.016f, z), V(half + R(-0.015f, 0.01f), 0.016f, deep / boards - 0.0035f), 0.005f, Quaternion.Euler(0f, R(-0.25f, 0.25f), 0f), 2);
            }
            Spots(s, 0, Paint.Of("#5b4128").Color, 0.46f, 9f);
            foreach (float x in new[] { -0.52f, 0.5f }) s.Box(Tarred, V(x, Deck - 0.052f, 0f), V(0.05f, 0.02f, deep - 0.02f), 0.006f, null, 1);
            // The hinges are still on it, with the curl at their end.
            foreach (float x in new[] { -0.4f, 0.36f })
            {
                s.Box(Iron, V(x, Deck + 0.002f, 0.02f), V(0.024f, 0.003f, deep - 0.06f), 0.002f, null, 1);
                for (int i = 0; i < 5; i++) Bolt(s, Iron, V(x, Deck + 0.004f, -0.32f + i * 0.165f), Vector3.up, 0.009f);
                s.Tube(Iron, 0.013f, 10, V(x - 0.03f, Deck - 0.004f, deep + 0.004f), V(x + 0.03f, Deck - 0.004f, deep + 0.004f));
            }
            // Two poles, wound where the hands go.
            foreach (float z in Sides)
            {
                Vector3 On(float x) => V(x, 0.098f + 0.004f * Mathf.Sin(x * 3f + z), z * 0.36f);
                s.Tube(Oak, ShopReal.Along(14, t => On(Mathf.Lerp(-1.04f, 1.04f, t))), t => 0.0255f + 0.0018f * Mathf.Sin(t * 23f), 12);
                foreach (float end in Sides)
                {
                    Vector3 Wound(float t) { float a = t * 2f * Mathf.PI * 9f; Vector3 p = On(end * Mathf.Lerp(0.82f, 1.0f, t)); return p + V(0f, Mathf.Cos(a), Mathf.Sin(a)) * 0.029f; }
                    s.Tube(Belt, ShopReal.Along(110, Wound), _ => 0.0095f, 6);
                    // Rope holds the pole on the door.
                    Vector3 Tied(float t) { float a = t * 2f * Mathf.PI * 3f; Vector3 p = On(end * Mathf.Lerp(0.55f, 0.61f, t)); return V(p.x, 0.127f, p.z) + V(0f, Mathf.Cos(a) * 0.062f, Mathf.Sin(a) * 0.036f); }
                    Cord(s, 0.0085f, ShopReal.Along(60, Tied));
                }
            }
            foreach (float x in new[] { -0.72f, 0.7f }) s.Box(Tarred.Times(0.9f), V(x, 0.036f, 0f), V(0.045f, 0.036f, 0.43f), 0.008f, Quaternion.Euler(0f, x * 3f, 0f), 2);
            Grime(s, 0, 0.55f, 0.25f);
            // In chalk, before there was anything.
            Quaternion lying = Quaternion.LookRotation(Vector3.down, Vector3.back);
            Inked(s, White, V(0.02f, Deck + 0.0012f, 0.06f), lying, ink =>
            {
                Vector2 On(int i) { float a = i * 2f * Mathf.PI / 27f; return H(Mathf.Cos(a) * 0.46f, Mathf.Sin(a) * 0.255f); }
                for (int k = 0; k < 28; k++) ink.Line(Blunt, On(k), On(k + 1), 0.011f, 0.0025f);
                ink.Write(Blunt, "BOMB GOES HERE", H(-0.4f, 0.14f), 0.0125f, 0.8f, true);
            });
            return s;
        }

        // ---- 1 to 4

        static void Bundle(Model m, Transform to)
        {
            Sculpt s = ShopReal.Dynamite();
            s.Move(0, V(-0.06f, Deck, 0.25f), Quaternion.Euler(0f, 86f, 0f), 2f);
            Fine(m, "Bundle", to, Vector3.zero, s, 5f);
        }

        static void Keg(Model m, Transform to)
        {
            var s = new Sculpt();
            const float radius = 0.19f, high = 0.46f;
            Cask(s, Tarred, radius, high, 16, 0.07f, 0.24f, 0.76f, 0.93f);
            Around(s, White, Blunt, "POWDER", 0.225f, y => Belly(radius, y / high) + 0.0025f, 0.0088f, 0.6f, 8f, 3f);
            // A cork that does not close, and a leather sling to carry it by.
            s.Lathe(Bare, V(0.05f, high * 0.96f, 0.04f), V(0.1f, 1f, 0f), 12, H(0.026f, 0f), H(0.021f, 0.045f), H(0f, 0.046f));
            s.Tube(Belt, ShopReal.Curve(24, V(-0.155f, high * 0.96f, 0f), V(-0.12f, high + 0.05f, 0.01f), V(0f, high + 0.018f, 0.02f), V(0.12f, high + 0.045f, 0.01f), V(0.155f, high * 0.96f, 0f)), _ => 0.009f, 7);
            Grime(s, 0, 0.55f, 0.4f);
            s.Move(0, V(-0.4f, Deck, -0.1f), Quaternion.identity, 1f);
            Mound(s, Gunpowder, V(-0.27f, Deck + 0.001f, 0.12f), 0.075f, 0.022f, 1f);
            Mound(s, Gunpowder, V(-0.56f, Deck + 0.001f, 0.13f), 0.045f, 0.012f, 4f);
            Fine(m, "Keg", to, Vector3.zero, s, 4f);
        }

        static readonly Vector3 ClockAt = V(-0.02f, 0.515f, 0.27f);

        static void AlarmClock(Model m, Transform to)
        {
            var s = new Sculpt();
            const float r = 0.118f;
            s.Lathe(Yellow, V(0f, 0f, -0.045f), Vector3.forward, 44, H(0f, 0f), H(r * 0.82f, 0f), H(r * 0.97f, 0.012f), H(r, 0.02f), H(r, 0.07f), H(r * 1.07f, 0.074f), H(r * 1.09f, 0.083f), H(r * 1.04f, 0.092f), H(r * 0.93f, 0.09f), H(r * 0.9f, 0.078f));
            s.Lathe(Cream, V(0f, 0f, 0.032f), Vector3.forward, 44, H(r * 0.92f, 0f), H(r * 0.6f, 0.002f), H(0f, 0.0025f));
            for (int i = 0; i < 60; i++)
            {
                Vector3 way = Quaternion.Euler(0f, 0f, i * 6f) * Vector3.up;
                bool isHour = i % 5 == 0;
                Lean.Stroke(s, Black, way * r * (isHour ? 0.74f : 0.8f) + V(0f, 0f, 0.0352f), way * r * 0.85f + V(0f, 0f, 0.0348f), Vector3.forward, isHour ? 0.0032f : 0.001f);
            }
            // The hour hand has stopped just before twelve.
            Hand(s, 17f, r * 0.46f, 0.0062f, 0.038f);
            foreach (float side in Sides)
            {
                Vector3 up = V(side * 0.56f, 1f, 0f).normalized, bell = up * (r + 0.012f);
                s.Lathe(Iron, up * (r - 0.004f), up, 8, H(0.0075f, 0f), H(0.0075f, 0.03f));
                s.Lathe(Yellow.Times(1.1f), bell, up, 28, H(0.052f, 0f), H(0.055f, 0.004f), H(0.05f, 0.022f), H(0.034f, 0.04f), H(0.012f, 0.047f), H(0.01f, 0.056f), H(0f, 0.058f));
                s.Lathe(Black, bell + up * 0.002f, -up, 28, H(0.052f, 0f), H(0f, 0f));
                s.Lathe(Yellow, V(side * 0.055f, -r * 0.84f, 0f), V(side * 0.35f, -1f, 0f), 10, H(0.009f, 0f), H(0.007f, 0.04f), H(0.012f, 0.05f), H(0f, 0.056f));
            }
            s.Tube(Yellow, 0.0055f, 8, ShopReal.Curve(16, V(-0.05f, r + 0.05f, 0f), V(-0.035f, r + 0.1f, 0f), V(0f, r + 0.118f, 0f), V(0.035f, r + 0.1f, 0f), V(0.05f, r + 0.05f, 0f)));
            Grime(s, 0, 0.35f, 0.25f);
            Quaternion lies = Quaternion.Euler(-5f, 4f, 3f);
            s.Move(0, ClockAt, lies, 1f);
            int straps = s.Count;
            // Two belts of somebody hold it on the sticks.
            foreach (float x in new[] { -0.115f, 0.075f })
            {
                Vector3 Loop(float t) { float a = t * 2f * Mathf.PI; return V(x, Deck + 0.105f + Mathf.Sin(a) * 0.112f, 0.25f + Mathf.Cos(a) * 0.112f); }
                foreach (float off in new[] { -0.009f, 0f, 0.009f }) s.Tube(Belt, ShopReal.Along(36, t => Loop(t) + V(off, 0f, 0f)), _ => 0.0065f, 6);
                s.Box(Yellow, V(x, Deck + 0.13f, 0.363f), V(0.019f, 0.014f, 0.004f), 0.003f, null, 1);
            }
            Grime(s, straps, 0.5f, 0.2f);
            Wire(s, RedWire, 0.0052f, ClockAt + V(0.07f, -0.02f, -0.045f), ClockAt + V(0.15f, 0.03f, -0.03f), V(0.19f, 0.42f, 0.27f), V(0.16f, 0.33f, 0.27f), V(0.135f, 0.27f, 0.25f));
            Wire(s, BlackWire, 0.0052f, ClockAt + V(0.03f, -0.05f, -0.045f), ClockAt + V(0.13f, -0.03f, -0.07f), V(0.17f, 0.44f, 0.22f), V(0.2f, 0.32f, 0.23f), V(0.135f, 0.25f, 0.23f));
            Wire(s, RedWire, 0.0052f, ClockAt + V(-0.07f, -0.02f, -0.045f), ClockAt + V(-0.17f, 0.02f, -0.02f), V(-0.25f, 0.38f, 0.28f), V(-0.27f, 0.28f, 0.27f), V(-0.24f, 0.25f, 0.25f));
            Fine(m, "Clock", to, Vector3.zero, s, 4f);
            var hand = new Sculpt();
            Hand(hand, 0f, r * 0.72f, 0.0045f, 0f);
            hand.Lathe(Black, V(0f, 0f, -0.002f), Vector3.forward, 12, H(0.008f, 0f), H(0.007f, 0.007f), H(0f, 0.008f));
            Fine(m, "Minute hand", to, ClockAt + lies * V(0f, 0f, 0.041f), hand, 3f, lies);
        }

        static void Hand(Sculpt s, float turn, float length, float wide, float z)
        {
            Vector3 way = Quaternion.Euler(0f, 0f, turn) * Vector3.up, side = V(way.y, -way.x, 0f);
            Vector3 On(float along, float across) => way * along + side * across + V(0f, 0f, z);
            Flat(s, Black, Vector3.forward, On(-length * 0.2f, -wide * 0.7f), On(-length * 0.2f, wide * 0.7f), On(length * 0.7f, wide), On(length, 0f), On(length * 0.7f, -wide));
        }

        static readonly Vector3 BoilerAt = V(0.42f, Deck, -0.06f);

        static void Boiler(Model m, Transform to)
        {
            var s = new Sculpt();
            const float r = 0.2f;
            // Hammered, so never quite round. It has been dropped once.
            Vector3 dent = V(-0.1f, 0.27f, 0.17f);
            void Body(params Vector2[] line)
            {
                int first = s.Count;
                s.Lathe(Copper, Vector3.zero, Vector3.up, 56, line);
                for (int i = first; i < s.Count; i++)
                {
                    Vector3 p = s.Points[i], outward = V(p.x, 0f, p.z).normalized;
                    s.Points[i] = p - outward * (0.02f * Mathf.Exp(-(p - dent).sqrMagnitude / 0.004f) + 0.0022f * (Patches(p, 26f) - 0.5f));
                }
            }
            Body(Enumerable.Range(0, 15).Select(i => H(r, 0.02f + i * 0.027f)).ToArray());
            Body(Enumerable.Range(0, 13).Select(i => { float a = i / 12f * 76f * Mathf.Deg2Rad; return H(r * 1.01f * Mathf.Cos(a), 0.4f + 0.135f * Mathf.Sin(a)); }).ToArray());
            foreach (float y in new[] { 0.035f, 0.21f, 0.4f })
            {
                s.Lathe(Copper.Times(0.8f), Vector3.up * y, Vector3.up, 56, H(r, -0.017f), H(r + 0.005f, -0.016f), H(r + 0.005f, 0.016f), H(r, 0.017f));
                for (int i = 0; i < 26; i++) { Vector3 way = Quaternion.Euler(0f, i * 360f / 26f, 0f) * Vector3.forward; Bolt(s, Copper.Times(1.15f), way * (r + 0.004f) + Vector3.up * y, way, 0.0075f); }
            }
            Vector3 seam = V(0.64f, 0f, 0.77f);
            for (int i = 0; i < 11; i++) if (i != 5) Bolt(s, Copper.Times(1.1f), seam * (r + 0.001f) + Vector3.up * (0.06f + i * 0.031f), seam, 0.0065f);
            // A neck with a lid that somebody screwed down with a fork.
            s.Lathe(Yellow, Vector3.up * 0.522f, Vector3.up, 32, H(0.062f, -0.012f), H(0.064f, 0f), H(0.05f, 0.006f), H(0.047f, 0.042f), H(0.066f, 0.046f), H(0.068f, 0.062f), H(0.06f, 0.068f), H(0.02f, 0.072f), H(0.018f, 0.09f), H(0f, 0.092f));
            for (int i = 0; i < 6; i++) { Vector3 way = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward; Bolt(s, Iron, way * 0.052f + Vector3.up * 0.588f, Vector3.up, 0.009f); }
            for (int i = 0; i < 3; i++) { Vector3 way = Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.forward; s.Prism(Iron, way * 0.16f, H(0.018f, 0.018f), way * 0.15f + Vector3.up * 0.03f, H(0.026f, 0.026f)); }
            Vector3 left = V(0.95f, 0f, 0.3f).normalized;
            s.Tube(Iron, 0.0105f, 9, ShopReal.Curve(18, left * (r + 0.004f) + Vector3.up * 0.36f, left * (r + 0.05f) + Vector3.up * 0.35f, left * (r + 0.06f) + Vector3.up * 0.28f, left * (r + 0.05f) + Vector3.up * 0.21f, left * (r + 0.004f) + Vector3.up * 0.2f));
            // Green where water stood, black where the fire was.
            Spots(s, 0, Verdigris, 0.42f, 13f, 0.55f);
            s.Shade(0, (p, n, c) => ShopReal.Mix(c, Soot, 0.75f * ShopReal.Step(0.17f, 0f, p.y + 0.07f * Patches(p, 11f)) + 0.35f * (1f - ShopReal.Step(0f, 0.02f, Mathf.Min(Mathf.Abs(p.y - 0.23f), Mathf.Abs(p.y - 0.42f))))));
            Grime(s, 0, 0.25f, 0.25f);
            s.Move(0, BoilerAt, Quaternion.identity, 1f);
            Fine(m, "Boiler", to, Vector3.zero, s, 4f);
        }
    }
}
