using UnityEngine;
using UnityEngine.EventSystems;

// Light words with a dark edge straight on the picture, without paper behind them.
public static class Bare
{
    // Numbers of NameColour.
    public const int White = 0, Red = 1, Green = 2, Blue = 3, Gold = 4;
    // The same colours for a Sign.
    public static readonly Color Light = new Color32(244, 240, 230, 255), Golden = new Color32(255, 222, 74, 255), Ready = new Color32(108, 222, 98, 255);

    public static NameInk Write(Transform parent, string words, int size, Vector2 place, Vector2 room, TextAnchor side, int colour)
    {
        NameInk made = NameInk.Write(parent, size, place, room, side);
        made.Show(words, new NameLook { Colour = (byte)colour });
        return made;
    }

    // How far the words reach, on one line.
    public static float Wide(NameInk words) => Mathf.Min(words.Words.preferredWidth, words.Words.rectTransform.sizeDelta.x);

    // A click somewhere that has nothing drawn but what is put on it.
    public static T Button<T>(Transform parent, Vector2 place, Vector2 size, System.Action use) where T : BareButton
    {
        T button = Paper.Line<T>(parent, place, size);
        button.Used = use;
        return button;
    }
}

// Whatever stands on it turns gold and a little larger when the mouse, the keyboard or the gamepad is on it.
public class BareButton : PaperButton
{
    const float Grows = 1.08f;

    protected override void DoStateTransition(SelectionState state, bool instant) => Mark(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);

    public override void OnSelect(BaseEventData data)
    {
        base.OnSelect(data);
        Mark(true);
    }

    public override void OnDeselect(BaseEventData data)
    {
        base.OnDeselect(data);
        Mark(false);
    }

    void Mark(bool isOn)
    {
        if (image != null) image.color = Color.clear;
        foreach (NameInk words in GetComponentsInChildren<NameInk>()) words.Paint(isOn ? Bare.Gold : Bare.White);
        foreach (Sign sign in GetComponentsInChildren<Sign>()) sign.color = isOn ? Bare.Golden : Bare.Light;
        transform.localScale = Vector3.one * (isOn ? Grows : 1f);
    }
}
