using System;
namespace UnityEngine
{
    public class SerializeField : Attribute { }
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } public float magnitude => MathF.Sqrt(x * x + y * y); }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 zero => default; public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 left => new Vector3(-1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float Angle(Vector3 a, Vector3 b) { float m = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return m < 1e-15f ? 0f : MathF.Acos(Mathf.Clamp(Dot(a, b) / m, -1f, 1f)) * Mathf.Rad2Deg; }
        public override string ToString() => $"({x:0.0},{y:0.0},{z:0.0})";
    }
    public struct Quaternion
    {
        // Where right, up and forward go.
        Vector3 x, y, z;
        public static Quaternion Euler(float up, float turn, float roll)
        {
            float a = up * Mathf.Deg2Rad, b = turn * Mathf.Deg2Rad, c = roll * Mathf.Deg2Rad, sa = MathF.Sin(a), ca = MathF.Cos(a), sb = MathF.Sin(b), cb = MathF.Cos(b), sc = MathF.Sin(c), cc = MathF.Cos(c);
            Vector3 Go(Vector3 v) { v = new Vector3(v.x * cc - v.y * sc, v.x * sc + v.y * cc, v.z); v = new Vector3(v.x, v.y * ca - v.z * sa, v.y * sa + v.z * ca); return new Vector3(v.x * cb + v.z * sb, v.y, -v.x * sb + v.z * cb); }
            return new Quaternion { x = Go(Vector3.right), y = Go(Vector3.up), z = Go(Vector3.forward) };
        }
        static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Quaternion LookRotation(Vector3 ahead) { Vector3 z = ahead.normalized, x = Cross(Vector3.up, z).normalized; return new Quaternion { x = x, y = Cross(z, x), z = z }; }
        public static Quaternion Inverse(Quaternion q) => new Quaternion { x = new Vector3(q.x.x, q.y.x, q.z.x), y = new Vector3(q.x.y, q.y.y, q.z.y), z = new Vector3(q.x.z, q.y.z, q.z.z) };
        public static Vector3 operator *(Quaternion q, Vector3 v) => q.x * v.x + q.y * v.y + q.z * v.z;
    }
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f, Rad2Deg = 180f / MathF.PI, Infinity = float.PositiveInfinity, PI = MathF.PI;
        public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Tan(float a) => MathF.Tan(a); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Abs(float a) => MathF.Abs(a); public static int Abs(int a) => Math.Abs(a);
        public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float a, float b, float c) => a < b ? b : a > c ? c : a; public static int Clamp(int a, int b, int c) => a < b ? b : a > c ? c : a; public static float Clamp01(float a) => Clamp(a, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float Sign(float a) => a >= 0f ? 1f : -1f;
        public static int FloorToInt(float a) => (int)MathF.Floor(a); public static int CeilToInt(float a) => (int)MathF.Ceiling(a); public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float DeltaAngle(float a, float b) { float d = (b - a) - MathF.Floor((b - a) / 360f) * 360f; return d > 180f ? d - 360f : d; }
        public static float MoveTowards(float a, float b, float m) => Abs(b - a) <= m ? b : a + Sign(b - a) * m;
        public static float MoveTowardsAngle(float a, float b, float m) { float d = DeltaAngle(a, b); return -m < d && d < m ? b : MoveTowards(a, a + d, m); }
    }
}
