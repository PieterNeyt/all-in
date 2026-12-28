using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The house rules, for once written by the guest. The same sheet in the menu and in the pause, in tabs so that everything fits at a size that can be read.
public class SettingsPage : Sheet
{
    public const float Wide = 700f, High = 640f;
    const float TabsAt = 212f, First = 160f, RowHigh = 42f, Room = 390f;
    static readonly string[] Tabs = { "PLAYING", "WALKING", "HANDS", "SOUND", "PICTURE" };
    // By name, so that whoever adds a setting to Settings.All need not know this page: a name that is not here comes under PLAYING.
    static readonly Dictionary<string, int> tabOf = new Dictionary<string, int>
    {
        ["Volume"] = 3, ["Headphones"] = 3, ["Voice chat"] = 3, ["Friends' voices"] = 3, ["Ghost voices"] = 3, ["Characters talking"] = 3, ["Steps, heart and breath"] = 3, ["Microphone"] = 3, ["The host hears you"] = 3, ["Subtitles"] = 3, ["Subtitle size"] = 3,
        ["Brightness"] = 4, ["Field of view"] = 4, ["Quality"] = 4, ["Full screen"] = 4, ["Gore"] = 4,
    };
    static int tab;

    RectTransform card, sheet;

    public static SettingsPage Open(Action closed) => Open<SettingsPage>("Settings", closed);

    protected override void Write()
    {
        card = Paper.Card(transform, new Vector2(Wide, High), "HOUSE RULES");
        for (int i = 0; i < Tabs.Length; i++)
        {
            int which = i;
            Paper.Button(card, Tabs[i], new Vector2((i - 2) * 128f, TabsAt), new Vector2(124f, 34f), () => Turn(which)).GetComponentInChildren<Text>().fontSize = 19;
        }
        Paper.Button(card, "HOW TO PLAY", new Vector2(-120f, -High / 2f + 42f), new Vector2(220f, 44f), () => Cover(HowPage.Open));
        Paper.Button(card, "DONE", new Vector2(120f, -High / 2f + 42f), new Vector2(220f, 44f), Close);
        Turn(tab);
    }

    void Update()
    {
        if (Press.Leaf != 0) Turn((tab + Press.Leaf + Tabs.Length) % Tabs.Length);
    }

    void Turn(int next)
    {
        tab = next;
        if (sheet != null)
        {
            // Gone at once, otherwise the keyboard can still walk to it.
            sheet.gameObject.SetActive(false);
            Destroy(sheet.gameObject);
        }
        sheet = Paper.Block("Tab", card, Vector2.zero, new Vector2(Wide, High), Color.clear).rectTransform;
        Paper.Block("Under", sheet, new Vector2((tab - 2) * 128f, TabsAt - 18f), new Vector2(96f, 2f), Paper.Red);
        if (tab == 1) KeysTab.Write(sheet, Do.Forward, Do.Jump, First);
        else if (tab == 2) KeysTab.Write(sheet, Do.Focus, Do.Emote, First);
        else WriteRows();
    }

    void WriteRows()
    {
        Setting[] rows = Settings.All.Concat(Settings.Voices).Concat(Comforts.All).Where(s => (tabOf.TryGetValue(s.Name, out int on) ? on : 0) == tab).ToArray();
        // The test of the microphone is a row too.
        float high = Mathf.Min(RowHigh, Room / (rows.Length + (tab == 3 ? 1 : 0)));
        for (int i = 0; i < rows.Length; i++)
        {
            SettingRow row = Paper.Line<SettingRow>(sheet, new Vector2(0f, First - i * high), new Vector2(Wide - 80f, high - 4f));
            row.Fill(rows[i]);
            if (i == 0) row.Select();
        }
        if (tab == 3) TalkMeter.Add(sheet, First - rows.Length * high);
        if (tab != 4) return;
        Paper.Button(sheet, "BRIGHTNESS WITH A PICTURE", new Vector2(0f, First - rows.Length * high - 6f), new Vector2(420f, 40f), () => Cover(BrightnessPage.Open));
        SizeLine.Add(sheet, First - rows.Length * high - 46f);
    }
}

// Left and right change it, a click or a drag as well.
public class SettingRow : PaperLine, IDragHandler, ISubmitHandler
{
    float barWide;
    Setting setting;
    Text words;
    RectTransform bar, fill;

    bool IsBar => setting.IsBar;

    public void Fill(Setting what) => Fill(what, what.Name, 590f, 190f);

    // The name takes what the bar and the number leave.
    protected void Fill(Setting what, string name, float wide, float barWide)
    {
        (setting, this.barWide) = (what, barWide);
        float right = wide / 2f, room = wide - barWide - 110f;
        Text called = Paper.Write(transform, name, 22, new Vector2(5f - right + room / 2f, 0f), new Vector2(room, 30f), TextAnchor.MiddleLeft, Paper.Ink);
        // A long name on a narrow page is written smaller.
        (called.resizeTextForBestFit, called.resizeTextMinSize, called.resizeTextMaxSize) = (true, 12, 22);
        words = Paper.Write(transform, "", 22, new Vector2(right - (IsBar ? 42f : 145f), 0f), new Vector2(IsBar ? 84f : 290f, 40f), IsBar ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter, Paper.Red);
        if (IsBar)
        {
            bar = Paper.Block("Bar", transform, new Vector2(right - 92f - barWide / 2f, 0f), new Vector2(barWide, 8f), Paper.Edge).rectTransform;
            fill = Paper.Block("Full", bar, Vector2.zero, new Vector2(0f, 8f), Paper.Red).rectTransform;
            fill.pivot = fill.anchorMin = fill.anchorMax = new Vector2(0f, 0.5f);
        }
        Show();
    }

    void Show()
    {
        words.text = IsBar ? setting.Words : $"<   {setting.Words}   >";
        if (IsBar) fill.sizeDelta = new Vector2(barWide * Mathf.InverseLerp(setting.Low, setting.High, setting.Value), 8f);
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
        float share = Mathf.Clamp01(at.x / barWide + 0.5f);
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
