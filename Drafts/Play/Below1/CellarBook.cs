using UnityEngine;
using UnityEngine.Rendering;

// What is written in the old guest book. The last lines are for you.
public class CellarBook : MonoBehaviour
{
    const float PageWide = 0.225f, Top = 0.158f, Row = 0.034f, Small = 0.0021f, Big = 0.0025f;
    // Seventeen, with Gerald. In the album and the tally on the wall they are the same number.
    static readonly string[] Names = { "Agnes", "Theodore", "Mireille", "Hugo", "Constance", "Walter", "Odette", "Felix", "Rosalind", "Edmund", "Beatrix", "Casper", "Philippa", "Leopold" };
    const int OnLeft = 7;

    static readonly Pen
        Gone = new Pen { Color = new Color(0.3f, 0.22f, 0.13f), Lean = 0.12f, Shake = 0.2f, Wide = 0.5f },
        Dry = new Pen { Color = new Color(0.075f, 0.05f, 0.03f), Lean = 0.06f, Shake = 0.22f },
        Wet = new Pen { Color = new Color(0.006f, 0.005f, 0.012f), Lean = 0.1f, Shake = 0.2f, Wide = 0.85f };

    public Transform LeftPage, RightPage;
    public Material Clay;

    MeshFilter left, right;
    int shown = -1;

    void Start()
    {
        (left, right) = (Page(LeftPage), Page(RightPage));
        var ink = new Ink(17);
        ink.Write(Gone, "Gerald, and a friend. One night. Breakfast included.", new Vector2(-PageWide / 2f, Top), Small, PageWide);
        for (int i = 0; i < OnLeft; i++) Line(ink, Dry, Names[i], i + 2);
        left.sharedMesh = ink.ToMesh(null);
        Write(0);
    }

    MeshFilter Page(Transform at)
    {
        var part = at.gameObject.AddComponent<MeshRenderer>();
        (part.sharedMaterial, part.shadowCastingMode) = (Clay, ShadowCastingMode.Off);
        return at.gameObject.AddComponent<MeshFilter>();
    }

    static void Line(Ink ink, Pen pen, string name, int row) => ink.Write(pen, name, new Vector2(-PageWide / 2f + row * 5 % 3 * 0.006f, Top - row * Row), Big, PageWide);

    // Written as in CellarState.
    public void Write(int written)
    {
        if (written == shown || right == null) return;
        shown = written;
        var ink = new Ink(23);
        int row = 0;
        for (int i = OnLeft; i < Names.Length; i++) Line(ink, Dry, Names[i], row++);
        Line(ink, Wet, "Pip", row++);
        Line(ink, Wet, "Barnaby", row++);
        // Two lines that wait for somebody.
        for (int i = 0; i < 2; i++) ink.Line(Dry, new Vector2(-PageWide / 2f, Top - (row + i) * Row - 0.026f), new Vector2(PageWide / 2f, Top - (row + i) * Row - 0.025f), 0.0007f, 0.0004f);
        if (written > 0) Line(ink, Wet, written == 1 ? "Nobody" : "Desmond", row);
        if (written > 2) Line(ink, Wet, "Otto", row + 1);
        right.sharedMesh = ink.ToMesh(right.sharedMesh);
    }

    void OnDestroy()
    {
        if (left == null) return;
        Destroy(left.sharedMesh);
        Destroy(right.sharedMesh);
    }
}
