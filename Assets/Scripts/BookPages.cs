using System;
using System.Collections.Generic;
using UnityEngine;

// A room as somebody draws it: seen from above, x to the right and y to the north, in metres.
public class BookSketch
{
    public string Name;
    public bool IsOld, IsHere;
    public Vector2 Middle;
    public readonly List<(Vector2 a, Vector2 b)> Walls = new List<(Vector2, Vector2)>();
    // Ways out to where nobody has been yet, and which way they go.
    public readonly List<(Vector2 at, Vector2 way)> Unknown = new List<(Vector2, Vector2)>();
}

// What stands on the paper. Everything is written and drawn as one mesh of ink per page.
public static class BookPages
{
    // Of the paper that is written on, with the middle of the page as origin.
    public const float Wide = 0.205f, High = 0.275f;
    const float Size = 0.0012f, Gap = 0.004f, Head = 0.034f;

    static readonly string[] Titles = { "What we found", "House rules", "What we both saw" };

    public static Pen Of(BookPen pen) => pen switch { BookPen.Nerd => Pen.Neat, BookPen.Driver => Pen.Round, BookPen.Host => Pen.Host, _ => Pen.Nobody };

    // The sheets on the right: which lines stand on which. Both computers come to the same.
    public static List<(BookPage page, List<BookLine> lines)> Sheets(BookState state)
    {
        var sheets = new List<(BookPage, List<BookLine>)>();
        foreach (BookPage page in Enum.GetValues(typeof(BookPage)))
        {
            var lines = new List<BookLine>();
            float left = High - Head;
            sheets.Add((page, lines));
            foreach (BookLine line in state.Lines)
            {
                if (line.Page != page) continue;
                float high = Ink.Lines(line.Words, Wide / Size).Count * Ink.LineHigh * Size + Gap;
                if (high > left)
                {
                    lines = new List<BookLine>();
                    left = High - Head;
                    sheets.Add((page, lines));
                }
                lines.Add(line);
                left -= high;
            }
        }
        return sheets;
    }

    public static Ink Right(BookState state)
    {
        List<(BookPage page, List<BookLine> lines)> sheets = Sheets(state);
        int at = Mathf.Clamp(state.Sheet, 0, sheets.Count - 1);
        (BookPage page, List<BookLine> lines) = sheets[at];
        var ink = new Ink(100 + at);
        float top = High / 2f;
        Title(ink, page == BookPage.Rules ? Pen.Host : Pen.Neat, Titles[(int)page]);
        float y = top - Head;
        if (lines.Count == 0) ink.Write(Pen.Faded, page == BookPage.Found ? "Nothing yet. Look at things." : "Nothing. We never look at the same time.", new Vector2(-Wide / 2f, y), Size, Wide);
        foreach (BookLine line in lines) y -= ink.Write(Of(line.Pen), line.Words, new Vector2(-Wide / 2f, y), Size, Wide) + Gap;
        ink.Write(Pen.Faded, $"{at + 1} / {sheets.Count}", new Vector2(-Wide / 2f, -top + 0.004f), Size * 0.7f, Wide, true);
        return ink;
    }

    static void Title(Ink ink, Pen pen, string words)
    {
        const float size = Size * 1.2f;
        float top = High / 2f, half = Ink.Wide(words) * size / 2f;
        ink.Write(pen, words, new Vector2(-Wide / 2f, top), size, Wide, true);
        ink.Line(pen, new Vector2(-half, top - 0.0185f), new Vector2(half, top - 0.0192f), 0.0007f, 0.0004f);
    }

    public static Ink Left(List<BookSketch> rooms)
    {
        var ink = new Ink(7);
        Title(ink, Pen.Neat, "Where we have been");
        if (rooms.Count == 0) return ink;
        Vector2 low = Vector2.one * float.MaxValue, high = Vector2.one * float.MinValue;
        foreach (BookSketch room in rooms)
        {
            foreach ((Vector2 a, Vector2 b) in room.Walls)
            {
                low = Vector2.Min(low, Vector2.Min(a, b));
                high = Vector2.Max(high, Vector2.Max(a, b));
            }
            foreach ((Vector2 at, Vector2 way) in room.Unknown)
            {
                low = Vector2.Min(low, at + way * 3f);
                high = Vector2.Max(high, at + way * 3f);
            }
        }
        // Not larger than this, otherwise the first room fills the whole page.
        Vector2 paper = new Vector2(Wide, High - Head - 0.008f), middle = (low + high) / 2f, size = high - low;
        float scale = Mathf.Min(0.0055f, Mathf.Min(paper.x / Mathf.Max(size.x, 1f), paper.y / Mathf.Max(size.y, 1f)));
        Vector2 On(Vector2 p) => (p - middle) * scale + new Vector2(0f, -Head / 2f - 0.002f);

        var written = new List<Rect>();
        // Old mistakes first: what is right is drawn over them.
        foreach (bool isOld in new[] { true, false })
            foreach (BookSketch room in rooms)
            {
                if (room.IsOld != isOld) continue;
                Pen pen = isOld ? Pen.Faded : Pen.Neat;
                foreach ((Vector2 a, Vector2 b) in room.Walls)
                {
                    ink.Line(pen, On(a), On(b), isOld ? 0.0006f : 0.0011f, 0.0005f);
                    // Whoever draws a wall goes over it once more.
                    if (!isOld) ink.Line(pen, On(a), On(b), 0.0005f, 0.0009f);
                }
                foreach ((Vector2 at, Vector2 way) in room.Unknown) ink.Write(Pen.Round, "?", On(at + way * 1.6f) + new Vector2(-2.5f, 7f) * Size, Size * 1.1f, 1f);
                string words = isOld ? BookRules.Moved : room.Name;
                float letters = Size * (isOld ? 0.55f : 0.62f), wide = Mathf.Min(0.034f, Ink.Wide(words) * letters + 0.001f), tall = Ink.Lines(words, wide / letters).Count * Ink.LineHigh * letters;
                Vector2 corner = On(room.Middle) + new Vector2(-wide / 2f, tall / 2f);
                // Below what stands there already.
                for (int i = written.FindIndex(IsUnder); i >= 0; i = written.FindIndex(IsUnder)) corner.y = written[i].yMin - 0.001f;
                bool IsUnder(Rect other) => other.Overlaps(new Rect(corner.x, corner.y - tall, wide, tall));
                written.Add(new Rect(corner.x, corner.y - tall, wide, tall));
                float used = ink.Write(isOld ? Pen.Nobody : pen, words, corner, letters, wide, true);
                if (room.IsHere) ink.Line(Pen.Host, corner + new Vector2(wide * 0.2f, -used), corner + new Vector2(wide * 0.8f, -used - 0.0005f), 0.0009f, 0.0004f);
            }
        return ink;
    }
}
