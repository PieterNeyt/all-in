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
        public static Vector3 ClampMagnitude(Vector3 a, float most) => a.magnitude > most ? a.normalized * most : a;
        public static float Angle(Vector3 a, Vector3 b) { float m = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return m < 1e-15f ? 0f : MathF.Acos(Mathf.Clamp(Dot(a, b) / m, -1f, 1f)) * Mathf.Rad2Deg; }
        public override string ToString() => $"({x:0.0},{y:0.0},{z:0.0})";
    }
    // Only turns around y.
    public struct Quaternion
    {
        float turn;
        public static Quaternion Euler(float x, float y, float z) => new Quaternion { turn = y * Mathf.Deg2Rad };
        public static Vector3 operator *(Quaternion q, Vector3 v) { float s = MathF.Sin(q.turn), c = MathF.Cos(q.turn); return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }
    }
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f, Rad2Deg = 180f / MathF.PI, Infinity = float.PositiveInfinity, PI = MathF.PI;
        public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Exp(float a) => MathF.Exp(a);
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
