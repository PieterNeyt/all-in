using System;
using System.Collections.Generic;
using UnityEngine;

// Stands in for the editor, with a mouth that opens and brows that go up as in the game.
public class Model
{
    public static bool ForFilm;
    public static float Open, Raised;
    public readonly GameObject Root;
    public Model(string name) => Root = new GameObject(name);
    public Transform Joint(string name, Transform parent, Vector3 place, Quaternion? turn = null)
    {
        Transform joint = new GameObject(name).transform;
        joint.SetParent(parent ?? Root.transform, false);
        (joint.localPosition, joint.localRotation) = (place, turn ?? Quaternion.identity);
        return joint;
    }
    public Transform Part(string name, Transform parent, Vector3 place, Sculpt sculpt, Quaternion? turn = null)
    {
        Transform joint = Joint(name, parent, place, turn);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = sculpt.ToMesh(name);
        joint.gameObject.AddComponent<MeshRenderer>();
        return joint;
    }
    public Transform Living(string name, Transform parent, Sculpt rest, Sculpt fullest, params (string name, Sculpt shape)[] shapes)
    {
        Transform joint = Joint(name, parent, Vector3.zero);
        Mesh mesh = fullest.ToMesh(name);
        var points = new List<Vector3>();
        for (int i = 0; i < rest.Points.Count; i++) points.Add(rest.Points[i] + (shapes[0].shape.Points[i] - rest.Points[i]) * Open + (name == "Face" ? (shapes[1].shape.Points[i] - rest.Points[i]) * Raised : Vector3.zero));
        mesh.SetVertices(points);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>();
        return joint;
    }
    public static Func<Vector3, Vector3> Jaw(float lip) => p =>
        p + new Vector3(0f, -0.019f, -0.004f) * (Mathf.SmoothStep(0f, 1f, (lip - p.y) / 0.02f) * Mathf.SmoothStep(0f, 1f, (p.y + 0.03f) / 0.05f) * Mathf.SmoothStep(0f, 1f, p.z / 0.05f));
    public static Func<Vector3, Vector3> Brows(float height) => p =>
        p + new Vector3(0f, 0.016f, 0f) * (Mathf.SmoothStep(0f, 1f, p.z / 0.07f) * Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x) - 0.045f) / 0.04f, 2f) - Mathf.Pow((p.y - height) / 0.022f, 2f)));
    public GameObject Save() => Root;
}
public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public static class Plan { public static float Slope(float z) => 0f; public static float Over(float z) => 0f; public static bool Stairs; public static float OnStairs(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => 0f; public Vector3 At(float t) => default; }
public class Face { public class Shape { public void Show(float a, float b) { } } public Shape Skin, Mouth; public Transform[] Eyes, Lids; public Quaternion[] LidRest; }
