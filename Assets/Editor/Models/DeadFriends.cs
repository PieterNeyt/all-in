using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using static Stonework;

// Whoever died, once on his back on the floor and once limp over a shoulder. His own model, in one mesh, with what the last blow did to his chest.
// Origin of what lies: on the floor below his middle, the head at -z. Origin of what is carried: on the shoulder, the legs at +z before whoever carries him.
public static class DeadFriends
{
    const string Loose = "Dead friend loose";
    const int HeadMost = 5000, RestMost = 9000, TakenMost = 3600;
    // Of the chest: how high on the trunk the wound is, how large, and how far the blood got into the clothes.
    const float WoundAt = 0.68f, Wide = 0.062f, Soaks = 0.17f, PoolWide = 0.46f;

    static readonly Paint Flesh = Paint.Of("#5a1311", 0.7f).With(Pattern.Meat, "#1d0506", 1f), Deep = Paint.Of("#0d0202", 0.6f), Rib = Paint.Of("#a3916f", 0.3f), Torn = Paint.Of("#1c0d0c", 0.2f).With(Pattern.Cloth, "#080303", 3f), Tongue = Paint.Of("#6b3038", 0.5f);

    // In the order of Speaker.
    static readonly Person[] Living = { People.Friends[1], People.Friends[0], People.Friends[2], People.Friends[3] };

    public static Paint HairOf(int who) => Living[who].Hair;

    [MenuItem("Hotel/Models/Dead friends")]
    static void MakeAll() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 40000))));

    public static GameObject[] All() => Enumerable.Range(0, Living.Length).Select(Build).ToArray();

    static GameObject Build(int who)
    {
        Person friend = Living[who];
        GameObject made = People.Build(friend.But(p => (p.Name, p.Rested, p.Smile, p.LidsOpen, p.Skin, p.Shirt, p.Pants) = (Loose, 0.3f, -0.35f, who % 2 == 0 ? -58f : 6f, friend.Skin.Stained("#8d8a80", 0.5f), friend.Shirt.Times(0.85f), friend.Pants.Times(0.85f))));
        try
        {
            var root = new GameObject(Goods.Of(Goods.BodyOf(who)).Name);
            var look = root.AddComponent<BodyLook>();
            GameObject lying = Lying(made, who, root.transform), carried = Carried(made, root.transform);
            Bounds hangs = carried.GetComponent<MeshFilter>().sharedMesh.bounds;
            (look.Lying, look.Carried, look.Half, look.Low) = (lying, carried, hangs.extents.x * 0.7f, -hangs.min.y);
            look.Legs = Front(carried.GetComponent<MeshFilter>().sharedMesh, -0.3f);
            look.Torn = new[] { lying, carried }.Select(l => l.transform.Find("Torn").gameObject).ToArray();
            (look.Who, look.Headless) = (who, root.transform.Find("Headless").gameObject);
            carried.SetActive(false);
            return DollMesh.Save(root);
        }
        finally
        {
            AssetDatabase.DeleteAsset($"{Model.Folder}/{Loose}.prefab");
            AssetDatabase.DeleteAsset($"{Model.Folder}/{Loose} meshes.asset");
        }
    }

    // Where a hand lies on the legs, this high: the point furthest to the front.
    static Vector3 Front(Mesh mesh, float high) => mesh.vertices.Where(p => Mathf.Abs(p.y - high) < 0.05f).OrderByDescending(p => p.z).First();

    // ---- Lying

    static GameObject Lying(GameObject made, int who, Transform root) => Posed(made, person =>
    {
        // Nobody falls the same way: which arm is thrown up and which knee fell aside.
        float up = who % 2 == 0 ? 1f : -1f, knee = who < 2 ? 1f : -1f;
        Transform body = Named(person, "Body"), head = Named(person, "Head");
        Aim(body, Vector3.forward, Vector3.up);
        body.position += Vector3.up * (0.004f - Lowest(Points(body, false), body, body.rotation));
        Vector3 nods = Quaternion.Euler(0f, up * 12f, 0f) * Vector3.back;
        Aim(head, -nods, Quaternion.AngleAxis(up * 48f, Vector3.back) * Vector3.up);
        Settle(head, nods, true);
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            bool isUp = side == up, isBent = side == knee;
            Limb(person, "Upper arm" + which, "Lower arm" + which, "Hand" + which, side, isUp ? 128f : 38f + who * 6f, isUp ? 172f : 62f + who * 8f, 80f, 0f);
            Limb(person, "Upper leg" + which, "Lower leg" + which, "Foot" + which, side, isBent ? 40f : 9f + who * 2f, isBent ? -34f : 6f, isBent ? 82f : 38f, 28f);
        }
    }, person =>
    {
        Transform body = Named(person, "Body");
        Mesh mesh = Joined(person, "Lying");
        Vector3 middle = new Vector3(mesh.bounds.center.x, 0f, mesh.bounds.center.z);
        Matrix4x4 to = Matrix4x4.Translate(-middle) * body.localToWorldMatrix;
        GameObject lying = DollMesh.Show("Lying", root, Moved(mesh, Matrix4x4.Translate(-middle))).gameObject;
        var chest = new Chest(body, true);
        Vector2 at = H(0.035f * (who % 2 == 0 ? -1f : 1f), chest.High * WoundAt);
        DollMesh.Show("Torn", lying.transform, Moved(Wound(chest, at, true), to));
        Film("Soaked", lying.transform, Moved(Soaked(chest, at), to));
        Vector3 below = to.MultiplyPoint3x4(chest.On(at));
        Film("Pool", lying.transform, Pool(V(below.x + 0.1f, 0f, below.z), who));
        DollMesh.Show("Headless", root, Moved(Beheaded(person), Matrix4x4.Translate(-middle))).gameObject.SetActive(false);
        Taken(person, root);
        return lying;
    });

    // A limb flat on the floor. The angles go from the feet outwards: 0 is down along the body, 90 straight aside and 180 past the head. Rolls: how far its front fell outwards.
    static void Limb(Transform person, string upper, string lower, string end, float side, float first, float second, float rolls, float points)
    {
        Vector3 Way(float angle) => Quaternion.Euler(0f, side * angle, 0f) * Vector3.forward;
        Vector3 a = Way(first), b = Way(second);
        Transform top = Named(person, upper), joint = Named(person, lower), tip = Named(person, end);
        Aim(top, a, Quaternion.AngleAxis(-side * rolls, a) * Vector3.up);
        Settle(top, a, false);
        Aim(joint, b, Quaternion.AngleAxis(-side * rolls, b) * Vector3.up);
        tip.localRotation = Quaternion.Euler(points, 0f, 0f);
        Settle(joint, b, true);
    }

    // The limb below a joint goes along this way, with its front to that side.
    static void Aim(Transform joint, Vector3 way, Vector3 front) => joint.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(front, way), -way);

    // Lets it sink until its lowest point is on the floor, or as far as a joint gives.
    static void Settle(Transform joint, Vector3 way, bool isWhole)
    {
        Vector3[] points = Points(joint, isWhole);
        Vector3 hinge = Vector3.Cross(Vector3.up, way).normalized;
        Quaternion from = joint.rotation, best = from;
        float least = float.PositiveInfinity;
        for (float angle = -36f; angle <= 36f; angle += 1.5f)
        {
            Quaternion turn = Quaternion.AngleAxis(angle, hinge) * from;
            float off = Mathf.Abs(Lowest(points, joint, turn) - 0.003f);
            if (off < least) (least, best) = (off, turn);
        }
        joint.rotation = best;
    }

    // Of the part on this joint, or also of all that hangs on it, seen from the joint before it turns.
    static Vector3[] Points(Transform joint, bool isWhole)
    {
        Quaternion back = Quaternion.Inverse(joint.rotation);
        return (isWhole ? joint.GetComponentsInChildren<MeshFilter>() : joint.GetComponents<MeshFilter>()).SelectMany(f => f.sharedMesh.vertices.Select(p => back * (f.transform.TransformPoint(p) - joint.position))).ToArray();
    }

    static float Lowest(Vector3[] points, Transform joint, Quaternion turn)
    {
        float low = float.PositiveInfinity;
        foreach (Vector3 point in points) low = Mathf.Min(low, (turn * point).y);
        return joint.position.y + low;
    }

    // ---- Carried

    static GameObject Carried(GameObject made, Transform root) => Posed(made, person =>
    {
        // Straight down, or so much ahead of that.
        Vector3 Hangs(float ahead, float aside = 0f) => V(aside, -Mathf.Cos(ahead * Mathf.Deg2Rad), Mathf.Sin(ahead * Mathf.Deg2Rad));
        Transform body = Named(person, "Body"), head = Named(person, "Head");
        // His hips are the highest, his chest is against the back below.
        Vector3 trunk = Hangs(-38f), nape = Hangs(-14f, 0.12f);
        Aim(body, -trunk, Vector3.down + Vector3.forward);
        body.position = V(0f, 0.09f, -0.05f);
        Aim(head, -nape, V(0.35f, 0f, 1f));
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            // He looks the other way, so his right is on the left.
            void Part(string joint, Vector3 way, Vector3 front) => Aim(Named(person, joint + which), way, front);
            Part("Upper arm", Hangs(-4f, -side * 0.1f), Vector3.forward);
            Part("Lower arm", Hangs(3f + side * 5f, side * 0.06f), Vector3.forward);
            Part("Hand", Hangs(-10f), Vector3.forward);
            Part("Upper leg", Hangs(24f, -side * 0.07f), V(-side * 0.2f, -0.4f, -1f));
            Part("Lower leg", Hangs(34f + side * 5f, 0f), V(-side * 0.2f, -0.4f, -1f));
            Named(person, "Foot" + which).localRotation = Quaternion.Euler(34f, 0f, 0f);
        }
    }, person =>
    {
        Transform body = Named(person, "Body");
        GameObject carried = DollMesh.Show("Carried", root, Joined(person, "Carried")).gameObject;
        // It went right through him.
        var back = new Chest(body, false);
        Vector2 at = H(0f, back.High * WoundAt);
        DollMesh.Show("Torn", carried.transform, Moved(Wound(back, at, false), body.localToWorldMatrix));
        Film("Soaked", carried.transform, Moved(Soaked(back, at), body.localToWorldMatrix));
        return carried;
    });

    // ---- The wound

    // The front or the back of the trunk, as heights above its own middle plane.
    class Chest
    {
        const float Near = 0.022f;
        readonly Dictionary<(int, int), List<Vector3>> cells = new Dictionary<(int, int), List<Vector3>>();
        readonly float way;
        public readonly float High;

        public Chest(Transform body, bool isFront)
        {
            way = isFront ? 1f : -1f;
            Mesh mesh = body.GetComponent<MeshFilter>().sharedMesh;
            High = mesh.bounds.max.y;
            foreach (Vector3 point in mesh.vertices)
            {
                if (point.z * way < 0f) continue;
                var cell = (Mathf.RoundToInt(point.x / Near), Mathf.RoundToInt(point.y / Near));
                if (!cells.TryGetValue(cell, out List<Vector3> there)) cells.Add(cell, there = new List<Vector3>());
                there.Add(point);
            }
        }

        // The outermost layer around it; false beside him.
        bool Finds(Vector2 at, out float high)
        {
            (int x, int y) = (Mathf.RoundToInt(at.x / Near), Mathf.RoundToInt(at.y / Near));
            float sum = 0f, weight = 0f;
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    if (!cells.TryGetValue((x + i, y + k), out List<Vector3> there)) continue;
                    float most = there.Max(p => p.z * way), near = 1f / (0.2f + (at - H((x + i) * Near, (y + k) * Near)).sqrMagnitude / (Near * Near));
                    (sum, weight) = (sum + most * near, weight + near);
                }
            high = weight > 0f ? sum / weight : 0f;
            return weight > 0f;
        }

        public bool Has(Vector2 at) => Finds(at, out _);

        // Above: how far it stands out of him.
        public Vector3 On(Vector2 at, float above = 0f)
        {
            Finds(at, out float high);
            return V(at.x, at.y, (high + above) * way);
        }

        public Vector3 Normal(Vector2 at)
        {
            float Slope(Vector2 step) => Finds(at + step, out float a) && Finds(at - step, out float b) ? (a - b) / (2f * step.magnitude) : 0f;
            Vector3 normal = V(-Slope(H(Near, 0f)), -Slope(H(0f, Near)), 1f).normalized;
            return V(normal.x, normal.y, normal.z * way);
        }
    }

    // Open flesh around a dark hole, rags of the shirt that stand away from it, and in front the ends of three ribs.
    static Mesh Wound(Chest chest, Vector2 at, bool isEntry)
    {
        const int around = 26;
        float wide = isEntry ? Wide : Wide * 0.72f;
        var s = new Sculpt();
        float Edge(float angle) => wide * (1f + 0.22f * Mathf.Sin(angle * 3f + 1f) + 0.13f * Mathf.Sin(angle * 7f + 2f));
        Vector2 Place(float angle, float part) => at + H(Mathf.Cos(angle), Mathf.Sin(angle) * 1.35f) * (Edge(angle) * part);
        // From the shirt inwards: a swollen rim, then flesh, then nothing.
        (float part, float above, Paint paint)[] rings = { (1.25f, 0f, Torn), (1.02f, 0.009f, Flesh), (0.78f, 0.011f, Flesh), (0.55f, 0.004f, Flesh), (0.42f, 0.002f, Deep), (0.02f, 0.001f, Deep) };
        var index = new int[rings.Length, around];
        for (int r = 0; r < rings.Length; r++)
            for (int i = 0; i < around; i++)
            {
                float angle = i * 2f * Mathf.PI / around, lump = 0.004f * Mathf.Sin(i * 2.7f + r * 1.9f);
                Vector2 place = Place(angle, rings[r].part);
                Vector3 lean = V(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (r < 2 ? 0.7f : -0.6f);
                index[r, i] = s.Add(chest.On(place, 0.005f + rings[r].above + (r is 1 or 2 ? lump : 0f)), (chest.Normal(place) + lean).normalized, rings[r].paint);
            }
        for (int r = 0; r < rings.Length - 1; r++)
            for (int i = 0; i < around; i++)
            {
                int next = (i + 1) % around;
                s.BothSides(index[r, i], index[r, next], index[r + 1, next]);
                s.BothSides(index[r, i], index[r + 1, next], index[r + 1, i]);
            }
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 0.7f + 0.2f;
            Vector2 a = Place(angle - 0.17f, 1.12f), b = Place(angle + 0.17f, 1.12f), tip = Place(angle + 0.1f, 1.55f + 0.2f * (i % 3));
            Vector3 normal = chest.Normal(a);
            int first = s.Add(chest.On(a, 0.009f), normal, Torn);
            s.Add(chest.On(b, 0.009f), normal, Torn);
            s.Add(chest.On(tip, 0.017f + 0.004f * (i % 2)), normal, Torn);
            s.BothSides(first, first + 1, first + 2);
        }
        for (int i = 0; isEntry && i < 3; i++)
        {
            float up = (i - 1f) * wide * 0.62f, side = i % 2 == 0 ? 1f : -1f;
            Vector2 from = at + H(side * wide * 0.85f, up), to = at + H(side * wide * (0.18f + 0.12f * i), up - 0.008f);
            s.Tube(Rib, new[] { chest.On(from, 0.007f), chest.On((from + to) / 2f, 0.014f), chest.On(to, 0.022f) }, t => Mathf.Lerp(0.0075f, 0.0045f, t), 7);
        }
        return s.ToMesh("Torn");
    }

    // ---- Blood, as All In/Blood wants it: see Gore.Film

    public static int Drop(Sculpt s, Vector3 point, Vector3 normal, float inside, float late, float reach) => s.Add(point, normal, Paint.Of("#000000", inside, Mathf.Clamp01(late)).With(Pattern.Plain, "#000000", reach));

    public static Mesh Sheet(string name, Vector2 from, Vector2 to, float cell, float reach, Func<Vector2, (float inside, float late)> shape, Func<Vector2, (Vector3 point, Vector3 normal)> on)
    {
        var s = new Sculpt();
        int columns = Mathf.CeilToInt((to.x - from.x) / cell), rows = Mathf.CeilToInt((to.y - from.y) / cell);
        var index = new int[columns + 1, rows + 1];
        var inside = new float[columns + 1, rows + 1];
        for (int c = 0; c <= columns; c++)
            for (int r = 0; r <= rows; r++)
            {
                Vector2 at = from + H(c, r) * cell;
                (float edge, float late) = shape(at);
                (Vector3 point, Vector3 normal) = on(at);
                (index[c, r], inside[c, r]) = (Drop(s, point, normal, edge, late, reach), edge);
            }
        for (int c = 0; c < columns; c++)
            for (int r = 0; r < rows; r++)
            {
                if (Mathf.Max(inside[c, r], inside[c + 1, r], inside[c, r + 1], inside[c + 1, r + 1]) < -0.02f) continue;
                s.Exactly(index[c, r], index[c + 1, r], index[c + 1, r + 1]);
                s.Exactly(index[c, r], index[c + 1, r + 1], index[c, r + 1]);
            }
        return s.ToMesh(name);
    }

    public static float Lobes(float angle, float seed) => 1f + 0.16f * Mathf.Sin(angle * 2f + seed) + 0.1f * Mathf.Sin(angle * 3f + seed * 2.1f) + 0.06f * Mathf.Sin(angle * 5f + seed * 3.7f);

    static Mesh Soaked(Chest chest, Vector2 at) => Sheet("Soaked", at - H(1f, 1f) * (Soaks * 1.5f), at + H(1f, 1f) * (Soaks * 1.5f), 0.012f, Soaks, p =>
    {
        Vector2 off = p - at;
        float edge = Soaks * Lobes(Mathf.Atan2(off.y, off.x), 1.3f);
        // No blood beside him in the air.
        return (chest.Has(p) ? edge - off.magnitude : -0.05f, off.magnitude / edge);
    }, p => (chest.On(p, 0.004f), chest.Normal(p)));

    static Mesh Pool(Vector3 middle, int who) => Sheet("Pool", H(-0.75f, -0.75f), H(0.75f, 0.75f), 0.025f, PoolWide, p =>
    {
        float edge = PoolWide * Lobes(Mathf.Atan2(p.y, p.x), 2.7f + who), inside = edge - p.magnitude;
        // Drops that landed further on.
        for (int i = 0; i < 7; i++)
        {
            float angle = i * 2.4f + who, size = 0.012f + 0.018f * Mathf.Abs(Mathf.Sin(i * 1.7f + who));
            inside = Mathf.Max(inside, size - (p - H(Mathf.Cos(angle), Mathf.Sin(angle)) * (PoolWide * (1.2f + 0.08f * (i * 3 % 4)))).magnitude);
        }
        return (inside, p.magnitude / edge * 0.9f);
    }, p => (middle + V(p.x, 0.003f, p.y), Vector3.up));

    static void Film(string name, Transform parent, Mesh mesh)
    {
        MeshRenderer film = DollMesh.Show(name, parent, mesh);
        (film.sharedMaterial, film.shadowCastingMode) = (Gore.Blood(), ShadowCastingMode.Off);
    }

    // ---- One mesh of it

    static Transform Named(Transform person, string name) => TripMeshes.Named(person, name);

    static GameObject Posed(GameObject made, Action<Transform> pose, Func<Transform, GameObject> make)
    {
        GameObject person = Object.Instantiate(made, Vector3.zero, Quaternion.identity);
        try
        {
            pose(person.transform);
            return make(person.transform);
        }
        finally
        {
            Object.DestroyImmediate(person);
        }
    }

    static Mesh Moved(Mesh mesh, Matrix4x4 to)
    {
        Mesh moved = new MeshPile().Add(mesh, 0, to).Raw(mesh.name);
        if (mesh.lodCount > 1) Slim.Levels(moved);
        return moved;
    }

    // The face keeps more than its share: his friends know him by it.
    static Mesh Joined(Transform person, string name) => DollMesh.Joined(name, Share(person, name, true, HeadMost, 0.4f), Share(person, name, false, RestMost, 0f));

    // Of the head or of all the rest, with the jaw this far open.
    static Mesh Share(Transform person, string name, bool isHead, int most, float open)
    {
        Transform head = Named(person, "Head");
        var pile = new MeshPile();
        foreach (MeshFilter part in person.GetComponentsInChildren<MeshFilter>().Where(f => f.transform.IsChildOf(head) == isHead))
        {
            Mesh mesh = Object.Instantiate(part.sharedMesh);
            int shape = mesh.GetBlendShapeIndex("Open");
            if (shape >= 0)
            {
                // Nobody holds his jaw any more.
                var opened = new Vector3[mesh.vertexCount];
                mesh.GetBlendShapeFrameVertices(shape, 0, opened, null, null);
                mesh.SetVertices(mesh.vertices.Zip(opened, (a, b) => a + b * open).ToArray());
            }
            pile.Add(mesh, isHead ? 0 : 1, part.transform.localToWorldMatrix);
            Object.DestroyImmediate(mesh);
        }
        return DollMesh.Slimmed(pile.Raw(name), most, 0.004f, 0.02f);
    }

    // ---- Without a head

    static Mesh Beheaded(Transform person)
    {
        Transform head = Named(person, "Head");
        return DollMesh.Joined("Headless", Share(person, "Headless", false, RestMost, 0f), Moved(Stump(NeckWide(head), 1f), head.localToWorldMatrix));
    }

    // How wide the neck is where the head ends, seen from the joint.
    static float NeckWide(Transform head) => head.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Face").sharedMesh.vertices.Where(p => Mathf.Abs(p.y) < 0.012f).Average(p => new Vector2(p.x, p.z).magnitude);

    // Flesh with the bone in it and what tore along its edge. Way: 1 is up, out of the trunk; -1 hangs from the head.
    static Mesh Stump(float wide, float way)
    {
        var s = new Sculpt();
        Vector3 up = Vector3.up * way;
        s.Lathe(Flesh, up * -0.014f, up, 14, H(wide * 1.04f, 0f), H(wide * 1.03f, 0.012f), H(wide * 0.8f, 0.021f), H(wide * 0.34f, 0.013f), H(0f, 0.012f));
        s.Lathe(Rib, V(0f, 0f, -0.012f) - up * 0.004f, up, 8, H(0.014f, 0f), H(0.017f, 0.021f), H(0.008f, 0.025f), H(0f, 0.017f));
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 0.7f, far = 0.016f + 0.028f * Mathf.Abs(Mathf.Sin(i * 2.3f));
            Vector3 out_ = V(Mathf.Sin(angle), 0f, Mathf.Cos(angle)), from = out_ * (wide * 0.94f);
            s.Tube(i % 3 == 0 ? Torn : Flesh, new[] { from - up * 0.01f, from + up * (far * 0.6f) + out_ * 0.005f, from + (way > 0f ? out_ * 0.014f : Vector3.zero) + up * far }, t => Mathf.Lerp(0.0075f, 0.002f, t), 5);
        }
        return s.ToMesh("Stump");
    }

    // Without what goes on inside the trunk.
    static Mesh Above(Mesh mesh, float least)
    {
        Vector3[] points = mesh.vertices;
        int[] all = mesh.GetTriangles(0);
        mesh.SetTriangles(Enumerable.Range(0, all.Length / 3).Where(t => Enumerable.Range(t * 3, 3).All(i => points[all[i]].y >= least)).SelectMany(t => new[] { all[t * 3], all[t * 3 + 1], all[t * 3 + 2] }).ToArray(), 0);
        return mesh;
    }

    // For the belt of Gerald, both with what they hang on above their origin.
    static void Taken(Transform person, Transform root)
    {
        Transform head = Named(person, "Head"), foot = Named(person, "Foot L");
        // His eyes went up, and nobody closed them.
        foreach (float side in Sides)
        {
            Named(person, side < 0f ? "Lid L" : "Lid R").localRotation = Quaternion.Euler(9f, 0f, side * -7f);
            Named(person, side < 0f ? "Eye L" : "Eye R").Find("Ball").localRotation = Quaternion.Euler(-13f, side * -5f, 0f);
        }
        // Out of the corner of the mouth and down over the lip.
        Bounds mouth = head.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Mouth").sharedMesh.bounds;
        float lip = mouth.max.z, y = mouth.center.y;
        var tongue = new Sculpt();
        foreach (float side in Sides) tongue.Tube(Tongue, new[] { V(0.012f + side * 0.006f, y - 0.006f, lip - 0.03f), V(0.014f + side * 0.0065f, y - 0.01f, lip + 0.006f), V(0.018f + side * 0.007f, y - 0.034f, lip + 0.017f), V(0.022f + side * 0.0055f, y - 0.062f, lip + 0.012f) }, t => 0.0105f * (1f - 0.45f * t * t), 7);
        Mesh taken = DollMesh.Joined("Taken", Above(Moved(Share(person, "Taken", true, TakenMost, 0.75f), head.worldToLocalMatrix), -0.012f), Stump(NeckWide(head), -1f), tongue.ToMesh("Tongue"));
        DollMesh.Show("Taken", root, taken).gameObject.SetActive(false);
        // By its heel, the toe down.
        Mesh shoe = DollMesh.Slimmed(Object.Instantiate(foot.GetComponent<MeshFilter>().sharedMesh), 700, 0.004f, 0.02f);
        DollMesh.Show("Shoe", root, DollMesh.Joined("Shoe", Moved(shoe, Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f))))).gameObject.SetActive(false);
    }
}
