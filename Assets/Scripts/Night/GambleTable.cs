using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public enum GambleStep : byte { Open, Laid, Picked, Runs, Points, Shows }

// Of the pit boss: nothing is wrong, he hears the demon come, or the demon is in the room.
public enum GambleFear : byte { None, Hears, Here }

[Serializable]
public class GambleState
{
    public int Night = -1;
    // Only goes up tonight: every outcome follows from it.
    public int Round;
    // What the group won here tonight, less than 0 when it lost.
    public int Net;
    public bool IsShut;
    public GambleStep Step;
    public GambleGame Game;
    public int Stake, Pick = -1;
    // Of the last round: what came on top of the stake, or what was lost below 0.
    public int Gain;
    // Who is on turn, -1 for nobody yet; and who got a card, a bit for every body.
    public int Turn = -1, Cards;
    // Whose house chip is the stake, -1 for coins.
    public int Chip = -1;
    public GambleFear Fear;
    // Where the demon comes from, on the floor of the room.
    public Vector3 From;
    // What he says, and how many lines that makes.
    public int Said, Says;
}

public enum GambleWish : byte { Lay, Pick, Spin, Chip }

[Serializable]
public struct GambleAsk
{
    public GambleWish What;
    public GambleGame Game;
    public int Which;
}

// The long table of the gambling room: one dealer, so one round at a time, and everybody in the room plays along with it. Every step can be done by anybody, so nobody who leaves holds it up.
// The coins are paid when it cannot be undone any more. GambleShow lets it be seen.
[DefaultExecutionOrder(28)]
public class GambleTable : Post<GambleState, GambleAsk>, IHandled, IKept
{
    // Handles: four stakes for every game, and then what can be chosen.
    public const int Stakes = 4, Choices = 12, Wheel = 21, Chip = 22, Everything = 3;
    public static readonly int[] Amounts = { 1, 5, 10 };
    // Seconds: how long a stake lies there while nobody chooses, and how long he waits for a finger at a skull.
    const float Lies = 16f, Waits = 14f;
    // Of the throw until the bones lie still, and until it counts; of the wheel; and of the skulls: before the first change.
    public const float Thrown = 2.4f, ThrowLong = 3f, SpinLong = 6.4f, Shown = 2.2f, LeavesLong = 0.25f;
    // He has a look at a house chip before anything goes on.
    public const float Inspects = 4.6f;
    const float ShowsLong = 4.2f, SkullsLater = 1.4f;
    const float HoldLong = 1f, Reach = 4.2f, Remarks = 15f, AloneAfter = 5f, FearStays = 2.5f, FarOff = 4f, Long = 60f;

    public int Number;
    // Where the demon is close enough to be heard: the doors that he can come through.
    public Transform Middle;

    readonly HourCries cries = new HourCries();
    GambleWords words;
    float held, lastHeld = float.NegativeInfinity, untilRemark, alone, calm, since, sinceRound = Long;
    // What the stake took from the night that was kept.
    // Seconds after the house closed, and how long he looks.
    public const float RingsAt = 1.4f;
    const float LooksLong = 20f;
    bool rings;
    int key = -1, round = -1, caught = -1, visitors, visitNet, losses, taken;
    bool wasNear;

    // Seconds since the step and since the round began, on this computer. They stand still while he holds his breath.
    public float Since => since;
    public float SinceRound => sinceRound;
    public uint Seed => Night.Now.State.Seed;
    public int LastSum { get { (int one, int other) = GambleRules.Last(Seed, State.Round); return one + other; } }
    public static bool IsNight => Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon && !LastDay.Now.IsUnderway;
    public bool IsInspecting => State.Chip >= 0 && State.Step == GambleStep.Laid && since < Inspects;
    // False for a guest who did not hear the host yet.
    public bool IsKnown => KnowsAll;
    // The room hangs in the castle tonight.
    public bool IsThere => NightRing.IsThere(Night.Now.State.Order, Number);
    public bool IsPlaying => IsNight && !State.IsShut && State.Fear == GambleFear.None;
    // How long he looks at you before he lifts a skull: never the same.
    public float Teases => State.Game == GambleGame.Skulls ? 0.4f + EventRules.Mixed((uint)State.Round + 5) % 17 / 10f : 0f;
    public float LaterFor => State.Game == GambleGame.Skulls ? SkullsLater + Teases : 0f;
    // The wrong skull: he laughs at whoever pointed.
    public bool IsMocked => State.Step == GambleStep.Shows && State.Game == GambleGame.Skulls && State.Gain <= 0;
    // Nobody may read what the skulls still have to tell.
    public bool IsTold => State.Step != GambleStep.Shows || State.Game != GambleGame.Skulls || since > Teases + SkullsLater;

    protected override string Line => "gambling";
    public string KeptName => "Gambling";

    void Awake() => words = new GambleWords(Environment.TickCount);
    void Start() => Night.Now.Rang += Rung;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Night.Now != null) Night.Now.Rang -= Rung;
    }

    // ---- For who goes on with this night later: a round that was not over is lost, or leaving would be a way to dodge it

    bool IsGoing => State.Step is GambleStep.Runs or GambleStep.Points;
    int Pending => IsGoing && State.Chip < 0 ? State.Stake : 0;
    string Words => $"{State.Night} {State.Round + (State.Step >= GambleStep.Runs ? 1 : 0)} {State.Net - Pending}";

    // The purse that is kept with it has paid the stake.
    public string Keep()
    {
        taken = Pending;
        return Words;
    }

    public void GiveBack(string kept)
    {
        int[] of = Array.ConvertAll(kept.Split(' '), int.Parse);
        State = new GambleState { Night = of[0], Round = of[1], Net = of[2], IsShut = of[2] >= GambleRules.Ceiling };
        Changed();
    }

    // ---- What can be touched

    public static int StakeHandle(GambleGame game, int which) => (int)game * Stakes + which;
    public static int PickHandle(GambleGame game, int which) => Choices + (int)game * 3 + which;

    public int AmountOf(int which) => which == Everything ? Night.Now.State.Money : Amounts[which];
    public int ProfitOf(int pick) => GambleRules.Capped(GambleRules.Profit(State.Game, pick, State.Stake, LastSum), State.Net);

    public string PromptOf(int handle)
    {
        if (!IsPlaying || IsInspecting) return "";
        if (handle == Chip) return State.Step <= GambleStep.Picked && State.Chip < 0 && Visitors.HasChip(Me) ? "Lay the house chip: this spin is on the house" : "";
        GambleGame game = (GambleGame)(handle < Choices ? handle / Stakes : handle == Wheel ? 2 : (handle - Choices) / 3);
        bool isMine = State.Step is GambleStep.Laid or GambleStep.Picked && State.Game == game;
        if (handle < Choices)
        {
            if (State.Step > GambleStep.Picked) return "";
            int which = handle % Stakes, amount = AmountOf(which);
            if (amount == 0) return Prompts.No("The purse is empty");
            if (amount > Night.Now.State.Money) return Prompts.No($"You only have {Purse.Coins(Night.Now.State.Money)}");
            return which == Everything ? $"Bet everything: {Purse.Coins(amount)}" : $"Bet {Purse.Coins(amount)}";
        }
        if (handle == Wheel) return isMine && State.Step == GambleStep.Picked ? State.Chip >= 0 ? "Spin the wheel, on the house" : "Spin the wheel" : isMine ? Prompts.No("Choose meat, bone or eye first") : "";
        int pick = (handle - Choices) % 3;
        if (game == GambleGame.Skulls) return isMine ? "Watch the eye" : State.Step == GambleStep.Points ? "It is under this one" : "";
        if (!isMine) return State.Step <= GambleStep.Picked ? Prompts.No("Lay your coins first") : "";
        if (game == GambleGame.Bones && sinceRound < Thrown) return "";
        if (ProfitOf(pick) < 1) return Prompts.No("It would win you nothing. Bet more");
        string what = game == GambleGame.Bones ? pick == GambleRules.Higher ? "Higher" : "Lower" : pick == GambleRules.Red ? "Meat" : pick == GambleRules.Bone ? "Bone" : "The eye";
        return $"{what}: wins {ProfitOf(pick)}";
    }

    public bool IsHeldAt(int handle) => handle < Choices && handle % Stakes == Everything && !Prompts.IsRefusal(PromptOf(handle)) && PromptOf(handle) != "";

    // As long as it is held this comes again and again.
    public void Use(int handle)
    {
        string prompt = PromptOf(handle);
        if (prompt == "" || Prompts.IsRefusal(prompt)) return;
        if (handle < Choices && handle % Stakes == Everything)
        {
            held = Time.time - lastHeld < Player.PushAgain * 1.6f ? held + Time.time - lastHeld : 0f;
            lastHeld = Time.time;
            if (held < HoldLong) return;
            // Once, until he lets go.
            held = float.NegativeInfinity;
        }
        if (handle < Choices) Ask(new GambleAsk { What = GambleWish.Lay, Game = (GambleGame)(handle / Stakes), Which = handle % Stakes });
        else if (handle == Chip) Ask(new GambleAsk { What = GambleWish.Chip, Game = GambleGame.Wheel });
        else if (handle == Wheel) Ask(new GambleAsk { What = GambleWish.Spin, Game = GambleGame.Wheel });
        else Ask(new GambleAsk { What = GambleWish.Pick, Game = (GambleGame)((handle - Choices) / 3), Which = (handle - Choices) % 3 });
    }

    public void LetGo(int handle) => lastHeld = float.NegativeInfinity;

    // ---- Where it is decided

    protected override void Judge(GambleAsk ask, int body)
    {
        if (!IsPlaying || IsInspecting || !Chores.CanWork(body) || !IsAt(body, Reach)) return;
        bool isMine = State.Step is GambleStep.Laid or GambleStep.Picked && State.Game == ask.Game;
        switch (ask.What)
        {
            case GambleWish.Lay when State.Step <= GambleStep.Picked && ask.Which >= 0 && ask.Which < Stakes: Lay(ask, body); break;
            case GambleWish.Chip when State.Step <= GambleStep.Picked && State.Chip < 0 && Visitors.HasChip(body): LayChip(body); break;
            case GambleWish.Pick when ask.Game == GambleGame.Skulls && isMine: Commit(); break;
            case GambleWish.Pick when ask.Game == GambleGame.Skulls && State.Step == GambleStep.Points:
                State.Pick = ask.Which;
                Settle();
                break;
            case GambleWish.Pick when isMine && ask.Game != GambleGame.Skulls && ProfitOf(ask.Which) > 0:
                if (ask.Game == GambleGame.Bones && sinceRound < Thrown) return;
                State.Pick = ask.Which;
                if (ask.Game == GambleGame.Bones) Commit();
                else Go(GambleStep.Picked);
                break;
            case GambleWish.Spin when isMine && State.Step == GambleStep.Picked: Commit(); break;
            default: return;
        }
        State.Turn = body;
        Changed();
    }

    void Lay(GambleAsk ask, int body)
    {
        int amount = AmountOf(ask.Which), money = Night.Now.State.Money;
        if (amount < 1 || amount > money) return;
        (State.Game, State.Stake, State.Pick, State.Chip) = (ask.Game, amount, -1, -1);
        Go(GambleStep.Laid);
        untilRemark = Remarks;
        if (ask.Which == Everything) Say(GambleWords.Mood.Everything);
        else if (Night.Now.State.Lives[body] == 1) Remark(GambleWords.Mood.LastLife, 70);
        else if (visitNet == 0 && losses == 0 && State.Turn < 0) Remark(GambleWords.Mood.Sits, 100);
        else if (amount >= 10 || amount * 2 >= money) Remark(GambleWords.Mood.Big, 60);
        else Remark(GambleWords.Mood.Small, 35);
    }

    void LayChip(int body)
    {
        (State.Game, State.Stake, State.Pick, State.Chip) = (GambleGame.Wheel, GambleRules.ChipWorth, -1, body);
        Go(GambleStep.Laid);
        untilRemark = Remarks;
        Say(GambleWords.Mood.Chip);
    }

    // Nothing can be taken back any more.
    void Commit()
    {
        if (State.Chip >= 0 ? !Visitors.Now.SpendChip(State.Chip) : !Night.Now.Pay(State.Stake))
        {
            Go(GambleStep.Open);
            return;
        }
        Go(GambleStep.Runs);
        taken = -NightSave.Amend(Night.Now.State.GameSeed, -Pending, KeptName, Words);
        Remark(GambleWords.Mood.NoMore, 45);
    }

    void Settle()
    {
        bool isWon = State.Pick >= 0 && GambleRules.Wins(State.Game, Seed, State.Round, State.Pick, State.Stake, LastSum);
        State.Gain = isWon ? ProfitOf(State.Pick) : State.Chip >= 0 ? 0 : -State.Stake;
        if (isWon) Night.Now.Win(State.Chip >= 0 ? 0 : State.Stake, State.Gain);
        (State.Net, visitNet, losses) = (State.Net + State.Gain, visitNet + State.Gain, isWon ? 0 : losses + 1);
        Go(GambleStep.Shows);
        if (isWon) NightSave.Amend(Night.Now.State.GameSeed, taken + State.Gain, KeptName, Words);
    }

    void Go(GambleStep step)
    {
        State.Step = step;
        if (step == GambleStep.Open) (State.Stake, State.Pick, State.Chip) = (0, -1, -1);
        Changed();
    }

    static float RunsFor(GambleGame game, int stake) => game == GambleGame.Bones ? ThrowLong : game == GambleGame.Wheel ? SpinLong : Shown + LeavesLong + GambleRules.Swaps(stake) * GambleRules.SwapTime(stake);

    void Decide(float delta)
    {
        // A night that is played again goes on where it was.
        if (State.Night < Night.Now.State.Number)
        {
            State = new GambleState { Night = Night.Now.State.Number, Said = State.Said };
            Changed();
        }
        if (!IsNight)
        {
            if (IsGoing) Settle();
            if (State.Step == GambleStep.Shows) CloseRound();
            else if (State.Step != GambleStep.Open) Go(GambleStep.Open);
            return;
        }
        if (!IsThere) return;
        words.Advance(delta);
        Watch(delta);
        Listen(delta);
        if (State.Fear != GambleFear.None) return;
        CatchLight();
        Ring();
        switch (State.Step)
        {
            case GambleStep.Laid or GambleStep.Picked when since > Lies: Go(GambleStep.Open); break;
            case GambleStep.Runs when since > RunsFor(State.Game, State.Stake):
                if (State.Game == GambleGame.Skulls) Go(GambleStep.Points);
                else Settle();
                break;
            case GambleStep.Points when since > Waits: Settle(); break;
            case GambleStep.Shows when since > ShowsLong + LaterFor: Next(); break;
        }
    }

    // Whoever won too much: he rings, and the demon comes to look behind the door for so many seconds.
    void Ring()
    {
        if (!rings || since < RingsAt) return;
        rings = false;
        int port = Enumerable.Range(0, House.Ports(Number)).First(p => House.Now.Behind(Number, p, out _) >= 0), behind = House.Now.Behind(Number, port, out int own);
        Hunter.Now.Lure(House.Now.PortOf(behind, own), LooksLong);
    }

    // Who looks at him in the dark with goggles or a torch gets to hear it, once in every round.
    void CatchLight()
    {
        if (State.Step != GambleStep.Runs || State.Game != GambleGame.Skulls || caught == State.Round) return;
        if (since < Shown + (GambleRules.DarkAfter(State.Stake) + 0.5f) * GambleRules.SwapTime(State.Stake)) return;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (!Crew.Now.IsPlaying(body) || Crew.Now.At(body).Room != Number) continue;
            bool isLit = Tools.Now.IsLit(body);
            if (!isLit && !Tools.Now.IsWearing(body)) continue;
            caught = State.Round;
            Say(isLit ? GambleWords.Mood.Torch : GambleWords.Mood.Goggles);
            return;
        }
    }

    // He has eaten or paid.
    void Next()
    {
        int gain = State.Gain;
        bool isChip = State.Chip >= 0, isMocked = IsMocked;
        CloseRound();
        untilRemark = Remarks;
        if (State.IsShut) Say(GambleWords.Mood.Ceiling);
        else if (isChip) Say(gain > 0 ? GambleWords.Mood.ChipPaid : GambleWords.Mood.ChipLost);
        else if (isMocked) Say(GambleWords.Mood.Mocks);
        else if (gain > 0) Remark(GambleWords.Mood.Wins, 65);
        else Remark(losses >= 3 ? GambleWords.Mood.Row : GambleWords.Mood.Loses, 55);
    }

    void CloseRound()
    {
        State.Round++;
        rings = State.IsShut = State.Net >= GambleRules.Ceiling;
        Go(GambleStep.Open);
    }

    // ---- Who is here

    bool IsAt(int body, float reach)
    {
        RoomSpot at = Crew.Now.At(body);
        if (Crew.Now.IsGone(body) || at.Room != Number) return false;
        Vector3 off = at.At - House.Now.Rooms[Number].transform.InverseTransformPoint(Middle.position);
        return new Vector2(off.x, off.z).magnitude < reach;
    }

    void Watch(float delta)
    {
        int here = 0;
        bool isNear = false;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (!Crew.Now.IsPlaying(body) || Crew.Now.IsGone(body) || Crew.Now.At(body).Room != Number) continue;
            here |= 1 << body;
            isNear |= IsAt(body, FarOff);
        }
        if (State.Turn >= 0 && (here >> State.Turn & 1) == 0) (State.Turn, visitNet) = (-1, here == 0 ? visitNet : 0);
        if (here != 0 && visitors == 0)
        {
            (visitNet, losses, untilRemark, alone) = (0, 0, Remarks, -1f);
            if (State.Fear == GambleFear.None) Remark(State.IsShut ? GambleWords.Mood.Closed : GambleWords.Mood.Enters, 100);
        }
        else if (here == 0 && visitors != 0) alone = 0f;
        // Whoever comes in later gets a card too.
        if ((State.Cards | here) != State.Cards && !State.IsShut || here == 0 && State.Cards != 0)
        {
            State.Cards = here == 0 ? 0 : State.Cards | here;
            Changed();
        }
        // On his way to the door with more than he came with.
        if (wasNear && !isNear && here != 0 && visitNet > 0 && State.Step == GambleStep.Open && !State.IsShut)
        {
            Remark(GambleWords.Mood.Walks, 100);
            visitNet = 0;
        }
        (visitors, wasNear) = (here, isNear);
        if (alone >= 0f && here == 0 && (alone += delta) > AloneAfter)
        {
            alone = -1f;
            Remark(GambleWords.Mood.Alone, 100);
        }
        if (here == 0 || State.Fear != GambleFear.None || State.Step != GambleStep.Open || (untilRemark -= delta) > 0f) return;
        untilRemark = Remarks * 2.5f;
        Remark(State.IsShut ? GambleWords.Mood.Closed : GambleWords.Mood.Waits, 100);
    }

    // ---- What he hears

    void Listen(float delta)
    {
        GambleFear now = GambleFear.None;
        Vector3 from = State.From;
        Transform room = House.Now.Rooms[Number].transform;
        if (Hunter.Now.IsAbout)
        {
            RoomSpot him = Hunter.Now.Where;
            if (him.Room == Number) (now, from) = (GambleFear.Here, him.At);
            // He knows it as soon as only one door is between them.
            else for (int port = 0; port < House.Ports(Number); port++) if (House.Now.Behind(Number, port, out _) == him.Room) (now, from) = (GambleFear.Hears, House.Now.PortOf(Number, port).At);
        }
        calm = now == GambleFear.None ? calm + delta : 0f;
        NightState night = Night.Now.State;
        int hour = cries.Step(delta, night.Left, true, night.Phase == NightPhase.Demon);
        if (now == GambleFear.None && calm < FearStays) return;
        if (now == State.Fear)
        {
            if (now == GambleFear.Here) State.From = from;
            else if (hour > 0 && now == GambleFear.None && visitors != 0) Remark(GambleWords.Mood.Scream, 100);
            return;
        }
        GambleFear before = State.Fear;
        (State.Fear, State.From) = (now, from);
        Changed();
        if (visitors == 0) return;
        if (now == GambleFear.Hears && before == GambleFear.None) Say(GambleWords.Mood.Hears);
        else if (now == GambleFear.None) Say(GambleWords.Mood.After);
    }

    void Rung()
    {
        if (Decides && IsNight && State.Fear == GambleFear.None && visitors != 0) Remark(GambleWords.Mood.Bell, 100);
    }

    void Say(GambleWords.Mood mood) => Speak(words.Say(mood));

    void Remark(GambleWords.Mood mood, int often)
    {
        int line = words.Remark(mood, often);
        if (line >= 0) Speak(line);
    }

    void Speak(int line)
    {
        (State.Said, State.Says) = (State.Said + 1, line);
        Changed();
    }

    // ---- Every computer

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        // Somebody who comes in late sees everything lie as it lies.
        if (round < 0 && KnowsAll) (round, key, since) = (State.Round, KeyOf(), Long);
        // Also before he decides: a stake that has just been laid must not be judged by the time before it.
        TimeStep();
        if (Decides) Decide(delta);
        TimeStep();
        if (round != State.Round) (round, sinceRound) = (State.Round, 0f);
        // What is in the air still comes down; everything that waits for somebody waits for as long as he does.
        bool isHeld = State.Fear != GambleFear.None && State.Step is not (GambleStep.Runs or GambleStep.Shows);
        if (!isHeld) since += delta;
        sinceRound += delta;
    }

    void TimeStep()
    {
        if (key != KeyOf()) (key, since) = (KeyOf(), 0f);
    }

    int KeyOf() => HashCode.Combine(State.Night, State.Round, State.Step, State.IsShut, State.Game, State.Stake, State.Step == GambleStep.Picked ? State.Pick : 0, State.Chip);
}
