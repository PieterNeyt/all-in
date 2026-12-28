using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;
using static UpsideRoom;

// The table, the curtain and the loose things of the upside room, and the guest. All but the curtain and the print are made upright, as they stand up there.
public static class UpsideThings
{
    public const string CurtainName = "Upside curtain", CandlesName = "Upside candelabrum", FireName = "Upside fire", PrintName = "Upside print", GuestName = "Upside guest", PosePart = "Pose ";
    public const int Poses = 4;

    const float HalfLong = 1.6f, HalfDeep = 0.6f;

    static readonly Paint Linen = Paint.Of("#756c57", 0.06f).With(Pattern.Cloth, "#4f4735", 1f), Silver = Paint.Of("#7d7f7b", 0.6f, 0.6f), China = Paint.Of("#7f7969", 0.6f), Oak = Paint.Of("#3d291b", 0.35f).With(Pattern.Wood, "#1b100a", 1.4f), Red = Paint.Of("#40141a", 0.05f).With(Pattern.Cloth, "#1f090c", 1f), Gold = Paint.Of("#7d6230", 0.45f, 0.5f);
    static readonly Paint Wax = Paint.Of("#b9aa84", 0.3f), Flame = Paint.Of("#ffb050", 0f, 0f, 6f), Ember = Paint.Of("#ff6a24", 0f, 0f, 3f), Char = Paint.Of("#1a1613", 0.05f), Fruit = Paint.Of("#241a14", 0.35f), Meat = Paint.Of("#3a1a14", 0.4f).With(Pattern.Meat, "#160706", 1f), Print = Paint.Of("#1b0506", 0.8f);
    static readonly Paint Crepe = Paint.Of("#17181a", 0.08f).With(Pattern.Cloth, "#08090a", 1f), Skin = Paint.Of("#6f6d60", 0.25f).With(Pattern.Skin, "#47463d", 1f), Hair = Paint.Of("#0b0908", 0.35f), Eye = Paint.Of("#b8b49c", 0.9f), Tooth = Paint.Of("#7d7358", 0.5f);
    static readonly Color Dark = Paint.Of("#070505").Color, Wine = Paint.Of("#22070a").Color, Grey = Paint.Of("#2c2a22").Color;

    public static GameObject[] All()
    {
        Seed(1702);
        return new[] { Curtain(), Candles(), Fire(), Foot(), Guest() };
    }

    // ---- The table, on their floor

    static Color Grimy(Vector3 at, Vector3 way, Color color)
    {
        color = Color.Lerp(color, Grey, 0.7f * Mathf.SmoothStep(0f, 1f, (Field(at, 0.5f, 343) - 0.42f) / 0.3f));
        return color * Mathf.Lerp(0.75f, 1.08f, Field(at, 0.2f, 344));
    }

    // Under a cloth that was white, with folds on all sides.
    public static Sculpt Table()
    {
        var s = new Sculpt();
        Faced(s, Linen, new WallFace(V(0f, TableHigh, TableZ), Vector3.right, Vector3.forward, Vector3.up), -HalfLong, HalfLong, -HalfDeep, HalfDeep, 0.07f);
        const float round = 4f * (HalfLong + HalfDeep);
        (Vector3 at, Vector3 away) Rim(float a)
        {
            a = Mathf.Repeat(a, round);
            float wide = 2f * HalfLong, deep = 2f * HalfDeep;
            if (a < wide) return (V(-HalfLong + a, TableHigh, TableZ - HalfDeep), Vector3.back);
            if ((a -= wide) < deep) return (V(HalfLong, TableHigh, TableZ - HalfDeep + a), Vector3.right);
            if ((a -= deep) < wide) return (V(HalfLong - a, TableHigh, TableZ + HalfDeep), Vector3.forward);
            return (V(-HalfLong, TableHigh, TableZ + HalfDeep - (a - wide)), Vector3.left);
        }
        float Fold(float a) => 0.5f + 0.5f * Mathf.Sin(a * 17f + 1.5f * Mathf.Sin(a * 3f));
        foreach (float inside in new[] { 0f, 1f })
        {
            float start = 0f;
            foreach (float length in new[] { 2f * HalfLong, 2f * HalfDeep, 2f * HalfLong, 2f * HalfDeep })
            {
                float from = start;
                HallFurniture.Soft(s, inside > 0f ? Linen.Times(0.4f) : Linen, inside > 0f ? 2 : 4, Mathf.RoundToInt(length / 0.055f), (r, c) =>
                {
                    float a = Mathf.Lerp(from + 0.001f, from + length - 0.001f, inside > 0f ? c : 1f - c), drop = 0.27f + 0.02f * Mathf.Sin(a * 2.3f) + 0.14f * Mathf.Exp(-Mathf.Pow((a - 6.6f) / 0.25f, 2f));
                    (Vector3 at, Vector3 away) = Rim(a);
                    return at + away * (0.02f * Mathf.Clamp01(r * 3f) + 0.055f * r * Fold(a) - 0.006f * inside) + Vector3.down * (drop * r);
                }, (r, c) => inside > 0f ? 1f : Mathf.Lerp(1f, 0.5f + 0.6f * Fold(Mathf.Lerp(from, from + length, 1f - c)), r));
                start += length;
            }
        }
        s.Stain(0, Grimy);
        // What was spilled, and at one place not from a glass.
        WallFace top = new WallFace(V(0f, TableHigh, 0f), Vector3.right, Vector3.forward, Vector3.up);
        Paint wet = Paint.Of("#1c0607", 0.5f), dry = Linen.Stained("#22100a", 0.75f);
        Tide(s, wet, wet.Times(0.6f), top, 1.02f, TableZ + 0.36f, 0.0015f, 0.27f, 1f);
        foreach ((float x, float z, float size) in new[] { (1.27f, -0.02f, 0.05f), (0.72f, 0.21f, 0.035f), (0.64f, 0.12f, 0.02f) }) Tide(s, wet, wet, top, x, TableZ + z, 0.0015f, size, 1f);
        Tide(s, wet, dry, top, 0.44f, TableZ - 0.24f, 0.0015f, 0.2f, 0.45f);
        foreach ((float x, float z, float size) in new[] { (0.3f, 0.1f, 0.3f), (-1.2f, 0.2f, 0.19f), (0.62f, -0.28f, 0.16f), (-0.25f, 0.36f, 0.12f) }) Tide(s, dry, Linen, top, x, TableZ + z, 0.0012f, size, 0.3f);
        foreach (float x in Sides)
            foreach (float z in Sides) HallFurniture.Round(s, Oak, V(x * 1.42f, 0f, TableZ + z * 0.44f), Vector3.up, H(0.03f, 0f), H(0.05f, 0.03f), H(0.03f, 0.08f), H(0.055f, 0.2f), H(0.06f, 0.35f), H(0.035f, 0.46f), H(0.05f, 0.5f), H(0.05f, 0.62f));
        return s;
    }

    public static Sculpt Dishes()
    {
        var s = new Sculpt();
        foreach (float z in Sides)
            // One end is bare: that is for the tasks.
            for (int i = 1; i < 3; i++)
            {
                Vector3 at = V((i - 1f) * 1.05f, TableHigh, TableZ + z * 0.4f);
                Quaternion turn = Quaternion.Euler(0f, z < 0f ? 0f : 180f, 0f);
                Vector3 On(float x, float y, float deep) => at + turn * V(x, y, deep);
                int own = s.Count;
                s.Lathe(China, at, Vector3.up, 40, H(0.07f, 0f), H(0.08f, 0.006f), H(0.13f, 0.016f), H(0.135f, 0.019f), H(0.128f, 0.02f), H(0.095f, 0.011f), H(0.085f, 0.007f), H(0f, 0.006f));
                s.Stain(own, (p, n, c) => Color.Lerp(c, Fruit.Color, Mathf.Clamp01(1.2f - (p - at).magnitude / 0.08f + 0.8f * (Field(p, 0.05f, 345) - 0.5f))));
                // What was served, and left.
                if (i != 1 || z > 0f) for (int k = 0; k < 3; k++) s.Lathe(k == 0 ? Meat : Fruit, On(R(-0.04f, 0.04f), 0.006f, R(-0.03f, 0.04f)), Vector3.up, 12, H(R(0.018f, 0.034f), 0f), H(0.02f, 0.014f), H(0f, R(0.018f, 0.026f)));
                Fork(s, On(-0.18f, 0f, 0f), turn);
                Knife(s, On(0.17f, 0f, 0f), turn * Quaternion.Euler(0f, R(-8f, 8f), 0f));
                Goblet(s, On(0.2f, 0f, 0.17f), i == 1 && z < 0f);
            }
        // A bird on a dish, picked to the bone, and fruit that has gone black.
        Vector3 middle = V(0.02f, TableHigh, TableZ);
        s.Lathe(Silver, middle, Vector3.up, 48, H(0.16f, 0f), H(0.18f, 0.008f), H(0.25f, 0.022f), H(0.255f, 0.026f), H(0.245f, 0.025f), H(0.18f, 0.013f), H(0f, 0.01f));
        new Volume().Ball(V(0f, 0.07f, 0f), V(0.1f, 0.055f, 0.075f)).CarveBall(V(0.03f, 0.115f, 0.02f), V(0.075f, 0.05f, 0.05f)).Limb(V(-0.05f, 0.06f, 0.06f), V(-0.11f, 0.1f, 0.09f), 0.03f, 0.014f).Limb(V(-0.05f, 0.06f, -0.06f), V(-0.12f, 0.085f, -0.08f), 0.03f, 0.014f).Skin(s, Meat, 0.018f, middle);
        for (int i = 0; i < 5; i++) s.Tube(China.Times(0.7f), 0.0045f, 5, middle + V(-0.03f + i * 0.024f, 0.06f, -0.065f), middle + V(-0.028f + i * 0.026f, 0.13f, -0.035f), middle + V(-0.026f + i * 0.027f, 0.125f, 0.02f));
        foreach ((float x, float z, float size) in new[] { (0.19f, 0.06f, 0.034f), (0.17f, -0.08f, 0.03f), (-0.17f, 0.11f, 0.028f), (0.42f, 0.1f, 0.036f), (0.36f, 0.16f, 0.03f) }) s.Lathe(Fruit.Times(R(0.7f, 1.4f)), V(x, TableHigh + (x < 0.3f ? 0.015f : 0f), TableZ + z), Vector3.up, 16, H(0.01f, 0f), H(size, size * 0.6f), H(size * 0.95f, size * 1.2f), H(size * 0.3f, size * 1.75f), H(0f, size * 1.6f));
        return s;
    }

    static void Fork(Sculpt s, Vector3 at, Quaternion turn)
    {
        s.Tube(Silver, new[] { at + turn * V(0f, 0.004f, -0.09f), at + turn * V(0f, 0.005f, 0f), at + turn * V(0f, 0.012f, 0.04f) }, t => Mathf.Lerp(0.007f, 0.004f, t), 5);
        for (int i = -1; i <= 1; i++) s.Tube(Silver, 0.0022f, 4, at + turn * V(0f, 0.012f, 0.038f), at + turn * V(i * 0.008f, 0.008f, 0.055f), at + turn * V(i * 0.008f, 0.012f, 0.095f));
    }

    static void Knife(Sculpt s, Vector3 at, Quaternion turn)
    {
        s.Tube(Silver.Times(0.7f), 0.0075f, 6, at + turn * V(0f, 0.007f, -0.09f), at + turn * V(0f, 0.007f, -0.005f));
        Flat(s, Silver, Vector3.up, at + turn * V(-0.008f, 0.006f, 0f), at + turn * V(0.007f, 0.006f, 0f), at + turn * V(0.008f, 0.006f, 0.09f), at + turn * V(-0.004f, 0.006f, 0.12f));
    }

    static void Goblet(Sculpt s, Vector3 at, bool hasFallen)
    {
        Vector3 up = hasFallen ? V(0.75f, 0.06f, -0.65f).normalized : Vector3.up;
        s.Lathe(Silver, at + (hasFallen ? Vector3.up * 0.036f : Vector3.zero), up, 26, H(0.036f, 0f), H(0.034f, 0.004f), H(0.008f, 0.012f), H(0.007f, 0.05f), H(0.013f, 0.058f), H(0.007f, 0.066f), H(0.03f, 0.082f), H(0.038f, 0.11f), H(0.034f, 0.15f), H(0.031f, 0.15f), H(0.034f, 0.11f), H(0f, 0.09f));
    }

    // ---- The guest. The origin is on their floor below the seat, and it looks along +z at the table, which begins at 0.36 and is 0.78 high

    class Sitter
    {
        public Vector3 Hips = V(0f, 0.55f, -0.04f), Chest = V(0f, 0.93f, -0.02f), Neck = V(0f, 1.09f, 0f);
        public Vector3[] Shoulders = { V(-0.17f, 1.03f, -0.01f), V(0.17f, 1.03f, -0.01f) }, Elbows, Wrists, Knees = { V(-0.1f, 0.53f, 0.4f), V(0.1f, 0.53f, 0.4f) }, Ankles = { V(-0.09f, 0.1f, 0.38f), V(0.1f, 0.1f, 0.42f) };
        public Quaternion[] Hands;
        public Quaternion Head;
        public float MouthOpen;
        // Hair does not go through what is below it.
        public float Lies = 0.12f;
    }

    static readonly Sitter[] Sitting =
    {
        // Bent over the plate, both hands beside it. Nothing but hair.
        new Sitter { Chest = V(0f, 0.92f, 0.1f), Neck = V(0f, 1.05f, 0.24f), Shoulders = new[] { V(-0.17f, 1.01f, 0.13f), V(0.17f, 1f, 0.15f) }, Elbows = new[] { V(-0.32f, 0.84f, 0.27f), V(0.32f, 0.84f, 0.28f) }, Wrists = new[] { V(-0.2f, 0.82f, 0.46f), V(0.21f, 0.82f, 0.47f) }, Hands = new[] { Quaternion.Euler(-82f, 12f, 0f), Quaternion.Euler(-82f, -14f, 0f) }, Head = Quaternion.Euler(62f, 8f, 6f), Lies = 0.8f },
        // Upright, hands in the lap, and the head just a little too far on one side: it listens.
        new Sitter { Elbows = new[] { V(-0.24f, 0.78f, 0f), V(0.24f, 0.78f, 0f) }, Wrists = new[] { V(-0.09f, 0.66f, 0.2f), V(0.1f, 0.67f, 0.22f) }, Hands = new[] { Quaternion.Euler(-70f, 30f, 0f), Quaternion.Euler(-70f, -30f, 0f) }, Head = Quaternion.Euler(4f, -24f, 38f) },
        // The head hangs over the back of the chair and looks straight at whoever walks below, or above.
        new Sitter { Chest = V(0f, 0.92f, -0.07f), Neck = V(0f, 1.08f, -0.13f), Shoulders = new[] { V(-0.17f, 1.02f, -0.1f), V(0.17f, 1.02f, -0.1f) }, Elbows = new[] { V(-0.27f, 0.76f, -0.12f), V(0.27f, 0.76f, -0.12f) }, Wrists = new[] { V(-0.29f, 0.5f, -0.06f), V(0.29f, 0.5f, -0.06f) }, Hands = new[] { Quaternion.Euler(6f, 90f, 0f), Quaternion.Euler(6f, -90f, 0f) }, Head = Quaternion.Euler(-94f, 0f, 6f), MouthOpen = 0.6f },
        // On the table, on its knees among the plates, and one arm comes for you.
        new Sitter
        {
            Hips = V(0f, 1.08f, 0.5f), Chest = V(0.02f, 1.2f, 0.85f), Neck = V(0.02f, 1.29f, 1f), Shoulders = new[] { V(-0.16f, 1.19f, 0.92f), V(0.18f, 1.25f, 0.9f) }, Elbows = new[] { V(-0.27f, 1.02f, 1.02f), V(0.28f, 1.52f, 0.96f) }, Wrists = new[] { V(-0.24f, 0.86f, 1.18f), V(0.2f, 1.79f, 1f) },
            Knees = new[] { V(-0.15f, 0.87f, 0.68f), V(0.15f, 0.87f, 0.64f) }, Ankles = new[] { V(-0.13f, 0.85f, 0.3f), V(0.14f, 0.85f, 0.26f) }, Hands = new[] { Quaternion.Euler(-80f, 0f, 0f), Quaternion.Euler(172f, 0f, 0f) }, Head = Quaternion.Euler(-82f, 0f, -14f), MouthOpen = 1f, Lies = 0.8f,
        },
    };

    // Every pose is a whole body of its own: UpsideGuest shows one of them.
    static GameObject Guest()
    {
        var model = new Model(GuestName);
        for (int i = 0; i < Poses; i++)
        {
            Transform pose = model.Joint(PosePart + i, null, Vector3.zero);
            model.Part("Dress", pose, Vector3.zero, Dress(Sitting[i]));
            model.Part("Arms", pose, Vector3.zero, Arms(Sitting[i]));
            model.Part("Head", pose, Sitting[i].Neck, Head(Sitting[i].MouthOpen), Sitting[i].Head);
            model.Part("Hair", pose, Vector3.zero, Locks(Sitting[i]));
        }
        return model.Save();
    }

    static Sculpt Dress(Sitter who)
    {
        var s = new Sculpt();
        Vector3 waist = Vector3.Lerp(who.Hips, who.Chest, 0.42f);
        Volume cloth = new Volume().Limb(who.Hips, waist, 0.135f, 0.088f, 0.04f).Limb(waist, who.Chest, 0.088f, 0.115f, 0.04f).Limb(who.Shoulders[0], who.Shoulders[1], 0.062f, 0.062f, 0.06f).Limb(who.Chest, who.Neck, 0.08f, 0.047f, 0.05f);
        for (int i = 0; i < 2; i++)
            cloth.Limb(who.Shoulders[i], who.Elbows[i], 0.068f, 0.045f, 0.03f).Limb(who.Elbows[i], Vector3.Lerp(who.Elbows[i], who.Wrists[i], 0.7f), 0.045f, 0.05f, 0.02f)
                .Limb(who.Hips, who.Knees[i], 0.13f, 0.1f, 0.09f).Limb(who.Knees[i], who.Ankles[i], 0.1f, 0.13f, 0.1f);
        // Folds that hang down.
        cloth.Fold(p => 0.011f * Mathf.Sin(p.x * 62f + 9f * Mathf.Sin(p.y * 5f + p.z * 4f)) * Mathf.Clamp01((who.Chest.y - p.y) * 3f)).Skin(s, Crepe, 0.03f);
        // Damp from below, and pale with dust on the shoulders.
        s.Stain(0, (at, way, color) => Color.Lerp(color, Grey, 0.75f * Mathf.Clamp01(way.y) * Field(at, 0.13f, 346)) * Mathf.Lerp(0.6f, 1.3f, Field(at, 0.17f, 347)));
        return s;
    }

    static Sculpt Arms(Sitter who)
    {
        var s = new Sculpt();
        for (int i = 0; i < 2; i++)
        {
            s.Tube(Skin, new[] { Vector3.Lerp(who.Elbows[i], who.Wrists[i], 0.6f), Vector3.Lerp(who.Elbows[i], who.Wrists[i], 0.85f), who.Wrists[i] }, t => Mathf.Lerp(0.03f, 0.021f, t), 9);
            Vector3 At(float x, float y, float z) => who.Wrists[i] + who.Hands[i] * V(x, y, z);
            new Volume().Ball(V(0f, -0.055f, 0f), V(0.036f, 0.05f, 0.014f)).Limb(Vector3.zero, V(0f, -0.04f, 0f), 0.02f, 0.02f).Skin(s, Skin, 0.012f, who.Wrists[i], who.Hands[i]);
            // Longer than fingers are, with their knuckles, and black at the tips.
            int first = s.Count;
            for (int k = 0; k < 4; k++)
            {
                float x = -0.028f + k * 0.0187f, far = k == 0 || k == 3 ? 0.1f : 0.125f;
                s.Tube(Skin, new[] { At(x, -0.085f, 0f), At(x * 1.2f, -0.09f - far * 0.42f, 0.006f), At(x * 1.25f, -0.09f - far * 0.5f, 0.008f), At(x * 1.2f, -0.09f - far * 0.8f, 0.022f), At(x * 1.15f, -0.09f - far, 0.04f) }, t => 0.0085f - 0.004f * t + 0.0017f * Mathf.Cos(t * 4f * Mathf.PI), 8);
            }
            s.Tube(Skin, new[] { At(i == 0 ? 0.028f : -0.028f, -0.03f, 0f), At(i == 0 ? 0.056f : -0.056f, -0.07f, 0.016f), At(i == 0 ? 0.06f : -0.06f, -0.115f, 0.03f) }, t => Mathf.Lerp(0.012f, 0.006f, t), 6);
            Vector3 palm = At(0f, -0.05f, 0f);
            s.Stain(first, (at, way, color) => Color.Lerp(color, Dark, 0.85f * Mathf.SmoothStep(0f, 1f, ((at - palm).magnitude - 0.08f) / 0.08f)));
        }
        s.Stain(0, (at, way, color) => color * Mathf.Lerp(0.6f, 1.05f, Field(at, 0.07f, 348)));
        return s;
    }

    // Around the top of the neck. A face that has forgotten what it is for: eyes far back, and a mouth that opens too far.
    static Sculpt Head(float open)
    {
        var s = new Sculpt();
        float jaw = 0.05f * open;
        Vector3 mouth = V(0f, 0.052f - jaw * 0.45f, 0.092f);
        Volume face = new Volume().Limb(V(0f, -0.03f, -0.01f), V(0f, 0.05f, 0f), 0.043f, 0.046f).Ball(V(0f, 0.15f, -0.01f), V(0.077f, 0.092f, 0.095f), 0.03f).Ball(V(0f, 0.06f - jaw * 0.6f, 0.035f), V(0.05f, 0.05f + jaw * 0.5f, 0.052f), 0.03f)
            .Limb(V(0f, 0.135f, 0.08f), V(0f, 0.1f, 0.101f), 0.009f, 0.011f, 0.012f);
        foreach (float side in Sides) face.Limb(V(side * 0.012f, 0.155f, 0.08f), V(side * 0.055f, 0.15f, 0.06f), 0.01f, 0.009f, 0.014f).Ball(V(side * 0.047f, 0.1f, 0.058f), V(0.018f, 0.012f, 0.018f), 0.02f);
        foreach (float side in Sides) face.CarveBall(V(side * 0.032f, 0.133f, 0.088f), V(0.0205f, 0.0175f, 0.026f), 0.008f).CarveBall(V(side * 0.056f, 0.072f, 0.062f), V(0.016f, 0.024f, 0.016f), 0.02f);
        face.CarveBall(mouth, V(0.024f, 0.006f + jaw * 0.75f, 0.034f), 0.005f).Skin(s, Skin, 0.0105f);
        s.Stain(0, (at, way, color) =>
        {
            float eyes = Mathf.Min((at - V(0.032f, 0.132f, 0.076f)).magnitude, (at - V(-0.032f, 0.132f, 0.076f)).magnitude);
            Vector3 lip = at - mouth;
            float lips = V(lip.x, lip.y / (1f + 1.5f * open), lip.z * 0.8f).magnitude, dark = Mathf.Max(1f - Mathf.SmoothStep(0f, 1f, (eyes - 0.016f) / 0.024f), 1f - Mathf.SmoothStep(0f, 1f, (lips - 0.02f) / 0.018f));
            // What runs from both.
            float run = at.z > 0.03f && at.y < 0.125f && at.y > 0.02f ? Mathf.Exp(-Mathf.Pow((Mathf.Abs(at.x) - 0.033f) / 0.005f, 2f)) * Field(V(at.x * 9f, at.y, 0f), 0.05f, 349) : 0f;
            return Color.Lerp(color, Dark, Mathf.Clamp01(0.96f * dark + 0.8f * run)) * Mathf.Lerp(0.7f, 1.1f, Field(at, 0.05f, 350));
        });
        foreach (float side in Sides)
        {
            Vector3 eye = V(side * 0.032f, 0.132f, 0.066f), look = V(-side * 0.08f, 0f, 1f).normalized;
            s.Lathe(Eye, eye, look, 16, H(0.0125f, 0f), H(0.0105f, 0.0065f), H(0.003f, 0.0095f));
            s.Lathe(Fruit.Times(0.2f), eye, look, 12, H(0.0032f, 0.0094f), H(0f, 0.0105f));
        }
        if (open > 0f)
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 0.0068f;
                s.Prism(Tooth, V(x, mouth.y + 0.006f + jaw * 0.62f - x * x * 14f, 0.081f), H(0.003f, 0.002f), V(x, mouth.y - 0.006f + jaw * 0.62f - x * x * 14f, 0.083f), H(0.0026f, 0.0016f));
            }
        return s;
    }

    // Long and wet. It hangs down up there, whatever the head does.
    static Sculpt Locks(Sitter who)
    {
        var s = new Sculpt();
        Vector3 skull = V(0f, 0.155f, -0.014f);
        // A close cap, open in front.
        HallFurniture.Soft(s, Hair, 7, 17, (r, c) =>
        {
            float around = c * 2f * Mathf.PI, front = 0.5f + 0.5f * Mathf.Cos(around), down = Mathf.Lerp(0.01f, Mathf.Lerp(2.15f, 1.02f, front * front), r);
            Vector3 way = V(Mathf.Sin(down) * Mathf.Sin(around), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Cos(around));
            return who.Neck + who.Head * (skull + Vector3.Scale(way, V(0.085f, 0.1f, 0.103f)) * (1f + 0.02f * Mathf.Sin(around * 13f)));
        }, (r, c) => 0.8f + 0.5f * Mathf.Abs(Mathf.Sin(c * 40f)));
        for (int i = 0; i < 44; i++)
        {
            Vector3 seed = V(i, 0f, 0f);
            float around = Mathf.Lerp(0.38f, 2f * Mathf.PI - 0.38f, (i + 0.8f * Own(seed, 351)) / 44f), low = Mathf.Lerp(0.5f, 1.5f, Own(seed, 352)), length = Mathf.Lerp(0.3f, 0.52f, Own(seed, 353)), thick = Mathf.Lerp(0.007f, 0.015f, Own(seed, 354));
            Vector3 way = who.Head * V(Mathf.Sin(low) * Mathf.Sin(around), Mathf.Cos(low), Mathf.Sin(low) * Mathf.Cos(around)), root = who.Neck + who.Head * skull + way * 0.093f, aside = V(way.x, 0f, way.z);
            Vector3 On(float t)
            {
                Vector3 p = root + way * (0.02f * Mathf.Sin(Mathf.Min(1f, t * 2f) * Mathf.PI / 2f)) + aside * (0.035f * t) + Vector3.down * (length * Mathf.Pow(t, 1.35f)) + V(Mathf.Sin(t * 7f + i), 0f, Mathf.Cos(t * 6f + i * 2f)) * (0.012f * t);
                return p.y > who.Lies ? p : V(p.x, who.Lies + 0.002f * (i % 4), p.z) + aside * (who.Lies - p.y);
            }
            s.Tube(Hair.Times(Mathf.Lerp(0.6f, 1.7f, Own(seed, 355))), Enumerable.Range(0, 7).Select(k => On(k / 6f)).ToArray(), t => thick * (1f - 0.85f * t * t), 5);
        }
        return s;
    }

    // ---- Loose things

    static GameObject Candles()
    {
        var model = new Model(CandlesName);
        Sculpt s = new Sculpt(), flame = new Sculpt();
        flame.Lathe(Flame, Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.011f, 0.018f), H(0.008f, 0.035f), H(0f, 0.062f));
        var wicks = new List<Vector3>();
        HallFurniture.Round(s, Silver, Vector3.zero, Vector3.up, H(0.1f, 0f), H(0.095f, 0.02f), H(0.05f, 0.035f), H(0.02f, 0.05f), H(0.03f, 0.09f), H(0.018f, 0.14f), H(0.03f, 0.17f), H(0.013f, 0.21f), H(0.02f, 0.3f), H(0f, 0.31f));
        foreach (float side in Sides) s.Tube(Silver, Enumerable.Range(0, 9).Select(i => i / 8f).Select(t => V(side * 0.17f * Mathf.Sin(t * Mathf.PI / 2f), 0.2f - 0.035f * Mathf.Sin(t * Mathf.PI) + 0.1f * t * t, 0f)).ToArray(), t => 0.011f - 0.003f * t, 10);
        foreach ((float x, float high) in new[] { (-0.17f, 0.12f), (0f, 0.2f), (0.17f, 0.17f) })
        {
            const float foot = 0.3f;
            s.Lathe(Silver, V(x, foot - 0.012f, 0f), Vector3.up, 20, H(0.008f, 0f), H(0.036f, 0.014f), H(0.038f, 0.019f), H(0.02f, 0.015f), H(0.02f, 0.03f), H(0f, 0.03f));
            HallFurniture.Candle(s, V(x, foot, 0f), high, 0.015f, 3 + Mathf.RoundToInt(x * 20f));
            wicks.Add(V(x, foot + high + 0.004f, 0f));
        }
        model.Part("Candelabrum", null, Vector3.zero, s);
        HallFurniture.Burn(model, flame, wicks);
        return model.Save();
    }

    static GameObject Fire()
    {
        var model = new Model(FireName);
        var s = new Sculpt();
        foreach ((float x0, float z0, float x1, float z1, float y) in new[] { (-0.4f, 0.06f, 0.38f, 0.02f, 0.1f), (-0.36f, -0.1f, 0.4f, -0.06f, 0.1f), (-0.3f, -0.08f, 0.26f, 0.07f, 0.21f) })
            s.Tube(Char, Enumerable.Range(0, 7).Select(i => i / 6f).Select(t => V(Mathf.Lerp(x0, x1, t), y + 0.012f * Mathf.Sin(t * 9f + x0 * 9f), Mathf.Lerp(z0, z1, t))).ToArray(), t => 0.058f + 0.007f * Mathf.Sin(t * 21f + z0 * 50f), 14);
        s.Stain(0, (at, way, color) => Color.Lerp(color, Ember.Color * 1.5f, Mathf.SmoothStep(0f, 1f, (Field(at, 0.06f, 356) - 0.6f) / 0.15f) * Mathf.Clamp01(1f - way.y)));
        for (int i = 0; i < 16; i++) s.Lathe(i % 3 == 0 ? Char : Ember.Times(R(0.3f, 1f)), V(R(-0.32f, 0.32f), 0.005f, R(-0.12f, 0.1f)), Vector3.up, 5, H(R(0.02f, 0.04f), 0f), H(0.02f, 0.03f), H(0f, 0.035f));
        // Tongues that lean into each other.
        for (int i = 0; i < 11; i++)
        {
            float x = Mathf.Lerp(-0.33f, 0.33f, i / 10f), high = Mathf.Lerp(0.5f, 0.16f, Mathf.Abs(x) / 0.33f) * R(0.6f, 1.15f), wide = R(0.022f, 0.045f), z = R(-0.07f, 0.06f), sway = R(0f, 6f);
            var tongue = new Sculpt();
            tongue.Tube(Flame.Times(R(0.25f, 0.55f)), Enumerable.Range(0, 7).Select(k => k / 6f).Select(t => V(-0.35f * x * t + 0.035f * t * Mathf.Sin(t * 6f + sway), high * t, 0.02f * t * Mathf.Cos(t * 5f + sway))).ToArray(), t => wide * Mathf.Pow(1f - t, 0.8f) * (0.6f + 1.6f * t) + 0.001f, 6);
            // Every tongue licks on its own foot.
            model.Part("Candle", null, V(x, 0.1f, z), tongue);
        }
        model.Part("Logs", null, Vector3.zero, s);
        return model.Save();
    }

    // The wet sole of a bare foot on their floor, seen from below. The toes point along z.
    static GameObject Foot()
    {
        var model = new Model(PrintName);
        var s = new Sculpt();
        Vector3[] sole = { V(-0.022f, 0f, -0.12f), V(0f, 0f, -0.13f), V(0.022f, 0f, -0.12f), V(0.028f, 0f, -0.09f), V(0.024f, 0f, -0.05f), V(0.032f, 0f, 0f), V(0.042f, 0f, 0.05f), V(0.034f, 0f, 0.078f), V(0f, 0f, 0.088f), V(-0.034f, 0f, 0.082f), V(-0.04f, 0f, 0.055f), V(-0.02f, 0f, 0.02f), V(-0.008f, 0f, -0.03f), V(-0.02f, 0f, -0.07f), V(-0.028f, 0f, -0.1f) };
        for (int i = 0; i < sole.Length; i++) Flat(s, Print, Vector3.down, V(0.008f, 0f, -0.01f), sole[i], sole[(i + 1) % sole.Length]);
        for (int i = 0; i < 5; i++)
        {
            Vector3 toe = V(-0.032f + i * 0.0165f, 0f, 0.112f - 0.0035f * i * i * 0.6f);
            float size = i == 0 ? 0.0115f : 0.0075f;
            Flat(s, Print, Vector3.down, Enumerable.Range(0, 7).Select(k => toe + V(Mathf.Cos(k * 0.9f) * size, 0f, Mathf.Sin(k * 0.9f) * size * 1.3f)).ToArray());
        }
        model.Part("Print", null, Vector3.zero, s);
        return model.Save();
    }

    // To hide behind, as large as Hideouts.Curtain, but its rail runs along your feet and the cloth hangs up to their floor.
    static GameObject Curtain()
    {
        const float rail = 0.1f, hem = High - 0.05f, half = 0.6f, deep = 0.76f;
        var model = new Model(CurtainName);
        Sculpt s = new Sculpt(), rod = new Sculpt(), leaf = new Sculpt();
        rod.Tube(Gold, 0.016f, 12, V(-half, rail, 0f), V(-half, rail, deep), V(half, rail, deep), V(half, rail, 0f));
        foreach (float side in Sides) rod.Lathe(Gold, V(side * half, rail, deep), V(side, 0f, 1f), 18, H(0.017f, 0f), H(0.03f, 0.02f), H(0.034f, 0.04f), H(0.015f, 0.06f), H(0f, 0.075f));
        void Drape(Sculpt into, Vector3 from, Vector3 to, float seed)
        {
            const int folds = 4, columns = folds * 7 + 1, rows = 9;
            Vector3 along = to - from, aside = Vector3.Cross(Vector3.up, along).normalized;
            // Pinched at the rail, wide at the hem.
            float Fold(float r, float c) => Mathf.Sin((c + 0.03f * Mathf.Sin(r * 3f + seed)) * folds * 2f * Mathf.PI + seed);
            Vector3 At(float r, float c) => from + along * c + aside * (Mathf.Lerp(0.014f, 0.036f, r) * Fold(r, c) + 0.012f * Mathf.Sin(r * 8f + c * 5f)) + Vector3.up * Mathf.Lerp(rail - 0.03f, hem - 0.05f * Mathf.Abs(Mathf.Sin(c * 17f + seed)), r);
            HallFurniture.Soft(into, Red, rows, columns, At, (r, c) => 0.75f + 0.4f * Fold(r, c));
            HallFurniture.Soft(into, Red.Times(0.6f), rows, columns, (r, c) => At(r, 1f - c), (r, c) => 1f);
            for (int i = 0; i <= folds; i++)
            {
                Vector3 ring = from + along * Mathf.Clamp((i + 0.25f) / folds, 0.02f, 0.98f) + Vector3.up * rail;
                rod.Tube(Gold.Times(0.8f), 0.0035f, 5, Enumerable.Range(0, 9).Select(k => k * Mathf.PI / 4f).Select(a => ring + aside * (Mathf.Cos(a) * 0.024f) + Vector3.up * (Mathf.Sin(a) * 0.024f)).ToArray());
            }
        }
        // Dust on what sticks out, bleached stripes, and wet that climbs from where it hangs.
        Color Old(Vector3 at, Vector3 way, Color color)
        {
            color = Color.Lerp(color, Grey * 1.3f, 0.45f * Mathf.SmoothStep(0f, 1f, (Field(V(at.x * 4f, at.y * 0.4f, at.z * 4f), 0.7f, 357) - 0.5f) / 0.3f));
            color = Color.Lerp(color, Dark, 0.8f * Mathf.SmoothStep(0f, 1f, (0.25f + 1.1f * Field(V(at.x * 3f, 0f, at.z * 3f), 0.4f, 358) - at.y) / 0.5f));
            return Color.Lerp(color, Dark, 0.6f * Mathf.SmoothStep(0f, 1f, (at.y - hem + 0.5f * Field(at, 0.4f, 359)) / 0.4f));
        }
        Drape(s, V(-half, 0f, 0f), V(-half, 0f, deep), 1f);
        Drape(s, V(half, 0f, deep), V(half, 0f, 0f), 2f);
        Drape(s, V(-half, 0f, deep), V(-0.035f, 0f, deep + 0.01f), 3f);
        s.Stain(0, Old);
        model.Part("Rail", null, Vector3.zero, rod);
        model.Part("Curtain", null, Vector3.zero, s);
        rod = new Sculpt();
        Drape(leaf, V(-half + 0.035f, 0f, 0f), Vector3.zero, 4f);
        leaf.Stain(0, Old);
        Transform swings = model.Part("Leaf", null, V(half, 0f, deep), leaf);
        model.Part("Rings", swings, Vector3.zero, rod);
        return model.Save();
    }
}
