using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public struct VisitorAsk { public int Pick; }

// Somebody knocks on the door of the bedroom while everybody is home. See VisitorRules.
[DefaultExecutionOrder(29)]
public class Visitors : Post<VisitorState, VisitorAsk>, IHandled, IKept
{
    // Off: nobody ever knocks, and nothing else in the game changes.
    public const bool IsOn = true;

    const float Personal = 0.75f, Unseen = 3.5f, Sight = 62f, RunsFrom = 3.4f, NearCandle = 9f, BigHead = 2f, Grows = 1.5f, TellsEvery = 45f, HearsTo = 14f, KnowEvery = 1f;

    public static Visitors Now { get; private set; }

    // By the scene builder, in the bedroom. Place: where a visitor stands, with his face to the room.
    public Transform Teller, Photographer, Shoes, Place;
    public Collider[] CardSolids;
    public Collider Solid;
    public VisitorPhoto Photo;

    TellerBody teller;
    PhotographerBody photographer;
    VisitorStep shown;
    float since, sincePick = 99f, unseen, untilKnow;
    int shoes = -1, told, picked = -1, counted, draws, spared;
    readonly float[] grown = new float[Crew.Most], untilTold = { TellsEvery, TellsEvery, TellsEvery, TellsEvery };
    VisitorBook book = new VisitorBook();
    public VisitorBook Book => book;
    bool isHeard, wasSeen;

    protected override string Line => "visitors";

    static int Room => Night.Now.Bedroom;
    static bool IsHome => Night.Now.State.Phase == NightPhase.Home;
    static bool IsOut => Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon;

    // ---- What the rest of the game asks

    public static bool IsKnocking => Now != null && Now.State.Step == VisitorStep.Knocks;
    // The door is open for him, or about to be shut behind him: no night begins, and nobody goes out.
    public static bool HoldsDoor => Now != null && Now.State.Step >= VisitorStep.Enters;
    // The card that somebody has tonight.
    public static VisitorCard CardOf(int body) => Now != null && body >= 0 && AreOn ? (VisitorCard)Now.State.Held[body] : VisitorCard.None;
    static bool AreOn => Now.State.CardNight == Night.Now.State.Number && IsOut;
    public static bool IsFeather(int body) => CardOf(body) == VisitorCard.Feather;
    public static bool Quacks(Player player) => CardOf(Array.IndexOf(Crew.Now.Bodies, player)) == VisitorCard.Duck;

    public static bool IsDark(int body)
    {
        if (CardOf(body) != VisitorCard.Candle || !Hunter.Now.IsAbout) return false;
        RoomSpot him = Hunter.Now.Where, at = Crew.Now.At(body);
        return him.Room == at.Room && (him.At - at.At).sqrMagnitude < NearCandle * NearCandle;
    }

    // Small, beside what only you can.
    public static string Mine
    {
        get
        {
            VisitorCard card = CardOf(Crew.Now.Me);
            string chip = IsOut && HasChip(Crew.Now.Me) ? Words(VisitorCard.Chip) : "";
            if (card is VisitorCard.None or VisitorCard.Chip) return chip;
            return chip == "" ? Words(card) : $"{Words(card)}. You also have a house chip";
        }
    }
    static string Words(VisitorCard card) => $"{VisitorRules.NameOf(card)}: {VisitorRules.Does(card)}";

    public static bool HasChip(int body) => Now != null && VisitorState.Has(Now.State.Chips, body);

    // How large his head is now. Never on his own screen, only in a mirror: his eyes stay where they are.
    public static float HeadOf(int body) => Now == null ? 1f : Mathf.Lerp(1f, BigHead, Mathf.SmoothStep(0f, 1f, Now.grown[body]));

    // Only where it is decided. Gone from the kept night too, or leaving would give it back.
    public bool SpendChip(int body)
    {
        if (!HasChip(body)) return false;
        book.Of(Session.PersonOf(body)).HasChip = false;
        Know();
        Changed();
        NightSave.Amend(Night.Now.State.GameSeed, 0, KeptName, Keep());
        return true;
    }

    // For the words at the beginning of a night.
    public static string Tonight
    {
        get
        {
            var lines = new List<string>();
            foreach (int body in Crew.Now.Playing) if (CardOf(body) is VisitorCard card and not VisitorCard.None) lines.Add(body == Me ? $"You: {VisitorRules.Does(card)}" : $"{NetPlayer.NameOf(body)} {VisitorRules.Others(card)} tonight");
            // Two beside each other: four below each other come too low.
            string words = "";
            for (int i = 0; i < lines.Count; i++) words += (i % 2 == 0 ? "\n" : "   ·   ") + lines[i];
            return words == "" ? "" : $"<size=17><color=#a98bd0>{words}</color></size>";
        }
    }

    // Whoever opens or shuts the door of the bedroom now does it for the visitor. Only where it is decided.
    public static bool Takes(int room, int port)
    {
        if (!IsKnocking && !HoldsDoor || room != Room || port != Night.Now.DoorOut) return false;
        if (IsKnocking) Now.LetIn(false);
        return true;
    }

    // ---- Begin and end

    void Awake()
    {
        Now = this;
        (teller, photographer) = (new TellerBody(Teller), new PhotographerBody(Photographer));
        foreach (Transform one in new[] { Teller, Photographer, Shoes }) one.gameObject.SetActive(false);
        Solid.enabled = false;
    }

    void Start()
    {
        foreach (Transform one in new[] { Teller, Photographer, Shoes }) House.Mark(one, Room);
        Tune.Button("Visitors/Nobody", () => Send(VisitorKind.Nobody), this);
        Tune.Button("Visitors/Fortune teller", () => Send(VisitorKind.Teller), this);
        Tune.Button("Visitors/Photographer", () => Send(VisitorKind.Photographer), this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    public string KeptName => "Visitors";

    // Whoever is still here knocks again when the game goes on.
    public string Keep()
    {
        var kept = new VisitorKept { State = JsonUtility.FromJson<VisitorState>(JsonUtility.ToJson(State)), Book = book };
        VisitorRules.Undo(kept.State);
        return JsonUtility.ToJson(kept);
    }

    public void GiveBack(string words)
    {
        var kept = JsonUtility.FromJson<VisitorKept>(words);
        (State, book) = (kept.State, kept.Book);
        Changed();
    }

    // ---- Cards

    bool CanChoose => State.Kind == VisitorKind.Teller && State.Step == VisitorStep.Stands && shown == State.Step && draws == State.Draws && State.Pick < 0 && since > VisitorRules.Deals;

    public string PromptOf(int handle) => !CanChoose || State.Cards[handle] < 0 ? "" : State.Chosen == Me ? "Turn this card" : Prompts.No($"{NetPlayer.NameOf(State.Chosen)} draws. Tell them which one!");
    public bool IsHeldAt(int handle) => false;
    public void LetGo(int handle) { }

    public void Use(int handle)
    {
        if (CanChoose && State.Cards[handle] >= 0 && State.Chosen == Me) Ask(new VisitorAsk { Pick = handle });
    }

    // ---- Where it is decided

    protected override void Judge(VisitorAsk ask, int body)
    {
        if (CanChoose && body == State.Chosen && ask.Pick is >= 0 and < 3 && State.Cards[ask.Pick] >= 0) Choose(ask.Pick);
    }

    void Choose(int which)
    {
        VisitorRules.Give(State, book, Session.PersonOf(State.Chosen), which);
        Changed();
        // At once: whoever leaves now does not draw again.
        Night.Now.Keep();
    }

    void Go(VisitorStep step)
    {
        State.Step = step;
        Changed();
    }

    // For the trials and the tuning: this evening it is this one.
    public void Send(VisitorKind kind)
    {
        if (!Decides || !IsHome || LastDay.Now.IsOn || State.Step > VisitorStep.Waits) return;
        VisitorRules.Begin(State, book, Night.Now.State.Number, kind);
        Know();
        Go(VisitorStep.Knocks);
    }

    static bool IsThere(int body) => body >= 0 && Crew.Now.IsPlaying(body) && Night.Now.IsLoose(body) && Crew.Now.At(body).Room == Room;

    static int Somebody() => Somebody(_ => true);

    static int Somebody(Predicate<int> may)
    {
        var here = new List<int>();
        foreach (int body in Crew.Now.Playing) if (IsThere(body) && may(body)) here.Add(body);
        return here.Count == 0 ? -1 : here[UnityEngine.Random.Range(0, here.Count)];
    }

    void LetIn(bool isOffended)
    {
        State.IsOffended = isOffended;
        House.Now.Open(Room, Night.Now.DoorOut, true);
        // Held shut with something: then nobody gets in.
        if (!House.Now.IsDoorOpen(Room, Night.Now.DoorOut))
        {
            End();
            return;
        }
        State.Chosen = Somebody();
        Go(VisitorStep.Enters);
    }

    void End()
    {
        State.Last = State.Kind;
        Go(VisitorStep.None);
        if (IsHome) Night.Now.Keep();
    }

    void Decide()
    {
        if ((untilKnow -= Time.deltaTime) <= 0f) Know();
        DecideCard();
        DecideShoes();
        if (!IsHome || LastDay.Now.IsOn)
        {
            if (State.Step != VisitorStep.None) End();
            return;
        }
        NightState night = Night.Now.State;
        if (State.Evening != night.Number)
        {
            VisitorKind kind = IsOn ? VisitorRules.WhoComes(night.GameSeed, night.Number, State.Last, book, Crew.Now.Playing.Any(MayDraw)) : VisitorKind.None;
            VisitorRules.Begin(State, book, night.Number, kind);
            Know();
            Go(State.Kind == VisitorKind.None ? VisitorStep.None : VisitorStep.Waits);
            return;
        }
        // Since has to belong to this step.
        if (shown != State.Step || draws != State.Draws) return;
        switch (State.Step)
        {
            case VisitorStep.Waits when since > VisitorRules.First:
                Go(VisitorStep.Knocks);
                break;
            case VisitorStep.Knocks when since > VisitorRules.Breaks:
                LetIn(true);
                break;
            case VisitorStep.Enters when State.Kind == VisitorKind.Nobody:
                if (since > VisitorRules.Dark) Go(VisitorStep.Shuts);
                break;
            case VisitorStep.Enters when since > VisitorRules.Comes:
                Go(VisitorStep.Stands);
                if (State.Kind == VisitorKind.Teller) NextDraw();
                break;
            case VisitorStep.Stands when State.Kind == VisitorKind.Teller:
                DecideCards();
                break;
            case VisitorStep.Stands when since > VisitorRules.PackAt:
                Go(VisitorStep.Leaves);
                break;
            case VisitorStep.Leaves when since > VisitorRules.Goes:
                Go(VisitorStep.Shuts);
                break;
            case VisitorStep.Shuts:
                DecideDoor();
                break;
        }
    }

    static bool IsAlive(int body) => body >= 0 && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body);

    void DecideCard()
    {
        // One life more, once the night has given everybody the usual ones.
        for (int body = 0; body < Crew.Most; body++)
        {
            bool isCat = CardOf(body) == VisitorCard.Cat;
            if (isCat && !VisitorState.Has(spared, body)) Night.Now.State.Lives[body]++;
            spared = isCat ? spared | 1 << body : spared & ~(1 << body);
            if (CardOf(body) != VisitorCard.Eyes || !IsAlive(body) || Crew.Now.At(body).Room == Room || (untilTold[body] -= Time.deltaTime) > 0f) continue;
            untilTold[body] = TellsEvery * UnityEngine.Random.Range(0.8f, 1.3f);
            Hunter.Now.Noise(Crew.Now.At(body), HearsTo);
            (State.Told, State.ToldOf) = (State.Told + 1, body);
            Changed();
        }
    }

    void DecideCards()
    {
        if (State.Pick >= 0)
        {
            if (picked == State.Pick && sincePick > VisitorRules.Shows) NextDraw();
        }
        else if (!IsThere(State.Chosen))
        {
            // He draws when he comes back in time.
            State.Drew &= ~(1 << State.Chosen);
            NextDraw();
        }
        else if (since > VisitorRules.ChooseFor) ChooseAny();
    }

    void ChooseAny()
    {
        int[] lying = Array.FindAll(new[] { 0, 1, 2 }, i => State.Cards[i] >= 0);
        Choose(lying[UnityEngine.Random.Range(0, lying.Length)]);
    }

    bool MayDraw(int body) => VisitorRules.MayDraw(book, Session.PersonOf(body), Night.Now.State.Number);

    // Somebody can come in, or have another body than before.
    void Know()
    {
        untilKnow = KnowEvery;
        bool isNew = false;
        foreach (int body in Crew.Now.Playing) isNew |= VisitorRules.Know(State, book, body, Session.PersonOf(body));
        if (isNew) Changed();
    }

    void NextDraw()
    {
        int body = Somebody(who => !VisitorState.Has(State.Drew, who) && MayDraw(who));
        if (body < 0)
        {
            Go(VisitorStep.Leaves);
            return;
        }
        VisitorRules.Draw(State, book, Night.Now.State.GameSeed, body, Session.PersonOf(body));
        Changed();
    }

    void DecideDoor()
    {
        House.Now.Open(Room, Night.Now.DoorOut, false);
        bool isOpen = House.Now.IsDoorOpen(Room, Night.Now.DoorOut);
        if ((isOpen || !House.Now.DoorOf(Room, Night.Now.DoorOut).IsShut) && since < VisitorRules.GivesUp) return;
        // Somebody keeps standing in it: then it stays open, and the night begins.
        if (isOpen) House.Now.Open(Room, Night.Now.DoorOut, true);
        if (State.Kind == VisitorKind.Nobody) (State.Shoes, State.ShoesSince) = (0, State.Evening);
        if (State.Kind == VisitorKind.Photographer) State.Photos++;
        End();
    }

    void DecideShoes()
    {
        if (State.Shoes < 0) return;
        if (IsHome && Night.Now.State.Number > State.ShoesSince || LastDay.Now.IsOn)
        {
            State.Shoes = -1;
            Changed();
            return;
        }
        Vector3 at = ShoesAt(State.Shoes).at;
        bool isSeen = false;
        foreach (int body in Crew.Now.Playing)
        {
            if (!IsThere(body)) continue;
            RoomSpot spot = Crew.Now.At(body);
            Vector3 to = at - spot.At;
            isSeen |= new Vector2(to.x, to.z).sqrMagnitude < 0.8f || Mathf.Abs(Mathf.DeltaAngle(spot.Turn, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)) < Sight;
        }
        wasSeen |= isSeen;
        unseen = isSeen ? 0f : unseen + Time.deltaTime;
        if (!wasSeen || unseen < Unseen || State.Shoes >= VisitorRules.Steps) return;
        (wasSeen, unseen) = (false, 0f);
        State.Shoes++;
        Changed();
    }

    // From the door, along the left of the bed, to where somebody sleeps. There they turn to the bed.
    static readonly Vector3[] path = { new Vector3(-0.75f, 0f, -3.9f), new Vector3(-1f, 0f, -1.6f), new Vector3(-1.85f, 0f, 0.7f), new Vector3(-1.95f, 0f, 2.5f) };

    static (Vector3 at, float turn) ShoesAt(int step)
    {
        float t = step * 3f / VisitorRules.Steps;
        int i = Mathf.Min((int)t, 2);
        Vector3 along = path[i + 1] - path[i];
        return (Vector3.Lerp(path[i], path[i + 1], t - i), step == VisitorRules.Steps ? 90f : Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg + (step % 2 == 0 ? 6f : -5f));
    }

    // ---- Every computer

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        if (Decides) Decide();
        if (!isHeard && KnowsAll)
        {
            (isHeard, shown, told, shoes, picked, counted, draws) = (true, State.Step, State.Told, State.Shoes, State.Pick, State.Photos, State.Draws);
            ShowShoes();
            if (State.Photos > 0) Photo.Hang(Night.Now.State.GameSeed);
        }
        if (!isHeard) return;
        float was = since;
        (since, sincePick) = (since + delta, sincePick + delta);
        if (shown != State.Step)
        {
            VisitorStep before = shown;
            (shown, since, was) = (State.Step, 0f, -1f);
            SayStep(before);
        }
        if (draws != State.Draws)
        {
            (draws, picked, since, was) = (State.Draws, -1, 0f, -1f);
            if (State.Step == VisitorStep.Stands) SayDraw();
        }
        if (picked != State.Pick)
        {
            (picked, sincePick) = (State.Pick, 0f);
            if (picked >= 0) SayCard();
        }
        if (shoes != State.Shoes)
        {
            shoes = State.Shoes;
            ShowShoes();
            if (shoes < 0) Tell("The wet shoes are gone.", 4f);
            else if (shoes > 0) Mixer.Here.Play("Visitor wet step", Shoes.position, 0.35f);
        }
        if (told != State.Told)
        {
            told = State.Told;
            Mixer.Here.Play("Whisper beside", Crew.Now.Bodies[State.ToldOf].transform.position + Vector3.up * 2f, 0.9f);
            if (State.ToldOf == Me) Tell("A portrait tells him where you are.", 3.5f);
        }
        if (counted != State.Photos)
        {
            counted = State.Photos;
            Photo.Hang(Night.Now.State.GameSeed);
        }
        HearKnocks(was);
        ShowFigure(was, delta);
        ShowHeads(delta);
        for (int body = 0; body < Crew.Most; body++)
        {
            if (CardOf(body) != VisitorCard.Fiddlers || !IsAlive(body)) continue;
            Player runner = Crew.Now.Bodies[body];
            float loud = Mathf.InverseLerp(RunsFrom - 0.6f, RunsFrom, runner.Speed.magnitude);
            if (loud > 0f) Mixer.Here.Keep("Visitor orchestra", runner.transform, 0.5f * loud);
        }
    }

    void ShowHeads(float delta)
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            float before = grown[body];
            grown[body] = Mathf.MoveTowards(before, CardOf(body) == VisitorCard.Head ? 1f : 0f, delta / Grows);
            if (grown[body] != before && body != Me) Crew.Now.Bodies[body].GetComponentInChildren<OwnBody>(true).Gait.Walker.Head.localScale = Vector3.one * HeadOf(body);
        }
    }

    void ShowShoes()
    {
        Shoes.gameObject.SetActive(shoes >= 0);
        if (shoes < 0) return;
        (Vector3 at, float turn) = ShoesAt(shoes);
        Shoes.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
    }

    // In words what is going on, and at the end what happened.
    void SayStep(VisitorStep before)
    {
        bool isTeller = State.Kind == VisitorKind.Teller;
        switch (State.Step)
        {
            case VisitorStep.Knocks:
                Tell("Somebody knocks. \"Open up, please.\"", 6f);
                break;
            case VisitorStep.Enters when State.Kind == VisitorKind.Nobody:
                Tell(State.IsOffended ? "The door flies open. There is nobody." : "There is nobody. Only cold air that smells of a pond.", VisitorRules.Dark);
                break;
            case VisitorStep.Enters when isTeller:
                Tell(State.IsOffended ? "The fortune teller lets herself in. She is offended." : "A fortune teller. She counts you on all her fingers.", 4f);
                break;
            case VisitorStep.Enters:
                Tell(State.IsOffended ? "The photographer lets himself in. He is offended." : "A photographer. He wants all of you in one picture.", 4f);
                break;
            case VisitorStep.Leaves when isTeller && VisitorState.Has(State.Full, Me) && State.Held[Me] < 0:
                Tell("\"You have had all my cards, dear. Nobody lives that long.\"", 5f);
                break;
            case VisitorStep.Leaves when !isTeller:
                Tell("\"Lovely. All of you.\"", 3f);
                break;
            case VisitorStep.None when before == VisitorStep.Knocks:
                Tell("The knocking stops. Nothing happened.", 4f);
                break;
            case VisitorStep.None when before == VisitorStep.Shuts:
                Tell(State.Kind == VisitorKind.Nobody ? "Nobody came in. But whose wet shoes are those?" : isTeller ? Array.TrueForAll(State.Held, card => card < 0) ? "The fortune teller is gone. Nobody turned a card." : "The fortune teller is gone. The cards count for the whole next night."
                    : "The photographer is gone. His picture hangs left of the door. Count the heads.", 6f);
                break;
        }
    }

    void SayDraw() => Tell(State.Chosen == Me ? $"She points at YOU. {Prompts.Key(Do.Use)} turns one card. Listen to the others" : $"{NetPlayer.NameOf(State.Chosen)} draws. Tell them which one!", VisitorRules.ChooseFor);

    void SayCard()
    {
        var card = (VisitorCard)State.Cards[State.Pick];
        var missed = new List<string>();
        for (int i = 0; i < 3; i++) if (i != State.Pick && State.Cards[i] >= 0) missed.Add(VisitorRules.NameOf((VisitorCard)State.Cards[i]));
        string whose = State.Chosen == Me ? $"You turn {VisitorRules.NameOf(card)}: {VisitorRules.Does(card)}" : $"{NetPlayer.NameOf(State.Chosen)} turns {VisitorRules.NameOf(card)} and {VisitorRules.Others(card)} the next night";
        Tell(missed.Count == 0 ? whose : $"{whose}. Missed: {string.Join(", ", missed)}", VisitorRules.Shows);
        Mixer.Here.Play("Visitor card", teller.Tray.position, 0.8f);
    }

    Vector3 AtDoor => Place.TransformPoint(0f, 1.4f, -2f);

    void HearKnocks(float was)
    {
        if (State.Step != VisitorStep.Knocks) return;
        void At(float when, string sound, float loud, string words = "")
        {
            if (was > when || since <= when) return;
            Mixer.Here.Play(sound, AtDoor, loud).minDistance = 5f;
            if (words != "") Tell(words, 5f);
        }
        At(0f, "Visitor knocks", 0.8f);
        At(VisitorRules.Again, "Visitor knocks", 0.95f, "It knocks again. \"I can hear you breathe.\"");
        At(VisitorRules.Bangs, "Visitor bangs", 1f, "It bangs on the door. It will come in anyway.");
        At(VisitorRules.Bangs + 2.4f, "Visitor bangs", 1f);
    }

    void ShowFigure(float was, float delta)
    {
        bool isIn = State.Step is VisitorStep.Enters or VisitorStep.Stands or VisitorStep.Leaves && State.Kind != VisitorKind.Nobody, isTeller = isIn && State.Kind == VisitorKind.Teller;
        if (State.Step == VisitorStep.Enters && State.IsOffended)
        {
            if (was < 0f) Mixer.Here.Play("Great bang", AtDoor, 0.8f);
            if (since < 0.5f) House.Now.DoorOf(Room, Night.Now.DoorOut).Throw();
        }
        if (Teller.gameObject.activeSelf != isTeller) Teller.gameObject.SetActive(isTeller);
        if (Photographer.gameObject.activeSelf != (isIn && !isTeller)) Photographer.gameObject.SetActive(isIn && !isTeller);
        Solid.enabled = isIn && State.Step == VisitorStep.Stands && (Solid.enabled || IsFree());
        for (int i = 0; i < CardSolids.Length; i++) CardSolids[i].enabled = isTeller && CanChoose && State.Cards[i] >= 0;
        if (!isIn)
        {
            Photo.Rest();
            return;
        }
        // Out of the black behind the door and backwards into it again: nobody sees a back.
        bool isComing = State.Step == VisitorStep.Enters, isGoing = State.Step == VisitorStep.Leaves;
        float step = Mathf.Clamp01(isComing ? since / VisitorRules.Comes : isGoing ? since / VisitorRules.Goes : 0f), far = Mathf.SmoothStep(0f, 1f, isComing ? 1f - step : step);
        Transform room = House.Now.Rooms[Room].transform;
        Vector3 at = Place.localPosition + Vector3.back * (VisitorMoment.Way * far);
        var here = new List<Vector3>();
        foreach (int body in Crew.Now.Playing) if (IsThere(body)) here.Add(Crew.Now.Bodies[body].Eye.position);
        Vector3 middle = room.TransformPoint(at + new Vector3(0f, 1.5f, 3f));
        if (here.Count > 0)
        {
            middle = Vector3.zero;
            foreach (Vector3 eye in here) middle += eye / here.Count;
        }
        var now = new VisitorMoment { At = at, Gone = VisitorMoment.Way * far, Walks = Mathf.Sin(step * Mathf.PI), Time = Time.time, Since = since, Step = State.Step, IsOffended = State.IsOffended, Pick = picked, SincePick = sincePick, Cards = State.Cards };
        if (isTeller)
        {
            now.LooksAt = IsThere(State.Chosen) ? Crew.Now.Bodies[State.Chosen].Eye.position : middle;
            teller.Pose(now, delta);
            HearTeller(was);
            return;
        }
        // From one to the next, and for the picture into the middle of them.
        bool isAiming = State.Step == VisitorStep.Stands && since > VisitorRules.FlashAt - 3.5f || here.Count == 0;
        now.LooksAt = isAiming ? middle : here[(int)(Time.time / 1.3f) % here.Count];
        photographer.Pose(now, delta);
        HearPhotographer(was);
        if (State.Step == VisitorStep.Stands) TakePicture(was, here, middle);
        else Photo.Rest();
    }

    void TakePicture(float was, List<Vector3> heads, Vector3 middle)
    {
        int left = Mathf.CeilToInt(VisitorRules.FlashAt - since);
        if (since > VisitorRules.PoseFrom && left > 0 && left != Mathf.CeilToInt(VisitorRules.FlashAt - was)) Tell($"Stand together and pose. {left}", 1.2f);
        if (was <= VisitorRules.FlashAt && since > VisitorRules.FlashAt)
        {
            Photo.Take(photographer.Lens.position, heads, middle, IsThere(State.Chosen) ? Crew.Now.Bodies[State.Chosen] : null);
            Mixer.Here.Play("Visitor flash", photographer.Powder.position, 1f);
        }
        Photo.Glow(photographer.Powder.position, since - VisitorRules.FlashAt);
    }

    bool IsFree()
    {
        foreach (int body in Crew.Now.Playing)
        {
            Vector3 way = Crew.Now.Bodies[body].transform.position - Place.position;
            if (new Vector2(way.x, way.z).magnitude < Personal) return false;
        }
        return true;
    }

    // At these moments of a step.
    void Hear(float was, string sound, Vector3 place, float loud, params float[] moments)
    {
        foreach (float moment in moments) if (was <= moment && since > moment) Mixer.Here.Play(sound, place, loud);
    }

    void HearTeller(float was)
    {
        Vector3 head = teller.Head.position;
        if (State.Step == VisitorStep.Stands)
        {
            Hear(was, "Visitor coins", head, 0.45f, 2.4f, 5.5f, 9f);
            Hear(was, "Visitor card", teller.Tray.position, 0.6f, 0.3f, 0.6f, 0.9f);
        }
        else Hear(was, "Visitor coins", head, 0.7f, 0.1f, 0.8f, 1.5f, 2.2f, 2.8f);
        Mixer.Here.Keep("Visitor breath", teller.Head, 0.35f);
    }

    void HearPhotographer(float was)
    {
        if (State.Step == VisitorStep.Stands)
        {
            Hear(was, "Visitor leg", Photographer.position, 0.6f, 0.1f, 0.4f);
            Hear(was, "Visitor winds", photographer.Lens.position, 0.7f, 1.2f, 8f, VisitorRules.FlashAt + 1f);
        }
        else Hear(was, "Visitor leg", Photographer.position, 0.7f, 0.25f, 0.6f, 0.95f, 1.3f, 1.65f, 2f, 2.35f, 2.7f);
    }
}
