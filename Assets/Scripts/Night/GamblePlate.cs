using UnityEngine;
using UnityEngine.Rendering;

// Words on a slate or a plate of the gambling table that change while it is played. Read from -z, around its own middle.
public class GamblePlate : MonoBehaviour
{
    public Material Clay;
    // Metres in one unit of a letter: for the first line, and for those below it.
    public float Size, Below, Wide;
    public bool IsPale;

    static readonly Pen chalk = new Pen { Color = new Color(0.42f, 0.4f, 0.34f), Lean = 0.08f, Shake = 0.16f, Wide = 0.6f }, dark = new Pen { Color = new Color(0.02f, 0.008f, 0.006f), Lean = 0.05f, Shake = 0.12f, Wide = 0.75f };

    Mesh mesh;
    string words = "";

    void Awake()
    {
        mesh = new Mesh { name = name };
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var look = gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clay, ShadowCastingMode.Off);
    }

    void OnDestroy() => Destroy(mesh);

    public void Write(string now)
    {
        if (now == words) return;
        words = now;
        string[] lines = now.Split('\n');
        float top = Ink.LineHigh * (Size + Below * (lines.Length - 1)) / 2f;
        var ink = new Ink(now.Length + 1);
        for (int i = 0; i < lines.Length; i++) top -= ink.Write(IsPale ? chalk : dark, lines[i], new Vector2(-Wide / 2f, top), i == 0 ? Size : Below, Wide, true);
        ink.ToMesh(mesh);
    }
}
