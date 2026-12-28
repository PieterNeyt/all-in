using System;
using UnityEngine;

// The slime between his teeth. Every thread hangs on a point of an upper and a lower tooth: it gets thinner the further the jaw falls, snaps, shrinks back, and what is left drips. When the teeth meet again it sticks again.
[Serializable]
public class DemonSlime
{
    [Serializable]
    public struct Thread
    {
        // Points of the mouth.
        public int Top, Bottom;
        // In metres: half as thick as this where it is not stretched, and how far it can go.
        public float Thick, Snaps;
    }

    class State
    {
        public bool IsWhole = true;
        public float Upper, Lower, Pull, Heavy;
    }

    class Drop
    {
        public Vector3 At, Speed;
        public float Gone = Falls, Size;
    }

    // The mesh has this many rows for a thread or a drop, with this many points around each.
    public const int Rows = 9, Around = 4, Drops = 6;
    // The rows that stay above when it snaps.
    const int Above = 6;
    const float From = 0.45f, Meets = 0.02f, Slack = 0.03f, Longest = 0.075f, Falls = 0.9f, Gravity = 9.8f;

    public MeshFilter Filter;
    public Thread[] Threads;

    Mesh mesh;
    Vector3[] point, normal;
    State[] states;
    Drop[] drops;
    readonly Vector3[] path = new Vector3[Rows];
    readonly float[] wide = new float[Rows];
    Vector3 before, trails;
    float clock;
    int next;

    static float Bell(float far, float size) => Mathf.Exp(-far * far / (size * size));

    // Each its own, always the same.
    static float Own(int i) => Mathf.Repeat(i * 0.618f + 0.13f, 1f);

    void Prepare()
    {
        mesh = UnityEngine.Object.Instantiate(Filter.sharedMesh);
        mesh.MarkDynamic();
        Filter.sharedMesh = mesh;
        int all = (Threads.Length + Drops) * Rows * Around;
        (point, normal, states, drops) = (new Vector3[all], new Vector3[all], new State[Threads.Length], new Drop[Drops]);
        for (int i = 0; i < states.Length; i++) states[i] = new State();
        for (int i = 0; i < Drops; i++) drops[i] = new Drop();
        before = Filter.transform.position;
    }

    // After the mouth has its shape and the head its place.
    public void Show(float delta, DemonPart mouth, float danger) => Show(delta, mouth.At, Mathf.SmoothStep(0f, 1f, (danger - From) / 0.4f));

    // At gives the place of an end of a thread, grown from 0 to 1 how thick they are.
    public void Show(float delta, Func<int, Vector3> at, float grown)
    {
        if (mesh == null) Prepare();
        Filter.gameObject.SetActive(grown > 0f);
        if (grown <= 0f || delta <= 0f) return;
        clock += delta;
        Transform head = Filter.transform;
        Vector3 down = head.InverseTransformDirection(Vector3.down), moved = head.position - before;
        before = head.position;
        // Put elsewhere is not moved.
        if (moved.sqrMagnitude > 0.25f) moved = Vector3.zero;
        trails = Vector3.ClampMagnitude(Vector3.Lerp(trails - moved * 0.6f, Vector3.zero, 1f - Mathf.Exp(-9f * delta)), 0.05f);
        Vector3 late = head.InverseTransformDirection(trails);
        for (int i = 0; i < Threads.Length; i++) Hang(i, delta, at(Threads[i].Top), at(Threads[i].Bottom), down, late, grown);
        for (int i = 0; i < Drops; i++) Fall(i, delta, head);
        mesh.SetVertices(point);
        mesh.SetNormals(normal);
    }

    void Hang(int i, float delta, Vector3 top, Vector3 bottom, Vector3 down, Vector3 late, float grown)
    {
        Thread thread = Threads[i];
        State state = states[i];
        float gap = (bottom - top).magnitude, own = Own(i), size = thread.Thick * grown;
        if (state.IsWhole && gap > thread.Snaps)
        {
            float breaks = Mathf.Lerp(0.35f, 0.7f, own);
            (state.IsWhole, state.Upper, state.Lower, state.Pull, state.Heavy) = (false, gap * breaks, gap * (1f - breaks) * 0.8f, 0f, 0.4f);
            Let(top + (bottom - top) * breaks, size * 1.1f);
        }
        else if (!state.IsWhole && gap < Meets) state.IsWhole = true;
        if (state.IsWhole) Stretch(own, size, gap, top, bottom, down, late);
        else Drip(state, delta, own, size, top, bottom, down, late);
        Tube(i);
    }

    // The same slime over a longer way, with a bead that runs down it.
    void Stretch(float own, float size, float gap, Vector3 top, Vector3 bottom, Vector3 down, Vector3 late)
    {
        float thin = size * Mathf.Pow(Slack / Mathf.Max(gap, Slack), 0.4f), sag = (0.012f + 0.07f * gap * own) * Mathf.Min(1f, gap * 12f), bead = Mathf.Repeat(clock * (0.22f + 0.2f * own) + own * 7f, 1.3f) - 0.15f;
        for (int r = 0; r < Rows; r++)
        {
            float t = r / (Rows - 1f);
            path[r] = Vector3.Lerp(top, bottom, t) + (down * sag + late * own) * (4f * t * (1f - t));
            wide[r] = thin * (0.42f + 3.4f * Mathf.Pow(Mathf.Abs(t - 0.5f), 2.2f) + 1.1f * Bell(t - bead, 0.09f)) + size * 0.7f * (Bell(t, 0.07f) + Bell(t - 1f, 0.07f));
        }
    }

    // Shrinks like rubber, a little too far, and then slowly gets longer until its end lets go.
    void Drip(State state, float delta, float own, float size, Vector3 top, Vector3 bottom, Vector3 down, Vector3 late)
    {
        float step = Mathf.Min(delta, 0.03f), rest = 0.02f + 0.02f * own + Longest * 0.5f * state.Heavy * state.Heavy;
        state.Heavy += delta * Mathf.Lerp(0.18f, 0.5f, own);
        state.Pull += ((rest - state.Upper) * 420f - state.Pull * 17f) * step;
        state.Upper = Mathf.Max(0.008f, state.Upper + state.Pull * step);
        state.Lower = Mathf.Lerp(state.Lower, 0.004f, 1f - Mathf.Exp(-22f * delta));
        for (int r = 0; r < Above; r++)
        {
            float t = r / (Above - 1f);
            path[r] = top + (down * state.Upper + late * (1f + own)) * t;
            wide[r] = size * (0.9f * (1f - t) * (1f - t) + 0.28f + (0.5f + 0.5f * state.Heavy) * Bell(t - 0.84f, 0.16f)) * (r == Above - 1 ? 0.05f : 1f);
        }
        Vector3 up = (top - bottom).normalized;
        for (int r = Above; r < Rows; r++)
        {
            float t = (r - Above) / (Rows - Above - 1f);
            path[r] = bottom + up * (state.Lower * (1f - t));
            wide[r] = size * 1.1f * t;
        }
        if (state.Heavy < 1.5f) return;
        Let(path[Above - 2], size);
        state.Heavy = 0.3f;
    }

    // From a place on the head.
    void Let(Vector3 at, float size)
    {
        Drop drop = drops[next++ % Drops];
        (drop.At, drop.Speed, drop.Gone, drop.Size) = (Filter.transform.TransformPoint(at), Vector3.zero, 0f, size);
    }

    // In the world, because he goes on without it.
    void Fall(int i, float delta, Transform head)
    {
        Drop drop = drops[i];
        drop.Gone += delta;
        drop.Speed += Vector3.down * (Gravity * delta);
        drop.At += drop.Speed * delta;
        Vector3 at = head.InverseTransformPoint(drop.At), up = head.InverseTransformDirection(Vector3.up);
        float size = drop.Gone < Falls ? drop.Size : 0f, tall = size * (1.5f + Mathf.Min(3f, -drop.Speed.y));
        for (int r = 0; r < Rows; r++)
        {
            float t = r / (Rows - 1f);
            path[r] = at + up * (tall * (1.4f - 2.4f * t));
            wide[r] = size * 1.3f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.8f));
        }
        Tube(Threads.Length + i);
    }

    void Tube(int which)
    {
        int at = which * Rows * Around;
        for (int r = 0; r < Rows; r++)
        {
            Vector3 along = path[Mathf.Min(r + 1, Rows - 1)] - path[Mathf.Max(r - 1, 0)], x = Vector3.Cross(Vector3.forward, along).normalized, y = Vector3.Cross(along, x).normalized;
            for (int k = 0; k < Around; k++, at++)
            {
                float angle = k * 2f * Mathf.PI / Around;
                normal[at] = x * Mathf.Cos(angle) + y * Mathf.Sin(angle);
                point[at] = path[r] + normal[at] * wide[r];
            }
        }
    }
}
