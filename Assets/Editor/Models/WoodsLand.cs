using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Everything that stands in the woods, and where. Only names and places, so that Setup and pictures use the same.
public static class WoodsLand
{
    // One model. Kind: the number of a great tree, or -1. Radius: of its collider, 0 for none.
    public readonly struct Stand
    {
        public readonly string Name;
        public readonly Vector3 At;
        public readonly float Turn, Size, Radius;
        public readonly int Kind;
        public Stand(string name, Vector3 at, float turn, float size, float radius, int kind = -1) => (Name, At, Turn, Size, Radius, Kind) = (name, at, turn, size, radius, kind);
    }

    // An arm from the right and one from the left, the face of the right one, and where they stand along a ring.
    public readonly struct Barrier
    {
        public readonly Pose Right, Left, Face;
        public Barrier(Pose right, Pose left, Pose face) => (Right, Left, Face) = (right, left, face);
    }

    // Metres from the middle of the path in the rings to where nobody gets any further, and to the tree that comes back.
    public const float RingWide = 2.7f, RingTreeX = -3.3f, RingTreeWide = 0.95f;
    const float ArmHigh = 1.32f, OtherArmHigh = 0.98f, FaceHigh = 1.62f;
    // The guest trees of a ring, right and left: x, along the ring, and which great tree.
    static readonly (float x, float z, int kind, float turn)[] Rights = { (3.6f, -4.8f, 0, 40f), (3.8f, 3.1f, 1, 200f), (3.5f, 6.4f, 2, 110f) }, Lefts = { (-3.5f, -4.5f, 2, 300f), (-3.6f, 3.6f, 0, 170f), (-3.8f, 6.9f, 1, 20f) };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void All()
    {
        WoodsLandTrees.All();
        WoodsLandGuests.All();
        WoodsLandWall.All();
        WoodsLandGround.All();
    }

    static Stand Great(float x, float z, int kind, float turn, float size = 1f) => new Stand(WoodsLandTrees.Great[kind], V(x, WoodsLandGround.High(x, z) - 0.05f, z), turn, size, WoodsLandTrees.GreatWide[kind] * size * 1.1f, kind);
    static Stand Thin(float x, float z, int kind, float turn, float size = 1f) => new Stand(WoodsLandTrees.Thin[kind], V(x, WoodsLandGround.High(x, z) - 0.05f, z), turn, size, WoodsLandTrees.ThinWide * size);
    static Stand Thicket(float x, float z, int kind, float turn, float size = 1f) => new Stand(WoodsLandTrees.Thickets[kind], V(x, WoodsLandGround.High(x, z) - 0.05f, z), turn, size, 0f);

    // From this many metres on the light version stands there. 0: it has none.
    public static float LightFrom(Stand stand) => stand.Kind >= 0 ? 11f : stand.Radius > 0f ? 8f : stand.Name == WoodsLandGuests.RingTree ? 0f : 5f;

    // Before every hole, in its own space.
    public static readonly Vector3 HoleGlow = V(0f, 1.6f, -1.5f);
    public const float HoleGlowRange = 5f;

    // Weak red light, as if it came back from the wet ground: on what has to be seen, and nowhere else.
    public static List<(Vector3 at, float power, float range)> Glows()
    {
        var all = new List<(Vector3, float, float)>();
        for (int i = 0; i < WoodsMap.Rings.Length; i++)
        {
            float z = WoodsMap.Rings[i];
            Pose face = BarrierOf(i, z).Face;
            all.Add((face.position + face.rotation * V(0.35f, -0.3f, 1.25f), 1.7f, 3.4f));
            all.Add((V(-1.05f, 0.95f, z - 1.35f), 2.1f, 4.2f));
        }
        all.Add((V(-0.75f, 1.9f, WoodsMap.HolesFrom + 3.6f), 0.5f, 2.6f));
        return all;
    }

    // In the space of the woods, for a ring whose middle is at z.
    public static List<Stand> RingOf(float z)
    {
        var all = new List<Stand> { new Stand(WoodsLandGuests.RingTree, V(RingTreeX, 0f, z), 0f, 1f, 0f) };
        foreach ((float x, float along, int kind, float turn) in Rights) all.Add(Great(x, z + along, kind, turn));
        foreach ((float x, float along, int kind, float turn) in Lefts) all.Add(Great(x, z + along, kind, turn));
        // Behind the first row: between those trunks nothing is open.
        for (int i = 0; i < 4; i++)
        {
            all.Add(Thicket(5.1f + 0.5f * (i % 2), z - 6f + 4f * i, i % 2, 90f));
            all.Add(Thicket(-5.4f - 0.4f * (i % 2), z - 6f + 4f * i, 1 - i % 2, 270f));
        }
        all.Add(Thin(3.3f, z - 1.6f, 0, 70f));
        all.Add(Thin(3.6f, z + 0.4f, 1, 160f, 1.2f));
        all.Add(Thin(-3.2f, z - 6.9f, 1, 250f));
        all.Add(Great(8.6f, z - 1f, 1, 90f, 1.1f));
        all.Add(Great(-8.8f, z - 5f, 0, 10f, 1.15f));
        return all;
    }

    public static Barrier BarrierOf(int number, float z)
    {
        (float x, float z, int kind, float turn) right = Rights[number], left = Lefts[number];
        return new Barrier(On(right, ArmHigh, V(-1f, 0f, 0.12f), V(-1f, 0.03f, 0.1f)), On(left, OtherArmHigh, V(1f, 0f, -0.1f), V(1f, 0.02f, -0.08f)), On(right, FaceHigh, V(-0.75f, 0f, -0.66f), V(-0.75f, 0f, -0.66f)));

        Pose On((float x, float z, int kind, float turn) tree, float high, Vector3 side, Vector3 way)
        {
            Stand stand = Great(tree.x, z + tree.z, tree.kind, tree.turn);
            Quaternion turned = Quaternion.Euler(0f, stand.Turn, 0f);
            return new Pose(stand.At + turned * WoodsLandTrees.Surface(tree.kind, high, Quaternion.Inverse(turned) * side), Quaternion.LookRotation(way));
        }
    }

    // What is different at the tree that comes back: one thing in every ring.
    public static (string name, Pose at)[] Signs() => new[]
    {
        (WoodsLandGuests.Shoe, new Pose(V(-1.2f, 0.01f, WoodsMap.Rings[0] - 2.1f), Quaternion.Euler(0f, 200f, 0f))),
        (WoodsLandGuests.Hand, new Pose(V(-2.35f, 0.5f, WoodsMap.Rings[1] + 0.05f), Quaternion.identity)),
        (WoodsLandGuests.Standing, new Pose(V(-1.8f, 0f, WoodsMap.Rings[2] - 0.5f), Quaternion.Euler(0f, -80f, 0f))),
    };

    // Around the mouth, before the wall, and behind it. The mouth itself stays free.
    public static List<Stand> Rest()
    {
        var all = new List<Stand>
        {
            Great(5f, -2.5f, 1, 130f), Great(-5.2f, -3.5f, 0, 60f), Great(4.8f, -8f, 2, 0f, 1.1f), Great(-4.9f, -9f, 1, 200f), Thicket(7f, -5f, 0, 90f), Thicket(-7f, -6f, 1, 270f), Thicket(4.6f, 0.4f, 1, 70f), Thicket(-4.7f, 0.2f, 0, 290f),
            Great(4.4f, 51.6f, 0, 250f), Great(-4.5f, 52.4f, 1, 140f), Thin(5.2f, 54.5f, 0, 0f, 1.2f), Thin(-5.3f, 55.6f, 1, 90f, 1.3f), Great(6.6f, 56.8f, 2, 80f, 1.1f), Great(-6.7f, 57.6f, 0, 330f), Thicket(6.8f, 53f, 1, 80f), Thicket(-6.9f, 54f, 0, 280f), Thicket(8.8f, 58f, 0, 60f), Thicket(-8.9f, 58.4f, 1, 300f),
        };
        // Behind the wall by chance, but always the same: nothing on the way or in a clearing, and never two in each other.
        var random = new System.Random(66);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        var taken = new List<Vector3>(WoodsHellModels.DemonsAt.Select(d => d.at));
        void Fill(int count, float least, float most, float apart, System.Func<float, float, Stand> make)
        {
            for (int tries = 0; count > 0 && tries < 4000; tries++)
            {
                float x = R(-28f, 27f), z = R(69f, 141f), beside = WoodsLandGround.Beside(x, z);
                if (beside < least || beside > most || x < WoodsLandGround.Edge(z) + 1.6f || x < -6f && z < 122f || taken.Exists(t => (t - V(x, 0f, z)).magnitude < apart)) continue;
                taken.Add(V(x, 0f, z));
                all.Add(make(x, z));
                count--;
            }
        }
        Fill(22, 1.5f, 4f, 4.4f, (x, z) => Great(x, z, random.Next(3), R(0f, 360f), R(0.9f, 1.25f)));
        Fill(18, 1f, 4.5f, 2.2f, (x, z) => Thin(x, z, random.Next(2), R(0f, 360f), R(0.9f, 1.4f)));
        Fill(26, 4f, 8f, 3.4f, (x, z) => Thicket(x, z, random.Next(2), R(0f, 360f), R(1f, 1.25f)));
        return all;
    }
}
