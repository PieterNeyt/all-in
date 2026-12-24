using UnityEngine;
using UnityEngine.UI;

// One small paper at the left edge of the picture. Nothing else is written there: HudRules.PromptAt stays below the middle, and the news and signs of the guide stay between.
public class NoteSheet
{
    const float Wide = 252f, High = 196f, Margin = 12f, Up = 78f, Appears = 0.3f;
    const int FootSize = 13;

    readonly GameObject page;
    readonly RectTransform sheet;
    readonly Text head, words;
    readonly KeyLine show, away;
    GameObject stamp;
    float shownFor;

    public NoteSheet(Transform parent)
    {
        page = Paper.Screen("Private note", Hud.Order + 1).gameObject;
        page.transform.SetParent(parent, false);
        sheet = Paper.Block("Paper", page.transform, Vector2.zero, new Vector2(Wide, High), Paper.Edge).rectTransform;
        sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0f, 0.5f);
        Paper.Block("Inside", sheet, Vector2.zero, new Vector2(Wide - 4f, High - 4f), Paper.Sheet);
        head = Paper.Write(sheet, "", 14, new Vector2(0f, High / 2f - 18f), new Vector2(Wide - 20f, 20f), TextAnchor.MiddleCenter, Paper.Red);
        words = Paper.Write(sheet, "", 19, new Vector2(0f, 14f), new Vector2(Wide - 28f, 108f), TextAnchor.MiddleCenter, Paper.Ink);
        (words.resizeTextForBestFit, words.resizeTextMinSize, words.resizeTextMaxSize) = (true, 14, 19);
        show = new KeyLine("Show", sheet, new Vector2(0f, -High / 2f + 47f), FootSize);
        away = new KeyLine("Away", sheet, new Vector2(0f, -High / 2f + 19f), FootSize);
        page.SetActive(false);
    }

    // End: stamped on it, unless it is still open.
    public void Write(string title, string text, NoteEnd end, bool canShow, bool canPutAway)
    {
        (head.text, words.text) = (title, text);
        show.Show(canShow ? $"{Prompts.Key(Do.Note)} hold: Show your friend" : "");
        away.Show(canPutAway ? $"{Prompts.Key(Do.Note)} Put away" : "");
        if (stamp != null) Object.Destroy(stamp);
        stamp = end == NoteEnd.Open ? null : Stamp(sheet, new Vector2(44f, -High / 2f + 30f), end, 20);
    }

    public void Go(bool isOpen, float delta)
    {
        float before = shownFor;
        shownFor = Mathf.MoveTowards(shownFor, isOpen ? 1f : 0f, delta / Appears);
        if (shownFor == before) return;
        page.SetActive(shownFor > 0f);
        sheet.anchoredPosition = new Vector2(Mathf.Lerp(-Wide - 10f, Margin, Mathf.SmoothStep(0f, 1f, shownFor)), Up);
    }

    // In ink, and never straight.
    public static GameObject Stamp(Transform on, Vector2 place, NoteEnd end, int size)
    {
        string name = end == NoteEnd.Done ? "DONE" : end == NoteEnd.Shown ? "SHOWN" : "REFUSED";
        Color ink = end == NoteEnd.Done ? Paper.Ink : Paper.Red;
        var room = new Vector2(name.Length * size * 0.74f + size, size * 1.55f);
        Image rim = Paper.Block("Stamp", on, place, room, ink);
        Paper.Block("Inside", rim.transform, Vector2.zero, room - Vector2.one * 5f, Paper.Sheet);
        Paper.Write(rim.transform, name, size, Vector2.zero, room, TextAnchor.MiddleCenter, ink).fontStyle = FontStyle.Bold;
        rim.transform.localRotation = Quaternion.Euler(0f, 0f, end == NoteEnd.Shown ? 7f : -6f);
        return rim.gameObject;
    }
}
