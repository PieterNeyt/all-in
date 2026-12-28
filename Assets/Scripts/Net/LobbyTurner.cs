using System;
using UnityEngine;
using UnityEngine.EventSystems;

// A choice for your name, between two arrows and behind what it is about. Left and right turn it, and a click on that side.
public class LobbyTurner : PaperLine, IPointerClickHandler
{
    // Between the arrows.
    const float Middle = 40f;

    Action<int> turned;

    public void Fill(string words, Action<int> use, string about)
    {
        turned = use;
        Vector2 size = image.rectTransform.sizeDelta;
        Paper.Write(transform, about, 18, new Vector2(-122f, 0f), new Vector2(90f, size.y), TextAnchor.MiddleLeft, Paper.Ink);
        Paper.Write(transform, words, 21, new Vector2(Middle, 0f), new Vector2(190f, size.y), TextAnchor.MiddleCenter, Paper.Red);
        foreach (float side in new[] { -1f, 1f }) Paper.Write(transform, side < 0f ? "<" : ">", 28, new Vector2(Middle + side * 108f, 0f), new Vector2(30f, size.y), TextAnchor.MiddleCenter, Paper.Ink);
    }

    public override void OnMove(AxisEventData data)
    {
        if (!LobbyButton.Turn(data, turned)) base.OnMove(data);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, data.position, data.pressEventCamera, out Vector2 at);
        turned(at.x < Middle ? -1 : 1);
    }
}

// Something to choose in the lobby. Left and right change who you are, also from here.
public class LobbyButton : BareButton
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
