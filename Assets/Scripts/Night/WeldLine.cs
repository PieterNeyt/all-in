using UnityEngine;

// The line the burner leaves in the metal: molten where it is now, and darker the longer ago it was there. It hangs on the left half and falls along with it.
public class WeldLine
{
    const int Rows = 30;
    const float Half = 0.0045f, Out = 0.0025f, Cools = 1.1f, Glows = 4f;
    static readonly Color Cold = new Color(0.012f, 0.01f, 0.01f), Red = new Color(0.9f, 0.09f, 0.01f), White = new Color(1f, 0.72f, 0.38f);

    readonly Mesh mesh = new Mesh { name = "Weld line" };
    readonly Transform own;
    readonly float[] heat = new float[Rows];
    readonly Vector3[] points = new Vector3[Rows * 3];
    readonly Color[] colors = new Color[Rows * 3];
    readonly Vector4[] surfaces = new Vector4[Rows * 3];
    readonly float top, low, front;
    RoomLock hung;
    int burnt;
    float hottest;

    public WeldLine(Material clay, float top, float low, float front)
    {
        (this.top, this.low, this.front) = (top, low, front);
        var normals = new Vector3[points.Length];
        var triangles = new int[(Rows - 1) * 12];
        for (int i = 0; i < Rows; i++)
            for (int k = 0; k < 3; k++)
            {
                normals[i * 3 + k] = new Vector3(k - 1, 0f, 1f).normalized;
                if (i == Rows - 1 || k == 2) continue;
                int a = i * 3 + k, at = (i * 2 + k) * 6;
                (triangles[at], triangles[at + 1], triangles[at + 2], triangles[at + 3], triangles[at + 4], triangles[at + 5]) = (a, a + 3, a + 1, a + 1, a + 3, a + 4);
            }
        mesh.MarkDynamic();
        (mesh.vertices, mesh.normals, mesh.triangles) = (points, normals, triangles);
        mesh.SetUVs(2, new Vector4[points.Length]);
        mesh.bounds = new Bounds(new Vector3(0f, (top + low) / 2f, front), new Vector3(0.1f, 0.6f, 0.1f));
        own = new GameObject("Weld line").transform;
        own.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var look = own.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (clay, UnityEngine.Rendering.ShadowCastingMode.Off);
        own.gameObject.SetActive(false);
    }

    public void Forget() => Object.Destroy(mesh);

    // Cut goes from 0 to 1; below 0 nothing is burnt yet.
    public void Show(RoomLock at, float cut, float delta)
    {
        if (at != hung)
        {
            (hung, burnt) = (at, 0);
            own.SetParent(at.transform, false);
            own.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            own.SetParent(at.Fall.Half(0), true);
            House.Mark(own, at.Room);
            own.gameObject.SetActive(true);
        }
        int now = cut < 0f ? -1 : Mathf.RoundToInt(cut * (Rows - 1));
        for (int i = 0; i <= now; i++)
        {
            if (i >= burnt) heat[i] = 1f;
            float wide = Half * (0.7f + 0.6f * Mathf.PerlinNoise(i * 0.7f, 2f)), y = Mathf.Lerp(top, low, i / (Rows - 1f)), x = 0.004f * (Mathf.PerlinNoise(i * 0.35f, 5f) - 0.5f);
            for (int k = 0; k < 3; k++) points[i * 3 + k] = new Vector3(x + (1 - k) * -wide, y, front + (k == 1 ? Out : 0f));
        }
        burnt = Mathf.Max(burnt, now + 1);
        if (now >= 0 && cut < 1f) heat[now] = hottest = 1f;
        // What is still to come lies in the last point and is not seen.
        for (int i = burnt; i < Rows; i++) for (int k = 0; k < 3; k++) points[i * 3 + k] = burnt == 0 ? new Vector3(0f, top, 0f) : points[burnt * 3 - 2];
        mesh.vertices = points;
        Cool(delta);
    }

    public void Cool(float delta)
    {
        if (hottest < 0.002f) return;
        float colder = Mathf.Exp(-delta / Cools);
        hottest *= colder;
        for (int i = 0; i < Rows; i++)
        {
            heat[i] *= colder;
            Color color = Color.Lerp(Color.Lerp(Cold, Red, heat[i] * 3f), White, heat[i] * 1.6f - 0.6f);
            var surface = new Vector4(0.3f, 0.3f, Glows * heat[i], 1f);
            for (int k = 0; k < 3; k++) (colors[i * 3 + k], surfaces[i * 3 + k]) = (color, surface);
        }
        mesh.colors = colors;
        mesh.SetUVs(0, surfaces);
    }
}
