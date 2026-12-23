# Keys on the screen: blocks
New files: Prompts.cs, KeyLine.cs (plain classes, on no object).

Assets/Scripts/Player.cs

OLD
```
    string Prompt { get; }
    void Use(Player player);
```
NEW
```
    // What can be done, without the key. Prompts.No and Prompts.Other say why it cannot be done.
    string Prompt { get; }
    // The key has to stay down.
    bool IsHeld => false;
    void Use(Player player);
```

Assets/Scripts/Player.cs

OLD
```
    const float Forgiven = 0.12f, SteepestLook = 85f, Reach = 2.2f;
```
NEW
```
    const float Forgiven = 0.12f, SteepestLook = 85f, Reach = 2.2f, BlockedAfter = 0.3f, Ahead = 0.4f;
```

Assets/Scripts/Player.cs

OLD
```
    public Text Hint;
    public bool HasControl;
```
NEW
```
    // Only keeps the words. The Hud draws them, with the keys.
    public Text Hint;
    public bool HasControl;
```

Assets/Scripts/Player.cs

OLD
```
    string said = "";
```
NEW
```
    float blocked;
    string told = "";
    int toldAt = -1;

    // Below the dot, with the keys as Prompts writes them, and what kind of thing it is about.
    public string Line { get; private set; } = "";
    public string About { get; private set; } = "";
    // A hint, for this frame.
    public string Told => toldAt == Time.frameCount ? told : "";
```

Assets/Scripts/Player.cs

OLD
```
        Say(usable == null ? "" : isTooHigh ? "Too high" : usable.Prompt);
```
NEW
```
        string prompt = usable == null ? "" : isTooHigh ? Physique.IsStrong ? Prompts.Other("Only the tall one can reach it") : Prompts.No("Too high") : usable.Prompt;
        blocked = wish != Vector3.zero && went.magnitude < 0.25f * wish.magnitude ? blocked + Time.deltaTime : 0f;
        if (prompt == "" && blocked > BlockedAfter) Say("", WayOn(), "way");
        else Say(Prompts.Words(prompt), Prompts.Line(prompt, usable != null && usable.IsHeld, NetStage.Now != null && NetStage.Now.Partner.enabled), prompt == "" || Prompts.IsRefusal(prompt) ? "" : (usable.IsHeld ? "hold " : "") + prompt.Split(' ')[0]);
```

Assets/Scripts/Player.cs

OLD
```
    public void Say(string words)
    {
        if (words == said) return;
        said = words;
        Hint.text = words;
    }
```
NEW
```
    // Walks against something: the key that gets this body below it or onto it.
    string WayOn()
    {
        if (Seated > 0f || InAir) return "";
        if (Crouched < 0.1f && IsOpen(Skin, Physique.Low)) return $"{Prompts.Key(Do.Crouch)}{(Comforts.CrouchToggles.IsOn ? " " : " hold: ")}Crouch";
        return IsOpen(JumpHeight, JumpHeight + Physique.Tall) ? $"{Prompts.Key(Do.Jump)} Jump" : "";
    }

    bool IsOpen(float from, float to)
    {
        float round = body.radius * 0.95f;
        Vector3 feet = transform.position;
        return !Physics.CapsuleCast(feet + Vector3.up * (from + round), feet + Vector3.up * (to - round), round, wish.normalized, Ahead, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    public void Say(string words) => Say(words, words, "");

    void Say(string words, string line, string about)
    {
        if (line == Line) return;
        (Line, About, Hint.text, Hint.enabled) = (line, line == "" ? "" : about, words, false);
    }

    // The first one of a frame counts.
    public void Tell(string words)
    {
        if (Told == "") (told, toldAt) = (words, Time.frameCount);
    }
```

Assets/Scripts/Post.cs

OLD
```
        if (hintLeft > 0f && Stage.Me.HasControl && Stage.Me.Hint.text == "") Stage.Me.Say(hint);
```
NEW
```
        if (hintLeft > 0f && Stage.Me.HasControl) Stage.Me.Tell(hint);
```

Assets/Scripts/Handle.cs

OLD
```
    public void Use(Player player)
```
NEW
```
    public bool IsHeld => ((IHandled)Owner).IsHeldAt(Number);

    public void Use(Player player)
```

Assets/Scripts/RoomGame.cs

OLD
```
    string PromptOf(int handle);
    void Use(int handle);
```
NEW
```
    string PromptOf(int handle);
    // The key has to stay down.
    bool IsHeldAt(int handle) => false;
    void Use(int handle);
```

Assets/Scripts/HudRules.cs

OLD
```
    // The hour of the scene, from 0 at noon.
```
NEW
```
    // How far from the bottom the lines about the hands begin: above the slots, and above the highest subtitle.
    public static float RowsFrom(float lift, int subtitleFont) => Math.Max(lift + Tall, SubtitleLines * subtitleFont * 1.2f + 56f) + Gap;

    // The hour of the scene, from 0 at noon.
```

Assets/Scripts/Hud.cs

OLD
```
// about sitting on each other. In every scene where somebody walks; the slots only where there are things to carry.
```
NEW
```
// about sitting on each other. Below the dot: what can be done there. Above the slots: what the hands can do now.
// In every scene where somebody walks; the slots only where there are things to carry.
```

Assets/Scripts/Hud.cs

OLD
```
    const float TogetherAt = 270f, Raised = 5f;
```
NEW
```
    const float TogetherAt = 270f, Raised = 5f, PromptAt = -72f, LessonLasts = 7f, LessonRest = 25f;
```

Assets/Scripts/Hud.cs

OLD
```
        readonly Image rim, sheet;
        Sketch sketch;
```
NEW
```
        readonly Image rim, sheet;
        readonly Text caption;
        Sketch sketch;
```

Assets/Scripts/Hud.cs

OLD
```
            Paper.Write(Place, cap, 12,
```
NEW
```
            caption = Paper.Write(Place, cap, 12,
```

Assets/Scripts/Hud.cs

OLD
```
        // Faint: nothing in it.
```
NEW
```
        public string Cap { set => caption.text = value; }

        // Faint: nothing in it.
```

Assets/Scripts/Hud.cs

OLD
```
    Text time, together;
    Image strip;
    NetStage stage;
    Carrying carrying;
```
NEW
```
    Text time;
    KeyLine together, prompt;
    readonly KeyLine[] rows = new KeyLine[5];
    int row;
    float high, untilLesson = 12f;
    bool isTight;
    (Do what, string words)? lesson;
    NetStage stage;
    Carrying carrying;
    Guestbook book;
    SecretNotes notes;
    EscapeGame escape;
```

Assets/Scripts/Hud.cs

OLD
```
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
```
NEW
```
    // What nothing on the screen points at. Each is told a few times, when it is of use, and then never again.
    static readonly (Do what, string words)[] Lessons =
    {
        (Do.Focus, " hold: See what you can use"), (Do.Body, " Be the other one"), (Do.Talk, " hold: Talk to your friend"), (Do.Tug, " Tug the chain"),
        (Do.Note, " Read your note"), (Do.Book, " Look at the map in the guest book"), (Do.Point, " Point at something"),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
```

Assets/Scripts/Hud.cs

OLD
```
        strip = Paper.Block("Together", page.transform, new Vector2(0f, TogetherAt), Vector2.zero, Paper.Sheet);
        together = Paper.Write(strip.transform, "", 19, Vector2.zero, new Vector2(900f, 30f), TextAnchor.MiddleCenter, Paper.Ink);
```
NEW
```
        together = new KeyLine("Together", page.transform, new Vector2(0f, TogetherAt), 19);
        prompt = new KeyLine("Prompt", page.transform, new Vector2(0f, PromptAt), 20);
        for (int i = 0; i < rows.Length; i++) rows[i] = new KeyLine("Hands", corner, Vector2.zero, 16, 1f);
```

Assets/Scripts/Hud.cs

OLD
```
            (carrying, castle) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Moving>());
        }
```
NEW
```
            (carrying, castle) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Moving>());
            (book, notes, escape) = (FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
        }
        if (page.activeSelf != (stage != null)) page.SetActive(stage != null);
        if (stage == null) return;
        Player me = stage.Me;
        prompt.Show(me.Line != "" ? me.Line : me.Told, me.About);
```

Assets/Scripts/Hud.cs

OLD
```
        float hour = stage == null ? -1f : Hour();
        bool isShown = stage != null && stage.Me.HasControl && (carrying != null || hour >= 0f);
        if (page.activeSelf != isShown) page.SetActive(isShown);
        if (!isShown) return;
```
NEW
```
        float hour = Hour();
        bool isShown = me.HasControl && (carrying != null || hour >= 0f);
        if (corner.gameObject.activeSelf != isShown) corner.gameObject.SetActive(isShown);
        together.Show(isShown && carrying != null ? carrying.Together : "");
        if (!isShown) return;
```

Assets/Scripts/Hud.cs

OLD
```
        ShowTime(hour);
        ShowThings();
    }
```
NEW
```
        ShowTime(hour);
        ShowThings();
        ShowHands();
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
```

Assets/Scripts/Hud.cs

OLD
```
            string name = carrying.NameIn(i);
            bool isHeld
```
NEW
```
            slots[i].Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            string name = carrying.NameIn(i);
            bool isHeld
```

Assets/Scripts/Hud.cs

OLD
```
            inCase.Show(name == "" ? "suitcase" : name, () => name == "" ? HudThings.Suitcase() : HudThings.Draw(name), false, name == "");
        }
        string words = hasThings ? carrying.Together : "";
        strip.gameObject.SetActive(words != "");
        if (words == "" || words == together.text) return;
        together.text = words;
        strip.rectTransform.sizeDelta = new Vector2(together.preferredWidth + 36f, 34f);
```
NEW
```
            inCase.Show(name == "" ? "suitcase" : name, () => name == "" ? HudThings.Suitcase() : HudThings.Draw(name), false, name == "");
        }
```

Assets/Scripts/Focus.cs

OLD
```
    Text hint;
    Image dark;
```
NEW
```
    KeyLine hint;
```

Assets/Scripts/Focus.cs

OLD
```
        hint = Paper.Write(canvas.transform, "", 24, new Vector2(0f, 190f), new Vector2(760f, 70f), TextAnchor.MiddleCenter, Paper.Sheet);
        dark = Paper.Block("Hint", canvas.transform, new Vector2(0f, 190f), new Vector2(0f, 46f), new Color(0f, 0f, 0f, 0.6f));
        dark.transform.SetSiblingIndex(hint.transform.GetSiblingIndex());
```
NEW
```
        hint = new KeyLine("Hint", canvas.transform, new Vector2(0f, 190f), 22);
```

Assets/Scripts/Focus.cs

OLD
```
        hint.text = held < FocusRules.HintAfter ? "" : words;
        dark.enabled = hint.text != "";
        dark.rectTransform.sizeDelta = new Vector2(Mathf.Min(hint.preferredWidth, 760f) + 36f, hint.preferredHeight + 18f);
```
NEW
```
        hint.Show(held < FocusRules.HintAfter ? "" : words);
```

Assets/Scripts/Focus.cs

OLD
```
using UnityEngine.Rendering;
using UnityEngine.UI;
```
NEW
```
using UnityEngine.Rendering;
```

Assets/Scripts/Carrying.cs

OLD
```
$"{who}      {Shoulders.WayDown}  {(isAbove ? "get off" : "put down")}"
```
NEW
```
$"{who}      {Shoulders.WayDown} {(isAbove ? "Get off" : "Put your friend down")}"
```

Assets/Scripts/Carrying.cs

OLD
```
$"      Look at them and press  {Keys.Cap(Do.Use)}"
```
NEW
```
$"      Look at them and press {Prompts.Key(Do.Use)}"
```

Assets/Scripts/Carrying.cs

OLD
```
$"You carry enough. {Keys.Cap(Do.Put)} puts something down."
```
NEW
```
Prompts.No($"You carry enough.      {Prompts.Key(Do.Put)} Lay something down")
```

Assets/Scripts/Carrying.cs

OLD
```
        if (thing.Words != "") Tell(thing.Words, 5f);
        else if (!hasExplained) Tell($"{Keys.Cap(Do.Put)}  put down      Hold {Keys.Cap(Do.Put)}  throw      {Keys.Cap(Do.Slot1)} {Keys.Cap(Do.Slot2)} {Keys.Cap(Do.Slot3)}  choose{(HasCase ? $"      {Keys.Cap(Do.Case)}  suitcase" : "")}", 6f);
        hasExplained |= thing.Words == "";
```
NEW
```
        if (thing.Words != "") Tell(thing.Words, 5f);
```

Assets/Scripts/Carrying.cs

OLD
```
    bool hasExplained, wasAlone;
```
NEW
```
    bool wasAlone;
```

Assets/Scripts/Shoulders.cs

OLD
```
Keys.Cap(Stage.Me == Rider ? Do.Jump : Do.Crouch)
```
NEW
```
Prompts.Key(Stage.Me == Rider ? Do.Jump : Do.Crouch)
```

Assets/Scripts/Guestbook.cs

OLD
```
    bool IsMine => State.Holder == Me;
```
NEW
```
    public bool IsMine => State.Holder == Me;
    public bool IsFriendNear
    {
        get
        {
            Vector3 to = Stage.Other.Eye.position - Stage.Me.Eye.position;
            return to.magnitude < Near && Vector3.Angle(Stage.Me.Eye.forward, to) < 40f;
        }
    }
```

Assets/Scripts/Guestbook.cs

OLD
```
        if (!IsMine) return;
        Vector3 to = Stage.Other.Eye.position - me.Eye.position;
        bool isFriendNear = to.magnitude < Near && Vector3.Angle(me.Eye.forward, to) < 40f;
```
NEW
```
        if (!IsMine) return;
```

Assets/Scripts/Guestbook.cs

OLD
```
            if (isFriendNear) Ask(
```
NEW
```
            if (IsFriendNear) Ask(
```

Assets/Scripts/Guestbook.cs

OLD
```
$"{Keys.Cap(Do.Book)}  read      Hold {Keys.Cap(Do.Book)}  give it to your friend"
```
NEW
```
$"{Prompts.Key(Do.Book)} Read      {Prompts.Key(Do.Book)} hold: Give it to your friend"
```

Assets/Scripts/Guestbook.cs

OLD
```
            (bent, lookBack) = (0f, IsMine ? Stage.Me.State.Up : 0f);
            if (isShownOpen && IsMine && State.Sheet == 0) Tell("Mouse wheel  turn the page", 4f);
```
NEW
```
            (bent, lookBack) = (0f, IsMine ? Stage.Me.State.Up : 0f);
```

Assets/Scripts/SecretNotes.cs

OLD
```
    NoteSlip Mine => State.Slips[Me];
```
NEW
```
    NoteSlip Mine => State.Slips[Me];
    // One that can be looked at again.
    public bool HasNote => Mine.Number > 0 && !isOpen;
```

Assets/Scripts/SecretNotes.cs

OLD
```
        foot = Paper.Write(paper, "", 19, new Vector2(0f, -Size.y / 2f + 28f), new Vector2(Size.x - 50f, 28f), TextAnchor.MiddleCenter, Paper.Red);
```
NEW
```
        foot = new KeyLine("Foot", paper, new Vector2(0f, -Size.y / 2f + 28f), 19);
```

Assets/Scripts/SecretNotes.cs

OLD
```
        foot.text = (slip.End == NoteEnd.Open ? "Only for you.      " : "") + $"{Keys.Cap(Do.Note)}  put away";
```
NEW
```
        foot.Show((slip.End == NoteEnd.Open ? "Only for you.      " : "") + $"{Prompts.Key(Do.Note)} Put away");
```

Assets/Scripts/SecretNotes.cs

OLD
```
$"{Keys.Cap(Do.Note)}  look at the note again"
```
NEW
```
$"{Prompts.Key(Do.Note)} Look at the note again"
```

Assets/Scripts/SecretNotes.cs

OLD
```
    Text words, foot;
```
NEW
```
    Text words;
    KeyLine foot;
```

Assets/Scripts/Arrive.cs

OLD
```
        string Cap(Do what) => global::Keys.Cap(what);
        string walk = global::Keys.IsPad ? Cap(Do.Forward) : $"{Cap(Do.Forward)} {Cap(Do.Left)} {Cap(Do.Back)} {Cap(Do.Right)}";
        Keys.text = $"{walk}  walk      {Cap(Do.Run)}  run      {Cap(Do.Jump)}  jump      {Cap(Do.Crouch)}  crouch      {Cap(Do.Use)}  use      {Cap(Do.Focus)}  focus".ToUpper();
        Color color = Keys.color;
        for (float t = 0f; t < 9f; t += Time.deltaTime)
        {
            color.a = Mathf.Clamp01(Mathf.Min(t, 9f - t));
            Keys.color = color;
            yield return null;
        }
        Keys.text = "";
```
NEW
```
        string K(Do what) => Prompts.Key(what);
        var line = new KeyLine("All keys", Keys.transform, Vector2.zero, 18);
        for (float t = 0f; t < 12f; t += Time.deltaTime)
        {
            line.Show($"{K(Do.Forward)}{K(Do.Left)}{K(Do.Back)}{K(Do.Right)} Walk      {K(Do.Run)} Run      {K(Do.Jump)} Jump      {K(Do.Crouch)} Crouch      {K(Do.Use)} Use      {K(Do.Focus)} Focus");
            yield return null;
        }
        line.Show("");
```

Assets/Scripts/Door.cs

OLD
```
"Locked."
```
NEW
```
Prompts.No("Locked.")
```

Assets/Scripts/ShutDoor.cs

OLD
```
tried < 2.5f ? Answer :
```
NEW
```
tried < 2.5f ? Prompts.No(Answer) :
```

Assets/Scripts/BathGame.cs

OLD
```
"It needs somebody stronger"
```
NEW
```
Prompts.Other("Only the big one can pull this")
```

Assets/Scripts/ChairGame.cs

OLD
```
"Your friend sits there"
```
NEW
```
Prompts.No("Your friend sits there")
```

Assets/Scripts/ClockGame.cs

OLD
```
State.Holder < 0 ? "Hang on it" : "";
```
NEW
```
State.Holder >= 0 ? "" : Me == Thin ? "Hang on it" : Prompts.Other("Only the tall one can hang on it");
```

Assets/Scripts/ClockGame.cs

OLD
```
"Pull the chain. R."
```
NEW
```
$"Your friend hangs there. {Prompts.Key(Do.Tug)} Pull the chain"
```

Assets/Scripts/BentGame.cs

OLD
```
"That was not your friend. Pull back. R."
```
NEW
```
$"That was not your friend. {Prompts.Key(Do.Tug)} Pull back"
```

Assets/Scripts/GalleryGame.cs

OLD
```
"Too high to hang it"
```
NEW
```
Prompts.Other("Only the tall one can hang it")
```

Assets/Scripts/GalleryGame.cs

OLD
```
"Somebody taller has to hold it up"
```
NEW
```
Prompts.Other("Only the tall one can hold this up")
```

Assets/Scripts/ShrinkingGame.cs

OLD
```
"It does not move for you"
```
NEW
```
Prompts.Other("Only the big one can push this")
```

Assets/Scripts/ArchedGame.cs

OLD
```
State.Lifter >= 0 && Me == Thin ? "Reach into the drain" : "";
```
NEW
```
State.Lifter < 0 ? "" : Me == Thin ? "Reach into the drain" : Prompts.Other("Only thin arms fit in there");
```

Assets/Scripts/ArchedGame.cs

OLD
```
"Too heavy"
```
NEW
```
Prompts.Other("Only the big one can lift this")
```

Assets/Scripts/CellarRules.cs

OLD
```
"Somebody is in the way"
```
NEW
```
Prompts.No("Somebody is in the way")
```

Assets/Scripts/CellarRules.cs

OLD
```
"Too heavy"
```
NEW
```
Prompts.Other("Only the big one can push this")
```

Assets/Scripts/CellarRules.cs

OLD
```
"Get down first"
```
NEW
```
Prompts.No("Get down first")
```

Assets/Scripts/CellarRules.cs

OLD
```
"Locked."
```
NEW
```
Prompts.No("Locked.")
```

Assets/Scripts/CellarRules.cs

OLD
```
"Not on a chain"
```
NEW
```
Prompts.No("Not on a chain")
```

Assets/Scripts/BelowGame.cs

OLD
```
    public string Prompt(BelowUse use) => BelowLook.See(State, use, Me, Stage.Me.transform.position, IsAlone).words;
```
NEW
```
    public string Prompt(BelowUse use)
    {
        (string words, bool can) = BelowLook.See(State, use, Me, Stage.Me.transform.position, IsAlone);
        return can || words == "" || Prompts.IsRefusal(words) ? words : Prompts.No(words);
    }
```

Assets/Scripts/BelowState.cs

OLD
```
("Too heavy", isAlone)
```
NEW
```
isAlone ? ("Let the big one hold it", true) : (Prompts.Other("Only the big one can open this"), false)
```

Assets/Scripts/BelowState.cs

OLD
```
("Too high", false)
```
NEW
```
(Prompts.Other("Only the tall one can reach it"), false)
```

Assets/Scripts/DinnerTable.cs

OLD
```
"Too heavy for you"
```
NEW
```
Prompts.Other("Only the big one can push this")
```

Assets/Scripts/DinnerTable.cs

OLD
```
        DinnerWish.Sit => "Sit down",
```
NEW
```
        DinnerWish.Sit => State.Step == DinnerStep.Puzzle && Stage.Me.Physique.IsStrong ? $"Sit down      {Prompts.Key(Do.Crouch)} Crouch first: Tip the chair" : "Sit down",
```

Assets/Scripts/Dinner.cs

OLD
```
"The big one, crouching:  E  on a chair tips it over"
```
NEW
```
$"The big one: {Prompts.Key(Do.Crouch)} Crouch at a chair, then {Prompts.Key(Do.Use)} Tip it over"
```

Assets/Scripts/Dinner.cs

OLD
```
"Space:  first on a chair, then on the table"
```
NEW
```
$"{Prompts.Key(Do.Jump)} Jump on a chair, then on the table"
```

Assets/Scripts/Dinner.cs

OLD
```
"You can stand up and leave the table"
```
NEW
```
$"{Prompts.Key(Do.Forward)} Stand up and leave the table"
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
? "Too high" : "Rusted. Needs somebody strong"
```
NEW
```
? Prompts.Other("Only the tall one can reach this bolt") : Prompts.Other("Rusted. Only the big one can slide it")
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
State.IsGateOpen ? "The other door is yours" : "First the gate"
```
NEW
```
Prompts.No(State.IsGateOpen ? "The other door is yours" : "First the gate")
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
$"{Keys.Cap(Do.Use)}  get up"
```
NEW
```
$"{Prompts.Key(Do.Use)} Get up"
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
Tell("Wave back", 0.1f)
```
NEW
```
Tell($"{Prompts.Key(Do.Use)} Wave back", 0.1f)
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
return "1 / 2  photos";
```
NEW
```
return $"{Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot2)} Look through all the photos";
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
            (helpedStep, waited) = (now, 0f);
            if (State.Holder == Me && helped < 0)
            {
                helped = 0;
                Tell("Click  flash      1 / 2  photos", 7f);
            }
```
NEW
```
            (helpedStep, waited) = (now, 0f);
```

Assets/Scripts/Ending/EscapeGame.cs

OLD
```
    int helped = -1, helpedStep;
```
NEW
```
    int helpedStep;

    public bool HasCamera => State.Holder == Me;
```

Assets/Scripts/Ending/PipCamera.cs

OLD
```
        Keyboard keys = Keyboard.current;
        int way = wheel < 0f || keys.digit2Key.wasPressedThisFrame || Keys.Down(Do.NextPage) ? 1 : wheel > 0f || keys.digit1Key.wasPressedThisFrame || Keys.Down(Do.LastPage) ? -1 : 0;
```
NEW
```
        int way = wheel < 0f || Keys.Down(Do.Slot2) || Keys.Down(Do.NextPage) ? 1 : wheel > 0f || Keys.Down(Do.Slot1) || Keys.Down(Do.LastPage) ? -1 : 0;
```
