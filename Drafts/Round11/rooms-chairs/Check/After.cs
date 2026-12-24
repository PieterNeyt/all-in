// What a room of the plan has to do: 30 places, every one on something, with room for the largest loot, to be reached by everybody.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class Player { }
public interface IUsable { string Prompt { get; } bool IsHeld => false; void Use(Player player); void LetGo(Player player) { } string More => ""; void UseMore(Player player) { } }
public class Bags { public static Bags Now; public void Turn(Stash stash) { } }
public static class Time { public static float deltaTime; }

public static partial class Tool
{
    const float Reach = 2.2f, Climb = 0.3f, Cell = 0.1f;

    static readonly (string name, Vector3 size)[][] items =
    {
        new[] { ("cutlery", V(.22f, .04f, .08f)), ("receiver", V(.22f, .07f, .07f)), ("keys", V(.14f, .03f, .1f)), ("teeth", V(.08f, .05f, .07f)) },
        new[] { ("suitcase", V(.55f, .38f, .18f)), ("basin", V(.4f, .14f, .4f)), ("helmet", V(.28f, .32f, .32f)), ("candelabrum", V(.3f, .45f, .12f)), ("crow", V(.25f, .35f, .2f)), ("teapot", V(.28f, .24f, .16f)), ("doll", V(.18f, .4f, .12f)), ("music box", V(.2f, .12f, .14f)), ("eye jar", V(.16f, .26f, .16f)), ("frame", V(.3f, .4f, .05f)) },
        new[] { ("skeleton", V(.5f, 1.2f, .4f)), ("gold chair", V(.55f, 1.1f, .55f)), ("clock", V(.4f, 1.3f, .3f)), ("bust", V(.35f, .6f, .3f)) },
    };

    // The tables of chapter 12: kind and size of 01 to 30.
    static readonly Dictionary<string, string> tables = new Dictionary<string, string>
    {
        ["Arched corridor"] = "oK .M .K aM iK .M .K aM oM iM .M .G .K .M iK iK aM iM .K oM aM oK .M iK aM iM .M aM oK .G",
        ["Portrait gallery"] = "oM oK aM aM aK aK .M .K .M .M oK oM .G .M iK .M aM iM iM .M oM .K .G iM oK .M aM .G .M oK",
        ["Chair room"] = "oK .M oM .M .M aM .M oK oK oK .G .G oM oM .K aM .M oM oK iM aG iK .G .G .M iK iK iK oM aK",
    };

    struct Block
    {
        public string Name;
        public Vector3 Middle, Half, X, Y, Z;
        public static Block Of(string name, Vector3 middle, Vector3 size, Quaternion turn) => new Block { Name = name, Middle = middle, Half = size / 2f, X = turn * Vector3.right, Y = turn * Vector3.up, Z = turn * Vector3.forward };
        public Vector3[] Axes => new[] { X, Y, Z };
        public float Along(Vector3 axis) => MathF.Abs(Vector3.Dot(X, axis)) * Half.x + MathF.Abs(Vector3.Dot(Y, axis)) * Half.y + MathF.Abs(Vector3.Dot(Z, axis)) * Half.z;
        public Vector3 In(Vector3 p) { Vector3 d = p - Middle; return V(Vector3.Dot(d, X), Vector3.Dot(d, Y), Vector3.Dot(d, Z)); }
    }

    static bool Meets(Block a, Block b)
    {
        Vector3 d = b.Middle - a.Middle;
        var axes = a.Axes.Concat(b.Axes).Concat(a.Axes.SelectMany(p => b.Axes.Select(q => Vector3.Cross(p, q))));
        return axes.All(x => x.sqrMagnitude < 1e-8f || MathF.Abs(Vector3.Dot(d, x)) < a.Along(x) + b.Along(x));
    }

    static bool Meets(Block a, Vector3 p, Vector3 q, Vector3 r)
    {
        Vector3 e = q - p, f = r - q, g = p - r;
        bool Free(Vector3 x)
        {
            if (x.sqrMagnitude < 1e-12f) return false;
            float m = Vector3.Dot(a.Middle, x), w = a.Along(x), i = Vector3.Dot(p, x), j = Vector3.Dot(q, x), k = Vector3.Dot(r, x);
            return MathF.Min(i, MathF.Min(j, k)) > m + w || MathF.Max(i, MathF.Max(j, k)) < m - w;
        }
        if (Free(a.X) || Free(a.Y) || Free(a.Z) || Free(Vector3.Cross(e, f))) return false;
        foreach (Vector3 x in a.Axes) if (Free(Vector3.Cross(x, e)) || Free(Vector3.Cross(x, f)) || Free(Vector3.Cross(x, g))) return false;
        return true;
    }

    // How far along the way the box is met, or infinity.
    static float Shot(Block b, Vector3 from, Vector3 way)
    {
        Vector3 o = b.In(from), d = V(Vector3.Dot(way, b.X), Vector3.Dot(way, b.Y), Vector3.Dot(way, b.Z));
        float near = 0f, far = float.PositiveInfinity;
        foreach ((float p, float v, float h) in new[] { (o.x, d.x, b.Half.x), (o.y, d.y, b.Half.y), (o.z, d.z, b.Half.z) })
        {
            if (MathF.Abs(v) < 1e-7f) { if (MathF.Abs(p) > h) return float.PositiveInfinity; continue; }
            float s = (-h - p) / v, t = (h - p) / v;
            (near, far) = (MathF.Max(near, MathF.Min(s, t)), MathF.Min(far, MathF.Max(s, t)));
        }
        return near <= far ? near : float.PositiveInfinity;
    }

    static Block[] solids;

    // Every place a body can walk to from the first door, with the height of its feet.
    static Dictionary<(int, int), float> Walk(float radius, float tall)
    {
        var floors = new Dictionary<(int, int), float>();
        var open = new Queue<(int, int)>();
        Vector3 start = Plan.Ports[0].At + Quaternion.Euler(0f, Plan.Ports[0].Turn, 0f) * Vector3.forward * -0.8f;
        if (!Rests(start, 0f, radius, tall, out _)) start = Plan.Ports[0].At + Quaternion.Euler(0f, Plan.Ports[0].Turn, 0f) * Vector3.forward * 0.8f;
        var first = ((int)MathF.Round(start.x / Cell), (int)MathF.Round(start.z / Cell));
        if (!Rests(V(first.Item1 * Cell, 0f, first.Item2 * Cell), 0f, radius, tall, out float at)) { Console.WriteLine($"  nobody of {radius} can stand inside the first door {start}"); return floors; }
        floors[first] = at;
        open.Enqueue(first);
        while (open.Count > 0)
        {
            (int x, int z) = open.Dequeue();
            float now = floors[(x, z)];
            foreach ((int a, int b) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) })
            {
                if (floors.ContainsKey((a, b)) || MathF.Abs(a * Cell) > Plan.Size.x / 2f || MathF.Abs(b * Cell) > Plan.Size.z / 2f) continue;
                if (!Rests(V(a * Cell, 0f, b * Cell), now, radius, tall, out float floor)) continue;
                floors[(a, b)] = floor;
                open.Enqueue((a, b));
            }
        }
        return floors;
    }

    static bool Rests(Vector3 at, float now, float radius, float tall, out float floor)
    {
        floor = float.NegativeInfinity;
        foreach (Block b in solids)
        {
            float top = now + Climb + 0.01f, hit = Shot(b, V(at.x, top, at.z), Vector3.down);
            // From inside a block there is no floor.
            if (hit > 0f && hit < 0.8f) floor = MathF.Max(floor, top - hit);
        }
        if (float.IsNegativeInfinity(floor)) return false;
        // A drum of two crossed boxes, close enough to round.
        float half = radius * 0.86f, low = floor + Climb + 0.02f, high = floor + tall;
        Block one = Block.Of("", V(at.x, (low + high) / 2f, at.z), V(half * 2f, high - low, half * 2f), Quaternion.identity);
        foreach (Block b in solids) if (Meets(one, b)) return false;
        return true;
    }

    static partial void Extra() => Hideouts.All();
    static partial void Dress()
    {
        RoomPlaces.Add(Root, Plan);
        // TIP=1: every third loose chair and those with loot lie over, to look at.
        if (Environment.GetEnvironmentVariable("TIP") == null) return;
        var seats = ChairRoom.Seats;
        int[] loose = ChairPlaces.LooseOf(seats), covers = ChairPlaces.CoversOf(seats).Select(c => c.seat).ToArray();
        var falls = ChairPlaces.Falls(seats, Plan);
        for (int i = 0; i < loose.Length; i++)
        {
            if (i % 3 != 0 && !covers.Contains(loose[i])) continue;
            Transform chair = Root.Find("Things").children[loose[i]];
            Vector3 foot = seats[loose[i]].At + falls[i].away * 0.21f;
            Quaternion turn = Quaternion.AngleAxis(falls[i].lean, Vector3.Cross(Vector3.up, falls[i].away));
            chair.localPosition = foot + turn * (chair.localPosition - foot) + Vector3.up * 0.03f;
            chair.localRotation = turn * chair.localRotation;
        }
    }

    static Vector3 Rest(Transform t) => Root.InverseTransformPoint(t.position);

    static partial void Checked(string folder)
    {
        // For castle/Check/Walk: his ground on the solids of this room.
        string Axes(Vector3 v) => $"{v.x:0.00000} {v.y:0.00000} {v.z:0.00000}";
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "rooms-chairs", "solids " + Plan.Name + ".txt"), new[] { "room " + Plan.Name }.Concat(Plan.Solid.Select(b => { Quaternion q = Quaternion.Euler(b.Turn.x, b.Turn.y, b.Turn.z); return string.Join(" ", new[] { b.Middle, b.Size / 2f, q * Vector3.right, q * Vector3.up, q * Vector3.forward }.Select(Axes)); })));
        solids = Plan.Solid.Select(b => Block.Of(b.Name, b.Middle, b.Size, Quaternion.Euler(b.Turn))).ToArray();
        Stash[] stashes = Root.GetComponentsInChildren<Stash>().OrderBy(s => s.Number).ToArray();
        HidePlace[] hides = Root.GetComponentsInChildren<HidePlace>();
        int wrong = 0;
        void Bad(string what) { wrong++; Console.WriteLine("  WRONG " + what); }

        if (tables.TryGetValue(Plan.Name, out string table))
        {
            string[] want = table.Split(' ');
            for (int i = 0; i < 30; i++)
            {
                Stash s = stashes.FirstOrDefault(p => p.Number == i + 1);
                if (s == null) { Bad($"{i + 1:00} is not there"); continue; }
                string is_ = ".ioa"[(int)s.Kind].ToString() + "KMG"[(int)s.Most];
                if (is_ != want[i]) Bad($"{i + 1:00} is {is_}, the plan says {want[i]}");
            }
        }
        if (stashes.Select(s => s.Number).Distinct().Count() != stashes.Length) Bad("a number is there twice");

        var broad = Walk(0.34f, 1.95f);
        var thin = Walk(0.22f, 1.95f);
        Console.WriteLine($"  room to walk: {broad.Count * Cell * Cell:0.0} m2 for everybody, {thin.Count * Cell * Cell:0.0} m2 for the Nerd");
        foreach (var port in Plan.Ports)
            if (!broad.Keys.Any(k => (V(k.Item1 * Cell, 0f, k.Item2 * Cell) - V(port.At.x, 0f, port.At.z)).magnitude < 0.9f)) Bad($"the door at {port.At} cannot be reached");

        // Lids open: that is how loot is laid down and taken.
        var lids = new Dictionary<Transform, (Vector3, Quaternion)>();
        foreach (Stash s in stashes.Where(s => s.Lid != null))
        {
            lids[s.Lid] = (s.Lid.localPosition, s.Lid.localRotation);
            s.Lid.localPosition += s.Lid.localRotation * s.OpenShift;
            s.Lid.localRotation = s.Lid.localRotation * Quaternion.Euler(s.OpenTurn);
        }
        RoomRays open = RoomRays.Of(Root);
        foreach (var lid in lids) (lid.Key.localPosition, lid.Key.localRotation) = lid.Value;

        string Hits(RoomRays rays, Block box, ISet<string> skip)
        {
            float far = box.Half.magnitude;
            for (int i = 0; i < rays.A.Length; i++)
            {
                Vector3 a = rays.A[i], b = a + rays.Ab[i], c = a + rays.Ac[i];
                if (MathF.Min(a.x, MathF.Min(b.x, c.x)) > box.Middle.x + far || MathF.Max(a.x, MathF.Max(b.x, c.x)) < box.Middle.x - far || MathF.Min(a.z, MathF.Min(b.z, c.z)) > box.Middle.z + far || MathF.Max(a.z, MathF.Max(b.z, c.z)) < box.Middle.z - far
                    || MathF.Min(a.y, MathF.Min(b.y, c.y)) > box.Middle.y + far || MathF.Max(a.y, MathF.Max(b.y, c.y)) < box.Middle.y - far) continue;
                if (skip.Contains(rays.Part[i])) continue;
                if (Meets(box, a, b, c)) return rays.Part[i] + $" at {(a + b + c) / 3f}";
            }
            return null;
        }

        (int spots, float least) Seen(Vector3 target, float radius, Dictionary<(int, int), float> floors, float eye, Block? lid = null)
        {
            int n = 0; float least = 99f;
            foreach (var f in floors)
            {
                Vector3 feet = V(f.Key.Item1 * Cell, f.Value, f.Key.Item2 * Cell);
                float flat = V(target.x - feet.x, 0f, target.z - feet.z).magnitude, up = target.y - feet.y;
                if (flat > Reach || up < -0.7f || up > 3f) continue;
                Vector3 from = feet + Vector3.up * eye, way = target - from;
                float far = way.magnitude;
                way /= far;
                if (lid != null) far = MathF.Min(far, Shot(lid.Value, from, way));
                if (solids.Any(b => Shot(b, from, way) < far - 0.15f)) continue;
                n++; least = MathF.Min(least, flat);
            }
            return (n, least);
        }

        // What one clicks are solids as well: the other lids shut, its own open.
        Block Face(Transform lid, Vector3 turn, Vector3 shift)
        {
            BoxCollider box = lid.GetComponent<BoxCollider>();
            Quaternion way = lid.rotation * Quaternion.Euler(turn);
            return Block.Of(lid.name, Rest(lid) + lid.rotation * shift + way * box.center, box.size, way);
        }
        Block[] standing = solids;
        var seats = ChairRoom.Seats;
        int[] loose = ChairPlaces.LooseOf(seats);
        var falls = ChairPlaces.Falls(seats, Plan);
        Console.WriteLine($"  {seats.Length} chairs, {loose.Length} loose; they fall " + string.Join(" ", falls.Select(f => (int)f.lean).GroupBy(l => l / 15 * 15).OrderBy(g => g.Key).Select(g => $"{g.Count()}x{g.Key}+")));
        foreach (Stash s in stashes)
        {
            // The chair above it lies over, as in LooseChairs.
            Block[] bare = standing;
            int cover = Array.FindIndex(loose, i => (seats[i].At - Rest(s.transform)).magnitude < 0.2f);
            if (cover >= 0)
            {
                Vector3 place = seats[loose[cover]].At, foot = place + falls[cover].away * 0.21f;
                Quaternion turn_ = Quaternion.AngleAxis(falls[cover].lean, Vector3.Cross(Vector3.up, falls[cover].away));
                bare = standing.Where(b => b.Name != "Chair" || V(b.Middle.x - place.x, 0f, b.Middle.z - place.z).magnitude > 0.05f).Append(Block.Of("Chair that fell", foot + turn_ * (place + Vector3.up * 0.675f - foot) + Vector3.up * 0.03f, V(0.42f, 0.55f, 0.42f), turn_)).ToArray();
                Console.WriteLine($"  {s.Number:00} lies below a chair that falls {falls[cover].lean:0}");
            }
            solids = bare.Concat(stashes.Where(o => o.Lid != null).Select(o => Face(o.Lid, o == s ? o.OpenTurn : Vector3.zero, o == s ? o.OpenShift : Vector3.zero))).Concat(hides.Where(o => o.Leaf != null).Select(o => Face(o.Leaf, Vector3.zero, Vector3.zero))).ToArray();
            Vector3 at = Rest(s.transform);
            Quaternion turn = s.transform.rotation;
            var none = new HashSet<string>();
            string name = $"{s.Number:00} {s.Kind} {s.Most} {at}";
            float down = open.Shoot(at + Vector3.up * 0.06f, Vector3.down, 3f, out RoomRays.Hit hit) ? hit.Far - 0.06f : 9f;
            if (MathF.Abs(down) > 0.035f) Bad($"{name}: what is below it is {down * 100f:0} cm lower");
            var states = s.Lid != null && s.Kind != StashKind.Inside ? new[] { open, Rays } : new[] { open };
            foreach ((string item, Vector3 size) in items[(int)s.Most])
            {
                Block box = Block.Of(item, at + Vector3.up * (size.y / 2f + 0.0125f), V(size.x - 0.02f, size.y - 0.025f, size.z - 0.02f), turn);
                // What came along with the lid of a drawer is measured closed: the lid carries it.
                RoomRays[] look = s.IsDrawer ? new[] { Rays } : states;
                foreach (RoomRays rays in look) if (Hits(rays, box, none) is string mesh) Bad($"{name}: {item} goes through {mesh}{(rays == Rays ? " (closed)" : "")}");
                foreach (Block b in bare) if (Meets(box, b) && !(s.IsDrawer && b.Name == "Console")) Bad($"{name}: {item} stands in the solid {b.Name} {b.Middle}");
            }
            Vector3 moved = s.IsDrawer ? s.Lid.rotation * s.OpenShift : Vector3.zero, target = at + moved + Vector3.up * (s.Most == global::Size.Small ? 0.03f : s.Most == global::Size.Medium ? 0.12f : 0.4f);
            foreach (float eye in new[] { 1.25f, 1.4f, 1.76f })
            {
                (int n, float least) = Seen(target, 0.34f, broad, eye);
                if (n < 4) Bad($"{name}: from an eye at {eye} it can be taken from {n} places");
            }
            solids = standing;
            if (s.Lid == null) continue;
            BoxCollider solid = s.Lid.GetComponent<BoxCollider>();
            Block face = Block.Of("", Rest(s.Lid) + s.Lid.rotation * solid.center, solid.size, s.Lid.rotation);
            if (Seen(face.Middle, 0.34f, broad, 1.25f, face).spots < 4) Bad($"{name}: its lid cannot be clicked");
        }

        for (int i = 0; i < hides.Length; i++)
        {
            HidePlace h = hides[i];
            Vector3 at = Rest(h.transform);
            (float wide, float tall) = h.Kind == HideKind.Low ? (0.34f, 0.4f) : h.Kind == HideKind.Gap ? (0.22f, 1.9f) : (0.34f, 1.9f);
            Block body = Block.Of("body", at + Vector3.up * (tall / 2f + 0.03f), h.Kind == HideKind.Low ? V(1.0f, tall - 0.06f, 0.4f) : V(wide * 2f - 0.02f, tall - 0.06f, wide * 2f - 0.02f), h.transform.rotation);
            foreach (Block b in solids) if (Meets(body, b)) Bad($"hide {i + 1} {h.Kind} {at}: no room for a body, {b.Name} {b.Middle}");
            Vector3 target = h.Leaf != null ? Rest(h.Leaf) + h.Leaf.rotation * h.Leaf.GetComponent<BoxCollider>().center : at + Vector3.up * (h.Kind == HideKind.Low ? 0.2f : 1f);
            if (Seen(target, 0.34f, h.Kind == HideKind.Gap ? thin : broad, 1.4f).spots < 4) Bad($"hide {i + 1} {h.Kind} {at}: cannot be clicked");
            if (h.Kind == HideKind.Gap && broad.TryGetValue(((int)MathF.Round(at.x / Cell), (int)MathF.Round(at.z / Cell)), out _)) Bad($"hide {i + 1}: everybody fits in the gap");
        }
        Console.WriteLine($"  {stashes.Length} places, {hides.Length} hiding places, {wrong} wrong");
        Above(Path.Combine(folder, "above-" + Plan.Name.ToLower().Replace(' ', '-') + ".png"), stashes, hides, broad, thin);
    }

    static readonly int[][] font =
    {
        new[] { 7, 5, 5, 5, 7 }, new[] { 2, 6, 2, 2, 7 }, new[] { 7, 1, 7, 4, 7 }, new[] { 7, 1, 7, 1, 7 }, new[] { 5, 5, 7, 1, 1 }, new[] { 7, 4, 7, 1, 7 }, new[] { 7, 4, 7, 5, 7 }, new[] { 7, 1, 1, 2, 2 }, new[] { 7, 5, 7, 5, 7 }, new[] { 7, 5, 7, 1, 7 }, new[] { 7, 4, 7, 1, 7 },
    };

    // From above, cut at 2.4 m: +z to the right, +x up.
    static void Above(string file, Stash[] stashes, HidePlace[] hides, Dictionary<(int, int), float> broad, Dictionary<(int, int), float> thin)
    {
        const float scale = 70f, cut = 2.4f;
        float halfZ = Plan.Size.z / 2f + 0.3f, halfX = Plan.Size.x / 2f + 0.3f;
        int w = (int)(halfZ * 2f * scale), h = (int)(halfX * 2f * scale);
        var p = new byte[w * h * 3];
        void Dot(int x, int y, (byte, byte, byte) c) { if (x < 0 || y < 0 || x >= w || y >= h) return; int i = (y * w + x) * 3; (p[i], p[i + 1], p[i + 2]) = c; }
        (int, int) On(Vector3 v) => ((int)((v.z + halfZ) * scale), (int)((halfX - v.x) * scale));
        System.Threading.Tasks.Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                Vector3 from = V(halfX - y / scale, cut, x / scale - halfZ);
                if (!Rays.Shoot(from, Vector3.down, 9f, out RoomRays.Hit hit) || hit.IsBack) { Dot(x, y, (24, 22, 30)); continue; }
                Color c = Rays.Color[hit.Side];
                float light = 0.35f + 0.65f * MathF.Abs(Rays.Normal[hit.Side].y), high = 1f + (cut - hit.Far) * 0.5f;
                byte B(float v) => (byte)(255f * MathF.Pow(Mathf.Clamp01(v * light * high * 3.2f + 0.012f), 1f / 2.2f));
                Dot(x, y, (B(c.r), B(c.g), B(c.b)));
            }
        });
        // Where everybody can stand: a dot each 30 cm; only the Nerd: blue.
        foreach (var f in thin.Keys) if (f.Item1 % 2 == 0 && f.Item2 % 2 == 0) { (int x, int y) = On(V(f.Item1 * Cell, 0f, f.Item2 * Cell)); Dot(x, y, broad.ContainsKey(f) ? ((byte)110, (byte)110, (byte)110) : ((byte)80, (byte)130, (byte)255)); }
        void Number(int x, int y, int n, (byte, byte, byte) c, bool hasS)
        {
            string text = hasS ? n.ToString() : n.ToString("00");
            int left = x - (text.Length + (hasS ? 1 : 0)) * 6;
            var glyphs = new List<int[]>();
            if (hasS) glyphs.Add(font[10]);
            foreach (char d in text) glyphs.Add(font[d - '0']);
            for (int i = -2; i < glyphs.Count * 12 + 1; i++) for (int k = -2; k < 17; k++) Dot(left + i, y - 7 + k, (0, 0, 0));
            for (int g = 0; g < glyphs.Count; g++) for (int r = 0; r < 5; r++) for (int b = 0; b < 3; b++) if ((glyphs[g][r] >> 2 - b & 1) == 1) for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) Dot(left + g * 12 + b * 3 + i, y - 7 + r * 3 + k, c);
        }
        foreach (HidePlace hide in hides)
        {
            (int x, int y) = On(Rest(hide.transform));
            for (int a = 0; a < 360; a++) for (int r = 22; r < 25; r++) Dot(x + (int)(MathF.Cos(a * Mathf.Deg2Rad) * r), y + (int)(MathF.Sin(a * Mathf.Deg2Rad) * r), (255, 60, 60));
            Number(x, y, Array.IndexOf(hides, hide) + 1, (255, 80, 80), true);
        }
        foreach (Stash s in stashes)
        {
            (int x, int y) = On(Rest(s.transform));
            Vector3 size = s.Most == global::Size.Small ? V(.22f, 0f, .1f) : s.Most == global::Size.Medium ? V(.55f, 0f, .4f) : V(.55f, 0f, .55f);
            (byte, byte, byte) c = s.Most == global::Size.Small ? ((byte)255, (byte)230, (byte)90) : s.Most == global::Size.Medium ? ((byte)90, (byte)255, (byte)120) : ((byte)90, (byte)210, (byte)255);
            Vector3[] corner = { V(-1, 0, -1), V(1, 0, -1), V(1, 0, 1), V(-1, 0, 1) };
            for (int i = 0; i < 4; i++)
                for (int k = 0; k <= 60; k++)
                {
                    Vector3 q = Vector3.Lerp(corner[i], corner[(i + 1) % 4], k / 60f);
                    (int a, int b) = On(Rest(s.transform) + s.transform.rotation * Vector3.Scale(q, size / 2f));
                    Dot(a, b, c);
                }
            Number(x, y, s.Number, c, false);
        }
        Save(file, w, h, p);
    }
}

// All shared pieces next to each other before a wall, to look at.
public static class Row
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static RoomPlan Plan = new RoomPlan
    {
        Name = "Row", Size = V(16f, 4f, 6f), Ports = new[] { new RoomPlan.Port("Hall", V(-7f, 0f, 2.5f), 0f) },
        Solid = new[] { new RoomPlan.Box("Floor", V(0f, -0.1f, 0f), V(16f, 0.2f, 6f)), new RoomPlan.Box("Wall", V(0f, 2f, -2.1f), V(16f, 4f, 0.2f)) },
        Lamps = new[] { new RoomPlan.Lamp("A", "#ffd0a0", V(-4f, 2.9f, 1.5f), 12f, 7f), new RoomPlan.Lamp("B", "#ffd0a0", V(4f, 2.9f, 1.5f), 12f, 7f) },
    }.With(Hideouts.Cupboard(V(-6.3f, 0f, -2f), 0f), Hideouts.Curtain(V(-5.2f, 0f, -2f), 0f), Hideouts.StoneBench(V(-3.8f, 0f, -2f), 0f), Hideouts.Chest(1, V(-2.5f, 0f, -2f), 0f), Hideouts.Console(2, 3, V(-1.4f, 0f, -2f), 0f), Hideouts.LowCabinet(4, V(-0.3f, 0f, -2f), 0f),
        Hideouts.ShowCase(5, V(0.75f, 0f, -2f), 0f), Hideouts.WoodenBench(6, V(1.9f, 0f, -2f), 0f), Hideouts.SideTable(7, 8, V(3f, 0f, -2f), 0f), Hideouts.Column(9, V(4f, 0f, -1.6f), 0f), Hideouts.Shelf(10, V(4.9f, 1.4f, -2f), 0f), Hideouts.Bin(11, V(5.7f, 0f, -2f), 0f), Hideouts.Mat(12, V(6.7f, 0f, -1.8f), 0f), Hideouts.Box(13, V(3f, 0f, -0.9f), 20f), Hideouts.FallenChair(14, V(-7.4f, 0f, -2f), 0f));
    public static void Things() { }
    public static void Build()
    {
        var model = new Model("Row");
        var s = new Sculpt();
        Paint grey = Paint.Of("#6a625a", 0.1f);
        Stonework.Flat(s, grey, Vector3.up, V(-8f, 0f, -2f), V(8f, 0f, -2f), V(8f, 0f, 3f), V(-8f, 0f, 3f));
        Stonework.Flat(s, grey, Vector3.forward, V(-8f, 0f, -2f), V(8f, 0f, -2f), V(8f, 4f, -2f), V(-8f, 4f, -2f));
        model.Part("Shell", null, Vector3.zero, s);
        model.Save();
    }
}

public static partial class Tool
{
    // Of every thing: how large it is, in its own axes.
    public static void Sizes()
    {
        foreach (Transform t in Root.Find("Things").children.GroupBy(t => t.name).Select(g => g.First()))
        {
            Vector3 a = Vector3.positiveInfinity, b = Vector3.negativeInfinity;
            foreach (MeshFilter m in t.GetComponentsInChildren<MeshFilter>()) foreach (Vector3 p in m.sharedMesh.points) { Vector3 q = t.InverseTransformPoint(m.transform.TransformPoint(p)); a = Vector3.Min(a, q); b = Vector3.Max(b, q); }
            Console.WriteLine($"  {t.name}: {a} to {b}  parts {string.Join(", ", t.GetComponentsInChildren<Transform>().Skip(1).Take(8).Select(c => c.name))}");
        }
    }
}
