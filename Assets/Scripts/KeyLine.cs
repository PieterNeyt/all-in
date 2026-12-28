using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One line of light words with a dark edge, straight on the picture, with the keys in it drawn as caps. The first times that something new can be done it is a little larger.
public class KeyLine
{
    const float Widest = 760f, Edge = 10f, Near = 6f, Apart = 22f, Larger = 1.25f, Noticed = 0.5f;
    const int Lessons = 2;

    public static readonly Color Dark = new Color(0f, 0f, 0f, 0.65f);

    readonly Image strip;
    readonly int size;
    readonly List<GameObject> parts = new List<GameObject>();
    readonly List<string> caps = new List<string>();
    string shown = "", lesson = "";
    float seen, wide;
    bool isNew;

    // Side: 0 grows to the right of its place, 1 to the left.
    public KeyLine(string name, Transform parent, Vector2 place, int size, float side = 0.5f)
    {
        this.size = size;
        strip = Paper.Block(name, parent, place, Vector2.zero, Color.clear);
        strip.rectTransform.pivot = new Vector2(side, 0.5f);
        strip.gameObject.SetActive(false);
    }

    // On paper light words need something dark.
    public Color Behind { set => strip.color = value; }
    public Vector2 Place { set => strip.rectTransform.anchoredPosition = value; }
    // On the screen, with everything.
    public float High => (size + 15f) * strip.transform.localScale.y;
    public float Wide => wide * strip.transform.localScale.x;

    public static bool IsNew(string lesson) => PlayerPrefs.GetInt("Learned " + lesson, 0) < Lessons;

    // A lesson is a kind of thing to do. Without one it is never larger.
    public void Show(string line, string about = "")
    {
        seen += Time.unscaledDeltaTime;
        if (about != lesson) Learn(about);
        if (line != shown || !HasRightCaps()) Write(line);
        strip.transform.localScale = Vector3.one * Mathf.Min(isNew ? Larger : 1f, Widest / Mathf.Max(1f, wide));
    }

    void Learn(string next)
    {
        if (isNew && seen > Noticed) PlayerPrefs.SetInt("Learned " + lesson, PlayerPrefs.GetInt("Learned " + lesson, 0) + 1);
        (lesson, seen, isNew) = (next, 0f, next != "" && IsNew(next));
    }

    // Another key was chosen, or the gamepad was taken.
    bool HasRightCaps()
    {
        int cap = 0;
        foreach (char sign in shown) if (Prompts.IsKey(sign) && Prompts.CapOf(sign) != caps[cap++]) return false;
        return true;
    }

    void Write(string line)
    {
        shown = line;
        foreach (GameObject part in parts) Object.Destroy(part);
        parts.Clear();
        caps.Clear();
        strip.gameObject.SetActive(line != "");
        wide = 0f;
        if (line == "") return;

        var places = new List<(RectTransform part, float middle)>();
        float x = Edge, gap = 0f;
        bool isAfterCap = false;
        void Lay(RectTransform part)
        {
            x += gap + part.sizeDelta.x / 2f;
            places.Add((part, x));
            parts.Add(part.gameObject);
            x += part.sizeDelta.x / 2f;
            gap = Near;
        }
        for (int i = 0; i < line.Length;)
        {
            if (Prompts.IsKey(line[i]))
            {
                string cap = Prompts.CapOf(line[i++]);
                // Every way to walk is the same stick.
                if (!isAfterCap || caps[caps.Count - 1] != cap) Lay(Cap(cap));
                caps.Add(cap);
                isAfterCap = true;
                continue;
            }
            isAfterCap = false;
            int from = i;
            while (i < line.Length && !Prompts.IsKey(line[i])) i++;
            string words = line.Substring(from, i - from);
            if (words.Trim() != "") Lay(Words(words.Trim()));
            if (words.EndsWith("   ")) gap = Apart;
        }
        wide = x + Edge;
        strip.rectTransform.sizeDelta = new Vector2(wide, size + 15f);
        foreach ((RectTransform part, float middle) in places) part.anchoredPosition = new Vector2(middle - wide / 2f, 0f);
    }

    RectTransform Words(string words)
    {
        Text text = Bare.Write(strip.transform, words, size, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, Bare.White).Words;
        text.resizeTextForBestFit = false;
        Fit(text);
        return text.rectTransform;
    }

    // A key seen from above: dark around it, and thicker at the bottom.
    RectTransform Cap(string name)
    {
        float high = size + 7f;
        Image rim = Paper.Block("Cap", strip.transform, Vector2.zero, Vector2.zero, Paper.Ink);
        Image top = Paper.Block("Top", rim.transform, new Vector2(0f, 1.5f), Vector2.zero, Color.Lerp(Paper.Sheet, Color.white, 0.6f));
        Text text = Paper.Write(rim.transform, name, size - 3, new Vector2(0f, 1.5f), Vector2.zero, TextAnchor.MiddleCenter, Paper.Red);
        text.fontStyle = FontStyle.Bold;
        Fit(text);
        rim.rectTransform.sizeDelta = new Vector2(Mathf.Max(high, text.rectTransform.sizeDelta.x + 12f), high);
        top.rectTransform.sizeDelta = rim.rectTransform.sizeDelta - new Vector2(3f, 6f);
        return rim.rectTransform;
    }

    void Fit(Text text)
    {
        (text.horizontalOverflow, text.verticalOverflow) = (HorizontalWrapMode.Overflow, VerticalWrapMode.Overflow);
        text.rectTransform.sizeDelta = new Vector2(text.preferredWidth, size + 7f);
    }
}
