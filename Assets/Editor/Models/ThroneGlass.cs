using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using static Stonework;

// The five windows of the throne room as a drawing of loose panes, and what stands in the way of their light.
// One texture for the windows and for the patches on the floor: colour, black where there is lead, and in alpha how far the lead is.
public static class ThroneGlass
{
    public const string ColorsPath = "Assets/Rooms/Throne glass.asset", DepthsPath = "Assets/Rooms/Throne glass shadow.asset";
    public const float Deep = 0.3f;
    const int Wide = 2048, High = 1024;
    const float LeadFar = 0.04f;

    // In the wall behind the throne: across, half as wide, sill, spring and top.
    public static readonly Arch Middle = new Arch(0f, 1.2f, 2.75f, 6.5f, 8.7f);
    public static readonly Arch[] Windows = { Middle, new Arch(-2.7f, 0.85f, 2.75f, 5.7f, 7.2f), new Arch(2.7f, 0.85f, 2.75f, 5.7f, 7.2f), new Arch(-5.6f, 0.5f, 2.75f, 4.7f, 5.6f), new Arch(5.6f, 0.5f, 2.75f, 4.7f, 5.6f) };
    public static readonly Rect Face = new Rect(-6.2f, 2.6f, 12.4f, 6.2f);

    // Kinds of glass: how large a pane is, and its colours.
    enum Glass { None, Border, Fillet, Blue, Ruby, Gold, Jewel, Skin, Robe, Ermine, Stocking, RaysA, RaysB, Ring, Night, Nut, NutDark, Iron, Red, White, Lattice }

    static readonly (float size, Color[] colors)[] Kinds = MakeKinds();

    static (float, Color[])[] MakeKinds()
    {
        var kinds = new (float, Color[])[Enum.GetValues(typeof(Glass)).Length];
        void Kind(Glass glass, float size, params string[] hex) => kinds[(int)glass] = (size, Array.ConvertAll(hex, h => ColorUtility.TryParseHtmlString(h, out Color c) ? c.linear : throw new ArgumentException(h)));
        Kind(Glass.Border, 0.15f, "#c81a22", "#a80f1c", "#e8a01c", "#1a3cc0");
        Kind(Glass.Fillet, 0.24f, "#f2c860", "#eab23c");
        Kind(Glass.Blue, 0.17f, "#1734b4", "#0f2488", "#2450d8", "#1a2c96", "#3a2c9c");
        Kind(Glass.Ruby, 0.17f, "#c01420", "#96101a", "#dc2430", "#a8122a", "#7c1024");
        Kind(Glass.Gold, 0.16f, "#f6b428", "#e89a18", "#ffcc50");
        Kind(Glass.Jewel, 0.1f, "#e01c2c", "#2a5cf0", "#e01c2c");
        Kind(Glass.Skin, 0.22f, "#f49a86", "#f0aa90", "#ee8c7c");
        Kind(Glass.Robe, 0.18f, "#c4101e", "#a00c18", "#d81c2a");
        Kind(Glass.Ermine, 0.1f, "#f4ecd8", "#e8dcc4", "#fff6e2", "#40384c");
        Kind(Glass.Stocking, 0.4f, "#e8e4f4", "#5a7cf0");
        Kind(Glass.RaysA, 0.5f, "#f8b028", "#f4a41c");
        Kind(Glass.RaysB, 0.5f, "#d8581c", "#c84a18");
        Kind(Glass.Ring, 0.14f, "#d01824", "#b01220");
        Kind(Glass.Night, 0.2f, "#0e1c70", "#142a94", "#101f7c");
        Kind(Glass.Nut, 0.12f, "#c8843c", "#b4702c", "#d89a50");
        Kind(Glass.NutDark, 0.3f, "#8a4c1c");
        Kind(Glass.Iron, 0.3f, "#4c5674", "#5a6484");
        Kind(Glass.Red, 0.3f, "#ec2030", "#e01828");
        Kind(Glass.White, 0.3f, "#fff2d0");
        Kind(Glass.Lattice, 0.24f, "#1c3cc4", "#eca824", "#c41822");
        return kinds;
    }

    // ---- The drawing. Part is another number wherever a lead must run, also between panes of the same glass.

    static (Glass glass, int part) Draw(float x, float y)
    {
        for (int i = 0; i < Windows.Length; i++)
        {
            Arch arch = Windows[i];
            float off = Mathf.Abs(x - arch.U), rise = Mathf.Clamp01((y - arch.Spring) / (arch.Top - arch.Spring)), wide = arch.Half * (1f - Mathf.Pow(rise, 1.9f));
            float edge = Mathf.Min((wide - off) * Mathf.Lerp(1f, 0.8f, rise * 5f), y - arch.Low);
            if (edge <= 0f || y > arch.Top) continue;
            if (edge < (i > 2 ? 0.08f : 0.12f)) return (Glass.Border, 0);
            if (i > 2) return Diamonds(x - arch.U, y);
            if (edge < 0.155f) return (Glass.Fillet, 0);
            return i == 0 ? Royal(x, y) : Roundels(x - arch.U, y, i == 1);
        }
        return (Glass.None, 0);
    }

    static float Ellipse(float x, float y, float cx, float cy, float rx, float ry) => (Mathf.Sqrt((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry)) - 1f) * Mathf.Min(rx, ry);

    static (Glass, int) Royal(float x, float y)
    {
        float off = Mathf.Abs(x);
        int side = x < 0f ? 1 : 2;
        if (y < 3.86f) return Trumpets(x, y);
        if (y < 3.93f) return (Glass.Fillet, 1);
        // Above his head only a star that leads the way.
        float star = Star(x, y - 7.42f, 0.33f);
        if (star < 0f) return (Glass.Gold, 5 + side);
        float round = Mathf.Sqrt(x * x + (y - 7.42f) * (y - 7.42f));
        if (round < 0.46f) return (Glass.Ruby, 7);
        if (round < 0.53f) return (Glass.Fillet, 2);

        // The crown, a little too small for what wears it.
        float up = y - 5.86f, tooth = Mathf.Abs(Mathf.Repeat(x / 0.25f + 0.5f, 1f) - 0.5f) * 2f;
        if (off < 0.42f && up > -0.02f && up < 0.12f) return (Mathf.Abs(Mathf.Repeat(x / 0.21f + 0.5f, 1f) - 0.5f) * 0.21f < 0.045f && Mathf.Abs(up - 0.05f) < 0.045f ? Glass.Jewel : Glass.Gold, 9);
        for (int i = -1; i <= 1; i++) if (Ellipse(x, y, i * 0.25f * 1.1f, 6.36f - 0.03f * Mathf.Abs(i), 0.055f, 0.055f) < 0f) return (Glass.Red, 10 + i);
        if (off < 0.37f + 0.18f * up && up >= 0.12f && up < 0.45f - 0.27f * tooth) return (Glass.Gold, 10);

        float behind = Mathf.Min(Ellipse(off, y, 0.31f, 5.02f, 0.39f, 0.43f), Ellipse(x, y, 0f, 5.42f, 0.46f, 0.42f));
        if (behind < 0f)
        {
            // Above it the hem of his coat.
            if (y > 5.56f + 0.1f * off) return (Glass.Robe, 6 + side);
            return y > 5.46f + 0.1f * off ? (Glass.Gold, 14) : (Glass.Skin, side);
        }
        // Two legs in striped stockings, and the robe held up on both sides.
        if (y < 4.75f && Mathf.Abs(off - 0.3f) < 0.17f - 0.05f * Mathf.Clamp01((4.75f - y) / 0.6f))
        {
            if (y < 4.08f) return (Glass.Gold, 12 + side);
            return (Glass.Stocking, 20 + side * 10 + Mathf.FloorToInt((y - 4.08f) / 0.112f));
        }
        float hem = 0.5f + 0.34f * Mathf.Clamp01((5.75f - y) / 1.3f);
        if (y < 5.75f && off < hem && y > 4.02f + 0.05f * Mathf.Sin(x * 14f)) return off > 0.15f && (behind < 0.085f && y > 4.62f || y < 4.18f) ? (Glass.Ermine, side) : (Glass.Robe, off < 0.13f ? 3 : side);

        // The sun behind it all.
        float far = Mathf.Sqrt(x * x + (y - 5.25f) * (y - 5.25f)), turn = Mathf.Atan2(y - 5.25f, x) / (2f * Mathf.PI) * 28f + 28f;
        if (far < 0.9f)
        {
            int ray = Mathf.FloorToInt(turn);
            return (ray % 2 == 0 ? Glass.RaysA : Glass.RaysB, 100 + ray * 2 + (far > 0.66f ? 1 : 0));
        }
        return far < 0.985f ? (Glass.Ring, 0) : (Glass.Blue, 0);
    }

    static (Glass, int) Trumpets(float x, float y)
    {
        for (int i = 0; i < 2; i++)
        {
            // From below on one side to the bell above on the other.
            float side = i == 0 ? 1f : -1f, u = x * side, along = (u + 0.72f) * 0.93f + (y - 3.0f) * 0.37f, across = Mathf.Abs(-(u + 0.72f) * 0.37f + (y - 3.0f) * 0.93f);
            if (along > 0f && along < 1.5f && across < 0.026f + 0.16f * Mathf.Pow(Mathf.Clamp01((along - 0.95f) / 0.55f), 2f)) return (Glass.Gold, 30 + i * 4 + (along > 1.12f ? 1 : 0));
        }
        return (Glass.Ruby, 0);
    }

    static float Star(float x, float y, float size)
    {
        // From the tip of a point to the hollow beside it is a straight line.
        const float half = Mathf.PI / 5f, hollow = 0.42f;
        float turn = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x, y) + half, 2f * half) - half), far = Mathf.Sqrt(x * x + y * y);
        float px = far * Mathf.Cos(turn), py = far * Mathf.Sin(turn), ax = size * (hollow * Mathf.Cos(half) - 1f), ay = size * hollow * Mathf.Sin(half);
        return -(ax * py - ay * (px - size)) / Mathf.Sqrt(ax * ax + ay * ay);
    }

    // What the king was proud of: on the left what lies in his showcases, on the right what he kept for himself.
    static (Glass, int) Roundels(float x, float y, bool isLeft)
    {
        for (int i = 0; i < 3; i++)
        {
            float up = y - (3.52f + i * 1.17f), far = Mathf.Sqrt(x * x + up * up);
            if (far > 0.56f) continue;
            if (far > 0.49f) return (Glass.Fillet, 3 + i);
            (Glass, int) what = isLeft ? (i == 0 ? Ball(x, up) : i == 1 ? Bauble(x, up) : Nut(x, up)) : i == 0 ? Key(x, up) : i == 1 ? Tooth(x, up) : Seat(x, up);
            return what.Item1 == Glass.None ? (Glass.Night, 40 + i) : what;
        }
        return (Glass.Ruby, 1);
    }

    static (Glass, int) Nut(float x, float y)
    {
        if (Ellipse(x, y, 0f, 0f, 0.27f, 0.34f) > 0f) return (Glass.None, 0);
        if (Mathf.Abs(x) < 0.025f) return (Glass.NutDark, 0);
        return (Glass.Nut, (x < 0f ? 1 : 2) + 4 * Mathf.FloorToInt((y + 0.05f * Mathf.Sin(x * 30f) + 1f) / 0.13f));
    }

    static (Glass, int) Bauble(float x, float y)
    {
        if (Mathf.Abs(x) < 0.055f && y > 0.24f && y < 0.35f) return (Glass.Gold, 40);
        if (Mathf.Sqrt(x * x + y * y) > 0.27f) return (Glass.None, 0);
        if (Ellipse(x, y, -0.11f, 0.12f, 0.06f, 0.045f) < 0f) return (Glass.White, 0);
        return Mathf.Abs(y + 0.02f - 0.03f * Mathf.Sin(x * 26f)) < 0.05f ? (Glass.Gold, 41) : (Glass.Red, y > 0f ? 1 : 2);
    }

    static (Glass, int) Ball(float x, float y)
    {
        if (Ellipse(x, y, -0.1f, 0.06f, 0.07f, 0.05f) < 0f) return (Glass.White, 1);
        if (Mathf.Sqrt(x * x + (y + 0.05f) * (y + 0.05f)) < 0.26f) return (Glass.Iron, x < 0.05f ? 1 : 2);
        return Star(x - 0.15f, y - 0.29f, 0.12f) < 0f ? (Glass.Gold, 42) : (Glass.None, 0);
    }

    static (Glass, int) Tooth(float x, float y)
    {
        float off = Mathf.Abs(x);
        bool isIn = y > -0.02f ? Mathf.Pow(off / 0.25f, 3f) + Mathf.Pow(Mathf.Abs(y - 0.12f) / 0.19f, 3f) < 1f + 0.12f && y < 0.3f - 0.3f * Mathf.Max(0f, 0.11f - off) : y > -0.36f && Mathf.Abs(off - 0.15f - 0.05f * y) < 0.1f * Mathf.Sqrt(Mathf.Clamp01((y + 0.36f) / 0.34f));
        if (!isIn) return (Glass.None, 0);
        return Ellipse(x, y, -0.12f, 0.17f, 0.045f, 0.06f) < 0f ? (Glass.White, 2) : (Glass.Gold, y < -0.02f ? (x < 0f ? 43 : 44) : 45);
    }

    static (Glass, int) Key(float x, float y)
    {
        float ring = Mathf.Sqrt(x * x + (y - 0.2f) * (y - 0.2f));
        if (ring < 0.15f) return ring > 0.065f ? (Glass.Gold, 46) : (Glass.Red, 3);
        if (Mathf.Abs(x) < 0.035f && y < 0.1f && y > -0.38f) return (Glass.Gold, 47);
        return x >= 0f && x < 0.17f && (Mathf.Abs(y + 0.32f) < 0.035f || Mathf.Abs(y + 0.2f) < 0.03f) ? (Glass.Gold, 48) : (Glass.None, 0);
    }

    static (Glass, int) Seat(float x, float y)
    {
        float off = Mathf.Abs(x);
        if (off < 0.13f && y > -0.02f && y < 0.24f) return (Glass.Robe, 4);
        if (off < 0.19f && y > -0.02f && y < 0.3f + 0.12f * (1f - off / 0.19f)) return (Glass.Gold, 49);
        if (off < 0.22f && y > -0.09f && y <= -0.02f) return (Glass.Robe, 5);
        return off < 0.26f && y > -0.17f && y <= -0.09f || off > 0.15f && off < 0.22f && y > -0.36f && y <= -0.17f ? (Glass.Gold, 50) : (Glass.None, 0);
    }

    static (Glass, int) Diamonds(float x, float y)
    {
        int a = Mathf.FloorToInt((x + y * 0.62f) / 0.23f), b = Mathf.FloorToInt((x - y * 0.62f) / 0.23f);
        return (Glass.Lattice, (a + 500) * 1000 + b + 500);
    }

    // ---- The panes

    // Which pane a place belongs to, and its colour. Panes never cross an outline: they are cut to it.
    static (int pane, int region, Color color) Pane(float x, float y)
    {
        (Glass glass, int part) = Draw(x, y);
        if (glass == Glass.None) return (0, 0, Color.clear);
        (float size, Color[] colors) = Kinds[(int)glass];
        int region = (int)glass * 1000003 + part * 7 + 1;
        if (glass == Glass.Lattice)
        {
            int a = part / 1000, b = part % 1000;
            return (region, region, Tint(colors[(a + 2 * b) % 3], region));
        }
        int ix = Mathf.FloorToInt(x / size), iy = Mathf.FloorToInt(y / size), nearest = region;
        float least = float.MaxValue;
        for (int i = ix - 1; i <= ix + 1; i++)
            for (int k = iy - 1; k <= iy + 1; k++)
            {
                float cx = (i + 0.12f + 0.76f * Chance(i, k, 1)) * size, cy = (k + 0.12f + 0.76f * Chance(i, k, 2)) * size, far = (cx - x) * (cx - x) + (cy - y) * (cy - y);
                if (far >= least || Draw(cx, cy) != (glass, part)) continue;
                (least, nearest) = (far, region * 31 + i * 7919 + k * 104729);
            }
        return (nearest, region, Tint(colors[(int)(Chance(nearest, 5, 3) * 0.9999f * colors.Length)], nearest));
    }

    static Color Tint(Color color, int pane) => color * Mathf.Lerp(0.66f, 1.12f, Chance(pane, 9, 4));

    static float Chance(int a, int b, int what)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093 ^ b * 19349663 ^ what * 961748927);
            h = (h ^ h >> 16) * 0x45d9f3bu;
            h = (h ^ h >> 16) * 0x45d9f3bu;
            return ((h ^ h >> 16) & 0xffffff) / 16777216f;
        }
    }

    [MenuItem("Hotel/Parts/Throne glass")]
    public static void Make()
    {
        // Twice as fine as it is kept.
        const int wide = Wide * 2, high = High * 2;
        float step = Face.width / wide;
        var panes = new int[wide * high];
        var regions = new int[wide * high];
        var colors = new Color[wide * high];
        Parallel.For(0, high, k =>
        {
            for (int i = 0; i < wide; i++) (panes[k * wide + i], regions[k * wide + i], colors[k * wide + i]) = Pane(Face.xMin + (i + 0.5f) * step, Face.yMin + (k + 0.5f) * step);
        });
        // Leads around a figure are thicker than those in it.
        var far = new float[wide * high];
        for (int i = 0; i < far.Length; i++) far[i] = 1f;
        for (int k = 0; k < high - 1; k++)
            for (int i = 0; i < wide - 1; i++)
            {
                int at = k * wide + i;
                foreach (int next in new[] { at + 1, at + wide })
                    if (panes[at] != panes[next])
                    {
                        float start = regions[at] != regions[next] ? 0f : 0.0045f;
                        far[at] = Mathf.Min(far[at], start);
                        far[next] = Mathf.Min(far[next], start);
                    }
            }
        void Spread(int at, int from, float more) { if (far[from] + more < far[at]) far[at] = far[from] + more; }
        float across = step * 1.4142f;
        for (int k = 1; k < high; k++)
            for (int i = 1; i < wide - 1; i++) { int at = k * wide + i; Spread(at, at - 1, step); Spread(at, at - wide, step); Spread(at, at - wide - 1, across); Spread(at, at - wide + 1, across); }
        for (int k = high - 2; k >= 0; k--)
            for (int i = wide - 2; i > 0; i--) { int at = k * wide + i; Spread(at, at + 1, step); Spread(at, at + wide, step); Spread(at, at + wide + 1, across); Spread(at, at + wide - 1, across); }

        var kept = new Color[Wide * High];
        Parallel.For(0, High, k =>
        {
            for (int i = 0; i < Wide; i++)
            {
                Color sum = Color.clear;
                foreach (int at in new[] { (2 * k * Wide + i) * 2, (2 * k * Wide + i) * 2 + 1, ((2 * k + 1) * Wide + i) * 2, ((2 * k + 1) * Wide + i) * 2 + 1 })
                {
                    // Glass that was poured by hand is thicker in one place than in another.
                    Vector3 p = V(i * step * 2f, k * step * 2f, 0f);
                    Color color = colors[at] * (Mathf.SmoothStep(0f, 1f, (far[at] - 0.004f) / 0.006f) * Mathf.Lerp(0.72f, 1.18f, Field(V(p.x * 3f, p.y, 0f), 0.07f, 401)));
                    sum += new Color(color.r, color.g, color.b, colors[at].a == 0f ? 0f : Mathf.Clamp01(far[at] / LeadFar)) * 0.25f;
                }
                Color gamma = sum.gamma;
                kept[k * Wide + i] = new Color(gamma.r, gamma.g, gamma.b, sum.a);
            }
        });
        var texture = new Texture2D(Wide, High, TextureFormat.RGBA32, true, false) { name = "Throne glass", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        texture.SetPixels(kept);
        texture.Apply(true);
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes("Temp/Shots/throne glass.png", texture.EncodeToPNG());
        EditorUtility.CompressTexture(texture, TextureFormat.BC7, TextureCompressionQuality.Normal);
        AssetDatabase.DeleteAsset(ColorsPath);
        AssetDatabase.CreateAsset(texture, ColorsPath);
    }

    // For every place of the windows how far its light comes.
    public static Texture2D Shadow(Transform room, Vector3 toMoon, float z)
    {
        const int wide = 512, high = 256;
        RoomRays rays = RoomRays.Of(room);
        var far = new float[wide * high];
        Parallel.For(0, high, k =>
        {
            for (int i = 0; i < wide; i++)
            {
                float x = Face.xMin + (i + 0.5f) * Face.width / wide, y = Face.yMin + (k + 0.5f) * Face.height / high;
                if (Draw(x, y).glass == Glass.None) continue;
                rays.Shoot(new Vector3(x, y, z), -toMoon, 40f, out RoomRays.Hit hit);
                far[k * wide + i] = hit.Far;
            }
        });
        var texture = new Texture2D(wide, high, TextureFormat.RHalf, false, true) { name = "Throne glass shadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        texture.SetPixelData(Array.ConvertAll(far, Mathf.FloatToHalf), 0);
        texture.Apply(false);
        AssetDatabase.DeleteAsset(DepthsPath);
        AssetDatabase.CreateAsset(texture, DepthsPath);
        return texture;
    }
}
