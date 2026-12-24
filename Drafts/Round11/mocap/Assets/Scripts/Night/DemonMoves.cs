using UnityEngine;

// Recorded movement for the demon, made by Drafts/Round11/mocap/tools/make.mjs. From "The 100STYLE Dataset - Ian Mason" (CC BY 4.0) and a wolf of Quaternius (CC0).
// Lengths are in legs and arms, turns in degrees, all from the way he goes.
public class DemonMoves
{
    // What is in a row, from this column on. Of a foot: how high its toes are, where it points, how far aside, how far the heel is up.
    public const int Hips = 0, Body = 3, Head = 6, Hands = 9, Elbows = 15, Feet = 21, Foot = 4;
    const int Strides = 4, PerStride = 32, Columns = 29, Kinds = 4, Paws = 4, Gallops = 12;
    const float Grows = 0.6f;
    // From which danger he moves like the clip with this number.
    static readonly float[] Stages = { 0f, 0.5f, 0.8f, 1f };

    class Clip
    {
        public float Stride, Speed, Seconds;
        // For every stride: when each paw leaves, and how long it is in the air.
        public readonly float[] Leaves = new float[Strides * Paws], Air = new float[Strides * Paws];
        public readonly float[] Rows = new float[Strides * PerStride * Columns];
    }

    static Clip[] clips;

    // First four that walk, then four that run, four that stand, and the gallop.
    readonly float[] shares = new float[Gallops + 1];
    float still, four;

    public DemonMoves()
    {
        if (clips == null) clips = Read(Resources.Load<TextAsset>("Demon moves").bytes);
    }

    static Clip[] Read(byte[] from)
    {
        int at = 4;
        float Next() { at += 4; return System.BitConverter.ToSingle(from, at - 4); }
        var all = new Clip[System.BitConverter.ToInt32(from, 0)];
        for (int c = 0; c < all.Length; c++)
        {
            Clip clip = all[c] = new Clip { Stride = Next(), Speed = Next(), Seconds = Next() };
            for (int s = 0; s < Strides; s++)
            {
                for (int k = 0; k < Paws; k++) clip.Leaves[s * Paws + k] = Next();
                for (int k = 0; k < Paws; k++) clip.Air[s * Paws + k] = Next();
            }
            for (int i = 0; i < clip.Rows.Length; i++, at += 2)
            {
                int column = i % Columns;
                bool isTurn = column >= Body && column < Hands || column >= Feet && (column - Feet) % 2 == 1;
                clip.Rows[i] = System.BitConverter.ToInt16(from, at) / (isTurn ? 100f : 10000f);
            }
        }
        return all;
    }

    // From 0 to 1: how much he runs, stands still, and is on four legs.
    public void Mix(float danger, float runs, float still, float four)
    {
        (this.still, this.four) = (still, four);
        for (int i = 0; i < Kinds; i++)
        {
            float below = i == 0 ? 1f : Mathf.InverseLerp(Stages[i - 1], Stages[i], danger), above = i == Kinds - 1 ? 0f : Mathf.InverseLerp(Stages[i], Stages[i + 1], danger), much = Mathf.Min(below, 1f - above);
            (shares[i], shares[Kinds + i], shares[2 * Kinds + i]) = (much * (1f - runs), much * runs, much);
        }
    }

    static int Whole(float stride) => (Mathf.FloorToInt(stride) % Strides + Strides) % Strides;

    static float At(Clip clip, float stride, int column)
    {
        float row = (stride - Mathf.Floor(stride / Strides) * Strides) * PerStride;
        int i = Mathf.FloorToInt(row), all = Strides * PerStride;
        float from = clip.Rows[i % all * Columns + column], to = clip.Rows[(i + 1) % all * Columns + column];
        return from + (to - from) * (row - i);
    }

    // On two legs, at this moment of his strides and this moment of standing.
    public float At(float stride, float seconds, int column)
    {
        float moves = 0f, stands = 0f;
        for (int i = 0; i < 2 * Kinds; i++) if (shares[i] > 0f && still < 1f) moves += shares[i] * At(clips[i], stride, column);
        for (int i = 2 * Kinds; i < Gallops; i++) if (shares[i] > 0f && still > 0f) stands += shares[i] * At(clips[i], seconds / clips[i].Seconds * Strides, column);
        return moves * (1f - still) + stands * still;
    }

    public Vector3 Three(float stride, float seconds, int column) => new Vector3(At(stride, seconds, column), At(stride, seconds, column + 1), At(stride, seconds, column + 2));

    // Of a foot in the air: t from 0 to 1 is from leaving to landing.
    public float Swing(int foot, int stride, float t, float seconds, int column)
    {
        int row = Whole(stride) * Paws + foot;
        float moves = 0f;
        for (int i = 0; i < 2 * Kinds; i++) if (shares[i] > 0f) moves += shares[i] * At(clips[i], stride + clips[i].Leaves[row] + clips[i].Air[row] * t, Feet + foot * Foot + column);
        return Mathf.Lerp(moves, At(0f, seconds, Feet + foot * Foot + column), still);
    }

    public float Gallop(float stride, int column) => At(clips[Gallops], stride, column);

    // The first time after this moment that a paw leaves, and in which stride.
    public float Leaves(int paw, float after, out int stride)
    {
        for (stride = Mathf.FloorToInt(after) - 1; ; stride++)
        {
            float when = stride + Of(paw, stride, false);
            if (when >= after) return when;
        }
    }

    public float Air(int paw, int stride) => Of(paw, stride, true);

    float Of(int paw, int stride, bool isAir)
    {
        int row = Whole(stride) * Paws + paw;
        float two = 0f, gallop = isAir ? clips[Gallops].Air[row] : clips[Gallops].Leaves[row];
        if (paw >= 2) return gallop;
        for (int i = 0; i < 2 * Kinds; i++) two += shares[i] * (isAir ? clips[i].Air[row] : clips[i].Leaves[row]);
        return Mathf.Lerp(two, gallop, four);
    }

    // In legs. Of everything on legs the step grows with the speed like this (Alexander); quick is the speed over the root of gravity times leg.
    public float Stride(float quick)
    {
        float all = 0f;
        for (int i = 0; i < 2 * Kinds; i++) all += shares[i] * clips[i].Stride * Mathf.Pow(quick / clips[i].Speed, Grows);
        return Mathf.Lerp(all, 2.3f * Mathf.Pow(quick, Grows), four);
    }
}
