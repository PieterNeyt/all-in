using System.Collections.Generic;
using UnityEngine;

// The two open pages of the witch book. They are empty until the kettle burns; then somebody writes on them what has to go in.
// Every step has a number, a drawing and a name, so nobody needs its colour. Lies in the plane of the book: x to the right for the reader, y away from him, and he is at -z.
public class WitchPage : MonoBehaviour, IUsable
{
    // Metres: from the fold to the edge of a page and from its middle to the far side.
    public const float Wide = 0.38f, Deep = 0.27f, Fold = 0.006f;
    const float Lift = 0.0026f, RowHigh = 0.15f, FirstRow = 0.13f, Left = -0.362f, Right = 0.022f, Drawn = 0.0032f, Letters = 0.0037f;
    // Seconds that one line takes to write.
    const float Writes = 0.45f;
    const int OnLeft = 3, Lines = KettleRules.Steps + 1;

    static readonly Pen Ink = new Pen { Color = new Color(0.03f, 0.012f, 0.008f), Lean = 0.12f, Shake = 0.16f, Wide = 0.85f }, Blood = new Pen { Color = new Color(0.3f, 0.012f, 0.008f), Lean = 0.12f, Shake = 0.16f, Wide = 1f };

    Room room;
    Mesh mesh;
    bool isKnown, wasLit;
    float written;
    (int lines, int step, int throws) shown = (-1, 0, 0);

    // How high a page lies above its cover, from the fold (0) to the edge (1).
    public static float Bulge(float u) => 0.022f + 0.05f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.1f + 0.84f * Mathf.Clamp01(u))), 0.7f);

    public string Prompt
    {
        get
        {
            RitualState now = Ritual.Now.State;
            if (now.HasBrew) return Prompts.No("The brew is done");
            if (!now.IsLit) return Prompts.No("The pages are empty until the kettle burns");
            var left = new List<string>();
            for (int i = now.Step; i < now.Recipe.Length; i++) left.Add($"{i + 1} {KettleRules.NameOf(now.Recipe[i]).ToLowerInvariant()}");
            return Prompts.No(string.Join(",  ", left));
        }
    }

    public void Use(Player player) { }

    void Awake() => (room, mesh, GetComponent<MeshFilter>().sharedMesh) = (GetComponentInParent<Room>(), mesh = new Mesh { name = "Recipe" }, mesh);

    void OnDestroy() => Destroy(mesh);

    void Update()
    {
        RitualState now = Ritual.Now.State;
        // Whoever comes in later finds it written.
        if (!isKnown || now.IsLit != wasLit) written = isKnown && now.IsLit ? 0f : Writes * Lines;
        (isKnown, wasLit) = (true, now.IsLit);
        if (!room.IsShown) return;
        written += Time.deltaTime;
        var wanted = (now.IsLit ? Mathf.Min(Lines, Mathf.FloorToInt(written / Writes) + 1) : 0, now.Step, now.Throws);
        if (wanted == shown) return;
        if (wanted.Item1 > shown.lines && shown.lines >= 0 && now.IsLit) Mixer.Here.Play("Pen scratches", transform.position, 0.5f);
        shown = wanted;
        Write(now.Recipe, now.Step, shown.lines);
    }

    void Write(int[] recipe, int step, int lines)
    {
        var ink = new Ink(71);
        for (int i = 0; i < Mathf.Min(lines, recipe.Length); i++) Line(ink, i, recipe[i], step);
        if (lines == Lines) ink.Write(Ink, "In this order. If it spits, do the last one again.", new Vector2(Right + 0.03f, -0.115f), 0.0034f, 0.3f);
        for (int i = 0; i < ink.Points.Count; i++)
        {
            Vector3 at = ink.Points[i];
            ink.Points[i] = new Vector3(at.x, at.y, -Bulge((Mathf.Abs(at.x) - Fold) / Wide) - Lift);
        }
        ink.ToMesh(mesh);
    }

    static void Line(Ink ink, int i, int what, int step)
    {
        bool isLeft = i < OnLeft;
        float x = isLeft ? Left : Right, y = FirstRow - RowHigh * (isLeft ? i : i - OnLeft);
        Pen pen = i == step ? Blood : Ink;
        ink.Write(pen, (i + 1).ToString(), new Vector2(x, y + 0.035f), 0.0056f, 0.05f);
        var middle = new Vector2(x + 0.094f, y);
        if (what == KettleRules.Stir) Stirs(ink, pen, middle);
        else LootInk.Add(ink, (Good)what, middle, Drawn);
        string name = KettleRules.NameOf(what);
        int rows = global::Ink.Lines(name, 0.2f / Letters).Count;
        ink.Write(pen, name, new Vector2(x + 0.155f, y + rows * global::Ink.LineHigh * Letters / 2f), Letters, 0.2f);
        // What is in is crossed out.
        if (i < step) for (int k = 0; k < 2; k++) ink.Line(Blood, new Vector2(x + 0.03f, y - 0.012f + 0.016f * k), new Vector2(x + 0.33f, y + 0.006f + 0.012f * k), 0.0045f, 0.003f);
    }

    // The kettle from above, and the way that the ladle goes.
    static void Stirs(Ink ink, Pen pen, Vector2 middle)
    {
        Vector2 On(float turn, float far) => middle + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
        Vector2[] Bow(float from, float to, float far, float end)
        {
            var points = new Vector2[15];
            for (int i = 0; i < points.Length; i++) points[i] = On(Mathf.Lerp(from, to, i / 14f), Mathf.Lerp(far, end, i / 14f));
            return points;
        }
        const float line = 0.0045f, shake = 0.0006f;
        ink.Curve(Ink, Bow(0f, 6.4f, 0.05f, 0.05f), line, shake);
        ink.Curve(pen, Bow(0.4f, 8.2f, 0.008f, 0.034f), line, shake);
        Vector2 end = On(8.2f, 0.034f);
        ink.Curve(pen, new[] { end + new Vector2(0.004f, 0.017f), end, end + new Vector2(0.018f, 0f) }, line, shake);
    }
}
