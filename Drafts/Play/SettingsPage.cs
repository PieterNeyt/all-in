using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The house rules, for once written by the guest. The same sheet in the menu and in the pause.
public class SettingsPage : MonoBehaviour
{
    const float Wide = 660f, RowHigh = 46f;

    Action closed;

    public static SettingsPage Open(Action closed)
    {
        Canvas canvas = Paper.Screen("Settings", 20);
        var page = canvas.gameObject.AddComponent<SettingsPage>();
        page.closed = closed;
        float high = Settings.All.Length * RowHigh + 180f, top = high / 2f - 112f;
        RectTransform card = Paper.Card(canvas.transform, new Vector2(Wide, high), "HOUSE RULES");
        for (int i = 0; i < Settings.All.Length; i++)
        {
            SettingRow row = Paper.Line<SettingRow>(card, new Vector2(0f, top - i * RowHigh), new Vector2(Wide - 50f, RowHigh - 4f));
            row.Fill(Settings.All[i]);
            if (i == 0) row.Select();
        }
        Paper.Button(card, "DONE", new Vector2(0f, -high / 2f + 42f), new Vector2(200f, 44f), page.Close);
        return page;
    }

    public void Close()
    {
        PlayerPrefs.Save();
        Destroy(gameObject);
        closed();
    }
}

// Left and right change it, a click or a drag as well.
public class SettingRow : PaperLine, IDragHandler, ISubmitHandler
{
    const float BarWide = 190f;

    Setting setting;
    Text words;
    RectTransform bar, fill;

    // A few choices are walked through, many are a bar.
    bool IsBar => setting.High - setting.Low > 3;

    public void Fill(Setting what)
    {
        setting = what;
        Paper.Write(transform, what.Name, 22, new Vector2(-135f, 0f), new Vector2(310f, 40f), TextAnchor.MiddleLeft, Paper.Ink);
        words = Paper.Write(transform, "", 22, new Vector2(IsBar ? 253f : 170f, 0f), new Vector2(IsBar ? 84f : 220f, 40f), IsBar ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, Paper.Red);
        if (IsBar)
        {
            bar = Paper.Block("Bar", transform, new Vector2(108f, 0f), new Vector2(BarWide, 8f), Paper.Edge).rectTransform;
            fill = Paper.Block("Full", bar, Vector2.zero, new Vector2(0f, 8f), Paper.Red).rectTransform;
            fill.pivot = fill.anchorMin = fill.anchorMax = new Vector2(0f, 0.5f);
        }
        Show();
    }

    void Show()
    {
        words.text = IsBar ? setting.Words : $"<   {setting.Words}   >";
        if (IsBar) fill.sizeDelta = new Vector2(BarWide * Mathf.InverseLerp(setting.Low, setting.High, setting.Value), 8f);
    }

    void Set(int value)
    {
        setting.Value = value;
        Show();
    }

    void Next() => Set(setting.Value >= setting.High ? setting.Low : setting.Value + setting.Step);

    void Point(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(bar, data.position, data.pressEventCamera, out Vector2 at);
        float share = Mathf.Clamp01(at.x / BarWide + 0.5f);
        Set(setting.Low + Mathf.RoundToInt(share * (setting.High - setting.Low) / setting.Step) * setting.Step);
    }

    public override void OnMove(AxisEventData data)
    {
        if (data.moveDir == MoveDirection.Left) Set(setting.Value - setting.Step);
        else if (data.moveDir == MoveDirection.Right) Set(setting.Value + setting.Step);
        else base.OnMove(data);
    }

    public override void OnPointerDown(PointerEventData data)
    {
        base.OnPointerDown(data);
        if (IsBar) Point(data);
        else Next();
    }

    public void OnDrag(PointerEventData data)
    {
        if (IsBar) Point(data);
    }

    public void OnSubmit(BaseEventData data)
    {
        if (!IsBar) Next();
    }
}
