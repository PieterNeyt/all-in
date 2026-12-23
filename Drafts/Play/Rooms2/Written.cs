using UnityEngine;
using UnityEngine.Rendering;

public enum Drawing { Words, Map, Soles }

// Something written or drawn by hand on a thing. Made when the game starts, so that it needs no files. Read from -z.
public class Written : MonoBehaviour
{
    public enum Hand { Neat, Round, Host, Nobody, Faded }

    public Drawing What;
    public Hand By;
    public string Words;
    public float Size, Wide;
    public Material Clay;

    Mesh mesh;

    void Awake()
    {
        var ink = new Ink(Words.Length + 1);
        if (What == Drawing.Map) Map(ink);
        else if (What == Drawing.Soles) Soles(ink);
        else ink.Write(PenOf(By), Words, new Vector2(-Wide / 2f, Ink.LineHigh * Size * Ink.Lines(Words, Wide / Size).Count / 2f), Size, Wide, true);
        mesh = new Mesh { name = name };
        ink.ToMesh(mesh);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var look = gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clay, ShadowCastingMode.Off);
    }

    void OnDestroy() => Destroy(mesh);

    static Pen PenOf(Hand hand) => hand == Hand.Neat ? Pen.Neat : hand == Hand.Round ? Pen.Round : hand == Hand.Host ? Pen.Host : hand == Hand.Nobody ? Pen.Nobody : Pen.Faded;

    // The corridors below the castle. Whoever turned left did not come back to draw the rest.
    static void Map(Ink ink)
    {
        const float wide = 0.006f, shake = 0.003f;
        var way = new[] { new Vector2(0f, -0.27f), new Vector2(0f, -0.14f), new Vector2(0.12f, -0.1f), new Vector2(0.12f, 0.03f), new Vector2(0.26f, 0.07f), new Vector2(0.26f, 0.2f) };
        for (int i = 1; i < way.Length; i++) ink.Line(Pen.Round, way[i - 1], way[i], wide, shake);
        for (int i = 1; i < way.Length; i += 2)
        {
            Vector2 end = way[i] + new Vector2(-0.2f, 0.05f), cross = Vector2.one * 0.035f, other = new Vector2(0.035f, -0.035f);
            ink.Line(Pen.Round, way[i], end, wide, shake);
            ink.Line(Pen.Host, end - cross, end + cross, wide * 1.4f, shake);
            ink.Line(Pen.Host, end - other, end + other, wide * 1.4f, shake);
        }
        ink.Write(Pen.Nobody, "Never. G.", new Vector2(-0.4f, 0.27f), 0.007f, 0.5f);
        ink.Write(Pen.Round, "LEFT?", new Vector2(-0.4f, -0.12f), 0.005f, 0.3f);
    }

    // Two feet around the size that belongs to them.
    void Soles(Ink ink)
    {
        const int points = 14;
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < points; i++) ink.Line(Pen.Faded, Sole(side, i / (float)points), Sole(side, (i + 1f) / points), 0.006f, 0.002f);
        ink.Write(Pen.Faded, Words, new Vector2(-0.1f, -0.17f), 0.006f, 0.2f, true);
    }

    static Vector2 Sole(float side, float t)
    {
        float turn = t * 2f * Mathf.PI, along = Mathf.Cos(turn);
        return new Vector2(side * 0.065f + Mathf.Sin(turn) * (0.04f + 0.008f * along), along * 0.14f);
    }
}
