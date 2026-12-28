using System.Linq;
using System.Text;
using UnityEngine;

// Whether his teeth come through his lips: how many points of a tooth lie just before the outside of his skin, and how far. Hungry, with something good, with something bad, and full.
public static class GluttonCheck
{
    public static string Lips(int moments)
    {
        var mouth = Object.FindAnyObjectByType<GluttonMouth>();
        Mesh shape = mouth.Face.sharedMesh, now = new Mesh();
        var kinds = new System.Collections.Generic.List<Vector4>();
        shape.GetUVs(2, kinds);
        int[] corners = shape.GetTriangles(0);
        int[] teeth = corners.Distinct().Where(i => (int)kinds[i].w == (int)Pattern.Enamel).ToArray();
        int[] skin = Enumerable.Range(0, corners.Length / 3).Where(t => (int)kinds[corners[3 * t]].w == (int)Pattern.Skin).ToArray();
        var text = new StringBuilder($"{teeth.Length} points of teeth\n");
        for (int m = 0; m < 4 * moments; m++)
        {
            string act = new[] { "hungry", "good", "bad", "full" }[m / moments];
            float time = GluttonMouth.Round * (m % moments) / moments;
            GluttonMouth.Doing doing = GluttonMouth.Doing.Nothing;
            if (act == "full") doing.Full = time;
            else if (act != "hungry") (doing.Meal, doing.IsBad) = (time / GluttonMouth.Round * GluttonMouth.Eats, act == "bad");
            mouth.Show(time, doing, 0.01f);
            mouth.Face.BakeMesh(now, true);
            Vector3[] p = now.vertices;
            var near = skin.Select(t => (a: p[corners[3 * t]], b: p[corners[3 * t + 1]], c: p[corners[3 * t + 2]])).Where(t => Mathf.Abs(t.a.x) < 0.5f && Vector3.Cross(t.b - t.a, t.c - t.a).z > 0f).ToArray();
            int through = 0;
            float most = 0f;
            Vector3 where = Vector3.zero;
            foreach (int i in teeth)
            {
                Vector3 q = p[i];
                foreach (var (a, b, c) in near)
                {
                    if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < q.y || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > q.y) continue;
                    float u = Side(a, b, q), v = Side(b, c, q), w = Side(c, a, q), all = u + v + w;
                    if (u < 0f || v < 0f || w < 0f || all <= 0f) continue;
                    float deep = q.z - (a.z * v + b.z * w + c.z * u) / all;
                    if (deep < 0.001f || deep > 0.06f) continue;
                    through++;
                    if (deep > most) (most, where) = (deep, q);
                    break;
                }
            }
            text.AppendLine($"{act} {time:0.00}s {through} through, {most * Glutton.Big * 100f:0.0} cm at {where}");
        }
        Object.DestroyImmediate(now);
        return text.ToString();
    }

    static float Side(Vector3 a, Vector3 b, Vector3 q) => (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
}
