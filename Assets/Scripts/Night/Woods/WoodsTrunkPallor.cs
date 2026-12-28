using System;
using UnityEngine;

// The colour goes out of him when his heart is gone: his skin turns grey, the hole black, and what was in it runs down over his belly.
[Serializable]
public class WoodsTrunkPallor
{
    const int Steps = 14;
    static readonly Color Empty = new Color(0.006f, 0.0008f, 0.0008f), Blood = new Color(0.05f, 0.002f, 0.002f);

    public SkinnedMeshRenderer Skin;
    // Where the hole is, and how far out from the wood behind him his skin begins. Far away for a part without them.
    public Vector3 Hole;
    public float Wood;

    Mesh mesh;
    Color[] alive, dead, now;
    int shown;

    public void Show(float much)
    {
        int step = Mathf.RoundToInt(much * Steps);
        if (step == shown) return;
        if (mesh == null) Begin();
        shown = step;
        for (int i = 0; i < now.Length; i++) now[i] = Color.Lerp(alive[i], dead[i], step / (float)Steps);
        mesh.SetColors(now);
    }

    void Begin()
    {
        mesh = UnityEngine.Object.Instantiate(Skin.sharedMesh);
        Skin.sharedMesh = mesh;
        alive = mesh.colors;
        now = new Color[alive.Length];
        Vector3[] points = mesh.vertices;
        dead = Array.ConvertAll(points, p => Color.black);
        for (int i = 0; i < dead.Length; i++) dead[i] = Dead(points[i], alive[i], Hole, Wood);
    }

    public static Color Dead(Vector3 p, Color skin, Vector3 hole, float wood)
    {
        float light = 0.3f * skin.r + 0.55f * skin.g + 0.15f * skin.b;
        Color now = Color.Lerp(skin, new Color(0.72f * light, 0.8f * light, 0.86f * light), 0.85f * Mathf.InverseLerp(wood, wood + 0.05f, p.z));
        float x = p.x - hole.x, y = p.y - hole.y, far = new Vector2(x / 0.12f, y / 0.19f).magnitude;
        float runs = Mathf.InverseLerp(0.4f, 0.55f, Mathf.PerlinNoise(x * 24f + 40f, y * 1.3f + 40f)) * Mathf.InverseLerp(0.2f, 0.1f, Mathf.Abs(x)) * Mathf.InverseLerp(0f, -0.1f, y) * Mathf.InverseLerp(-1.5f, -0.7f, y);
        return Color.Lerp(Color.Lerp(now, Blood, 0.9f * runs), Empty, Mathf.InverseLerp(1.25f, 0.8f, far));
    }
}
