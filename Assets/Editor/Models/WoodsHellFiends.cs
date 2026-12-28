using UnityEngine;
using static HellShape;

// The large ones: the gate made of people, the giant behind the sea, and those who stand between the trees.
public static partial class WoodsHellModels
{
    public const string GateUpper = "Hell gate upper", GateLower = "Hell gate lower", GatePeople = "Hell gate people", GateUpperPeople = "Hell gate upper people", GateTongue = "Hell gate tongue", GateEye = "Hell gate eye", GateLid = "Hell gate lid", GateFire = "Hell gate throat";
    public const string GiantTorso = "Hell giant torso", GiantHead = "Hell giant head", GiantJaw = "Hell giant jaw", GiantStrands = "Hell giant strands", GiantHand = "Hell giant hand";
    public const string DemonBody = "Hell demon body", DemonHead = "Hell demon head", DemonJaw = "Hell demon jaw";
    public static readonly Vector3[] GateEyes = { V(-1.75f, 6.5f, 3.1f), V(1.75f, 6.5f, 3.1f) };
    // On the shoulders of the giant, and in his head; the same for a demon.
    public static readonly Vector3 GiantNeck = V(0f, 0.92f, 0.08f), GiantHinge = V(0f, 0.06f, 0.05f), DemonNeck = V(0f, 2.36f, 0.2f), DemonHinge = V(0f, 0.045f, 0.03f);

    static readonly float[] sides = { -1f, 1f };

    // ---- The gate

    static void MakeGate()
    {
        var upper = new Volume()
            .Ball(V(0f, 6.6f, -0.6f), V(4.3f, 3.9f, 4.4f), 0.6f)
            .Ball(V(0f, 4.4f, 0.6f), V(3.7f, 2f, 3.7f), 0.8f)
            .Ball(V(0f, 7.75f, 2.7f), V(3f, 0.7f, 1.6f), 0.5f)
            .Limb(V(0f, 6.6f, 3.5f), V(0f, 4.9f, 4.3f), 0.45f, 0.62f, 0.35f);
        foreach (float side in sides)
            upper.Ball(V(side * 2.6f, 5.1f, 2.4f), V(1.1f, 0.8f, 1.1f), 0.5f)
                .CarveBall(V(side * 1.75f, 6.45f, 3.75f), V(1.2f, 0.95f, 1.5f), 0.25f)
                .CarveBall(V(side * 0.36f, 4.6f, 4.75f), V(0.22f, 0.3f, 0.6f), 0.1f);
        upper.CarveLimb(V(0f, 1.2f, 6f), V(0f, 1.2f, -7f), 2.55f, 2.4f, 0.3f).Cut(V(0f, 2.9f, 0f), Vector3.down, 0.2f)
            .Fold(p => 0.13f * Mathf.Sin(9f * p.y + 3f * Mathf.Sin(p.x * 2f)) * Flesh.Step(6.8f, 8f, p.y) + 0.3f * N(p, 1.3f));
        var s = new Sculpt();
        upper.Skin(s, Raw.Times(0.9f), 0.26f);
        Sculpt.Lighten(1f, s);
        // Teeth, each as long as an arm.
        for (int i = 0; i < 13; i++)
        {
            float a = Mathf.Lerp(-1.45f, 1.45f, i / 12f), tall = 1.15f + 0.5f * Mathf.Abs(Mathf.Sin(i * 1.9f));
            Vector3 root = V(2.75f * Mathf.Sin(a), 3.35f + 0.25f * Mathf.Cos(a), 0.7f + 3.1f * Mathf.Cos(a));
            s.Tube(Tooth.Times(3f), new[] { root + Vector3.up * 0.4f, root, root + V(R(-0.15f, 0.15f), -tall * 0.6f, 0.12f), root + V(R(-0.2f, 0.2f), -tall, -0.05f) }, t => Mathf.Lerp(0.3f, 0.03f, t * t), 7);
        }
        // Horns like dead trees.
        foreach (float side in sides) FreeModels.Put(s, "Dead trunk", Char.Times(1.8f), V(side * 3.6f, 10.6f, -0.6f), Quaternion.Euler(0f, 90f - 90f * side, 62f), V(1.75f, 1.6f, 1.6f));
        FreeModels.Put(s, "Root cluster", Char.Times(1.6f), V(0f, 9.4f, -0.8f), Quaternion.Euler(-14f, 0f, 0f), V(1.9f, 1.7f, 1.7f));
        Keep(GateUpper, s);

        // Cheeks and the lower jaw: they carry the rest, and stand in the ground.
        var lower = new Volume();
        foreach (float side in sides)
            lower.Limb(V(side * 3.7f, -1.4f, 0.4f), V(side * 3.5f, 4.3f, 0f), 1.45f, 1.15f, 0.6f).Limb(V(side * 3.4f, -0.4f, 2.4f), V(side * 2.9f, 0.2f, 3.9f), 1f, 0.6f, 0.5f).Limb(V(side * 3.6f, -1.6f, -4f), V(side * 3.4f, 3.5f, -2.5f), 1.3f, 1f, 0.6f);
        lower.CarveLimb(V(0f, 1.6f, 7f), V(0f, 1.6f, -7f), 2.2f, 2.2f, 0.2f).Fold(p => 0.3f * N(p, 1.2f) + 0.08f * Mathf.Sin(p.y * 8f + 2f * Mathf.Sin(p.z)));
        s = new Sculpt();
        lower.Skin(s, Raw.Times(0.8f), 0.26f);
        Sculpt.Lighten(1f, s);
        foreach (float side in sides) for (int i = 0; i < 5; i++)
            {
                Vector3 root = V(side * (2.35f + 0.12f * i), 0.1f, 3.9f - 1.1f * i);
                s.Tube(Tooth.Times(3f), new[] { root + Vector3.down * 0.4f, root + Vector3.up * 0.35f, root + V(-side * 0.12f, 1f + 0.35f * Mathf.Sin(i * 2f), 0f) }, t => Mathf.Lerp(0.27f, 0.03f, t * t), 7);
            }
        Keep(GateLower, s);
        Grown(upper, true);
        Grown(lower, false);

        // From between its teeth out over the lava.
        s = new Sculpt();
        s.Sheet(Raw.Times(1.25f), (r, c) =>
        {
            float z = Mathf.Lerp(4.6f, -6.4f, r), a = Mathf.Lerp(-1.25f, 1.25f, c), wide = Mathf.Lerp(1.75f, 1.45f, r) * (r > 0.9f ? 1f - (r - 0.9f) * 4f : 1f);
            return (V(wide * Mathf.Sin(a), 0.05f - 0.9f * (1f - Mathf.Cos(a)) - 0.05f * Mathf.Exp(-a * a * 40f) - (r > 0.93f ? (r - 0.93f) * 5f : 0f) + 0.03f * N(V(a * 2f, 0f, z), 2f), z), V(Mathf.Sin(a), Mathf.Cos(a), 0f));
        }, 34, 15);
        s.Sheet(Raw.Times(0.6f), (r, c) => (V(Mathf.Lerp(-1.6f, 1.6f, c), -0.75f - 0.5f * Mathf.Sin(c * Mathf.PI), Mathf.Lerp(4.6f, -6.6f, r)), Vector3.down), 12, 6);
        Keep(GateTongue, s);

        s = new Sculpt();
        s.Sheet(Paint.Of("#d8c08a", 0.9f, 0f, 0.3f), (r, c) =>
        {
            float a = r * Mathf.PI, b = c * 2f * Mathf.PI;
            Vector3 p = V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a));
            return (p * 0.92f, p);
        }, 26, 25);
        s.Shade(0, (at, way, color) =>
        {
            float a = Vector3.Angle(at, Vector3.forward);
            return a < 9f ? Color.black : a < 27f ? Color.Lerp(new Color(1f, 0.55f, 0.05f), new Color(0.7f, 0.05f, 0f), (a - 9f) / 18f) : Color.Lerp(color, new Color(0.45f, 0.03f, 0.02f), Mathf.Clamp01((a - 30f) / 60f) * (0.4f + Flesh.Noise(at, 5f)));
        });
        Keep(GateEye, s);
        s = new Sculpt();
        s.Sheet(Raw.Times(0.8f), (r, c) =>
        {
            float a = Mathf.Lerp(-0.45f, 1.7f, r), b = Mathf.Lerp(-1.6f, 1.6f, c);
            Vector3 p = V(Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a) * Mathf.Cos(b));
            return (p * (1.02f + 0.03f * Mathf.Sin(a * 14f)), p);
        }, 12, 13);
        Keep(GateLid, s);

        // What burns at the end of its throat.
        s = new Sculpt();
        s.Sheet(Hot, (r, c) => (V(2.6f * r * Mathf.Cos(c * 6.2832f), 1.6f + 2.2f * r * Mathf.Sin(c * 6.2832f), 0f), Vector3.forward), 3, 17);
        Keep(GateFire, s);
    }

    // It is made of people, and they are still in it.
    static void Grown(Volume flesh, bool isUpper)
    {
        var people = new HellShape();
        for (int i = 0; i < (isUpper ? 34 : 18); i++)
        {
            float side = sides[i % 2];
            Vector3 way = isUpper ? V(R(-1f, 1f), R(-0.1f, 1f), R(-0.2f, 1f)).normalized : V(side, R(-0.2f, 0.2f), R(-0.4f, 0.8f)).normalized;
            // The face itself stays free.
            if (isUpper && way.z > 0.55f && way.y < 0.45f && Mathf.Abs(way.x) < 0.75f) continue;
            Vector3 at = (isUpper ? V(0f, 6.4f, 0f) : V(side * 3.7f, R(0.8f, 3.6f), 0f)) + way * (isUpper ? 6.5f : 3f);
            float left = flesh.At(at);
            for (int k = 0; k < 60 && left > 0.02f; k++)
            {
                at -= way * (left * 0.7f);
                left = flesh.At(at);
            }
            if (left > 0.05f) continue;
            bool isCurled = i % 4 == 0;
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, (way + Vector3.up * 0.35f).normalized) * Quaternion.Euler(0f, R(0f, 360f), 0f);
            people.Person(isCurled ? Curled : Begs, i % 2 == 0 ? Skin.Times(1.6f) : Ash.Times(1.7f), at - way * (isCurled ? 0.1f : 1.05f), turn, 1.12f, 6);
            people.Moves(isCurled ? Way.Still : Way.Writhes, at - way * 0.8f, R(0f, 0.98f));
        }
        Keep(people.ToMesh(isUpper ? GateUpperPeople : GatePeople));
    }

    // ---- The one behind the sea. As large as one metre, the setup makes him sixty times that

    static void MakeGiant()
    {
        var body = new Volume()
            .Ball(V(0f, -0.15f, 0f), V(0.86f, 0.72f, 0.5f), 0.1f)
            .Limb(V(-0.75f, 0.42f, -0.02f), V(0.75f, 0.42f, -0.02f), 0.26f, 0.26f, 0.12f)
            .Limb(V(0f, 0.4f, 0f), V(0f, 1f, 0.05f), 0.24f, 0.2f, 0.08f);
        foreach (float side in sides)
            body.Ball(V(side * 0.42f, 0.12f, 0.3f), V(0.44f, 0.3f, 0.24f), 0.07f).Ball(V(side * 1.05f, 0.36f, 0f), V(0.4f, 0.38f, 0.38f), 0.1f)
                .Limb(V(side * 0.3f, 0.5f, 0f), V(side * 0.12f, 0.88f, 0.04f), 0.17f, 0.12f, 0.1f)
                .Limb(V(side * 1.18f, 0.25f, 0f), V(side * 1.42f, -0.62f, 0.3f), 0.27f, 0.2f, 0.08f).Limb(V(side * 1.42f, -0.62f, 0.3f), V(side * 1.05f, -1f, 0.95f), 0.21f, 0.15f, 0.06f);
        foreach (float side in sides) for (int i = 0; i < 5; i++) body.CarveLimb(V(side * 0.1f, -0.12f - 0.11f * i, 0.62f), V(side * 0.62f, -0.2f - 0.11f * i, 0.42f), 0.03f, 0.02f, 0.03f);
        body.Fold(p => 0.02f * Mathf.Abs(Mathf.Sin(p.y * 17f + 3f * p.x * p.x)) * Flesh.Step(0.05f, -0.5f, p.y) + 0.035f * N(p, 6f));
        var s = new Sculpt();
        body.Skin(s, Char.Times(2.2f), 0.05f);
        Sculpt.Lighten(1f, s);
        // Spikes on his shoulders, each a church.
        for (int i = 0; i < 16; i++)
        {
            float side = sides[i % 2], along = R(0.5f, 1.3f);
            Vector3 from = V(side * along, 0.6f - 0.12f * Mathf.Abs(along - 0.8f), R(-0.2f, 0.2f));
            s.Tube(Char.Times(1.4f), new[] { from, from + V(side * 0.07f, R(0.12f, 0.2f), -0.03f), from + V(side * 0.12f, R(0.26f, 0.5f), -0.05f) }, t => Mathf.Lerp(0.07f, 0.004f, t), 5);
        }
        Keep(GiantTorso, s);

        var head = new Volume()
            .Ball(V(0f, 0.36f, 0f), V(0.32f, 0.36f, 0.36f), 0.05f)
            .Ball(V(0f, 0.445f, 0.29f), V(0.29f, 0.055f, 0.1f), 0.04f)
            .Ball(V(0f, 0.14f, 0.24f), V(0.17f, 0.09f, 0.12f), 0.05f);
        foreach (float side in sides)
            head.Ball(V(side * 0.21f, 0.23f, 0.22f), V(0.1f, 0.07f, 0.1f), 0.05f)
                .CarveBall(V(side * 0.135f, 0.35f, 0.36f), V(0.095f, 0.055f, 0.12f), 0.02f, Quaternion.Euler(0f, 0f, side * 17f))
                .CarveBall(V(side * 0.035f, 0.24f, 0.38f), V(0.024f, 0.045f, 0.08f), 0.01f);
        head.CarveBall(V(0f, 0.02f, 0.24f), V(0.15f, 0.1f, 0.2f), 0.02f).Fold(p => 0.016f * N(p, 11f) + 0.008f * Mathf.Sin(p.y * 60f + 4f * Mathf.Sin(p.x * 14f)));
        s = new Sculpt();
        head.Skin(s, Char.Times(2.4f), 0.026f);
        Sculpt.Lighten(1f, s);
        foreach (float side in sides)
        {
            // Two suns, deep in there.
            Ball(s, White, V(side * 0.135f, 0.345f, 0.305f), 0.042f);
            s.Tube(Char.Times(1.7f), new[] { V(side * 0.2f, 0.6f, 0.05f), V(side * 0.46f, 0.78f, 0f), V(side * 0.66f, 1.08f, 0.05f), V(side * 0.56f, 1.42f, 0.2f), V(side * 0.38f, 1.62f, 0.3f) }, t => Mathf.Lerp(0.115f, 0.008f, Mathf.Pow(t, 0.8f)) * (1f + 0.08f * Mathf.Sin(t * 60f)), 9);
            s.Tube(Char.Times(1.7f), new[] { V(side * 0.27f, 0.42f, 0f), V(side * 0.5f, 0.42f, 0.06f), V(side * 0.6f, 0.6f, 0.2f) }, t => Mathf.Lerp(0.07f, 0.006f, t), 7);
        }
        for (int i = 0; i < 7; i++)
        {
            float low = 0.012f * (i - 3) * (i - 3);
            s.Tube(Char.Times(1.5f), new[] { V(-0.21f + 0.07f * i, 0.66f - low, 0.1f), V(-0.27f + 0.09f * i, 0.86f + 0.07f * (i % 2) - low, 0.08f) }, t => Mathf.Lerp(0.034f, 0.003f, t), 5);
        }
        Fangs(s, 12, 0.155f, 0.1f, 0.17f, -0.05f, -0.03f);
        // His throat is a furnace.
        Ball(s, Hot, V(0f, 0.05f, 0.08f), 0.13f);
        Keep(GiantHead, s);

        var jaw = new Volume().Limb(V(-0.11f, -0.13f, 0.25f), V(0.11f, -0.13f, 0.25f), 0.06f, 0.06f, 0.05f).Limb(V(0f, -0.16f, 0.27f), V(0f, -0.3f, 0.28f), 0.05f, 0.012f, 0.03f);
        foreach (float side in sides) jaw.Limb(V(side * 0.17f, 0f, 0f), V(side * 0.11f, -0.12f, 0.24f), 0.06f, 0.055f, 0.04f);
        s = new Sculpt();
        jaw.Skin(s, Char.Times(2.4f), 0.024f);
        Sculpt.Lighten(1f, s);
        Fangs(s, 10, 0.135f, -0.09f, 0.13f, 0.055f, 0.03f);
        Keep(GiantJaw, s);

        // What runs off him in the end, from his shoulders down into the sea.
        s = new Sculpt();
        for (int i = 0; i < 46; i++)
        {
            float x = R(-1.35f, 1.35f), length = R(0.7f, 1.7f);
            Vector3 from = V(x, 0.02f, 0.36f + 0.16f * Mathf.Cos(x * 1.3f) + R(-0.06f, 0.1f));
            s.Tube(i % 3 == 0 ? Hot.Times(0.7f) : Char.Times(2f), new[] { from, from + V(R(-0.02f, 0.02f), -length * 0.4f, 0.03f), from + V(R(-0.03f, 0.03f), -length * 0.8f, 0.03f), from + V(0f, -length, 0.03f) }, t => Mathf.Lerp(0.05f, 0.012f, t) * (t > 0.85f ? 2f : 1f), 5);
        }
        Keep(GiantStrands, s);

        // His hand, in metres: it comes up out of the sea next to you.
        var hand = new Volume().Ball(V(0f, 9f, 0f), V(4.6f, 5.4f, 1.9f), 0.8f).Limb(V(0f, -12f, -1f), V(0f, 6f, 0f), 3.4f, 2.8f, 1f);
        for (int f = 0; f < 5; f++)
        {
            bool isThumb = f == 4;
            float x = isThumb ? 4.4f : -3.4f + 2.2f * f, tall = isThumb ? 9f : 13.6f - 0.7f * Mathf.Abs(f - 1.4f), spread = (f - 1.5f) * 0.9f;
            Vector3 middle = isThumb ? V(7.8f, 12.4f, 2f) : V(x + spread * 0.7f, tall + 5f, 0.7f), tip = isThumb ? V(9f, 16f, 4.2f) : V(x + spread, tall + 9f, 4f);
            hand.Limb(V(x, tall, 0.2f), middle, 1.25f, 1f, 0.6f).Limb(middle, tip, 1.05f, 0.6f, 0.3f).Ball(middle, Vector3.one * 1.25f, 0.4f).Limb(tip, tip + (tip - middle).normalized * 2.6f, 0.55f, 0.08f, 0.2f);
        }
        hand.Fold(p => 0.5f * N(p, 0.5f) + 0.1f * Mathf.Sin(p.y * 3f));
        s = new Sculpt();
        hand.Skin(s, Char.Times(2.3f), 0.75f);
        Sculpt.Lighten(1f, s);
        Keep(GiantHand, s);
    }

    static void Fangs(Sculpt s, int count, float wide, float high, float ahead, float tall, float taller)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Mathf.Lerp(-1.15f, 1.15f, i / (count - 1f));
            Vector3 root = V(wide * Mathf.Sin(a), high, ahead + 0.15f * Mathf.Cos(a));
            s.Tube(Tooth, new[] { root, root + V(0f, tall + taller * (i % 2), 0.005f) }, t => Mathf.Lerp(0.016f, 0.002f, t), 5);
        }
    }

    // ---- Those who look at you, from close by

    static void MakeDemon()
    {
        var body = new Volume()
            .Ball(V(0f, 1.42f, 0f), V(0.19f, 0.16f, 0.14f), 0.06f)
            .Limb(V(0f, 1.45f, 0f), V(0f, 1.8f, -0.05f), 0.1f, 0.13f, 0.07f)
            .Ball(V(0f, 2f, 0.02f), V(0.29f, 0.3f, 0.21f), 0.08f)
            .Limb(V(-0.3f, 2.2f, 0f), V(0.3f, 2.2f, 0f), 0.09f, 0.09f, 0.06f)
            .Limb(V(0f, 2.2f, 0.02f), DemonNeck + V(0f, 0.04f, 0f), 0.09f, 0.07f, 0.06f);
        foreach (float side in sides)
        {
            body.Limb(V(side * 0.11f, 1.38f, 0f), V(side * 0.2f, 0.86f, 0.2f), 0.12f, 0.07f, 0.05f).Limb(V(side * 0.2f, 0.86f, 0.2f), V(side * 0.19f, 0.4f, -0.13f), 0.07f, 0.045f, 0.03f).Limb(V(side * 0.19f, 0.4f, -0.13f), V(side * 0.2f, 0.06f, 0.02f), 0.045f, 0.055f, 0.03f).Limb(V(side * 0.2f, 0.05f, 0.02f), V(side * 0.24f, 0.03f, 0.22f), 0.05f, 0.03f, 0.03f);
            // Arms down to the ground.
            body.Limb(V(side * 0.36f, 2.18f, 0f), V(side * 0.5f, 1.45f, -0.08f), 0.075f, 0.05f, 0.05f).Limb(V(side * 0.5f, 1.45f, -0.08f), V(side * 0.46f, 0.72f, 0.16f), 0.052f, 0.034f, 0.03f).Ball(V(side * 0.46f, 0.64f, 0.18f), V(0.045f, 0.08f, 0.06f), 0.03f);
            for (int f = 0; f < 4; f++)
            {
                Vector3 knuckle = V(side * (0.48f - 0.02f * f), 0.36f, 0.12f + 0.06f * f);
                body.Limb(V(side * 0.46f, 0.58f, 0.13f + 0.035f * f), knuckle, 0.017f, 0.013f, 0.01f).Limb(knuckle, V(side * 0.44f, 0.12f, 0.16f + 0.07f * f), 0.013f, 0.004f, 0.008f);
            }
        }
        // A back like a saw.
        for (int k = 0; k < 8; k++) body.Limb(V(0f, 1.5f + 0.1f * k, -0.12f - 0.05f * Mathf.Sin(k * 0.5f)), V(0f, 1.54f + 0.1f * k, -0.24f - 0.07f * Mathf.Sin(k * 0.5f)), 0.03f, 0.006f, 0.015f);
        foreach (float side in sides) for (int k = 0; k < 6; k++) body.CarveLimb(V(side * 0.05f, 2.12f - 0.07f * k, 0.25f), V(side * 0.27f, 2.04f - 0.07f * k, 0.1f), 0.011f, 0.009f, 0.012f);
        body.Fold(p => 0.012f * N(p, 14f));
        var s = new Sculpt();
        body.Skin(s, Raw.Times(0.9f), 0.03f);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.05f, 0.02f, 0.016f), Mathf.Clamp01(1.25f * Flesh.Step(1.1f, 0.2f, at.y) + 0.9f * (Flesh.Noise(at, 3f) - 0.35f))));
        Sculpt.Lighten(1f, s);
        Keep(DemonBody, s);

        // Long as that of a horse, and nothing but skull. The eyes lie so deep that only their light comes out.
        var head = new Volume().Ball(V(0f, 0.2f, 0f), V(0.12f, 0.13f, 0.15f), 0.03f).Limb(V(0f, 0.17f, 0.08f), V(0f, 0.09f, 0.36f), 0.095f, 0.05f, 0.04f).Ball(V(0f, 0.25f, 0.09f), V(0.13f, 0.03f, 0.06f), 0.025f);
        foreach (float side in sides)
            head.Ball(V(side * 0.09f, 0.14f, 0.08f), V(0.04f, 0.03f, 0.08f), 0.02f).CarveBall(V(side * 0.075f, 0.205f, 0.135f), V(0.037f, 0.028f, 0.05f), 0.01f).CarveBall(V(side * 0.02f, 0.12f, 0.41f), V(0.012f, 0.02f, 0.03f), 0.006f);
        head.CarveBall(V(0f, 0.045f, 0.2f), V(0.055f, 0.035f, 0.2f), 0.012f).Fold(p => 0.006f * N(p, 32f));
        s = new Sculpt();
        head.Skin(s, Bone.Times(0.62f), 0.011f);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.13f, 0.012f, 0.008f), Mathf.Clamp01(1.6f * (Flesh.Noise(at, 9f) - 0.35f) + Flesh.Step(0.09f, 0.03f, at.y))));
        Sculpt.Lighten(1.6f, s);
        foreach (float side in sides)
        {
            Ball(s, Paint.Of("#ff9a2a", 0f, 0f, 7f), V(side * 0.072f, 0.205f, 0.118f), 0.011f, 7);
            s.Tube(Char.Times(1.5f), new[] { V(side * 0.09f, 0.28f, 0.02f), V(side * 0.24f, 0.36f, -0.04f), V(side * 0.34f, 0.54f, -0.02f), V(side * 0.27f, 0.74f, 0.1f) }, t => Mathf.Lerp(0.042f, 0.003f, t) * (1f + 0.1f * Mathf.Sin(t * 70f)), 8);
            for (int i = 0; i < 8; i++)
            {
                Vector3 root = V(side * Mathf.Lerp(0.062f, 0.024f, i / 7f), 0.075f - 0.004f * i, 0.13f + 0.036f * i);
                s.Tube(Tooth, new[] { root + Vector3.up * 0.015f, root, root + V(0f, -0.028f - (i > 5 ? 0.035f : 0.01f * (i % 2)), 0.004f) }, t => Mathf.Lerp(0.009f, 0.001f, t), 5);
            }
        }
        Keep(DemonHead, s);

        var jaw = new Volume().Limb(V(-0.03f, -0.05f, 0.29f), V(0.03f, -0.05f, 0.29f), 0.024f, 0.024f, 0.02f).Ball(V(0f, -0.045f, 0.15f), V(0.05f, 0.015f, 0.13f), 0.02f);
        foreach (float side in sides) jaw.Limb(V(side * 0.085f, 0f, 0f), V(side * 0.025f, -0.05f, 0.3f), 0.026f, 0.02f, 0.02f);
        s = new Sculpt();
        jaw.Skin(s, Bone.Times(0.55f), 0.011f);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.15f, 0.012f, 0.008f), Mathf.Clamp01(1.7f * (Flesh.Noise(at, 9f) - 0.3f))));
        Sculpt.Lighten(1.6f, s);
        foreach (float side in sides) for (int i = 0; i < 8; i++)
            {
                Vector3 root = V(side * Mathf.Lerp(0.062f, 0.02f, i / 7f), -0.022f - 0.003f * i, 0.09f + 0.032f * i);
                s.Tube(Tooth, new[] { root + Vector3.down * 0.012f, root, root + V(0f, 0.026f + (i > 5 ? 0.03f : 0.009f * (i % 2)), 0.003f) }, t => Mathf.Lerp(0.009f, 0.001f, t), 5);
            }
        s.Tube(Raw, new[] { V(0f, -0.03f, 0.05f), V(0f, -0.018f, 0.16f), V(0f, -0.03f, 0.27f) }, t => 0.03f * (1f - 0.5f * t), 7);
        Keep(DemonJaw, s);
    }
}
