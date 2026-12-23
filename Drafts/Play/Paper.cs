using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Keyboard and gamepad together, for everything that is not walking.
public static class Press
{
    static Keyboard Keys => Keyboard.current;
    static Gamepad Pad => Gamepad.current;

    public static bool Pause => Keys != null && Keys.escapeKey.wasPressedThisFrame || Pad != null && Pad.startButton.wasPressedThisFrame;
    public static bool Back => Pause || Pad != null && Pad.buttonEast.wasPressedThisFrame;
    public static bool Confirm => Keys != null && (Keys.enterKey.wasPressedThisFrame || Keys.numpadEnterKey.wasPressedThisFrame || Keys.spaceKey.wasPressedThisFrame) || Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.startButton.wasPressedThisFrame);
    public static bool Up => Keys != null && (Keys.upArrowKey.wasPressedThisFrame || Keys.wKey.wasPressedThisFrame) || Pad != null && (Pad.dpad.up.wasPressedThisFrame || Pad.leftStick.up.wasPressedThisFrame);
    public static bool Down => Keys != null && (Keys.downArrowKey.wasPressedThisFrame || Keys.sKey.wasPressedThisFrame) || Pad != null && (Pad.dpad.down.wasPressedThisFrame || Pad.leftStick.down.wasPressedThisFrame);
}

// The writing paper of the castle: settings and pause are both sheets of it. Made while the game runs, so no scene has to be prepared.
public static class Paper
{
    public static readonly Color Sheet = new Color32(236, 226, 203, 255), Edge = new Color32(176, 154, 116, 255), Ink = new Color32(42, 34, 38, 255), Faded = new Color32(122, 106, 96, 255), Red = new Color32(128, 28, 38, 255), Mark = new Color32(128, 28, 38, 40);

    public static Canvas Screen(string name, int order)
    {
        if (EventSystem.current == null)
        {
            var events = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // A click next to the paper must not leave the keyboard without a line.
            events.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
        }
        var canvas = new GameObject(name, typeof(GraphicRaycaster)).GetComponent<Canvas>();
        (canvas.renderMode, canvas.sortingOrder) = (RenderMode.ScreenSpaceOverlay, order);
        var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new Vector2(1280f, 720f), 1f);
        return canvas;
    }

    public static Image Block(string name, Transform parent, Vector2 place, Vector2 size, Color color)
    {
        var image = new GameObject(name).AddComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        (image.rectTransform.anchoredPosition, image.rectTransform.sizeDelta, image.color) = (place, size, color);
        image.raycastTarget = false;
        return image;
    }

    // A sheet with a double edge and its title at the top.
    public static RectTransform Card(Transform parent, Vector2 size, string title)
    {
        Block("Shadow", parent, new Vector2(7f, -9f), size, new Color(0f, 0f, 0f, 0.45f));
        RectTransform card = Block("Card", parent, Vector2.zero, size, Sheet).rectTransform;
        Block("Line", card, Vector2.zero, size - Vector2.one * 18f, Edge);
        Block("Inside", card, Vector2.zero, size - Vector2.one * 21f, Sheet);
        Write(card, title, 34, new Vector2(0f, size.y / 2f - 46f), new Vector2(size.x - 60f, 50f), TextAnchor.MiddleCenter, Red).fontStyle = FontStyle.Bold;
        Block("Rule", card, new Vector2(0f, size.y / 2f - 76f), new Vector2(120f, 2f), Red);
        return card;
    }

    public static Text Write(Transform parent, string words, int size, Vector2 place, Vector2 room, TextAnchor side, Color color)
    {
        var text = new GameObject("Text").AddComponent<Text>();
        text.rectTransform.SetParent(parent, false);
        (text.rectTransform.anchoredPosition, text.rectTransform.sizeDelta) = (place, room);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        (text.text, text.fontSize, text.alignment, text.color, text.raycastTarget) = (words, size, side, color, false);
        return text;
    }

    public static PaperButton Button(Transform parent, string words, Vector2 place, Vector2 size, Action use)
    {
        var button = Line<PaperButton>(parent, place, size);
        Write(button.transform, words, 26, Vector2.zero, size, TextAnchor.MiddleCenter, Ink);
        button.Used = use;
        return button;
    }

    public static T Line<T>(Transform parent, Vector2 place, Vector2 size) where T : PaperLine
    {
        Image mark = Block(typeof(T).Name, parent, place, size, Color.clear);
        mark.raycastTarget = true;
        return mark.gameObject.AddComponent<T>();
    }
}

// A line that is marked when the mouse, the keyboard or the gamepad is on it. There is always only one.
public class PaperLine : Selectable
{
    public override void OnPointerEnter(PointerEventData data)
    {
        base.OnPointerEnter(data);
        Select();
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        if (image != null) image.color = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject ? Paper.Mark : Color.clear;
    }

    public override void OnSelect(BaseEventData data)
    {
        base.OnSelect(data);
        image.color = Paper.Mark;
    }

    public override void OnDeselect(BaseEventData data)
    {
        base.OnDeselect(data);
        image.color = Color.clear;
    }
}

public class PaperButton : PaperLine, IPointerClickHandler, ISubmitHandler
{
    public Action Used;

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Used();
    }

    public void OnSubmit(BaseEventData data) => Used();
}
