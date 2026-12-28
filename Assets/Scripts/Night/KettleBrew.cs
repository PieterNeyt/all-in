using UnityEngine;
using UnityEngine.Rendering;

// What is in the kettle: one mesh, moved by hand. A round surface that boils and turns, and balls that are bubbles in it or drops of a splash above it. In the places of the kettle.
public class KettleBrew
{
    // How it looks, in linear light: in the troughs and on the crests, how much it glows itself, and the lamp above it.
    public struct Look
    {
        public Color Deep, Pale;
        public float Glow, Lamp;

        public static Look Between(Look a, Look b, float t) => new Look { Deep = Color.Lerp(a.Deep, b.Deep, t), Pale = Color.Lerp(a.Pale, b.Pale, t), Glow = Mathf.Lerp(a.Glow, b.Glow, t), Lamp = Mathf.Lerp(a.Lamp, b.Lamp, t) };
    }

    // The middle of the surface at rest.
    public const float High = 0.665f;
    const float Wide = 0.382f;
    const int Rings = 13, Around = 32, Balls = 22, Drops = 10, Rows = 5, Sides = 7, Flat = Rings * Around, All = Flat + Balls * Rows * Sides;
    const float Falls = 9.8f;

    readonly Mesh mesh = new Mesh { name = "Brew" };
    readonly Vector3[] points = new Vector3[All], normals = new Vector3[All];
    readonly Color[] colours = new Color[All];
    // Gloss, metal, glow and the size of the pattern, as Clay.shader reads it.
    readonly Vector4[] surfaces = new Vector4[All];

    // Of this moment.
    float now, boils, whirls, swirl, since;
    Vector3 hit;

    public KettleBrew()
    {
        var triangles = new int[((Rings - 1) * Around + Balls * (Rows - 1) * Sides) * 6];
        int at = 0;
        void Quad(int a, int b, int c, int d)
        {
            (triangles[at], triangles[at + 1], triangles[at + 2], triangles[at + 3], triangles[at + 4], triangles[at + 5]) = (a, b, c, b, d, c);
            at += 6;
        }
        for (int r = 0; r < Rings - 1; r++)
            for (int k = 0; k < Around; k++) Quad((r + 1) * Around + k, (r + 1) * Around + (k + 1) % Around, r * Around + k, r * Around + (k + 1) % Around);
        for (int i = 0; i < Balls; i++)
            for (int r = 0; r < Rows - 1; r++)
                for (int k = 0; k < Sides; k++)
                {
                    int first = Flat + (i * Rows + r) * Sides, next = (k + 1) % Sides;
                    Quad(first + k, first + next, first + Sides + k, first + Sides + next);
                }
        mesh.MarkDynamic();
        mesh.SetVertices(points);
        mesh.SetUVs(2, new Vector4[All]);
        mesh.SetTriangles(triangles, 0);
        mesh.bounds = new Bounds(Vector3.up * High, new Vector3(1.4f, 1f, 1.4f));
    }

    // Boil and whirl from 0 to 1, turned is how far it has been stirred in radians. Splashed is how long ago something fell in at this place.
    public void Show(Look look, float boil, float whirl, float turned, float splashed, Vector3 at)
    {
        (now, boils, whirls, swirl, since, hit) = (Time.time, boil, whirl, turned + Time.time * 0.25f, splashed, at);
        for (int r = 0; r < Rings; r++)
        {
            float part = r / (Rings - 1f);
            for (int k = 0; k < Around; k++)
            {
                float a = k * 2f * Mathf.PI / Around, x = Mathf.Sin(a) * part * Wide, z = Mathf.Cos(a) * part * Wide, high = HighAt(x, z);
                int i = r * Around + k;
                points[i] = new Vector3(x, High + high, z);
                normals[i] = new Vector3(high - HighAt(x + 0.01f, z), 0.01f, high - HighAt(x, z + 0.01f)).normalized;
                // Threads that wind to the middle, and scum along the iron.
                float thread = 0.5f + 0.5f * Mathf.Sin(2f * (a - swirl) + part * 7f + 1.2f * Mathf.Sin(3f * a - swirl + now * 0.3f)), scum = 1f - 0.6f * Mathf.SmoothStep(0f, 1f, (part - 0.8f) / 0.2f);
                Colour(i, Color.Lerp(look.Deep, look.Pale, thread * thread) * scum, look.Glow * (0.55f + 0.45f * thread) * scum);
            }
        }
        for (int i = 0; i < Balls; i++) Ball(i, look);
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetColors(colours);
        mesh.SetUVs(0, surfaces);
    }

    void Colour(int i, Color colour, float glow) => (colours[i], surfaces[i]) = (colour, new Vector4(0.85f, 0f, glow, 1f));

    float HighAt(float x, float z)
    {
        float far = Mathf.Sqrt(x * x + z * z) / Wide, high = (0.0012f + 0.0035f * boils) * (Mathf.Sin(x * 31f + now * 2.3f) + Mathf.Sin(z * 27f - now * 1.9f) + Mathf.Sin((x + z) * 19f + now * 3.1f));
        // Stirred, it is hollow in the middle and climbs against the iron.
        high += whirls * (0.022f * far * far - 0.03f * (1f - far) * (1f - far));
        float away = Mathf.Sqrt((x - hit.x) * (x - hit.x) + (z - hit.z) * (z - hit.z)), behind = since - away / 0.75f;
        return behind > 0f && behind < 2f ? high + 0.022f * Mathf.Exp(-3.2f * behind) * Mathf.Sin(behind * 17f) : high;
    }

    void Ball(int i, Look look)
    {
        (Vector3 at, float size) = i < Drops && since < 0.7f ? Drop(i) : Bubble(i);
        for (int r = 0; r < Rows; r++)
        {
            float up = (r / (Rows - 1f) - 0.5f) * Mathf.PI, level = Mathf.Cos(up);
            for (int k = 0; k < Sides; k++)
            {
                float a = k * 2f * Mathf.PI / Sides;
                var way = new Vector3(Mathf.Sin(a) * level, Mathf.Sin(up), Mathf.Cos(a) * level);
                int n = Flat + (i * Rows + r) * Sides + k;
                (points[n], normals[n]) = (at + way * size, way);
                Colour(n, Color.Lerp(look.Deep, look.Pale, 0.45f + 0.4f * way.y), look.Glow * 0.9f);
            }
        }
    }

    (Vector3, float) Drop(int i)
    {
        float a = i * 2.4f, out_ = 0.35f + 0.5f * FilmTrack.Own(i, 1f), up = 1.3f + 1.1f * FilmTrack.Own(i, 2f);
        Vector3 at = new Vector3(hit.x, High, hit.z) + new Vector3(Mathf.Sin(a) * out_, up - Falls / 2f * since, Mathf.Cos(a) * out_) * since;
        return (at, at.y < High - 0.02f ? 0f : 0.007f + 0.008f * FilmTrack.Own(i, 3f));
    }

    // It swells, stands still for a moment and is gone. Every time at another place.
    (Vector3, float) Bubble(int i)
    {
        float time = now / (0.7f + 1.3f * FilmTrack.Own(i, 4f)) + 9f * FilmTrack.Own(i, 5f), part = time % 1f;
        int turn = i + (int)time % 97 * Balls;
        if (FilmTrack.Own(turn, 6f) > boils) return (Vector3.up * High, 0f);
        float a = FilmTrack.Own(turn, 7f) * 2f * Mathf.PI, far = Wide * 0.88f * Mathf.Sqrt(FilmTrack.Own(turn, 8f)), size = Mathf.Lerp(0.009f, 0.034f, FilmTrack.Own(turn, 9f) * boils) * FilmTrack.Rise(part, 0f, 0.6f) * (part < 0.93f ? 1f : 0f), x = Mathf.Sin(a) * far, z = Mathf.Cos(a) * far;
        return (new Vector3(x, High + HighAt(x, z) - size * 0.3f, z), size);
    }

    public void Draw(Matrix4x4 place, Material clay) => Graphics.RenderMesh(new RenderParams(clay) { rendererShaderUserValue = NightRing.Ritual + 1, worldBounds = new Bounds(place.MultiplyPoint3x4(Vector3.up * High), Vector3.one * 2f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, place);

    public void Gone() => Object.Destroy(mesh);
}
