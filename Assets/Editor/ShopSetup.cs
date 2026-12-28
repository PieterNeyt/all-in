using System.Linq;
using UnityEngine;

// Editor: what the shop needs besides Gerald and his plank: the pictures for the page, the money on the screen, and the note for the day he is away.
public static class ShopSetup
{
    const float NoteWide = 0.54f, NoteHigh = 0.42f;
    const string Words = "Not today. My bones say no. Come back tomorrow evening.";
    static readonly Vector3 NoteAt = new Vector3(0.01f, 1.66f, -0.06f), ChartAt = new Vector3(-1.182f, 1.815f, 0.4425f);
    const float ChartTurn = 52f;
    static readonly Paint Sheet = Paint.Of("#c2ab7d", 0.05f, 0f, 0.11f).With(Pattern.Paper, "#8c774e", 1.4f), Rope = Paint.Of("#54462f", 0.05f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Goods by Good, as Bags has them.
    public static void Add(Shop shop, GameObject[] goods)
    {
        (shop.Pictures, shop.Clay) = (ShopPictures.Make(goods), Model.Clay());
        shop.gameObject.AddComponent<Purse>();
        MakeNote();
        Transform note = CastleSetup.Put("Gerald note", shop.transform);
        note.SetLocalPositionAndRotation(NoteAt, Quaternion.Euler(0f, 0f, 2.5f));
        var words = new GameObject("Words").AddComponent<Written>();
        words.transform.SetParent(note, false);
        words.transform.SetLocalPositionAndRotation(V(0f, 0f, 0.007f), Quaternion.Euler(0f, 180f, 0f));
        (words.What, words.By, words.Words, words.Size, words.Wide, words.Clay) = (Drawing.Words, Written.Hand.Round, Words, 0.0053f, NoteWide - 0.04f, shop.Clay);
        note.gameObject.SetActive(false);
        shop.Note = note.gameObject;
        Transform drawing = CastleSetup.Put(BodyChartModel.Name, shop.transform);
        drawing.SetLocalPositionAndRotation(ChartAt, Quaternion.Euler(0f, ChartTurn, 0f));
        var chart = drawing.gameObject.AddComponent<BodyChart>();
        chart.Inks = Enumerable.Range(0, GeraldGrowth.All).Select(i => drawing.Find(BodyChartModel.InkName + (Good.Brain + (byte)i)).GetComponent<MeshFilter>()).ToArray();
        (chart.Clay, chart.CountAt) = (shop.Clay, new GameObject("Count").transform);
        chart.CountAt.SetParent(drawing, false);
        chart.CountAt.localPosition = V(0.17f, -0.335f, 0.004f);
    }

    // A sheet that he tore off something, tied to a bar. Origin in the middle of it, read from +z.
    static void MakeNote()
    {
        var model = new Model("Gerald note");
        var s = new Sculpt();
        s.Sheet(Sheet, (r, c) =>
        {
            float x = (c - 0.5f) * NoteWide, y = (r - 0.5f) * NoteHigh, torn = r < 0.01f ? 0.007f * Mathf.Sin(c * 31f) + 0.005f * Mathf.Sin(c * 67f) : 0f;
            return (V(x, y + torn, 0.003f * Mathf.Sin(x * 13f + y * 6f)), Vector3.forward);
        }, 9, 11);
        foreach (float side in new[] { -1f, 1f }) Lean.Cord(s, Rope, 0.0035f, 5, V(side * 0.1f, NoteHigh * 0.44f, 0.006f), V(side * 0.103f, NoteHigh * 0.5f + 0.02f, 0f), V(side * 0.105f, NoteHigh * 0.5f + 0.03f, -0.05f));
        model.Part("Sheet", null, Vector3.zero, s);
        model.Save();
    }
}
