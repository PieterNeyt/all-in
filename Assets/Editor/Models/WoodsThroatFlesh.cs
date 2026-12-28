using System;
using System.Linq;
using UnityEngine;

// The throat behind the Glutton: 22 m of wet flesh from z = -22 to 0, on its own floor at y = 0. Room to crawl is WoodsMap.ThroatHalf to both sides and WoodsMap.ThroatHigh.
public static class WoodsThroatFlesh
{
    public const int Pieces = 4;
    const int PerRow = 38;
    const float Long = WoodsMap.ThroatLong, Piece = Long / Pieces;
    // From the middle to the wall between two folds, and how high the middle is.
    const float Wide = WoodsMap.ThroatHalf + 0.2f, Up = WoodsMap.ThroatHigh / 2f + 0.12f, Corner = 2.6f;
    public const float Middle = WoodsMap.ThroatHigh / 2f;
    // Where it is tight, with teeth all around.
    static readonly float[] Gates = { -15.4f, -6.6f };

    static readonly Paint
        Wet = Paint.Of("#8f3436", 0.8f, 0.25f).With(Pattern.Meat, "#2a060c", 1f), Slime = Paint.Of("#7a5444", 0.96f, 0.9f).With(Pattern.Glazed, "#3a1a14", 1f), Hair = Paint.Of("#0d0807", 0.75f).With(Pattern.Strands, "#030202", 1f),
        Hand = Paint.Of("#a5867a", 0.7f, 0.3f).With(Pattern.Skin, "#6b2f30", 1f);

    // Everybody in the wall: where, at which angle around the throat (0 right, 90 up), how his head is turned, and who.
    public struct Guest
    {
        public float Along, Angle, Roll;
        public WoodsThroatGuest.Look Look;
    }

    // Than life: from this near that is what it takes to be seen.
    public const float Large = 1.15f;

    // The first one opens his eyes.
    public static readonly Guest[] Guests =
    {
        new Guest { Along = -10.4f, Angle = 16f, Roll = 24f, Look = new WoodsThroatGuest.Look { Seed = 3, Open = 0.12f, Eaten = 0.42f, HasEyes = false, Fine = 1.2f } },
        new Guest { Along = -19.2f, Angle = 158f, Roll = -38f, Look = new WoodsThroatGuest.Look { Seed = 1, Open = 0.85f, Snarl = 0.7f, Eaten = 0.55f } },
        new Guest { Along = -17.1f, Angle = 62f, Roll = 150f, Look = new WoodsThroatGuest.Look { Seed = 5, Open = 0.35f, Pull = 0.6f, Eaten = 0.75f, Cheek = 1f } },
        new Guest { Along = -12.8f, Angle = 172f, Roll = 70f, Look = new WoodsThroatGuest.Look { Seed = 8, Open = 0.05f, Eaten = 0.9f } },
        new Guest { Along = -8.3f, Angle = 128f, Roll = -112f, Look = new WoodsThroatGuest.Look { Seed = 2, Open = 1f, Snarl = 0.3f, Eaten = 0.5f, Cheek = -1f } },
        new Guest { Along = -4.2f, Angle = 34f, Roll = 8f, Look = new WoodsThroatGuest.Look { Seed = 6, Open = 0.6f, Snarl = 1f, Eaten = 0.65f } },
    };

    // Along, angle, how far out of the wall, how it is turned around its arm, left or right.
    static readonly (float along, float angle, float far, float turn, float side)[] Hands =
    {
        (-20.4f, 28f, 0.2f, 40f, 1f), (-18.6f, 142f, 0.16f, 200f, -1f), (-16.4f, 8f, 0.24f, 100f, 1f), (-13.6f, 74f, 0.3f, 20f, -1f), (-10.9f, 40f, 0.13f, 260f, 1f), (-9.1f, 166f, 0.22f, 330f, -1f), (-7.7f, 100f, 0.28f, 150f, 1f), (-3.4f, 152f, 0.24f, 70f, -1f), (-2.1f, 58f, 0.2f, 300f, 1f),
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Own(int i, int what) => Flesh.Noise(V(i * 7.31f, what * 3.77f, 2.5f), 1f);

    static Vector2 Round(float angle)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle), k = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), Corner) + Mathf.Pow(Mathf.Abs(s), Corner), -1f / Corner);
        return new Vector2(c * k * Wide, s * k * Up);
    }

    static float Low(float angle) => Flesh.Step(-0.35f, -0.8f, Mathf.Sin(angle));

    // 1 on a fold, 0 between two; they wander and are never the same distance apart.
    static float Fold(float z, float angle)
    {
        float aside = Mathf.Cos(angle), up = Mathf.Sin(angle), wander = Flesh.Noise(V(aside * 1.3f, up * 1.3f, z * 0.8f), 1f), t = z / 0.44f + 1.5f * wander + 0.25f * up;
        float wave = 0.5f + 0.5f * Mathf.Cos(t * 2f * Mathf.PI);
        return wave * wave * (0.35f + 1.1f * Flesh.Noise(V(aside * 2f, up * 2f, z * 1.7f + 9f), 1f));
    }

    static float Gate(float z)
    {
        float tight = 0f;
        foreach (float at in Gates) tight = Mathf.Max(tight, Flesh.Bell(z - at, 0.42f));
        // Behind them it is shut, and before the lips it is narrow once more.
        return Mathf.Max(tight, 0.75f * Flesh.Bell(z + 0.25f, 0.5f));
    }

    // How far the wall comes in, in metres.
    static float In(float z, float angle)
    {
        float aside = Mathf.Cos(angle), up = Mathf.Sin(angle), low = Low(angle), fold = Fold(z, angle), gate = Gate(z);
        float lumps = Flesh.Noise(V(aside * 3.4f, up * 3.4f, z * 3f), 1f), small = Flesh.Noise(V(aside * 9f, up * 9f, z * 9f + 4f), 1f), pleats = 0.5f + 0.5f * Mathf.Cos(angle * 17f + 3f * Flesh.Noise(V(aside, up, z), 2f));
        float deep = 0.15f * fold * (1f - 0.75f * low) + 0.09f * (lumps - 0.35f) * (1f - 0.5f * low) + 0.022f * small + gate * (0.17f + 0.07f * pleats) * (1f - 0.55f * low);
        // Boils in heaps.
        float boil = Flesh.Noise(V(aside * 15f, up * 15f, z * 13f), 1f), heap = Flesh.Step(0.56f, 0.72f, Flesh.Noise(V(aside * 1.6f, up * 1.6f, z * 1.1f + 20f), 1f));
        deep += 0.05f * heap * Flesh.Step(0.5f, 0.85f, boil);
        foreach (Guest guest in Guests)
        {
            float around = Mathf.Abs(Mathf.Repeat(angle * Mathf.Rad2Deg - guest.Angle + 180f, 360f) - 180f) * Mathf.Deg2Rad * 0.85f, far = Mathf.Sqrt(around * around + (z - guest.Along) * (z - guest.Along));
            // He lies in a hollow with a swollen edge.
            deep = Mathf.Lerp(deep, 0.02f + 0.02f * small, Flesh.Step(0.24f, 0.13f, far)) + 0.04f * Flesh.Bell(far - 0.27f, 0.06f);
        }
        // The end behind everybody is shut.
        return deep + 0.75f * Flesh.Step(-Long + 1.1f, -Long + 0.05f, z);
    }

    static Vector3 At(float z, float angle)
    {
        Vector2 wall = Round(angle);
        float keep = 1f - Mathf.Min(0.96f, In(z, angle) / wall.magnitude);
        // Folds hang over the way out.
        return V(wall.x * keep, Middle + wall.y * keep, z + 0.09f * Fold(z, angle) * (1f - Low(angle)) * Flesh.Step(0f, -0.6f, z));
    }

    // A place on the wall and the way out of it.
    public static (Vector3 point, Vector3 normal) On(float z, float angle)
    {
        const float e = 0.006f;
        Vector3 along = At(z + e, angle) - At(z - e, angle), around = At(z, angle + e) - At(z, angle - e);
        return (At(z, angle), Vector3.Cross(along * 100f, around * 100f).normalized);
    }

    static Color Tint(Vector3 p, float z, float angle, Color c)
    {
        float fold = Fold(z, angle), low = Low(angle), large = Flesh.Noise(V(p.x * 1.4f, p.y * 1.4f, p.z * 0.7f), 1f), rough = Flesh.Noise(p, 9f), fine = Flesh.Noise(p, 27f);
        c = Color.Lerp(Flesh.Of("#3a0a12"), c, 0.25f + 0.75f * Flesh.Step(0f, 0.55f, fold + 0.4f * (rough - 0.4f)));
        c = Color.Lerp(c, Flesh.Of("#c98a78"), 0.6f * Flesh.Step(0.55f, 1.1f, fold) * Flesh.Step(0.35f, 0.65f, large));
        c = Color.Lerp(c, Flesh.Of("#3a1424"), 0.45f * Flesh.Step(0.6f, 0.8f, Flesh.Noise(p + V(3f, 1f, 7f), 1.7f)));
        c = Color.Lerp(c, Flesh.Of("#8f6a48"), 0.4f * Flesh.Step(0.62f, 0.78f, Flesh.Noise(p + V(8f, 5f, 2f), 2.1f)) * (0.4f + rough));
        c = Color.Lerp(c, Flesh.Of("#d9b6a0"), 0.5f * Flesh.Step(0.03f, 0.05f, 0.05f * Flesh.Step(0.56f, 0.72f, Flesh.Noise(V(Mathf.Cos(angle) * 1.6f, Mathf.Sin(angle) * 1.6f, z * 1.1f + 20f), 1f)) * Flesh.Step(0.5f, 0.85f, Flesh.Noise(V(Mathf.Cos(angle) * 15f, Mathf.Sin(angle) * 15f, z * 13f), 1f))));
        // What everybody crawls through.
        c = Color.Lerp(c, Flesh.Of("#30150c"), 0.7f * low * Flesh.Step(0.3f, 0.6f, large));
        return c * (0.55f + 0.4f * rough + 0.45f * fine);
    }

    public static Sculpt Wall(int piece)
    {
        var s = new Sculpt();
        int rows = 126, columns = 97;
        float from = -Long + piece * Piece;
        float Z(float r) => from + r * Piece;
        float Angle(float c) => (c * 2f - 0.5f) * Mathf.PI;
        s.Sheet(Wet, (r, c) => On(Z(r), Angle(c)), rows, columns);
        int k = 0;
        s.Shade(0, (p, n, c) => { int i = k++; return Tint(p, Z(i / columns / (rows - 1f)), Angle(i % columns / (columns - 1f)), c); });
        Sculpt.Lighten(1.9f, s);
        return s;
    }

    static Quaternion Facing(Vector3 normal, float roll) => Quaternion.LookRotation(normal, Vector3.forward) * Quaternion.Euler(0f, 0f, roll);

    // Where a guest looks out of the wall. The middle of the flesh around him, not a fold.
    public static (Vector3 place, Quaternion turn) PlaceOf(Guest guest)
    {
        float angle = guest.Angle * Mathf.Deg2Rad;
        Vector2 wall = Round(angle);
        Vector3 inward = V(-wall.x, -wall.y, 0f).normalized;
        // Towards who comes.
        return (At(guest.Along, angle) + inward * 0.06f, Facing((inward + Vector3.back * 0.5f).normalized, guest.Roll));
    }

    public static Sculpt Eaten(int number)
    {
        Sculpt s = WoodsThroatGuest.Head(Guests[number].Look);
        (Vector3 place, Quaternion turn) = PlaceOf(Guests[number]);
        s.Move(0, place, turn, Large);
        return s;
    }

    // Hands that were still looking for the way out.
    public static Sculpt Arms(int piece)
    {
        var s = new Sculpt();
        foreach (var (along, angle, far, turn, side) in Hands.Where(h => PieceOf(h.along) == piece))
        {
            Sculpt one = People.Hand(Hand, side);
            var arm = new Volume().Limb(V(0f, 0.004f, 0f), V(0f, 0.12f, 0f), 0.027f, 0.034f).Limb(V(0f, 0.12f, 0f), V(0f, far + 0.12f, 0.02f), 0.034f, 0.062f, 0.04f).Fold(p => 0.007f * (Flesh.Noise(p, 38f) - 0.5f));
            arm.Skin(one, Hand, 0.016f);
            // Skin that slips off, down to the raw.
            one.Reshape(0, one.Count, (p, n) => (p + n * (0.004f * (Flesh.Noise(V(p.x * 60f, p.y * 14f, p.z * 60f), 1f) - 0.5f)), n));
            one.Shade(0, (p, _, c) => Color.Lerp(Color.Lerp(c, Flesh.Of("#7a1717"), Flesh.Step(0.42f, 0.62f, Flesh.Noise(p + V(along, 0f, 0f), 17f) + 0.9f * Mathf.Max(0f, p.y))), Flesh.Of("#3b3020"), 0.5f * Flesh.Step(0.5f, 0.7f, Flesh.Noise(p, 31f))) * (0.6f + 0.7f * Flesh.Noise(p, 55f)));
            Vector2 wall = Round(angle * Mathf.Deg2Rad);
            Vector3 inward = V(-wall.x, -wall.y, 0f).normalized, place = At(along, angle * Mathf.Deg2Rad) + inward * far;
            one.Move(0, place, Quaternion.FromToRotation(Vector3.down, (inward + V(0f, -0.25f, 0.35f)).normalized) * Quaternion.Euler(0f, turn, 0f), 1.02f);
            Sculpt.Lighten(0.7f, one);
            s.Join(one);
        }
        return s;
    }

    static int PieceOf(float z) => Mathf.Clamp(Mathf.FloorToInt((z + Long) / Piece), 0, Pieces - 1);

    // Two rows around every gate, and here and there one that grew where it should not.
    public static Sculpt Teeth(int piece)
    {
        var s = new Sculpt();
        void Set(int i, float z, float angle, float high, float lean, float crooked, float turn)
        {
            (Vector3 point, Vector3 normal) = On(z, angle);
            Vector2 wall = Round(angle);
            Vector3 inward = V(-wall.x, -wall.y, 0f).normalized, way = (inward + Vector3.forward * lean + crooked * V(Own(i, 3) - 0.5f, Own(i, 4) - 0.5f, Own(i, 5) - 0.5f)).normalized;
            Sculpt tooth = WoodsThroatGuest.OneTooth(Mathf.FloorToInt(Own(i, 1) * 31.9f), Color.Lerp(Flesh.Of("#cdb27a"), Flesh.Of("#7f6234"), Own(i, 2)));
            tooth.Move(0, point - normal * (high * 0.12f), Quaternion.FromToRotation(Vector3.up, way) * Quaternion.Euler(0f, turn, 0f), high);
            Sculpt.Lighten(0.16f, tooth);
            s.Join(tooth);
        }
        for (int g = 0; g < Gates.Length; g++)
        {
            if (PieceOf(Gates[g]) != piece) continue;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < PerRow; i++)
                {
                    int own = g * 100 + row * 45 + i;
                    float angle = (i + 0.2f * Own(own, 7) + 0.5f * row) * 2f * Mathf.PI / PerRow;
                    // Broad side to the front, as in a jaw.
                    if (Own(own, 8) > 0.17f) Set(own, Gates[g] - 0.07f + 0.12f * row, angle, Mathf.Lerp(0.085f, 0.15f, Own(own, 9)) * (1f - 0.45f * Low(angle)), -0.5f, 0.3f, 30f * (Own(own, 6) - 0.5f));
                }
        }
        for (int i = piece * 12; i < piece * 12 + 12; i++)
        {
            // In nests of a few.
            int nest = i / 4;
            float z = -Long + (piece + 0.15f + 0.7f * Own(nest, 11)) * Piece + 0.16f * (Own(i, 12) - 0.5f), angle = 2.8f * Mathf.PI * Own(nest, 13) + 0.22f * (Own(i, 14) - 0.5f);
            Set(300 + i, z, angle, Mathf.Lerp(0.025f, 0.055f, Own(i, 15)), 0f, 0.7f, 360f * Own(i, 6));
        }
        return s;
    }

    // Wet hair that hangs from above and sticks to the wall, and threads of slime from side to side.
    public static Sculpt Strands(int piece)
    {
        var s = new Sculpt();
        float from = -Long + piece * Piece;
        for (int tuft = 0; tuft < 5; tuft++)
        {
            int own = piece * 10 + tuft;
            float z = from + Piece * (tuft + 0.2f + 0.6f * Own(own, 21)) / 5f, middle = Mathf.PI * (0.5f + 0.55f * (Own(own, 22) - 0.5f) * 2f);
            Vector3 tip = At(z, middle);
            for (int i = 0; i < 13; i++)
            {
                int hair = own * 20 + i;
                (Vector3 root, Vector3 normal) = On(z + 0.13f * (Own(hair, 23) - 0.5f), middle + 0.13f * (Own(hair, 24) - 0.5f));
                float length = Mathf.Lerp(0.18f, 0.62f, Own(hair, 25)) * Mathf.Lerp(0.6f, 1.1f, Own(own, 26));
                Vector3 to = V(0.35f * (Own(own, 27) - 0.5f) + 0.1f * (Own(hair, 28) - 0.5f), -1f, 0.3f * (Own(own, 29) - 0.5f) + 0.1f * (Own(hair, 30) - 0.5f)) * length;
                var path = new Vector3[6];
                for (int k = 0; k < path.Length; k++)
                {
                    float t = k / 5f;
                    path[k] = root - normal * 0.01f + normal * (0.09f * length * t * (1f - t) * 4f) + to * t + 0.05f * length * V(Mathf.Sin(t * 5f + own) + 0.4f * Mathf.Sin(t * 9f + hair), 0f, Mathf.Cos(t * 6f + own)) - V(0.55f * t * (root.x - tip.x), 0f, 0.55f * t * (root.z - tip.z));
                }
                s.Tube(Hair, path, t => Mathf.Lerp(0.0036f, 0.001f, t * t), 3);
            }
        }
        for (int i = 0; i < 7; i++)
        {
            int own = 200 + piece * 10 + i;
            float z = from + Piece * Own(own, 31), a = Mathf.PI * Mathf.Lerp(0.15f, 0.85f, Own(own, 32)), b = a + Mathf.Lerp(0.5f, 1.5f, Own(own, 33)) * (a > Mathf.PI / 2f ? -1f : 1f), thick = Mathf.Lerp(0.004f, 0.011f, Own(own, 34));
            Vector3 one = At(z, a), two = At(z + 0.3f * (Own(own, 35) - 0.5f), b);
            var path = new Vector3[11];
            for (int k = 0; k < path.Length; k++) path[k] = Vector3.Lerp(one, two, k / 10f) + V(0f, -0.16f * (1f - Mathf.Pow(k / 5f - 1f, 2f)) * (one - two).magnitude, 0f);
            s.Tube(Slime, path, t => thick * (0.35f + 1.9f * Mathf.Pow(Mathf.Abs(2f * t - 1f), 3f) + 0.7f * Flesh.Bell(t - 0.5f, 0.08f)), 6);
        }
        Sculpt.Lighten(0.9f, s);
        return s;
    }
}
