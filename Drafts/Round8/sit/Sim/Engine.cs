using System;
using System.Collections.Generic;
using System.Linq;

// Just enough of Unity to make the figures and move them without the editor.
namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16, UInt32 }
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
}

namespace UnityEngine
{
    using UnityEngine.Rendering;

    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }

    public static class Mathf
    {
        public const float PI = 3.14159274f, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Tan(float a) => MathF.Tan(a);
        public static float Asin(float a) => MathF.Asin(a);
        public static float Atan(float a) => MathF.Atan(a);
        public static float Ceil(float a) => MathF.Ceiling(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static float Round(float a) => MathF.Round(a);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static int Abs(int a) => Math.Abs(a);
        public static float Acos(float a) => MathF.Acos(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Floor(float a) => MathF.Floor(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float a, float low, float high) => a < low ? low : a > high ? high : a;
        public static int Clamp(int a, int low, int high) => a < low ? low : a > high ? high : a;
        public static float Clamp01(float a) => Clamp(a, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float SmoothDamp(float now, float target, ref float speed, float time, float most, float delta)
        {
            time = Max(0.0001f, time);
            float omega = 2f / time, x = omega * delta, exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), change = Clamp(now - target, -most * time, most * time), goal = now - change, temp = (speed + omega * change) * delta;
            speed = (speed - omega * temp) * exp;
            float output = goal + (change + temp) * exp;
            if (target - now > 0f == output > target) { output = target; speed = 0f; }
            return output;
        }
        public static float SmoothDampAngle(float now, float target, ref float speed, float time, float most, float delta) => SmoothDamp(now, now + DeltaAngle(now, target), ref speed, time, most, delta);
        // Not the same noise, but as slow and as large.
        public static float PerlinNoise(float x, float y) => 0.5f + 0.22f * (Sin(x * 2.1f + y * 7.3f) + Sin(x * 3.7f + y * 3.1f));
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => magnitude > 1e-5f ? this * (1f / magnitude) : zero;
        public static Vector2 zero => default;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 operator *(float b, Vector2 a) => a * b;
        public static Vector2 operator /(Vector2 a, float b) => a * (1f / b);
        public static Vector2 operator -(Vector2 a) => a * -1f;
        public static Vector2 one => new Vector2(1f, 1f);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 SmoothDamp(Vector2 a, Vector2 b, ref Vector2 v, float time, float most, float delta) => new Vector2(Mathf.SmoothDamp(a.x, b.x, ref v.x, time, most, delta), Mathf.SmoothDamp(a.y, b.y, ref v.y, time, most, delta));
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) : this(x, y, 0f) { }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public void Normalize() => this = normalized;
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) => MathF.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Lerp(a, b, t).normalized * Mathf.Lerp(a.magnitude, b.magnitude, t);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - n * (Dot(v, n) / Mathf.Max(n.sqrMagnitude, 1e-12f));
        public static Vector3 ClampMagnitude(Vector3 v, float most) => v.magnitude > most ? v.normalized * most : v;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) => (b - a).magnitude <= d ? b : a + (b - a).normalized * d;
        public static Vector3 SmoothDamp(Vector3 a, Vector3 b, ref Vector3 v, float time, float most, float delta) => new Vector3(Mathf.SmoothDamp(a.x, b.x, ref v.x, time, most, delta), Mathf.SmoothDamp(a.y, b.y, ref v.y, time, most, delta), Mathf.SmoothDamp(a.z, b.z, ref v.z, time, most, delta));
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-11f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object other) => other is Vector3 v && this == v;
        public override int GetHashCode() => 0;
        public override string ToString() => FormattableString.Invariant($"({x:0.000}, {y:0.000}, {z:0.000})");
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        Quaternion Unit() { float l = MathF.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x / l, y / l, z / l, w / l); }
        public static Quaternion AngleAxis(float angle, Vector3 axis) { axis = axis.normalized; float h = angle * Mathf.Deg2Rad / 2f, s = MathF.Sin(h); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 v) => Euler(v.x, v.y, v.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) => AngleAxis(Vector3.Angle(a, b), Vector3.Cross(a, b).sqrMagnitude < 1e-10f ? Vector3.right : Vector3.Cross(a, b));
        public static Quaternion LookRotation(Vector3 forward) => LookRotation(forward, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            Vector3 r = Vector3.Cross(up, f).normalized;
            if (r == Vector3.zero) return FromToRotation(Vector3.forward, f);
            Vector3 u = Vector3.Cross(f, r);
            float t = r.x + u.y + f.z;
            if (t > 0f) { float s = MathF.Sqrt(t + 1f) * 2f; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4f).Unit(); }
            if (r.x > u.y && r.x > f.z) { float s = MathF.Sqrt(1f + r.x - u.y - f.z) * 2f; return new Quaternion(s / 4f, (r.y + u.x) / s, (f.x + r.z) / s, (u.z - f.y) / s).Unit(); }
            if (u.y > f.z) { float s = MathF.Sqrt(1f + u.y - r.x - f.z) * 2f; return new Quaternion((r.y + u.x) / s, s / 4f, (u.z + f.y) / s, (f.x - r.z) / s).Unit(); }
            { float s = MathF.Sqrt(1f + f.z - r.x - u.y) * 2f; return new Quaternion((f.x + r.z) / s, (u.z + f.y) / s, s / 4f, (r.y - u.x) / s).Unit(); }
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
            if (d < 0f) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1f - t, q = t;
            if (d < 0.9995f) { float o = MathF.Acos(d); (p, q) = (MathF.Sin(o * p) / MathF.Sin(o), MathF.Sin(o * q) / MathF.Sin(o)); }
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).Unit();
        }
        public Vector3 eulerAngles { get { Vector3 f = this * Vector3.forward; return new Vector3(0f, Mathf.Repeat(MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, 360f), 0f); } }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); return u * (2f * Vector3.Dot(u, v)) + v * (q.w * q.w - u.sqrMagnitude) + Vector3.Cross(u, v) * (2f * q.w); }
    }

    public struct Matrix4x4
    {
        public Vector3 Place, Scale; public Quaternion Turn;
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => new Matrix4x4 { Place = p, Turn = q, Scale = s };
        public Vector3 MultiplyPoint3x4(Vector3 p) => Place + Turn * new Vector3(p.x * Scale.x, p.y * Scale.y, p.z * Scale.z);
        public Vector3 Normal(Vector3 n) => (Turn * new Vector3(n.x / Scale.x, n.y / Scale.y, n.z / Scale.z)).normalized;
    }

    public struct Color
    {
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0f, 0f, 0f);
        static float Line(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Line(r), Line(g), Line(b), a);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string hex, out Color color)
        {
            int n = Convert.ToInt32(hex.Substring(1), 16);
            color = new Color((n >> 16 & 255) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
            return true;
        }
    }

    public struct Bounds { public Bounds(Vector3 a, Vector3 b) { } public void Encapsulate(Vector3 p) { } public void Expand(float f) { } }

    public class Object { public string name = ""; public static void Destroy(Object o) { } }

    public class Material : Object { }

    public class Mesh : Object
    {
        public Vector3[] vertices, normals; public Color[] colors; public int[] triangles; public IndexFormat indexFormat; public Vector4[] surfaces;
        public void SetVertices(List<Vector3> l) => vertices = l.ToArray();
        public void SetNormals(List<Vector3> l) => normals = l.ToArray();
        public void SetColors(List<Color> l) => colors = l.ToArray();
        public void SetUVs(int c, List<Vector4> l) { if (c == 0) surfaces = l.ToArray(); }
        public void SetUVs(int c, Vector4[] l) { if (c == 0) surfaces = l; }
        public void SetTriangles(List<int> l, int s) => triangles = l.ToArray();
        public void RecalculateBounds() { }
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.All.OfType<T>().FirstOrDefault();
        public bool TryGetComponent<T>(out T found) where T : class => (found = GetComponent<T>()) != null;
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : class { var l = new List<T>(); transform.Gather(l, hidden); return l.ToArray(); }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class Renderer : Behaviour { public Material sharedMaterial; public ShadowCastingMode shadowCastingMode = ShadowCastingMode.On; }
    public class MeshRenderer : Renderer { }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Collider : Component { }
    public class CharacterController : Collider { }
    public class Camera : Behaviour { }
    public class Light : Behaviour { public float intensity; }

    public class GameObject : Object
    {
        public readonly List<Component> All = new List<Component>();
        public Transform transform; public bool activeSelf = true;
        public GameObject(string name = "") { this.name = name; transform = AddComponent<Transform>(); transform.name = name; }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this, name = name }; All.Add(c); return c; }
        public T[] GetComponentsInChildren<T>(bool hidden = false) where T : class => transform.GetComponentsInChildren<T>(hidden);
    }

    public class Transform : Component
    {
        public Transform parent; public readonly List<Transform> Children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public void Gather<T>(List<T> l, bool hidden) where T : class { if (!hidden && !gameObject.activeSelf) return; l.AddRange(gameObject.All.OfType<T>()); foreach (Transform c in Children) c.Gather(l, hidden); }
        public Transform Find(string which) => Children.Find(c => c.name == which);
        public void SetParent(Transform p, bool stays) { parent = p; p.Children.Add(this); }
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 lossyScale => parent == null ? localScale : new Vector3(parent.lossyScale.x * localScale.x, parent.lossyScale.y * localScale.y, parent.lossyScale.z * localScale.z);
        public Vector3 TransformPoint(Vector3 p) => position + rotation * new Vector3(p.x * lossyScale.x, p.y * lossyScale.y, p.z * lossyScale.z);
        public Vector3 InverseTransformPoint(Vector3 p) { Vector3 q = Quaternion.Inverse(rotation) * (p - position); return new Vector3(q.x / lossyScale.x, q.y / lossyScale.y, q.z / lossyScale.z); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 eulerAngles => rotation.eulerAngles;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public void Rotate(float x, float y, float z) => localRotation *= Quaternion.Euler(x, y, z);
    }

    public enum QueryTriggerInteraction { Ignore }
    public struct RaycastHit { public Vector3 point, normal; public Collider collider; }
    public static class Physics
    {
        public const int DefaultRaycastLayers = 0;
        // A flat floor, and a table in front of whoever stands in the middle.
        public static float Table;
        public static bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float far, int layers, QueryTriggerInteraction q)
        {
            float high = Table > 0f && from.z > 0.45f && from.z < 1.2f && MathF.Abs(from.x) < 0.8f ? Table : 0f;
            hit = new RaycastHit { point = new Vector3(from.x, high, from.z), normal = Vector3.up };
            return from.y >= high && from.y - high <= far;
        }
    }
    public static class Time { public static float time, deltaTime; }
    public static class Random { public static float Range(float a, float b) => a; public static int Range(int a, int b) => a; }
    public class AudioClip : Object { public static AudioClip Create(string n, int l, int c, int r, bool s) => new AudioClip(); public void SetData(float[] f, int o) { } }
    public class AudioSource : Behaviour { public float pitch; public void Play() { }
        public void PlayOneShot(AudioClip c, float l) { } }
    public struct RenderParams { public RenderParams(Material m) { worldBounds = default; receiveShadows = true; shadowCastingMode = ShadowCastingMode.On; } public Bounds worldBounds; public bool receiveShadows; public ShadowCastingMode shadowCastingMode; }
    public static class Graphics
    {
        public static readonly List<(Mesh, Matrix4x4)> Drawn = new List<(Mesh, Matrix4x4)>();
        public static void RenderMeshInstanced(RenderParams p, Mesh mesh, int sub, Matrix4x4[] all, int count) { for (int i = 0; i < count; i++) Drawn.Add((mesh, all[i])); }
        public static void RenderMesh(RenderParams p, Mesh mesh, int sub, Matrix4x4 at) => Drawn.Add((mesh, at));
    }
}
