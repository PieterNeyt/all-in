using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Who you are or the colour of your name, between two arrows. Left and right turn it, and a click on that side.
public class LobbyTurner : PaperLine, IPointerClickHandler
{
    Action<int> turned;
    // Between the arrows.
    float middle;

    public void Fill(string words, Action<int> use)
    {
        turned = use;
        Vector2 size = image.rectTransform.sizeDelta;
        Paper.Write(transform, words, 30, Vector2.zero, size, TextAnchor.MiddleCenter, Paper.Red).font = Fonts.Title;
        foreach (float side in new[] { -1f, 1f }) Paper.Write(transform, side < 0f ? "<" : ">", 38, new Vector2(side * (size.x / 2f - 28f), 0f), new Vector2(40f, size.y), TextAnchor.MiddleCenter, Paper.Ink);
    }

    // Smaller, with what it is about before it.
    public void Fill(string words, Action<int> use, string about)
    {
        (turned, middle) = (use, 88f);
        Vector2 size = image.rectTransform.sizeDelta;
        Paper.Write(transform, about, 18, new Vector2(-88f, 0f), new Vector2(170f, size.y), TextAnchor.MiddleLeft, Paper.Ink);
        Paper.Write(transform, words, 22, new Vector2(middle, 0f), new Vector2(130f, size.y), TextAnchor.MiddleCenter, Paper.Red);
        foreach (float side in new[] { -1f, 1f }) Paper.Write(transform, side < 0f ? "<" : ">", 28, new Vector2(middle + side * 76f, 0f), new Vector2(30f, size.y), TextAnchor.MiddleCenter, Paper.Ink);
    }

    public override void OnMove(AxisEventData data)
    {
        if (!LobbyButton.Turn(data, turned)) base.OnMove(data);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, data.position, data.pressEventCamera, out Vector2 at);
        turned(at.x < middle ? -1 : 1);
    }
}

// A button of the lobby. Left and right change who you are, also from here.
public class LobbyButton : PaperButton
{
    public Action<int> Turned;

    public override void OnMove(AxisEventData data)
    {
        if (!Turn(data, Turned)) base.OnMove(data);
    }

    public static bool Turn(AxisEventData data, Action<int> turned)
    {
        if (data.moveDir != MoveDirection.Left && data.moveDir != MoveDirection.Right) return false;
        turned(data.moveDir == MoveDirection.Left ? -1 : 1);
        return true;
    }
}
