using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The few things that only the scares need: a hand, half a face, the chain above the chandelier, and four portraits that look the other way.
public static class ScareModels
{
    static readonly Paint Pale = Paint.Of("#c9c2ae", 0.4f), Glove = Paint.Of("#a8a293", 0.06f).Worn(Pattern.Cloth, 0.6f, 6f), Hollow = Paint.Of("#0d090a", 0.3f), White = Paint.Of("#efe9d2", 0.7f, 0f, 0.25f), Ink = Paint.Of("#050405", 0.6f), Tooth = Paint.Of("#d8cda0", 0.5f), Iron = Paint.Of("#24232a", 0.5f, 0.65f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // After the portraits.
    public static string Make() => string.Join("\n", Enumerable.Range(1, 4).Select(Turned).Prepend(Model.Report(Mount(), 1000)).Prepend(Model.Report(Face(), 4000)).Prepend(Model.Report(Hand(), 4000)));

    // The palm down, the fingers along +z. The origin is the wrist.
    static GameObject Hand()
    {
        var model = new Model("Scare hand");
        model.Part("Hand", null, Vector3.zero, People.Glove(Glove, 1f), Quaternion.LookRotation(Vector3.left, Vector3.back));
        var sleeve = new Sculpt();
        new Volume().Limb(V(0f, 0.005f, -0.05f), V(0f, 0.02f, -0.42f), 0.044f, 0.052f).Limb(V(0f, 0.02f, -0.42f), V(0f, 0.04f, -0.85f), 0.052f, 0.06f).Skin(sleeve, Visitor.Cloth, 0.022f);
        new Volume().Limb(V(0f, 0.004f, -0.03f), V(0f, 0.005f, -0.055f), 0.05f, 0.05f, 0.005f).Skin(sleeve, Visitor.Gold, 0.016f);
        model.Part("Sleeve", null, Vector3.zero, sleeve);
        return model.Save();
    }

    // Looks around the edge of a door, along +z. The origin is between the eyes.
    static GameObject Face()
    {
        var model = new Model("Scare face");
        var s = new Sculpt();
        var face = new Volume().Ball(V(0f, 0.02f, -0.03f), V(0.075f, 0.1f, 0.08f)).Ball(V(0f, -0.09f, -0.01f), V(0.055f, 0.07f, 0.06f), 0.05f).Limb(V(0f, -0.14f, -0.05f), V(0f, -0.3f, -0.1f), 0.032f, 0.036f, 0.03f)
            .Limb(V(0f, 0f, 0.045f), V(0f, -0.045f, 0.056f), 0.007f, 0.011f, 0.015f);
        foreach (float side in new[] { -1f, 1f }) face.CarveBall(V(side * 0.032f, 0f, 0.052f), V(0.024f, 0.021f, 0.026f), 0.012f).CarveBall(V(side * 0.052f, -0.055f, 0.05f), V(0.014f, 0.03f, 0.014f), 0.02f);
        face.Skin(s, Pale, 0.0115f);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 eye = V(side * 0.032f, 0f, 0.027f);
            new Volume().Ball(eye, Vector3.one * 0.0175f).Skin(s, White, 0.006f);
            s.Lathe(Ink, eye + V(0f, 0f, 0.0168f), Vector3.forward, 12, new Vector2(0.0042f, 0f), new Vector2(0.003f, 0.0015f), new Vector2(0f, 0.002f));
        }
        // Wider than a mouth should be, and very happy to see you.
        Vector3 Lip(float u, float lift) => face.Touch(V(u * 0.052f, -0.098f + 0.024f * u * u + lift, 0.3f), Vector3.back);
        s.Tube(Hollow, Enumerable.Range(0, 13).Select(i => Lip(i / 6f - 1f, 0f)).ToArray(), t => 0.002f + 0.0095f * Mathf.Sin(t * Mathf.PI), 8);
        for (int i = 0; i < 12; i++)
        {
            float u = (i - 5.5f) / 6.6f;
            s.Box(Tooth, Lip(u, 0f) + V(0f, 0f, 0.0085f), V(0.0032f, 0.0068f * (1f - 0.5f * u * u), 0.002f), 0.001f);
        }
        // The fingers of one hand hold on to the edge, below the chin.
        var fingers = new Volume();
        for (int i = 0; i < 4; i++)
        {
            float y = -0.23f - i * 0.024f;
            fingers.Limb(V(-0.05f, y, -0.06f), V(-0.062f, y + 0.004f, 0.01f), 0.0105f, 0.0105f, 0.003f).Limb(V(-0.062f, y + 0.004f, 0.01f), V(-0.1f, y, 0.008f), 0.0105f, 0.0085f, 0.003f);
        }
        fingers.Skin(s, Pale, 0.007f);
        model.Part("Face", null, Vector3.zero, s, Quaternion.Euler(0f, 0f, -13f));
        return model.Save();
    }

    // Hidden in the ceiling until the chandelier comes down a bit.
    static GameObject Mount()
    {
        var model = new Model("Scare mount");
        var s = new Sculpt();
        for (int i = 0; i < 9; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i % 2 * 90f, 0f);
            s.Tube(Iron, Enumerable.Range(0, 13).Select(k => turn * V(Mathf.Cos(k * Mathf.PI / 6f) * 0.045f, 0.1f + i * 0.19f + Mathf.Sin(k * Mathf.PI / 6f) * 0.115f, 0f)).ToArray(), t => 0.014f, 6);
        }
        model.Part("Chain", null, Vector3.zero, s);
        return model.Save();
    }

    // The same painting, but the head has turned to the side. The far half sinks into the canvas, just as it should.
    static string Turned(int number)
    {
        var portrait = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/Portrait {number}.prefab");
        var turned = new GameObject($"Portrait {number} turned");
        string meshes = $"{Model.Folder}/{turned.name} meshes.asset";
        AssetDatabase.DeleteAsset(meshes);
        foreach (MeshFilter part in portrait.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = Object.Instantiate(part.sharedMesh);
            mesh.name = part.name;
            Turn(mesh);
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshes) == null) AssetDatabase.CreateAsset(mesh, meshes);
            else AssetDatabase.AddObjectToAsset(mesh, meshes);
            GameObject copy = Object.Instantiate(part.gameObject, turned.transform);
            copy.name = part.name;
            copy.transform.SetLocalPositionAndRotation(part.transform.localPosition, part.transform.localRotation);
            copy.GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        PrefabUtility.SaveAsPrefabAsset(turned, $"{Model.Folder}/{turned.name}.prefab");
        Object.DestroyImmediate(turned);
        return $"Portrait {number} turned";
    }

    // Everything that stands out of the canvas, from the shoulders up. The frame begins at 0.326.
    static void Turn(Mesh mesh)
    {
        const float canvas = 0.0285f, most = 36f;
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        mesh.GetVertices(points);
        mesh.GetNormals(normals);
        var middle = V(0f, 0f, 0.03f);
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 p = points[i];
            if (p.z < canvas || Mathf.Abs(p.x) > 0.31f || p.y > 0.415f || p.y < -0.32f) continue;
            Quaternion turn = Quaternion.Euler(0f, -most * Mathf.SmoothStep(0f, 1f, (p.y + 0.32f) / 0.15f), 0f);
            points[i] = middle + turn * (p - middle);
            normals[i] = turn * normals[i];
        }
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();
    }
}
