using System;
using System.Linq;
using UnityEngine;
using static RoomPlan;

// The second half of the bedroom: the round bay of the corner tower, the chair of the host that looks at the bed, his desk and what hangs on the walls.
public static partial class Bedroom
{
    // The bay is a circle that goes through both walls, but never past the outer face of the room.
    const float BayX = -4.35f, BayZ = 3.35f, BayR = 1.5f, BayLow = 2.387f, BayRight = -3.387f, BayFrom = 50.06f, BayTo = 219.94f;
    const float PaneHalf = 0.4f, PaneR = 1.4457f, PaneAngle = 15.47f, SeatIn = 1.08f, SeatOut = 1.42f, SeatHigh = 0.42f, Pelmet = 4.02f, NightChairTurn = 78f;
    static readonly float[] Panes = { 83f, 135f, 187f };
    static readonly Arch Lancet = new Arch(0f, 0.2f, 1.12f, 2.7f, 3.35f), WideLancet = new Arch(0f, 0.42f, 1.12f, 2.6f, 3.35f);
    // The middle one: Gerald hangs behind it. Origin of GeraldShop: on the floor below the middle of it.
    const float WideHalf = 0.62f, WideR = 1.366f, WideAngle = 24.41f;
    static bool IsWide(float angle) => angle == 135f;

    // Not fields: the plan is made before the fields of this file.
    static Vector3 NightChairPlace => new Vector3(-3.55f, 0f, 3f);
    static Vector3 NightTablePlace => new Vector3(-3.5f, 0f, 2.2f);
    static Vector3 DeskPlace => new Vector3(3.1f, 0f, 4.4f);
    static Vector3 StoolPlace => new Vector3(1.9f, 0f, 4.12f);

    static readonly Paint Teal = Paint.Of("#2f5351", 0.18f).With(Pattern.Cloth, "#16302f", 1f), Worn = Paint.Of("#6b8078", 0.08f).With(Pattern.Cloth, "#47605a", 1f), Painted = Paint.Of("#41564b", 0.3f), Rubbed = Paint.Of("#6d7a68", 0.2f),
        Woven = Paint.Of("#26304a", 0.1f).With(Pattern.Cloth, "#141a2c", 1f), Bone = Paint.Of("#cbbf9f", 0.4f), Skin = Paint.Of("#c79a7c", 0.3f), Amber = Paint.Of("#ffb765", 0.4f, 0f, 2.2f), Tea = Paint.Of("#4a2412", 0.8f), Yarn = Paint.Of("#8f7f5c", 0.1f), Knitted = Paint.Of("#8b5a35", 0.08f).With(Pattern.Cloth, "#57341d", 1f);

    static RoomPlan.Box[] BaySolid()
    {
        RoomPlan.Box Around(string name, float angle, float near, float far, float high, float wide) =>
            new RoomPlan.Box(name, BayAt(angle, (near + far) / 2f, high / 2f), V(far - near, high, wide), V(0f, -angle, 0f));
        return Enumerable.Range(0, 7).Select(i => Around("Bay wall", BayFrom + (i + 0.5f) * (BayTo - BayFrom) / 7f, BayR - 0.04f, BayR + 0.3f, High, 0.8f))
            .Concat(Enumerable.Range(0, 6).Select(i => Around("Bay seat", 60f + (i + 0.5f) * 25f, SeatIn, BayR, 0.5f, 0.56f))).ToArray();
    }

    static Vector3 BayWay(float angle) => V(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));

    static Vector3 BayAt(float angle, float radius, float y) => V(BayX, y, BayZ) + BayWay(angle) * radius;

    // A flat piece that stands across the circle and looks to its middle.
    static Face BayFace(float angle, float radius) => new Face(BayAt(angle, radius, 0f), V(-Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad)), Vector3.up, -BayWay(angle));

    static void AddBay(Model model)
    {
        Dry(model, "Bay", BayWalls());
        model.Part("Bay floor", null, Vector3.zero, BayFloor());
        model.Part("Bay windows", null, Vector3.zero, BayWindows());
        model.Part("Bay seat", null, Vector3.zero, BaySeat());
        model.Part("Bay curtains", null, Vector3.zero, BayCurtains());
        model.Part("Night", null, Vector3.zero, BayNight());
    }

    static Sculpt BayWalls()
    {
        var s = new Sculpt();
        foreach (float angle in Panes)
        {
            Face f = BayFace(angle, IsWide(angle) ? WideR : PaneR);
            float half = IsWide(angle) ? WideHalf : PaneHalf;
            Arch lancet = IsWide(angle) ? WideLancet : Lancet;
            Pierced(s, Mortar, Castle.Dark, f, -half, half, Spring, lancet, 0.2f);
            Courses(s, Stone, f, -half, half, 0f, HoleHigh, 10, 0, lancet.Wider(0.13f));
            Courses(s, Stone, f, -half, half, HoleHigh, Spring, 1, 0);
            Voussoirs(s, Pale, f, lancet, 0.13f, 0.07f);
            Hewn(s, Pale, f, 0.07f - half, half - 0.07f, Lancet.Low - 0.1f, Lancet.Low + 0.012f, -0.02f, IsWide(angle) ? 0.05f : 0.13f, 0.03f, 5, 0.003f);
            foreach (float side in Sides) s.Tube(Pale.Times(0.95f), 0.036f, 10, f.At(side * half, 0f, 0.012f), f.At(side * half, Spring, 0.012f));
        }
        // The round wall between the windows, stone by stone.
        float[] ends = { BayFrom, Panes[0] - PaneAngle, Panes[0] + PaneAngle, Panes[1] - WideAngle, Panes[1] + WideAngle, Panes[2] - PaneAngle, Panes[2] + PaneAngle, BayTo };
        for (int i = 0; i < ends.Length; i += 2)
        {
            const int strips = 6;
            for (int k = 0; k < strips; k++)
            {
                float a = Mathf.Lerp(ends[i], ends[i + 1], k / (float)strips), b = Mathf.Lerp(ends[i], ends[i + 1], (k + 1f) / strips);
                Flat(s, Mortar, -BayWay((a + b) / 2f), BayAt(a, BayR, 0f), BayAt(b, BayR, 0f), BayAt(b, BayR, Spring), BayAt(a, BayR, Spring));
            }
            for (int row = 0; row < 11; row++)
            {
                float low = row < 10 ? HoleHigh * row / 10f : HoleHigh, high = row < 10 ? HoleHigh * (row + 1f) / 10f : Spring, cut = row % 2 == 0 ? R(0.35f, 0.45f) : R(0.55f, 0.65f);
                foreach ((float from, float to) in new[] { (0f, cut), (cut, 1f) })
                {
                    float a = Mathf.Lerp(ends[i], ends[i + 1], from), b = Mathf.Lerp(ends[i], ends[i + 1], to), half = BayR * Mathf.Tan((b - a) / 2f * Mathf.Deg2Rad) - 0.007f;
                    Hewn(s, Stone.Times(R(0.78f, 1.2f)), BayFace((a + b) / 2f, BayR), -half, half, low + 0.007f, high - 0.007f, -0.015f, R(0.026f, 0.044f), 0.022f, 2, 0.0045f);
                }
            }
        }
        // From the circle to the edge of the vault.
        const int fine = 34;
        Vector3 Rim(float angle)
        {
            Vector3 way = BayWay(angle);
            float far = Mathf.Min(way.x < -0.001f ? (-HalfX - BayX) / way.x : 9f, way.z > 0.001f ? (HalfZ - BayZ) / way.z : 9f);
            if (way.z - way.x > 0.001f) far = Mathf.Min(far, (HalfX + HalfZ - Cut + BayX - BayZ) / (way.z - way.x));
            return BayAt(angle, far - 0.02f, Spring + 0.001f);
        }
        for (int i = 0; i < fine; i++)
        {
            float a = Mathf.Lerp(BayFrom, BayTo, i / (float)fine), b = Mathf.Lerp(BayFrom, BayTo, (i + 1f) / fine);
            Flat(s, Castle.Dark, Vector3.down, Rim(a), Rim(b), BayAt(b, BayR + 0.02f, Spring + 0.001f), BayAt(a, BayR + 0.02f, Spring + 0.001f));
        }
        // The moon stands right behind the wall, and only what faces it throws a shadow.
        const float skin = 1.63f, outside = -HalfX - WallThick + 0.01f, above = Spring + 0.05f;
        for (int i = 0; i < fine; i++)
        {
            float a = Mathf.Lerp(BayFrom - 2f, BayTo + 2f, i / (float)fine), b = Mathf.Lerp(BayFrom - 2f, BayTo + 2f, (i + 1f) / fine), middle = (a + b) / 2f;
            bool isOpen = Panes.Any(p => Mathf.Abs(p - middle) < (IsWide(p) ? 21f : 10.5f));
            void Behind(float low, float high) => Flat(s, Soot, BayWay(middle), BayAt(a, skin, low), BayAt(b, skin, low), BayAt(b, skin, high), BayAt(a, skin, high));
            Behind(0f, isOpen ? Lancet.Low - 0.02f : above);
            if (isOpen) Behind(Lancet.Top + 0.02f, above);
        }
        Flat(s, Soot, Vector3.left, V(outside, 0f, PortZ + HoleWide / 2f + 0.01f), V(outside, 0f, 2.93f), V(outside, above, 2.93f), V(outside, above, PortZ + HoleWide / 2f + 0.01f));
        Flat(s, Soot, Vector3.down, V(-6.5f, above, 1f), V(-HalfX - 0.05f, above, 1f), V(-HalfX - 0.05f, above, 5.4f), V(-6.5f, above, 5.4f));
        return s;
    }

    // Two rings of stones around one smooth one.
    static Sculpt BayFloor()
    {
        var s = new Sculpt();
        foreach ((float near, float far, int count, float shift) in new[] { (0.36f, 0.86f, 11, 0f), (0.86f, 1.49f, 18, 7f) })
            for (int i = 0; i < count; i++)
            {
                float a = shift + i * 360f / count, b = shift + (i + 1f) * 360f / count;
                Vector2 At(float angle, float radius, float gap) => H(BayX, BayZ) + H(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * radius + H(-Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * gap;
                Hewn(s, (i % 2 == 0 ? Pale.Times(0.62f) : Slate.Times(1.25f)).Times(R(0.85f, 1.1f)), Ground, At(a, near + 0.005f, 0.005f), At(a, far - 0.005f, 0.005f), At(b, far - 0.005f, -0.005f), At(b, near + 0.005f, -0.005f), -0.025f, R(0.007f, 0.0095f), 0.008f, 2, 0f);
            }
        s.Lathe(Pale.Times(0.7f), V(BayX, 0f, BayZ), Vector3.up, 28, H(0.355f, -0.02f), H(0.355f, 0.003f), H(0.345f, 0.009f), H(0f, 0.009f));
        return s;
    }

    static Sculpt BayWindows()
    {
        const float deep = -0.1f;
        var s = new Sculpt();
        foreach (float angle in new[] { Panes[0], Panes[2] })
        {
            Face f = BayFace(angle, PaneR);
            s.Tube(Castle.Iron, 0.011f, 6, f.At(0f, Lancet.Low, deep), f.At(0f, Lancet.Top, deep));
            for (int i = 1; i < 7; i++)
            {
                float v = Mathf.Lerp(Lancet.Low, Lancet.Top, i / 7.2f), half = Lancet.HalfAt(v);
                s.Tube(Castle.Iron, 0.009f, 5, f.At(-half, v, deep), f.At(half, v, deep));
            }
        }
        // He burns a candle on every sill, on both sides of the window with the trade. Some nights are long.
        foreach ((float angle, float side, float high) in new[] { (Panes[0], 0.03f, 0.045f), (Panes[2], -0.1f, 0.035f) }) Stub(s, BayFace(angle, PaneR).At(side, Lancet.Low + 0.012f, 0.07f), high, 0.021f);
        foreach ((float angle, float side, float high) in new[] { (Panes[0], -0.12f, 0.11f), (Panes[0], 0.12f, 0.16f), (Panes[2], -0.02f, 0.19f), (Panes[2], 0.11f, 0.08f) }) StairCandles.Candle(s, BayFace(angle, PaneR).At(side, Lancet.Low + 0.012f, 0.07f), high, 0.021f);
        return s;
    }

    // A candle that is out.
    static void Stub(Sculpt s, Vector3 at, float high, float thick)
    {
        Turned(s, Castle.Wax, at, Vector3.zero, 9, 10, (angle, y) => 1f + 0.07f * Mathf.Sin(angle * 3f + high * 60f), H(thick * 2.1f, 0f), H(thick * 1.4f, 0.006f), H(thick * 1.03f, high * 0.4f), H(thick, high * 0.9f), H(thick * 0.8f, high), H(0f, high - 0.006f));
        s.Tube(Soot, 0.0018f, 5, at + Vector3.up * (high - 0.008f), at + V(0.004f, high + 0.01f, 0.002f));
    }

    // Anything stuffed: a square that has gone round. Dent is how deep somebody sat in it.
    static void Puff(Sculpt s, Paint paint, Vector3 middle, Quaternion turn, Vector3 half, float dent = 0f, int rows = 13, int columns = 25)
    {
        float Full(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.55f);
        HallFurniture.Soft(s, paint, rows, columns, (r, c) =>
        {
            float up = (Mathf.Clamp01(r) - 0.5f) * Mathf.PI, around = c * 2f * Mathf.PI, wide = Mathf.Pow(Mathf.Max(Mathf.Cos(up), 0f), 0.4f);
            var p = V(Full(Mathf.Cos(around)) * wide, Mathf.Sin(up), Full(Mathf.Sin(around)) * wide);
            float hollow = p.y > 0f ? dent * p.y * Mathf.Exp(-(p.x * p.x + p.z * p.z) / 0.25f) : 0f;
            return middle + turn * (Vector3.Scale(p, half) + Vector3.down * hollow);
        }, (r, c) => 0.86f + 0.2f * r);
    }

    static Sculpt BaySeat()
    {
        const float from = 60f, to = 210f;
        var s = new Sculpt();
        float Turn(float t) => Mathf.Lerp(from, to, t);
        HallFurniture.Soft(s, Painted, 2, 49, (r, c) => BayAt(Turn(c), SeatIn + 0.02f, (1f - r) * SeatHigh), (r, c) => 1f);
        HallFurniture.Soft(s, Wood, 2, 49, (r, c) => BayAt(Turn(c), Mathf.Lerp(BayR, SeatIn - 0.01f, r), SeatHigh + 0.004f), (r, c) => 1f);
        foreach ((float y, float thick, Paint paint) in new[] { (SeatHigh - 0.012f, 0.02f, Wood), (SeatHigh - 0.055f, 0.008f, Rubbed), (0.035f, 0.035f, Wood) }) s.Tube(paint, Enumerable.Range(0, 41).Select(i => BayAt(Turn(i / 40f), SeatIn + 0.008f, y)).ToArray(), _ => thick, 8);
        foreach (float end in new[] { from, to })
        {
            Vector3 way = BayFace(end, 1f).Right * (end == from ? -1f : 1f);
            Flat(s, Painted, way, BayAt(end, SeatIn, 0f), BayAt(end, BayR, 0f), BayAt(end, BayR, SeatHigh), BayAt(end, SeatIn, SeatHigh));
        }
        // Pointed arches again, as in the bed.
        const int panels = 13;
        for (int i = 0; i < panels; i++)
        {
            Face f = BayFace(Turn((i + 0.5f) / panels), SeatIn + 0.014f);
            s.Tube(Rubbed, new Arch(0f, 0.065f, 0.1f, 0.24f, 0.34f).Around().Where((p, k) => k % 3 == 0).Select(p => f.At(p.x, p.y)).ToArray(), _ => 0.007f, 4);
        }
        // Four cushions. On one of them somebody has slept.
        for (int i = 0; i < 4; i++)
        {
            float a = Turn(i / 4f) + 1f, b = Turn((i + 1f) / 4f) - 1f, sag = i == 1 ? 0.03f : 0f;
            float End(float c) => Mathf.Sqrt(Mathf.Max(1f - Mathf.Pow(Mathf.Abs(2f * Mathf.Clamp01(c) - 1f), 10f), 0f));
            float Full(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 0.5f);
            HallFurniture.Soft(s, Teal.Times(1f + 0.12f * (i % 2)), 17, 15, (r, c) =>
            {
                float angle = r * 2f * Mathf.PI, end = End(c), up = Full(Mathf.Sin(angle));
                return BayAt(Mathf.Lerp(a, b, c), (SeatIn + SeatOut) / 2f + (SeatOut - SeatIn) * 0.49f * end * Full(Mathf.Cos(angle)), SeatHigh + 0.055f + (0.05f - (up > 0f ? sag * Mathf.Sin(Mathf.Clamp01(c) * Mathf.PI) : 0f)) * up * end);
            }, (r, c) => 0.94f + 0.1f * Mathf.Sin(c * 13f));
            foreach (float up in new[] { 0.018f, 0.092f }) s.Tube(OldGold, Enumerable.Range(0, 17).Select(k => BayAt(Mathf.Lerp(a + 1f, b - 1f, k / 16f), SeatIn + 0.012f, SeatHigh + up)).ToArray(), _ => 0.0065f, 4);
        }
        foreach ((float angle, float lean, Paint paint, float size) in new[] { (68f, 14f, Red, 0.19f), (84f, -8f, OldGold, 0.16f), (190f, -10f, Red, 0.18f), (203f, 12f, Knitted, 0.17f) })
        {
            Face f = BayFace(angle, SeatOut - 0.09f);
            Puff(s, paint, f.At(0f, SeatHigh + 0.1f + size * 0.9f), Quaternion.LookRotation(f.Out, Vector3.up) * Quaternion.Euler(72f, 0f, 0f) * Quaternion.Euler(0f, lean, 0f), V(size, 0.065f, size), 0.02f, 11, 21);
        }
        // Folded, but not for a guest.
        for (int i = 0; i < 3; i++) Puff(s, i == 1 ? Linen.Times(0.8f) : Knitted, BayAt(137f, 1.25f, SeatHigh + 0.125f + i * 0.036f), Quaternion.Euler(0f, 45f + i * 4f, 0f), V(0.2f, 0.02f, 0.13f), 0f, 7, 17);
        return s;
    }

    static Sculpt BayCurtains()
    {
        var s = new Sculpt();
        // Along the edge of the vault: a pelmet with bows, the same cloth as the bed.
        Vector3[] line = { V(-HalfX + 0.07f, 0f, BayLow - 0.12f), V(-HalfX + 0.07f, 0f, HalfZ - Cut - 0.03f), V(-HalfX + Cut + 0.03f, 0f, HalfZ - 0.07f), V(BayRight + 0.12f, 0f, HalfZ - 0.07f) };
        float[] far = { 0f, 0f, 0f, 0f };
        for (int i = 1; i < 4; i++) far[i] = far[i - 1] + Vector3.Distance(line[i - 1], line[i]);
        Vector3 Along(float t)
        {
            float walk = Mathf.Clamp01(t) * far[3];
            int i = walk < far[1] ? 0 : walk < far[2] ? 1 : 2;
            return Vector3.Lerp(line[i], line[i + 1], (walk - far[i]) / (far[i + 1] - far[i]));
        }
        Vector3 inward = V(1f, 0f, -1f).normalized;
        const int bows = 9;
        float Fold(float t, float up)
        {
            float own = Mathf.Clamp01(t) * bows % 1f;
            return Mathf.Sin(up * 11f + 4f * Mathf.Pow(2f * own - 1f, 2f)) * 4f * own * (1f - own);
        }
        Vector3 Hang(float t, float up, float layer) => Along(t) + Vector3.up * (Pelmet + 0.1f - (1f - up) * (0.34f + 0.12f * Mathf.Abs(Mathf.Sin(Mathf.Clamp01(t) * bows * Mathf.PI)))) + inward * (layer + 0.016f * Fold(t, up) * Mathf.Clamp01((1f - up) * 3f));
        // Both sides are made between 0.01 and 0.99, where the cloth still runs on.
        float On(float c) => 0.005f + 0.99f * c;
        HallFurniture.Soft(s, Red, 8, 82, (r, c) => Hang(On(c), r, 0.02f), (r, c) => 0.95f + 0.2f * Fold(On(c), r));
        HallFurniture.Soft(s, Red, 3, 82, (r, c) => Hang(On(c), 1f - r, 0.004f), (r, c) => 0.6f);
        s.Tube(OldGold, Enumerable.Range(0, 82).Select(i => Hang(On(i / 81f), 0f, 0.013f)).ToArray(), _ => 0.013f, 5);
        s.Tube(Wood, line.Select(p => p + Vector3.up * (Pelmet + 0.11f) + inward * 0.015f).ToArray(), _ => 0.045f, 10);
        for (int i = 1; i < bows; i++)
            if (i != 3) Turned(s, OldGold, Hang(i / (float)bows, 0f, 0.014f) + Vector3.down * 0.13f, 8, 8, H(0f, 0.005f), H(0.029f, 0f), H(0.026f, 0.042f), H(0.012f, 0.088f), H(0.023f, 0.117f), H(0f, 0.142f));
        // Tied back where the circle begins.
        foreach ((float x, float z, float phase) in new[] { (-HalfX + 0.24f, BayLow - 0.08f, 1f), (BayRight + 0.08f, HalfZ - 0.24f, 4f) })
        {
            const float tie = 1.35f;
            Vector3 post = V(x, 0f, z);
            float Crease(float angle, float y) => 0.65f * Mathf.Sin(angle * 8f + phase + 0.9f * Mathf.Sin(y * 2.2f)) + 0.35f * Mathf.Sin(angle * 13f - phase + y * 1.4f);
            HallFurniture.Soft(s, Red, 21, 45, (r, c) =>
            {
                float y = Mathf.Lerp(0.03f, Pelmet, r), angle = c * 2f * Mathf.PI, waist = Mathf.Exp(-Mathf.Pow((y - tie) / 0.36f, 2f)), over = Mathf.Exp(-Mathf.Pow((y - tie - 0.27f) / 0.16f, 2f));
                float radius = (Mathf.Lerp(0.14f + 0.03f * Mathf.Clamp01(tie - y), 0.095f, waist) + 0.022f * over) * (1f + 0.2f * Crease(angle, y));
                return post + V(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }, (r, c) => 0.88f + 0.28f * Crease(c * 2f * Mathf.PI, Mathf.Lerp(0.03f, Pelmet, r)));
            foreach (float up in new[] { -0.014f, 0.014f }) s.Tube(OldGold, Enumerable.Range(0, 17).Select(i => post + V(Mathf.Cos(i * Mathf.PI / 8f) * 0.113f, tie + up + 0.015f * Mathf.Sin(i * Mathf.PI / 8f + phase), Mathf.Sin(i * Mathf.PI / 8f) * 0.113f)).ToArray(), _ => 0.013f, 5);
        }
        return s;
    }

    // The room wanders through the castle, so it brings its own piece of night. So far outside the windows that whoever stands behind the bars does not go through it.
    static Sculpt BayNight()
    {
        const float far = 3.6f, wide = far / 2.1f, eyes = 1.6f;
        var s = new Sculpt();
        HallFurniture.Soft(s, Night, 2, 25, (r, c) => BayAt(Mathf.Lerp(40f, 230f, c), far, Mathf.Lerp(9f, -1.6f, r)), (r, c) => 1f);
        Face moon = BayFace(136.5f, far - 0.03f);
        s.Lathe(Paint.Of("#dfe8ff", 0f, 0f, 1.7f), moon.At(0f, eyes + (2.62f - eyes) * wide), moon.Out, 32, H(0.13f * wide, 0f), H(0f, 0.01f));
        void Branch(Face f, Vector2 from, Vector2 way, float thick, int more)
        {
            Vector2 to = from + way;
            s.Tube(Castle.Shadow, new[] { f.At(from.x, from.y), f.At(to.x, to.y) }, t => thick * (1f - 0.35f * t), 4);
            if (more == 0) return;
            foreach (float turn in new[] { -34f, 24f })
            {
                float a = (turn + more * 5f) * Mathf.Deg2Rad;
                Branch(f, to, H(way.x * Mathf.Cos(a) - way.y * Mathf.Sin(a), way.x * Mathf.Sin(a) + way.y * Mathf.Cos(a)) * 0.74f, thick * 0.6f, more - 1);
            }
        }
        Branch(BayFace(140f, far - 0.1f), H(0.2f * wide, eyes + (0.7f - eyes) * wide), H(-0.05f, 0.62f) * wide, 0.035f * wide, 2);
        Branch(BayFace(84f, far - 0.1f), H(-0.2f * wide, eyes + (0.8f - eyes) * wide), H(0.08f, 0.66f) * wide, 0.035f * wide, 2);
        return s;
    }

    static GameObject[] MoreThings() => new[]
    {
        Single("Bedroom night chair", m => m.Part("Chair", null, Vector3.zero, NightChair())), Single("Bedroom night table", m => m.Part("Table", null, Vector3.zero, NightTable())), Single("Bedroom round rug", m => m.Part("Rug", null, Vector3.zero, RoundRug())),
        Single("Bedroom desk", m => m.Part("Desk", null, Vector3.zero, Desk())), Single("Bedroom stool", m => m.Part("Stool", null, Vector3.zero, Stool())),
        Single("Bedroom wall things", m => { m.Part("Tapestry", null, Vector3.zero, Tapestry()); m.Part("Sleepers", null, Vector3.zero, Sleepers()); m.Part("Nightcaps", null, Vector3.zero, Nightcaps()); }),
    };

    // High ears, and turned to the bed. Seat, arms and head are worn through: somebody sits here every night. Looks along +z.
    static Sculpt NightChair()
    {
        var s = new Sculpt();
        Quaternion lean = Quaternion.Euler(-8f, 0f, 0f);
        Vector3 back = V(0f, 0.86f, -0.29f);
        var body = new Volume().Block(V(0f, 0.27f, 0f), V(0.35f, 0.09f, 0.33f), 0.04f).Block(back, V(0.33f, 0.5f, 0.07f), 0.06f, 0.03f, lean).Limb(back + lean * V(-0.25f, 0.5f, 0f), back + lean * V(0.25f, 0.5f, 0f), 0.075f, 0.075f, 0.03f);
        foreach (float side in Sides)
            body.Block(V(side * 0.37f, 0.4f, 0f), V(0.05f, 0.19f, 0.32f), 0.045f).Limb(V(side * 0.385f, 0.6f, -0.26f), V(side * 0.4f, 0.59f, 0.3f), 0.065f, 0.075f, 0.03f)
                .Block(V(side * 0.37f, 1.03f, -0.2f), V(0.04f, 0.32f, 0.15f), 0.038f, 0.05f, Quaternion.Euler(-8f, side * 8f, 0f)).Ball(V(side * 0.385f, 1.16f, -0.1f), V(0.045f, 0.17f, 0.1f), 0.05f);
        body.Skin(s, Teal, 0.075f);
        Puff(s, Teal.Times(1.1f), V(0f, 0.42f, 0.05f), Quaternion.identity, V(0.305f, 0.085f, 0.32f), 0.055f, 13, 25);
        // Buttons that pull the cloth in. One is gone, its thread is not.
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 4 - row % 2; i++)
            {
                Vector3 at = back + lean * V((i - (3 - row % 2) / 2f) * 0.14f, -0.12f + row * 0.13f, 0.07f);
                if (row == 1 && i == 2) s.Tube(Yarn, 0.003f, 5, at, at + V(0.008f, -0.02f, 0.02f), at + V(-0.004f, -0.06f, 0.018f));
                else s.Lathe(OldGold, at, lean * Vector3.forward, 10, H(0.02f, -0.004f), H(0.016f, 0.008f), H(0f, 0.012f));
            }
        // A cloth against the grease of a head.
        Vector2[] over = { H(0.13f, 0.082f), H(0.3f, 0.084f), H(0.46f, 0.094f), H(0.55f, 0.074f), H(0.592f, 0f), H(0.53f, -0.084f), H(0.36f, -0.086f) };
        HallFurniture.Soft(s, Linen.Times(0.22f), 21, 17, (r, c) =>
        {
            float t = Mathf.Clamp01(r) * (over.Length - 1f), x = 1f - 2f * c;
            int i = Mathf.Min((int)t, over.Length - 2);
            Vector2 p = Vector2.Lerp(over[i], over[i + 1], t - i);
            return back + lean * V(x * 0.2f + 0.012f * r, p.x - (r < 0.1f ? 0.02f * Mathf.Abs(Mathf.Sin(c * 15.7f)) : 0f), p.y + (r < 0.6f ? 0.004f : -0.004f));
        }, (r, c) => 1f - 0.55f * Mathf.Exp(-(Mathf.Pow((c - 0.5f) / 0.24f, 2f) + Mathf.Pow((r - 0.3f) / 0.13f, 2f))));
        foreach (float side in Sides)
        {
            // Pale where his hands lie.
            HallFurniture.Soft(s, Worn, 13, 9, (r, c) =>
            {
                float a = (c - 0.5f) * 2f, z = Mathf.Lerp(-0.02f, 0.315f, r), t = (z + 0.26f) / 0.56f, radius = Mathf.Lerp(0.065f, 0.075f, t) + 0.0035f * Mathf.Clamp01(8f * Mathf.Min(Mathf.Min(r, 1f - r), Mathf.Min(c, 1f - c)));
                return V(side * Mathf.Lerp(0.385f, 0.4f, t) + Mathf.Sin(a) * radius, Mathf.Lerp(0.6f, 0.59f, t) + Mathf.Cos(a) * radius, z);
            }, (r, c) => 0.85f + 0.3f * Mathf.Sin(Mathf.Clamp01(r) * Mathf.PI));
            // Four nails each have scratched a line.
            for (int i = 0; i < 4; i++) s.Tube(Raw.Times(0.6f), 0.0022f, 4, V(side * 0.4f - 0.036f + i * 0.021f, 0.672f - 0.006f * Mathf.Abs(i - 1.5f), 0.2f), V(side * 0.4f - 0.036f + i * 0.021f, 0.669f - 0.006f * Mathf.Abs(i - 1.5f), 0.3f));
            Turned(s, Wood, V(side * 0.31f, 0f, 0.27f), 12, 14, H(0.022f, 0f), H(0.032f, 0.03f), H(0.02f, 0.06f), H(0.042f, 0.13f), H(0.045f, 0.21f));
            s.Tube(Wood, new[] { V(side * 0.31f, 0.02f, -0.36f), V(side * 0.3f, 0.1f, -0.31f), V(side * 0.29f, 0.21f, -0.28f) }, t => 0.022f + 0.01f * t, 8);
            for (int i = 0; i < 6; i++) s.Lathe(Brass, V(side * 0.4f, 0.24f + i * 0.045f, 0.317f), Vector3.forward, 8, H(0.009f, 0f), H(0.007f, 0.006f), H(0f, 0.008f));
        }
        s.Tube(OldGold, 0.009f, 7, V(-0.34f, 0.2f, 0.33f), V(0f, 0.196f, 0.336f), V(0.34f, 0.2f, 0.33f));
        for (int i = 0; i < 30; i++) s.Beam(OldGold.Times(0.9f), V(-0.33f + i * 0.0228f, 0.198f, 0.334f), V(-0.33f + i * 0.0228f + R(-0.006f, 0.006f), 0.13f + R(-0.012f, 0.012f), 0.336f), 0.004f, 0.003f);
        // His blanket, over the arm.
        HallFurniture.Soft(s, Knitted, 21, 13, (r, c) =>
        {
            float walk = Mathf.Lerp(-0.16f, 0.6f, r), z = Mathf.Lerp(-0.17f, 0.15f, c), radius = 0.092f + 0.006f * Mathf.Sin(z * 60f + r * 3f), arc = radius * Mathf.PI, x, y;
            if (walk < 0f) (x, y) = (radius, walk);
            else if (walk < arc) (x, y) = (radius * Mathf.Cos(walk / radius), radius * Mathf.Sin(walk / radius));
            else (x, y) = (-radius - 0.04f * Mathf.Sin(z * 38f) * (walk - arc), arc - walk);
            return V(x - 0.392f, y + 0.6f, z);
        }, (r, c) => r * 9f % 2f < 1f ? 1.15f : 0.9f);
        return s;
    }

    // Cold tea, some nights of cups, and a little opera glass.
    static Sculpt NightTable()
    {
        const float top = 0.56f;
        var s = new Sculpt();
        s.Lathe(Brass.Times(0.8f), Vector3.zero, Vector3.up, 32, H(0f, top - 0.02f), H(0.2f, top - 0.02f), H(0.212f, top - 0.008f), H(0.208f, top + 0.012f), H(0.2f, top + 0.012f), H(0.196f, top), H(0f, top));
        Turned(s, Wood, Vector3.zero, 22, 11, H(0.02f, 0.13f), H(0.034f, 0.16f), H(0.02f, 0.2f), H(0.04f, 0.27f), H(0.02f, 0.34f), H(0.017f, 0.45f), H(0.03f, 0.5f), H(0.06f, top - 0.02f));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, 20f + i * 120f, 0f) * Vector3.forward;
            s.Tube(Wood, new[] { V(0f, 0.18f, 0f), way * 0.07f + Vector3.up * 0.14f, way * 0.15f + Vector3.up * 0.05f, way * 0.19f + Vector3.up * 0.018f }, t => 0.02f - 0.004f * t, 8);
        }
        void Cup(Vector3 at, Paint paint)
        {
            Turned(s, paint, at, 13, 14, H(0.022f, 0.004f), H(0.024f, 0.01f), H(0.034f, 0.03f), H(0.038f, 0.058f), H(0.036f, 0.059f), H(0.031f, 0.03f), H(0f, 0.022f));
            s.Tube(paint, Enumerable.Range(0, 8).Select(k => at + V(0.032f + 0.018f * Mathf.Sin(k * Mathf.PI / 7f), 0.046f - k * 0.0042f, 0f)).ToArray(), _ => 0.004f, 6);
        }
        s.Lathe(Bone, V(0.02f, top, -0.09f), Vector3.up, 24, H(0.03f, 0.001f), H(0.058f, 0.01f), H(0.056f, 0.012f), H(0f, 0.005f));
        Cup(V(0.02f, top + 0.004f, -0.09f), Bone);
        s.Lathe(Tea, V(0.02f, top + 0.004f, -0.09f), Vector3.up, 18, H(0.0355f, 0.05f), H(0f, 0.0505f));
        Cup(V(-0.12f, top, -0.02f), Bone.Times(0.8f));
        Cup(V(-0.12f, top + 0.032f, -0.02f), Rubbed);
        // The better to see you with.
        Quaternion lies = Quaternion.Euler(0f, 24f, 0f);
        Vector3 glass = V(0.06f, top + 0.027f, 0.09f);
        foreach (float side in Sides)
        {
            Vector3 tube = glass + lies * V(side * 0.03f, 0f, -0.035f);
            s.Lathe(Castle.Iron, tube, lies * Vector3.forward, 16, H(0f, 0f), H(0.015f, 0f), H(0.018f, 0.02f), H(0.018f, 0.045f), H(0.025f, 0.08f), H(0.024f, 0.082f));
            s.Lathe(Brass, tube + lies * V(0f, 0f, 0.076f), lies * Vector3.forward, 16, H(0.0255f, 0f), H(0.0275f, 0.003f), H(0.0275f, 0.008f), H(0.023f, 0.009f), H(0.022f, 0.006f));
            s.Lathe(Paint.Of("#28404a", 0.9f), tube + lies * V(0f, 0f, 0.082f), lies * Vector3.forward, 16, H(0.0235f, 0f), H(0f, 0.003f));
        }
        s.Tube(Brass, 0.006f, 8, glass + lies * V(-0.025f, 0f, 0f), glass + lies * V(0.025f, 0f, 0f));
        foreach ((float x, float z, float high) in new[] { (-0.1f, 0.12f, 0.03f), (-0.045f, 0.155f, 0.02f), (-0.15f, 0.075f, 0.055f) }) Stub(s, V(x, top, z), high, 0.016f);
        return s;
    }

    // Under his chair, with the place of two shoes worn into it. The chair looks along +z.
    static Sculpt RoundRug()
    {
        const float radius = 0.84f, low = 0.0185f, high = 0.0345f;
        var s = new Sculpt();
        float Top(float x, float z) => high + 0.004f * Mathf.Sin(x * 7f + z * 4f) * Mathf.Sin(z * 6f);
        void Ring(Paint paint, float near, float far, float up) => HallFurniture.Soft(s, paint, 3, 65, (r, c) =>
        {
            float size = Mathf.Lerp(far, near, r), angle = c * 2f * Mathf.PI, x = Mathf.Cos(angle) * size, z = Mathf.Sin(angle) * size;
            return V(x, Top(x, z) + up, z);
        }, (r, c) => 0.95f + 0.06f * Mathf.Sin(c * 40f));
        Ring(Teal, 0.62f, radius, 0f);
        Ring(Red.Times(0.8f), 0.36f, 0.62f, 0f);
        Ring(Teal.Times(0.85f), 0.001f, 0.36f, 0f);
        foreach ((float at, float half) in new[] { (0.62f, 0.014f), (0.36f, 0.011f), (0.77f, 0.007f) }) Ring(OldGold, at - half, at + half, 0.003f);
        s.Tube(OldGold, Enumerable.Range(0, 65).Select(i => V(Mathf.Cos(i * Mathf.PI / 32f) * radius, (low + high) / 2f, Mathf.Sin(i * Mathf.PI / 32f) * radius)).ToArray(), _ => 0.0125f, 7);
        for (int i = 0; i < 90; i++)
        {
            float angle = i * 4f * Mathf.Deg2Rad + R(-0.01f, 0.01f);
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            s.Beam(OldGold.Times(1.1f), way * radius + Vector3.up * 0.022f, way * (radius + R(0.045f, 0.065f)) + Vector3.up * 0.013f, 0.004f, 0.003f);
        }
        foreach (float side in Sides)
        {
            Quaternion turn = Quaternion.Euler(0f, side * 9f, 0f);
            float[] sole = { 0f, 0.028f, 0.035f, 0.033f, 0.029f, 0.033f, 0.043f, 0.047f, 0.044f, 0.031f, 0f };
            Vector3 Step(int k, float way)
            {
                Vector3 p = V(side * 0.12f, 0f, 0f) + turn * V(way * sole[k], 0f, 0.47f + k * 0.025f);
                return V(p.x, Top(p.x, p.z) + 0.0062f, p.z);
            }
            for (int k = 0; k < sole.Length - 1; k++) Flat(s, Worn, Vector3.up, Step(k, -1f), Step(k, 1f), Step(k + 1, 1f), Step(k + 1, -1f));
        }
        return s;
    }

    // Stands with its back at z = 0, whoever writes sits at +z. Painted once, rubbed to the wood where arms lie.
    static Sculpt Desk()
    {
        const float half = 0.7f, deep = 0.6f, top = 0.77f, shelf = 1.12f, back = 0.17f;
        var s = new Sculpt();
        void Knob(Vector3 at, float size) => s.Lathe(Brass, at, Vector3.forward, 9, H(0.008f * size, 0f), H(0.007f * size, 0.01f), H(0.015f * size, 0.018f), H(0.013f * size, 0.027f), H(0f, 0.031f));
        foreach (float side in Sides)
        {
            float middle = side * 0.485f;
            s.Box(Painted, V(middle, 0.42f, 0.3f), V(0.195f, 0.3f, 0.265f), 0.012f, null, 1);
            foreach (float x in Sides) foreach (float z in Sides) Turned(s, Wood, V(middle + x * 0.155f, 0f, 0.3f + z * 0.22f), 9, 9, H(0.018f, 0f), H(0.028f, 0.02f), H(0.02f, 0.05f), H(0.034f, 0.09f), H(0.034f, 0.13f));
            for (int i = 0; i < 3; i++)
            {
                // One does not go in any more: too full.
                float y = 0.215f + i * 0.185f, open = side > 0f && i == 2 ? 0.07f : 0f;
                s.Box(Painted.Times(1.15f), V(middle, y, 0.56f + open / 2f), V(0.165f, 0.08f, 0.013f + open / 2f), 0.009f, null, 1);
                foreach (float edge in Sides) s.Tube(Rubbed, 0.004f, 4, V(middle - 0.14f, y + edge * 0.057f, 0.574f + open), V(middle + 0.14f, y + edge * 0.057f, 0.574f + open));
                Knob(V(middle, y, 0.572f + open), 1.2f);
            }
            // What hangs out of it is the sleeve of a nightshirt.
            if (side > 0f) HallFurniture.Soft(s, Linen, 11, 9, (r, c) =>
            {
                float walk = Mathf.Clamp01(r) * 0.24f, x = middle - 0.09f + c * 0.1f + 0.006f * Mathf.Sin(r * 9f), fold = 0.007f * Mathf.Sin(c * 14f + r * 2f);
                return walk < 0.06f ? V(x, 0.669f + fold, 0.592f + walk) : V(x, 0.669f - (walk - 0.06f), 0.652f + fold + 0.004f);
            }, (r, c) => 0.9f);
        }
        s.Box(Painted, V(0f, 0.68f, 0.32f), V(0.3f, 0.05f, 0.22f), 0.008f, null, 1);
        s.Box(Painted.Times(0.8f), V(0f, 0.45f, 0.06f), V(0.3f, 0.26f, 0.012f), 0.004f, null, 1);
        s.Box(Lying, V(0f, top - 0.022f, deep / 2f), V(half + 0.03f, 0.022f, deep / 2f + 0.01f), 0.014f, null, 3);
        s.Box(Paint.Of("#5c2029", 0.4f).With(Pattern.Leather, "#30090f", 1f), V(0f, top, 0.375f), V(0.6f, 0.003f, 0.19f), 0.002f, null, 1);

        // Pigeonholes: a letter for everybody who stayed, none of them sent.
        s.Box(Painted.Times(0.55f), V(0f, (top + shelf) / 2f, 0.012f), V(half - 0.02f, (shelf - top) / 2f, 0.01f), 0.003f, null, 1);
        s.Box(Lying, V(0f, shelf, 0.095f), V(half, 0.014f, 0.105f), 0.01f, null, 2);
        s.Box(Painted, V(0f, 0.905f, back / 2f), V(half - 0.03f, 0.007f, back / 2f), 0.004f, null, 1);
        for (int i = 0; i <= 7; i++)
        {
            float x = Mathf.Lerp(-half + 0.03f, half - 0.03f, i / 7f);
            s.Box(Painted, V(x, (top + shelf) / 2f, back / 2f), V(i % 7 == 0 ? 0.013f : 0.006f, (shelf - top) / 2f, back / 2f), 0.004f, null, 1);
            if (i == 7) break;
            float middle = x + (half - 0.03f) / 7f;
            s.Box(Painted.Times(1.15f), V(middle, 0.838f, back - 0.006f), V(0.084f, 0.056f, 0.01f), 0.006f, null, 1);
            Knob(V(middle, 0.838f, back + 0.003f), 0.8f);
            for (int k = 0; k < (i * 5 + 2) % 4 + 1; k++)
            {
                Vector3 foot = V(middle - 0.05f + k * 0.026f, 0.915f, 0.09f + R(-0.01f, 0.02f));
                s.Beam(k % 3 == 1 ? Sheet.Times(0.75f) : Sheet, foot, foot + V(R(-0.03f, -0.008f), 0.14f + 0.02f * (k % 2), 0f), 0.0035f, 0.07f);
            }
        }
        foreach (float side in Sides) Turned(s, Wood, V(side * (half - 0.04f), shelf + 0.012f, 0.06f), 12, 12, H(0.02f, 0f), H(0.026f, 0.01f), H(0.012f, 0.025f), H(0.03f, 0.05f), H(0.024f, 0.075f), H(0f, 0.095f));
        // Glasses of guests who did not need them any longer.
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = V(-0.16f + i * 0.155f, shelf + 0.041f, 0.15f);
            Quaternion turn = Quaternion.Euler(0f, R(-14f, 14f), 0f);
            Paint wire = i % 2 == 0 ? Castle.Iron : Brass;
            foreach (float side in Sides)
            {
                s.Tube(wire, Enumerable.Range(0, 13).Select(k => at + turn * V(side * 0.033f + Mathf.Cos(k * Mathf.PI / 6f) * 0.025f, Mathf.Sin(k * Mathf.PI / 6f) * (i == 1 ? 0.02f : 0.025f), 0f)).ToArray(), _ => 0.0028f, 4);
                s.Tube(wire, 0.0024f, 4, at + turn * V(side * 0.058f, 0.003f, 0f), at + turn * V(side * 0.06f, 0.002f, -0.07f), at + turn * V(side * 0.06f, -0.022f, -0.09f));
            }
            s.Tube(wire, 0.0028f, 4, at + turn * V(-0.009f, 0.008f, 0f), at + turn * V(0f, 0.013f, 0.002f), at + turn * V(0.009f, 0.008f, 0f));
        }

        // The lamp that is always on.
        Vector3 lamp = V(-0.5f, top + 0.001f, 0.31f);
        Turned(s, Brass, lamp, 21, 18, H(0.075f, 0f), H(0.078f, 0.01f), H(0.05f, 0.022f), H(0.022f, 0.045f), H(0.026f, 0.075f), H(0.055f, 0.1f), H(0.062f, 0.13f), H(0.045f, 0.16f), H(0.028f, 0.172f), H(0.03f, 0.19f));
        s.Lathe(Brass, lamp + V(0.028f, 0.18f, 0f), Vector3.right, 10, H(0.004f, 0f), H(0.004f, 0.02f), H(0.012f, 0.022f), H(0.012f, 0.027f), H(0f, 0.028f));
        Turned(s, Amber, lamp, 12, 18, H(0.03f, 0.19f), H(0.08f, 0.196f), H(0.104f, 0.22f), H(0.092f, 0.265f), H(0.062f, 0.31f), H(0.036f, 0.335f));
        s.Tube(Brass, Enumerable.Range(0, 21).Select(k => lamp + V(Mathf.Cos(k * Mathf.PI / 10f) * 0.09f, 0.199f, Mathf.Sin(k * Mathf.PI / 10f) * 0.09f)).ToArray(), _ => 0.007f, 6);
        Turned(s, Bone.Times(1.1f), lamp, 7, 14, H(0.032f, 0.33f), H(0.026f, 0.37f), H(0.029f, 0.42f), H(0.026f, 0.42f));

        // His night book: every stroke an hour that they slept. Tonight there is a new page.
        Vector3 book = V(-0.02f, top + 0.004f, 0.385f);
        Quaternion lies = Quaternion.Euler(0f, -5f, 0f);
        s.Box(Hide, book + V(0f, 0.004f, 0f), V(0.178f, 0.004f, 0.125f), 0.003f, lies, 1);
        float Page(float x) => 0.011f + 0.02f * Mathf.Sin(Mathf.Clamp01(Mathf.Abs(x) / 0.17f) * 2.6f);
        foreach (float side in Sides)
        {
            HallFurniture.Soft(s, Sheet, 2, 11, (r, c) =>
            {
                float x = side > 0f ? c * 0.17f : (c - 1f) * 0.17f;
                return book + lies * V(x, Page(x), 0.236f * r - 0.118f);
            }, (r, c) => 1f);
            foreach (float end in Sides)
                for (int k = 0; k < 5; k++)
                {
                    float a = side * k * 0.034f, b = side * (k + 1f) * 0.034f;
                    Flat(s, Sheet.Times(0.7f), lies * Vector3.forward * end, book + lies * V(a, 0.006f, end * 0.118f), book + lies * V(b, 0.006f, end * 0.118f), book + lies * V(b, Page(b), end * 0.118f), book + lies * V(a, Page(a), end * 0.118f));
                }
            for (int line = 0; line < (side < 0f ? 2 : 7); line++)
                for (int k = 0; k < 14; k++)
                {
                    // The new page has only begun.
                    if (side < 0f && line == 1 && k > 1 || (k * 3 + line) % 13 == 5) continue;
                    float x = side * 0.09f - 0.062f + k * 0.0085f + k / 5 * 0.004f, z = -0.09f + line * 0.028f;
                    Vector3 from = V(x, Page(x) + 0.0012f, z - 0.008f), to = V(x + 0.0012f, Page(x) + 0.0012f, z + 0.008f), wide = V(0.0011f, 0f, 0f);
                    Flat(s, side < 0f ? Stain : Ink, Vector3.up, book + lies * (from - wide), book + lies * (from + wide), book + lies * (to + wide), book + lies * (to - wide));
                }
        }
        s.Tube(Red, 0.004f, 5, book + lies * V(0.004f, 0.014f, 0.1f), book + lies * V(0.01f, 0.004f, 0.14f), book + lies * V(0.026f, 0.002f, 0.175f));
        Vector3 ink = V(0.26f, top + 0.002f, 0.3f);
        Turned(s, Paint.Of("#1c2430", 0.85f), ink, 12, 16, H(0.032f, 0f), H(0.034f, 0.012f), H(0.028f, 0.032f), H(0.014f, 0.038f), H(0.017f, 0.048f), H(0.01f, 0.048f), H(0f, 0.03f));
        Vector3 Quill(float t) => ink + V(0.004f + 0.1f * t, 0.03f + 0.24f * t, 0.01f + 0.05f * t * t);
        s.Tube(Bone, Enumerable.Range(0, 9).Select(i => Quill(i / 8f)).ToArray(), t => 0.003f - 0.002f * t, 5);
        foreach (float side in Sides)
            for (int i = 0; i < 9; i++)
            {
                float a = 0.3f + i * 0.075f, b = a + 0.066f, wide = 0.026f * Mathf.Sin(Mathf.Clamp01((a - 0.26f) / 0.78f) * Mathf.PI) + 0.004f;
                Vector3 vane = V(0.36f, -0.15f, 0.92f).normalized * (side * wide);
                int first = s.Add(Quill(a), Vector3.up, Sheet);
                s.Add(Quill(b), Vector3.up, Sheet);
                s.Add(Quill(b + 0.03f) + vane, Vector3.up, Sheet.Times(0.7f));
                s.Add(Quill(a + 0.04f) + vane, Vector3.up, Sheet.Times(0.7f));
                s.BothSides(first, first + 1, first + 2);
                s.BothSides(first, first + 2, first + 3);
            }
        // A dish for small change. It is not change.
        Vector3 dish = V(0.48f, top + 0.001f, 0.4f);
        Turned(s, Brass, dish, 9, 20, H(0.03f, 0f), H(0.05f, 0.008f), H(0.062f, 0.02f), H(0.058f, 0.021f), H(0.045f, 0.011f), H(0f, 0.008f));
        for (int i = 0; i < 11; i++) Puff(s, Bone.Times(R(0.85f, 1.15f)), dish + Quaternion.Euler(0f, i * 97f, 0f) * V(0.004f + 0.0036f * i, 0.017f + (i < 4 ? 0.009f : 0f), 0f), Quaternion.Euler(R(-60f, 60f), i * 50f, R(-60f, 60f)), V(0.006f, 0.009f, 0.0055f), 0.002f, 5, 9);
        // Tied up with a ribbon.
        for (int i = 0; i < 4; i++) s.Box(Sheet.Times(1f - 0.08f * (i % 2)), V(0.58f, top + 0.006f + i * 0.008f, 0.26f), V(0.055f, 0.0036f, 0.075f), 0.001f, Quaternion.Euler(0f, 8f + i * 7 % 5, 0f), 1);
        s.Box(Red, V(0.58f, top + 0.019f, 0.26f), V(0.057f, 0.0185f, 0.006f), 0.002f, Quaternion.Euler(0f, 10f, 0f), 1);
        return s;
    }

    // On the cold side of the bed: a glass with somebody's teeth, and a bell that nobody answers.
    static Sculpt Stool()
    {
        const float top = 0.52f;
        var s = new Sculpt();
        s.Lathe(Painted, Vector3.zero, Vector3.up, 28, H(0f, top - 0.035f), H(0.165f, top - 0.035f), H(0.18f, top - 0.022f), H(0.178f, top - 0.004f), H(0.168f, top), H(0f, top));
        for (int i = 0; i < 3; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward, next = Quaternion.Euler(0f, 120f, 0f) * way;
            s.Tube(Wood, new[] { way * 0.18f + Vector3.up * 0.012f, way * 0.15f + Vector3.up * 0.2f, way * 0.1f + Vector3.up * (top - 0.03f) }, t => 0.013f + 0.01f * Mathf.Sin(t * Mathf.PI), 10);
            s.Tube(Wood, 0.009f, 7, way * 0.15f + Vector3.up * 0.2f, next * 0.15f + Vector3.up * 0.2f);
        }
        // A small cloth, not straight.
        HallFurniture.Soft(s, Linen.Times(0.85f), 15, 15, (r, c) =>
        {
            Vector3 p = Quaternion.Euler(0f, 31f, 0f) * V((2f * c - 1f) * 0.16f, 0f, (2f * r - 1f) * 0.16f);
            float far = p.magnitude, over = Mathf.Max(far - 0.178f, 0f);
            return p * (far > 0.186f ? 0.186f / far : 1f) + Vector3.up * (top + 0.004f - over * 1.5f);
        }, (r, c) => 1f);
        Vector3 glass = V(0.03f, top + 0.004f, 0.05f);
        Turned(s, Paint.Of("#8fa6a0", 0.95f), glass, 9, 18, H(0.026f, 0f), H(0.03f, 0.01f), H(0.034f, 0.05f), H(0.036f, 0.088f), H(0.033f, 0.088f), H(0.031f, 0.072f));
        s.Lathe(Paint.Of("#6f8a86", 0.95f), glass, Vector3.up, 18, H(0.0315f, 0.074f), H(0f, 0.0745f));
        Vector3 Jaw(int i, float y) => glass + V(Mathf.Cos(i * Mathf.PI / 8f) * 0.019f, y, Mathf.Sin(i * Mathf.PI / 8f) * 0.021f - 0.008f);
        s.Tube(Paint.Of("#a8565a", 0.7f), Enumerable.Range(0, 9).Select(i => Jaw(i, 0.079f)).ToArray(), _ => 0.006f, 6);
        for (int i = 0; i < 9; i++) Puff(s, Bone.Times(1.2f), Jaw(i, 0.088f), Quaternion.Euler(0f, 90f - i * 22.5f, 0f), V(0.0038f, 0.006f, 0.003f), 0f, 5, 7);
        Turned(s, Brass, V(-0.07f, top + 0.004f, -0.04f), 14, 18, H(0.036f, 0f), H(0.034f, 0.006f), H(0.024f, 0.028f), H(0.018f, 0.045f), H(0.006f, 0.052f), H(0.011f, 0.07f), H(0.008f, 0.1f), H(0f, 0.105f));
        return s;
    }

    // Above the table with the candle. The castle, a moon that sleeps, and three beds. In the middle one lies nobody.
    static Sculpt Tapestry()
    {
        const float middle = -2.5f, half = 0.53f, low = 1.38f, high = 3.36f;
        var s = new Sculpt();
        Vector3 On(float u, float v, float up) => Back.At(middle + u, v, 0.125f + up + 0.01f * Mathf.Sin(u * 13f + 0.5f * Mathf.Sin(v * 3f)) * Mathf.Clamp01((high - v) * 1.4f));
        HallFurniture.Soft(s, Woven, 21, 21, (r, c) => On((2f * c - 1f) * half, Mathf.Lerp(low, high, r) - 0.03f * (1f - r) * Mathf.Sin(c * 9f), 0f), (r, c) => 0.9f + 0.14f * Mathf.Sin(c * 14f));
        void Patch(Paint paint, float up, params Vector2[] rim)
        {
            Vector2 heart = rim.Aggregate(Vector2.zero, (a, b) => a + b) * (1f / rim.Length);
            for (int i = 0; i < rim.Length; i++) Flat(s, paint, Back.Out, On(heart.x, heart.y, up), On(rim[i].x, rim[i].y, up), On(rim[(i + 1) % rim.Length].x, rim[(i + 1) % rim.Length].y, up));
        }
        void Block(Paint paint, float up, float u0, float u1, float v0, float v1) => Patch(paint, up, H(u0, v0), H((u0 + u1) / 2f, v0), H(u1, v0), H(u1, (v0 + v1) / 2f), H(u1, v1), H((u0 + u1) / 2f, v1), H(u0, v1), H(u0, (v0 + v1) / 2f));
        foreach ((float inside, float thick) in new[] { (0.05f, 0.011f), (0.085f, 0.005f) })
        {
            Vector2[] corners = { H(-half + inside, low + inside + 0.03f), H(half - inside, low + inside + 0.03f), H(half - inside, high - inside), H(-half + inside, high - inside), H(-half + inside, low + inside + 0.03f) };
            for (int i = 0; i < 4; i++) s.Tube(OldGold.Times(1.2f), Enumerable.Range(0, 13).Select(k => Vector2.Lerp(corners[i], corners[i + 1], k / 12f)).Select(p => On(p.x, p.y, 0.004f)).ToArray(), _ => thick, 5);
        }
        Vector2 moon = H(0.17f, 2.95f);
        Patch(Linen.Times(1.05f), 0.007f, Enumerable.Range(0, 28).Select(i => moon + H(Mathf.Cos(i * Mathf.PI / 14f), Mathf.Sin(i * Mathf.PI / 14f)) * 0.17f).ToArray());
        foreach (float side in Sides) s.Tube(Ink, Enumerable.Range(0, 7).Select(i => moon + H(side * 0.07f + (i - 3) * 0.014f, 0.02f - 0.022f * Mathf.Sin(i * Mathf.PI / 6f))).Select(p => On(p.x, p.y, 0.012f)).ToArray(), _ => 0.004f, 5);
        s.Tube(Ink, Enumerable.Range(0, 7).Select(i => moon + H((i - 3) * 0.018f, -0.075f - 0.02f * Mathf.Sin(i * Mathf.PI / 6f))).Select(p => On(p.x, p.y, 0.012f)).ToArray(), _ => 0.004f, 5);
        Paint walls = Paint.Of("#6b6470", 0.1f).With(Pattern.Cloth, "#403b46", 1f), roof = Teal.Times(1.5f);
        foreach ((float u, float wide, float tall, float point) in new[] { (-0.05f, 0.24f, 2.44f, 0f), (-0.3f, 0.075f, 2.68f, 0.22f), (0.2f, 0.07f, 2.56f, 0.2f), (-0.08f, 0.06f, 2.78f, 0.24f), (0.34f, 0.05f, 2.4f, 0.16f) })
        {
            Block(walls.Times(0.85f + wide), 0.006f + 0.02f * (0.24f - wide), u - wide, u + wide, 2.12f, tall);
            if (point > 0f) Patch(roof, 0.012f, H(u - wide - 0.025f, tall), H(u, tall), H(u + wide + 0.025f, tall), H(u + wide * 0.4f, tall + point * 0.6f), H(u, tall + point), H(u - wide * 0.4f, tall + point * 0.6f));
        }
        foreach ((float u, float v) in new[] { (-0.3f, 2.52f), (-0.08f, 2.62f), (0.2f, 2.42f), (0.07f, 2.28f), (-0.18f, 2.26f) }) Block(OldGold.Times(1.7f), 0.0165f, u - 0.013f, u + 0.013f, v, v + 0.055f);
        for (int i = -1; i <= 1; i++)
        {
            float u = i * 0.28f;
            Block(Lying.Times(1.4f), 0.007f, u - 0.115f, u + 0.115f, 1.6f, 1.98f);
            Block(Linen, 0.0095f, u - 0.09f, u + 0.09f, 1.86f, 1.96f);
            Block(i == 0 ? Faded.Times(0.7f) : Red.Times(1.3f), 0.0115f, u - 0.1f, u + 0.1f, 1.62f, 1.85f);
            if (i != 0) Patch(Skin, 0.0135f, Enumerable.Range(0, 14).Select(k => H(u + Mathf.Cos(k * Mathf.PI / 7f) * 0.036f, 1.89f + Mathf.Sin(k * Mathf.PI / 7f) * 0.044f)).ToArray());
        }
        s.Tube(Castle.Iron, 0.014f, 10, Back.At(middle - half - 0.07f, high, 0.125f), Back.At(middle + half + 0.07f, high + 0.012f, 0.125f));
        foreach (float side in Sides)
        {
            float u = middle + side * (half - 0.03f);
            Puff(s, Castle.Iron, Back.At(middle + side * (half + 0.085f), high + 0.006f, 0.125f), Quaternion.identity, Vector3.one * 0.026f, 0f, 9, 13);
            s.Tube(Castle.Iron, 0.009f, 7, Back.At(u, high - 0.05f, 0f), Back.At(u, high - 0.03f, 0.11f), Back.At(u, high, 0.125f));
        }
        for (int i = 0; i < 26; i++)
        {
            float c = (i + 0.5f) / 26f, u = (2f * c - 1f) * half, v = low - 0.03f * Mathf.Sin(c * 9f);
            s.Beam(OldGold, On(u, v + 0.005f, 0f), On(u + R(-0.007f, 0.007f), v - R(0.05f, 0.075f), 0f), 0.0045f, 0.003f);
        }
        return s;
    }

    // Over the desk: whoever slept in this bed, drawn while they slept. The last frame is waiting.
    static Sculpt Sleepers()
    {
        var s = new Sculpt();
        Vector2[] places = { H(2.42f, 2.02f), H(2.9f, 2.3f), H(3.38f, 2.02f), H(3.86f, 2.3f) };
        Paint[] hair = { Paint.Of("#3a2415", 0.3f), Paint.Of("#8c8577", 0.2f), Paint.Of("#7a3b1b", 0.3f) };
        for (int i = 0; i < places.Length; i++)
        {
            Vector2 p = places[i];
            float crooked = (i - 1.5f) * 0.03f;
            Vector3 At(float u, float v, float up) => Back.At(p.x + u * Mathf.Cos(crooked) - v * Mathf.Sin(crooked), p.y + u * Mathf.Sin(crooked) + v * Mathf.Cos(crooked), 0.1f + up);
            void Oval(Paint paint, float u, float v, float wide, float tall, float up) => Flat(s, paint, Back.Out, Enumerable.Range(0, 22).Select(k => At(u + Mathf.Cos(k * Mathf.PI / 11f) * wide, v + Mathf.Sin(k * Mathf.PI / 11f) * tall, up)).ToArray());
            s.Lathe(i == 1 ? Wood : Brass, At(0f, 0f, -0.02f), Back.Out, 24, H(0.2f, -0.05f), H(0.206f, 0.012f), H(0.2f, 0.034f), H(0.186f, 0.04f), H(0.176f, 0.03f), H(0.17f, 0.016f));
            Oval(Paint.Of("#352a2c", 0.3f), 0f, 0f, 0.172f, 0.172f, 0f);
            Oval(Linen.Times(0.95f), 0f, 0.02f, 0.13f, 0.082f, 0.003f);
            // Up to the chin.
            Flat(s, new[] { Red, Teal.Times(1.3f), Knitted, Faded.Times(0.6f) }[i], Back.Out, Enumerable.Range(0, 15).Select(k => Mathf.PI * (1f + k / 14f)).Select(a => At(Mathf.Cos(a) * 0.162f, -0.052f + Mathf.Sin(a) * 0.108f, 0.008f)).ToArray());
            s.Tube(Linen, 0.009f, 6, At(-0.155f, -0.05f, 0.008f), At(0f, -0.045f, 0.012f), At(0.155f, -0.05f, 0.008f));
            s.Tube(Castle.Iron, 0.0025f, 4, At(-0.08f, 0.185f, 0f), At(0f, 0.27f, -0.015f), At(0.08f, 0.185f, 0f));
            if (i == 3) continue;
            Puff(s, Skin.Times(i == 1 ? 0.9f : 1f), At(0f, 0.012f, 0.006f), Quaternion.identity, V(0.045f, 0.058f, 0.014f), 0f, 11, 15);
            Oval(hair[i], 0f, 0.062f, 0.05f, 0.026f, 0.0215f);
            // The third one was awake.
            foreach (float side in Sides)
                if (i == 2)
                {
                    Oval(Linen.Times(1.2f), side * 0.02f, 0.016f, 0.013f, 0.013f, 0.0215f);
                    Oval(Ink, side * 0.02f, 0.016f, 0.0045f, 0.0045f, 0.023f);
                }
                else s.Tube(Ink, 0.0022f, 4, At(side * 0.02f - 0.011f, 0.016f, 0.0215f), At(side * 0.02f, 0.011f, 0.0225f), At(side * 0.02f + 0.011f, 0.016f, 0.0215f));
            s.Tube(Ink, 0.002f, 4, At(-0.01f, -0.02f, 0.0215f), At(0.01f, -0.021f, 0.0215f));
        }
        return s;
    }

    // Beside the wardrobe: a cap for every guest, washed and ready. Two hooks are free.
    static Sculpt Nightcaps()
    {
        const float high = 1.78f;
        var s = new Sculpt();
        s.Box(Painted, Right.At(-3.15f, high, 0.06f), V(0.018f, 0.055f, 0.5f), 0.01f, null, 2);
        s.Tube(Rubbed, 0.006f, 6, Right.At(-3.62f, high + 0.035f, 0.08f), Right.At(-2.68f, high + 0.035f, 0.08f));
        Paint[] cloths = { Red, Linen, Linen, Teal };
        for (int i = 0; i < 5; i++)
        {
            float u = -3.55f + i * 0.2f;
            s.Tube(Brass, 0.007f, 7, Right.At(u, high, 0.075f), Right.At(u, high - 0.01f, 0.13f), Right.At(u, high + 0.025f, 0.155f));
            Puff(s, Brass, Right.At(u, high + 0.032f, 0.157f), Quaternion.identity, Vector3.one * 0.013f, 0f, 5, 7);
            if (i == 2 || i == 4) continue;
            // Hangs from its rim, the point down.
            Vector3 Down(float t) => Right.At(u + 0.05f * Mathf.Sin(t * 2.4f + i), high - 0.01f - 0.42f * t, 0.14f + 0.02f * Mathf.Sin(t * 4f));
            HallFurniture.Soft(s, cloths[i], 13, 15, (r, c) =>
            {
                float t = 1f - Mathf.Clamp01(r), a = c * 2f * Mathf.PI, size = Mathf.Lerp(0.078f, 0.012f, Mathf.Pow(t, 0.8f)) * (1f + 0.12f * Mathf.Sin(a * 5f + t * 4f));
                return Down(t) + V(Mathf.Cos(a) * size * 0.6f, 0f, Mathf.Sin(a) * size);
            }, (r, c) => r * 7f % 2f < 1f ? 1.15f : 0.8f);
            s.Tube(Linen, Enumerable.Range(0, 15).Select(k => Down(0f) + V(Mathf.Cos(k * Mathf.PI / 7f) * 0.05f, 0f, Mathf.Sin(k * Mathf.PI / 7f) * 0.082f)).ToArray(), _ => 0.013f, 5);
            Puff(s, Linen, Down(1f) + Vector3.down * 0.02f, Quaternion.identity, Vector3.one * 0.03f, 0f, 7, 9);
        }
        return s;
    }
}
