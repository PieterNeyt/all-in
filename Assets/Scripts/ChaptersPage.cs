using System;
using UnityEngine;

// A new night, from the beginning or from anywhere you have been.
public class ChaptersPage : Sheet
{
    const float RowHigh = 48f;

    static Action<int> chosen;

    public static ChaptersPage Open(Action<int> use, Action closed)
    {
        chosen = use;
        return Open<ChaptersPage>("Chapters", closed);
    }

    protected override void Write()
    {
        int count = Mathf.Min(Chapters.Reached + 1, Chapters.All.Length);
        float high = (count + 1) * RowHigh + 130f, top = high / 2f - 110f;
        RectTransform card = Paper.Card(transform, new Vector2(600f, high), "WHERE DOES IT BEGIN?");
        for (int i = 0; i < count; i++)
        {
            int part = i;
            PaperButton line = Paper.Button(card, Chapters.All[i].name, new Vector2(0f, top - i * RowHigh), new Vector2(380f, RowHigh - 4f), () =>
            {
                Close();
                chosen(part);
            });
            if (i == 0) line.Select();
        }
        Paper.Button(card, "BACK", new Vector2(0f, -high / 2f + 40f), new Vector2(200f, 44f), Close);
    }
}
