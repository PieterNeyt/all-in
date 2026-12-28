using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Bottom right: what is in the slots and in the suitcase, and only then; above it, now and then, a key that is new. At the bottom: what can
// be done. In every scene where somebody walks. Whoever has words asks Reading first.
public class Hud : MonoBehaviour
{
    // Everything else on the screen goes over it.
    public const int Order = -2;
    const float Raised = 5f, PromptGlides = 14f, DotWide = 4f, LessonLasts = 6f, LessonRest = 30f;

    // One frame on the paper, with a drawing that is only made again when it changes.
    class Frame
    {
        public readonly RectTransform Place;
        readonly Image rim;
        readonly Text caption, number;
        Sketch sketch;
        string shown = "";

        public Frame(Transform parent, Vector2 at, string cap)
        {
            rim = Paper.Block("Slot", parent, at, Vector2.one * HudRules.Slot, Paper.Edge);
            Place = rim.rectTransform;
            Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
            caption = Paper.Write(Place, cap, 12, new Vector2(-HudRules.Slot / 2f + 10f, HudRules.Slot / 2f - 10f), new Vector2(20f, 16f), TextAnchor.MiddleCenter, Paper.Faded);
            number = Paper.Write(Place, "", 15, new Vector2(HudRules.Slot / 2f - 10f, -HudRules.Slot / 2f + 10f), new Vector2(20f, 18f), TextAnchor.MiddleCenter, Paper.Red);
        }

        // How many are left.
        public string Number { set => number.text = value; }
        public string Cap { set => caption.text = value; }

        public void Show(string what, System.Func<Ink[]> draw, bool isChosen)
        {
            Place.gameObject.SetActive(what != "");
            rim.color = isChosen ? Paper.Red : Paper.Edge;
            if (what == shown) return;
            shown = what;
            if (sketch != null) Destroy(sketch.gameObject);
            sketch = what == "" ? null : Sketch.Add(Place, Vector2.zero, draw());
        }
    }

    GameObject page;
    RectTransform corner;
    readonly Frame[] slots = new Frame[CarryRules.Slots];
    Frame inCase, skill, lives;
    KeyLine prompt;
    GameObject dot;
    readonly KeyLine[] rows = new KeyLine[3];
    int row;
    float high, untilLesson = 0.5f;
    Vector2 promptAt;
    bool hasPrompt;
    Lesson lesson;
    Lesson[] lessons;
    NetStage stage;
    static Player Me => Crew.Now != null ? Crew.Now.Mine : NetStage.Now != null ? NetStage.Now.Me : null;
    Carrying carrying;
    Guestbook book;

    EscapeGame escape;


    // What nothing on the screen points at. Each is told twice, when it is of use, and then never again.
    class Lesson
    {
        public string Words;
        public System.Func<string> Keys;
        public System.Func<bool> IsUseful;
    }

    static Lesson To(string words, Do what, System.Func<bool> isUseful) => new Lesson { Words = words, Keys = () => Prompts.Key(what), IsUseful = isUseful };

    // The most useful first.
    Lesson[] Lessons() => new[]
    {
        new Lesson { Words = "Walk", Keys = () => Prompts.Key(Do.Forward) + Prompts.Key(Do.Left) + Prompts.Key(Do.Back) + Prompts.Key(Do.Right), IsUseful = () => true },
        To("hold: Talk to your friends", Do.Talk, () => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push),
        To("Crouch. He does not hear your steps", Do.Crouch, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && Me.Speed.magnitude > 1f),
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
        new Lesson { Words = "Down, please", Keys = () => carrying.WayDown, IsUseful = () => carrying != null && carrying.WayDown != "" },
        new Lesson { Words = "Carry it to the witch room, below the stairs of the hall", Keys = () => "", IsUseful = () => Bags.Now != null && Goods.IsBody(Bags.Now.Held(Crew.Now.Me)) },
        new Lesson { Words = "For the kettle in the witch room, below the stairs of the hall", Keys = () => "", IsUseful = () => Bags.Now != null && Bags.Now.Held(Crew.Now.Me) == Good.SoulWick },
        new Lesson { Words = "Somebody hangs somewhere. Listen where", Keys = () => "", IsUseful = () => Night.Now != null && Night.Now.IsLoose(Crew.Now.Me) && Crew.Now.Playing.Any(Night.Now.IsTied) },
        new Lesson { Words = "Three candles, three lives a night", Keys = () => "", IsUseful = () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out },
        To("Honk the car. He goes to look", Do.Skill, () => HasSkill(SkillRules.HasCarKey) && Hunter.Now.State.Chased >= 0),
        To("Blind him with a photo", Do.Skill, () => HasSkill(SkillRules.HasCamera) && Hunter.Now.State.Chased == Crew.Now.Me),
        To("Into your bag", Do.Skill, () => HasSkill(SkillRules.HasSack) && Bags.Now.IsLaden(Crew.Now.Me) && Bags.Now.InSack == Good.None),
        To("Out of your bag", Do.Skill, () => HasSkill(SkillRules.HasSack) && Bags.Now.InSack != Good.None),
        To("Lay it down", Do.Put, () => IsHolding),
        To("hold: Throw it", Do.Put, () => carrying != null && IsHolding),
        new Lesson { Words = "Take it in your hand", Keys = () => Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot1 + Filled), IsUseful = () => !IsHolding && Filled >= 0 },
        To("Into the suitcase", Do.Case, () => carrying != null && IsHolding && carrying.HasCase),
        To("Out of the suitcase", Do.Case, () => carrying != null && !IsHolding && carrying.HasCase && carrying.NameInCase != ""),
        To("Read the guest book", Do.Book, () => HasBook && !book.State.IsOpen),
        new Lesson { Words = "Turn the page", Keys = () => Keys.IsPad ? Prompts.Key(Do.NextPage) : Prompts.Wheel, IsUseful = () => HasBook && book.State.IsOpen },
        To("Shut it", Do.Book, () => HasBook && book.State.IsOpen),
        To("hold: Let your friend read", Do.Book, () => HasBook && book.IsFriendNear),
        To("hold: Show your friend the paper", Do.Note, () => PrivateNotes.Now != null && PrivateNotes.Now.CanShow),
        To("Tug the chain", Do.Tug, () => Me.Chain != null),
        To("hold: See what you can touch", Do.Focus, () => stage != null && Me.Told != ""),
        To("hold: See the loot, and what it is worth", Do.Focus, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && House.Now.Here != Night.Now.Bedroom),
        To("Point at it", Do.Point, () => stage != null && !stage.Partner.enabled),
        To("Be the other one", Do.Body, () => stage != null && stage.Partner.enabled),
    };

    static bool HasSkill(System.Func<int, bool> whose) => Skills.Now != null && whose(Crew.Now.Me);
    bool IsHolding => Bags.Now != null ? Bags.Now.IsHolding : carrying != null && carrying.NameIn(carrying.InHand) != "";
    bool HasBook => book != null && book.IsMine;
    // The first slot with something in it, or -1.
    int Filled => Bags.Now != null ? System.Array.FindIndex(new[] { 0, 1, 2, 3 }, i => Bags.Now.InSlot(i) != Good.None) : System.Array.FindIndex(slots, s => s.Place.gameObject.activeSelf);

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
        skill = new Frame(corner, At(2, 1), "");
        lives = new Frame(corner, At(1, 1), "");



        prompt = new KeyLine("Prompt", page.transform, Vector2.zero, 18);
        dot = Paper.Block("Dot", page.transform, Vector2.zero, Vector2.one * DotWide, new Color(1f, 1f, 1f, 0.7f)).gameObject;
        dot.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
        lessons = Lessons();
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
            (carrying, book, escape) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<EscapeGame>());
        }
        Player me = Me;
        if (page.activeSelf != (me != null)) page.SetActive(me != null);
        if (me == null) return;
        ShowPrompt(me);
        if (corner.gameObject.activeSelf != me.HasControl) corner.gameObject.SetActive(me.HasControl);
        if (!me.HasControl) return;
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));

        ShowThings();
        ShowHands();
    }

    // It stays while somebody speaks, and goes up out of the way of those words.
    void ShowPrompt(Player me)
    {
        string line = me.Line != "" ? me.Line : me.Told != "" || carrying == null ? me.Told : carrying.Together;
        // For the lessons in the corner, which do wait.
        if (line != "") Reading.May(me.Line != "" ? Claim.Prompt : Claim.Hint);
        prompt.Show(line, me.About);
        // Only on something: that is what the words at the bottom are about.
        if (dot.activeSelf != (me.Line != "")) dot.SetActive(me.Line != "");
        float aspect = Screen.width / (float)Screen.height;
        Vector2 goes = HudRules.PromptAt(prompt.Wide, prompt.High, aspect, Settings.SubtitleFont, Reading.IsSpeech);
        promptAt = hasPrompt ? Vector2.Lerp(promptAt, goes, 1f - Mathf.Exp(-PromptGlides * Time.unscaledDeltaTime)) : goes;
        hasPrompt = line != "";
        prompt.Place = promptAt;
    }

    void ShowHands()
    {
        (row, high) = (0, HudRules.RowsFrom(corner.anchoredPosition.y, Settings.SubtitleFont) - corner.anchoredPosition.y - HudRules.Tall / 2f);

        if (escape != null && escape.HasCamera)
        {
            Row(Prompts.Key(Do.Use) + " Flash", "Flash");
            Row(Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot2) + " Next photo", "Next photo");
        }

        Teach();
        while (row < rows.Length) rows[row++].Show("");
    }

    void Row(string line, string about)
    {

        rows[row].Show(line, about);
        rows[row].Place = new Vector2(HudRules.Wide / 2f, high + rows[row].High / 2f);
        high += rows[row++].High + 4f;
    }

    // One at a time. It waits for whatever else there is to read.
    void Teach()
    {
        if (lesson != null && !lesson.IsUseful()) (lesson, untilLesson) = (null, 1f);
        if (lesson != null && !Reading.May(Claim.Lesson))
        {
            // Still the same lesson, so that it does not count as read.
            Row("", lesson.Words);
            return;
        }
        untilLesson -= Time.deltaTime;
        if (lesson != null && untilLesson <= 0f) (lesson, untilLesson) = (null, lesson.Words == "Walk" ? 1f : LessonRest);
        if (lesson == null && untilLesson <= 0f)
        {
            lesson = System.Array.Find(lessons, l => l.IsUseful() && KeyLine.IsNew(l.Words));
            untilLesson = lesson == null ? 1f : LessonLasts;
        }
        if (lesson != null) Row($"{lesson.Keys()} {lesson.Words}", lesson.Words);
    }

    void ShowBags(Bags bags)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            Good what = bags.InSlot(i);
            bool isHeld = bags.ChosenSlot == i;
            slots[i].Show(what == Good.None ? "" : Goods.Of(what).Name, () => LootInk.Draw(what), isHeld);
            slots[i].Place.gameObject.SetActive(true);
            slots[i].Place.anchoredPosition = At(SkillRules.HasCase(Crew.Now.Me) ? i - 1 : i, 0) + Vector2.up * (isHeld ? Raised : 0f);
        }
        ShowFourth(bags);
        ShowSkill(bags);
        int left = Night.Now.State.Lives[Crew.Now.Me];
        string candles = $"{left} lives";
        lives.Show(candles, () => HudThings.Draw(candles), left == 1);
    }

    // The case of the nerd.
    void ShowFourth(Bags bags)
    {
        if (!SkillRules.HasCase(Crew.Now.Me))
        {
            inCase.Show("", null, false);
            return;
        }
        Good what = bags.InSlot(CarryRules.Slots);
        inCase.Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot4);
        inCase.Show(what == Good.None ? "" : Goods.Of(what).Name, () => LootInk.Draw(what), bags.ChosenSlot == CarryRules.Slots);
        inCase.Place.gameObject.SetActive(true);
        inCase.Place.anchoredPosition = At(CarryRules.Slots - 1, 0) + Vector2.up * (bags.ChosenSlot == CarryRules.Slots ? Raised : 0f);
    }

    void ShowSkill(Bags bags)
    {
        int me = Crew.Now.Me;
        string what = SkillRules.HasCamera(me) ? "camera" : SkillRules.HasCarKey(me) ? "car key" : SkillRules.HasSack(me) ? "gym bag" : "";
        skill.Cap = Keys.IsPad ? "" : Keys.Cap(Do.Skill);
        skill.Number = what == "" ? "" : (SkillRules.HasSack(me) ? bags.InSack == Good.None ? 1 : 0 : Skills.Now.Left(me)).ToString();
        skill.Show(what, () => HudThings.Draw(what), false);
    }

    void ShowThings()
    {
        if (Bags.Now != null)
        {
            ShowBags(Bags.Now);
            return;
        }
        skill.Show("", null, false);
        lives.Show("", null, false);
        bool hasThings = carrying != null, hasCase = hasThings && carrying.HasCase;
        for (int i = 0; i < slots.Length; i++)
        {
            if (!hasThings)
            {
                slots[i].Show("", null, false);
                continue;
            }
            slots[i].Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            string name = carrying.NameIn(i);
            bool isHeld = carrying.InHand == i;
            slots[i].Show(name, () => HudThings.Draw(name), isHeld);
            slots[i].Place.anchoredPosition = At(i, 0) + Vector2.up * (isHeld ? Raised : 0f);
        }
        string packed = hasCase ? carrying.NameInCase : "";
        inCase.Show(packed, () => HudThings.Draw(packed), false);
    }
}
