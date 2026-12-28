using System.Linq;
using UnityEditor;
using UnityEngine;
using static LootModels;

// What is left of the window of Gerald when he has come out: a torn hole into the dark in the round wall of the bay, with broken stones around it, and the stones that fly. Seen from the window, +z into the room.
public static class WindowHole
{
    public const string Name = "Window hole";
    const int Around = 26, Flying = 12;
    // The bay: how far its middle is, and just before its wall.
    const float Middle = 1.366f, Bay = 1.335f;
    static readonly Paint Dark = Paint.Of("#020203", 0.02f), Stone = Paint.Of("#5d5862", 0.25f).With(Pattern.Stone, "#3a3540", 0.6f);

    static float Own(int i, float seed) => FilmTrack.Own(i, seed);
    static Vector3 On(float x, float y, float before = 0f) => V(x, y, Middle - Mathf.Sqrt(Bay * Bay - x * x) + before);

    // As high as he is when he stoops, from the seat up.
    static Vector2 Edge(int i)
    {
        float a = i % Around / (float)Around * 2f * Mathf.PI, torn = 0.88f + 0.2f * Own(i % Around, 1f);
        return new Vector2(Mathf.Cos(a) * 0.74f * torn, Mathf.Max(0.46f, 1.7f + Mathf.Sin(a) * 1.26f * torn));
    }

    public static GameObject Build()
    {
        var model = new Model(Name);
        model.Part("Hole", null, Vector3.zero, Hole());
        for (int i = 0; i < Flying; i++)
        {
            Vector2 at = Edge(i * 2);
            model.Part($"Stone {i}", null, On(at.x * 0.9f, Mathf.Max(0.8f, at.y), 0.12f), Loose(i));
        }
        return model.Save();
    }

    static Sculpt Hole()
    {
        var hole = new Sculpt();
        hole.Sheet(Dark, (r, c) =>
        {
            Vector2 at = Vector2.Lerp(new Vector2(0f, 1.6f), Edge(Mathf.RoundToInt(c * Around)), r);
            return (On(at.x, at.y), Vector3.forward);
        }, 4, Around + 1);
        for (int i = 0; i < Around; i++)
        {
            Vector2 at = Edge(i);
            if (at.y < 0.6f) continue;
            float size = 0.05f + 0.07f * Own(i, 2f);
            Block(hole, Stone.Times(0.7f + 0.5f * Own(i, 3f)), On(at.x, at.y, 0.01f), V(size, size * (0.6f + 0.6f * Own(i, 4f)), 0.05f), Quaternion.Euler(30f * Own(i, 5f) - 15f, 40f * Own(i, 6f) - 20f, 360f * Own(i, 7f)));
        }
        return hole;
    }

    static Sculpt Loose(int i)
    {
        float size = 0.07f + 0.09f * Own(i, 8f);
        var stone = new Sculpt();
        Block(stone, Stone.Times(0.7f + 0.5f * Own(i, 9f)), Vector3.zero, V(size, size * 0.6f, size * 0.7f), Quaternion.Euler(0f, 0f, 12f));
        return stone;
    }

    public static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Name}.prefab");
}
