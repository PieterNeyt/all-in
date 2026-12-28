using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Your own hands in the trip, with fingers of forty centimetres: "Trip hand <Speaker> <L or R>" in Assets/Models. The palm is that of People.
public static class TripHands
{
    const float Thin = 0.0112f, Cell = 0.0112f;
    static readonly float[] Knuckles = { 0f, 0.16f, 0.31f, 0.47f, 0.62f, 0.8f, 1f };
    static readonly Paint Thread = Paint.Of("#1b1310", 0.05f), Seam = Paint.Of("#0d0807", 0.05f), Nail = Paint.Of("#8a7458", 0.3f), Raw = Paint.Of("#4a1614", 0.5f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Trip/Hands")]
    static void Again() => Debug.Log(Build());

    public static string Build()
    {
        string told = "";
        foreach (Speaker who in new[] { Speaker.Driver, Speaker.Nerd, Speaker.Tourist, Speaker.Bro })
            foreach (float side in new[] { -1f, 1f }) told += One(who, side) + "\n";
        return told;
    }

    public static TripHand[] Load() => Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, i => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/Trip hand {(Speaker)(i / 2)} {(i % 2 == 0 ? "L" : "R")}.prefab").GetComponent<TripHand>());

    // First finger to little finger, and the thumb.
    static (Vector3 root, Vector3 way, float length, float ordinary) Finger(int i, float side)
    {
        if (i == 4) return (V(-side * 0.008f, -0.04f, 0.036f), V(-side * 0.2f, -0.68f, 0.62f).normalized, 0.27f, 0.075f);
        float fan = (1.5f - i) * 11f * Mathf.Deg2Rad, length = new[] { 0.38f, 0.42f, 0.4f, 0.33f }[i];
        return (V(0f, -0.09f, 0.033f - i * 0.0215f), V(0f, -Mathf.Cos(fan), Mathf.Sin(fan)), length, new[] { 0.062f, 0.07f, 0.066f, 0.053f }[i]);
    }

    // The finger this point belongs to, or -1 for the palm.
    static int Nearest(Vector3 p, float side)
    {
        int found = -1;
        float least = 0.018f;
        for (int i = 0; i < 5; i++)
        {
            (Vector3 root, Vector3 way, float length, _) = Finger(i, side);
            float s = Vector3.Dot(p - root, way), far = (p - root - way * s).magnitude;
            if (s > 0f && s < length * 1.2f && far < least) (found, least) = (i, far);
        }
        return found;
    }

    static float Thick(float along) => Mathf.Lerp(Thin, Thin * 0.66f, along);

    static string One(Speaker who, float side)
    {
        Person person = TripBodies.Of(who);
        Paint skin = PersonClothes.Hide(person.Skin);
        var hand = new Volume().Limb(V(0f, 0.01f, 0f), V(0f, -0.03f, 0f), 0.026f, 0.028f).Block(V(0f, -0.058f, 0.002f), V(0.018f, 0.04f, 0.042f), 0.016f, 0.02f);
        for (int i = 0; i < 5; i++)
        {
            (Vector3 root, Vector3 way, float length, _) = Finger(i, side);
            if (i == 4) hand.Limb(root, root + way * 0.03f, 0.0175f, 0.0125f, 0.014f);
            else hand.Ball(root + V(side * 0.007f, 0.004f, 0f), Vector3.one * 0.0115f, 0.008f);
            for (int k = 1; k < Knuckles.Length; k++)
            {
                float a = Knuckles[k - 1], b = Knuckles[k], middle = (a + b) / 2f;
                Vector3 from = root + way * length * a, to = root + way * length * b, waist = root + way * length * middle;
                // Nothing but bone between two swollen joints.
                hand.Limb(from, waist, Thick(a), Thick(middle) * 0.74f, 0.005f).Limb(waist, to, Thick(middle) * 0.74f, Thick(b), 0.004f);
                if (k < Knuckles.Length - 1) hand.Ball(to, (k == 1 ? V(1.15f, 1.05f, 0.98f) : V(1.32f, 1.19f, 1.27f)) * Thick(b), 0.006f);
            }
            hand.Ball(root + way * length, Vector3.one * Thin * 0.98f, 0.01f);
            // Lines across every joint, and strings along the bone.
            hand.Fold(p =>
            {
                Vector3 q = p - root;
                float s = Vector3.Dot(q, way), deep = 0f;
                if (s < 0.01f || s > length || (q - way * s).sqrMagnitude > 0.0006f) return 0f;
                for (int k = 1; k < Knuckles.Length - 1; k++)
                    for (int line = -1; line <= 1; line++)
                    {
                        float far = (s - length * Knuckles[k] - line * 0.0055f) / 0.0016f;
                        if (far * far < 9f) deep += 0.0016f * Mathf.Exp(-far * far);
                    }
                return deep + 0.0007f * Mathf.Sin(Mathf.Atan2(q.x, Vector3.Dot(q, Vector3.Cross(way, Vector3.right))) * 6f);
            });
        }
        foreach (int i in new[] { 0, 1, 2 }) hand.Crease(0.006f, 0.0035f, V(side * 0.02f, -0.086f, 0.0225f - i * 0.0215f), V(side * 0.018f, -0.05f, 0.018f - i * 0.017f));
        // The lines of a palm. That of life stops early.
        hand.Crease(0.004f, 0.0035f, V(-side * 0.019f, -0.045f, 0.02f), V(-side * 0.0185f, -0.062f, -0.004f), V(-side * 0.0175f, -0.07f, -0.035f)).Crease(0.0035f, 0.0025f, V(-side * 0.0185f, -0.076f, 0.03f), V(-side * 0.0185f, -0.073f, 0.005f), V(-side * 0.018f, -0.082f, -0.03f));
        var sculpt = new Sculpt();
        hand.Dress(sculpt, skin, Cell);
        sculpt.Shade(0, (p, normal, c) =>
        {
            int i = Nearest(p, side);
            if (i >= 0)
            {
                (Vector3 root, Vector3 way, float length, _) = Finger(i, side);
                float s = Vector3.Dot(p - root, way) / length;
                // The joints are sore and the skin between them has no blood left.
                float joint = 0f;
                foreach (float k in Knuckles) joint = Mathf.Max(joint, Mathf.Exp(-Mathf.Pow((s - k) * length / 0.012f, 2f)));
                Color pale = Color.Lerp(c * 1.15f, new Color(0.24f, 0.2f, 0.17f), 0.25f);
                return Color.Lerp(pale, new Color(0.2f, 0.05f, 0.04f), 0.36f * joint * Mathf.Clamp01(s * 4f));
            }
            return c;
        });
        Vector3[] wrist = hand.Around(V(0f, -0.006f, 0f), 12);
        sculpt.Line(hand, Seam, 0.0025f, wrist);
        sculpt.Stitch(hand, Thread, 0.015f, 0.0115f, 17 + (int)person.Role, wrist);
        // Both shapes have to stay round.
        Sculpt.Lighten(3f, sculpt, sculpt.Bent(sculpt.Count, p => Short(p, side)));

        var root1 = new GameObject($"Trip hand {who} {(side < 0f ? "L" : "R")}");
        var joints = new List<Transform> { root1.transform };
        var made = root1.AddComponent<TripHand>();
        made.Fingers = new TripHand.Finger[5];
        var rims = new Sculpt[5];
        for (int i = 0; i < 5; i++)
        {
            (Vector3 root, Vector3 way, float length, float ordinary) = Finger(i, side);
            var one = new TripHand.Finger { Root = root, Way = way, Joints = new Transform[Knuckles.Length - 1], Lengths = new float[Knuckles.Length - 1], Ordinary = ordinary / length };
            Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(V(side, 0f, 0f), way), -way);
            Transform Joint(string name, Vector3 at)
            {
                Transform joint = new GameObject(name).transform;
                joint.SetParent(root1.transform, false);
                joint.SetLocalPositionAndRotation(at, turn);
                joints.Add(joint);
                return joint;
            }
            for (int k = 0; k < one.Joints.Length; k++)
            {
                one.Joints[k] = Joint($"Finger {i} {k}", root + way * length * Knuckles[k]);
                one.Lengths[k] = length * (Knuckles[k + 1] - Knuckles[k]);
            }
            one.Rim = Joint($"Rim {i}", root + way * length);
            rims[i] = Rim(skin, i);
            made.Fingers[i] = one;
        }
        BoneWeight On(Vector3 p)
        {
            int i = Nearest(p, side);
            if (i >= 0)
            {
                (Vector3 root, Vector3 way, float length, _) = Finger(i, side);
                float s = Vector3.Dot(p - root, way) / length;
                int first = 1 + i * Knuckles.Length, k = Mathf.Min(Array.FindLastIndex(Knuckles, x => x <= s), Knuckles.Length - 2);
                float u = (s - Knuckles[k]) / (Knuckles[k + 1] - Knuckles[k]);
                if (k == 0 && u < 0.3f) return TripPile.Between(0, first, Mathf.SmoothStep(0f, 1f, u / 0.3f));
                if (u < 0.22f) return TripPile.Between(first + k - 1, first + k, 0.5f + 0.5f * u / 0.22f);
                return u > 0.78f && k < Knuckles.Length - 2 ? TripPile.Between(first + k, first + k + 1, 0.5f * (u - 0.78f) / 0.22f) : TripPile.On(first + k);
            }
            return TripPile.On(0);
        }
        var pile = new TripPile("Ordinary 0", "Ordinary 1", "Ordinary 2", "Ordinary 3", "Ordinary 4");
        Mesh bare = sculpt.ToMesh("Hand");
        // Where two fingers grew together they come apart.
        Vector3[] at = bare.vertices;
        int[] corners = bare.triangles;
        var apart = new List<int>();
        for (int t = 0; t < corners.Length; t += 3)
        {
            int a = Nearest(at[corners[t]], side), b = Nearest(at[corners[t + 1]], side), c = Nearest(at[corners[t + 2]], side);
            bool isWeb = at[corners[t]].y < -0.112f && (a != b || b != c) && a >= 0 && b >= 0 && c >= 0;
            if (!isWeb) apart.AddRange(new[] { corners[t], corners[t + 1], corners[t + 2] });
        }
        bare.SetTriangles(apart, 0);
        for (int i = 0; i < 5; i++) bare.AddBlendShapeFrame("Ordinary " + i, 100f, Ordinary(bare, i, side, out Vector3[] turns), turns, null);
        pile.Add(bare, int.MaxValue, Matrix4x4.identity, On);
        for (int i = 0; i < 5; i++)
        {
            int joint = (i + 1) * Knuckles.Length;
            pile.Add(rims[i].ToMesh("Rim"), int.MaxValue, joints[joint].localToWorldMatrix, _ => TripPile.On(joint));
        }
        // The arm it belongs to, sewn on.
        var arm = TripBodies.Friend(who).transform.Find($"Body/Upper arm {(side < 0f ? "L" : "R")}/Lower arm {(side < 0f ? "L" : "R")}");
        Transform real = arm.Find(side < 0f ? "Hand L" : "Hand R");
        pile.Add(arm.GetComponent<MeshFilter>().sharedMesh, 900, Matrix4x4.Scale(Vector3.one / real.localScale.x) * Matrix4x4.Translate(-real.localPosition), _ => TripPile.On(0));

        Transform[] all = joints.ToArray();
        Mesh mesh = pile.ToMesh("Hand", all, root1.transform);
        made.Skin = TripPile.Hang(mesh, all, root1.transform);
        made.Skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return TripBodies.Save(root1, mesh);
    }

    // A finger as everybody has them, before it is made short: no swollen joints, and a round end.
    static Vector3 Short(Vector3 p, float side)
    {
        int finger = Nearest(p, side);
        if (finger < 0) return p;
        (Vector3 root, Vector3 way, float length, float ordinary) = Finger(finger, side);
        Vector3 q = p - root;
        float s = Vector3.Dot(q, way), t = Mathf.Min(1f, s / length), past = Past(s, length), thick = Mathf.Lerp(0.0118f, 0.0094f, t) + 0.0011f * (Mathf.Exp(-Mathf.Pow((t - 0.5f) / 0.07f, 2f)) + Mathf.Exp(-Mathf.Pow((t - 0.8f) / 0.05f, 2f)));
        // The end is made as short as the rest, so here it is longer.
        Vector3 wanted = (q - way * s).normalized * thick * Mathf.Sqrt(1f - past * past) + way * (Mathf.Min(s, length) + past * thick * length / ordinary);
        return p + (wanted - q) * Mathf.SmoothStep(0f, 1f, t / 0.12f);
    }

    static float Past(float s, float length) => Mathf.Clamp01((s - length) / (Thin * 0.98f));

    static Vector3[] Ordinary(Mesh hand, int finger, float side, out Vector3[] turns)
    {
        Vector3[] points = hand.vertices, normals = hand.normals, moves = new Vector3[points.Length];
        turns = new Vector3[points.Length];
        (Vector3 root, Vector3 way, float length, _) = Finger(finger, side);
        for (int i = 0; i < moves.Length; i++)
        {
            if (Nearest(points[i], side) != finger) continue;
            Vector3 q = points[i] - root;
            float s = Vector3.Dot(q, way), past = Past(s, length);
            moves[i] = Short(points[i], side) - points[i];
            turns[i] = (Vector3.Slerp((q - way * s).normalized, way, past * past).normalized - normals[i]) * Mathf.SmoothStep(0f, 1f, s / length / 0.12f);
        }
        return moves;
    }

    // Where something came out of the finger: skin in rags, wet on the inside. The finger comes from +y.
    static Sculpt Rim(Paint skin, int seed)
    {
        var sculpt = new Sculpt();
        for (int side = 0; side < 2; side++)
        {
            int from = sculpt.Count;
            float inwards = side == 0 ? 0f : -0.0009f;
            sculpt.Sheet(side == 0 ? skin : Raw, (r, c) =>
            {
                float angle = c * 2f * Mathf.PI, rag = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(angle * 3.5f + seed)) + 0.18f * Mathf.Sin(angle * 11f + seed * 2f), out1 = Mathf.Lerp(Thin * 0.86f, Thin * 1.5f, r * r) + inwards;
                Vector3 outward = V(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                return (outward * out1 + V(0f, 0.006f - 0.0135f * r * rag, 0f), side == 0 ? (outward + Vector3.up * r).normalized : -(outward + Vector3.up * r).normalized);
            }, 5, 25);
            if (side == 0) sculpt.Shade(from, (p, _, c) => Color.Lerp(c, Raw.Color, 0.75f * Mathf.SmoothStep(0f, 1f, -p.y / 0.007f)));
        }
        return sculpt;
    }
}
