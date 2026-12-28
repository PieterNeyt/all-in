using System;
using UnityEngine;

// What the hands do, for whoever aims at something. Down and Up are one slow pull or push of the mouse.
public enum HandMove : byte { None, Down, Up, UpDown, Sides, Round, Walk, Watch, Listen, Hold }

public interface IShowsMove
{
    HandMove MoveOf(int handle);
}

// One small picture left of the prompt, never over what the hands are at, that does the movement: a mouse, a boot, an eye or an ear. So nobody has to read how a task goes.
public class MoveSign
{
    const float Size = 66f, Beside = 8f, Lasts = 1.5f, Line = 2f;
    const int Frames = 3;

    static readonly Pen Dark = new Pen { Color = Paper.Ink }, Red = new Pen { Color = Paper.Red };

    readonly RectTransform card;
    Sketch arrow, thing;
    HandMove shown;
    float since;

    public MoveSign(Transform page)
    {
        card = Paper.Block("Movement", page, Vector2.zero, Vector2.one * Size, Paper.Edge).rectTransform;
        card.pivot = new Vector2(1f, 0f);
        Paper.Block("Inside", card, Vector2.zero, Vector2.one * (Size - 4f), Paper.Sheet);
        card.gameObject.SetActive(false);
    }

    public void Show(HandMove move, Vector2 leftBelow)
    {
        if (move != shown) Draw(move);
        if (move == HandMove.None) return;
        card.anchoredPosition = leftBelow + Vector2.left * Beside;
        since += Time.unscaledDeltaTime / Lasts;
        thing.rectTransform.anchoredPosition = At(move, since % 1f);
    }

    void Draw(HandMove move)
    {
        (shown, since) = (move, 0f);
        card.gameObject.SetActive(move != HandMove.None);
        if (arrow != null)
        {
            UnityEngine.Object.Destroy(arrow.gameObject);
            UnityEngine.Object.Destroy(thing.gameObject);
        }
        if (move == HandMove.None) return;
        arrow = Sketch.Add(card, Vector2.zero, Make(ink => Way(ink, move)));
        thing = Sketch.Add(card, Vector2.zero, Make(move switch { HandMove.Walk => Boot, HandMove.Watch => Eye, HandMove.Listen => Ear, _ => Mouse }));
    }

    // Slow all the way, and at once back to the beginning: except where the way back counts too.
    static Vector2 At(HandMove move, float part)
    {
        float once = Mathf.SmoothStep(-1f, 1f, Mathf.Min(1f, part * 1.25f)), back = Mathf.Sin(part * Mathf.PI * 2f), turn = part * Mathf.PI * 2f;
        return move switch
        {
            HandMove.Down => V(-7f, -11f * once),
            HandMove.Up => V(-7f, 11f * once),
            HandMove.UpDown => V(-7f, 11f * back),
            HandMove.Sides => V(11f * back, 6f),
            HandMove.Round => V(Mathf.Sin(turn), Mathf.Cos(turn)) * 12f,
            HandMove.Walk => V(11f * once, 5f + 3f * Mathf.Abs(Mathf.Sin(turn))),
            HandMove.Hold => V(0f, 0f),
            _ => V(2f * back, 0f),
        };
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static Ink[] Make(Action<Ink> draw)
    {
        var frames = new Ink[Frames];
        for (int f = 0; f < Frames; f++) draw(frames[f] = new Ink(70 + f));
        return frames;
    }

    static void Path(Ink ink, Pen pen, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++) ink.Curve(pen, new[] { points[i - 1], points[i] }, Line, 0.3f);
    }

    static void Round(Ink ink, Pen pen, Vector2 middle, float x, float y, float from = 0f, float to = 360f)
    {
        var points = new Vector2[Mathf.CeilToInt((to - from) / 30f) + 1];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.Lerp(from, to, i / (points.Length - 1f)) * Mathf.Deg2Rad;
            points[i] = middle + V(Mathf.Cos(a) * x, Mathf.Sin(a) * y);
        }
        ink.Curve(pen, points, Line, 0.25f);
    }

    static void Head(Ink ink, Vector2 tip, Vector2 way)
    {
        Vector2 aside = new Vector2(-way.y, way.x) * 5f;
        Path(ink, Red, tip - way * 6f + aside, tip, tip - way * 6f - aside);
    }

    static void Way(Ink ink, HandMove move)
    {
        if (move is HandMove.Down or HandMove.Up or HandMove.UpDown)
        {
            Path(ink, Red, V(19f, 22f), V(19f, -22f));
            if (move != HandMove.Up) Head(ink, V(19f, -22f), Vector2.down);
            if (move != HandMove.Down) Head(ink, V(19f, 22f), Vector2.up);
        }
        else if (move is HandMove.Sides or HandMove.Walk)
        {
            Path(ink, Red, V(-22f, -21f), V(22f, -21f));
            Head(ink, V(22f, -21f), Vector2.right);
            if (move == HandMove.Sides) Head(ink, V(-22f, -21f), Vector2.left);
        }
        else if (move == HandMove.Round)
        {
            Round(ink, Red, Vector2.zero, 27f, 27f, 80f, 370f);
            Head(ink, V(27f * Mathf.Cos(80f * Mathf.Deg2Rad), 27f * Mathf.Sin(80f * Mathf.Deg2Rad)), Vector2.right);
        }
    }

    static void Mouse(Ink ink)
    {
        Round(ink, Dark, Vector2.zero, 8f, 12f);
        Path(ink, Dark, V(-8f, 3f), V(8f, 3f));
        Path(ink, Dark, V(0f, 3f), V(0f, 12f));
    }

    static void Boot(Ink ink)
    {
        Path(ink, Dark, V(-8f, 14f), V(-8f, -10f), V(12f, -10f), V(12f, -4f), V(2f, 0f), V(2f, 14f), V(-8f, 14f));
        Path(ink, Dark, V(-8f, -6f), V(12f, -6f));
    }

    static void Eye(Ink ink)
    {
        ink.Curve(Dark, new[] { V(-22f, 0f), V(-10f, 11f), V(10f, 11f), V(22f, 0f), V(10f, -11f), V(-10f, -11f), V(-22f, 0f) }, Line, 0.3f);
        Round(ink, Red, Vector2.zero, 6f, 6f);
    }

    static void Ear(Ink ink)
    {
        ink.Curve(Dark, new[] { V(-8f, 2f), V(-7f, 14f), V(4f, 18f), V(12f, 10f), V(10f, -2f), V(3f, -10f), V(-2f, -18f), V(-9f, -14f) }, Line, 0.3f);
        ink.Curve(Dark, new[] { V(-2f, 4f), V(1f, 10f), V(6f, 8f), V(5f, 0f), V(-1f, -5f) }, Line, 0.3f);
        for (int i = 0; i < 2; i++) Round(ink, Red, V(-10f, 0f), 6f + 6f * i, 7f + 7f * i, 150f, 210f);
    }
}
