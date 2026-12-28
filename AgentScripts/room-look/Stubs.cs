// The few things of Unity and of the game that the makers of the models need, so that a room can be made, counted and seen without the Editor. The sums turn the same way as those of Unity.
using System;
using System.Collections.Generic;
using System.Linq;

public enum Size : byte { Small, Medium, Large }
public enum HideKind : byte { Cupboard, Low, Gap }
public enum StashKind : byte { Open, Inside, Below, Behind }

namespace UnityEngine.Rendering { public enum IndexFormat { UInt16, UInt32 } }

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity, Epsilon = 1e-45f;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Tan(float a) => MathF.Tan(a);
        public static float Asin(float a) => MathF.Asin(a);
        public static float Acos(float a) => MathF.Acos(a);
        public static float Atan(float a) => MathF.Atan(a);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Log(float a) => MathF.Log(a);
        public static float Log(float a, float b) => MathF.Log(a, b);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Abs(float a) => MathF.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Floor(float a) => MathF.Floor(a);
        public static float Ceil(float a) => MathF.Ceiling(a);
        public static float Round(float a) => MathF.Round(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Min(params float[] a) => a.Min();
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(params float[] a) => a.Max();
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float a, float low, float high) => a < low ? low : a > high ? high : a;
        public static int Clamp(int a, int low, int high) => a < low ? low : a > high ? high : a;
        public static float Clamp01(float a) => Clamp(a, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float t) => a == b ? 0f : Clamp01((t - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
        public static float Repeat(float t, float length) => Clamp(t - Floor(t / length) * length, 0f, length);
        public static float PingPong(float t, float length) => length - Abs(Repeat(t, length * 2f) - length);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float MoveTowards(float a, float b, float most) => Abs(b - a) <= most ? b : a + Sign(b - a) * most;
        public static bool Approximately(float a, float b) => Abs(a - b) < 1e-6f;
        public static float PerlinNoise(float x, float y)
        {
            static float At(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h >> 8) % 1000u / 999f; }
            int a = FloorToInt(x), b = FloorToInt(y);
            float u = SmoothStep(0f, 1f, x - a), v = SmoothStep(0f, 1f, y - b);
            return Lerp(Lerp(At(a, b), At(a + 1, b), u), Lerp(At(a, b + 1), At(a + 1, b + 1), u), v);
        }
    }

    public struct Vector2 : IEquatable<Vector2>
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 up => new Vector2(0f, 1f);
        public static Vector2 right => new Vector2(1f, 0f);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public float this[int i] { get => i == 0 ? x : y; set { if (i == 0) x = value; else y = value; } }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 Perpendicular(Vector2 a) => new Vector2(-a.y, a.x);
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 operator *(float b, Vector2 a) => a * b;
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator /(Vector2 a, float b) => new Vector2(a.x / b, a.y / b);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 a) => new Vector2(a.x, a.y);
        public static implicit operator Vector3(Vector2 a) => new Vector3(a.x, a.y, 0f);
        public bool Equals(Vector2 o) => x == o.x && y == o.y;
        public override bool Equals(object o) => o is Vector2 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y);
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) : this(x, y, 0f) { }
        public static Vector3 zero => default;
        public static Vector3 ClampMagnitude(Vector3 a, float most) => a.magnitude > most ? a.normalized * most : a;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;
        public void Normalize() => this = normalized;
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) => MathF.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Lerp(a, b, t).normalized * Mathf.Lerp(a.magnitude, b.magnitude, t);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Project(Vector3 a, Vector3 b) => b * (Dot(a, b) / Dot(b, b));
        public static Vector3 ProjectOnPlane(Vector3 a, Vector3 n) => a - Project(a, n);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float most) => (b - a).magnitude <= most ? b : a + (b - a).normalized * most;
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => FormattableString.Invariant($"({x:0.00}, {y:0.00}, {z:0.00})");
    }

    public struct Vector3Int : IEquatable<Vector3Int>
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3Int RoundToInt(Vector3 a) => new Vector3Int(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(a.z));
        public static Vector3Int FloorToInt(Vector3 a) => new Vector3Int(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y), Mathf.FloorToInt(a.z));
        public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new Vector3Int(a.x + b.x, a.y + b.y, a.z + b.z);
        public bool Equals(Vector3Int o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3Int v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public float sqrMagnitude => x * x + y * y + z * z + w * w;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float Dot(Vector4 a, Vector4 b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static Vector4 operator *(Vector4 a, float b) => new Vector4(a.x * b, a.y * b, a.z * b, a.w * b);
        public static Vector4 operator /(Vector4 a, float b) => a * (1f / b);
        public static bool operator ==(Vector4 a, Vector4 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public override bool Equals(object o) => o is Vector4 v && this == v;
        public override int GetHashCode() => HashCode.Combine(x, y, z, w);
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0f, 0f, 0f);
        public static Color white => new Color(1f, 1f, 1f);
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b;
        static float Linear(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Linear(r), Linear(g), Linear(b), a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return x + (y + x * -1f) * t; }
        public static Color operator +(Color x, Color y) => new Color(x.r + y.r, x.g + y.g, x.b + y.b, x.a + y.a);
        public static Color operator *(Color x, float y) => new Color(x.r * y, x.g * y, x.b * y, x.a * y);
        public static Color operator *(float y, Color x) => x * y;
        public static Color operator *(Color x, Color y) => new Color(x.r * y.r, x.g * y.g, x.b * y.b, x.a * y.a);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static implicit operator Color(Vector4 c) => new Color(c.x, c.y, c.z, c.w);
    }

    public static class ColorUtility
    {
        public static bool TryParseHtmlString(string hex, out Color color)
        {
            int n = Convert.ToInt32(hex.Substring(1), 16);
            color = new Color((n >> 16) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
            return hex.Length == 7;
        }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b);
        public float xMin => x;
        public float yMin => y;
        public float xMax => x + width;
        public float yMax => y + height;
        public Vector2 center => new Vector2(x + width / 2f, y + height / 2f);
        public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
        public bool Overlaps(Rect o) => o.xMax > xMin && o.xMin < xMax && o.yMax > yMin && o.yMin < yMax;
    }

    public struct Bounds
    {
        public Vector3 min, max;
        public Bounds(Vector3 center, Vector3 size) { min = center - size / 2f; max = center + size / 2f; }
        public Vector3 center => (min + max) / 2f;
        public Vector3 size => max - min;
        public Vector3 extents => size / 2f;
        public void Encapsulate(Vector3 p) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        public Quaternion normalized { get { float m = MathF.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x / m, y / m, z / m, w / m); } }
        public static Quaternion AngleAxis(float degrees, Vector3 axis) { axis = axis.normalized; float h = degrees * Mathf.Deg2Rad / 2f, s = MathF.Sin(h); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h)); }
        public static Quaternion Euler(Vector3 a) => Euler(a.x, a.y, a.z);
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, s = d < 0f ? -t : t, r = 1f - t;
            return new Quaternion(a.x * r + b.x * s, a.y * r + b.y * s, a.z * r + b.z * s, a.w * r + b.w * s).normalized;
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            (a, b) = (a.normalized, b.normalized);
            float d = Vector3.Dot(a, b);
            if (d < -0.99999f) return AngleAxis(180f, Vector3.Cross(a, MathF.Abs(a.x) < 0.9f ? Vector3.right : Vector3.up));
            Vector3 c = Vector3.Cross(a, b);
            return new Quaternion(c.x, c.y, c.z, 1f + d).normalized;
        }
        public static Quaternion LookRotation(Vector3 forward) => LookRotation(forward, Vector3.up);
        public static Quaternion LookRotation(Vector3 forward, Vector3 up)
        {
            Vector3 f = forward.normalized, r = Vector3.Cross(up, f);
            r = r.sqrMagnitude < 1e-8f ? Vector3.right : r.normalized;
            Quaternion first = FromToRotation(Vector3.forward, f);
            Vector3 now = first * Vector3.right;
            float angle = MathF.Atan2(Vector3.Dot(Vector3.Cross(now, r), f), Vector3.Dot(now, r)) * Mathf.Rad2Deg;
            return AngleAxis(angle, f) * first;
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); Vector3 t = Vector3.Cross(u, v) * 2f; return v + t * q.w + Vector3.Cross(u, t); }
    }

    public class Mesh
    {
        public string name;
        public Rendering.IndexFormat indexFormat;
        public Vector3[] vertices, normals;
        public Color[] colors;
        public Vector4[] surfaces, seconds;
        public int[] triangles;
        public int subMeshCount = 1;
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetUVs(int channel, List<Vector4> v) { if (channel == 0) surfaces = v.ToArray(); else seconds = v.ToArray(); }
        public void SetTriangles(List<int> t, int sub) => triangles = t.ToArray();
        public struct LodSelectionCurve { public float lodSlope, lodBias; }
        public LodSelectionCurve lodSelectionCurve;
        public int lodCount = 1;
        public Bounds bounds { get { var all = new Bounds(vertices[0], Vector3.zero); foreach (Vector3 v in vertices) all.Encapsulate(v); return all; } }
        public void SetTriangles(List<int> t, int sub, bool bounds) => triangles = t.ToArray();
        public void SetLods(MeshLodRange[] all, int sub) { }
        public void GetUVs(int channel, List<Vector4> to) => to.AddRange(channel == 0 ? surfaces : seconds);
        public void RecalculateBounds() { }
    }

    public readonly struct MeshLodRange { public readonly uint indexStart, indexCount; public MeshLodRange(uint start, uint count) => (indexStart, indexCount) = (start, count); }

    public class Component { public GameObject gameObject; public Transform transform => gameObject.transform; public string name => gameObject.name; }
    public class MeshFilter : Component { public Mesh sharedMesh => gameObject.Mesh; }

    public class Transform : Component, System.Collections.IEnumerable
    {
        public Transform parent;
        public readonly List<Transform> Children = new List<Transform>();
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 position => parent == null ? localPosition : parent.TransformPoint(localPosition);
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Transform Find(string path) => path.Split('/').Aggregate(this, (at, name) => at?.Children.Find(c => c.name == name));
        public Vector3 TransformPoint(Vector3 p) => position + rotation * p;
        public string Name => name;
        public System.Collections.IEnumerator GetEnumerator() => Children.GetEnumerator();
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public T[] GetComponentsInChildren<T>(bool hidden) where T : Component, new() => gameObject.All().Where(g => typeof(T) != typeof(MeshFilter) || g.Mesh != null).Select(g => new T { gameObject = g }).ToArray();
        public Vector3 InverseTransformPoint(Vector3 p) => Quaternion.Inverse(rotation) * (p - position);
        public Vector3 TransformDirection(Vector3 p) => rotation * p;
        public Vector3 InverseTransformDirection(Vector3 p) => Quaternion.Inverse(rotation) * p;
        public void SetParent(Transform to, bool stays) { parent = to; to.Children.Add(this); }
    }

    public class GameObject
    {
        public string name;
        public readonly Transform transform;
        public Mesh Mesh;
        public void SetActive(bool isOn) { }
        public GameObject(string name) { this.name = name; transform = new Transform { gameObject = this }; }
        public T[] GetComponentsInChildren<T>(bool hidden) where T : Component, new() => transform.GetComponentsInChildren<T>(hidden);
        public IEnumerable<GameObject> All() => transform.Children.SelectMany(c => c.gameObject.All()).Prepend(this);
    }
}

namespace UnityEditor { public class MenuItemAttribute : System.Attribute { public MenuItemAttribute(string name) { } } }

// As Model.cs, without files: whatever is saved can be found by its name.
public class Model
{
    public static bool ForFilm, ForBake;
    public static readonly Dictionary<string, UnityEngine.GameObject> Saved = new Dictionary<string, UnityEngine.GameObject>();
    public UnityEngine.GameObject Root { get; }
    public Model(string name) => Root = new UnityEngine.GameObject(name);

    public UnityEngine.Transform Joint(string name, UnityEngine.Transform parent, UnityEngine.Vector3 place, UnityEngine.Quaternion? turn = null)
    {
        UnityEngine.Transform joint = new UnityEngine.GameObject(name).transform;
        joint.SetParent(parent ?? Root.transform, false);
        (joint.localPosition, joint.localRotation) = (place, turn ?? UnityEngine.Quaternion.identity);
        return joint;
    }

    public UnityEngine.Transform Part(string name, UnityEngine.Transform parent, UnityEngine.Vector3 place, Sculpt sculpt, UnityEngine.Quaternion? turn = null)
    {
        UnityEngine.Transform joint = Joint(name, parent, place, turn);
        Sculpt own = sculpt.Taken();
        Sculpt.Lighten(1f, own);
        joint.gameObject.Mesh = own.ToMesh(name);
        return joint;
    }

    public UnityEngine.Transform Spread(string name, UnityEngine.Transform parent, UnityEngine.Vector3 place, Sculpt sculpt, UnityEngine.Quaternion? turn = null)
    {
        Sculpt.Lighten(1f, sculpt);
        UnityEngine.Transform first = null;
        foreach (Sculpt piece in sculpt.Apart(8f)) first = first == null ? Part(name, parent, place, piece, turn) : Part(name, first, UnityEngine.Vector3.zero, piece).parent;
        return first;
    }

    public void Copy(UnityEngine.Transform part, UnityEngine.Vector3 place) => Joint(part.name, part.parent, place, part.localRotation).gameObject.Mesh = part.gameObject.Mesh;

    public UnityEngine.GameObject Save() => Saved[Root.name] = Root;
}

public static partial class Shared { public static UnityEngine.GameObject[] TornDoorways() => new UnityEngine.GameObject[0]; }

// What the models of the tasks take from the game, which is not made here.
public class Person { public float Nose = 1f; public Paint Skin, Hair; }
public static class TripBodies
{
    public static Person Of(Speaker who) => new Person { Skin = Paint.Of(who == Speaker.Nerd ? "#c99a7c" : "#a8795a", 0.3f), Hair = Paint.Of(who == Speaker.Nerd ? "#6b3a1c" : "#1c1410", 0.2f) };
}
public enum Speaker { Driver, Nerd, Tourist, Bro }
public static class Crew { public const int Most = 4; }
public static class GambleTable { public const int Everything = 3; public static readonly int[] Amounts = { 1, 5, 10 }; }
public static class EventRules { public static uint Mixed(uint z) => z; }
public static class SeasonSoup { public const int Kinds = 4; }
public static class MaidenKeys { public const int Many = 5; }
public static class HoistChandelier { public const float TiedAt = 1.15f, Low = 2.75f, High = 4.9f; }
public static class ThroneRoom { public static readonly Paint Gold = Paint.Of("#c8943a", 0.62f, 0.85f).With(Pattern.Metal, "#5a3a16", 2.5f); }
public static class ThroneThings { public static RoomPlan.Piece Lone(string model, UnityEngine.Vector3 at, float turn = 0f) => new RoomPlan.Piece { Things = new[] { new RoomPlan.Spot(model, at, turn) } }; }
public static class LooseChairs { public const float Edge = 0.21f; }
public static class SewVeil { public const int Stitches = 12; public const float Apart = 0.025f; public static float HighOf(float i) => Apart * ((Stitches - 1) / 2f - i); public static float HalfOf(float i) => 0.05f * UnityEngine.Mathf.Sin(UnityEngine.Mathf.PI * (i + 0.5f) / Stitches); }
public enum Pen { Host, Neat }
public class Ink
{
    public const float LineHigh = 1f;
    public readonly System.Collections.Generic.List<UnityEngine.Vector3> Points = new();
    public readonly System.Collections.Generic.List<int> Triangles = new();
    public Ink(int seed) { }
    public static System.Collections.Generic.List<string> Lines(string words, float wide) => new() { words };
    public void Write(Pen pen, string words, UnityEngine.Vector2 at, float size, float wide, bool isWrapped) { }
}
// What the theatre and the wedding hall take from the throne room, which needs the Editor itself.
