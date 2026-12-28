using System;
using System.Linq;
using UnityEngine;

// The knight of the hall with his sword, for a whole row: without his pedestal, dented and rusted, and with a helmet that comes off. All of them share these meshes, and Model makes the lighter ones for further away.
// The origin is between the feet. The helmet has its own origin, on the neck.
public static partial class Shared
{
    public const string SuitName = "Suit of armour", WrongName = "Suit that stands wrong", HelmetName = "Suit helmet";
    public static readonly string[] Arms = { "star", "cross", "moon", "ring" };
    public static string TabardName(int arms) => "Suit tabard " + Arms[arms];
    public static string CrestName(int arms) => "Suit crest " + Arms[arms];
    public static readonly Vector3 SuitNeck = Neck;
    // How fine they are next to a thing that stands alone: there are sixteen.
    const float InRow = 0.45f;

    static readonly Paint[] Cloths = { Paint.Of("#6e1a1c", 0.06f).With(Pattern.Cloth, "#360b0d", 1.2f), Paint.Of("#1f3f7a", 0.06f).With(Pattern.Cloth, "#0f1f40", 1.2f), Paint.Of("#2c5a2a", 0.06f).With(Pattern.Cloth, "#142c13", 1.2f), Paint.Of("#8a6220", 0.06f).With(Pattern.Cloth, "#46310f", 1.2f) };
    static readonly Paint Emblem = Paint.Of("#a88c52", 0.35f, 0.4f).With(Pattern.Metal, "#5a4526", 3f), DeadSkin = Paint.Of("#57503f", 0.3f).With(Pattern.Skin, "#3a332c", 8f), DeadNail = Paint.Of("#2b231c", 0.5f);
    static readonly Color Rusted = new Color(0.05f, 0.022f, 0.012f), Dusted = new Color(0.11f, 0.095f, 0.075f), Grease = new Color(0.012f, 0.01f, 0.009f), OldBlood = new Color(0.05f, 0.007f, 0.005f);

    // Where it was hit, how wide and how deep.
    static readonly (Vector3 at, float wide, float deep)[] Dents = { (V(0.09f, 1.3f, 0.21f), 0.05f, 0.016f), (V(-0.12f, 1.17f, 0.18f), 0.035f, 0.011f), (V(-0.16f, 0.72f, 0.16f), 0.045f, 0.012f), (V(0.18f, 0.66f, 0.12f), 0.035f, 0.01f), (V(0.33f, 1.44f, 0.03f), 0.04f, 0.013f), (V(-0.16f, 0.36f, 0.06f), 0.03f, 0.009f) };

    public static GameObject[] Suits() => new[] { Suit(), WrongSuit(), LooseHelmet() }.Concat(Enumerable.Range(0, Arms.Length).SelectMany(i => new[] { Tabard(i), Crest(i) })).ToArray();

    static Plate Chest => new Plate(V(0f, 1f, 0f), V(0f, 1.51f, -0.012f), Vector3.forward, 0.13f, (0f, 0.166f, 0.134f, 0f), (0.18f, 0.18f, 0.162f, 0.008f), (0.46f, 0.222f, 0.205f, 0.02f), (0.72f, 0.222f, 0.182f, 0.004f), (0.9f, 0.165f, 0.135f, -0.004f), (1f, 0.105f, 0.095f, -0.006f));
    static Plate Skull => new Plate(V(0f, -0.005f, 0.006f), V(0f, 0.47f, -0.01f), Vector3.forward, 0.1f, (0f, 0.137f, 0.148f, 0f), (0.18f, 0.134f, 0.15f, 0f), (0.45f, 0.153f, 0.172f, 0.004f), (0.68f, 0.148f, 0.166f, 0f), (0.86f, 0.104f, 0.118f, -0.004f), (1f, 0.004f, 0.004f, -0.004f));

    static GameObject Suit()
    {
        random = new System.Random(41);
        var model = new Model(SuitName);
        Sculpt body = new Sculpt(), sword = new Sculpt();
        Legs(body);
        Torso(body);
        HoldSword(body, sword);
        Worn(body);
        Worn(sword);
        ForRow(body);
        ForRow(sword);
        model.Part("Body", null, Vector3.zero, body);
        model.Part("Weapon", null, Vector3.zero, sword);
        return model.Save();
    }

    // The same suit, but one arm let go and hangs too long, and what sticks out of that glove is not iron. It leans a little, and it looks at whoever comes in by the doors.
    static GameObject WrongSuit()
    {
        random = new System.Random(43);
        var model = new Model(WrongName);
        Sculpt body = new Sculpt(), sword = new Sculpt();
        Legs(body);
        Torso(body);
        HoldSword(new Sculpt(), sword);
        Vector3 grip = V(-0.004f, 1.05f, 0.279f), wrist = grip + V(0.07f, 0.035f, -0.055f), hangs = V(-0.4f, 0.84f, 0.07f);
        Arm(body, 1f, V(0.36f, 1.12f, 0.03f), wrist);
        Fist(body, grip, Vector3.up, wrist, -1f, 0.017f);
        Arm(body, -1f, V(-0.375f, 1.11f, -0.01f), hangs);
        OpenHand(body, hangs);
        Worn(body);
        body.Shade(0, (at, way, color) => Color.Lerp(color, OldBlood, 0.85f * Mathf.Clamp01(1f - ((at - hangs).magnitude - 0.1f) / 0.12f) * Stonework.Field(at, 0.05f, 834)));
        Worn(sword);
        ForRow(body);
        ForRow(sword);
        Transform joint = model.Part("Body", null, Vector3.zero, body, Turn(2.2f, 0f, 2.6f));
        model.Part("Weapon", null, Vector3.zero, sword);
        Sculpt head = Helmet("Armour sword");
        Worn(head);
        head.WithoutUnseen();
        model.Part("Head", joint, Neck, head, Turn(7f, 48f, -9f));
        return model.Save();
    }

    // They stand with their back to a wall, and nobody looks below the plates.
    static void ForRow(Sculpt s)
    {
        s.WithoutUnseen(Vector3.forward);
        Sculpt.Lighten(InRow, s);
    }

    // Fingers down and a little apart. Iron as far as the last joint.
    static void OpenHand(Sculpt s, Vector3 wrist)
    {
        s.Box(DarkSteel, wrist + V(0.004f, -0.055f, 0.004f), V(0.019f, 0.05f, 0.042f), 0.015f, Turn(-6f, 0f, 4f), 2);
        for (int i = 0; i < 5; i++)
        {
            bool isThumb = i == 4;
            float spread = isThumb ? 0.75f : (i - 1.5f) * 0.16f, thick = isThumb ? 0.014f : 0.0125f, part = isThumb ? 0.036f : 0.043f + 0.004f * (i % 3);
            Vector3 at = wrist + (isThumb ? V(0.012f, -0.035f, 0.045f) : V(0.004f, -0.1f, (i - 1.5f) * 0.024f + 0.004f));
            for (int k = 0; k < 3; k++)
            {
                float curl = (isThumb ? 0.12f : 0.1f + 0.05f * i) * (k + 1f);
                Vector3 to = at + V(Mathf.Sin(curl), -Mathf.Cos(curl), Mathf.Sin(spread)).normalized * (part * (k == 2 ? 1.15f : 1f));
                float wide = thick * (1f - 0.12f * k);
                s.Tube(k == 2 ? DeadSkin : k == 1 ? Steel : DarkSteel, new[] { at, Vector3.Lerp(at, to, 0.5f), to }, t => wide * (k == 2 ? 0.78f - 0.3f * t * t : 1.05f - 0.12f * t), 7);
                if (k < 2) Rivet(s, WornIron, at + V(-wide, 0f, 0f), Vector3.left, 0.005f);
                else Flat(s, DeadNail, Vector3.left, to + V(-wide * 0.6f, 0.016f, -0.004f), to + V(-wide * 0.6f, 0.016f, 0.004f), to + V(-wide * 0.35f, -0.011f, 0.002f), to + V(-wide * 0.35f, -0.011f, -0.002f));
                at = to;
            }
        }
    }

    // Dents, rust from below, grease in what looks down and dust on what looks up.
    static void Worn(Sculpt s)
    {
        s.Reshape(0, s.Count, (at, way) =>
        {
            foreach ((Vector3 middle, float wide, float deep) in Dents)
            {
                Vector3 off = at - middle;
                float much = Mathf.Exp(-off.sqrMagnitude / (wide * wide));
                if (much < 0.02f) continue;
                at -= way * (deep * much);
                way = (way - Vector3.ProjectOnPlane(off, way) * (2f * deep * much / (wide * wide))).normalized;
            }
            return (at, way);
        });
        s.Shade(0, (at, way, color) =>
        {
            // The inside stays a hole.
            if (color.r < 0.004f) return color;
            float rust = Mathf.SmoothStep(0f, 1f, (Stonework.Field(at, 0.07f, 831) + 0.45f * Stonework.Field(at, 0.022f, 832) - 0.78f + 0.12f * Mathf.Clamp01(1f - at.y)) / 0.22f);
            color = Color.Lerp(color, Rusted, 0.8f * rust);
            color = Color.Lerp(color, Grease, 0.7f * Mathf.Clamp01(-way.y * 1.3f - 0.2f));
            return Color.Lerp(color, Dusted, 0.55f * Mathf.Clamp01(way.y * 1.6f - 0.7f) * Stonework.Field(at, 0.06f, 833));
        });
    }

    static GameObject LooseHelmet()
    {
        random = new System.Random(47);
        var model = new Model(HelmetName);
        Sculpt s = Helmet("Armour sword");
        Worn(s);
        s.WithoutUnseen();
        model.Part("Helmet", null, Vector3.zero, s);
        return model.Save();
    }

    // Over the chest and down to the knees, in the colours of its house, held by a belt. Moths and swords had their part of it.
    static GameObject Tabard(int arms)
    {
        var model = new Model(TabardName(arms));
        var s = new Sculpt();
        Plate chest = Chest;
        Vector3 On(float r, float c)
        {
            float angle = Mathf.Lerp(56f, -56f, c), hem = 0.6f + 0.05f * Mathf.Abs(Mathf.Sin(c * 17f + arms)) + 0.11f * Stonework.Field(V(c * 3f, arms, 0f), 0.4f, 835), y = Mathf.Lerp(1.42f, hem, r), rad = angle * Mathf.Deg2Rad;
            if (y > 1.02f) return chest.At((y - 1f) / 0.51f, angle, 0.015f);
            float down = Mathf.Clamp01((1.02f - y) / 0.2f), fold = 0.012f * down * Mathf.Sin(angle * 0.21f + arms);
            return V(Mathf.Sin(rad) * (Mathf.Lerp(0.182f, 0.284f, down) + fold), y, Mathf.Cos(rad) * (Mathf.Lerp(0.158f, 0.25f, down) + fold));
        }
        float Lit(float r, float c) => 1f - 0.45f * r;
        HallFurniture.Soft(s, Cloths[arms], 15, 15, (r, c) => On(1f - r, 1f - c), (r, c) => Lit(1f - r, c));
        HallFurniture.Soft(s, Cloths[arms].Times(0.45f), 8, 11, (r, c) => On(1f - r, c) * 1f - V(0f, 0f, 0.003f), (r, c) => Lit(1f - r, c));
        s.Shade(0, (at, way, color) => Color.Lerp(color, OldBlood, 0.8f * Mathf.SmoothStep(0f, 1f, (Stonework.Field(at, 0.12f, 836 + arms) - 0.52f) / 0.16f)));
        Spare.Welt(s, Strap, Enumerable.Range(0, 13).Select(i => Mathf.Lerp(-64f, 64f, i / 12f) * Mathf.Deg2Rad).Select(a => V(Mathf.Sin(a) * 0.196f, 1.0f, Mathf.Cos(a) * 0.172f)).ToArray(), i => V(0f, 0f, 1f), _ => 0.013f);
        Emblazon(s, Emblem, arms, p => chest.At(0.62f + p.y * 0.17f, p.x * 25f, 0.021f), Vector3.forward);
        model.Part("Tabard", null, Vector3.zero, s);
        return model.Save();
    }

    // For the helmet, in its place: a tail of horsehair from the top, and the same arms on the brow.
    static GameObject Crest(int arms)
    {
        var model = new Model(CrestName(arms));
        var s = new Sculpt();
        Paint hair = Cloths[arms].Times(1.1f).With(Pattern.Strands, "#120c0a", 2f);
        for (int i = 0; i < 9; i++)
        {
            float aside = (i - 4f) / 4f, low = 0.16f + 0.05f * (i * 5 % 4), back = 0.2f + 0.02f * (i * 3 % 4);
            Lean.Cord(s, hair.Times(0.7f + 0.09f * (i * 4 % 5)), new[] { V(0.006f * aside, 0.45f, -0.01f), V(0.02f * aside, 0.55f, -0.04f), V(0.045f * aside, 0.545f, -0.12f), V(0.07f * aside, 0.42f, -back), V(0.075f * aside, 0.3f, -back - 0.015f), V(0.06f * aside, low, -back) }, t => 0.007f + 0.012f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)), 4);
        }
        s.Lathe(WornIron, V(0f, 0.43f, -0.01f), V(0f, 1f, -0.25f), 10, H(0.026f, 0f), H(0.024f, 0.02f), H(0.012f, 0.03f), H(0.014f, 0.05f), H(0f, 0.052f));
        Plate skull = Skull;
        Emblazon(s, Emblem, arms, p => skull.At(0.75f + p.y * 0.115f, p.x * 27f, 0.008f), V(0f, 0.3f, 1f));
        model.Part("Crest", null, Vector3.zero, s);
        return model.Save();
    }

    // Laid on a surface: on says where a point of the sign comes, which is about 1 in every way. A band between two outlines; the inner one may be a single point.
    public static void Emblazon(Sculpt s, Paint paint, int arms, Func<Vector2, Vector3> on, Vector3 outward)
    {
        Vector2 Round(float degrees, float far) => H(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * far;
        const float arm = 0.3f;
        (Vector2[] outer, Vector2[] inner) = arms switch
        {
            0 => (Enumerable.Range(0, 11).Select(i => Round(i * 36f, i % 2 == 0 ? 1.1f : 0.45f)).ToArray(), new Vector2[11]),
            1 => (new[] { H(-arm, 1f), H(arm, 1f), H(arm, arm), H(1f, arm), H(1f, -arm), H(arm, -arm), H(arm, -1f), H(-arm, -1f), H(-arm, -arm), H(-1f, -arm), H(-1f, arm), H(-arm, arm), H(-arm, 1f) }, new Vector2[13]),
            2 => (Enumerable.Range(0, 13).Select(i => Round(50f + i * 21.7f, 1f)).ToArray(), Enumerable.Range(0, 13).Select(i => i is 0 or 12 ? Round(50f + i * 21.7f, 1f) : H(-0.3f, 0f) + Round(62f + i * 19.7f, 0.68f)).ToArray()),
            3 => (Enumerable.Range(0, 17).Select(i => Round(i * 22.5f, 1f)).ToArray(), Enumerable.Range(0, 17).Select(i => Round(i * 22.5f, 0.55f)).ToArray()),
            _ => throw new ArgumentException($"There are no arms {arms}."),
        };
        for (int i = 0; i < outer.Length - 1; i++) Flat(s, paint, outward, on(outer[i]), on(outer[i + 1]), on(inner[i + 1]), on(inner[i]));
    }

    // A breastplate on a stand, polished on one side as far as somebody came. The origin is below its waist.
    public static (Sculpt dull, Sculpt bright) HalfPolished()
    {
        random = new System.Random(53);
        Sculpt s = new Sculpt(), bright = new Sculpt();
        Paint polished = Paint.Of("#7d8189", 0.85f, 0.85f).With(Pattern.Metal, "#62666d", 1f);
        Plate chest = Chest;
        void Half(Sculpt on, Paint plate, Paint edge, float side)
        {
            (float from, float to) = side > 0f ? (0f, 180f) : (-180f, 0f);
            chest.Skin(on, plate, 0f, 0.95f, 14, 18, 0f, 0f, from, to);
            chest.Rim(on, edge, 0f, 0.007f, 0.002f, from, to, 18);
            for (int i = 0; i < 3; i++) chest.Line(on, edge, 0.08f, side * (9f + i * 7f), 0.6f + 0.05f * i, side * (18f + i * 16f), 0.0032f, 0.0008f, 14, 0.5f);
            // The shoulder that belongs to it, strapped on already.
            var shoulder = new Plate(V(side * 0.36f, 1.27f, 0f), V(side * 0.17f, 1.53f, 0f), Vector3.forward, 0f, (0f, 0.088f, 0.1f, 0f), (0.4f, 0.1f, 0.112f, 0f), (0.75f, 0.078f, 0.092f, 0f), (1f, 0.03f, 0.05f, 0f));
            shoulder.Lames(on, plate, 0f, 1f, 4, 20, 0.006f);
            shoulder.Lining(on, Black, 0f, 0.6f, 3, 14, -0.003f);
            shoulder.Rim(on, edge, 0f, 0.005f, 0.002f, -180f, 180f, 18);
            foreach (float t in new[] { 0.16f, 0.34f })
            {
                chest.Line(on, Strap, t, side * 76f, t, side * 110f, 0.007f, 0.002f, 6, 1f);
                Rivet(on, Gold, chest.At(t, side * 78f, 0.006f), V(side, 0f, 0.25f), 0.008f);
            }
        }
        Half(s, Steel, WornIron, -1f);
        Worn(s);
        Half(bright, polished, polished.Times(0.8f), 1f);
        // Where the rag stopped it is still grey.
        bright.Shade(0, (at, way, color) => Color.Lerp(color * 0.45f, color, Mathf.SmoothStep(0f, 1f, (at.x + 0.05f * Stonework.Field(at, 0.06f, 851)) / 0.07f)));
        chest.Lining(s, Black, 0f, 0.95f, 6, 24, -0.004f);
        var collar = new Plate(V(0f, 1.44f, -0.005f), V(0f, 1.585f, 0f), Vector3.forward, 0.1f, (0f, 0.192f, 0.166f, 0f), (0.35f, 0.128f, 0.124f, 0f), (0.7f, 0.098f, 0.102f, 0f), (1f, 0.104f, 0.108f, 0f));
        int first = s.Count;
        collar.Lames(s, DarkSteel, 0f, 0.97f, 3, 28, 0.004f);
        collar.Rim(s, WornIron, 1f, 0.006f);
        collar.Lining(s, Black, 0.3f, 1f, 4, 24, -0.002f);
        s.Lathe(Black, V(0f, 1.5f, 0f), Vector3.up, 20, H(0.12f, 0f), H(0f, 0.001f));
        s.Shade(first, (at, way, color) => Color.Lerp(color, Rusted, color.r < 0.004f ? 0f : 0.7f * Stonework.Field(at, 0.05f, 852)));
        s.Box(Plank, V(0f, 0.985f, 0f), V(0.13f, 0.016f, 0.1f), 0.005f, null, 1);
        foreach (Sculpt half in new[] { s, bright }) half.Move(0, V(0f, -0.969f, 0f), Quaternion.identity, 1f);
        return (s, bright);
    }

    // The weapons of the knights by themselves, with their foot at the origin and straight up.
    public static Sculpt Sword()
    {
        var weapon = new Sculpt();
        HoldSword(new Sculpt(), weapon);
        weapon.Move(0, V(-0.006f, 0f, -0.3f), Quaternion.identity, 1f);
        Worn(weapon);
        return weapon;
    }

    public static Sculpt Halberd()
    {
        var weapon = new Sculpt();
        HoldHalberd(new Sculpt(), weapon);
        weapon.Move(0, V(-0.335f, 0f, -0.3f), Quaternion.identity, 1f);
        Worn(weapon);
        return weapon;
    }

    public static Sculpt Axe()
    {
        var weapon = new Sculpt();
        HoldAxe(new Sculpt(), weapon);
        Vector3 low = V(-0.2f, 0.66f, 0.33f);
        Quaternion up = Quaternion.FromToRotation(V(0.265f, 1.7f, 0.315f) - low, Vector3.up);
        weapon.Move(0, V(0f, 0.03f, 0f) - up * low, up, 1f);
        Worn(weapon);
        return weapon;
    }
}
