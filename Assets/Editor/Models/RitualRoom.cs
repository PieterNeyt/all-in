using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The witch room: six walls deep below the great hall, where whoever died can be brought back. The way down to it is RitualStair; what stands in it is of WitchWalls and WitchCircle.
// The origin is on the floor below the hall, so that the port at the top has a round height. The walls go by the way they lie in from the middle, in degrees: 0 is the stair.
public static class RitualRoom
{
    // From the hall down, from the middle to a wall, and what the first wall has more than others.
    public const float Deep = 7f, Far = 5.2f, MiddleZ = -5.03f, DoorThick = 0.6f, Spring = 3.2f, Crown = 6.2f;
    public const float RobeAt = 0.26f;
    const float WallTop = 5.7f, Tan = 0.57735f, Cos = 0.866025f, Off = 0.02f;
    public const float Half = Far * Tan;
    const float Corner = Far / Cos;
    public static readonly Vector3 Middle = V(0f, 0f, MiddleZ), KettleAt = On(300f, 0f, 1.5f);

    static readonly Paint Hewn = Weathered("#262529", "#0f0f12", 0.42f), Joint = Paint.Of("#070709", 0.1f), Ashlar = Paint.Of("#222126", 0.35f).With(Pattern.Masonry, "#0c0c0f", 0.8f), Vaulted = Paint.Of("#201f24", 0.2f).With(Pattern.Masonry, "#0a0a0d", 0.95f), Hard = Weathered("#2f2d32", "#131216", 0.35f),
        Flag = Weathered("#232226", "#0d0d10", 0.55f), Scratch = Paint.Of("#6f6a60", 0.05f), Old = Paint.Of("#2b0a09", 0.15f), Water = Paint.Of("#0a0b0c", 0.9f);

    static readonly float[] Walls6 = { 0f, 60f, 120f, 180f, 240f, 300f };

    // A place before one of the walls: along it to the right for whoever looks at it, away from it, and up.
    public static Vector3 On(float wall, float along, float away, float high = 0f) => V(0f, 0f, MiddleZ) + Quaternion.Euler(0f, wall, 0f) * V(along, high, Far - away);
    public static WallFace Face(float wall) => new WallFace(On(wall, 0f, 0f), Quaternion.Euler(0f, wall, 0f) * Vector3.right, Quaternion.Euler(0f, wall, 0f) * Vector3.back);

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = "Witch room",
        Size = V(2f * (Corner + DoorThick), Deep + RitualStair.Head + 0.15f, 2f * RitualStair.Port),
        Ports = new[] { new RoomPlan.Port("Previous", V(0f, Deep, RitualStair.Port), 0f) },
        Solid = Solids().Concat(RitualStair.Solids()).ToArray(),
        Lamps = new[]
        {
            // Everything in the middle throws its shadow over the way out and up the vault.
            new RoomPlan.Lamp("Wax candles", "#ff9d4c", On(180f, 0f, 1.5f, 1.9f), 11f, 26f, true, 150f, On(0f, 0f, 0f, 1.4f)),
            new RoomPlan.Lamp("Book candles", "#ff9446", On(120f, 0f, 1.2f, 1.7f), 5f, 3.2f),
            new RoomPlan.Lamp("Jar light", "#b3b04a", On(60f, 0f, 1.1f, 1.5f), 4.5f, 2f),
            new RoomPlan.Lamp("Kettle embers", "#ff5a22", KettleAt + V(0f, 0.12f, 0f), 5.5f, 5f),
            new RoomPlan.Lamp("Circle glow", "#5fb0a4", V(0f, 0.85f, MiddleZ), 8f, 3.5f),
            new RoomPlan.Lamp("Torch of the book", "#ff8f3c", On(120f, -2.55f, 0.4f, 2.95f), 5.5f, 7f),
            new RoomPlan.Lamp("Torch of the herbs", "#ff8f3c", On(240f, 2.55f, 0.4f, 2.95f), 5.5f, 7f),
        }.Concat(RitualStair.TorchLamps()).ToArray(),
        Things = RitualStair.TorchThings().Append(new RoomPlan.Spot("Wall torch", On(120f, -2.55f, 0f, 2.4f), 300f)).Append(new RoomPlan.Spot("Wall torch", On(240f, 2.55f, 0f, 2.4f), 60f)).ToArray(),
        Spots = new[] { new RoomPlan.Spot("Circle", V(0f, WitchCircle.Top, MiddleZ)), new RoomPlan.Spot("Platform", V(0f, 0f, MiddleZ)), new RoomPlan.Spot("Kettle", KettleAt, 120f) },
    }.With(WitchWalls.Pieces().Concat(WitchCircle.Pieces()).ToArray());

    static IEnumerable<RoomPlan.Box> Solids()
    {
        // Below the floor of the hall, which begins half a metre under its top.
        const float high = Deep - 0.55f, wide = 2f * (Corner + DoorThick), side = (Half + RitualStair.Half) / 2f;
        yield return new RoomPlan.Box("Floor", V(0f, -0.25f, MiddleZ), V(wide, 0.5f, 2f * (Far + DoorThick)));
        yield return new RoomPlan.Box("Vault", V(0f, high - 0.05f, MiddleZ), V(wide, 0.1f, 2f * (Far + DoorThick)));
        foreach (float wall in Walls6.Skip(1))
            foreach (RoomPlan.Box box in SolidWall($"Wall {wall:0}", On(wall, Half, 0f), On(wall, -Half, 0f), high)) yield return box;
        const float middle = MiddleZ + Far + DoorThick / 2f;
        foreach (float way in Sides) yield return new RoomPlan.Box("Wall 0", V(way * side, high / 2f, middle), V(Half - RitualStair.Half, high, DoorThick));
        yield return new RoomPlan.Box("Wall 0", V(0f, (RitualStair.Head + high) / 2f, middle), V(2f * RitualStair.Half, high - RitualStair.Head, DoorThick));
    }

    // ---- Shell

    public static GameObject[] Things() => RitualThings.All().Concat(WitchWalls.All()).Concat(WitchCircle.All()).Append(RitualStair.Doorway()).ToArray();

    public static GameObject Build()
    {
        Seed(13);
        var model = new Model("Witch room");
        var floor = new Sculpt();
        // The rows run on below the slanting walls.
        float Wide(float z) => Mathf.Min(Corner, Corner - Mathf.Abs(z - MiddleZ) * Tan + 0.35f);
        Floor(floor, Flag, MiddleZ - Far, MiddleZ + Far, 0.62f, z => (-Wide(z), Wide(z)));
        model.Part("Floor", null, Vector3.zero, floor);
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Vault", null, Vector3.zero, Vault());
        model.Part("Ribs", null, Vector3.zero, Ribs());
        model.Part("Steps", null, Vector3.zero, RitualStair.Ground());
        model.Part("Stair walls", null, Vector3.zero, RitualStair.Shell());
        Vector3[] flames = { On(180f, -0.9f, 0.3f, 1.4f), On(180f, 0.9f, 0.3f, 1.4f), On(300f, 0f, 0.2f, 1.2f), On(300f, 0f, 0.2f, 2.6f) };
        Filth.Over(model, (at, way, color) =>
        {
            if (at.z > MiddleZ + Far - 0.001f && Mathf.Abs(at.x) < RitualStair.Half + 0.05f) return RitualStair.Deeper(at, color);
            return Filth.Sooty(at, way.y > 0.9f && at.y < 0.1f ? Trodden(at, color) : Drowned(at, Color.Lerp(color, Filth.Mouldy(at, color, 4f), 0.6f)), flames);
        });
        model.Part("Signs", null, Vector3.zero, Signs());
        model.Part("Hands", null, Vector3.zero, Hands());
        model.Part("Footprints", null, Vector3.zero, Footprints());
        model.Part("Filth", null, Vector3.zero, Dirt());
        return model.Save();
    }

    // Worn pale around the platform by whoever walked around it, black along the walls.
    static Color Trodden(Vector3 at, Color color)
    {
        float from = H(at.x, at.z - MiddleZ).magnitude, walked = Mathf.Exp(-Mathf.Pow((from - 2.6f) / 0.5f, 2f)) * Field(at, 0.9f, 311);
        return Shaded(color, (1f + 0.5f * walked) * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((from - 3.9f) / 1.4f)));
    }

    // Water comes down along the stones, and the higher it is the less there is to be seen.
    static Color Drowned(Vector3 at, Color color)
    {
        float run = Field(V(at.x * 4f, at.y * 0.3f, at.z * 4f), 0.9f, 313);
        return Shaded(color, (1f - 0.6f * Mathf.SmoothStep(0f, 1f, (run - 0.5f) / 0.2f)) * Mathf.Lerp(1f, 0.06f, Mathf.Clamp01((at.y - 2.8f) / 2.6f)));
    }

    static Color Shaded(Color color, float light) => new Color(color.r * light, color.g * light, color.b * light, color.a);

    // How high the vault is. Deep: from the middle towards a wall; side: from the middle of that bay (0) to the ribs beside it (1).
    static float VaultAt(float deep, float side)
    {
        float t = Mathf.Clamp01(deep / Far), rib = Spring + (Crown - Spring) * Mathf.Sqrt(1f - t * t), middle = Mathf.Lerp(Crown, WallTop, t);
        return rib + (middle - rib) * Mathf.Sqrt(Mathf.Max(0f, 1f - side * side));
    }

    // How high the vault is above a place.
    public static float Under(Vector3 at)
    {
        at.z -= MiddleZ;
        float wall = Mathf.Round(Mathf.Atan2(at.x, at.z) * Mathf.Rad2Deg / 60f) * 60f;
        Vector3 own = Quaternion.Euler(0f, -wall, 0f) * at;
        return VaultAt(own.z, own.x / Mathf.Max(0.01f, own.z * Tan));
    }

    static Sculpt Walls()
    {
        var s = new Sculpt();
        foreach (float wall in Walls6)
        {
            WallFace f = Face(wall);
            // Only the stones around the arch come forward; the arch itself is as wide as the stair.
            Arch arch = RitualStair.Section;
            Wall(s, f, -Half, Half, 0f, Spring, Hewn, Joint, 0.36f, wall == 0f ? new[] { Rect.MinMaxRect(-arch.Half - 0.02f, 0f, arch.Half + 0.02f, arch.Top + 0.02f) } : new Rect[0]);
            if (wall == 0f)
            {
                Recess(s, f, new Arch(0f, arch.Half + 0.02f, 0f, arch.Spring, arch.Top + 0.02f), Joint, Joint, 0.02f, false);
                ArchStones(s, f, arch, Hard, 0.24f, -0.06f, 0.05f, 17);
            }
            Lunette(s, f);
            Vector3 away = Quaternion.Euler(0f, wall + 30f, 0f) * Vector3.forward;
            Seam(s, Joint, Middle + away * Corner, away, Spring);
        }
        return s;
    }

    // Between the spring and the vault, in upright strips. It starts lower, or light comes through the seam.
    static void Lunette(Sculpt s, WallFace f)
    {
        const int pieces = 18;
        for (int i = 0; i < pieces; i++)
        {
            float a = -Half * Mathf.Cos(Mathf.PI * i / pieces), b = -Half * Mathf.Cos(Mathf.PI * (i + 1f) / pieces), low = Spring - 0.06f, middle = (low + Spring + 1f) / 2f;
            float left = VaultAt(Far, a / Half) + 0.02f, right = VaultAt(Far, b / Half) + 0.02f;
            // Cut halfway, so that it can go dark on the way up.
            float leftCut = Mathf.Min(left, middle), rightCut = Mathf.Min(right, middle);
            Flat(s, Ashlar, f.Out, f.At(a, low), f.At(b, low), f.At(b, rightCut), f.At(a, leftCut));
            Flat(s, Ashlar, f.Out, f.At(a, leftCut), f.At(b, rightCut), f.At(b, right), f.At(a, left));
        }
    }

    // Six bays that lean against each other.
    static Sculpt Vault()
    {
        var s = new Sculpt();
        foreach (float wall in Walls6)
        {
            Quaternion way = Quaternion.Euler(0f, wall, 0f);
            Vector3 At(float deep, float side) => V(0f, 0f, MiddleZ) + way * V(deep * Tan * side, VaultAt(deep, side), deep);
            Vector3 Down(float deep, float side)
            {
                const float e = 0.02f;
                (deep, side) = (Mathf.Clamp(deep, 0.1f, Far - 0.1f), Mathf.Clamp(side, -0.96f, 0.96f));
                Vector3 normal = Vector3.Cross(At(deep + e, side) - At(deep - e, side), At(deep, side + e) - At(deep, side - e)).normalized;
                return normal.y > 0f ? -normal : normal;
            }
            s.Sheet(Vaulted, (r, c) =>
            {
                float deep = Mathf.Max(0.01f, Far * Mathf.Sin(r * Mathf.PI / 2f)), side = -Mathf.Cos(c * Mathf.PI);
                return (At(deep, side), Down(deep, side));
            }, 15, 15);
        }
        return s;
    }

    static Sculpt Ribs()
    {
        var s = new Sculpt();
        const int pieces = 14;
        foreach (float wall in Walls6)
        {
            Quaternion way = Quaternion.Euler(0f, wall + 30f, 0f);
            Vector3 aside = way * Vector3.right;
            Vector3 At(float turn) => V(0f, 0f, MiddleZ) + way * V(0f, Spring + (Crown - Spring) * Mathf.Cos(turn), Corner * Mathf.Sin(turn));
            for (int i = 0; i < pieces; i++)
            {
                Vector3 a = At(Mathf.PI / 2f * i / pieces), b = At(Mathf.PI / 2f * (i + 1f) / pieces), along = (b - a).normalized, into = Vector3.Cross(along, aside).normalized;
                Vector3 down = (into.y > 0f ? -into : into) * 0.14f, wide = aside * 0.11f, less = aside * 0.065f;
                Paint paint = Hard.Times(R(0.7f, 1.05f));
                a += along * 0.006f;
                b -= along * 0.006f;
                Flat(s, paint, down, a - less + down, b - less + down, b + less + down, a + less + down);
                foreach (float side in Sides) Flat(s, paint.Times(0.85f), wide * side + down * 0.4f, a + wide * side - down * 0.4f, b + wide * side - down * 0.4f, b + less * side + down, a + less * side + down);
            }
            // They rest on a stone in the corner.
            Vector3 foot = Middle + way * V(0f, Spring - 0.34f, Corner - 0.12f);
            s.Prism(Hard, foot, H(0.05f, 0.05f), foot + way * V(0f, 0.24f, -0.06f), H(0.17f, 0.13f), way);
            s.Prism(Hard.Times(1.1f), foot + way * V(0f, 0.24f, -0.06f), H(0.19f, 0.15f), foot + way * V(0f, 0.38f, -0.06f), H(0.19f, 0.15f), way);
        }
        // The stone that holds all of them.
        s.Lathe(Hard, Middle + V(0f, Crown + 0.03f, 0f), Vector3.down, 6, H(0.42f, 0f), H(0.4f, 0.12f), H(0.24f, 0.2f), H(0f, 0.21f));
        return s;
    }

    // ---- What they wrote

    static void Sign(Sculpt s, Paint paint, WallFace f, float u, float v, float size, int which, float wide)
    {
        foreach (Vector2[] line in ShopTools.Signs[which % ShopTools.Signs.Length])
            for (int k = 1; k < line.Length; k++) Lean.Stroke(s, paint, f.At(u + line[k - 1].x * size, v + line[k - 1].y * size, Off), f.At(u + line[k].x * size, v + line[k].y * size, Off), f.Out, wide);
    }

    // A place on a wall where stones are: beside the way in, on the first one.
    static float Beside(float wall, float from = 0f) => wall == 0f ? (R(0f, 1f) < 0.5f ? -1f : 1f) * R(1.6f, 2.6f) : R(-2.7f, 2.7f + from);

    static Sculpt Signs()
    {
        var s = new Sculpt();
        int which = 0;
        foreach (float wall in Walls6)
        {
            WallFace f = Face(wall);
            for (int i = 0; i < (wall == 0f ? 14 : 24); i++) Sign(s, i % 6 == 0 ? Old : Scratch.Times(R(0.35f, 0.9f)), f, Beside(wall, -0.2f), R(0.5f, 2.6f), R(0.1f, 0.28f), which++, R(0.0025f, 0.0055f));
        }
        // Higher than anybody reaches, over the way out: the last thing that whoever turns around sees.
        WallFace way = Face(0f);
        Sign(s, Old.Times(1.3f), way, -0.4f, 3.45f, 0.95f, 3, 0.032f);
        Filth.Drips(s, way, -0.45f, 0.5f, 3.4f, Off + 0.002f, 0.5f, 8);
        return s;
    }

    static Sculpt Hands()
    {
        var s = new Sculpt();
        foreach (float wall in Walls6)
            for (int i = 0; i < 6; i++) Filth.Hand(s, Face(wall), Beside(wall), R(0.35f, 1.8f), Off + 0.002f, R(-40f, 40f), i % 3 == 0 ? R(0.15f, 0.45f) : 0f, i % 4 != 3);
        // Three where no hand can come.
        for (int i = 0; i < 3; i++) Filth.Hand(s, Face(180f), -0.5f + 0.42f * i, 3.6f + 0.17f * i, 0.004f, 160f + 20f * i, 0f, true);
        foreach (float side in Sides) Filth.Nails(s, Face(0f), side * 1.66f, 1.35f, Off, R(0.4f, 0.65f), side * -0.2f);
        return s;
    }

    // Bare feet that came down the stair and stopped before the platform. None go back.
    static Sculpt Footprints()
    {
        var s = new Sculpt();
        for (int i = 0; i < 7; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 at = V(side * 0.1f + 0.1f, 0.009f, 0.45f - i * 0.42f);
            Quaternion way = Quaternion.Euler(0f, 180f + side * 7f, 0f);
            Paint paint = Old.Times(Mathf.Lerp(0.4f, 1.1f, i / 6f));
            void Blot(float x, float z, float wide, float deep) => Flat(s, paint, Vector3.up, Enumerable.Range(0, 9).Select(k => at + way * V(x + Mathf.Cos(k * Mathf.PI / 4.5f) * wide, 0f, z + Mathf.Sin(k * Mathf.PI / 4.5f) * deep)).ToArray());
            Blot(0f, -0.09f, 0.03f, 0.034f);
            Blot(side * 0.012f, -0.02f, 0.018f, 0.06f);
            Blot(0f, 0.055f, 0.042f, 0.034f);
            for (int toe = 0; toe < 5; toe++) Blot(-side * (0.036f - toe * 0.018f), 0.112f - toe * toe * 0.0022f, toe == 0 ? 0.013f : 0.0085f, toe == 0 ? 0.016f : 0.011f);
        }
        return s;
    }

    static Sculpt Dirt()
    {
        var s = new Sculpt();
        foreach (float wall in new[] { 60f, 180f, 240f }) Puddle(s, Water, On(wall, R(-1.6f, 1.6f), R(1.6f, 2f), 0.006f), R(0.2f, 0.4f), 0.7f);
        Puddle(s, Water, V(-0.35f, 0.006f, -0.25f), 0.3f, 0.8f);
        foreach (float wall in new[] { 30f, 90f, 150f, 210f, 270f, 330f })
        {
            // In the corners, below the feet of the ribs.
            Quaternion way = Quaternion.Euler(0f, wall, 0f);
            Vector3 heart = Middle + way * V(0f, 2.7f, Corner - 0.32f);
            Filth.Cobweb(s, heart, heart + way * V(-0.42f, 0.12f, 0.02f), heart + way * V(0.4f, 0.16f, 0.03f), heart + way * V(0.02f, -0.5f, 0.28f), heart + way * V(0f, 0.3f, 0.1f));
        }
        return s;
    }
}
