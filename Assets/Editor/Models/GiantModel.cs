using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the prefabs of the giant, in ordinary metres. The finale scales them by 60, so a millimetre here is six centimetres there. No levels of detail: he is always close by.
public static class GiantModel
{
    [MenuItem("Hotel/Giant")]
    public static void Make() => Debug.Log(MakeHead() + "\n" + MakeHand(1f) + "\n" + MakeHand(-1f));

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string MakeHead()
    {
        var root = new GameObject("Giant host");
        var meshes = new List<Mesh>();
        var giant = root.AddComponent<Giant>();
        giant.Neck = Joint("Neck", root.transform, Vector3.zero);
        giant.Throat = Joint("Throat bend", root.transform, Vector3.zero);
        Rigid(meshes, "Body", root.transform, Vector3.zero, GiantBody.Build());
        Bending(meshes, root.transform, GiantBody.Throat().ToMesh("Throat", new[] { Matrix4x4.identity, Matrix4x4.identity, Matrix4x4.identity }), new[] { root.transform, giant.Throat, giant.Neck });
        // A little aside, as if he listens to something very small.
        giant.Head = Joint("Head", giant.Neck, V(0f, 0.1f, 0.01f));
        giant.Head.localRotation = Quaternion.Euler(0f, 0f, 7f);
        Rigid(meshes, "Back of the head", giant.Head, Vector3.zero, GiantHead.Rest());

        giant.Mask = Bending(meshes, giant.Head, GiantHead.Mask().ToMesh("Mask", null, ("Grin", GiantHead.Grinned), ("Fear", GiantHead.Afraid)), null);
        giant.Jaws = Rigid(meshes, "Chin", giant.Head, GiantHead.Hinge, GiantHead.Chin());
        Matrix4x4[] binds = { Matrix4x4.identity, Matrix4x4.Translate(-GiantHead.Hinge) };
        Bending(meshes, giant.Head, GiantHead.Mouth().ToMesh("Mouth", binds), new[] { giant.Head, giant.Jaws });

        Mesh ball = GiantHead.Ball().ToMesh("Eye");
        meshes.Add(ball);
        foreach (float side in GiantHead.Sides)
        {
            string which = side < 0f ? " L" : " R";
            Vector3 at = GiantHead.EyeAt(side);
            Transform eye = Rigid("Eye" + which, giant.Head, at, ball), upper = Rigid(meshes, "Upper lid" + which, giant.Head, at, GiantHead.LidOf(side, true)), lower = Rigid(meshes, "Lower lid" + which, giant.Head, at, GiantHead.LidOf(side, false));
            if (side < 0f) (giant.EyeL, giant.UpperL, giant.LowerL, giant.BallL) = (eye, upper, lower, eye.GetComponent<Renderer>());
            else (giant.EyeR, giant.UpperR, giant.LowerR, giant.BallR) = (eye, upper, lower, eye.GetComponent<Renderer>());
        }
        // Left before right.
        Transform[] Both(string name, System.Func<float, Vector3> place, System.Func<float, GiantCast> make) => System.Array.ConvertAll(new[] { -1f, 1f }, side => Rigid(meshes, name + (side < 0f ? " L" : " R"), root.transform, place(side), make(side)));
        giant.Uppers = Both("Upper arm", GiantBody.Shoulder, GiantBody.UpperArm);
        giant.Pads = Both("Shoulder piece", GiantBody.Shoulder, GiantBody.Pad);
        giant.Empties = Both("Empty sleeve", GiantBody.Shoulder, GiantBody.Empty);
        giant.Legs = Rigid(meshes, "Legs", root.transform, Giant.Hips, GiantBody.Legs());
        giant.LookAt(V(0f, 0.25f, 3f));
        giant.Pose();
        for (int side = 0; side < 2; side++) giant.Rest(side);
        return Save(root, meshes, 110000);
    }

    public static string MakeHand(float side)
    {
        var root = new GameObject("Giant hand" + (side < 0f ? " L" : " R"));
        var meshes = new List<Mesh>();
        var hand = root.AddComponent<GiantHand>();
        GiantGlove.Finger[] fingers = GiantGlove.Fingers(side);
        Transform palm = Joint("Palm", root.transform, Vector3.zero);
        var bones = new Transform[GiantGlove.Fore + 1];
        hand.Wrist = bones[GiantGlove.Wrist] = Joint("Wrist", root.transform, Vector3.zero);
        hand.Fore = bones[GiantGlove.Fore] = Joint("Fore", root.transform, Vector3.zero);
        hand.Knuckles = new GiantHand.Knuckle[fingers.Length * 3];
        bones[0] = palm;
        for (int i = 0; i < fingers.Length; i++)
        {
            Transform parent = palm;
            for (int j = 0; j < 3; j++)
            {
                Transform first = Joint($"Finger {i} joint {j}", parent, j == 0 ? fingers[i].Root : V(0f, -fingers[i].Links[j - 1], 0f)), second = Joint($"Finger {i} link {j}", first, Vector3.zero);
                Quaternion straight = first.localRotation = j == 0 ? fingers[i].Turn : Quaternion.identity;
                (bones[GiantGlove.Bone(i, j, 0)], bones[GiantGlove.Bone(i, j, 1)]) = (first, second);
                (Vector3 rest, Vector3 hook, Vector3 close) = Bends(i, j, side);
                hand.Knuckles[i * 3 + j] = new GiantHand.Knuckle { First = first, Second = second, Straight = straight, Rest = rest, Hook = hook, Close = close, Finger = i, Link = j };
                parent = second;
            }
        }
        Matrix4x4[] binds = System.Array.ConvertAll(bones, b => b.worldToLocalMatrix);
        SkinnedMeshRenderer skin = Bending(meshes, root.transform, GiantGlove.Build(side).ToMesh(root.name, binds), bones);
        // The sleeve can point anywhere.
        skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (2f * Giant.ForeLong + 0.12f));

        hand.Grip = Joint("Grip", root.transform, Vector3.zero);
        string met = Meet(hand, fingers, side);
        hand.Pinch = 0f;
        hand.Pose(0f);
        return Save(root, meshes, 38000) + met;
    }

    // Degrees for every joint: at rest, over the edge of a roof, and holding something of three centimetres.
    static (Vector3, Vector3, Vector3) Bends(int finger, int joint, float side)
    {
        float[,] rest = { { 4f, 10f, 12f }, { 10f, 16f, 9f }, { 14f, 20f, 11f }, { 17f, 24f, 13f }, { 19f, 27f, 14f } }, hook = { { 8f, 16f, 34f }, { 32f, 72f, 44f }, { 34f, 76f, 46f }, { 36f, 78f, 46f }, { 40f, 76f, 44f } }, close = { { 0f, 0f, 0f }, { 42f, 50f, 8f }, { 34f, 38f, 20f }, { 24f, 34f, 20f }, { 14f, 30f, 18f } };
        float spread = joint == 0 && finger > 0 ? side * (2.5f - finger) * 1.6f : 0f;
        return (V(rest[finger, joint], 0f, spread * 0.4f), V(hook[finger, joint], 0f, spread * 1.6f), V(close[finger, joint], 0f, finger > 1 ? spread * 1.4f : 0f));
    }

    // Looks for the bends of the thumb that bring its pad opposite the one of the first finger, with room for somebody between them.
    static string Meet(GiantHand hand, GiantGlove.Finger[] fingers, float side)
    {
        const float Room = 0.0052f;
        hand.Pinch = 1f;
        (Vector3 pad, Vector3 way) Pad(int i)
        {
            Transform tip = hand.Knuckles[i * 3 + 2].Second;
            return (tip.TransformPoint(V(0f, -fingers[i].Links[2] * 0.74f, fingers[i].Wide(fingers[i].Length - 0.008f) + 0.0006f)), tip.forward);
        }
        // Of the thumb: x, y and z of the first joint, x of the other two. Then of the first finger: z and x of the first joint, x of the other two.
        float[] now = { 20f, 0f, 0f, 20f, 20f, 0f, 40f, 45f, 10f }, usual = (float[])now.Clone(), low = { -25f, -60f, -50f, 0f, -8f, -14f, 15f, 20f, -5f }, high = { 60f, 60f, 50f, 45f, 40f, 14f, 68f, 80f, 40f }, good = (float[])now.Clone();
        float Wrong()
        {
            hand.Knuckles[0].Close = V(now[0], side * now[1], side * now[2]);
            hand.Knuckles[1].Close = V(now[3], 0f, 0f);
            hand.Knuckles[2].Close = V(now[4], 0f, 0f);
            hand.Knuckles[3].Close = V(now[6], 0f, side * now[5]);
            hand.Knuckles[4].Close = V(now[7], 0f, 0f);
            hand.Knuckles[5].Close = V(now[8], 0f, 0f);
            hand.Pose(0f);
            (Vector3 a, Vector3 aWay) = Pad(0);
            (Vector3 b, Vector3 bWay) = Pad(1);
            return (a - b - bWay * Room).magnitude * 1000f + 11f * (1f + Vector3.Dot(aWay, bWay)) + now.Select((d, k) => (d - usual[k]) * (d - usual[k])).Sum() * 0.0002f;
        }
        var random = new System.Random(3);
        float least = float.MaxValue;
        for (int from = 0; from < 40; from++)
        {
            for (int k = 0; k < now.Length; k++) now[k] = Mathf.Lerp(low[k], high[k], (float)random.NextDouble());
            float best = Wrong();
            for (float step = 30f; step > 0.1f; step *= 0.75f)
                for (int round = 0; round < 4; round++)
                    for (int k = 0; k < now.Length; k++)
                        foreach (float to in new[] { -step, step })
                        {
                            float was = now[k];
                            now[k] = Mathf.Clamp(was + to, low[k], high[k]);
                            float wrong = Wrong();
                            if (wrong < best) best = wrong;
                            else now[k] = was;
                        }
            if (best < least) (least, good) = (best, (float[])now.Clone());
        }
        now = good;
        Wrong();
        (Vector3 thumb, Vector3 thumbWay) = Pad(0);
        (Vector3 first, Vector3 firstWay) = Pad(1);
        hand.Grip.position = (thumb + first) / 2f;
        return $"; pads {(thumb - first).magnitude * 1000f:0.0} mm apart, facing {Vector3.Dot(thumbWay, firstWay):0.00}, thumb {string.Join(" ", now.Select(d => d.ToString("0")))}, grip in mm {hand.Grip.position * 1000f}";
    }

    public static Transform Joint(string name, Transform parent, Vector3 place)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = place;
        return joint;
    }

    static Transform Rigid(List<Mesh> meshes, string name, Transform parent, Vector3 place, GiantCast cast)
    {
        Mesh mesh = cast.ToMesh(name);
        meshes.Add(mesh);
        return Rigid(name, parent, place, mesh);
    }

    static Transform Rigid(string name, Transform parent, Vector3 place, Mesh mesh)
    {
        Transform joint = Joint(name, parent, place);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return joint;
    }

    public static SkinnedMeshRenderer Bending(List<Mesh> meshes, Transform parent, Mesh mesh, Transform[] bones)
    {
        meshes.Add(mesh);
        var skin = Joint(mesh.name, parent, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.sharedMaterial = Model.Clay();
        skin.skinnedMotionVectors = false;
        if (bones != null) (skin.bones, skin.rootBone) = (bones, bones[0]);
        // A finger that bends or a jaw that falls stays inside this.
        Bounds bounds = mesh.bounds;
        bounds.Expand(0.12f);
        skin.localBounds = bounds;
        return skin;
    }

    public static string Save(GameObject root, List<Mesh> meshes, int most)
    {
        string file = $"{Model.Folder}/{root.name} meshes.asset", path = $"{Model.Folder}/{root.name}.prefab";
        AssetDatabase.DeleteAsset(file);
        AssetDatabase.CreateAsset(meshes[0], file);
        for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], file);
        long count = root.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).Concat(root.GetComponentsInChildren<SkinnedMeshRenderer>().Select(s => s.sharedMesh)).Sum(m => m.GetIndexCount(0) / 3);
        string parts = string.Join(", ", meshes.Select(m => $"{m.name} {m.GetIndexCount(0) / 3}"));
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return $"{path}: {count} triangles{(count > most ? " -- TOO MANY" : "")} ({parts})";
    }
}
