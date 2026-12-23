using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Over the game, also when the menu is shut: frames per second, triangles, and words above heads.
public class DevShow : MonoBehaviour
{
    const float GraphWide = 240f, GraphHigh = 56f, Slowest = 50f;

    static DevShow me;
    static bool isOn;

    public static bool IsOn { get => isOn; set => (isOn, me.enabled) = (value, value || Tune.HasShown); }
    // Something above a head goes on or off.
    public static void Refresh()
    {
        me.enabled = isOn || Tune.HasShown;
        DevLines.Refresh();
    }

    readonly List<Text> words = new List<Text>();
    Canvas canvas;
    GameObject numbers;
    Text line;
    Bars bars;
    ProfilerRecorder triangles, draws, passes;
    float untilWords;

    void Awake() => (me, isOn, enabled) = (this, false, false);

    void OnEnable()
    {
        if (canvas == null) Draw();
        canvas.enabled = true;
        triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
    }

    void OnDisable()
    {
        if (canvas == null) return;
        canvas.enabled = false;
        triangles.Dispose();
        draws.Dispose();
        passes.Dispose();
    }

    void Draw()
    {
        canvas = DevPaper.Canvas("Numbers", transform, 29000);
        Image back = DevPaper.Box(canvas.transform, 10f, 10f, GraphWide + 16f, GraphHigh + 48f, DevPaper.Back);
        numbers = back.gameObject;
        line = DevPaper.Write(back.transform, 8f, 4f, GraphWide, 34f, "", DevPaper.Ink, TextAnchor.UpperLeft);
        bars = new GameObject("Bars").AddComponent<Bars>();
        DevPaper.Lay(bars.rectTransform, back.transform, 8f, 42f, GraphWide, GraphHigh);
        bars.raycastTarget = false;
        // 60 frames per second.
        DevPaper.Box(back.transform, 8f, 42f + GraphHigh * (1f - 1000f / 60f / Slowest), GraphWide, 1f, DevPaper.Soft);
    }

    void LateUpdate()
    {
        numbers.SetActive(isOn);
        if (isOn) Count();
        Camera view = DevCamera.View != null ? DevCamera.View : Camera.main;
        int used = 0;
        if (view != null)
            foreach (Tune.Mark mark in Tune.Shown.Where(m => m.Words != null))
            {
                Vector3 at = view.WorldToScreenPoint(mark.At.position + Vector3.up * 0.35f);
                if (at.z < 0f) continue;
                if (used == words.Count) words.Add(NewWords());
                Text text = words[used++];
                text.gameObject.SetActive(true);
                text.text = mark.Words();
                text.rectTransform.position = new Vector3(at.x, at.y, 0f);
            }
        for (int i = used; i < words.Count; i++) words[i].gameObject.SetActive(false);
    }

    Text NewWords()
    {
        Text text = DevPaper.Write(canvas.transform, 0f, 0f, 260f, 60f, "", DevPaper.Ink, TextAnchor.LowerCenter);
        text.rectTransform.pivot = new Vector2(0.5f, 0f);
        text.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        return text;
    }

    void Count()
    {
        bars.Add(Time.unscaledDeltaTime * 1000f);
        untilWords -= Time.unscaledDeltaTime;
        if (untilWords > 0f) return;
        untilWords = 0.25f;
        (float middle, float worst) = bars.Measure();
        line.text = $"{1000f / middle:0} fps   {middle:0.0} ms, worst {worst:0.0}\n{triangles.LastValue / 1e6f:0.00} M triangles   {draws.LastValue} draws   {passes.LastValue} passes";
    }

    // One bar for every frame, the newest on the right.
    class Bars : MaskableGraphic
    {
        const int Count = 120;
        readonly float[] times = new float[Count];
        int next, filled;

        public void Add(float time)
        {
            times[next] = time;
            (next, filled) = ((next + 1) % Count, Mathf.Min(filled + 1, Count));
            SetVerticesDirty();
        }

        public (float, float) Measure()
        {
            float all = 0f, worst = 0f;
            foreach (float time in times) (all, worst) = (all + time, Mathf.Max(worst, time));
            return (all / filled, worst);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect room = rectTransform.rect;
            float wide = room.width / Count;
            for (int i = 0; i < Count; i++)
            {
                float time = times[(next + i) % Count], x = room.xMin + i * wide, y = room.yMin + room.height * Mathf.Clamp01(time / Slowest);
                Color32 ink = time < 17.5f ? new Color(0.45f, 0.75f, 0.45f) : time < 34f ? DevPaper.Gold : new Color(0.9f, 0.3f, 0.25f);
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, room.yMin), ink, Vector4.zero);
                mesh.AddVert(new Vector3(x, y), ink, Vector4.zero);
                mesh.AddVert(new Vector3(x + wide - 0.4f, y), ink, Vector4.zero);
                mesh.AddVert(new Vector3(x + wide - 0.4f, room.yMin), ink, Vector4.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}

// The lines of boxes in the world, seen through walls: what is solid, and what a system marks with Tune.Box.
public class DevLines : MonoBehaviour
{
    const float Near = 14f, Every = 0.2f;
    static readonly Color Solid = new Color(0.3f, 1f, 0.45f), Trigger = new Color(0.4f, 0.7f, 1f), Marked = new Color(1f, 0.75f, 0.2f);
    static readonly int[] Edges = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 1, 3, 4, 6, 5, 7, 0, 4, 1, 5, 2, 6, 3, 7 };

    static DevLines me;
    static bool isSolid;
    public static bool IsSolid
    {
        get => isSolid;
        set
        {
            isSolid = value;
            Refresh();
        }
    }

    public static void Refresh() => me.enabled = isSolid || Tune.Shown.Any(m => m.Words == null);

    readonly List<Vector3> corners = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> lines = new List<int>();
    Mesh mesh;
    Material ink;
    float untilNext;

    void Awake() => (me, isSolid, enabled) = (this, false, false);

    void OnEnable() => untilNext = 0f;

    void OnDestroy()
    {
        Destroy(mesh);
        Destroy(ink);
    }

    void LateUpdate()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "Dev lines", indexFormat = IndexFormat.UInt32 };
            ink = new Material(Shader.Find("Hidden/Internal-Colored"));
            ink.SetInt("_ZWrite", 0);
            ink.SetInt("_ZTest", (int)CompareFunction.Always);
        }
        untilNext -= Time.unscaledDeltaTime;
        if (untilNext < 0f) Collect();
        Graphics.RenderMesh(new RenderParams(ink) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 10000f) }, mesh, 0, Matrix4x4.identity);
    }

    void Collect()
    {
        untilNext = Every;
        corners.Clear();
        colors.Clear();
        lines.Clear();
        Camera view = DevCamera.View != null ? DevCamera.View : Camera.main;
        if (view == null) return;
        Vector3 eye = view.transform.position;
        if (isSolid)
            foreach (BoxCollider box in FindObjectsByType<BoxCollider>())
                if (box.enabled && box.bounds.SqrDistance(eye) < Near * Near) Add(box.transform, box.center, box.size, box.isTrigger ? Trigger : Solid);
        foreach (Tune.Mark mark in Tune.Shown.Where(m => m.Words == null)) Add(mark.At, mark.Middle, mark.Size, Marked);
        mesh.Clear();
        mesh.SetVertices(corners);
        mesh.SetColors(colors);
        mesh.SetIndices(lines, MeshTopology.Lines, 0);
    }

    void Add(Transform at, Vector3 middle, Vector3 size, Color color)
    {
        int first = corners.Count;
        for (int i = 0; i < 8; i++)
        {
            corners.Add(at.TransformPoint(middle + Vector3.Scale(size / 2f, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
            colors.Add(color);
        }
        foreach (int edge in Edges) lines.Add(first + edge);
    }
}
