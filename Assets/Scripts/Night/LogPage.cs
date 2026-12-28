using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The logbook as one sheet of paper: what is of use on top, and below it everything that was said, the newest at the bottom. Nothing stands still behind it.
public class LogPage : Sheet
{
    // Up is so far that what is said now can be read below it.
    const float Wide = 760f, High = 580f, Up = 46f, Inner = 660f;
    const float TopAt = 186f, RowApart = 8f, NightHigh = 34f, FootAt = -258f, NameWide = 150f, Least = 26f;
    // Pixels for a notch of the wheel, and in a second while a key is held.
    const float Notch = 70f, Speed = 520f;
    const int Pins = 3, Letters = 18;
    const string Page = "Page";

    static LogPage now;
    public static bool IsOpen => now != null;

    RectTransform card, list;
    int written, opened;
    float longest, seen, at;

    static Player Mine => Crew.Now.Mine;
    // From here on somebody else decides what he does.
    public static bool IsOver => Passage.IsShut || GreatDoor.IsEnd || Night.Now.IsTurning || Night.Now.State.Phase == NightPhase.Stare || Hunter.Now.HoldsMe || Bride.Now.HoldsMe || !Night.Now.IsLoose(Crew.Now.Me);

    public static void Open() => now = Open<LogPage>("Logbook", () => { });

    protected override void Write()
    {
        card = Paper.Card(Paper.Block("Middle", transform, Vector2.up * Up, Vector2.zero, Color.clear).transform, new Vector2(Wide, High), "LOGBOOK");
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
        Mixer.Here.Play("Paper rustles", Mine.Eye.position, 0.5f);
        Fill();
    }

    void Update()
    {
        if (IsOver || Press.Back || Time.frameCount > opened && Keys.Down(Do.Log))
        {
            Close();
            return;
        }
        Mine.HasControl = false;
        Mine.Move(Vector2.zero, false, Mine.Crouched > 0.5f, Time.deltaTime);
        if (written != Logbook.Now.All.Count) Fill();
        float most = Mathf.Max(0f, longest - seen);
        at = Mathf.Clamp(at + Mathf.Clamp(Keys.Wheel, -1f, 1f) * Notch + Keys.Walk.y * Speed * Time.unscaledDeltaTime, 0f, most);
        // At 0 the last line stands at the bottom; a short list hangs from the top.
        list.anchoredPosition = new Vector2(0f, longest > seen ? most - at : 0f);
    }

    void Awake() => opened = Time.frameCount;

    // At the end of the frame, so that the key that shuts this does nothing else.
    void OnDestroy()
    {
        now = null;
        if (Crew.Now == null || Hunter.Now == null) return;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
        if (!IsOver) Mine.HasControl = true;
    }

    void Fill()
    {
        foreach (Transform old in card) if (old.name == Page) Destroy(old.gameObject);
        List<LogLine> all = Logbook.Now.All;
        written = all.Count;
        RectTransform page = Child(card, Page, Vector2.zero, new Vector2(Wide, High));
        float y = WritePins(page, all);
        Paper.Block("Between", page, new Vector2(0f, y), new Vector2(Inner, 2f), Paper.Edge);
        y -= 8f;
        seen = y - (FootAt + 22f);
        RectTransform window = Child(page, "Window", new Vector2(0f, y - seen / 2f), new Vector2(Inner, seen));
        window.gameObject.AddComponent<RectMask2D>();
        list = Child(window, "List", Vector2.zero, new Vector2(Inner, 0f));
        (list.anchorMin, list.anchorMax, list.pivot) = (new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        float before = longest;
        longest = WriteAll(all);
        // Whoever reads back stays at the same line.
        if (at > 0f) at += longest - before;
        string foot = all.Count == 0 ? "Nobody has said anything yet." : longest > seen ? "Mouse wheel, or up and down" : "";
        Paper.Write(page, foot, 15, new Vector2(0f, FootAt), new Vector2(Inner, 22f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    // Gives where the next thing can stand.
    float WritePins(RectTransform page, List<LogLine> all)
    {
        float y = TopAt;
        Paper.Write(page, "What to do", 24, new Vector2(0f, y - 14f), new Vector2(Inner, 30f), TextAnchor.MiddleLeft, Paper.Red);
        Paper.Write(page, ChoreWords.Goal, Letters, new Vector2(60f, y - 14f), new Vector2(Inner - 120f, 30f), TextAnchor.MiddleRight, Paper.Ink);
        y -= 36f;
        foreach (LogLine pin in all.Where(h => h.IsPinned).GroupBy(h => h.Text).Select(g => g.Last()).Reverse().Take(Pins).Reverse())
        {
            Sign.Add(page, SignKind.Diamond, new Vector2(-Inner / 2f + 8f, y - 10f), 14f, Paper.Red);
            Text words = Paper.Write(page, pin.Text, Letters, Vector2.zero, new Vector2(Inner - 26f, Least), TextAnchor.UpperLeft, Paper.Ink);
            float high = Mathf.Max(Least, words.preferredHeight);
            Put(words, 13f, y, Inner - 26f, high);
            y -= high + 2f;
        }
        return y - 6f;
    }

    float WriteAll(List<LogLine> all)
    {
        float y = 0f;
        int night = -1;
        foreach (LogLine heard in all)
        {
            if (heard.Night != night)
            {
                night = heard.Night;
                Put(Paper.Write(list, $"Night {night}", 20, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, Paper.Red), 0f, y, Inner, NightHigh);
                y -= NightHigh;
            }
            ColorUtility.TryParseHtmlString(heard.Colour, out Color tint);
            // Their colours are made for the dark.
            Text name = Paper.Write(list, heard.Name, 16, Vector2.zero, Vector2.zero, TextAnchor.UpperLeft, Color.Lerp(tint, Paper.Ink, 0.55f));
            Text words = Paper.Write(list, heard.Text, Letters, Vector2.zero, new Vector2(Inner - NameWide, Least), TextAnchor.UpperLeft, Paper.Ink);
            float high = Mathf.Max(Least, words.preferredHeight);
            (name.resizeTextForBestFit, name.resizeTextMinSize, name.resizeTextMaxSize) = (true, 8, 16);
            Put(name, (NameWide - Inner) / 2f - 5f, y - 2f, NameWide - 10f, Least);
            Put(words, NameWide / 2f, y, Inner - NameWide, high);
            y -= high + RowApart;
        }
        return -y;
    }

    // From its upper edge.
    static void Put(Text words, float x, float top, float wide, float high)
    {
        (words.rectTransform.anchoredPosition, words.rectTransform.sizeDelta) = (new Vector2(x, top - high / 2f), new Vector2(wide, high));
    }

    static RectTransform Child(Transform parent, string name, Vector2 place, Vector2 size)
    {
        var child = new GameObject(name).AddComponent<RectTransform>();
        child.SetParent(parent, false);
        (child.anchoredPosition, child.sizeDelta) = (place, size);
        return child;
    }
}
