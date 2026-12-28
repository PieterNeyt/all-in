using UnityEngine;

// Moths around the flames of one room: no state but whether they are frightened, the rest follows from the clock.
public class Moths
{
    public const int PerFlame = 3, MostFlames = 5;
    const float Seen = 11f, Feels = 4.5f, StaysAway = 9f, Beats = 13f;

    readonly LifePlaces.Flame[] flames;
    readonly float[] full, away, gone;

    public Moths(LifePlaces places)
    {
        flames = places.Flames;
        (full, away, gone) = (System.Array.ConvertAll(flames, f => f.Lamp.intensity), new float[flames.Length], new float[flames.Length]);
    }

    // Him: when he is in this room. Fills in the places of what is to be drawn.
    public int Fill(Matrix4x4 room, Vector3 eye, Vector3? him, float delta, Matrix4x4[] into, int count)
    {
        int shown = 0;
        for (int f = 0; f < flames.Length && shown < MostFlames; f++)
        {
            LifePlaces.Flame flame = flames[f];
            // Away for him, and away when the flame dies.
            if (him != null && (him.Value - flame.Middle).sqrMagnitude < Feels * Feels || flame.Lamp.intensity < full[f] * 0.25f) away[f] = StaysAway;
            away[f] -= delta;
            gone[f] = Mathf.MoveTowards(gone[f], away[f] > 0f ? 1f : 0f, delta / (away[f] > 0f ? 0.9f : 5f));
            if (gone[f] >= 1f || (flame.Middle - eye).sqrMagnitude > Seen * Seen) continue;
            shown++;
            int here = 1 + (f * 7 + 3) % PerFlame;
            for (int i = 0; i < here && count < into.Length; i++) into[count++] = room * One(flame, f * 5 + i, Time.time, gone[f]);
        }
        return count;
    }

    static Matrix4x4 One(LifePlaces.Flame flame, int seed, float now, float gone)
    {
        Vector3 at = Place(flame, seed, now, gone), way = Place(flame, seed, now + 0.05f, gone) - at;
        way.y *= 0.3f;
        Quaternion turn = way.sqrMagnitude < 1e-10f ? Quaternion.identity : Quaternion.LookRotation(way);
        float size = (0.8f + 0.5f * Mathf.PerlinNoise(seed * 3.7f, 1f)) * Mathf.Clamp01((1f - gone) * 4f);
        // One mesh with its wings up: flattened and turned over it beats them.
        float wings = 0.1f + 0.9f * Mathf.Sin(now * Beats * 2f * Mathf.PI + seed * 1.9f);
        return Matrix4x4.TRS(at, turn * Quaternion.Euler(-20f, 0f, 0f), new Vector3(size * (1.15f - 0.4f * Mathf.Abs(wings)), size * wings, size));
    }

    static Vector3 Place(LifePlaces.Flame flame, int seed, float now, float gone)
    {
        // Rounds that never close, jerks in between, and now and then straight at the light.
        float s = seed * 2.399f, t = now * (0.85f + 0.3f * Mathf.PerlinNoise(s, 0.5f)), round = t * 3.4f + s + 1.6f * Mathf.Sin(t * 1.7f + s);
        float wide = flame.Wide * (0.45f + 0.45f * Mathf.Sin(t * 1.31f + s * 1.3f) * Mathf.Sin(t * 0.47f + s)), jerk = 0.12f * flame.Wide;
        var place = new Vector3(Mathf.Cos(round) * wide, flame.Wide * 0.55f * Mathf.Sin(t * 2.1f + s * 0.7f) * Mathf.Cos(t * 0.63f), Mathf.Sin(round) * wide);
        place += new Vector3(Mathf.Sin(t * 19f + s), Mathf.Sin(t * 23f + s * 2f), Mathf.Sin(t * 17f + s * 3f)) * jerk;
        // Frightened: out and up, each its own way.
        Vector3 off = new Vector3(Mathf.Cos(s * 5f), 0.5f + 0.4f * Mathf.Sin(s * 3f), Mathf.Sin(s * 5f)) * (gone * (2f - gone));
        return flame.Middle + place + off * 0.9f;
    }
}
