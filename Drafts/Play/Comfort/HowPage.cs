using System;
using UnityEngine;
using UnityEngine.UI;

// How to play: one thing on a page, a drawing, the keys for it and a few words. The drawing, the keys and the words each have a strip of their own.
public class HowPage : Sheet
{
    const float Wide = 700f, High = 600f, PictureAt = 82f, CapsAt = -92f, WordsAt = -158f, FootAt = -258f, CapHigh = 38f, Between = 10f;

    static int at;

    RectTransform card, page;
    Text number;
    bool isPad;

    public static HowPage Open(Action closed) => Open<HowPage>("How to play", closed);

    protected override void Write()
    {
        card = Paper.Card(transform, new Vector2(Wide, High), "HOW TO BE A GUEST");
        Paper.Button(card, "<", new Vector2(-230f, FootAt), new Vector2(110f, 44f), () => Leaf(-1));
        Paper.Button(card, "DONE", new Vector2(0f, FootAt), new Vector2(180f, 44f), Close);
        PaperButton next = Paper.Button(card, ">", new Vector2(230f, FootAt), new Vector2(110f, 44f), () => Leaf(1));
        number = Paper.Write(card, "", 17, new Vector2(0f, -217f), new Vector2(120f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
        next.Select();
        Leaf(0);
    }

    void Update()
    {
        if (Press.Leaf != 0) Leaf(Press.Leaf);
        // The keys of what is in the hands now.
        else if (isPad != Keys.IsPad) Leaf(0);
    }

    void Leaf(int way)
    {
        at = (at + way + HowPages.All.Length) % HowPages.All.Length;
        isPad = Keys.IsPad;
        if (page != null) Destroy(page.gameObject);
        page = Paper.Block("Page", card, Vector2.zero, new Vector2(Wide, High), Color.clear).rectTransform;
        HowPages.Page now = HowPages.All[at];
        Sketch.Add(page, new Vector2(0f, PictureAt), HowPages.Draw(at));
        WriteCaps(now.Caps());
        Paper.Write(page, now.Words, 25, new Vector2(0f, WordsAt), new Vector2(Wide - 80f, 72f), TextAnchor.MiddleCenter, Paper.Ink);
        number.text = $"{at + 1} / {HowPages.All.Length}";
    }

    // In a row, together in the middle.
    void WriteCaps(string[] caps)
    {
        var row = new GameObject("Keys").AddComponent<RectTransform>();
        row.SetParent(page, false);
        float wide = 0f;
        foreach (string cap in caps) wide += Cap(row, cap, new Vector2(wide, 0f), CapHigh) + Between;
        row.anchoredPosition = new Vector2(-(wide - Between) / 2f, CapsAt);
    }
}
