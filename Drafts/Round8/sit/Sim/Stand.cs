using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Stands in for what only exists in the editor and the game.
public class Model
{
    public static bool ForFilm;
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
        mesh.SetVertices(rest.Points);
        joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        joint.gameObject.AddComponent<MeshRenderer>();
        return joint;
    }

    public void Copy(Transform part, Vector3 place) { }
    public static Func<Vector3, Vector3> Jaw(float lip) => p => p;
    public static Func<Vector3, Vector3> Brows(float height) => p => p;
    public GameObject Save() => Root;
}

public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald }
public static class Plan { public static float Slope(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; public static float Over(float z) => 0f; public static float OnStairs(float z) => 0f; }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => 0f; public Vector3 At(float t) => default; }
public class Face { public Transform[] Lids; public void Show(float a, float b, float c, Vector2 d, float e) { } }
