using System.Linq;
using UnityEngine;
using static HellShape;

// The man of the tree as he walks: two metres and more of bone and root, in pieces for VampireRig. His face comes from the tree itself. And what he leaves behind there.
public static partial class WoodsHellModels
{
    public const float ManLeg = 0.6f, ManArm = 0.44f;
    public const string ManHips = "Hell man hips", ManChest = "Hell man chest", ManThigh = "Hell man thigh", ManShin = "Hell man shin", ManFoot = "Hell man foot", ManUpper = "Hell man upper arm", ManLower = "Hell man lower arm", ManHand = "Hell man hand", ManFinger = "Hell man fingers", ManTip = "Hell man fingertips", ManTrail = "Hell man trail", ManHole = "Hell man hole", Bridge = "Hell bridge";
    static readonly Paint Dry = Paint.Of("#8d6a52", 0.35f);

    static void MakeMan()
    {
        // Nothing left of his belly but the backbone and what hangs out of it.
        Skinned(ManHips, new Volume().Ball(V(0f, 0f, 0f), V(0.15f, 0.09f, 0.1f), 0.05f).Limb(V(0f, 0f, -0.03f), V(0f, 0.26f, -0.03f), 0.05f, 0.06f, 0.05f).Ball(V(-0.12f, -0.02f, 0f), Vector3.one * 0.08f, 0.04f).Ball(V(0.12f, -0.02f, 0f), Vector3.one * 0.08f, 0.04f), 0.02f, s =>
        {
            for (int i = 0; i < 7; i++) s.Tube(i % 2 == 0 ? Raw : Dry, new[] { V(R(-0.09f, 0.09f), 0.16f, 0.03f), V(R(-0.1f, 0.1f), 0f, R(0.08f, 0.13f)), V(R(-0.13f, 0.13f), R(-0.2f, -0.45f), R(0.04f, 0.12f)) }, t => Mathf.Lerp(0.024f, 0.004f, t), 5);
        });
        var chest = new Volume().Ball(V(0f, 0.22f, 0f), V(0.17f, 0.24f, 0.125f), 0.05f).Limb(V(-0.24f, 0.42f, -0.01f), V(0.24f, 0.42f, -0.01f), 0.065f, 0.065f, 0.05f).Limb(V(0f, 0.4f, 0f), V(0f, 0.56f, 0.03f), 0.06f, 0.05f, 0.05f).Limb(V(0f, 0f, -0.03f), V(0f, 0.2f, -0.03f), 0.06f, 0.08f, 0.05f);
        foreach (float side in sides) for (int k = 0; k < 6; k++) chest.CarveLimb(V(side * 0.03f, 0.36f - 0.055f * k, 0.14f), V(side * 0.19f, 0.3f - 0.055f * k, 0.03f), 0.011f, 0.009f, 0.012f);
        // Where his heart was one looks through him.
        chest.CarveBall(V(0.02f, 0.25f, 0.1f), V(0.075f, 0.085f, 0.13f), 0.02f);
        Skinned(ManChest, chest, 0.018f, s =>
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f;
                s.Tube(Raw, new[] { V(0.02f + 0.08f * Mathf.Cos(a), 0.25f + 0.09f * Mathf.Sin(a), 0.115f), V(0.02f + 0.05f * Mathf.Cos(a), 0.25f + 0.05f * Mathf.Sin(a), 0.15f), V(0.02f + 0.06f * Mathf.Cos(a), 0.2f + 0.05f * Mathf.Sin(a) - R(0f, 0.12f), 0.17f) }, t => Mathf.Lerp(0.013f, 0.002f, t), 5);
            }
            // Splinters of the tree that have grown through him.
            for (int i = 0; i < 13; i++)
            {
                float side = sides[i % 2];
                Vector3 from = V(side * R(0.05f, 0.24f), R(0.12f, 0.46f), -0.08f);
                s.Tube(Dry.Times(0.6f), new[] { from, from + V(side * R(0f, 0.1f), R(0.05f, 0.15f), -R(0.08f, 0.16f)), from + V(side * R(0.02f, 0.2f), R(0.12f, 0.4f), -R(0.14f, 0.3f)) }, t => Mathf.Lerp(0.026f, 0.002f, t), 5);
            }
        });
        Bone1(ManThigh, ManLeg, 0.085f, 0.045f);
        Bone1(ManShin, ManLeg, 0.052f, 0.03f);
        Bone1(ManUpper, ManArm, 0.052f, 0.033f);
        Bone1(ManLower, ManArm, 0.036f, 0.022f);
        Skinned(ManFoot, new Volume().Limb(V(0f, 0f, -0.03f), V(0f, -0.055f, 0.2f), 0.045f, 0.025f, 0.02f).Limb(V(0f, -0.02f, -0.03f), V(0f, -0.06f, -0.07f), 0.04f, 0.03f, 0.02f), 0.015f, s =>
        {
            for (int i = 0; i < 5; i++) s.Tube(Dry, new[] { V(-0.035f + 0.018f * i, -0.05f, 0.18f), V(-0.06f + 0.03f * i, -0.06f, 0.24f), V(-0.09f + 0.045f * i, -0.085f, 0.33f) }, t => Mathf.Lerp(0.014f, 0.002f, t), 5);
        });
        // Fingers along -y, the thumb is a mesh of a finger too.
        Skinned(ManHand, new Volume().Ball(V(0f, -0.06f, 0f), V(0.025f, 0.075f, 0.05f), 0.02f), 0.012f, s => { });
        Fingers(ManFinger, 0.13f, 0.013f, 0.009f);
        Fingers(ManTip, 0.17f, 0.009f, 0.0015f);

        var trail = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = Vector3.zero;
            var path = new Vector3[6];
            for (int k = 0; k < path.Length; k++) (path[k], at) = (at, at + V(R(-0.12f, 0.12f), R(-0.08f, 0.08f), R(0.25f, 0.4f)));
            trail.Tube(i == 0 ? Raw : Dry.Times(R(0.5f, 0.9f)), path, t => Mathf.Lerp(0.034f, 0.003f, t), 6);
        }
        Keep(ManTrail, trail);

        // The place where he hung: torn wood all around, bent outwards, and what still sticks to it.
        var hole = new Sculpt();
        for (int i = 0; i < 74; i++)
        {
            float a = i * 0.0849f + R(-0.03f, 0.03f), inwards = R(0.15f, 0.75f);
            Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a), 0f), from = way * 1.78f;
            hole.Tube(i % 5 == 0 ? Raw : Dry.Times(R(0.35f, 1f)), new[] { from, from - way * inwards * 0.6f + Vector3.forward * R(0f, 0.12f), from - way * inwards + V(R(-0.1f, 0.1f), i % 5 == 0 ? -R(0.2f, 0.7f) : 0f, R(0.05f, 0.45f)) }, t => Mathf.Lerp(R(0.05f, 0.1f), 0.003f, t), 5);
        }
        hole.Sheet(Paint.Of("#1a0503", 0.6f), (r, c) => (V(1.75f * r * Mathf.Cos(c * 6.2832f), 1.75f * r * Mathf.Sin(c * 6.2832f), -0.5f * (1f - r * r)), Vector3.forward), 5, 25);
        Keep(ManHole, hole);

        // A thin back of rock over the sea, broken off. They walk over it one behind the other.
        var bridge = new Sculpt();
        bridge.Sheet(Stone.Times(0.6f), (r, c) =>
        {
            float z = Mathf.Lerp(-31f, 1.5f, r), a = c * 2f * Mathf.PI, wide = 1.15f + 0.5f * N(V(0f, 0f, z), 0.5f) + 0.9f * Flesh.Step(-22f, -31f, z), deep = 0.7f + 1.3f * Flesh.Noise(V(4f, 0f, z), 0.7f) + 0.004f * z * z;
            Vector3 p = V(wide * Mathf.Cos(a), Mathf.Sin(a) > 0f ? 0f : deep * Mathf.Sin(a), z);
            return (p + (Mathf.Sin(a) > 0f ? 0f : 0.4f) * V(N(p, 1.2f), N(p + Vector3.up * 9f, 1.2f), 0f), V(Mathf.Cos(a), Mathf.Sin(a) > 0f ? 1f : Mathf.Sin(a), 0f).normalized);
        }, 40, 15);
        Keep(Bridge, bridge);
    }

    static void Skinned(string name, Volume flesh, float cell, System.Action<Sculpt> more)
    {
        var s = new Sculpt();
        flesh.Fold(p => 0.007f * Mathf.Sin(p.y * 21f + 9f * p.x + 7f * Mathf.Sin(p.z * 19f)) + 0.012f * N(p, 17f)).Skin(s, Dry, cell);
        s.Shade(0, (at, way, color) => Color.Lerp(color, new Color(0.32f, 0.03f, 0.018f), Mathf.Clamp01(2.2f * (Flesh.Noise(at, 7f) - 0.5f))));
        Sculpt.Lighten(1f, s);
        more(s);
        Keep(name, s);
    }

    // Along -y. Knots, and strings that run past the joint.
    static void Bone1(string name, float tall, float thick, float thin) => Skinned(name, new Volume().Limb(Vector3.zero, V(0f, -tall * 0.35f, 0f), thick * 0.8f, thick, 0.03f).Limb(V(0f, -tall * 0.35f, 0f), V(0f, -tall, 0f), thick, thin, 0.03f).Ball(V(0f, -tall, 0f), Vector3.one * thin * 1.45f, 0.02f), Mathf.Max(0.013f, thin * 0.45f), s =>
    {
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.6f + thick * 40f;
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a));
            s.Tube(i % 2 == 0 ? Raw.Times(0.8f) : Dry.Times(0.7f), new[] { way * thick * 0.7f, way * thick * 1.12f + Vector3.down * tall * 0.4f, Quaternion.Euler(0f, 70f, 0f) * way * thin * 1.3f + Vector3.down * tall * 0.85f, way * thin * 1.9f + Vector3.down * tall * R(0.95f, 1.2f) }, t => Mathf.Lerp(0.013f, 0.003f, t), 5);
        }
    });

    static void Fingers(string name, float tall, float thick, float thin)
    {
        var s = new Sculpt();
        for (int i = 0; i < 4; i++)
        {
            float z = -0.042f + 0.028f * i, spread = (i - 1.5f) * 0.018f, own = tall * (1f - 0.12f * Mathf.Abs(i - 1.7f));
            s.Tube(Dry.Times(0.8f), new[] { V(0f, 0f, z), V(0f, -own * 0.5f, z + spread * 0.5f), V(0f, -own, z + spread) }, t => Mathf.Lerp(thick, thin, t) * (1f + 0.25f * Mathf.Abs(Mathf.Cos(t * 3.14f))), 6);
        }
        Keep(name, s);
    }
}
