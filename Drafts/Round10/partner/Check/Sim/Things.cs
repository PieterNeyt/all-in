using System;
using System.Collections.Generic;
using UnityEngine.Rendering;

// The rest of Unity that two bodies, a chain and a door need.
namespace UnityEngine
{
    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 middle, Vector3 size) { center = middle; extents = size * 0.5f; }
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public Vector3 size => extents * 2f;
        public Vector3 ClosestPoint(Vector3 p) => Vector3.Max(min, Vector3.Min(max, p));
        public void Encapsulate(Vector3 p) { }
        public void Expand(float f) { }
    }

    public class Object
    {
        public string name = "";
        public static readonly List<Component> Everything = new List<Component>();
        public static void Destroy(Object o) { }
        public static T[] FindObjectsByType<T>() where T : class { var l = new List<T>(); foreach (Component c in Everything) if (c is T t) l.Add(t); return l.ToArray(); }
        public static T FindAnyObjectByType<T>() where T : class { foreach (Component c in Everything) if (c is T t) return t; return null; }
    }

    public class Material : Object { }
    public class Mesh : Object
    {
        public void SetVertices(List<Vector3> l) { }
        public void SetNormals(List<Vector3> l) { }
        public void SetColors(List<Color> l) { }
        public void SetUVs(int c, List<Vector4> l) { }
        public void SetTriangles(List<int> l, int s) { }
        public void RecalculateBounds() { }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class { List<Component> all = gameObject.All; for (int i = 0; i < all.Count; i++) if (all[i] is T t) return t; return null; }
        public T GetComponentInParent<T>() where T : class { for (Transform at = transform; at != null; at = at.parent) if (at.GetComponent<T>() is T t) return t; return null; }
        public bool TryGetComponent<T>(out T found) where T : class => (found = GetComponent<T>()) != null;
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : class { var l = new List<T>(); transform.Gather(l); return l.ToArray(); }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class Renderer : Behaviour { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class Camera : Behaviour { }
    public class Rigidbody : Component { public bool isKinematic; }

    public class GameObject : Object
    {
        public readonly List<Component> All = new List<Component>();
        public Transform transform;
        public GameObject(string name = "") { this.name = name; transform = AddComponent<Transform>(); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this, name = name }; All.Add(c); Everything.Add(c); return c; }
    }

    public class Transform : Component
    {
        public Transform parent;
        public readonly List<Transform> Children = new List<Transform>();
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public void Gather<T>(List<T> l) where T : class { foreach (Component c in gameObject.All) if (c is T t) l.Add(t); foreach (Transform c in Children) c.Gather(l); }
        public bool IsChildOf(Transform other) { for (Transform at = this; at != null; at = at.parent) if (at == other) return true; return false; }
        public void SetParent(Transform p, bool stays)
        {
            (Vector3 at, Quaternion turn) = (position, rotation);
            parent?.Children.Remove(this);
            parent = p;
            p.Children.Add(this);
            if (stays) SetPositionAndRotation(at, turn);
        }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 TransformPoint(Vector3 p) => position + rotation * p;
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 InverseTransformPoint(Vector3 p) => Quaternion.Inverse(rotation) * (p - position);
        public Vector3 TransformDirection(Vector3 p) => rotation * p;
        public Vector3 TransformDirection(float x, float y, float z) => rotation * new Vector3(x, y, z);
        public Vector3 InverseTransformDirection(Vector3 p) => Quaternion.Inverse(rotation) * p;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 eulerAngles => rotation.eulerAngles;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion q) { localPosition = p; localRotation = q; }
        public void Rotate(float x, float y, float z) => localRotation *= Quaternion.Euler(x, y, z);
    }

    public static class Time { public static float time, deltaTime; public static int frameCount; }
    public static class Random
    {
        public static System.Random Dice = new System.Random(1);
        public static float value => (float)Dice.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => Dice.Next(a, b);
    }
    public class AudioClip : Object { public static AudioClip Create(string n, int l, int c, int r, bool s) => new AudioClip(); public void SetData(float[] f, int o) { } }
    public class AudioSource : Behaviour { public float pitch; public void PlayOneShot(AudioClip c, float l = 1f) { } }
    public struct RenderParams { public RenderParams(Material m) { worldBounds = default; receiveShadows = true; shadowCastingMode = ShadowCastingMode.On; } public Bounds worldBounds; public bool receiveShadows; public ShadowCastingMode shadowCastingMode; }
    public static class Graphics
    {
        public static void RenderMeshInstanced(RenderParams p, Mesh mesh, int sub, Matrix4x4[] all, int count) { }
        public static void RenderMesh(RenderParams p, Mesh mesh, int sub, Matrix4x4 at) { }
    }
    public enum CursorLockMode { None, Locked }
    public static class Cursor { public static CursorLockMode lockState; }
}

namespace UnityEngine.UI { public class Text : Behaviour { public string text; } }
