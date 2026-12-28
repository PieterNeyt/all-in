using System;
using UnityEngine;

// One root out of his chest. It lies over a bent line from him to the hands and down to the ground, and is drawn along that line.
[Serializable]
public class WoodsTrunkRoot
{
    // The mesh lies along +z, this long, over this many bones. So much of it is inside him at first, and so far it comes out.
    public const float Long = 4.6f, Inside = 1.75f, Out = 1.05f;
    public const int Count = 24;
    // When the strings between him and the root break.
    const float Breaks = 0.86f;
    const int Fine = 40;

    public GameObject Whole;
    public Transform[] Bones;
    public Transform Strings;
    // Seen from the trunk: where it comes out of him, and where hands hold it.
    public Vector3 From, Grip;

    [NonSerialized] readonly Vector3[] line = new Vector3[7];
    [NonSerialized] readonly float[] far = new float[Fine + 1];

    // Pulled: 0 fast in him, 1 out. Held: how hard somebody pulls. Wild: it creeps back by itself. Fallen: 0 to 1, let go and dropped. Beat: of the heart.
    public void Lay(float pulled, float held, float wild, float fallen, float beat, float time, int number)
    {
        Vector3 way = (Grip - From).normalized, aside = Vector3.Cross(Vector3.up, way);
        float sway = 0.03f * Mathf.Sin(time * 0.7f + number * 2f) + 0.09f * wild * Mathf.Sin(time * 11f + number), sag = Mathf.Lerp(0.2f, 0.03f, held);
        Vector3 grip = Grip + Vector3.up * (0.02f * held * Mathf.Sin(time * 17f + number)) + aside * sway, middle = Vector3.Lerp(From, grip, 0.5f) + Vector3.down * sag - aside * sway;
        line[0] = From - new Vector3(0f, 0.1f, 1.9f);
        line[1] = From - new Vector3(0f, 0.02f, 0.6f);
        line[2] = From;
        line[3] = middle;
        line[4] = grip;
        line[5] = grip + way * 0.35f + Vector3.down * (0.62f * grip.y) + aside * (0.12f + sway);
        line[6] = grip + way * 1.5f + Vector3.down * (grip.y - 0.03f) - aside * 0.25f;
        if (fallen > 0f)
            for (int i = 3; i < line.Length; i++) line[i].y = Mathf.Lerp(line[i].y, 0.05f, fallen * fallen);
        // How far along the line every piece of it is, so the root keeps its length when it slides.
        Vector3 last = At(0f);
        for (int i = 1; i <= Fine; i++)
        {
            Vector3 next = At(i / (float)Fine);
            far[i] = far[i - 1] + (next - last).magnitude;
            last = next;
        }
        float start = 1.9f - Inside + Out * pulled + 0.012f * beat * (1f - pulled);
        int piece = 0;
        for (int i = 0; i < Count; i++)
        {
            float want = start + Long * i / (Count - 1f);
            while (piece < Fine - 1 && far[piece + 1] < want) piece++;
            float t = (piece + (want - far[piece]) / Mathf.Max(1e-4f, far[piece + 1] - far[piece])) / Fine;
            // It winds as something that lives.
            float free = Mathf.Clamp01((want - 2f) / 0.6f) * (0.012f + 0.035f * wild) * (1f - 0.6f * held) * (1f - fallen);
            Vector3 wind = (aside * Mathf.Sin(want * 5f - time * (1.1f + 9f * wild) + number) + Vector3.up * Mathf.Cos(want * 4f - time * (0.9f + 8f * wild))) * free;
            Bones[i].localPosition = At(t) + wind;
            Bones[i].localRotation = Quaternion.LookRotation(At(t + 0.01f) - At(t - 0.01f), Vector3.up);
            float swell = 1f + 0.1f * beat * Mathf.Clamp01(1f - (want - 1.6f) / 2.2f);
            Bones[i].localScale = new Vector3(swell, swell, 1f);
        }
        // Broken, they spring back to him.
        float drawn = pulled < Breaks ? 0.1f + Out * pulled : Mathf.Lerp(0.1f + Out * Breaks, 0.07f, (pulled - Breaks) / 0.05f), thin = 1f / Mathf.Sqrt(0.6f + 1.6f * drawn);
        Strings.localPosition = From - way * 0.05f;
        Strings.localRotation = Quaternion.LookRotation(way);
        Strings.localScale = new Vector3(thin, thin, drawn);
    }

    // On the line through all of them, 0 to 1, and straight on beyond its ends.
    Vector3 At(float t)
    {
        float v = t * (line.Length - 1);
        int i = Mathf.Clamp((int)v, 0, line.Length - 2);
        v -= i;
        Vector3 a = line[Mathf.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Mathf.Min(line.Length - 1, i + 2)];
        if (v < 0f || v > 1f) return Vector3.LerpUnclamped(b, c, v);
        return 0.5f * (2f * b + (c - a) * v + (2f * a - 5f * b + 4f * c - d) * (v * v) + (3f * b - a - 3f * c + d) * (v * v * v));
    }
}
