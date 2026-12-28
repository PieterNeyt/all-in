using UnityEngine;

// Curves of time and value for a film that follows from the time.
public static class FilmTrack
{
    // Time and value in turn. Comes to rest at every key.
    public static float At(float[] track, float t)
    {
        if (t <= track[0]) return track[1];
        for (int i = 2; i < track.Length; i += 2)
            if (t < track[i]) return Mathf.SmoothStep(track[i - 1], track[i + 1], (t - track[i - 2]) / (track[i] - track[i - 2]));
        return track[track.Length - 1];
    }

    // Places with their time in w. Goes through every key without stopping there; twice the same place makes it rest.
    public static Vector3 Through(Vector4[] track, float t)
    {
        int last = track.Length - 1;
        if (t <= track[0].w) return track[0];
        if (t >= track[last].w) return track[last];
        int i = 0;
        while (t >= track[i + 1].w) i++;
        float wide = track[i + 1].w - track[i].w, s = (t - track[i].w) / wide;
        return Hermite(track[i], track[i + 1], Speed(track, i) * wide, Speed(track, i + 1) * wide, s);
    }

    static Vector3 Speed(Vector4[] track, int i)
    {
        if (i == 0 || i == track.Length - 1) return Vector3.zero;
        Vector3 before = (Vector3)(track[i] - track[i - 1]) / (track[i].w - track[i - 1].w), after = (Vector3)(track[i + 1] - track[i]) / (track[i + 1].w - track[i].w);
        // Never past a key and back again.
        return new Vector3(Calm(before.x, after.x), Calm(before.y, after.y), Calm(before.z, after.z));
    }

    static float Calm(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);

    static Vector3 Hermite(Vector3 a, Vector3 b, Vector3 from, Vector3 to, float s)
    {
        float s2 = s * s, s3 = s2 * s;
        return (2f * s3 - 3f * s2 + 1f) * a + (s3 - 2f * s2 + s) * from + (3f * s2 - 2f * s3) * b + (s3 - s2) * to;
    }

    // The same number between 0 and 1 for the same two, always.
    public static float Own(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9f + seed * 78.2f) * 437.5f, 1f);

    // 0 before, 1 after, soft in between.
    public static float Rise(float t, float from, float lasts) => Mathf.SmoothStep(0f, 1f, (t - from) / lasts);
}
