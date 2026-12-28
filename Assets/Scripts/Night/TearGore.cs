using System;
using UnityEngine;

// What is between two halves of somebody who is torn from his crown down: threads that stretch and go one by one, ribs that fold open, what falls out of him, and a few drops on the lens. From the time alone.
public class TearGore
{
    const int Threads = 20, Ribs = 5, Guts = 15, Lens = 6;
    // From the crown to the hips, seen from the middle of the cut.
    const float Top = 0.82f, Low = -0.38f, RibsLow = 0.12f, RibsApart = 0.085f, RibSize = 0.95f, Falls = 4.9f;

    readonly Transform[] threads, ribs, guts, lens;
    readonly Transform[] halves;

    static float Own(int i, float seed) => FilmTrack.Own(i, seed);

    public TearGore(GameObject drop, Transform[] ribsOf, Transform[] halves, Transform on)
    {
        this.halves = halves;
        Transform[] Made(int count) => Array.ConvertAll(new int[count], _ => Put(drop, on));
        (threads, guts, lens) = (Made(Threads * 2), Made(Guts), Made(Lens));
        int half = ribsOf.Length / 2;
        ribs = new Transform[Ribs * 2];
        for (int i = 0; i < ribs.Length; i++)
        {
            ribs[i] = Put(ribsOf[i < Ribs ? i : half + i - Ribs].gameObject, halves[i < Ribs ? 0 : 1]);
            ribs[i].localScale = Vector3.one * RibSize;
        }
        House.Mark(on, -1);
    }

    static Transform Put(GameObject like, Transform on)
    {
        Transform made = UnityEngine.Object.Instantiate(like, on).transform;
        made.gameObject.SetActive(false);
        return made;
    }

    // On the edge of a half: how high, and how deep from its back to its front.
    Vector3 Edge(int half, float high, float deep) => halves[half].TransformPoint(0f, high, deep);

    // Ripped: seconds since both halves are loose; below 0 only the skin gives.
    public void Show(float ripped, float floor, Transform view)
    {
        for (int i = 0; i < Threads; i++) Thread(i, floor);
        for (int i = 0; i < ribs.Length; i++) Rib(i, ripped);
        for (int i = 0; i < Guts; i++) Gut(i, ripped, floor);
        for (int i = 0; i < Lens; i++) Drop(i, ripped, view);
    }

    void Thread(int i, float floor)
    {
        float high = Mathf.Lerp(Top, Low, (i + Own(i, 1f)) / Threads), deep = (Own(i, 2f) - 0.5f) * 0.16f, holds = Mathf.Lerp(0.09f, 0.42f, Own(i, 3f));
        Vector3 a = Edge(0, high, deep), b = Edge(1, high + 0.05f * (Own(i, 4f) - 0.5f), deep), way = b - a;
        float far = way.magnitude, thin = Mathf.Lerp(1.6f, 0.5f, Mathf.Clamp01(far / holds));
        bool isWhole = far < holds;
        for (int k = 0; k < 2; k++)
        {
            Transform part = threads[i * 2 + k];
            part.gameObject.SetActive(far > 0.012f);
            // Whole it hangs through a little; broken both ends hang down from where they are fast.
            Vector3 from = k == 0 ? a : b, to = isWhole ? (a + b) / 2f + Vector3.down * (0.12f * far) : from + Vector3.down * (holds * 0.42f) + way.normalized * (k == 0 ? 0.03f : -0.03f);
            to.y = Mathf.Max(to.y, floor + 0.01f);
            Between(part, from, to, thin);
        }
    }

    // The drop is two centimetres long.
    static void Between(Transform part, Vector3 from, Vector3 to, float thin)
    {
        Vector3 way = to - from;
        if (way.sqrMagnitude < 1e-6f) way = Vector3.down * 0.001f;
        part.SetPositionAndRotation((from + to) / 2f, Quaternion.LookRotation(way));
        part.localScale = new Vector3(thin, thin, Mathf.Max(1f, way.magnitude / 0.021f));
    }

    void Rib(int i, float ripped)
    {
        int half = i < Ribs ? 0 : 1, k = i % Ribs;
        ribs[i].gameObject.SetActive(ripped > -0.5f);
        // The half on the side that the plane looks to is his right.
        float side = half == 0 ? -1f : 1f, open = 1f - Mathf.Pow(1f - Mathf.Clamp01((ripped - 0.05f * k + 0.1f) / 0.35f), 3f);
        ribs[i].SetLocalPositionAndRotation(new Vector3(side * 0.035f, RibsLow + RibsApart * k, 0.07f), Quaternion.Euler(0f, side * Mathf.Lerp(8f, 105f, open), side * -6f * k));
    }

    // One long thing in pieces: the first of it falls, and pulls the rest after it.
    void Gut(int i, float ripped, float floor)
    {
        float since = ripped - 0.22f - 0.055f * i;
        guts[i].gameObject.SetActive(ripped > 0f);
        Vector3 hangs = Vector3.Lerp(Edge(0, Low + 0.2f, 0.02f), Edge(1, Low + 0.2f, 0.02f), 0.35f + 0.3f * Own(i, 5f)), at = hangs;
        if (since > 0f)
        {
            float down = Falls * since * since, height = hangs.y - floor - 0.03f - 0.02f * (i % 3), fallen = Mathf.Clamp01(down / Mathf.Max(0.1f, height));
            Vector3 lies = new Vector3(0.24f * Mathf.Sin(i * 1.1f), 0f, 0.17f * Mathf.Cos(i * 1.7f));
            at += lies * fallen + Vector3.down * Mathf.Min(down, height);
        }
        guts[i].SetPositionAndRotation(at, Quaternion.Euler(20f * Own(i, 6f), i * 71f, 0f));
        guts[i].localScale = new Vector3(3.6f, 3.2f, 6.5f + 2f * Own(i, 7f));
    }

    void Drop(int i, float ripped, Transform view)
    {
        float since = ripped - 0.12f - 0.05f * i, side = i % 2 == 0 ? 1f : -1f;
        bool isThere = since > 0f && since < 1.5f;
        lens[i].gameObject.SetActive(isThere);
        if (!isThere) return;
        lens[i].SetPositionAndRotation(view.TransformPoint(side * (0.05f + 0.07f * Own(i, 8f)), 0.07f * (Own(i, 9f) - 0.4f) - 0.012f * since * since, 0.2f), view.rotation);
        lens[i].localScale = new Vector3(0.8f, 1f + 0.5f * since, 0.05f) * (0.6f + 0.8f * Own(i, 10f));
    }
}
