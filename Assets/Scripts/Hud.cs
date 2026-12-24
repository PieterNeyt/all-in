using UnityEngine;
using UnityEngine.UI;

// Bottom right: the three slots and what is in them, the suitcase of whoever has it, and the watch. At the top: what the two have to know
// about sitting on each other. Below the dot: what can be done there. Above the slots: what the hands can do now.
// In every scene where somebody walks; the slots only where there are things to carry.
public class Hud : MonoBehaviour
{
    // Everything else on the screen goes over it.
    public const int Order = -2;
    const float TogetherAt = 270f, Raised = 5f, PromptGlides = 14f, LessonLasts = 7f, LessonRest = 25f;

    // One frame on the paper, with a drawing that is only made again when it changes.
    class Frame
    {
        public readonly RectTransform Place;
        readonly Image rim, sheet;
        readonly Text caption;
        Sketch sketch;
        string shown = "";

        public Frame(Transform parent, Vector2 at, string cap)
        {
            rim = Paper.Block("Slot", parent, at, Vector2.one * HudRules.Slot, Paper.Edge);
            Place = rim.rectTransform;
            sheet = Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
            caption = Paper.Write(Place, cap, 12, new Vector2(-HudRules.Slot / 2f + 10f, HudRules.Slot / 2f - 10f), new Vector2(20f, 16f), TextAnchor.MiddleCenter, Paper.Faded);
        }

        public string Cap { set => caption.text = value; }

        // Faint: nothing in it.
        public void Show(string what, System.Func<Ink[]> draw, bool isChosen, bool isFaint)
        {
            float strong = isFaint ? 0.55f : 0.95f;
            Color edge = isChosen ? Paper.Red : Paper.Edge;
            (rim.color, sheet.color) = (new Color(edge.r, edge.g, edge.b, isChosen ? 1f : strong), new Color(Paper.Sheet.r, Paper.Sheet.g, Paper.Sheet.b, strong));
            if (what == shown) return;
            shown = what;
            if (sketch != null) Destroy(sketch.gameObject);
            sketch = what == "" ? null : Sketch.Add(Place, Vector2.zero, draw());
        }
    }

    GameObject page;
    RectTransform corner;
    readonly Frame[] slots = new Frame[CarryRules.Slots];
    Frame inCase, watch;
    Text time;
    KeyLine together, prompt;
    readonly KeyLine[] rows = new KeyLine[5];
    int row;
    float high, untilLesson = 12f;
    Vector2 promptAt;
    bool hasPrompt;
    bool isTight;
    (Do what, string words)? lesson;
    NetStage stage;
    Carrying carrying;
    Guestbook book;
    SecretNotes notes;
    EscapeGame escape;
    Moving castle;

    // What nothing on the screen points at. Each is told a few times, when it is of use, and then never again.
    static readonly (Do what, string words)[] Lessons =
    {
        (Do.Focus, " hold: See what you can use"), (Do.Body, " Be the other one"), (Do.Talk, " hold: Talk to your friend"), (Do.Tug, " Tug the chain"),
        (Do.Note, " Read your note"), (Do.Book, " Look at the map in the guest book"), (Do.Point, " Point at something"),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Hud").AddComponent<Hud>().gameObject);

    void Awake()
    {
        Canvas canvas = Paper.Screen("In the corner", Order);
        page = canvas.gameObject;
        page.transform.SetParent(transform, false);
        corner = new GameObject("Corner").AddComponent<RectTransform>();
        corner.SetParent(page.transform, false);
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
        corner.sizeDelta = new Vector2(HudRules.Wide, HudRules.Tall);

        for (int i = 0; i < slots.Length; i++) slots[i] = new Frame(corner, At(i, 0), (i + 1).ToString());
        inCase = new Frame(corner, At(0, 1), "");
        watch = new Frame(corner, At(2, 1), "");
        Image paper = Paper.Block("Time", corner, At(1, 1) + new Vector2(2f, 0f), new Vector2(HudRules.Slot, 26f), Paper.Sheet);
        time = Paper.Write(paper.transform, "", 18, Vector2.zero, new Vector2(HudRules.Slot, 26f), TextAnchor.MiddleCenter, Paper.Ink);

        together = new KeyLine("Together", page.transform, new Vector2(0f, TogetherAt), 19);
        prompt = new KeyLine("Prompt", page.transform, Vector2.zero, 20);
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
        page.SetActive(false);
    }

    // From the middle of the corner.
    static Vector2 At(int column, int row) => new Vector2((column - 1) * (HudRules.Slot + HudRules.Gap), (row - 0.5f) * (HudRules.Slot + HudRules.Gap));

    // After the story and the hands of this frame.
    void LateUpdate()
    {
        if (stage != NetStage.Now)
        {
            stage = NetStage.Now;
            (carrying, castle) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Moving>());
            (book, notes, escape) = (FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
        }
        if (page.activeSelf != (stage != null)) page.SetActive(stage != null);
        if (stage == null) return;
        Player me = stage.Me;
        ShowPrompt(me);
        float hour = Hour();
        bool isShown = me.HasControl && (carrying != null || hour >= 0f);
        if (corner.gameObject.activeSelf != isShown) corner.gameObject.SetActive(isShown);
        together.Show(isShown && carrying != null ? carrying.Together : "");
        if (!isShown) return;
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));
        ShowTime(hour);
        ShowThings();
        ShowHands();
    }

    // Near the thing itself. It glides along, so that it can be read while somebody moves.
    void ShowPrompt(Player me)
    {
        string line = me.Line != "" ? me.Line : me.Told;
        prompt.Show(line, me.About);
        float aspect = Screen.width / (float)Screen.height;
        Vector2 thing = Vector2.zero;
        if (me.Line != "" && me.Spot != null)
        {
            Vector3 seen = stage.View.WorldToViewportPoint(me.Spot.Value);
            if (seen.z > 0f) thing = new Vector2((seen.x - 0.5f) * aspect, seen.y - 0.5f) * HudRules.High;
        }
        Vector2 goes = HudRules.PromptAt(thing, prompt.Wide, prompt.High, aspect, Settings.SubtitleFont);
        promptAt = hasPrompt ? Vector2.Lerp(promptAt, goes, 1f - Mathf.Exp(-PromptGlides * Time.unscaledDeltaTime)) : goes;
        hasPrompt = line != "";
        prompt.Place = promptAt;
    }

    void ShowHands()
    {
        (row, high) = (0, HudRules.RowsFrom(corner.anchoredPosition.y, Settings.SubtitleFont) - corner.anchoredPosition.y - HudRules.Tall / 2f);
        if (carrying != null) ShowCarried();
        if (escape != null && escape.HasCamera)
        {
            Row(Do.Use, " Flash");
            Row(Keys.IsPad ? Do.NextPage : Do.Slot2, " Next photo");
        }
        if (book != null && book.IsMine)
        {
            if (book.State.IsOpen)
            {
                Row(Do.Book, " Shut the book");
                Line((Keys.IsPad ? Prompts.Key(Do.NextPage) : Prompts.Wheel) + " Turn the page", "page");
            }
            if (book.IsFriendNear) Row(Do.Book, " hold: Give the book");
        }
        if (Keys.Held(Do.Focus)) Row(Do.Point, " Point it out");
        // Not on and off at the edge.
        isTight = stage.Me.Chain != null && (stage.Me.transform.position - stage.Other.transform.position).magnitude > Chain.Length * (isTight ? 0.8f : 0.92f);
        if (isTight) Row(Do.Tug, " Tug the chain");
        Teach();
        while (row < rows.Length) rows[row++].Show("");
    }

    void ShowCarried()
    {
        bool isHolding = carrying.NameIn(carrying.InHand) != "", isCaseFull = carrying.NameInCase != "";
        if (isHolding)
        {
            Row(Do.Put, " Lay down");
            Row(Do.Put, " hold: Throw");
        }
        else
            for (int i = 0; i < slots.Length; i++)
            {
                if (carrying.NameIn(i) == "") continue;
                Row(Keys.IsPad ? Do.NextPage : Do.Slot1 + i, " Take in the hand");
                break;
            }
        if (carrying.HasCase && (isHolding || isCaseFull)) Row(Do.Case, !isCaseFull ? " Into the suitcase" : isHolding ? " Swap with the suitcase" : " Out of the suitcase");
    }

    void Row(Do what, string words) => Line(Prompts.Key(what) + words, what + words);

    void Line(string line, string about)
    {
        if (row == rows.Length) return;
        rows[row].Show(line, about);
        rows[row].Place = new Vector2(HudRules.Wide / 2f, high + rows[row].High / 2f);
        high += rows[row++].High + 4f;
    }

    void Teach()
    {
        untilLesson -= Time.deltaTime;
        if (lesson != null && (untilLesson <= 0f || !IsUseful(lesson.Value.what))) (lesson, untilLesson) = (null, LessonRest);
        if (lesson == null && untilLesson <= 0f)
        {
            untilLesson = 1f;
            foreach ((Do what, string words) next in Lessons)
            {
                if (!IsUseful(next.what) || !KeyLine.IsNew(next.what + next.words)) continue;
                (lesson, untilLesson) = (next, LessonLasts);
                break;
            }
        }
        if (lesson != null) Row(lesson.Value.what, lesson.Value.words);
    }

    bool IsUseful(Do what) => what switch
    {
        // Somebody needs a hint.
        Do.Focus => stage.Me.Told != "" && !Keys.Held(Do.Focus),
        Do.Body => stage.Partner.enabled,
        Do.Talk => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push,
        Do.Tug => stage.Me.Chain != null && !isTight,
        Do.Note => notes != null && notes.HasNote,
        Do.Book => book != null && book.IsMine && !book.State.IsOpen,
        Do.Point => !stage.Partner.enabled && !Keys.Held(Do.Focus),
        _ => throw new System.ArgumentOutOfRangeException(nameof(what)),
    };

    // Both computers know the step of the story and the clock of the castle, so both watches say the same.
    float Hour()
    {
        if (castle != null) return castle.State.Clock - 12f;
        if (stage.Story == null) return -1f;
        StoryState now = stage.Story.State;
        return HudRules.Hour(stage.gameObject.scene.name, stage.Story is Story ? (int)now.Chapter / (float)Chapter.End : now.Step);
    }

    void ShowTime(float hour)
    {
        bool isKnown = hour >= 0f;
        watch.Place.gameObject.SetActive(isKnown);
        time.transform.parent.gameObject.SetActive(isKnown);
        if (!isKnown) return;
        int minutes = HudRules.Minutes(hour);
        string words = HudRules.Words(minutes);
        watch.Show(words, () => HudThings.Watch(minutes), false, false);
        time.text = words;
    }

    void ShowThings()
    {
        bool hasThings = carrying != null, hasCase = hasThings && carrying.HasCase;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Place.gameObject.SetActive(hasThings);
            if (!hasThings) continue;
            slots[i].Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            string name = carrying.NameIn(i);
            bool isHeld = carrying.InHand == i;
            slots[i].Show(name, () => HudThings.Draw(name), isHeld, name == "");
            slots[i].Place.anchoredPosition = At(i, 0) + Vector2.up * (isHeld ? Raised : 0f);
        }
        inCase.Place.gameObject.SetActive(hasCase);
        if (hasCase)
        {
            string name = carrying.NameInCase;
            inCase.Show(name == "" ? "suitcase" : name, () => name == "" ? HudThings.Suitcase() : HudThings.Draw(name), false, name == "");
        }
    }
}
