using System;
// The few things of Unity that the sounds of the woods need, so that they can be made and heard without the Editor.
namespace UnityEngine
{
    public static class Debug { public static void Log(object what) => Console.WriteLine(what); }
    public class MonoBehaviour { }
    public enum AudioClipLoadType { DecompressOnLoad, CompressedInMemory, Streaming }
    public enum AudioCompressionFormat { PCM, Vorbis }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
        public static Vector3 zero => default;
        public float magnitude => Mathf.Sqrt(x * x + y * y + z * z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    }
    public static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Sin(float x) => MathF.Sin(x);
        public static float Cos(float x) => MathF.Cos(x);
        public static float Tan(float x) => MathF.Tan(x);
        public static float Exp(float x) => MathF.Exp(x);
        public static float Pow(float x, float y) => MathF.Pow(x, y);
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Sign(float x) => x >= 0f ? 1f : -1f;
        public static float Round(float x) => MathF.Round(x);
        public static int RoundToInt(float x) => (int)MathF.Round(x);
        public static int FloorToInt(float x) => (int)MathF.Floor(x);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float x) => a == b ? 0f : Clamp01((x - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * t * t * (3f - 2f * t); }
        public static float Repeat(float x, float l) => x - MathF.Floor(x / l) * l;
        public static float MoveTowards(float a, float b, float d) => MathF.Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d;
        public static float PerlinNoise(float x, float y) => throw new NotSupportedException();
    }
}
namespace UnityEditor
{
    using UnityEngine;
    public class MenuItem : Attribute { public MenuItem(string path) { } }
    public struct AudioImporterSampleSettings { public AudioClipLoadType loadType; public AudioCompressionFormat compressionFormat; public float quality; }
    public class AssetImporter { public static AssetImporter GetAtPath(string path) => new AudioImporter(); }
    public class AudioImporter : AssetImporter { public AudioImporterSampleSettings defaultSampleSettings; public void SaveAndReimport() { } }
    public static class AssetDatabase { public static void ImportAsset(string path) { } }
}
public static class Mixer { public static string Group(string name) => name.TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); }
