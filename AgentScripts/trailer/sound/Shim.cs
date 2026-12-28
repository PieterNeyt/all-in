// The few things of Unity the sound needs, so that it can be made without the Editor.
using System;
using System.Text.Json;
namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Cos(float x) => (float)Math.Cos(x);
        public static float Tan(float x) => (float)Math.Tan(x);
        public static float Exp(float x) => (float)Math.Exp(x);
        public static float Pow(float x, float y) => (float)Math.Pow(x, y);
        public static float Sqrt(float x) => (float)Math.Sqrt(x);
        public static float Abs(float x) => Math.Abs(x);
        public static float Sign(float x) => x >= 0f ? 1f : -1f;
        public static float Floor(float x) => (float)Math.Floor(x);
        public static float Round(float x) => (float)Math.Round(x);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int FloorToInt(float x) => (int)Math.Floor(x);
        public static int CeilToInt(float x) => (int)Math.Ceiling(x);
        public static int RoundToInt(float x) => (int)Math.Round(x);
        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        public static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;
        public static int Clamp(int x, int a, int b) => x < a ? a : x > b ? b : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float x) => a == b ? 0f : Clamp01((x - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * t * t * (3f - 2f * t); }
        public static float Repeat(float x, float l) => x - (float)Math.Floor(x / l) * l;
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float PerlinNoise(float x, float y)
        {
            float N(int i, int j) { uint h = (uint)(i * 374761393 + j * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
            int a = FloorToInt(x), b = FloorToInt(y); float u = SmoothStep(0f, 1f, x - a), v = SmoothStep(0f, 1f, y - b);
            return Lerp(Lerp(N(a, b), N(a + 1, b), u), Lerp(N(a, b + 1), N(a + 1, b + 1), u), v);
        }
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } public float magnitude => Mathf.Sqrt(x * x + y * y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0f) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => new Vector3(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.z, b.z, t));
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
    }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class JsonUtility { public static T FromJson<T>(string text) => JsonSerializer.Deserialize<T>(text, new JsonSerializerOptions { IncludeFields = true }); }
}
public static class Start { public static void Main(string[] a) => Console.WriteLine(TrailerSound.Make(a[0], a[1], a[2], a[3])); }
public struct Walk { public Speaker Who; public float Start, Go, Speed, Stride, Stop, TurnsAround; public UnityEngine.Vector2[] Path; }
public static class Unpacking { public const float Pace = 1.45f, Gate = 0.45f; }
