using System.Linq;
using UnityEngine;

// The loose things of the cellar and the tunnels. Words are not part of them: they come on the empty joints, by hand (Ink).
public static class CellarThings
{
    static readonly Paint Leather = Paint.Of("#8a5426", 0.4f), Strap = Paint.Of("#3a2010", 0.4f), Brass = Paint.Of("#b08a3c", 0.7f, 0.85f), Lining = Paint.Of("#a08a6a", 0.1f).With(Pattern.Cloth, "#7d6a4e", 8f), Greaseproof = Paint.Of("#d8c9a2", 0.35f), Twine = Paint.Of("#7a5c34", 0.1f);
    static readonly Paint Oak = Paint.Of("#4d3524", 0.28f).With(Pattern.Wood, "#1e130c", -2.2f), OldSkin = Paint.Of("#33161a", 0.22f).With(Pattern.Leather, "#1a090c", 1.3f), OldPaper = Paint.Of("#b7a47a", 0.12f), OldEdge = Paint.Of("#86734c", 0.1f), Tarnish = Paint.Of("#6e5a30", 0.4f, 0.6f).With(Pattern.Metal, "#3c3320", 4f);
    static readonly Paint Linen = Paint.Of("#e4dcc8", 0.12f).With(Pattern.Cloth, "#cfc5ad", 10f), China = Paint.Of("#ece7da", 0.8f), Silver = Paint.Of("#b9bcc0", 0.85f, 0.9f), Glass = Paint.Of("#8fa6a0", 0.95f), Wax = Paint.Of("#e9dcc0", 0.45f, 0f, 0.12f), Flame = Paint.Of("#ffd68a", 0.3f, 0f, 5f), Card = Paint.Of("#efe6cf", 0.15f), Velvet = Paint.Of("#5e1a20", 0.1f), Water = Paint.Of("#7fa0b8", 0.97f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static GameObject[] All() => new[] { Suitcase(), Lectern(), OldBook(), Advert(), Table(), Drop() };

    // The one of the nerd, laid flat. The lid turns around x, 0 is shut and -105 is open; the lock falls off when it is cut.
    public static GameObject Suitcase()
    {
        const float x = 0.33f, z = 0.215f, low = 0.12f, high = 0.06f;
        var model = new Model("Cellar suitcase");
        // A tray: a floor and four walls.
        void Tray(Sculpt s, float up, float deep, float way)
        {
            s.Box(Leather, V(0f, up, 0f), V(x, 0.007f, z), 0.006f);
            s.Box(Lining, V(0f, up + way * 0.008f, 0f), V(x - 0.012f, 0.002f, z - 0.012f), 0.001f, null, 1);
            foreach (float side in Sides)
            {
                s.Box(Leather, V(side * (x - 0.006f), up + way * deep / 2f, 0f), V(0.007f, deep / 2f, z), 0.006f);
                s.Box(Leather, V(0f, up + way * deep / 2f, side * (z - 0.006f)), V(x, deep / 2f, 0.007f), 0.006f);
                s.Box(Strap, V(side * 0.18f, up + way * deep / 2f, -z), V(0.022f, deep / 2f, 0.004f), 0.003f);
                s.Box(Strap, V(side * 0.18f, up - way * 0.007f, 0f), V(0.022f, 0.003f, z), 0.002f);
            }
        }
        var tray = new Sculpt();
        Tray(tray, 0.01f, low, 1f);
        tray.Tube(Strap, 0.011f, 8, V(-0.08f, 0.07f, -z - 0.004f), V(-0.07f, 0.07f, -z - 0.035f), V(0.07f, 0.07f, -z - 0.035f), V(0.08f, 0.07f, -z - 0.004f));
        Transform root = model.Part("Case", null, Vector3.zero, tray);
        var lid = new Sculpt();
        Tray(lid, high, high, -1f);
        Transform hinge = model.Joint("Lid", root, V(0f, low + 0.012f, z - 0.004f));
        model.Part("Lid shell", hinge, V(0f, 0f, -z + 0.004f), lid);
        // Stickers of better holidays.
        var stickers = new Sculpt();
        stickers.Lathe(Paint.Of("#2f7f8c", 0.5f), V(-0.05f, high + 0.0075f, -0.25f), Vector3.up, 22, H(0.055f, 0f), H(0.055f, 0.0015f), H(0f, 0.0016f));
        stickers.Lathe(Paint.Of("#e8c65a", 0.5f), V(-0.05f, high + 0.009f, -0.25f), Vector3.up, 22, H(0.028f, 0f), H(0.028f, 0.0015f), H(0f, 0.0016f));
        stickers.Box(Paint.Of("#c23b2c", 0.4f), V(0.07f, high + 0.008f, -0.16f), V(0.05f, 0.001f, 0.03f), 0.0008f, Quaternion.Euler(0f, 14f, 0f), 1);
        model.Part("Stickers", hinge, Vector3.zero, stickers);

        var padlock = new Sculpt();
        padlock.Box(Brass, V(0f, -0.032f, 0f), V(0.026f, 0.024f, 0.011f), 0.006f, null, 3);
        padlock.Tube(Silver, 0.0045f, 8, V(-0.016f, -0.012f, 0f), V(-0.016f, 0.008f, 0f), V(-0.009f, 0.02f, 0f), V(0.009f, 0.02f, 0f), V(0.016f, 0.008f, 0f), V(0.016f, -0.012f, 0f));
        padlock.Box(Castle.Shadow, V(0f, -0.034f, -0.0112f), V(0.003f, 0.009f, 0.001f), 0.0005f, null, 1);
        model.Part("Padlock", root, V(0f, low + 0.01f, -z - 0.016f), padlock);

        // Four, side by side, and one of them is double.
        float[] thick = { 0.05f, 0.03f, 0.032f, 0.036f };
        for (int i = 0; i < 4; i++)
        {
            var pack = new Sculpt();
            float half = 0.064f, up = thick[i];
            new Volume().Block(V(0f, up, 0f), V(half, up, 0.1f), 0.014f).Skin(pack, Greaseproof, 0.018f);
            // Folded shut at both ends, with a piece of twine around it.
            foreach (float side in Sides) pack.Prism(Greaseproof.Times(0.88f), V(0f, up, side * 0.098f), H(half * 0.9f, up * 0.75f), V(0f, up + 0.024f, side * 0.098f), H(half * 0.45f, up * 0.2f), Quaternion.Euler(side * 90f, 0f, 0f));
            pack.Box(Twine, V(0f, up, 0.03f), V(half + 0.002f, up + 0.002f, 0.0018f), 0.0015f, null, 1);
            Transform part = model.Part("Sandwich " + (i + 1), root, V(-0.228f + i * 0.152f, 0.018f, -0.045f + (i % 2) * 0.03f), pack, Quaternion.Euler(0f, new[] { 3f, -4f, 0f, 6f }[i], 0f));
            // Lies on top and is read by whoever kneels in front of the case.
            model.Joint("Name " + (i + 1), part, V(0f, up * 2f + 0.0015f, -0.035f), Quaternion.Euler(90f, 0f, 0f));
        }
        return model.Save();
    }

    // Whoever reads stands at -z and looks to +z.
    public static GameObject Lectern()
    {
        var model = new Model("Cellar lectern");
        var s = new Sculpt();
        s.Box(Oak.Times(0.8f), V(0f, 0.035f, 0f), V(0.24f, 0.035f, 0.22f), 0.015f);
        s.Box(Oak, V(0f, 0.095f, 0f), V(0.17f, 0.025f, 0.16f), 0.012f);
        s.Lathe(Oak, V(0f, 0.11f, 0f), Vector3.up, 20, H(0.085f, 0f), H(0.07f, 0.05f), H(0.05f, 0.09f), H(0.062f, 0.2f), H(0.05f, 0.36f), H(0.042f, 0.6f), H(0.066f, 0.66f), H(0.045f, 0.71f), H(0.09f, 0.8f), H(0f, 0.8f));
        Quaternion slope = Quaternion.Euler(-28f, 0f, 0f);
        Vector3 middle = V(0f, 1f, 0f);
        s.Box(Oak, middle, V(0.36f, 0.016f, 0.25f), 0.008f, slope);
        s.Box(Oak.Times(0.85f), middle + slope * V(0f, 0.03f, -0.245f), V(0.36f, 0.03f, 0.013f), 0.008f, slope);
        // A board behind it, for whatever the guests have to know.
        s.Box(Oak.Times(0.9f), V(0f, 1.32f, 0.25f), V(0.27f, 0.21f, 0.012f), 0.008f, Quaternion.Euler(8f, 0f, 0f));
        foreach (float side in Sides) s.Tube(Tarnish, 0.012f, 8, V(side * 0.2f, 1.06f, 0.2f), V(side * 0.2f, 1.2f, 0.25f));
        model.Part("Stand", null, Vector3.zero, s);
        // A thing on these joints is read from -z, with y up.
        model.Joint("Book place", null, middle + slope * V(0f, 0.045f, 0.005f), slope * Quaternion.Euler(90f, 0f, 0f));
        model.Joint("Advert place", null, V(0f, 1.32f, 0.25f) + Quaternion.Euler(8f, 0f, 0f) * V(0f, 0f, -0.014f), Quaternion.Euler(8f, 0f, 0f));
        return model.Save();
    }

    // An older sister of the guest book in the hall (GuestbookModel): larger, faded, and the clock on the front has lost its hand.
    // Origin on the hinge, in the plane of the paper; it is read from -z. "Left" turns shut over y by 180.
    public static GameObject OldBook()
    {
        const float wide = 0.27f, high = 0.185f, thick = 0.026f, board = 0.005f;
        var model = new Model("Old guest book");
        Sculpt Half(float side)
        {
            var s = new Sculpt();
            // The paper swells from the wet, more on the one side than on the other.
            float swollen = side < 0f ? 0.006f : 0.002f;
            s.Sheet(OldPaper, (r, c) =>
            {
                float t = side < 0f ? 1f - c : c, x = Mathf.Lerp(0.001f, wide - 0.006f, t), hill = Mathf.Sin(t * Mathf.PI) * swollen + Mathf.Sin(t * 9f + r * 5f) * 0.0006f;
                return (V(side * x, Mathf.Lerp(-high + 0.004f, high - 0.004f, r), -hill), V(-side * Mathf.Cos(t * Mathf.PI) * swollen * 8f, 0f, -1f).normalized);
            }, 9, 17);
            s.Box(OldPaper.Times(0.9f), V(side * wide / 2f, 0f, thick / 2f + 0.001f), V(wide / 2f - 0.005f, high - 0.004f, thick / 2f - 0.001f), 0.002f, null, 1);
            for (int i = 0; i < 7; i++) s.Box(OldEdge.Times(i % 2 == 0 ? 1f : 0.8f), V(side * wide / 2f, (i % 3 - 1) * 0.0006f, 0.004f + i * 0.003f), V(wide / 2f - 0.0045f + (i * 7 % 3) * 0.0006f, high - 0.003f, 0.0006f), 0.0003f, null, 1);
            s.Box(OldSkin, V(side * (wide / 2f + 0.004f), 0f, thick + board / 2f), V(wide / 2f + 0.004f, high + 0.008f, board / 2f), 0.0022f, null, 2);
            float outside = thick + board;
            foreach (float y in Sides)
            {
                if (side > 0f && y < 0f) continue; // one corner is gone
                s.Box(Tarnish, V(side * (wide - 0.013f), y * (high - 0.013f), outside), V(0.023f, 0.023f, 0.0018f), 0.0012f, null, 1);
                s.Lathe(Tarnish, V(side * (wide - 0.018f), y * (high - 0.018f), outside), Vector3.forward, 14, H(0.007f, 0f), H(0.006f, 0.003f), H(0f, 0.005f));
            }
            if (side > 0f) return s;
            Vector3 face = V(-wide / 2f, 0.02f, outside);
            s.Tube(Tarnish, Enumerable.Range(0, 49).Select(i => face + V(Mathf.Cos(i / 24f * Mathf.PI), Mathf.Sin(i / 24f * Mathf.PI), 0f) * 0.06f).ToArray(), _ => 0.0025f, 8);
            for (int hour = 0; hour < 12; hour++)
            {
                Vector3 way = V(Mathf.Sin(hour * Mathf.PI / 6f), Mathf.Cos(hour * Mathf.PI / 6f), 0f);
                s.Tube(Tarnish, 0.0015f, 6, face + way * (hour % 3 == 0 ? 0.041f : 0.047f), face + way * 0.053f);
            }
            s.Lathe(Tarnish, face, Vector3.forward, 18, H(0.01f, 0f), H(0.009f, 0.002f), H(0f, 0.003f));
            return s;
        }
        model.Part("Right", null, Vector3.zero, Half(1f));
        Transform left = model.Part("Left", null, Vector3.zero, Half(-1f));
        var spine = new Sculpt();
        const float round = thick + board;
        Vector3 Back(float t, float y, float more) => V(Mathf.Cos(t * Mathf.PI) * (round + more), y, Mathf.Sin(t * Mathf.PI) * (round * 0.7f + more));
        spine.Sheet(OldSkin, (r, c) => (Back(c, Mathf.Lerp(-high - 0.008f, high + 0.008f, r), 0f), V(Mathf.Cos(c * Mathf.PI), 0f, Mathf.Sin(c * Mathf.PI))), 9, 17);
        spine.Sheet(OldSkin, (r, c) => (Back(c, Mathf.Lerp(-high - 0.008f, high + 0.008f, r), -0.002f), V(-Mathf.Cos(c * Mathf.PI), 0f, -Mathf.Sin(c * Mathf.PI))), 2, 17);
        foreach (float y in new[] { -0.13f, -0.05f, 0.05f, 0.13f }) spine.Tube(Tarnish, Enumerable.Range(0, 17).Select(i => Back(i / 16f, y, 0.001f)).ToArray(), _ => 0.004f, 8);
        model.Part("Spine", null, Vector3.zero, spine);
        model.Joint("Left page", left, V(-wide / 2f, 0f, -0.0075f));
        model.Joint("Right page", null, V(wide / 2f, 0f, -0.0038f));
        // A pen for whoever comes next.
        var pen = new Sculpt();
        pen.Tube(Castle.Shadow, new[] { V(0f, 0f, 0f), V(0f, 0.1f, 0f) }, t => Mathf.Lerp(0.0032f, 0.0045f, t), 10);
        pen.Lathe(Brass, V(0f, -0.022f, 0f), Vector3.up, 10, H(0f, 0f), H(0.0032f, 0.018f), H(0.0034f, 0.024f));
        model.Part("Pen", null, V(0.2f, -0.13f, -0.009f), pen, Quaternion.Euler(0f, 0f, 62f));
        return model.Save();
    }

    // How the castle calls to its guests. Origin in the middle, read from -z; two nails.
    public static GameObject Advert()
    {
        const float x = 0.19f, y = 0.14f;
        var model = new Model("Castle advert");
        var s = new Sculpt();
        foreach (float side in Sides) s.Sheet(Card, (r, c) => (V(Mathf.Lerp(-x, x, c), Mathf.Lerp(-y, y, r), -0.004f * Mathf.Pow(Mathf.Abs(c * 2f - 1f), 3f) * (1f - r) + side * 0.0003f), V(0f, 0f, side)), 9, 13);
        foreach (float side in Sides) s.Lathe(Tarnish, V(side * (x - 0.012f), y - 0.012f, 0f), Vector3.back, 10, H(0.006f, 0f), H(0.005f, 0.003f), H(0f, 0.004f));
        model.Part("Sheet", null, Vector3.zero, s);
        model.Joint("Words", null, V(0f, 0f, -0.0012f));
        return model.Save();
    }

    // Laid for two. You walk up to it from -z; the chairs stand left and right.
    public static GameObject Table()
    {
        var model = new Model("Cellar table");
        var s = new Sculpt();
        const float top = 0.74f, round = 0.33f;
        s.Lathe(Oak, Vector3.zero, Vector3.up, 20, H(0.2f, 0f), H(0.2f, 0.03f), H(0.05f, 0.07f), H(0.045f, 0.6f), H(0.12f, 0.7f), H(0f, 0.7f));
        // The cloth hangs in folds.
        s.Lathe(Linen, V(0f, top, 0f), Vector3.up, 48, H(round, 0f), H(round - 0.004f, 0.006f), H(0f, 0.008f));
        s.Sheet(Linen, (r, c) =>
        {
            float angle = c * 2f * Mathf.PI, fold = Mathf.Sin(angle * 12f) * 0.018f * r;
            Vector3 way = V(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            return (way * (round + 0.012f * r + fold) + Vector3.up * (top + 0.002f - r * 0.24f), (way + V(-way.z, 0f, way.x) * Mathf.Cos(angle * 12f) * -0.5f * r).normalized);
        }, 7, 97);
        foreach (float side in Sides)
        {
            Vector3 seat = V(side * 0.17f, top + 0.009f, 0f);
            s.Lathe(China, seat, Vector3.up, 28, H(0.05f, 0f), H(0.09f, 0.004f), H(0.112f, 0.014f), H(0.11f, 0.016f), H(0.075f, 0.007f), H(0f, 0.006f));
            foreach (float way in Sides) s.Box(Silver, seat + V(side * 0.01f, 0.002f, way * 0.135f), V(0.075f, 0.0018f, 0.006f), 0.0015f, null, 1);
            s.Lathe(Glass, V(side * 0.08f, top + 0.008f, 0.17f), Vector3.up, 18, H(0.028f, 0f), H(0.026f, 0.003f), H(0.004f, 0.008f), H(0.004f, 0.06f), H(0.026f, 0.085f), H(0.031f, 0.12f), H(0.027f, 0.155f), H(0.025f, 0.155f), H(0.028f, 0.12f), H(0f, 0.09f));
            Chair(s, V(side * 0.6f, 0f, 0f), side);
            // A folded card with a name, for whoever comes up to the table.
            Transform card = model.Joint("Card " + (side < 0f ? 1 : 2), null, V(side * 0.15f, top + 0.012f, -0.2f), Quaternion.Euler(18f, side * 12f, 0f));
            s.Box(Card, card.localPosition + V(0f, 0.026f, 0f), V(0.052f, 0.028f, 0.0012f), 0.0008f, card.localRotation, 1);
            s.Box(Card.Times(0.8f), card.localPosition + V(0f, 0.024f, 0.022f), V(0.052f, 0.028f, 0.0012f), 0.0008f, Quaternion.Euler(-24f, side * 12f, 0f), 1);
            model.Joint("Name", card, V(0f, 0.026f, -0.0022f));
        }
        s.Lathe(Brass, V(0f, top + 0.008f, 0.02f), Vector3.up, 20, H(0.055f, 0f), H(0.05f, 0.008f), H(0.012f, 0.016f), H(0.01f, 0.08f), H(0.022f, 0.09f), H(0.022f, 0.1f), H(0f, 0.1f));
        s.Lathe(Wax, V(0f, top + 0.106f, 0.02f), Vector3.up, 14, H(0.012f, 0f), H(0.0115f, 0.13f), H(0.008f, 0.134f), H(0f, 0.131f));
        model.Part("Table", null, Vector3.zero, s);
        // Named so that RoomMaker lets it flicker.
        var flame = new Sculpt();
        flame.Lathe(Flame, Vector3.zero, Vector3.up, 12, H(0f, 0f), H(0.008f, 0.008f), H(0.0095f, 0.018f), H(0.005f, 0.036f), H(0f, 0.05f));
        model.Part("Candle", null, V(0f, top + 0.238f, 0.02f), flame);
        return model.Save();
    }

    // Looks at the middle of the table.
    static void Chair(Sculpt s, Vector3 at, float side)
    {
        const float half = 0.165f, seat = 0.45f;
        s.Box(Oak, at + V(0f, seat - 0.02f, 0f), V(half, 0.018f, half), 0.008f);
        s.Box(Velvet, at + V(0f, seat + 0.01f, 0f), V(half - 0.015f, 0.02f, half - 0.015f), 0.018f, null, 3);
        foreach (float z in Sides)
        {
            s.Tube(Oak, 0.014f, 8, at + V(-side * (half - 0.02f), 0f, z * (half - 0.02f)), at + V(-side * (half - 0.02f), seat - 0.03f, z * (half - 0.02f)));
            s.Tube(Oak, 0.015f, 8, at + V(side * (half - 0.015f), 0f, z * (half - 0.02f)), at + V(side * (half - 0.015f), seat, z * (half - 0.02f)), at + V(side * (half + 0.012f), 1.02f, z * (half - 0.03f)));
        }
        foreach (float y in new[] { 0.7f, 0.95f }) s.Box(Oak, at + V(side * (half + 0.004f), y, 0f), V(0.009f, 0.045f, half - 0.03f), 0.007f);
        s.Box(Velvet, at + V(side * (half - 0.008f), 0.82f, 0f), V(0.012f, 0.09f, half - 0.05f), 0.011f);
    }

    public static GameObject Drop()
    {
        var model = new Model("Cellar drop");
        var s = new Sculpt();
        s.Lathe(Water, Vector3.zero, Vector3.up, 12, H(0f, -0.009f), H(0.007f, -0.005f), H(0.008f, 0f), H(0.005f, 0.008f), H(0f, 0.022f));
        model.Part("Drop", null, Vector3.zero, s);
        return model.Save();
    }
}
