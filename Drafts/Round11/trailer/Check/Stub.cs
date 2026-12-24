// Just enough of Unity to run the makers of the models and of the hall outside the editor.
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public float magnitude => MathF.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 SmoothDamp(Vector2 a, Vector2 b, ref Vector2 v, float soft, float most, float delta) => new Vector2(Mathf.SmoothDamp(a.x, b.x, ref v.x, soft, most, delta), Mathf.SmoothDamp(a.y, b.y, ref v.y, soft, most, delta));
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, float f) => new Vector2(a.x * f, a.y * f);
        public static Vector2 operator *(float f, Vector2 a) => a * f;
        public static Vector2 operator /(Vector2 a, float f) => new Vector2(a.x / f, a.y / f);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0f);
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Vector4 Lerp(Vector4 a, Vector4 b, float t) => a + (b - a) * t;
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w); public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w); public static Vector4 operator *(Vector4 a, float f) => new Vector4(a.x * f, a.y * f, a.z * f, a.w * f);
        public float sqrMagnitude => x * x + y * y + z * z + w * w; public float magnitude => MathF.Sqrt(sqrMagnitude); }
    public struct Vector3Int { public static Vector3Int RoundToInt(Vector3 v) => new Vector3Int((int)MathF.Round(v.x), (int)MathF.Round(v.y), (int)MathF.Round(v.z)); public int x, y, z; public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; } }
    public struct Vector3 : IEquatable<Vector3>
    {
        public static Vector3 positiveInfinity => new Vector3(1, 1, 1) * float.PositiveInfinity;
        public static Vector3 negativeInfinity => new Vector3(1, 1, 1) * float.NegativeInfinity;
        public static Vector3 ClampMagnitude(Vector3 v, float most) => v.magnitude > most ? v.normalized * most : v;
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) : this(x, y, 0f) { }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : default; } }
        public void Normalize() => this = normalized;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => Quaternion.AngleAxis(Angle(a, b) * t, Cross(a, b)) * a.normalized * Mathf.Lerp(a.magnitude, b.magnitude, t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z));
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b) => MathF.Acos(Mathf.Clamp(Dot(a.normalized, b.normalized), -1f, 1f)) * Mathf.Rad2Deg;
        public static Vector3 Project(Vector3 v, Vector3 n) => n * (Dot(v, n) / n.sqrMagnitude);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - Project(v, n);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { Vector3 w = b - a; return w.magnitude <= d ? b : a + w.normalized * d; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
        public static Vector3 operator *(float f, Vector3 a) => a * f;
        public static Vector3 operator /(Vector3 a, float f) => new Vector3(a.x / f, a.y / f, a.z / f);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z;
        public override bool Equals(object o) => o is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x, y, z);
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float d, Vector3 a) { a = a.normalized; float h = d * Mathf.Deg2Rad / 2f, s = MathF.Sin(h); return new Quaternion(a.x * s, a.y * s, a.z * s, MathF.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); Vector3 t = 2f * Vector3.Cross(u, v); return v + q.w * t + Vector3.Cross(u, t); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            Vector3 r = Vector3.Cross(up, f);
            if (r.sqrMagnitude < 1e-10f) return FromToRotation(Vector3.forward, f);
            r = r.normalized;
            Vector3 u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z, t = m00 + m11 + m22;
            if (t > 0f) { float s = MathF.Sqrt(t + 1f) * 2f; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, s / 4f); }
            if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1f + m00 - m11 - m22) * 2f; return new Quaternion(s / 4f, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = MathF.Sqrt(1f + m11 - m00 - m22) * 2f; return new Quaternion((m01 + m10) / s, s / 4f, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = MathF.Sqrt(1f + m22 - m00 - m11) * 2f; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, s / 4f, (m10 - m01) / s); }
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => SlerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, s = d < 0f ? -1f : 1f, u = 1f - t, v = t;
            d = MathF.Abs(d);
            if (d < 0.9999f) { float o = MathF.Acos(d), i = MathF.Sin(o); u = MathF.Sin(o * (1f - t)) / i; v = MathF.Sin(o * t) / i; }
            v *= s;
            var q = new Quaternion(a.x * u + b.x * v, a.y * u + b.y * v, a.z * u + b.z * v, a.w * u + b.w * v);
            float m = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }
        public static float Angle(Quaternion a, Quaternion b) => 2f * MathF.Acos(MathF.Min(1f, MathF.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float far) { float g = Angle(a, b); return g <= far ? b : Slerp(a, b, far / g); }
        public Vector3 eulerAngles { get { Vector3 f = this * Vector3.forward; return new Vector3(0f, MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0f); } }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized;
            float d = Vector3.Dot(a, b);
            if (d > 0.999999f) return identity;
            if (d < -0.999999f) return AngleAxis(180f, Vector3.Cross(a, MathF.Abs(a.x) < 0.9f ? Vector3.right : Vector3.up));
            return AngleAxis(MathF.Acos(d) * Mathf.Rad2Deg, Vector3.Cross(a, b).normalized);
        }
    }
    public static class Mathf
    {
        // Gradient noise between 0 and 1, like that of Unity.
        public static float PerlinNoise(float x, float y)
        {
            int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float u = x - i, v = y - j;
            float G(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; float t = (h ^ h >> 16) % 8 * 0.785398f; return MathF.Cos(t) * (x - a) + MathF.Sin(t) * (y - b); }
            float S(float t) => t * t * t * (t * (t * 6 - 15) + 10);
            float p = G(i, j) + (G(i + 1, j) - G(i, j)) * S(u), q = G(i, j + 1) + (G(i + 1, j + 1) - G(i, j + 1)) * S(u);
            return 0.5f + 0.7f * (p + (q - p) * S(v));
        }

        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Infinity = float.PositiveInfinity, Epsilon = 1e-45f;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Tan(float a) => MathF.Tan(a);
        public static float Asin(float a) => MathF.Asin(a);
        public static float Acos(float a) => MathF.Acos(a);
        public static float Atan(float a) => MathF.Atan(a);
        public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Log(float a) => MathF.Log(a); public static float Log(float a, float b) => MathF.Log(a, b);
        public static float Abs(float a) => MathF.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static float Floor(float a) => MathF.Floor(a);
        public static float Ceil(float a) => MathF.Ceiling(a);
        public static float Round(float a) => MathF.Round(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(params float[] v) => v.Min();
        public static float Max(params float[] v) => v.Max();
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return a + (b - a) * t; }
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0f, l);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float MoveTowardsAngle(float a, float b, float d) { float g = DeltaAngle(a, b); return Abs(g) <= d ? b : a + Sign(g) * d; }
        public static float SmoothDamp(float now, float to, ref float speed, float soft, float most, float delta)
        {
            soft = Max(0.0001f, soft);
            float w = 2f / soft, x = w * delta, e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), far = Clamp(now - to, -most * soft, most * soft), aim = now - far, t = (speed + w * far) * delta;
            speed = (speed - w * t) * e;
            float v = aim + (far + t) * e;
            if (to - now > 0f == v > to) { v = to; speed = 0f; }
            return v;
        }
        public static float SmoothDampAngle(float now, float to, ref float speed, float soft, float most, float delta) => SmoothDamp(now, now + DeltaAngle(now, to), ref speed, soft, most, delta);
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2f); return l - MathF.Abs(t - l); }
        public static float MoveTowards(float a, float b, float d) => MathF.Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color black => new Color(0, 0, 0);
        public static Color white => new Color(1, 1, 1);
        static float Lin(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        public Color linear => new Color(Lin(r), Lin(g), Lin(b), a);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
        public static bool operator ==(Color a, Color b) => MathF.Abs(a.r - b.r) + MathF.Abs(a.g - b.g) + MathF.Abs(a.b - b.b) < 1e-5f;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && c == this;
        public override int GetHashCode() => 0;
        public static Color Lerp(Color a, Color b, float t) => new Color(Mathf.Lerp(a.r, b.r, t), Mathf.Lerp(a.g, b.g, t), Mathf.Lerp(a.b, b.b, t));
    }
    public static class ColorUtility
    {
        public static string ToHtmlStringRGB(Color c) { int B(float v) => (int)(Mathf.Clamp01(v) * 255f + 0.5f); return $"{B(c.r):X2}{B(c.g):X2}{B(c.b):X2}"; }
        public static bool TryParseHtmlString(string hex, out Color c) { int v = Convert.ToInt32(hex.Substring(1), 16); c = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); return true; }
    }
    public struct Rect
    {
        public float xMin, yMin, xMax, yMax;
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect { xMin = a, yMin = b, xMax = c, yMax = d };
        public float width => xMax - xMin; public float height => yMax - yMin; public bool Overlaps(Rect o) => o.xMax > xMin && o.xMin < xMax && o.yMax > yMin && o.yMin < yMax;
    }
    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; }
        public Vector3 extents => size / 2f;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public void Encapsulate(Vector3 p) { Vector3 a = Vector3.Min(min, p), b = Vector3.Max(max, p); center = (a + b) / 2f; size = b - a; }
        public void Encapsulate(Bounds o) { Encapsulate(o.min); Encapsulate(o.max); }
    }
    public struct Ray { public Vector3 origin, direction; public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; } }
    public struct RaycastHit { public float distance; public Vector3 point, normal; public Collider collider; }
    public class Object
    {
        public string name = "";
        public static Action<GameObject> Copied = _ => { };
        public static void Destroy(Object o) => DestroyImmediate(o);
        public static void DestroyImmediate(Object o) { if (o is Component c) c.gameObject.parts.Remove(c); else if (o is GameObject g && g.transform.parent != null) g.transform.SetParent(null, false); }
        public static T Instantiate<T>(T original) where T : Object => original is Mesh m ? (T)(Object)m.Copy() : (T)(Object)Copy((GameObject)(Object)original);
        public static T Instantiate<T>(T original, Vector3 at, Quaternion turn, Transform parent) where T : Object { GameObject made = Copy((GameObject)(Object)original); made.transform.SetParent(parent, false); made.transform.position = at; made.transform.rotation = turn; return (T)(Object)made; }
        static GameObject Copy(GameObject from)
        {
            var to = new GameObject(from.name);
            (to.transform.localPosition, to.transform.localRotation, to.transform.localScale) = (from.transform.localPosition, from.transform.localRotation, from.transform.localScale);
            foreach (Component part in from.parts) if (part is MeshFilter f) { to.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; to.AddComponent<MeshRenderer>(); }
            foreach (Transform child in from.transform.children) Copy(child.gameObject).transform.SetParent(to.transform, false);
            Copied(to);
            return to;
        }
    }
    public class GameObject : Object
    {
        public readonly List<Component> parts = new List<Component>();
        public Transform transform { get; }
        public bool isStatic; public int layer;
        public GameObject(string name) { this.name = name; transform = new Transform { gameObject = this }; parts.Add(transform); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; parts.Add(c); return c; }
        public T GetComponent<T>() => parts.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool all = true) => transform.GetComponentsInChildren<T>(all);
        public bool isOff; public void SetActive(bool on) => isOff = !on; public bool activeSelf => !isOff;
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T found) => (found = GetComponent<T>()) != null;
        public T[] GetComponentsInChildren<T>(bool all = true) { var found = new List<T>(gameObject.parts.OfType<T>()); foreach (Transform child in transform.children) found.AddRange(child.GetComponentsInChildren<T>(all)); return found.ToArray(); }
    }
    public class MonoBehaviour : Component { public bool enabled; }
    public static class JsonUtility { public static T FromJson<T>(string text) => throw new NotSupportedException(); }
    public class Transform : Component, System.Collections.IEnumerable
    {
        public readonly List<Transform> children = new List<Transform>();
        public Transform parent;
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Quaternion rotation { get => parent == null ? localRotation : parent.rotation * localRotation; set => localRotation = parent == null ? value : Quaternion.Inverse(parent.rotation) * value; }
        public Vector3 position { get => parent == null ? localPosition : parent.TransformPoint(localPosition); set => localPosition = parent == null ? value : parent.InverseTransformPoint(value); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 TransformPoint(Vector3 p) => position + rotation * Vector3.Scale(p, localScale);
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 InverseTransformPoint(Vector3 p) { Vector3 q = Quaternion.Inverse(rotation) * (p - position); return new Vector3(q.x / localScale.x, q.y / localScale.y, q.z / localScale.z); }
        public void SetParent(Transform to, bool stays) { if (parent != null) parent.children.Remove(this); parent = to; to?.children.Add(this); }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) => (localPosition, localRotation) = (p, r);
        public void SetPositionAndRotation(Vector3 p, Quaternion r) => (position, rotation) = (p, r);
        public Vector3 eulerAngles => rotation.eulerAngles;
        public Vector3 lossyScale => parent == null ? localScale : Vector3.Scale(localScale, parent.lossyScale);
        public Transform Find(string n) => children.Find(c => c.name == n);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public Vector3 TransformDirection(float x, float y, float z) => rotation * new Vector3(x, y, z);
        public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d;
        public void Rotate(float x, float y, float z) => localRotation = localRotation * Quaternion.Euler(x, y, z);
        public System.Collections.IEnumerator GetEnumerator() => children.GetEnumerator();
    }
    public class Mesh : Object
    {
        public Rendering.IndexFormat indexFormat; public Bounds bounds;
        public Vector3[] points, normals; public Color[] colors; public Vector4[] surfaces, seconds; public int[] triangles; public int lodCount = 1; public MeshLodRange[] lods; public struct LodSelectionCurve { public float lodSlope, lodBias; } public LodSelectionCurve lodSelectionCurve;
        public Vector3[] vertices => points; public Mesh Copy() => (Mesh)MemberwiseClone(); public void SetVertices(Vector3[] v) => points = v.ToArray(); public void GetBlendShapeFrameVertices(int i, int f, Vector3[] d, Vector3[] a, Vector3[] b) => blends[i].moves.CopyTo(d, 0); public string file; public readonly List<(string name, Vector3[] moves)> blends = new List<(string, Vector3[])>();
        public void GetVertices(List<Vector3> v) { v.Clear(); v.AddRange(points); } public void GetNormals(List<Vector3> v) { v.Clear(); v.AddRange(normals); } public void SetTriangles(List<int> v, int sub, bool bounds) => triangles = v.ToArray(); public void SetLods(MeshLodRange[] all, int sub) => lods = all;
        public void AddBlendShapeFrame(string n, float w, Vector3[] d, Vector3[] a, Vector3[] b) => blends.Add((n, d)); public int GetIndexCount(int sub, int lod = 0) => lods == null ? triangles.Length : (int)lods[lod].indexCount;
        public void GetUVs(int i, List<Vector4> v) { v.Clear(); v.AddRange(i == 0 ? surfaces : seconds); }
        public void SetVertices(List<Vector3> v) => points = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetUVs(int i, List<Vector4> v) { if (i == 0) surfaces = v.ToArray(); else seconds = v.ToArray(); }
        public void SetTriangles(List<int> v, int sub) => triangles = v.ToArray();
        public void RecalculateBounds() { Vector3 a = points[0], b = a; foreach (Vector3 p in points) { a = Vector3.Min(a, p); b = Vector3.Max(b, p); } bounds = new Bounds((a + b) / 2f, b - a); }
    }
    public struct MeshLodRange { public uint indexStart, indexCount; public MeshLodRange(uint a, uint b) { indexStart = a; indexCount = b; } }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public uint renderingLayerMask; public bool forceRenderingOff;
        public bool enabled = true;
        public Rendering.ShadowCastingMode shadowCastingMode;
        public Bounds bounds
        {
            get
            {
                Bounds own = GetComponent<MeshFilter>().sharedMesh.bounds, all = new Bounds(transform.TransformPoint(own.center), Vector3.zero);
                for (int i = 0; i < 8; i++) all.Encapsulate(transform.TransformPoint(own.center + Vector3.Scale(own.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))));
                return all;
            }
        }
    }
    public class MeshRenderer : Renderer { public Material sharedMaterial; public short forceMeshLod = -1; }
    public class Shader : Object { public static Shader Find(string name) => new Shader(); }
    public class Material : Object { public Material(object o) { } public bool enableInstancing; }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Component { public bool enabled; public Color color; public float range, intensity, spotAngle, innerSpotAngle; public LightType type = LightType.Point; public LightShadows shadows; }
    public class Collider : Component
    {
        public virtual bool Raycast(Ray ray, out RaycastHit hit, float far) { hit = default; return false; }
    }
    public class BoxCollider : Collider { public Vector3 center, size = Vector3.one; }
    public class MeshCollider : Collider
    {
        public Mesh sharedMesh;
        Dictionary<(int, int, int), List<int>> cells;
        const float Cell = 0.5f;
        static int At(float v) => (int)MathF.Floor(v / Cell);
        public override bool Raycast(Ray ray, out RaycastHit hit, float far)
        {
            hit = default;
            if (cells == null)
            {
                cells = new Dictionary<(int, int, int), List<int>>();
                for (int i = 0; i < sharedMesh.triangles.Length; i += 3)
                {
                    Vector3 a = sharedMesh.points[sharedMesh.triangles[i]], b = sharedMesh.points[sharedMesh.triangles[i + 1]], c = sharedMesh.points[sharedMesh.triangles[i + 2]], lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
                    for (int x = At(lo.x); x <= At(hi.x); x++) for (int y = At(lo.y); y <= At(hi.y); y++) for (int z = At(lo.z); z <= At(hi.z); z++)
                            { if (!cells.TryGetValue((x, y, z), out List<int> list)) cells[(x, y, z)] = list = new List<int>(); list.Add(i); }
                }
            }
            float best = far;
            var asked = new HashSet<(int, int, int)>();
            for (float t = 0f; t <= far; t += 0.1f)
            {
                Vector3 p = ray.origin + ray.direction * t;
                var cell = (At(p.x), At(p.y), At(p.z));
                if (!asked.Add(cell) || !cells.TryGetValue(cell, out List<int> list)) continue;
                foreach (int i in list)
                {
                    Vector3 a = sharedMesh.points[sharedMesh.triangles[i]], e1 = sharedMesh.points[sharedMesh.triangles[i + 1]] - a, e2 = sharedMesh.points[sharedMesh.triangles[i + 2]] - a, n = Vector3.Cross(e1, e2);
                    // From behind it does not count, as in PhysX.
                    if (Vector3.Dot(n, ray.direction) >= 0f) continue;
                    Vector3 pv = Vector3.Cross(ray.direction, e2);
                    float det = Vector3.Dot(e1, pv);
                    if (MathF.Abs(det) < 1e-12f) continue;
                    Vector3 tv = ray.origin - a, qv = Vector3.Cross(tv, e1);
                    float u = Vector3.Dot(tv, pv) / det, v = Vector3.Dot(ray.direction, qv) / det, d = Vector3.Dot(e2, qv) / det;
                    if (u < 0f || v < 0f || u + v > 1f || d < 0f || d >= best) continue;
                    best = d;
                }
            }
            hit = new RaycastHit { distance = best, point = ray.origin + ray.direction * best, collider = this };
            return best < far;
        }
    }
    public enum QueryTriggerInteraction { Ignore }
    public class CharacterController : Collider { public void Move(Vector3 v) { } }
    public class Camera : Component { public Vector3 WorldToViewportPoint(Vector3 p) => p; }
    public static class Time { public static float time, deltaTime = 1f / 60f; }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int i) { } }
    public static class Physics
    {
        public const int DefaultRaycastLayers = -5;
        // Only a floor: how high at a place, and which way it looks.
        public static Func<Vector3, (float high, Vector3 normal)> Floor = _ => (0f, Vector3.up);
        public static bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float far, int layers, QueryTriggerInteraction how)
        {
            (float high, Vector3 normal) = Floor(from);
            hit = new RaycastHit { point = new Vector3(from.x, high, from.z), normal = normal, distance = from.y - high };
            return from.y >= high && from.y - high <= far;
        }
        public static int BoxCastNonAlloc(Vector3 a, Vector3 b, Vector3 c, RaycastHit[] d, Quaternion e, float f, int g, QueryTriggerInteraction h) => 0;
        public static void SyncTransforms() { }
    }
    public static class Debug { public static void Log(object o) => Console.WriteLine(o); }
}
namespace UnityEngine.Rendering.Universal { public class LightData { public uint renderingLayers; } public static class Lights { public static LightData GetUniversalAdditionalLightData(this Light light) => new LightData(); } }
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On, ShadowsOnly } public enum IndexFormat { UInt16, UInt32 } }
namespace UnityEditor
{
    using UnityEngine;
    public static class AssetDatabase
    {
        public static readonly Dictionary<string, GameObject> Made = new Dictionary<string, GameObject>();
        public static void CreateAsset(Object o, string path) { if (o is Mesh m) m.file = System.IO.Path.GetFileNameWithoutExtension(path).Replace(" meshes", "") + "/" + System.IO.Path.GetFileNameWithoutExtension(path); }
        public static void AddObjectToAsset(Object o, string path) { if (o is Mesh m) m.file = System.IO.Path.GetFileNameWithoutExtension(path).Replace(" meshes", "") + "/" + m.name; }
        public static void Refresh() { } public static void DeleteAsset(string path) { } public static void ImportAsset(string path, ImportAssetOptions how) { }
        public static void SaveAssets() { }
        public static T LoadAssetAtPath<T>(string path) where T : Object
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (path.EndsWith(".mat")) return (T)(Object)new Material(null);
            if (!Made.TryGetValue(name, out GameObject made)) throw new Exception("No model " + name);
            return (T)(Object)made;
        }
    }
    public enum ImportAssetOptions { ForceUpdate }
    public static class MeshLodUtility { public static void GenerateMeshLods(Mesh m, int most) { } }
    public static class Unwrapping { public static bool GenerateSecondaryUVSet(Mesh m) => true; }
    public static class MeshUtility { public static void Optimize(Mesh m) { } }
    public static class PrefabUtility { public static void SaveAsPrefabAsset(GameObject o, string path) => AssetDatabase.Made[System.IO.Path.GetFileNameWithoutExtension(path)] = o; public static Object InstantiatePrefab(Object o) => Object.Instantiate((GameObject)o); }
}

public class TornSeam : UnityEngine.MonoBehaviour { public UnityEngine.Transform Loose, Dust; }
public class DiningDoors : UnityEngine.MonoBehaviour { public const string Name = "Side door R"; }

namespace UnityEngine
{
    public class TextAsset : Object { public byte[] bytes; }

    public static class Resources
    {
        public static T Load<T>(string name) where T : TextAsset, new() => new T { bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("HOTEL_ROOT"), "Assets/Resources", name + ".bytes")) };
    }
}
