using System.Collections;
using UnityEngine;

// From six to midnight: what the host, the friends and the castle say while the two walk around. Where the rooms are is up to Moving.
public class Evening : Teller, IHinted
{
    const int Talks = 5, FalseFrom = 22, TugFrom = 23;
    static float Still = 50f, LampEvery = 4f, TalkRest = 15f, SlowAfter = 75f, VisitShort = 40f, VisitLong = 75f;
    const float Moved = 0.7f, Taut = Chain.Length - 0.12f, Discussing = 2f, Beside = 1.15f, FarAway = 3.5f, ShyAfter = 0.5f, StaredAt = 12f, VisitLasts = 30f, Loud = 0.8f, NobodySpeaks = 16f;

    public Moving Castle;
    static readonly Vector3 Inside = new Vector3(0f, 0f, -1.4f);

    bool isDiscussed, isCold, isRefused;
    int stains;
    float silentUntil, stillFor, tautFor, restUntil, slowFor;
    Chats chats;
    bool isChatting, wasSlammed;
    int chatRoom, chatHour, lastRoom = -1, wasSolved;
    readonly Vector3[] stoodAt = new Vector3[2];
    int pulls;

    // The hours, on both computers.
    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);
    public override Transform StartsAt => Starts[0];

    public string HintNow
    {
        get
        {
            bool isInHall = Now.Room == Ring.Hall;
            if (Now.IsOver || Now.Room == Ring.Dining) return "";
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Every hall door leads to the great hall now. Run to the big red doors";
            if (Now.Needed == 0) return "Dinner is at midnight, behind the big red doors in the great hall";
            if (CastleRules.IsTableSet(Now)) return isInHall ? "The table is set. Wait at the big red doors, there the clock hurries" : "The table is set. Follow the flames that lean, to the big red doors in the great hall";
            int left = Now.Needed - CastleRules.Lit(Now);
            return $"Dinner is at midnight, behind the big red doors in the great hall. {left} more {(left == 1 ? "room" : "rooms")} to solve";
        }
    }

    CastleState Now => Castle.State;
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && !RoomTalk.IsBusy && Now.Struck < Ring.Midnight;
    // Not while he stands there, and not while something waits behind a door.
    bool MayChat => IsCalm && Time.time > restUntil && !State.IsHostHere && Now.Port < 0 && !Castle.IsAtTable;

    public override void Begin()
    {
        for (int hour = Ring.Evening + 1; hour <= Ring.Midnight; hour++)
        {
            int to = hour;
            Tune.Button($"Time/Castle/{hour - 12} o'clock", () => Castle.SetClock(to), this);
        }
        Tune.Text("Time/Castle/Clock", () => $"{Now.Clock - 12f:0.00}", this);
        Tune.Button("Time/Castle/The host turns up", () => StartCoroutine(Visit()), this);
        Tune.Slider("Castle/Lamps go out after standing still (s)", () => Still, v => Still = v, 5f, 300f);
        Tune.Slider("Castle/Next lamp after (s)", () => LampEvery, v => LampEvery = v, 0.5f, 30f);
        Tune.Slider("Castle/Friends are quiet for (s)", () => TalkRest, v => TalkRest = v, 1f, 120f);
        Tune.Slider("Castle/Friends find you slow after (s)", () => SlowAfter, v => SlowAfter = v, 5f, 300f);
        Tune.Slider("Castle/The host turns up after (s)", () => VisitShort, v => VisitShort = v, 2f, 300f);
        Tune.Slider("Castle/or at most after (s)", () => VisitLong, v => VisitLong = v, 2f, 300f);
        TuneHost();
        State = new StoryState { Chapter = Chapter.Tied, MouthStops = 1f, IsTied = true };
        isTelling = true;
        quietSince = Time.time;
        Castle.Opened += SeeNook;
        Castle.Lifted += SeeRug;
        Chain.Tugged += _ => pulls++;
        RoomTalk.Wanted += Room;
        RoomTalk.Warned += Warn;
        RoomTalk.Happened += Remember;
        (chats, wasSolved) = (new Chats(Now), CastleRules.Count(Now.Solved));
        Castle.Begin();
        StartCoroutine(Hours());
        StartCoroutine(SetTable());
        StartCoroutine(Friends());
        StartCoroutine(FalseVoice());
        StartCoroutine(Visits());
        StartCoroutine(ThirdTug());
    }

    void OnDestroy()
    {
        RoomTalk.Wanted -= Room;
        RoomTalk.Warned -= Warn;
        RoomTalk.Happened -= Remember;
    }

    // The games of the rooms have their own lines.
    void Room(string group)
    {
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Say(group, 0f);
    }

    void Warn(string group)
    {
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Interrupt();
        quietSince = Time.time;
        Say(group, 0f);
    }

    protected override void Watch()
    {
        State.Step = Now.Struck;
        if (Now.IsOver) return;
        StandStill();
        Discuss();
        LookBack();
        Chat();
    }

    // ---- What they say about the two

    void Remember(string what) => chats.Ask(what != "failed" ? what : chats.IsSaid("failed1") ? "failed2" : "failed1", Time.time, 2f, 25f);

    void LookBack()
    {
        float now = Time.time;
        if (Now.Port < 0 && Now.Room != lastRoom)
        {
            (lastRoom, slowFor) = (Now.Room, 0f);
            chats.Enter(Now.Room, now);
        }
        int solved = CastleRules.Count(Now.Solved);
        if (solved > wasSolved)
        {
            (wasSolved, slowFor) = (solved, 0f);
            chats.Ask(solved >= Now.Needed ? "solved3" : solved == 1 ? "solved1" : "solved2", now, 3f, 30f);
        }
        if (Now.Port < 0 && Castle.IsPuzzling) slowFor += Time.deltaTime;
        if (slowFor > SlowAfter)
        {
            slowFor = 0f;
            chats.Ask(chats.IsSaid("slow1") ? "slow2" : "slow1", now, 0f, 40f, Now.Room);
        }
        if (Now.IsSlammed && !wasSlammed) chats.Ask("slam", now, 1.5f, 10f);
        wasSlammed = Now.IsSlammed;
        if (Players.Exists(p => Talk.Loudness(p.Who) > Loud)) chats.Ask("loud", now, 1.2f, 10f);
    }

    void Chat()
    {
        if (isChatting)
        {
            // Whoever speaks gets to the end of the sentence, but what it was about is over.
            if (IsQuiet || Now.Room != chatRoom || Now.Struck != chatHour || Now.Nook != Nook.None || State.IsHostHere || RoomTalk.IsBusy) StopChat();
            return;
        }
        // First they have to find out that the wall talks.
        if (Now.Talks == 0 || !MayChat || !(chats.Next(Time.time, Now.Room) is string group)) return;
        (isChatting, chatRoom, chatHour) = (true, Now.Room, Now.Struck);
        Say("castle." + group, 0f);
    }

    void StopChat()
    {
        Interrupt();
        (isChatting, restUntil) = (false, Time.time + TalkRest);
    }

    // ---- The clock

    IEnumerator Hours()
    {
        int told = Now.Struck;
        while (true)
        {
            yield return new WaitUntil(() => Now.Struck > told);
            told = Now.Struck;
            // The strokes and the silence last long enough.
            if (told == Ring.Midnight) Session.Prepare("Dinner");
            if (told == Ring.Midnight) break;
            silentUntil = Mathf.Max(silentUntil, Time.time + (told - 12) * Moving.Stroke + 3f);
            yield return new WaitForSeconds((told - 12) * Moving.Stroke + 0.6f);
            // First the stone, then he.
            for (float t = 0f; t < 4f && Now.Hour < told; t += Time.deltaTime) yield return null;
            if (Castle.IsAtTable) continue;
            yield return Quiet();
            Say($"castle.hour{told}", 0.7f);
        }
        Interrupt();
        Say("castle.midnight", 1.2f);
        // Nobody waits for the last stroke with the soup in front of them.
        for (float t = 0f; t < Moving.UntilTwelfth && !Castle.IsAtTable; t += Time.deltaTime) yield return null;
        End(Castle.AreBothAtTable());
    }

    IEnumerator SetTable()
    {
        yield return new WaitUntil(() => Now.Needed > 0 && CastleRules.IsTableSet(Now) && IsCalm);
        if (!CastleRules.IsServed(Now)) Say("castle.set", 1.5f);
    }

    void End(bool isOnTime)
    {
        // The others stop, this goes on.
        Hush();
        (Now.WereLate, Now.IsOver, State.IsHostHere) = (!isOnTime, true, false);
        StartCoroutine(isOnTime ? Leave(2.5f) : LateCatch.Here.Fetch());
        if (!isOnTime) StartCoroutine(Serve());
    }

    // While he looks for somebody who hides.
    IEnumerator Serve()
    {
        yield return new WaitUntil(() => LateCatch.Here.State.Phase == CatchPhase.Searches);
        Say("castle.served", 1.8f);
    }

    IEnumerator Leave(float after)
    {
        yield return new WaitForSeconds(after);
        Session.Go("Dinner");
    }

    // ---- The friends in the walls

    IEnumerator Friends()
    {
        for (int talk = Now.Talks + 1; talk <= Talks; talk++)
        {
            int rooms = talk + 1;
            yield return new WaitUntil(() => CastleRules.Count(Now.Visited) >= rooms && Now.Room != Ring.Hall);
            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => MayChat);
            restUntil = float.MaxValue;
            Say($"castle.vent{talk}", 0.7f);
            Now.Talks = talk;
            yield return Quiet();
            if (talk == 3) yield return Squats();
            restUntil = Time.time + TalkRest;
        }
    }

    IEnumerator Squats()
    {
        yield return new WaitForSeconds(2f);
        Say("castle.count", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(0.9f);
        Say("castle.three", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(1.6f);
        Say("castle.right", 0f);
        yield return Quiet();
    }

    // He practises. It is only wrong in the end of every sentence.
    IEnumerator FalseVoice()
    {
        float here = 0f;
        while (here < 4f)
        {
            here = Now.Struck >= FalseFrom && CastleRules.IsPlaceForFalseVoice(Now) && IsCalm ? here + Time.deltaTime : 0f;
            yield return null;
        }
        (int room, int hour) = (Now.Room, Now.Hour);
        (Now.HasCalled, Now.Mouth) = (true, Mouth.Door);
        Say("castle.false", 2.5f);
        for (float t = 0f; t < 40f && Now.Room == room && Now.Hour == hour && Now.Nook != Nook.Vent; t += Time.deltaTime) yield return null;
        Interrupt();
        if (Now.Nook == Nook.Vent)
        {
            yield return new WaitForSeconds(2f);
            yield return Quiet();
            Now.Mouth = Mouth.Far;
            Say("castle.real", 0f);
            silentUntil = Mathf.Max(silentUntil, Time.time + 30f);
        }
        yield return Quiet();
        Now.Mouth = Mouth.Near;
    }

    // ---- What they do

    void SeeNook(Nook nook)
    {
        switch (nook)
        {
            case Nook.Wall when !isRefused:
                isRefused = true;
                StartCoroutine(SayAfter("castle.empty", 0.9f));
                break;
            case Nook.Table:
                StartCoroutine(SayAfter("castle.occupied", 2.4f));
                break;
            case Nook.Pyjamas:
                StartCoroutine(SayAfter("castle.pyjamas", 2.2f));
                break;
            case Nook.Pillows:
                StartCoroutine(SayAfter("castle.pillows", 3.6f));
                break;
        }
    }

    void SeeRug(LiftRug rug)
    {
        if (rug.Below == Under.Hatch) StartCoroutine(SayAfter("castle.hatch", 1.9f));
        if (rug.Below != Under.Stain || ++stains > 2) return;
        // Only the body of the computer says what it thinks of that.
        Speaker who = stains == 1 ? Speaker.Nerd : Speaker.Driver;
        if (NetStage.Now.Partner.enabled && NetStage.Now.Other.Who == who) StartCoroutine(SayAfter($"castle.stain{stains}", 1.3f));
    }

    // Somebody else may be talking; a remark that comes too late is not made.
    IEnumerator SayAfter(string group, float wait)
    {
        yield return new WaitForSeconds(wait);
        for (float t = 0f; t < 3f && !IsQuiet; t += Time.deltaTime) yield return null;
        if (IsQuiet) Say(group, 0f);
    }

    void StandStill()
    {
        bool isMoved = Castle.IsAtTable || Castle.IsPuzzling || Now.Port >= 0;
        for (int i = 0; i < 2; i++) isMoved |= (Players[i].transform.position - stoodAt[i]).sqrMagnitude > Moved * Moved;
        stillFor += Time.deltaTime;
        if (isMoved)
        {
            for (int i = 0; i < 2; i++) stoodAt[i] = Players[i].transform.position;
            (stillFor, Now.LampsOut) = (0f, 0);
            return;
        }
        if (stillFor < Still) return;
        // One stays on.
        Now.LampsOut = Mathf.Min(1 + (int)((stillFor - Still) / LampEvery), Castle.Here.Lamps.Length - 1);
        if (isCold || Now.LampsOut < 2 || !IsCalm) return;
        isCold = true;
        Say("castle.cold", 0f);
    }

    void Discuss()
    {
        if (isDiscussed) return;
        bool isTaut = Vector3.Distance(Players[0].transform.position, Players[1].transform.position) > Taut && Players[0].Speed.magnitude < 0.6f && Players[1].Speed.magnitude < 0.6f;
        tautFor = isTaut ? tautFor + Time.deltaTime : 0f;
        if (tautFor < Discussing || !IsCalm) return;
        isDiscussed = true;
        Say("castle.discuss", 0.8f);
    }

    // They stand together with a slack chain, and somebody pulls.
    IEnumerator ThirdTug()
    {
        float still = 0f;
        while (still < 2.5f)
        {
            bool isIt = Now.Struck >= TugFrom && IsCalm && Now.Port < 0 && !Castle.IsAtTable && Vector3.Distance(Players[0].transform.position, Players[1].transform.position) < Beside
                && Players[0].Speed.magnitude < 0.2f && Players[1].Speed.magnitude < 0.2f;
            still = isIt ? still + Time.deltaTime : 0f;
            yield return null;
        }
        Now.FeltTug = true;
        silentUntil = Mathf.Max(silentUntil, Time.time + NobodySpeaks);
        State.Tugs++;
        yield return new WaitForSeconds(0.5f);
        int before = pulls;
        for (float t = 0f; t < 14f && pulls == before; t += Time.deltaTime) yield return null;
        if (pulls == before) yield break;
        // It answers.
        yield return new WaitForSeconds(1.4f);
        State.Tugs++;
    }

    // ---- The host turns up

    IEnumerator Visits()
    {
        while (true)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(VisitShort, VisitLong));
            yield return Visit();
        }
    }

    // He stands at a door where nobody looked, comes closer when nobody looks, and is gone when they look again.
    IEnumerator Visit()
    {
        if (State.IsHostHere) yield break;
        Vector3? place = null;
        while (place == null)
        {
            yield return new WaitForSeconds(0.5f);
            if (IsCalm && Now.Port < 0 && !Castle.IsAtTable) place = Unwatched();
        }
        int room = Now.Room;
        State.HostAt = place.Value;
        State.HostTurn = TurnTo(Nearest(place.Value).transform.position);
        State.IsHostHere = true;
        Creep(true);
        float seen = 0f;
        for (float t = 0f; Now.Room == room; t += Time.deltaTime)
        {
            bool isSeen = Sight.IsSeen(Players, State.HostAt);
            if (isSeen) seen += Time.deltaTime;
            else if (seen > ShyAfter || t > VisitLasts || Now.Port >= 0) break;
            if (seen > StaredAt)
            {
                State.Blinks++;
                yield return new WaitForSeconds(SurelyBlack);
                break;
            }
            yield return null;
        }
        Creep(false);
        State.IsHostHere = false;
    }

    Vector3? Unwatched()
    {
        int port = UnityEngine.Random.Range(0, CastleRules.Ports(Now.Room));
        Vector3? place = Sight.Floor(Castle.PortOf(Now.Room, port).TransformPoint(Inside));
        if (place == null || Sight.IsSeen(Players, place.Value)) return null;
        foreach (Player player in Players) if (Vector3.Distance(player.transform.position, place.Value) < FarAway) return null;
        return place;
    }
}
