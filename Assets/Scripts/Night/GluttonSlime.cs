using System;
using UnityEngine;

// The slime of the Glutton. Threads hang from an upper to a lower tooth and never leave the room between them; drool runs over the skin of his chin and falls from there.
[Serializable]
public class GluttonSlime
{
    class Strand
    {
        public bool IsWhole = true;
        public float Length, Pull, Heavy, Fallen = 9f, Size;
        public Vector3 Sway, Speed, Before, Left;
    }

    // Every tube has this many rows with this many points around.
    public const int Rows = 12, Around = 4, Skin = 6;
    const float Gravity = 9.8f, Meets = 0.06f, Floor = 0.015f;

    public MeshFilter Filter;
    public int Threads, Drools;
    // How thick, and how far a thread goes before it snaps or how long drool gets before it falls.
    public float[] Thick, Far;

    // Drool on the floor.
    [NonSerialized] public Action<Vector3> Landed;

    Mesh mesh;
    Vector3[] point, normal;
    Strand[] strands;
    readonly Vector3[] path = new Vector3[Rows];
    readonly float[] wide = new float[Rows];
    float clock;

    // A strand and the drop that falls from it.
    public int Tubes => 2 * (Threads + Drools);

    static float Own(int i) => Mathf.Repeat(i * 0.618f + 0.13f, 1f);
    static float Bell(float far, float size) => Mathf.Exp(-far * far / (size * size));

    void Prepare()
    {
        mesh = UnityEngine.Object.Instantiate(Filter.sharedMesh);
        mesh.MarkDynamic();
        Filter.sharedMesh = mesh;
        (point, normal, strands) = (new Vector3[Tubes * Rows * Around], new Vector3[Tubes * Rows * Around], new Strand[Threads + Drools]);
        for (int i = 0; i < strands.Length; i++) strands[i] = new Strand { Heavy = Own(i), Length = 0.03f };
    }

    // At gives the ends of the threads, two by two, and then for every drool its way over the skin.
    public void Show(float delta, Func<int, Vector3> at)
    {
        if (mesh == null) Prepare();
        delta = Mathf.Min(delta, 0.03f);
        clock += delta;
        for (int i = 0; i < Threads; i++) Thread(i, delta, at(2 * i), at(2 * i + 1));
        for (int i = 0; i < Drools; i++) Drool(Threads + i, delta, at, 2 * Threads + i * Skin);
        mesh.SetVertices(point);
        mesh.SetNormals(normal);
    }

    // Comes after what it hangs on, and swings on.
    static void Swing(Strand s, Vector3 hangsOn, float delta)
    {
        if (delta <= 0f) return;
        Vector3 moved = s.Before == Vector3.zero ? Vector3.zero : hangsOn - s.Before;
        s.Before = hangsOn;
        s.Sway -= moved * 0.7f;
        s.Speed += (-s.Sway * 130f - s.Speed * 7f) * delta;
        s.Sway = Vector3.ClampMagnitude(s.Sway + s.Speed * delta, 0.05f);
    }

    void Thread(int i, float delta, Vector3 top, Vector3 low)
    {
        Strand s = strands[i];
        float own = Own(i), gap = (low - top).magnitude, thick = Thick[i];
        Swing(s, (top + low) * 0.5f, delta);
        // Only inwards: his lips are in front.
        Vector3 sway = new Vector3(s.Sway.x * 0.5f, 0f, -Mathf.Abs(s.Sway.z)) * Mathf.Min(1f, gap * 4f);
        if (s.IsWhole && gap > Far[i])
        {
            (s.IsWhole, s.Length, s.Pull, s.Heavy) = (false, gap * Mathf.Lerp(0.4f, 0.7f, own), 0f, 0.3f);
            Let(s, top + (low - top) * 0.6f, thick);
        }
        else if (!s.IsWhole && gap < Meets) s.IsWhole = true;

        if (s.IsWhole)
        {
            float thin = thick * Mathf.Pow(Meets / Mathf.Max(gap, Meets), 0.45f), bead = Mathf.Repeat(clock * (0.16f + 0.2f * own) + own, 1.3f) - 0.15f;
            for (int r = 0; r < Rows; r++)
            {
                float t = r / (Rows - 1f), bow = 4f * t * (1f - t);
                path[r] = Vector3.Lerp(top, low, t) + (sway + new Vector3(0f, -0.12f, -0.1f) * (gap * own)) * bow;
                wide[r] = thin * (0.5f + 0.9f * Bell(t - bead, 0.07f)) + thick * 0.9f * (Bell(t, 0.13f) + Bell(t - 1f, 0.13f));
            }
        }
        else
        {
            // Shrinks like rubber, then gets longer until its end lets go. Never as far as the lower teeth.
            s.Heavy += delta * Mathf.Lerp(0.16f, 0.4f, own);
            s.Pull += ((0.05f + 0.2f * s.Heavy * s.Heavy - s.Length) * 160f - s.Pull * 11f) * delta;
            s.Length = Mathf.Clamp(s.Length + s.Pull * delta, 0.01f, gap * 0.75f);
            Dangle(0, top, (low - top) / Mathf.Max(gap, 0.001f), sway, s, thick);
            if (s.Heavy > 1.2f)
            {
                Let(s, path[Rows - 1], thick);
                s.Heavy = 0.25f;
            }
        }
        Tube(2 * i);
        // Falls on the lower tooth, wherever that has gone.
        s.Fallen += delta;
        float high = Mathf.Max(0.01f, s.Left.y - low.y), down = 0.5f * Gravity * s.Fallen * s.Fallen / high;
        Drop(2 * i + 1, Vector3.Lerp(s.Left, low, down), down < 1f ? s.Size : 0f, s.Fallen);
    }

    void Drool(int i, float delta, Func<int, Vector3> at, int first)
    {
        Strand s = strands[i];
        float own = Own(i + 3), thick = Thick[i], bead = Mathf.Repeat(clock * (0.12f + 0.1f * own) + own, 1.2f);
        for (int r = 0; r < Skin; r++)
        {
            float t = r / (Skin - 1f);
            path[r] = at(first + r);
            wide[r] = thick * (0.45f + 0.35f * t + 0.8f * Bell(t - bead, 0.16f)) * (r == 0 ? 0.3f : 1f);
        }
        Vector3 chin = path[Skin - 1];
        Swing(s, chin, delta);
        s.Heavy += delta * Mathf.Lerp(0.14f, 0.3f, own);
        s.Pull += ((0.02f + Far[i] * s.Heavy * s.Heavy - s.Length) * 120f - s.Pull * 10f) * delta;
        s.Length = Mathf.Clamp(s.Length + s.Pull * delta, 0.01f, chin.y - Floor);
        Dangle(Skin, chin, Vector3.down, new Vector3(s.Sway.x, 0f, Mathf.Max(0f, s.Sway.z)), s, thick);
        if (s.Heavy > 1.1f)
        {
            Let(s, path[Rows - 1], thick);
            s.Heavy = 0.2f;
        }
        Tube(2 * i);
        bool wasInAir = s.Size > 0f;
        s.Fallen += delta;
        Vector3 falls = s.Left + Vector3.down * (0.5f * Gravity * s.Fallen * s.Fallen);
        if (wasInAir && falls.y <= Floor)
        {
            s.Size = 0f;
            Landed?.Invoke(new Vector3(falls.x, Floor, falls.z));
        }
        Drop(2 * i + 1, falls, s.Size, s.Fallen);
    }

    // The rows from this one on: thin, with a heavy end.
    void Dangle(int from, Vector3 top, Vector3 way, Vector3 sway, Strand s, float thick)
    {
        for (int r = from; r < Rows; r++)
        {
            float t = (r - from + (from > 0 ? 1f : 0f)) / (Rows - 1f - from + (from > 0 ? 1f : 0f)), drop = 0.45f + 0.75f * Mathf.Min(1f, s.Heavy);
            path[r] = top + way * (s.Length * t) + sway * (t * t);
            wide[r] = r == Rows - 1 ? 0.0004f : thick * (0.85f * (1f - t) * (1f - t) + 0.22f + drop * Bell(t - 0.86f, 0.12f));
        }
    }

    static void Let(Strand s, Vector3 from, float size) => (s.Left, s.Fallen, s.Size) = (from, 0f, size);

    // Round at first, longer the faster it goes.
    void Drop(int tube, Vector3 at, float size, float time)
    {
        float tall = size * (1.4f + Mathf.Min(1.6f, 4f * time));
        for (int r = 0; r < Rows; r++)
        {
            float t = r / (Rows - 1f);
            path[r] = at + Vector3.up * (tall * (1f - 2f * t));
            wide[r] = size * 1.15f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.5f));
        }
        Tube(tube);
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
