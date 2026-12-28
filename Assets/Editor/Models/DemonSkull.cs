using System;
using UnityEngine;

// The numbers of his head at one stage, with the mouth shut or open: where the lips run, where the eyes are and where the skull is.
public class DemonSkull
{
    // How far he is at every stage of DemonPart, for what grows evenly.
    static readonly float[] Growth = { 0f, 0.42f, 0.8f, 1f };
    // Half of the mouth in degrees around the head, its lowest point, how far the corners rise, how far it stands open when shut, how far the jaw falls and the lip lifts.
    static readonly float[] Wides = { 54f, 80f, 94f, 106f }, Lows = { 0.068f, 0.06f, 0.056f, 0.062f }, Rises = { 0.04f, 0.066f, 0.086f, 0.104f }, Gapes = { 0.023f, 0.03f, 0.034f, 0.002f }, Falls = { 0.035f, 0.11f, 0.185f, 0.25f }, Lifts = { 0f, 0.012f, 0.026f, 0.034f };
    // Where a column of the skin goes on from the mouth to the back of the head, and how far the middle lies before the joint.
    public const float Corner = 0.78f, Deep = 0.02f;
    const float Round = 0.11f, RoundBelow = 0.079f;

    public readonly int K;
    public readonly float G, Open;
    // How far the host smiles too wide, only before he changes.
    readonly float grins;
    readonly Func<Vector3, float> field;
    Volume mask, own, hair;

    public DemonSkull(int stage, bool isOpen, float grins = 0f)
    {
        this.grins = grins;
        (K, G, Open) = (stage, Growth[stage], isOpen ? 1f : 0f);
        field = stage == 0 ? Before() : After().At;
    }

    public float M(float before, float after) => Mathf.LerpUnclamped(before, after, G);
    public float Falling => Falls[K] * Open;
    public float Wide => Wides[K] + 38f * grins;

    // ---- The lips: u from -1 to 1 is from corner to corner ----

    float Gape(float u) => Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), M(2f, 2.3f))), M(0.62f, 0.72f));
    // One corner is torn a little higher than the other.
    float Rest(float u) => Lows[K] + (Rises[K] + 0.062f * grins) * Mathf.Pow(Mathf.Abs(u), M(2f, 2.3f)) + 0.012f * G * u * Mathf.Abs(u) + 0.004f * G * Mathf.Sin(u * 9f);
    public float Lower(float u) => Rest(u) - Falling * Gape(u) * (1f + 0.05f * G * Mathf.Sin(u * 7f + 1f));
    public float Upper(float u) => Rest(u) + (Gapes[K] + 0.013f * grins) * Gape(u) * (1f - Open * 0.3f * G) + Lifts[K] * Open * Gape(u) * (1f + 0.35f * Mathf.Cos(u * 11f) * G);

    // How far the lids close over the eye, from 0 to 1. The upper one is lower on the side of the nose, and the right eye is narrower than the left.
    public float Hood(float side, float inwards) => new[] { 0f, 0.05f, 0.4f, 0.54f }[K] * (side < 0f ? 0.85f : 1.2f) * (1f + 0.7f * inwards);
    public float Sag(float side) => new[] { 0f, 0f, 0.18f, 0.27f }[K] * (side < 0f ? 0.7f : 1.5f);

    // How far the teeth stand apart while the mouth is shut.
    public float Clenched(float u) => (Gapes[K] + 0.013f * grins) * Gape(u);

    // How far from the lips, in metres along the skin.
    public float FromLips(float turn, float high, bool isUpper)
    {
        float u = Mathf.Clamp(turn / Wide, -1f, 1f), past = Mathf.Max(0f, Mathf.Abs(turn) - Wide) * Mathf.Deg2Rad * 0.13f, up = high - (isUpper ? Upper(u) : Lower(u));
        return Mathf.Sqrt(up * up + past * past);
    }

    // ---- The eyes ----

    // From the third stage on they sink into sockets that stay as large as they were.
    const float Shrunk = 0.2f;
    float Deeper => K < 2 ? 0f : G;
    public float Socket(float side) => Eye(side, false).size / (1f - Shrunk * Deeper);

    public (Vector3 at, float size) Eye(float side, bool isWide)
    {
        // The left one has come out further.
        float size = new[] { 0.029f, 0.037f, 0.045f, 0.0515f }[K] * (1f + (side < 0f ? 0.1f : -0.04f) * G) * (1f - Shrunk * Deeper);
        return (new Vector3(side * M(0.044f, 0.0685f), M(0.2f, 0.238f) + (side < 0f ? -0.006f : 0.005f) * G, M(0.086f, 0.098f) - 0.016f * Deeper + (isWide ? 0.004f * G : 0f)), size);
    }

    // ---- The skull ----

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // The mask of the host and the head it is tied to.
    Func<Vector3, float> Before()
    {
        mask = Host.MaskShape();
        own = Host.Shape();
        hair = Host.HairShape();
        foreach (float side in DemonHead.Sides) own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
        var core = new Volume().Limb(V(0f, 0.23f, 0f), V(0f, -Falling * 0.6f, 0.03f), 0.05f, 0.03f);
        // The jaw goes down, so what is asked lies higher in the shut face.
        return p => Mathf.Min(core.At(p), Mathf.Min(mask.At(p + V(0f, Falling * Flesh.Step(0.075f, 0.05f, p.y) * Flesh.Step(0f, 0.05f, p.z), 0f)), Mathf.Min(own.At(p), hair.At(p))));
    }

    public bool IsMask(Vector3 p) => mask.At(p) < 0.004f || Open > 0f && p.y < 0.07f && p.z > 0.03f;
    public bool IsHair(Vector3 p) => hair.At(p) < 0.003f;

    Volume After()
    {
        float fall = Falling;
        var head = new Volume()
            .Ball(V(0f, M(0.232f, 0.288f), M(-0.005f, -0.03f)), V(M(0.11f, 0.15f), M(0.126f, 0.118f), M(0.122f, 0.15f)))
            .Ball(V(0f, M(0.12f, 0.16f), M(0.025f, 0.02f)), V(M(0.085f, 0.122f), M(0.1f, 0.1f), M(0.088f, 0.108f)), 0.06f)
            .Ball(V(0f, M(0.06f, 0.045f) - fall * 0.95f, M(0.035f, 0.04f)), V(M(0.07f, 0.118f - 0.035f * Open), M(0.06f, 0.06f), M(0.08f, 0.1f)), 0.05f)
            .Ball(V(0f, M(0.008f, -0.008f) - fall, M(0.062f, 0.108f)), V(M(0.034f, 0.056f), M(0.026f, 0.036f), M(0.032f, 0.045f)), 0.045f)
            .Limb(V(0f, 0.25f, 0f), V(0f, 0.04f - fall, 0.01f), 0.05f, 0.05f);
        foreach (float side in DemonHead.Sides)
        {
            // Cheekbones, pushed up by the corners of the mouth, and what is left of the cheeks between the jaws.
            head.Ball(V(side * M(0.07f, 0.1f), M(0.145f, 0.165f), M(0.07f, 0.082f)), V(M(0.03f, 0.042f), M(0.024f, 0.03f), M(0.03f, 0.05f)), 0.03f);
            head.Limb(V(side * M(0.075f, 0.125f), 0.1f, 0.005f), V(side * M(0.06f, 0.108f - 0.05f * Open), 0.04f - fall * 0.8f, 0.02f), M(0.03f, 0.036f), M(0.025f, 0.04f), 0.04f);
            head.CarveBall(V(side * M(0.085f, 0.135f), M(0.075f, 0.085f) - fall * 0.45f, M(0.075f, 0.1f)), V(M(0.02f, 0.034f), 0.035f, 0.04f) * (1f - 0.5f * G * Open), 0.04f);
            // Brows that press on the eyes.
            head.Limb(V(side * 0.012f, M(0.245f, 0.282f), M(0.112f, 0.148f)), V(side * M(0.075f, 0.12f), M(0.255f, 0.332f), M(0.085f, 0.07f)), M(0.01f, 0.026f), M(0.012f, 0.022f), 0.035f);
            head.CarveBall(V(side * M(0.112f, 0.172f), M(0.24f, 0.25f), 0.03f), V(0.02f, 0.04f, 0.045f), 0.035f);
            Vector3 eye = Eye(side, false).at;
            head.CarveBall(eye + V(0f, 0f, 0.012f + 0.01f * Deeper), Vector3.one * (Socket(side) + 0.006f), 0.01f);
        }
        // The nose has shrunk to a snout.
        head.Limb(V(0f, M(0.212f, 0.258f), M(0.11f, 0.128f)), V(0f, M(0.142f, 0.188f), M(0.14f, 0.166f)), M(0.0095f, 0.012f), M(0.015f, 0.016f), 0.016f);
        foreach (float side in DemonHead.Sides)
        {
            head.Ball(V(side * M(0.01f, 0.015f), M(0.14f, 0.178f), M(0.135f, 0.155f)), V(M(0.008f, 0.012f), M(0.008f, 0.011f), M(0.008f, 0.014f)), 0.014f);
            head.CarveBall(V(side * M(0.008f, 0.012f), M(0.13f, 0.174f), M(0.15f, 0.178f)), V(M(0.008f, 0.0075f), M(0.005f, 0.0095f), 0.018f), 0.004f);
        }
        return head;
    }

    // ---- To put something on it ----

    // From here on the skin goes round over the skull, or in under the chin.
    float Top => M(0.26f, 0.33f);
    float Bottom => M(0.03f, 0.012f) - Falling;
    public float Crown => Top + Round * Mathf.PI / 2f;
    public float Throat => Bottom - RoundBelow * Mathf.PI / 2f;

    public float Turn(float column)
    {
        float away = Mathf.Abs(column);
        return Mathf.Sign(column) * (away < Corner ? Wide * away / Corner : Mathf.Lerp(Wide, 180f, (away - Corner) / (1f - Corner)));
    }

    // Straight in from the side at a height; above the brow and below the chin ever steeper.
    public Vector3 Touch(float turn, float high)
    {
        (float y, float up) = high > Top ? (Top, (high - Top) / Round) : high < Bottom ? (Bottom, (high - Bottom) / RoundBelow) : (high, 0f);
        up = Mathf.Clamp(up, -Mathf.PI / 2f, Mathf.PI / 2f);
        float angle = turn * Mathf.Deg2Rad;
        Vector3 way = V(Mathf.Sin(angle) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(angle) * Mathf.Cos(up)), from = V(0f, y, Deep);
        for (float far = 0.42f; far > 0f;)
        {
            float distance = field(from + way * far);
            if (distance < 0.0003f) return from + way * far;
            far -= Mathf.Max(distance * 0.55f, 0.0003f);
        }
        throw new InvalidOperationException($"Stage {K}, open {Open}: no head at {turn} degrees, height {high}.");
    }

    // The skin straight behind a point before the face.
    public Vector3 Front(float x, float y)
    {
        float z = 0.3f;
        while (z > -0.02f)
        {
            float distance = field(V(x, y, z));
            if (distance < 0.0004f) break;
            z -= Mathf.Max(distance * 0.55f, 0.0004f);
        }
        return V(x, y, z);
    }
}
