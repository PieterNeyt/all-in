using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The friends of the trip, from the friend prefabs: "Trip copy <Speaker>" and "Trip head <Speaker>" in Assets/Models. After the friends themselves.
public static class TripBodies
{
    static readonly (Speaker who, string prefab, Role role)[] All = { (Speaker.Driver, "2 The big one", Role.Belly), (Speaker.Nerd, "1 The IT nerd", Role.Nerd), (Speaker.Tourist, "3 The tiny tourist", Role.Tourist), (Speaker.Bro, "4 The gym bro", Role.Bro) };

    public static Person Of(Speaker who) => Array.Find(People.Friends, p => p.Role == All[(int)who].role);
    public static GameObject Friend(Speaker who) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{All[(int)who].prefab}.prefab");
    public static T[] Load<T>(string kind) where T : Component => Array.ConvertAll(All, a => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{kind} {a.who}.prefab").GetComponent<T>());

    [MenuItem("Hotel/Trip/Friends")]
    static void Again() => Debug.Log(Build());

    public static string Build() => string.Join("\n", All.Select(a => Body(a.who) + ", " + Head(a.who)));

    static string PathOf(Transform joint, Transform root) => joint == root ? "" : joint.parent == root ? joint.name : PathOf(joint.parent, root) + "/" + joint.name;

    // The joints without what they draw.
    static (GameObject root, Transform[] joints, List<(Mesh mesh, int joint, bool isHead)> parts) Take(Transform prefab, string name)
    {
        GameObject root = Object.Instantiate(prefab.gameObject);
        root.name = name;
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        root.transform.localScale = Vector3.one;
        foreach (Transform fist in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Fist").ToArray()) Object.DestroyImmediate(fist.gameObject);
        Transform[] joints = root.GetComponentsInChildren<Transform>(true).Where(t => t != root.transform).ToArray();
        var parts = new List<(Mesh, int, bool)>();
        for (int i = 0; i < joints.Length; i++)
        {
            var filter = joints[i].GetComponent<MeshFilter>();
            if (filter == null) continue;
            parts.Add((filter.sharedMesh, i, joints[i].name != "Head" && PathOf(joints[i], root.transform).Contains("Eye") || joints[i].name is "Face" or "Mouth"));
            Object.DestroyImmediate(joints[i].GetComponent<MeshRenderer>());
            Object.DestroyImmediate(filter);
        }
        return (root, joints, parts);
    }

    static TripHead HeadOn(Transform at, Speaker who, Transform[] joints)
    {
        var head = at.gameObject.AddComponent<TripHead>();
        head.Who = who;
        Transform Of(string name, string side) => Array.Find(joints, j => j.name == name && j.parent.name == "Eye " + side);
        head.Eyes = new[] { Of("Ball", "L"), Of("Ball", "R") };
        head.Lids = new[] { Of("Lid L", "L"), Of("Lid R", "R") };
        head.EyeRest = Array.ConvertAll(head.Eyes, e => e.localRotation);
        head.LidRest = Array.ConvertAll(head.Lids, l => l.localRotation);
        return head;
    }

    public static string Save(GameObject root, params Mesh[] meshes)
    {
        string path = $"{Model.Folder}/{root.name} meshes.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(meshes[0], path);
        foreach (Mesh mesh in meshes.Skip(1)) AssetDatabase.AddObjectToAsset(mesh, path);
        string prefab = $"{Model.Folder}/{root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefab);
        // The file can be the same as before, and then what is loaded still points to the mesh that was deleted.
        AssetDatabase.ImportAsset(prefab, ImportAssetOptions.ForceUpdate);
        string told = $"{root.name}: {string.Join(" and ", meshes.Select(m => m.GetIndexCount(0) / 3))} triangles";
        Object.DestroyImmediate(root);
        return told;
    }

    // The same part with a mouth that opens much further than it does in the game. Thin: the neck ends as a finger.
    static Mesh Screaming(Mesh part, bool isThin)
    {
        const float lip = 0.089f, down = 0.062f;
        Mesh mesh = Object.Instantiate(part);
        Vector3[] at = mesh.vertices, moves = new Vector3[at.Length];
        if (part.name == "Mouth") part.GetBlendShapeFrameVertices(part.GetBlendShapeIndex("Open"), 0, moves, null, null);
        for (int i = 0; i < at.Length; i++)
        {
            Vector3 p = at[i];
            if (part.name == "Mouth") moves[i] = new Vector3(moves[i].x - p.x * 0.12f, moves[i].y * 2.35f, moves[i].z - 0.004f * Mathf.Clamp01(-moves[i].y / 0.03f));
            else moves[i] = new Vector3(-p.x * 0.1f, -down, -0.004f) * (Mathf.SmoothStep(0f, 1f, (lip - p.y) / 0.045f) * Mathf.SmoothStep(0f, 1f, (p.y + 0.035f) / 0.04f) * Mathf.SmoothStep(0f, 1f, (p.z - 0.01f) / 0.05f));
            if (!isThin || part.name == "Mouth") continue;
            float thin = Mathf.SmoothStep(0f, 1f, (0.035f - p.y) / 0.07f);
            var across = new Vector2(p.x, p.z);
            across *= Mathf.Lerp(1f, Mathf.Min(1f, 0.029f / Mathf.Max(0.001f, across.magnitude)), thin);
            at[i] = new Vector3(across.x, p.y - 0.02f * thin, across.y);
        }
        mesh.vertices = at;
        mesh.AddBlendShapeFrame("Scream", 100f, moves, null, null);
        return mesh;
    }

    static string Body(Speaker who)
    {
        Person person = Of(who);
        var (root, joints, parts) = Take(Friend(who).transform, "Trip copy " + who);
        Matrix4x4 In(int joint) => root.transform.worldToLocalMatrix * joints[joint].localToWorldMatrix;
        int head = Array.FindIndex(joints, j => j.name == "Head"), body = Array.FindIndex(joints, j => j.name == "Body");
        var plain = new TripPile("Open", "Brows", "Scream");
        var melted = new TripPile("Open", "Less");
        foreach ((Mesh mesh, int joint, bool isHead) in parts)
        {
            int most = joints[joint].name switch { "Face" => 3200, "Mouth" => 700, "Ball" => 700, "Body" => 2600, "Hand L" or "Hand R" => 800, _ => isHead ? 250 : 750 };
            plain.Add(joints[joint].name is "Face" or "Mouth" ? Screaming(mesh, false) : mesh, most, In(joint), _ => TripPile.On(joint));
            if (!isHead || joints[joint].name == "Ball") melted.Add(isHead ? TripFaces.Dead(mesh) : mesh, most, In(joint) * Matrix4x4.Scale(Vector3.one * (isHead ? 0.78f : 1f)), _ => TripPile.On(joint));
        }
        melted.Add(TripFaces.Melted(person), int.MaxValue, In(head), _ => TripPile.On(head));
        Mesh neck = TripFaces.Neck(person, out float half);
        melted.Add(neck, int.MaxValue, In(head), p => TripPile.Between(body, head, Mathf.InverseLerp(-half, half, p.y)));
        Mesh first = plain.ToMesh("Plain", joints, root.transform), second = melted.ToMesh("Melted", joints, root.transform);
        var made = root.AddComponent<TripCopy>();
        made.Head = HeadOn(joints[head], who, joints);
        made.Head.Skin = TripPile.Hang(first, joints, root.transform);
        made.Walker = root.AddComponent<Walker>();
        made.Walker.Find(who, Walker.Hold.Side);
        (made.Who, made.Plain, made.Melted, made.Joints, made.Paths) = (who, first, second, joints, Array.ConvertAll(joints, j => PathOf(j, root.transform)));
        made.EyePlaces = Array.ConvertAll(made.Head.Eyes, e => e.parent.localPosition);
        made.SunkPlaces = new[] { TripFaces.EyeAt(person, -1f), TripFaces.EyeAt(person, 1f) };
        return Save(root, first, second);
    }

    static string Head(Speaker who)
    {
        Transform whole = Friend(who).transform;
        var (root, joints, parts) = Take(whole.Find("Body/Head"), "Trip head " + who);
        var pile = new TripPile("Open", "Brows", "Scream");
        // The root is the neck itself and turns nothing by itself.
        Transform[] all = joints.Append(root.transform).ToArray();
        foreach ((Mesh mesh, int joint, _) in parts)
            pile.Add(joints[joint].name is "Face" or "Mouth" ? Screaming(mesh, true) : mesh, joints[joint].name switch { "Face" => 2300, "Mouth" => 450, "Ball" => 160, _ => 100 }, root.transform.worldToLocalMatrix * joints[joint].localToWorldMatrix, _ => TripPile.On(joint));
        Mesh made = pile.ToMesh("Head", all, root.transform);
        HeadOn(root.transform, who, joints).Skin = TripPile.Hang(made, all, root.transform);
        return Save(root, made);
    }
}
