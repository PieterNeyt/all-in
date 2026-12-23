using System.Collections;
using UnityEngine;

// From six to midnight: what the host, the friends and the castle say while the two walk around. Where the rooms are is up to Moving.
public class Evening : Teller
{
    const int Talks = 5, FalseFrom = 22, TugFrom = 23;
    static float Still = 50f, LampEvery = 4f, TalkRest = 20f, VisitShort = 40f, VisitLong = 75f;
    const float Moved = 0.7f, Taut = 1.88f, Discussing = 2f, Beside = 1.4f, FarAway = 3.5f, ShyAfter = 0.5f, StaredAt = 12f, VisitLasts = 30f;

    public Moving Castle;
    static readonly Vector3 Inside = new Vector3(0f, 0f, -1.4f);

    bool isDiscussed, isCold, isRefused;
    int stains;
    float silentUntil, stillFor, tautFor;
    readonly Vector3[] stoodAt = new Vector3[2];
    int pulls;

    // The hours, on both computers.
    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);
    public override Transform StartsAt => Starts[0];

    CastleState Now => Castle.State;
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near;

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
        Castle.Begin();
        StartCoroutine(Hours());
        StartCoroutine(Friends());
        StartCoroutine(FalseVoice());
        StartCoroutine(Visits());
        StartCoroutine(ThirdTug());
    }

    void OnDestroy() => RoomTalk.Wanted -= Room;

    // The games of the rooms have their own lines.
    void Room(string group)
    {
        if (!Now.IsOver) Say(group, 0f);
    }

    protected override void Watch()
    {
        State.Step = Now.Struck;
        if (Now.IsOver) return;
        StandStill();
        Discuss();
    }

    // ---- The clock

    IEnumerator Hours()
    {
        int told = Now.Struck;
        while (true)
        {
            yield return new WaitUntil(() => Now.Struck > told);
            told = Now.Struck;
            if (told == Ring.Midnight) break;
            yield return new WaitForSeconds((told - 12) * Moving.Stroke + 0.6f);
            // First the stone, then he.
            for (float t = 0f; t < 4f && Now.Hour < told; t += Time.deltaTime) yield return null;
            if (Castle.IsAtTable) continue;
            yield return Quiet();
            Say($"castle.hour{told}", 0.7f);
        }
        yield return new WaitForSeconds(Moving.UntilTwelfth);
        End(Castle.AreBothAtTable());
    }

    void End(bool isOnTime)
    {
        // The others stop, this goes on.
        Hush();
        (Now.WereLate, Now.IsOver, State.IsHostHere) = (!isOnTime, true, false);
        if (!isOnTime) Now.LampsOut = int.MaxValue;
        StartCoroutine(Leave(isOnTime ? 2.5f : 6f));
    }

    IEnumerator Leave(float after)
    {
        yield return new WaitForSeconds(after);
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Session.Go("Dinner");
    }

    // ---- The friends in the walls

    IEnumerator Friends()
    {
        for (int talk = 1; talk <= Talks; talk++)
        {
            int rooms = talk + 1;
            yield return new WaitUntil(() => CastleRules.Count(Now.Visited) >= rooms && Now.Room != Ring.Hall);
            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => IsCalm);
            Say($"castle.vent{talk}", 0.7f);
            yield return Quiet();
            if (talk == 3) yield return Squats();
            yield return new WaitForSeconds(TalkRest);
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
            silentUntil = Time.time + 30f;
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
        if (rug.Below == Below.Hatch) StartCoroutine(SayAfter("castle.hatch", 1.9f));
        if (rug.Below != Below.Stain || ++stains > 2) return;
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
