using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// In the middle at the bottom: what is in the hand, and all slots for a moment when something changes or while focus is held. Right above it: what can be done.
// At the right, now and then, a key that is new. In every scene where somebody walks. Whoever has words asks Reading first.
public class Hud : MonoBehaviour
{
    // Everything else on the screen goes over it.
    public const int Order = -2;
    const float Glides = 14f, DotWide = 4f, ShownFor = 3f, Comes = 0.15f, Goes = 0.4f, LessonLasts = 6f, LessonRest = 30f;

    // One frame on the paper, with a drawing that is only made again when it changes.
    class Frame
    {
        public readonly RectTransform Place;
        readonly Image rim;
        readonly Text caption, number;
        readonly CanvasGroup page;
        Sketch sketch;
        string shown = "";

        public Frame(Transform parent, Vector2 at, string cap)
        {
            rim = Paper.Block("Slot", parent, at, Vector2.one * HudRules.Slot, Paper.Edge);
            Place = rim.rectTransform;
            page = rim.gameObject.AddComponent<CanvasGroup>();
            Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
            caption = Paper.Write(Place, cap, 12, new Vector2(-HudRules.Slot / 2f + 10f, HudRules.Slot / 2f - 10f), new Vector2(20f, 16f), TextAnchor.MiddleCenter, Paper.Faded);
            number = Paper.Write(Place, "", 15, new Vector2(HudRules.Slot / 2f - 10f, -HudRules.Slot / 2f + 10f), new Vector2(20f, 18f), TextAnchor.MiddleCenter, Paper.Red);
        }

        // How many are left.
        public string Number { set => number.text = value; }
        public string Cap { set => caption.text = value; }
        public float Seen { set => page.alpha = value; }
        public string Shown => shown;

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
    RectTransform things, corner;
    readonly Frame[] slots = new Frame[BagRules.Usual];
    Frame inCase, skill, lives;
    KeyLine prompt, does, card;
    MoveSign move;
    readonly HeldWords inHand = new HeldWords();
    GameObject dot;
    readonly KeyLine[] rows = new KeyLine[3];
    int row;
    float high, untilLesson = 0.5f;
    // How much of all slots is seen, and for how long still.
    float open, openFor, bottom;
    string held = "";
    Lesson lesson;
    Lesson[] lessons;
    static Player Me => Crew.Now != null ? Crew.Now.Mine : null;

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
        To("Whistle. A friend hears it three rooms away", Do.Whistle, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && Crew.Now.Playing.Count > 1 && Crew.Now.Playing.All(b => b == Crew.Now.Me || Crew.Now.At(b).Room != Crew.Now.At(Crew.Now.Me).Room)),
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
        new Lesson { Words = "Bring it to your room. Gerald buys it", Keys = () => "", IsUseful = () => Bags.Now != null && Goods.IsLoot(Bags.Now.Held(Crew.Now.Me)) && House.Now.Here != Night.Now.Bedroom },
        To("hold: Act something out for your friends", Do.Emote, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Home && Crew.Now.Playing.Count > 1),
        new Lesson { Words = "Somebody hangs somewhere. Listen where", Keys = () => "", IsUseful = () => Night.Now != null && Night.Now.IsLoose(Crew.Now.Me) && Crew.Now.Playing.Any(Night.Now.IsTied) },
        new Lesson { Words = "Three candles, three lives a night", Keys = () => "", IsUseful = () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out },
        To("Honk the car. He goes to look", Do.Skill, () => HasSkill(SkillRules.HasCarKey) && Hunter.Now.State.Chased >= 0),
        To("Blind him with a photo", Do.Skill, () => HasSkill(SkillRules.HasCamera) && Hunter.Now.State.Chased == Crew.Now.Me),
        To("Into your bag", Do.Skill, () => HasSkill(SkillRules.HasSack) && Bags.Now.IsLaden(Crew.Now.Me) && Bags.Now.InSack == Good.None),
        To("Out of your bag", Do.Skill, () => HasSkill(SkillRules.HasSack) && Bags.Now.InSack != Good.None),
        new Lesson { Words = "Take it in your hand", Keys = () => Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot1 + Filled), IsUseful = () => !IsHolding && Filled >= 0 },
        To("hold: See the loot, and what it is worth", Do.Focus, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && House.Now.Here != Night.Now.Bedroom),
    };

    static bool HasSkill(System.Func<int, bool> whose) => Skills.Now != null && whose(Crew.Now.Me);
    static bool IsHolding => Bags.Now != null && Bags.Now.IsHolding;
    // The first slot with something in it, or -1.
    static int Filled => Bags.Now == null ? -1 : System.Array.FindIndex(new[] { 0, 1, 2, 3, 4, 5 }, i => Bags.Now.InSlot(i) != Good.None);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Hud").AddComponent<Hud>().gameObject);

    void Awake()
    {
        Canvas canvas = Paper.Screen("In the corner", Order);
        page = canvas.gameObject;
        page.transform.SetParent(transform, false);
        corner = At("Corner", new Vector2(1f, 0f));
        corner.anchoredPosition = new Vector2(-HudRules.Margin, 0f);
        things = At("Things", new Vector2(0.5f, 0f));

        for (int i = 0; i < slots.Length; i++) slots[i] = new Frame(things, Vector2.zero, (i + 1).ToString());
        inCase = new Frame(things, Vector2.zero, "");
        skill = new Frame(things, Vector2.zero, "");
        lives = new Frame(things, Vector2.zero, "");

        does = new KeyLine("What only you can", things, Vector2.zero, 15, 0f);
        card = new KeyLine("The card", things, Vector2.zero, 13, 0f);
        prompt = new KeyLine("Prompt", page.transform, Vector2.zero, 18);
        move = new MoveSign(page.transform);
        dot = Paper.Block("Dot", page.transform, Vector2.zero, Vector2.one * DotWide, new Color(1f, 1f, 1f, 0.7f)).gameObject;
        dot.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
        lessons = Lessons();
        page.SetActive(false);
    }

    RectTransform At(string name, Vector2 where)
    {
        var made = new GameObject(name).AddComponent<RectTransform>();
        made.SetParent(page.transform, false);
        (made.anchorMin, made.anchorMax, made.sizeDelta) = (where, where, Vector2.zero);
        return made;
    }

    // After the story and the hands of this frame.
    void LateUpdate()
    {
        Player me = Me;
        if (page.activeSelf != (me != null)) page.SetActive(me != null);
        if (me == null) return;
        float goes = HudRules.SlotsFrom(Settings.SubtitleFont, Reading.IsSpeech);
        bottom = bottom == 0f ? goes : Mathf.Lerp(bottom, goes, 1f - Mathf.Exp(-Glides * Time.unscaledDeltaTime));
        ShowPrompt(me);
        if (corner.gameObject.activeSelf != me.HasControl)
        {
            corner.gameObject.SetActive(me.HasControl);
            things.gameObject.SetActive(me.HasControl);
        }
        if (!me.HasControl) return;
        things.anchoredPosition = new Vector2(0f, bottom + HudRules.Slot / 2f);
        ShowThings();
        ShowHands();
    }

    // It stays while somebody speaks, and goes up out of the way of those words.
    void ShowPrompt(Player me)
    {
        string line = me.Line != "" ? me.Line : me.Told != "" ? me.Told : inHand.Now(Time.unscaledDeltaTime);
        // For the lessons in the corner, which do wait.
        if (line != "") Reading.May(me.Line != "" ? Claim.Prompt : Claim.Hint);
        prompt.Show(line, me.About);
        // Only on something: that is what the words at the bottom are about.
        if (dot.activeSelf != (me.Line != "")) dot.SetActive(me.Line != "");
        Vector2 promptAt = new Vector2(0f, HudRules.PromptFrom(bottom) + prompt.High / 2f);
        prompt.Place = promptAt;
        move.Show(me.Line != "" && me.Aimed is Handle { Owner: IShowsMove shows } handle ? shows.MoveOf(handle.Number) : HandMove.None, promptAt - new Vector2(prompt.Wide, prompt.High) / 2f);
    }

    void ShowHands()
    {
        (row, high) = (0, HudRules.RowsFrom(Settings.SubtitleFont));

        Teach();
        while (row < rows.Length) rows[row++].Show("");
    }

    void Row(string line, string about)
    {

        rows[row].Show(line, about);
        rows[row].Place = new Vector2(0f, high + rows[row].High / 2f);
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
        bool hasCase = SkillRules.HasCase(Crew.Now.Me);
        int count = BagRules.SlotsOf(Crew.Now.Me);
        for (int i = 0; i < count; i++)
        {
            Frame slot = i < slots.Length ? slots[i] : inCase;
            slot.Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            Good what = bags.InSlot(i);
            slot.Show(what == Good.None ? "" : Goods.Of(what).Name, () => LootInk.Draw(what), bags.ChosenSlot == i);
            slot.Number = what == Good.Chalk ? ChalkLines.LeftOf(bags.UsedIn(i)).ToString() : "";
            slot.Place.gameObject.SetActive(true);
            Lay(slot, i, count, bags.ChosenSlot == i);
        }
        if (!hasCase) inCase.Show("", null, false);
        ShowSkill(bags, count);
        int left = Night.Now.State.Lives[Crew.Now.Me];
        string candles = $"{left} lives";
        lives.Show(candles, () => HudThings.Draw(candles), left == 1);
        lives.Place.anchoredPosition = new Vector2(HudRules.SlotAt(-1, count) - HudRules.Beside, 0f);
        lives.Seen = open;
    }

    // Always at the same place; alone in sight when it is the one in the hand.
    void Lay(Frame slot, int which, int count, bool isHeld)
    {
        slot.Place.anchoredPosition = new Vector2(HudRules.SlotAt(which, count), isHeld ? HudRules.Raised : 0f);
        slot.Seen = isHeld && slot.Shown != "" ? 1f : open;
    }

    void ShowSkill(Bags bags, int count)
    {
        int me = Crew.Now.Me;
        string what = SkillRules.HasCamera(me) ? "camera" : SkillRules.HasCarKey(me) ? "car key" : SkillRules.HasSack(me) ? "gym bag" : "suitcase";
        bool isPassive = SkillRules.HasCase(me), isLeft = SkillRules.Most(me) == 0 || Skills.Now.Left(me) > 0;
        bool isWanted = isLeft && (SkillRules.HasCamera(me) ? Hunter.Now.State.Chased == me : SkillRules.HasCarKey(me) ? Hunter.Now.State.Chased >= 0 : SkillRules.HasSack(me) && bags.IsLaden(me) && bags.InSack == Good.None);
        skill.Cap = Keys.IsPad || isPassive ? "" : Keys.Cap(Do.Skill);
        skill.Number = isPassive ? "" : (SkillRules.HasSack(me) ? bags.InSack == Good.None ? 1 : 0 : Skills.Now.Left(me)).ToString();
        skill.Show(what, () => isPassive ? LootInk.Draw(Good.Suitcase) : HudThings.Draw(what), isWanted);
        float at = HudRules.SlotAt(count, count) + HudRules.Beside;
        skill.Place.anchoredPosition = new Vector2(at, isWanted ? HudRules.Raised : 0f);
        // The others find theirs with focus, this one stays: nobody looks for what he does not know he has.
        skill.Seen = isPassive ? open : Mathf.Max(open, isLeft ? 1f : 0.35f);
        does.Show(isWanted || open > 0.5f ? (isPassive ? "" : Prompts.Key(Do.Skill)) + SkillRules.Does(me) : "");
        does.Place = new Vector2(at + HudRules.Slot / 2f + HudRules.Gap, 0f);
        card.Show(Visitors.Mine);
        card.Place = new Vector2(at + HudRules.Slot / 2f + HudRules.Gap, does.High);
    }

    void ShowThings()
    {
        Bags bags = Bags.Now;
        int me = Crew.Now.Me;
        Open($"{bags.ChosenSlot} {bags.InSlot(0)} {bags.InSlot(1)} {bags.InSlot(2)} {bags.InSlot(3)} {bags.InSlot(4)} {bags.InSlot(5)} {bags.InSack} {Night.Now.State.Lives[me]} {Skills.Now.Left(me)}");
        ShowBags(bags);
    }

    // All slots for a moment when something in them changes, and as long as focus is held.
    void Open(string now)
    {
        openFor -= Time.unscaledDeltaTime;
        if (now != held) (held, openFor) = (now, ShownFor);
        bool isOpen = openFor > 0f || Keys.Held(Do.Focus);
        open = Mathf.MoveTowards(open, isOpen ? 1f : 0f, Time.unscaledDeltaTime / (isOpen ? Comes : Goes));
    }
}
