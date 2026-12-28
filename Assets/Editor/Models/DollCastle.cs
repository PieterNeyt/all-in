using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;
using Object = UnityEngine.Object;

// The castle as a dollhouse: every real room side by side, sawn off at one height, with the ceilings and the roofs in one lid. True metres.
// Here is where the rooms stand and what is taken from them; DollWood makes what the carpenter added.
public static partial class DollCastle
{
    public const string Name = "Doll castle";
    const string DrugRoom = "Drug room";
    const float RimHigh = 4.6f, HallRim = 8.4f, Board = -0.6f, Shallow = 0.3f;

    // Open: where the walls of the room itself stop and bare wood goes on. Eaves: how high it is below its roof. Corners: the inner faces of the walls.
    class Part
    {
        public int Number, Most;
        public string Room;
        public Vector3 At;
        public float Turn, Rim = RimHigh, Open, Eaves, Roof;
        public Rect Foot;
        public Vector2[] Corners;
        public string Slate;
        public Transform Source;

        // Where it stands in the castle.
        public Rect Stands
        {
            get
            {
                Vector3[] at = Array.ConvertAll(Square(Foot), p => At + Quaternion.Euler(0f, Turn, 0f) * V(p.x, 0f, p.y));
                return Rect.MinMaxRect(at.Min(p => p.x), at.Min(p => p.z), at.Max(p => p.x), at.Max(p => p.z));
            }
        }
    }

    static Rect Around(float x, float z) => new Rect(-x / 2f, -z / 2f, x, z);

    // Half sizes, and how much is cut off the two front and the two back corners.
    static Vector2[] Cut(float x, float z, Vector2 front = default, Vector2 back = default)
    {
        var all = new List<Vector2>();
        void Add(float px, float pz) { if (all.Count == 0 || (all[all.Count - 1] - H(px, pz)).sqrMagnitude > 1e-6f) all.Add(H(px, pz)); }
        Add(-x, -z + front.y);
        Add(-x + front.x, -z);
        Add(x - front.x, -z);
        Add(x, -z + front.y);
        Add(x, z - back.y);
        Add(x - back.x, z);
        Add(-x + back.x, z);
        Add(-x, z - back.y);
        return all.ToArray();
    }

    static Part[] Parts() => new[]
    {
        new Part { Number = NightRing.Hall, At = V(0f, 0f, -13.5f), Foot = Rect.MinMaxRect(-13.5f, -0.5f, 13.5f, 27.5f), Corners = new[] { H(-13f, 0f), H(13f, 0f), H(13f, 19f), H(8f, 27f), H(-8f, 27f), H(-13f, 19f) }, Rim = HallRim, Open = HallRim, Eaves = 14.6f, Roof = 8f, Most = 26000, Slate = "#4b2f2b" },
        new Part { Number = NightRing.Bedroom, Room = "Bedroom", At = V(-18.5f, 0f, -6f), Turn = -90f, Foot = Around(12f, 10f), Corners = Cut(5.5f, 4.5f, default, H(0.9f, 0.9f)), Open = 4.2f, Eaves = 6.3f, Roof = 3.4f, Most = 13000, Slate = "#56332c" },
        new Part { Number = 2, Room = "Arched corridor", At = V(-16f, 0f, -24f), Foot = Around(5f, 20f), Corners = Cut(2.02f, 9.52f), Open = 3.3f, Eaves = 6.2f, Roof = 2.6f, Most = 4500, Slate = "#3d3a44" },
        new Part { Number = 3, Room = "Library", At = V(22.5f, 0f, -22.7f), Foot = Around(18f, 18f), Corners = Cut(8.52f, 8.52f, H(4.98f, 4.98f), H(4.98f, 4.98f)), Open = 4.05f, Eaves = 8.6f, Roof = 5f, Most = 10000, Slate = "#3a4a48" },
        new Part { Number = NightRing.Shrinking, Room = "Shrinking corridor", At = V(-25f, 0f, -24f), Foot = Around(6.2f, 18f), Corners = Cut(2.6f, 8.5f), Open = 2.3f, Eaves = 6f, Roof = 2.8f, Most = 6000, Slate = "#3c4650" },
        new Part { Number = 5, Room = "BathHouse", At = V(-10f, 0f, 20f), Foot = Around(16f, 12f), Corners = Cut(7.5f, 5.5f, H(2f, 2f)), Open = 3.9f, Eaves = 7.4f, Roof = 3.6f, Most = 6000, Slate = "#47524a" },
        new Part { Number = 6, Room = "Chair room", At = V(5f, 0f, 22f), Foot = Around(14f, 16f), Corners = Cut(6.5f, 7.5f, default, H(3.1f, 3.3f)), Open = 4.55f, Eaves = 8.2f, Roof = 3.8f, Most = 13000, Slate = "#4a3040" },
        new Part { Number = NightRing.Clock, Room = "Clock room", At = V(20f, 0f, 26f), Foot = Around(15f, 15f), Corners = Cut(7f, 7f, H(4.1f, 4.1f), H(4.1f, 4.1f)), Open = 4.2f, Eaves = 14.6f, Roof = 5f, Most = 12000, Slate = "#5a3a26" },
        new Part { Number = 9, Room = "Portrait gallery", At = V(-27.5f, 0f, -1.7f), Foot = Around(8f, 24f), Corners = Cut(3.5f, 11.5f, H(1.15f, 2.5f), H(1.15f, 2.5f)), Open = 4.55f, Eaves = 8.8f, Roof = 3.2f, Most = 7000, Slate = "#542a2e" },
        new Part { Number = NightRing.Crypt, Room = "Crypt", At = V(-24.7f, 0f, 19.7f), Turn = 90f, Foot = Around(15.4f, 12.6f), Corners = Cut(7.2f, 5.8f), Open = 2.4f, Eaves = 4.9f, Roof = 3.4f, Most = 5500, Slate = "#35383a" },
        new Part { Number = 11, Room = DrugRoom, At = V(-18.5f, 0f, 6f), Turn = -90f, Foot = Around(12f, 10f), Corners = Cut(5.5f, 4.5f), Open = 2.5f, Eaves = 5f, Roof = 3.4f, Most = 24000, Slate = "#4a3326" },
        new Part
        {
            Number = NightRing.Dining, Room = "Dining hall", At = V(22.5f, 0f, 2.3f), Foot = Around(18f, 32f), Open = 4.55f, Eaves = 9f, Roof = 5.2f, Most = 12500, Slate = "#50302a",
            Corners = new[] { H(-5f, -15.5f), H(5f, -15.5f), H(8.5f, -12f), H(8.5f, 8.6f), H(4.5f, 12.6f), H(3.1f, 12.6f), H(2.7f, 14.2f), H(1.4f, 15.4f), H(-1.4f, 15.4f), H(-2.7f, 14.2f), H(-3.1f, 12.6f), H(-4.5f, 12.6f), H(-8.5f, 8.6f), H(-8.5f, -12f) },
        },
    };

    static readonly string[] Overhead = { "Vault", "Ceiling", "Dome", "Hull", "Frames", "Beam head", "Skylights", "Chandelier", "Drug hood", "Pendulum" }, Nowhere = { "Dust", "Night", "Shadow", "Dirt", "Footprints" }, OfShell = { "Shell", "Ports" };

    // Whoever stands under the gallery of the hall loses that too.
    public const float UnderGallery = 4.7f;

    // Where the walls of a room end and its ceiling begins.
    public static float OpenOf(int number) => Array.Find(Parts(), p => p.Number == number).Open;

    [MenuItem("Hotel/Models/Doll castle")]
    public static string Build()
    {
        Part[] parts = Parts();
        for (int i = 0; i < parts.Length; i++)
            for (int k = 0; k < i; k++)
                if (Overlap(parts[i].Stands, parts[k].Stands)) throw new InvalidOperationException($"Room {parts[i].Number} stands in room {parts[k].Number}.");
        var root = new GameObject(Name);
        Transform lid = DollMesh.Joint("Lid", root.transform);
        var report = new List<string>();
        try
        {
            foreach (Part part in parts) report.Add(Take(part, parts, root.transform, lid));
        }
        finally
        {
            foreach (Part part in parts) if (part.Source != null) Object.DestroyImmediate(part.Source.gameObject);
        }
        DollMesh.Show("Ground", root.transform, DollMesh.Made("Ground", Ground()));
        DollMesh.Show("Towers", lid, DollMesh.Made("Towers", Towers()));
        GameObject saved = DollMesh.Save(root);
        report.Add($"{saved.GetComponentsInChildren<MeshRenderer>(true).Length} renderers, {saved.GetComponentsInChildren<MeshFilter>(true).Sum(f => (long)f.sharedMesh.GetIndexCount(0) / 3):N0} triangles");
        return string.Join("\n", report);
    }

    static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;

    static Transform Load(Part part)
    {
        if (part.Room == null)
        {
            Transform hall = new GameObject("Whole hall").transform;
            HallScene.Furnish(hall, false);
            return hall;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{part.Room}.prefab");
        if (prefab == null && part.Room == DrugRoom) return EmptyRoom(part);
        return ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
    }

    // Keeps the place free until the drug room is there.
    static Transform EmptyRoom(Part part)
    {
        Transform room = new GameObject("Drug room to be").transform;
        var s = new Sculpt();
        s.Prism(Stone, V(0f, -0.1f, 0f), H(5.5f, 4.5f), V(0f, 0f, 0f), H(5.5f, 4.5f));
        foreach (float side in Sides)
        {
            s.Prism(Stone, V(side * 5.6f, 0f, 0f), H(0.1f, 4.6f), V(side * 5.6f, part.Open, 0f), H(0.1f, 4.6f));
            s.Prism(Stone, V(0f, 0f, side * 4.6f), H(5.6f, 0.1f), V(0f, part.Open, side * 4.6f), H(5.6f, 0.1f));
        }
        DollMesh.Show("Walls", DollMesh.Joint("Shell", room), s.ToMesh("Walls"));
        var table = new Sculpt();
        table.Prism(Oak, V(0.3f, 0.75f, 0.3f), H(1.2f, 0.5f), V(0.3f, 0.85f, 0.3f), H(1.2f, 0.5f));
        DollMesh.Show("Table", DollMesh.Joint("Things", room), table.ToMesh("Table"));
        return room;
    }

    static string Take(Part part, Part[] all, Transform castle, Transform lid)
    {
        Transform source = part.Source = Load(part), room = DollMesh.Joint("Room " + part.Number, castle, part.At, part.Turn);
        source.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        MeshPile walls = new MeshPile(), things = new MeshPile(), flames = new MeshPile();
        foreach (MeshRenderer look in source.GetComponentsInChildren<MeshRenderer>())
        {
            Mesh mesh = look.GetComponent<MeshFilter>().sharedMesh;
            if (!look.enabled || mesh == null || look.shadowCastingMode == ShadowCastingMode.ShadowsOnly || Nowhere.Contains(look.name) || part.Room == null && (look.name == "Stairs" || look.name == "Floor") || Belongs(look.transform, n => n.StartsWith("Cobweb"))) continue;
            Matrix4x4 to = look.transform.localToWorldMatrix;
            Bounds size = look.bounds;
            bool isShell = part.Room == null ? Belongs(look.transform, n => n == "Hall") : Belongs(look.transform, OfShell.Contains), isOver = size.min.y > part.Open - 0.4f || Belongs(look.transform, Overhead.Contains);
            if (size.size.magnitude < 0.25f)
            {
                // A flame would be less than a pixel, so it burns twice as large.
                if (!isOver && DollMesh.Channel(mesh, 0).Any(s => s.z > 0.8f)) flames.Add(mesh, 9, to * Matrix4x4.TRS(-mesh.bounds.center, Quaternion.identity, Vector3.one * 2f));
                continue;
            }
            int lod = part.Room == DrugRoom || isShell ? 1 : 2;
            if (!isOver) (isShell ? walls : things).Add(mesh, lod, to);
        }
        walls.Cut(new Bounds(V(0f, part.Open + 50f, 0f), Vector3.one * 100f), Matrix4x4.identity);
        things.Cut(new Bounds(V(0f, part.Rim + 50f, 0f), Vector3.one * 100f), Matrix4x4.identity);

        Lamp[] lamps = Lamp.Of(source, part.Foot);
        Transform own = DollMesh.Joint("Above " + part.Number, lid, part.At, part.Turn);
        // Nobody can look at them from below, except where the finale begins.
        Mesh From(MeshPile pile, string name) => part.Room == DrugRoom ? pile.Raw(name) : DollMesh.Without(pile.Raw(name), normal => normal.y < -0.3f);
        Mesh furniture = Lighted(From(things, "Things"), lamps, part.Most * 6 / 10), stone = Lighted(From(walls, "Walls"), lamps, part.Most - (int)furniture.GetIndexCount(0) / 3);
        Paint wall = Average(stone);
        Lift(stone, wall);
        Mesh wood = Wood(part, all, wall).ToMesh("Wood");
        DollMesh.Show("Walls", room, part.Room == null ? DollMesh.Joined("Walls", stone, Painted(Floors().ToMesh("Floors"), lamps)) : DollMesh.Joined("Walls", stone));
        DollMesh.Show("Wood", room, DollMesh.Joined("Wood", wood));
        // Around the real room, where that is sawn off: only for the room in which the finale begins.
        DollMesh.Show("Cap", room, DollMesh.Joined("Cap", Cap(part, all, part.Open).ToMesh("Cap"))).gameObject.SetActive(false);
        if (part.Room == null) DollMesh.Show("Low cap", room, DollMesh.Joined("Low cap", Cap(part, all, UnderGallery).ToMesh("Low cap"))).gameObject.SetActive(false);
        DollMesh.Show("Things", room, DollMesh.Joined("Things", furniture, flames.Raw("Flames")));
        Mesh roof = Roof(part, all).ToMesh("Roof");
        DollMesh.Show("Roof", own, DollMesh.Joined("Roof", roof));
        DollMesh.Show("Inside", own, DollMesh.Joined("Inside", Inside(part).ToMesh("Inside")));
        return $"Room {part.Number}: " + string.Join(", ", room.GetComponentsInChildren<MeshFilter>().Concat(own.GetComponentsInChildren<MeshFilter>()).Select(f => $"{f.name} {f.sharedMesh.GetIndexCount(0) / 3:N0}"));
    }

    // What the walls look like from far away.
    static Paint Average(Mesh stone)
    {
        Vector3[] normals = stone.normals;
        Color[] colors = stone.colors;
        List<Vector4> surfaces = DollMesh.Channel(stone, 0);
        int[] upright = Enumerable.Range(0, normals.Length).Where(i => Mathf.Abs(normals[i].y) < 0.3f).ToArray();
        Color sum = upright.Aggregate(Color.clear, (all, i) => all + colors[i]) / upright.Length;
        return Paint.Of("#" + ColorUtility.ToHtmlStringRGB((sum * 0.8f).gamma), 0.05f, 0f, upright.Average(i => surfaces[i].z));
    }

    // Gaps between the stones that lost their depth would be black holes.
    static void Lift(Mesh stone, Paint wall)
    {
        Color[] colors = stone.colors;
        Vector3[] normals = stone.normals;
        List<Vector4> surfaces = DollMesh.Channel(stone, 0);
        Color even = wall.Color.linear;
        for (int i = 0; i < colors.Length; i++)
        {
            Vector4 surface = surfaces[i];
            if (Mathf.Abs(normals[i].y) > 0.5f || surface.y > 0.2f || colors[i].maxColorComponent * surface.z > 0.35f * even.maxColorComponent * wall.Glow) continue;
            colors[i] = even * 0.7f;
            surfaces[i] = new Vector4(surface.x, surface.y, wall.Glow, surface.w);
        }
        stone.SetColors(colors);
        stone.SetUVs(0, surfaces);
    }

    static bool Belongs(Transform part, Func<string, bool> isIt)
    {
        for (Transform t = part; t != null; t = t.parent) if (isIt(t.name)) return true;
        return false;
    }

    // A lamp of the real room. Bright is one over the light that most of the room gets, so that no room is darker than another.
    readonly struct Lamp
    {
        readonly Vector3 at, way, color;
        readonly float range, cone;

        Lamp(Light light, float bright)
        {
            Color c = light.color.linear;
            (at, way, color) = (light.transform.position, light.transform.forward, V(c.r, c.g, c.b) * light.intensity * bright);
            (range, cone) = (light.range, light.type == LightType.Spot ? Mathf.Cos(light.spotAngle * 0.5f * Mathf.Deg2Rad) : -2f);
        }

        public Vector3 On(Vector3 point, Vector3 normal)
        {
            Vector3 to = at - point;
            float far = Mathf.Max(0.01f, to.magnitude), edge = Mathf.Clamp01(1f - Mathf.Pow(far / range, 4f)), facing = Mathf.Clamp01(0.3f + 0.7f * Vector3.Dot(normal, to / far)), inside = Mathf.Clamp01((Vector3.Dot(way, -to / far) - cone) * 5f);
            return color * (edge * edge * facing * inside / (far * far + 0.6f));
        }

        public static Lamp[] Of(Transform room, Rect foot)
        {
            Light[] lights = room.GetComponentsInChildren<Light>().Where(l => l.type != LightType.Directional && l.intensity > 0f).ToArray();
            Lamp[] plain = Array.ConvertAll(lights, l => new Lamp(l, 1f));
            float[] light = Enumerable.Range(0, 400).Select(i => Most(Sum(plain, V(foot.xMin + foot.width * (i % 20 + 0.5f) / 20f, 0.4f, foot.yMin + foot.height * (i / 20 + 0.5f) / 20f), Vector3.up))).OrderBy(v => v).ToArray();
            return Array.ConvertAll(lights, l => new Lamp(l, 1f / light[280]));
        }
    }

    static Vector3 Sum(Lamp[] lamps, Vector3 point, Vector3 normal) => lamps.Aggregate(Vector3.zero, (sum, lamp) => sum + lamp.On(point, normal));

    static float Most(Vector3 v) => Mathf.Max(1e-4f, v.x, v.y, v.z);

    // The light of the lamps of the room, painted on: real ones would cost as much as the whole castle. And as on every dollhouse the colours are a little too bright.
    static Mesh Lighted(Mesh raw, Lamp[] lamps, int most) => DollMesh.Slimmed(Painted(DollMesh.Fine(DollMesh.Evened(raw, 1.2f), 0.9f), lamps), most, 0.1f, 2f);

    static Mesh Painted(Mesh fine, Lamp[] lamps)
    {
        Vector3[] points = fine.vertices, normals = fine.normals;
        Color[] colors = fine.colors;
        List<Vector4> surfaces = DollMesh.Channel(fine, 0), seconds = DollMesh.Channel(fine, 2);
        for (int i = 0; i < points.Length; i++)
        {
            Vector4 surface = surfaces[i];
            if (surface.z < 0.5f)
            {
                Vector3 light = Sum(lamps, points[i], normals[i]) + V(0.24f, 0.17f, 0.11f);
                float much = Most(light), glow = 1.5f * much / (0.9f + much);
                Color own = colors[i] * Mathf.Pow(Mathf.Max(0.004f, colors[i].maxColorComponent), -0.3f);
                Vector3 tint = Vector3.Lerp(Vector3.one, light / much, 0.5f * Mathf.Clamp01(glow));
                colors[i] = new Color(own.r * tint.x, own.g * tint.y, own.b * tint.z, colors[i].a);
                surfaces[i] = new Vector4(surface.x * 0.6f, surface.y, glow, surface.w);
            }
            // Stains that are right for a floor under your feet are spots on a floor as small as this.
            seconds[i] = Vector4.Lerp(seconds[i], new Vector4(colors[i].r, colors[i].g, colors[i].b, seconds[i].w), 0.65f);
            // The table lies right below the bath.
            if (points[i].y < 0f) points[i].y *= Shallow;
        }
        fine.SetVertices(points);
        fine.SetColors(colors);
        fine.SetUVs(0, surfaces);
        fine.SetUVs(2, seconds);
        return fine;
    }
}
