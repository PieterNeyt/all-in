using System;
using System.Collections.Generic;
using UnityEngine;

// The slime that comes out of the Glutton with everybody: drops that fly, a few of which stay as puddles, and strings from his lips to whoever slides away. One mesh, in the room. Everything follows from the time.
public class WoodsSpitSlime
{
    // Every drop, puddle and string is a skin of so many rings with so many points.
    const int Rings = 9, Around = 16, Drops = 16, Strings = 6, Each = Drops + Strings;
    // Of all of them together.
    const int Puddles = 10;
    const float Gravity = 9.8f, Snaps = 0.8f, Spreads = 0.55f, Sinks = 0.12f;
    // Of his own slime what is left of its colour in here, and the blood in it.
    static readonly Color Thick = new Color(0.4f, 0.42f, 0.6f), Blood = new Color(0.075f, 0.006f, 0.005f);

    readonly GameObject root;
    readonly Mesh mesh = new Mesh { name = "Slime of the film" };
    readonly int stays;
    readonly Vector3[] point, normal;
    readonly Vector3[] path = new Vector3[Rings];
    readonly float[] wide = new float[Rings];
    readonly Vector2[] ways = new Vector2[Around];

    // Like: the slime of the Glutton himself, for its colour and how it shines.
    public WoodsSpitSlime(Transform room, MeshFilter like, int people)
    {
        stays = Mathf.CeilToInt(Puddles / (float)people);
        for (int k = 0; k < Around; k++) ways[k] = new Vector2(Mathf.Cos(k * 2f * Mathf.PI / Around), Mathf.Sin(k * 2f * Mathf.PI / Around));
        root = new GameObject("Slime of the film");
        root.transform.SetParent(room, false);
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.AddComponent<MeshRenderer>().sharedMaterial = like.GetComponent<MeshRenderer>().sharedMaterial;
        int skins = people * Each, points = skins * Rings * Around;
        (point, normal) = (new Vector3[points], new Vector3[points]);
        var corners = new List<int>();
        var colors = new Color[points];
        Color slime = like.sharedMesh.colors[0] * Thick;
        slime.a = 1f;
        for (int i = 0; i < points; i++)
        {
            int skin = i / (Rings * Around), ring = i / Around % Rings, next = i + 1 - ((i + 1) % Around == 0 ? Around : 0);
            Vector2 way = ways[i % Around] * (ring * 0.22f);
            colors[i] = Color.Lerp(slime, Blood, 0.6f * Mathf.SmoothStep(0f, 1f, (Mathf.PerlinNoise(way.x + skin * 5.3f + 40f, way.y + 40f) - 0.5f) / 0.3f));
            if (ring < Rings - 1) corners.AddRange(new[] { i, next, i + Around, next, next + Around, i + Around });
        }
        mesh.MarkDynamic();
        mesh.SetVertices(point);
        mesh.SetColors(colors);
        // Without the second one the shader draws flowers on it.
        foreach (int channel in new[] { 0, 2 })
        {
            var given = new List<Vector4>();
            like.sharedMesh.GetUVs(channel, given);
            var all = new Vector4[points];
            Array.Fill(all, given[0]);
            mesh.SetUVs(channel, all);
        }
        mesh.SetTriangles(corners, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 12f);
        House.Mark(root.transform, NightRing.Glutton);
    }

    public void Gone()
    {
        UnityEngine.Object.Destroy(root);
        UnityEngine.Object.Destroy(mesh);
    }

    static float Chance(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.55f, 1f);

    // Everything in the room. Since: how long ago this one came out, Body: the middle of him.
    public void Show(int who, float since, Vector3 lips, Vector3 body, Func<float, float> floor)
    {
        for (int i = 0; i < Drops; i++) Drop(who * Each + i, i < stays, since - 0.2f * Chance(i, 1) + 0.06f, lips, floor);
        for (int i = 0; i < Strings; i++) String(who * Each + Drops + i, since, lips, body);
    }

    public void Send()
    {
        mesh.SetVertices(point);
        mesh.SetNormals(normal);
    }

    void Drop(int which, bool isPuddle, float t, Vector3 lips, Func<float, float> floor)
    {
        if (t <= 0f)
        {
            Nothing(which);
            return;
        }
        float size = isPuddle ? Mathf.Lerp(0.045f, 0.075f, Chance(which, 2)) : Mathf.Lerp(0.014f, 0.04f, Chance(which, 2));
        Vector3 from = lips + new Vector3(Mathf.Lerp(-0.35f, 0.35f, Chance(which, 3)), Mathf.Lerp(-0.25f, 0.25f, Chance(which, 4)), 0f), speed = new Vector3(Mathf.Lerp(-1.9f, 1.9f, Chance(which, 5)), Mathf.Lerp(-0.4f, 1.8f, Chance(which, 6)), -Mathf.Lerp(0.6f, 3.1f, Chance(which, 7)));
        float Falls(float high) => (speed.y + Mathf.Sqrt(speed.y * speed.y + 2f * Gravity * Mathf.Max(0.01f, from.y - high))) / Gravity;
        float lands = Falls(floor(from.z + speed.z * Falls(floor(0f)))), lies = t - lands;
        Vector3 At(float when) => from + speed * when + Vector3.down * (0.5f * Gravity * when * when);
        Vector3 way = speed + Vector3.down * (Gravity * Mathf.Min(t, lands));
        if (lies >= 0f)
        {
            if (isPuddle) Puddle(which, At(lands), size, lies, floor);
            else if (lies < Sinks) Blob(which, At(lands), way.normalized, size * (1f - lies / Sinks), 0f, t);
            else Nothing(which);
            return;
        }
        Blob(which, At(t), way.normalized, size, 0.012f * way.magnitude * Mathf.Pow(Chance(which, 12), 3f), t);
    }

    // Round, never quite, and it wobbles. What is long has its thick end in front.
    void Blob(int which, Vector3 at, Vector3 way, float size, float longer, float t)
    {
        float half = size + longer, tail = Mathf.Clamp01(longer / size);
        for (int r = 0; r < Rings; r++)
        {
            float turn = r * Mathf.PI / (Rings - 1f), along = -Mathf.Cos(turn);
            path[r] = at + way * (half * along);
            wide[r] = size * Mathf.Sin(turn) * Mathf.Lerp(1f, 0.6f + 0.4f * along, 0.8f * tail);
        }
        Skin(which, 0.16f, 9f * t);
    }

    // Its edge runs out in lobes and is round, and it lies thicker in the middle.
    void Puddle(int which, Vector3 at, float size, float lies, Func<float, float> floor)
    {
        float runs = 1f - Mathf.Pow(1f - Mathf.Clamp01(lies / Spreads), 3f), far = size * Mathf.Lerp(1f, Mathf.Lerp(2.2f, 3.6f, Chance(which, 13)), runs), high = Mathf.Lerp(size, 0.016f, runs);
        int first = which * Rings * Around;
        float one = 6.28f * Chance(which, 14), two = 6.28f * Chance(which, 15), flat = Mathf.Lerp(0.6f, 0.95f, Chance(which, 16));
        for (int r = 0; r < Rings; r++)
        {
            float part = Mathf.Sin(r / (Rings - 1f) * Mathf.PI / 2f), up = high * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(part, 5f)));
            for (int k = 0; k < Around; k++)
            {
                float angle = k * 2f * Mathf.PI / Around, lobes = 1f + runs * part * (0.16f * Mathf.Sin(2f * angle + one) + 0.12f * Mathf.Sin(3f * angle + two));
                Vector3 p = new Vector3(at.x + ways[k].x * part * far * lobes, 0f, at.z + ways[k].y * part * far * lobes * flat);
                p.y = floor(p.z) + 0.003f + up * (1f + 0.3f * part * Mathf.Sin(2f * angle + two));
                point[first + r * Around + k] = p;
            }
        }
        Smooth(which, Vector3.up, Vector3.up);
    }

    // It hangs through in lumps, gets thin and snaps; what is left is drawn back to his lips.
    void String(int which, float t, Vector3 lips, Vector3 body)
    {
        float snaps = Snaps * Mathf.Lerp(0.6f, 1.4f, Chance(which, 8)), left = 1f - Mathf.SmoothStep(0f, 1f, (t - snaps) / 0.35f);
        if (t <= 0f || left <= 0f)
        {
            Nothing(which);
            return;
        }
        Vector3 from = lips + new Vector3(Mathf.Lerp(-0.35f, 0.35f, Chance(which, 9)), Chance(which, 10) < 0.5f ? 0.3f : -0.3f, 0.12f), to = Vector3.Lerp(from, body + new Vector3(Mathf.Lerp(-0.15f, 0.15f, Chance(which, 11)), 0.05f, 0.3f), left);
        float far = (to - from).magnitude, thin = 0.034f / (1f + 1.3f * far);
        for (int r = 0; r < Rings; r++)
        {
            float part = r / (Rings - 1f);
            path[r] = Vector3.Lerp(from, to, part) + Vector3.down * ((0.5f + 1.1f * Chance(which, 12)) * Mathf.Min(1f, t / snaps) * far * part * (1f - part)) + Vector3.right * (0.06f * Mathf.Sin(5f * part + 6f * t + which) * Mathf.Sin(part * Mathf.PI));
            wide[r] = thin * (0.7f + 0.9f * Chance(which, 20 + r) + Mathf.Pow(2f * part - 1f, 4f));
        }
        Skin(which, 0.12f, 0f);
    }

    void Nothing(int which) => Array.Clear(point, which * Rings * Around, Rings * Around);

    // Around the path, with lumps.
    void Skin(int which, float lumps, float wobbles)
    {
        int at = which * Rings * Around;
        Vector3 all = path[Rings - 1] - path[0], x = Vector3.Cross(Mathf.Abs(all.y) > all.magnitude * 0.9f ? Vector3.forward : Vector3.up, all).normalized, y = Vector3.Cross(all, x).normalized;
        for (int r = 0; r < Rings; r++)
            for (int k = 0; k < Around; k++, at++)
            {
                float angle = k * 2f * Mathf.PI / Around, far = wide[r] * (1f + lumps * (Mathf.Sin(2f * angle + which + 0.5f * r + wobbles) + 0.6f * Mathf.Sin(3f * angle + 2.3f * which - 0.7f * r - wobbles)));
                point[at] = path[r] + (x * ways[k].x + y * ways[k].y) * far;
            }
        Smooth(which, -all.normalized, all.normalized);
    }

    // First and last: the way out at both ends, where all points of a ring can lie in one.
    void Smooth(int which, Vector3 first, Vector3 last)
    {
        int from = which * Rings * Around;
        for (int r = 0; r < Rings; r++)
            for (int k = 0; k < Around; k++)
            {
                int row = from + r * Around, up = from + Mathf.Min(r + 1, Rings - 1) * Around + k, down = from + Mathf.Max(r - 1, 0) * Around + k;
                Vector3 out_ = Vector3.Cross(point[row + (k + 1) % Around] - point[row + (k + Around - 1) % Around], point[up] - point[down]);
                normal[row + k] = out_.sqrMagnitude > 1e-14f ? out_.normalized : r < Rings / 2 ? first : last;
            }
    }
}
