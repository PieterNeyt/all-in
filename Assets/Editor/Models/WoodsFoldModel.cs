using System.Linq;
using UnityEditor;
using UnityEngine;

// What burns where the woods fold: a flake of glowing paper, and the ragged edge of a crease from one side of the woods to the other.
public static class WoodsFoldModel
{
    public const string Name = "Woods fire", Ember = "Ember", Seam = "Seam";

    static readonly Paint Hot = Paint.Of("#ff7a24", 0.1f, 0f, 7f), Edge = Paint.Of("#ff4a12", 0.1f, 0f, 4f);

    public static GameObject[] All() => new[] { Build() };

    static GameObject Build()
    {
        var root = new GameObject(Name);
        DollMesh.Show(Ember, root.transform, Flake());
        DollMesh.Show(Seam, root.transform, Burning());
        return DollMesh.Save(root);
    }

    static Mesh Flake()
    {
        var s = new Sculpt();
        s.Sheet(Hot, (r, c) => (new Vector3(c - 0.5f, 0.25f * Mathf.Sin(r * 3f + c * 2f), (r - 0.5f) * (0.5f + 0.5f * c)), Vector3.up), 2, 3);
        s.Sheet(Hot, (r, c) => (new Vector3(0.5f - c, 0.25f * Mathf.Sin(r * 3f + (1f - c) * 2f), (r - 0.5f) * (1f - 0.5f * c)), Vector3.down), 2, 3);
        return s.ToMesh(Ember);
    }

    // Tongues of all heights, seen from both sides.
    static Mesh Burning()
    {
        const int tongues = 420;
        var s = new Sculpt();
        foreach (float side in new[] { 1f, -1f })
            s.Sheet(Edge, (r, c) =>
            {
                float x = side * (c - 0.5f) * 2f * WoodsMap.Half, high = 0.03f + 0.42f * Mathf.Pow(Flesh.Noise(new Vector3(x * 3.1f, 2f, 5f), 1f), 2.5f) + 0.12f * Flesh.Noise(new Vector3(x * 14f, 7f, 1f), 1f);
                return (new Vector3(x + 0.05f * r * Mathf.Sin(x * 5f), r * high, 0.05f * Mathf.Sin(x * 2.3f) + 0.06f * r * Mathf.Sin(x * 9f)), Vector3.forward * side);
            }, 2, tongues);
        return s.ToMesh(Seam);
    }
}
