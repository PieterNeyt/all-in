using System;
using System.Collections;
using UnityEngine;

// From six to midnight: what the host says while the two walk around, and where he watches them from. Where the rooms are is up to Moving.
public class Evening : Teller, IHinted
{
    const int TugFrom = 23;
    static float Still = 25f, LampEvery = 4f;
    const float Moved = 0.7f, Taut = Chain.Length - 0.12f, Discussing = 2f, Beside = 1.15f, NobodySpeaks = 16f;
    // Degrees from straight ahead: what somebody really looks at, and wider than the corners of any picture.
    const float LooksAt = 32f, HalfView = 70f, Walking = 0.5f;

    public Moving Castle;


    bool isDiscussed, isCold, isRefused;
    int stains;
    float silentUntil, stillFor, tautFor;
    Watching watching;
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
            if (CastleRules.IsServed(Now)) return isInHall ? "Dinner is served. Go in through the big red doors" : "Midnight. Take the door with the candles above it, to the big red doors";
            return "Look around. Dinner is at midnight, behind the big red doors in the great hall";
        }
    }

    CastleState Now => Castle.State;
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Struck < Ring.Midnight;
    protected override bool Answers => Now.IsOver;

    public override void Begin()
    {
        for (int hour = Ring.Evening + 1; hour <= Ring.Midnight; hour++)
        {
            int to = hour;
            Tune.Button($"Time/Castle/{hour - 12} o'clock", () => Castle.SetClock(to), this);
        }
        Tune.Text("Time/Castle/Clock", () => $"{Now.Clock - 12f:0.00}", this);
        Tune.Button("Time/Castle/The host watches", () => watching.Hurry(), this);
        Tune.Text("Time/Castle/Watching", () => watching.IsHere ? $"{watching.Pose} at {watching.At}" : $"seen {watching.TimesSeen} of {watching.Times}", this);
        Tune.Slider("Castle/Lamps go out after standing still (s)", () => Still, v => Still = v, 5f, 300f);
        Tune.Slider("Castle/Next lamp after (s)", () => LampEvery, v => LampEvery = v, 0.5f, 30f);
        Tune.Slider("Castle/The host watches again after (s)", () => Watching.RestShort, v => Watching.RestShort = v, 1f, 120f);
        Tune.Slider("Castle/or at most after (s)", () => Watching.RestLong, v => Watching.RestLong = v, 6f, 120f);
        TuneHost();
        State = new StoryState { Chapter = Chapter.Tied, MouthStops = 1f, IsTied = true };
        isTelling = true;
        quietSince = Time.time;
        Castle.Opened += SeeNook;
        Castle.Lifted += SeeRug;
        Chain.Tugged += _ => pulls++;
        watching = new Watching(Environment.TickCount, Now.Watched, PlaceOf, LookAt);
        Castle.Begin();
        StartCoroutine(Hours());


        StartCoroutine(ThirdTug());
    }

    protected override void Watch()
    {
        State.Step = Now.Struck;
        if (Now.IsOver) return;
        StandStill();
        Discuss();
        LetHimWatch();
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
            // Every other hour, so that there is something else to hear as well.
            if (Castle.IsAtTable || told % 2 == 0) continue;
            yield return Quiet();
            Say($"castle.hour{told}", 0.7f);
        }
        Interrupt();
        Say("castle.midnight", 1.2f);
        // Nobody waits for the last stroke with the soup in front of them.
        for (float t = 0f; t < Moving.UntilTwelfth && !Castle.IsAtTable; t += Time.deltaTime) yield return null;
        End(Castle.AreBothAtTable());
    }

    void End(bool isOnTime)
    {
        // The others stop, this goes on.
        Hush();
        (Now.WereLate, Now.IsOver, State.IsHostHere, State.Gesture) = (!isOnTime, true, false, Gesture.Folded);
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
        bool isMoved = Castle.IsAtTable || Now.Port >= 0;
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

    // ---- The host watches

    void LetHimWatch()
    {
        bool isWalking = Players.Exists(p => p.Speed.magnitude > Walking);
        if (watching.Step(Time.deltaTime, isWalking, Now.Nook == Nook.None && Now.Struck < Ring.Midnight && !Castle.IsAtTable)) State.Blinks++;
        Now.Watched = watching.Used;
        State.IsHostHere = watching.IsHere;
        if (watching.IsHere) (State.HostAt, State.HostTurn, State.Gesture) = (watching.At, watching.Turn, watching.Pose);
    }

    Room RoomOf(HostSpot spot)
    {
        if (Castle.Here.Name == spot.Room) return Castle.Here;
        return Now.Port >= 0 && Now.Behind != Ring.Stone && Castle.Rooms[Now.Behind].Name == spot.Room ? Castle.Rooms[Now.Behind] : null;
    }

    Watching.Place? PlaceOf(HostSpot spot)
    {
        Room room = RoomOf(spot);
        if (room == null) return null;
        return new Watching.Place { At = room.transform.TransformPoint(spot.At), Turn = room.transform.eulerAngles.y + spot.Turn };
    }

    // He keeps his distance from both bodies, but what the computer sees nobody has seen.
    Watching.Look LookAt(HostSpot spot, Watching.Place place)
    {
        Vector3 face = place.At + Quaternion.Euler(0f, place.Turn, 0f) * HostPoses.FaceOf(spot.Pose);
        var look = new Watching.Look { IsHidden = true, Far = float.MaxValue, Aside = 180f, IsNextRoom = RoomOf(spot) != Castle.Here };
        foreach (Player player in Players)
        {
            look.Far = Mathf.Min(look.Far, Vector3.Distance(player.transform.position, place.At));
            if (NetStage.Now.Partner.enabled && player == NetStage.Now.Other) continue;
            look.IsSeen |= Sight.SeesFace(player.Eye, face, LooksAt);
            look.IsHidden &= !Sight.SeesFace(player.Eye, face, HalfView) && !Sight.Sees(player.Eye, place.At);
            look.Aside = Mathf.Min(look.Aside, Vector3.Angle(player.Eye.forward, face - player.Eye.position));
        }
        return look;
    }
}
