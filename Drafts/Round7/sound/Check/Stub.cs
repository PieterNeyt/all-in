using System;
namespace UnityEngine {
  public static class Mathf {
    public const float PI=(float)Math.PI, Deg2Rad=PI/180f;
    public static float Sin(float x)=>(float)Math.Sin(x); public static float Cos(float x)=>(float)Math.Cos(x); public static float Tan(float x)=>(float)Math.Tan(x);
    public static float Exp(float x)=>(float)Math.Exp(x); public static float Pow(float a,float b)=>(float)Math.Pow(a,b); public static float Sqrt(float x)=>(float)Math.Sqrt(x);
    public static float Abs(float x)=>Math.Abs(x); public static float Sign(float x)=>x>=0f?1f:-1f; public static float Floor(float x)=>(float)Math.Floor(x); public static int RoundToInt(float x)=>(int)Math.Round(x);
    public static float Min(float a,float b)=>Math.Min(a,b); public static float Max(float a,float b)=>Math.Max(a,b); public static int Min(int a,int b)=>Math.Min(a,b); public static int Max(int a,int b)=>Math.Max(a,b);
    public static float Clamp(float x,float a,float b)=>x<a?a:x>b?b:x; public static float Clamp01(float x)=>Clamp(x,0f,1f); public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
    public static float SmoothStep(float a,float b,float t){t=Clamp01(t);t=t*t*(3f-2f*t);return a+(b-a)*t;} public static float InverseLerp(float a,float b,float x)=>Clamp01((x-a)/(b-a));
    public static float PerlinNoise(float x,float y){float n=0.5f+0.25f*Sin(x*2.1f+y*5.3f)+0.25f*Sin(x*3.7f+y*1.9f);return Clamp01(n);}
  }
  public enum AudioClipLoadType{DecompressOnLoad,CompressedInMemory,Streaming}
  public enum AudioCompressionFormat{Vorbis}
  public struct AudioImporterSampleSettings{public AudioClipLoadType loadType;public AudioCompressionFormat compressionFormat;public float quality;}
  public static class Debug{public static void Log(object o){}}
}
namespace UnityEditor {
  using UnityEngine;
  public class MenuItem:Attribute{public MenuItem(string s){}}
  public class AssetImporter{public static AssetImporter GetAtPath(string p)=>new AudioImporter();}
  public class AudioImporter:AssetImporter{public AudioImporterSampleSettings defaultSampleSettings;public void SaveAndReimport(){}}
  public static class AssetDatabase{public static void ImportAsset(string p){}}
}
static class Program { static void Main(string[] a){ System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture; Console.WriteLine(NightSound.Make("all")); } }
