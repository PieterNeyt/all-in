using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Everything small in the finale: chunks, splinters, dust in the light, clouds and beams. Where each is follows from the time, nothing is remembered.
public class FinaleDust
{
    public enum Kind { Chunk, Splinter, Cloud }

    // Things that come loose at one place, all at once or one after the other.
    public struct Burst
    {
        public Kind Kind;
        public float At, Lasts, Size, Wild, Floor;
        public int Count;
        public Vector3 From, Spread, Way;
    }

    // Light that falls through a gap: from its middle, half the gap to the side, and down.
    public struct Beam
    {
        public Vector3 From, Side, Down;
        public float Strength;
    }

    const int Most = 480, MostHaze = 40, Motes = 220;
    const float Fall = 4.9f, Lies = 3.5f;
    static readonly int Strength = Shader.PropertyToID("_Strength");

    public readonly List<Burst> Bursts = new List<Burst>();
    public readonly List<Beam> Beams = new List<Beam>();

    readonly Mesh chunk, splinter, sheet;
    readonly Material clay, cloud, beam;
    readonly Matrix4x4[] chunks = new Matrix4x4[Most], splinters = new Matrix4x4[Most], motes = new Matrix4x4[Motes], haze = new Matrix4x4[MostHaze];
    readonly float[] strengths = new float[MostHaze];
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    int chunkCount, splinterCount, hazeCount, puffCount;

    public string Counted => $"{chunkCount} chunks, {splinterCount} splinters, {puffCount} clouds, {Beams.Count(b => b.Strength > 0.001f)} beams";

    public FinaleDust(Mesh chunk, Mesh splinter, Mesh sheet, Material clay, Material cloud, Material beam) =>
        (this.chunk, this.splinter, this.sheet, this.clay, this.cloud, this.beam) = (chunk, splinter, sheet, clay, cloud, beam);

    // World goes from the dollhouse to where it stands; everything here is counted in the dollhouse. Lit: how much dust shows in the air.
    public void Show(float t, Matrix4x4 world, Camera view, float lit, float speed)
    {
        chunkCount = splinterCount = hazeCount = 0;
        Vector3 eye = world.inverse.MultiplyPoint3x4(view.transform.position);
        foreach (Burst burst in Bursts)
        {
            if (t < burst.At || t > burst.At + burst.Lasts + 9f) continue;
            if (burst.Kind == Kind.Cloud) Puff(burst, t, world, eye);
            else Throw(burst, t, world);
        }
        var room = new Bounds(view.transform.position, Vector3.one * 1200f);
        if (chunkCount > 0) Graphics.RenderMeshInstanced(new RenderParams(clay) { camera = view, worldBounds = room, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On }, chunk, 0, chunks, chunkCount);
        if (splinterCount > 0) Graphics.RenderMeshInstanced(new RenderParams(clay) { camera = view, worldBounds = room, receiveShadows = true }, splinter, 0, splinters, splinterCount);
        Float(t, view, room, lit, speed);
        Haze(view, room, cloud);
        puffCount = hazeCount;
        hazeCount = 0;
        foreach (Beam one in Beams)
        {
            if (one.Strength <= 0.001f || hazeCount == MostHaze) continue;
            haze[hazeCount] = world * Matrix4x4.TRS(one.From + one.Down / 2f, Quaternion.LookRotation(Vector3.Cross(one.Side, one.Down), -one.Down), new Vector3(one.Side.magnitude * 2f, one.Down.magnitude, 1f));
            strengths[hazeCount++] = one.Strength;
        }
        Haze(view, room, beam);
    }

    void Haze(Camera view, Bounds room, Material material)
    {
        if (hazeCount == 0) return;
        block.SetFloatArray(Strength, strengths);
        Graphics.RenderMeshInstanced(new RenderParams(material) { camera = view, worldBounds = room, matProps = block }, sheet, 0, haze, hazeCount);
    }

    void Throw(Burst burst, float t, Matrix4x4 world)
    {
        bool isChunk = burst.Kind == Kind.Chunk;
        for (int i = 0; i < burst.Count; i++)
        {
            float since = t - burst.At - burst.Lasts * i / burst.Count;
            if (since < 0f || (isChunk ? chunkCount : splinterCount) == Most) break;
            Vector3 from = burst.From + Vector3.Scale(burst.Spread, Any(i, 1f)), speed = burst.Way + Any(i, 4f) * burst.Wild;
            float size = burst.Size * Mathf.Lerp(0.25f, 1f, Mathf.Pow(FilmTrack.Own(i, 7f), 3f));
            // When it reaches the floor, and how it lies there.
            float drop = from.y - burst.Floor - size * 0.3f, lands = (speed.y + Mathf.Sqrt(Mathf.Max(0f, speed.y * speed.y + 4f * Fall * drop))) / (2f * Fall), flies = Mathf.Min(since, lands);
            if (since > lands + Lies) continue;
            Vector3 at = from + speed * flies + Vector3.down * (Fall * flies * flies);
            Vector3 spin = Any(i, 9f) * 400f * flies;
            float shrink = 1f - Mathf.Clamp01((since - lands - Lies + 0.6f) / 0.6f);
            Vector3 shape = isChunk ? new Vector3(1f, 0.7f + 0.3f * FilmTrack.Own(i, 11f), 0.6f + 0.5f * FilmTrack.Own(i, 12f)) : Vector3.one;
            var to = world * Matrix4x4.TRS(at, Quaternion.Euler(spin.x, spin.y + 360f * FilmTrack.Own(i, 13f), spin.z), shape * (size * shrink));
            if (isChunk) chunks[chunkCount++] = to;
            else splinters[splinterCount++] = to;
        }
    }

    void Puff(Burst burst, float t, Matrix4x4 world, Vector3 eye)
    {
        const float lives = 5f;
        for (int i = 0; i < burst.Count && hazeCount < MostHaze; i++)
        {
            float since = t - burst.At - burst.Lasts * i / burst.Count, old = since / lives;
            if (old <= 0f || old >= 1f) continue;
            // Thrown out, then it hangs and sinks.
            float went = 1f - Mathf.Exp(-1.6f * since);
            Vector3 at = burst.From + Vector3.Scale(burst.Spread, Any(i, 1f)) + (burst.Way + Any(i, 4f) * burst.Wild) * went + Vector3.down * (0.25f * since * burst.Size);
            haze[hazeCount] = world * Matrix4x4.TRS(at, Quaternion.LookRotation(at - eye) * Quaternion.Euler(0f, 0f, 360f * FilmTrack.Own(i, 3f)), Vector3.one * (burst.Size * (0.5f + 1.7f * went) * Mathf.Lerp(0.6f, 1.3f, FilmTrack.Own(i, 5f))));
            strengths[hazeCount++] = Mathf.SmoothStep(0f, 1f, old * 8f) * (1f - old) * (1f - old);
        }
    }

    // Specks that hang around you wherever you are; in a fall they shoot up past you.
    void Float(float t, Camera view, Bounds room, float lit, float speed)
    {
        if (lit <= 0f) return;
        float wide = Mathf.Lerp(7f, 16f, speed);
        Vector3 eye = view.transform.position;
        int count = Mathf.CeilToInt(Motes * lit);
        for (int i = 0; i < count; i++)
        {
            Vector3 own = new Vector3(FilmTrack.Own(i, 1f), FilmTrack.Own(i, 2f), FilmTrack.Own(i, 3f)) * wide;
            own += new Vector3(0.22f * Mathf.Sin(t * 0.5f + i), -0.12f * t, 0.22f * Mathf.Cos(t * 0.4f + i * 2f)) - eye;
            var at = new Vector3(Mathf.Repeat(own.x, wide) - wide / 2f, Mathf.Repeat(own.y, wide) - wide / 2f, Mathf.Repeat(own.z, wide) - wide / 2f);
            float size = Mathf.Lerp(0.004f, 0.014f, FilmTrack.Own(i, 5f)) * (at.magnitude < 0.5f ? 0f : 1f);
            motes[i] = Matrix4x4.TRS(eye + at, Quaternion.Euler(t * 60f + i * 40f, i * 70f, 0f), new Vector3(size, size * (1f + 40f * speed), size));
        }
        Graphics.RenderMeshInstanced(new RenderParams(clay) { camera = view, worldBounds = room, receiveShadows = true }, chunk, 0, motes, count);
    }

    static Vector3 Any(int i, float seed) => new Vector3(FilmTrack.Own(i, seed) * 2f - 1f, FilmTrack.Own(i, seed + 1f) * 2f - 1f, FilmTrack.Own(i, seed + 2f) * 2f - 1f);
}
