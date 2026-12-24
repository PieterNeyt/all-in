# Watch: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/watch/FIXES.md`

## Assets/Scripts/StoryLinks.cs

OLD
```
public enum Gesture : byte { Folded, Point, Tie }
```
NEW
```
// From Sit on it is where he watches from, see HostPoses.
public enum Gesture : byte { Folded, Point, Tie, Sit, SitOwn, Lean, PeepLeft, PeepRight, Hands, Lie, Soak, Back }
```

## Assets/Scripts/Sight.cs

OLD
```

    // Another player in between hides nobody.
```
NEW
```

    // A face behind an edge, in a chair or behind bars: only what is well before it is in the way.
    public static bool SeesFace(Transform eye, Vector3 face, float within) => Vector3.Angle(eye.forward, face - eye.position) < within
        && (!Physics.Linecast(eye.position, Vector3.MoveTowards(face, eye.position, 0.4f), out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // Another player in between hides nobody.
```

## Assets/Scripts/HostActor.cs

OLD
```
    readonly Vector3[] hands = { Folded(-1f), Folded(1f) }; // seen from the hips
```
NEW
```
    readonly Vector3[] hands = { Folded(-1f), Folded(1f) }; // seen from the hips
    readonly Quaternion[] wrists = new Quaternion[2];
```

OLD
```
    Transform mouth;
```
NEW
```
    Transform mouth;
    Vector3 posedAt; // lying down his body is not where he is
```

OLD
```
    {
        var voice = Gait.GetComponentInChildren<Voice>(true);
```
NEW
```
    {
        for (int i = 0; i < 2; i++) wrists[i] = Gait.Walker.Arms[i].End.localRotation;
        var voice = Gait.GetComponentInChildren<Voice>(true);
```

OLD
```
        bool isElsewhere = !wasHere || (state.HostAt - body.position).magnitude > (state.IsHostRunning ? 3f : 1f);
```
NEW
```
        bool isElsewhere = !wasHere || (state.HostAt - (HostPoses.IsOne(state.Gesture) ? posedAt : body.position)).magnitude > (state.IsHostRunning ? 3f : 1f);
        posedAt = isElsewhere ? state.HostAt : Vector3.Lerp(posedAt, state.HostAt, 1f - Mathf.Exp(-18f * Time.deltaTime));
```

OLD
```
        Walker walker = Gait.Walker;
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, Tilt);
```
NEW
```
        Walker walker = Gait.Walker;
        for (int i = 0; i < 2; i++) walker.Arms[i].End.localRotation = wrists[i];
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, Tilt);
        bool isPosed = HostPoses.IsOne(Story.State.Gesture);
        if (isPosed) HostPoses.Show(walker, Story.State.Gesture, posedAt, Story.State.HostTurn, walker.Head.rotation);
```

OLD
```
            if (Gait.RunsBack) continue;
```
NEW
```
            if (Gait.RunsBack || isPosed) continue;
```

## Assets/Scripts/Teller.cs

OLD
```
    protected static float HostSpeed = 1.3f, HostTurning = 150f, Closest = 1.4f, FurthestCreep = 6f, LeftBehind = 7.5f, CaughtUp = 4.5f;
```
NEW
```
    protected static float HostSpeed = 1.9f, HostTurning = 150f, Closest = 1.4f, FurthestCreep = 6f, LeftBehind = 7.5f, CaughtUp = 4.5f;
```

OLD
```

    protected void Speak()
```
NEW
```

    // Whether he says something about what the two do.
    protected virtual bool Answers => true;
    // A line of somebody who may not be heard now is not said at all.
    protected virtual bool MayBeHeard(Speaker who) => true;

    protected void Speak()
```

OLD
```
        if (IsQuiet && Time.time > quietSince + 1.5f && noticed.Count > 0 && State.IsHostHere && !State.IsHeld && !State.IsHushed)
```
NEW
```
        if (IsQuiet && Time.time > quietSince + 1.5f && noticed.Count > 0 && Answers && State.IsHostHere && !State.IsHeld && !State.IsHushed)
```

OLD
```
        next.Dequeue();
```
NEW
```
        next.Dequeue();
        if (!MayBeHeard(entry.Who)) return;
```

OLD
```
        if (!isTelling || !State.IsHostHere || State.IsHeld || State.IsHushed || State.IsHostRunning || Time.time - feltAt < TugRest) return;
```
NEW
```
        if (!isTelling || !Answers || !State.IsHostHere || State.IsHeld || State.IsHushed || State.IsHostRunning || Time.time - feltAt < TugRest) return;
```

OLD
```
        if (untilListen > 0f || !State.IsHostHere || State.IsHeld) return;
```
NEW
```
        if (untilListen > 0f || !Answers || !State.IsHostHere || State.IsHeld) return;
```

## Assets/Scripts/NpcCast.cs

OLD
```

    static NpcCast now;
```
NEW
```

    const float HeadHigh = 1.4f;

    static NpcCast now;
```

OLD
```

    // The other computer does the same with what NetWorld sends.
```
NEW
```

    // Nobody hears a friend through a wall: one of the two has to have a clear line to the head.
    public static bool IsInTheOpen(List<Player> players, INpc friend) => players.Exists(p => Sight.SeesFace(p.Eye, friend.Body.position + Vector3.up * HeadHigh, 180f));

    // The other computer does the same with what NetWorld sends.
```

OLD
```
    {
        Lines.Entry entry = Lines.All[line.Key];
```
NEW
```
    {
        if (!IsInTheOpen(Players, Array.Find(Friends, f => f.Who == line.Who))) return;
        Lines.Entry entry = Lines.All[line.Key];
```

## Assets/Scripts/Story.cs

OLD
```
    const float FreeTime = 45f, Soonest = 25f, Upstairs = 1.5f;
```
NEW
```
    const float FreeTime = 18f, Soonest = 6f, Upstairs = 1.5f;
```

OLD
```
    bool arePlaying;
```
NEW
```
    protected override bool MayBeHeard(Speaker who)
    {
        INpc friend = StoryLinks.Friends.Find(f => f.Who == who);
        return friend == null || NpcCast.IsInTheOpen(Players, friend);
    }
```

OLD
```
        arePlaying = true;
```
NEW
```
```

OLD
```
        // Everybody gets to the last squat, unless he is called.
        for (float t = 0f; (t < FreeTime || arePlaying) && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;
```
NEW
```
        for (float t = 0f; t < FreeTime && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;
```

OLD
```
        yield return Quiet();
        arePlaying = false;
```
NEW
```
```

OLD
```
        yield return FaceNearest();
        Say("rules", 0.6f);
        yield return Quiet();
```
NEW
```
        yield return FaceNearest();
        // He tells the rest on the way.
        Say("rules", 0.6f);
```

## Assets/Scripts/CastleRules.cs

OLD
```
public enum Nook { None, Wall, Table, Pyjamas, Pillows, Eye, Vent }

// Where the voices of the friends come from.
public enum Mouth { Near, Door, Far }
```
NEW
```
public enum Nook { None, Wall, Table, Pyjamas, Pillows, Eye }
```

OLD
```
    public Mouth Mouth;
    public bool HasCalled, FeltTug, IsOver, WereLate;
    // How often the friends have talked through the walls.
    public int Talks;
    // One bit for every chat they had, see Chats.
    public int Chatted;
```
NEW
```
    public bool FeltTug, IsOver, WereLate;
    // One bit for every place where the host was seen, see HostSpots.
    public ulong Watched;
```

OLD
```


    public readonly CastleState State;
```
NEW
```

    public readonly CastleState State;
```

OLD
```
    static bool IsCorridor(int room) => room == 2 || room == 4 || room == 11;
```
NEW
```
```

OLD
```


    public bool IsAtTable(bool isBeyond) => (isBeyond ? State.Behind : State.Room) == Ring.Dining;
```
NEW
```

    public bool IsAtTable(bool isBeyond) => (isBeyond ? State.Behind : State.Room) == Ring.Dining;
```

OLD
```
        State.Nook = State.Behind != Ring.Stone ? Nook.None : State.Mouth == Mouth.Door ? Nook.Vent : State.NooksMet < Order.Length ? Order[State.NooksMet] : Nook.Wall;
        if (State.Behind == Ring.Stone && State.Nook != Nook.Vent) State.NooksMet++;
```
NEW
```
        State.Nook = State.Behind != Ring.Stone ? Nook.None : State.NooksMet < Order.Length ? Order[State.NooksMet] : Nook.Wall;
        if (State.Behind == Ring.Stone) State.NooksMet++;
```

OLD
```

    // Late, in a quiet corridor, a friend calls from behind a door that leads nowhere. Once.
    public static bool IsPlaceForFalseVoice(CastleState state) => !state.HasCalled && state.Port < 0 && state.Hour >= 22 && IsCorridor(state.Room) && Behind(state.Room, ToHall, state.Hour, out _) == Ring.Stone;
```
NEW
```
```

## Assets/Scripts/Moving.cs

OLD
```


// The castle that moves, on both computers. Only the room everybody is in stands, and the one behind the door that is open; the great hall is a room like
```
NEW
```

// The castle that moves, on both computers. Only the room everybody is in stands, and the one behind the door that is open; the great hall is a room like
```

OLD
```
    AudioSource friends;
```
NEW
```
```

OLD
```


    public static string PortName(int room, int port) => room == Ring.Hall ? HallPorts[port] : PortNames[port];
```
NEW
```

    public static string PortName(int room, int port) => room == Ring.Hall ? HallPorts[port] : PortNames[port];
```

OLD
```
        (State.IsBegun, State.At, State.Turn, State.LampsOut, State.Mouth) = (false, Vector3.zero, 0f, 0, Mouth.Near);
```
NEW
```
        (State.IsBegun, State.At, State.Turn, State.LampsOut) = (false, Vector3.zero, 0f, 0);
```

OLD
```
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Rugs, State.Talks, State.Chatted);
```
NEW
```
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Rugs, State.Watched);
```

OLD
```
        int now = HashCode.Combine(HashCode.Combine(State.Room, State.Port, (State.IsOpen, State.IsSlammed), State.Nook, State.Hour, State.Struck, State.Rugs), State.LampsOut, State.Mouth, State.FeltTug, State.IsOver, (int)(State.Clock * 60f));
```
NEW
```
        int now = HashCode.Combine(HashCode.Combine(State.Room, State.Port, (State.IsOpen, State.IsSlammed), State.Nook, State.Hour, State.Struck, State.Rugs), State.LampsOut, State.FeltTug, State.IsOver, (int)(State.Clock * 60f));
```

OLD
```


    // Both in the dining hall, the threshold included.
```
NEW
```

    // Both in the dining hall, the threshold included.
```

OLD
```
        bool areNear = State.Room == Ring.Hall && CastleRules.Behind(Ring.Hall, 0, State.Hour, out _) == Ring.Friends;
        if (areNear && friends == null) friends = Mixer.Here.Loop("Breath", PortOf(Ring.Hall, 0), 0.5f);
        if (friends != null) friends.mute = !areNear;
```
NEW
```
```

## Assets/Scripts/CastleVoices.cs

OLD
```
// Puts every voice where it comes from, on both computers: a vent of the room you are in, the head of the host, or a crack.
```
NEW
```
// Puts every voice where it comes from, on both computers: the head of the host, a vent of the room you are in, or a crack.
```

OLD
```
    // From this hour on they are further away.
    const int Further = 21;

```
NEW
```
```

OLD
```
    public Transform Host, Bro, Tourist, Guest, HostHead;
```
NEW
```
    public Transform Host, Guest, HostHead;
```

OLD
```
        bool isLate = now.Struck >= Further;
        Transform near = Vent(now.Room, false), far = Vent(now.Room, true);
        Vector3 friends = now.Mouth == Mouth.Door ? BehindDoor(now) : now.Mouth == Mouth.Far || isLate ? In(far) : In(near);
        (Bro.position, Tourist.position) = (friends, friends);
```
NEW
```
```

OLD
```
        Host.position = Story.State.IsHostHere ? HostHead.position : NookRoom.IsPeep(now.Nook) ? Castle.Nook.Mouth.position : In(near);
    }

    Vector3 BehindDoor(CastleState now)
    {
        Transform port = Castle.PortOf(now.Room, CastleRules.ToHall);
        return port.position + Vector3.up * 1.5f;
```
NEW
```
        Host.position = Story.State.IsHostHere ? HostHead.position : NookRoom.IsPeep(now.Nook) ? Castle.Nook.Mouth.position : In(Vent(now.Room));
```

OLD
```
    Transform Vent(int room, bool isFar)
```
NEW
```
    Transform Vent(int room)
```

OLD
```
        float most = 0f;
```
NEW
```
        float closest = float.MaxValue;
```

OLD
```
            if (best != null && (isFar ? off <= most : off >= most)) continue;
            (best, most) = (vent, off);
```
NEW
```
            if (off < closest) (best, closest) = (vent, off);
```

## Assets/Scripts/Evening.cs

OLD
```
using System.Collections;
```
NEW
```
using System;
using System.Collections;
```

OLD
```
// From six to midnight: what the host, the friends and the castle say while the two walk around. Where the rooms are is up to Moving.
```
NEW
```
// From six to midnight: what the host says while the two walk around, and where he watches them from. Where the rooms are is up to Moving.
```

OLD
```
    const int Talks = 5, FalseFrom = 22, TugFrom = 23;
    static float Still = 25f, LampEvery = 4f, TalkRest = 15f, VisitShort = 40f, VisitLong = 75f;
    const float Moved = 0.7f, Taut = Chain.Length - 0.12f, Discussing = 2f, Beside = 1.15f, FarAway = 3.5f, ShyAfter = 0.5f, StaredAt = 12f, VisitLasts = 30f, Loud = 0.8f, NobodySpeaks = 16f;
```
NEW
```
    const int TugFrom = 23;
    static float Still = 25f, LampEvery = 4f;
    const float Moved = 0.7f, Taut = Chain.Length - 0.12f, Discussing = 2f, Beside = 1.15f, NobodySpeaks = 16f;
    // Degrees from straight ahead: what somebody really looks at, and wider than the corners of any picture.
    const float LooksAt = 32f, HalfView = 70f, Walking = 0.5f;
```

OLD
```
    static readonly Vector3 Inside = new Vector3(0f, 0f, -1.4f);
```
NEW
```
```

OLD
```
    float silentUntil, stillFor, tautFor, restUntil;
    Chats chats;
    bool isChatting, wasSlammed;
    int chatRoom, chatHour, lastRoom = -1;
```
NEW
```
    float silentUntil, stillFor, tautFor;
    Watching watching;
```

OLD
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && Now.Struck < Ring.Midnight;
    // Not while he stands there, and not while something waits behind a door.
    bool MayChat => IsCalm && Time.time > restUntil && !State.IsHostHere && Now.Port < 0 && !Castle.IsAtTable;
```
NEW
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Struck < Ring.Midnight;
    protected override bool Answers => Now.IsOver;
```

OLD
```
        Tune.Button("Time/Castle/The host turns up", () => StartCoroutine(Visit()), this);
```
NEW
```
        Tune.Button("Time/Castle/The host watches", () => watching.Hurry(), this);
        Tune.Text("Time/Castle/Watching", () => watching.IsHere ? $"{watching.Pose} at {watching.At}" : $"seen {watching.TimesSeen} of {watching.Times}", this);
```

OLD
```
        Tune.Slider("Castle/Friends are quiet for (s)", () => TalkRest, v => TalkRest = v, 1f, 120f);

        Tune.Slider("Castle/The host turns up after (s)", () => VisitShort, v => VisitShort = v, 2f, 300f);
        Tune.Slider("Castle/or at most after (s)", () => VisitLong, v => VisitLong = v, 2f, 300f);
```
NEW
```
        Tune.Slider("Castle/The host watches again after (s)", () => Watching.RestShort, v => Watching.RestShort = v, 1f, 120f);
        Tune.Slider("Castle/or at most after (s)", () => Watching.RestLong, v => Watching.RestLong = v, 6f, 120f);
```

OLD
```
        chats = new Chats(Now);
```
NEW
```
        watching = new Watching(Environment.TickCount, Now.Watched, PlaceOf, LookAt);
```

OLD
```
        StartCoroutine(Friends());
        StartCoroutine(FalseVoice());
        StartCoroutine(Visits());
```
NEW
```
```

OLD
```


    protected override void Watch()
```
NEW
```

    protected override void Watch()
```

OLD
```
        LookBack();
        Chat();
    }

    // ---- What they say about the two


    void LookBack()
    {
        float now = Time.time;
        if (Now.Port < 0 && Now.Room != lastRoom)
        {
            lastRoom = Now.Room;
            chats.Enter(Now.Room, now);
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
            if (IsQuiet || Now.Room != chatRoom || Now.Struck != chatHour || Now.Nook != Nook.None || State.IsHostHere) StopChat();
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
```
NEW
```
        LetHimWatch();
```

OLD
```


    void End(bool isOnTime)
```
NEW
```

    void End(bool isOnTime)
```

OLD
```
        (Now.WereLate, Now.IsOver, State.IsHostHere) = (!isOnTime, true, false);
```
NEW
```
        (Now.WereLate, Now.IsOver, State.IsHostHere, State.Gesture) = (!isOnTime, true, false, Gesture.Folded);
```

OLD
```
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

```
NEW
```
```

OLD
```
    // ---- The host turns up
```
NEW
```
    // ---- The host watches
```

OLD
```
    IEnumerator Visits()
```
NEW
```
    void LetHimWatch()
```

OLD
```
        while (true)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(VisitShort, VisitLong));
            yield return Visit();
        }
```
NEW
```
        bool isWalking = Players.Exists(p => p.Speed.magnitude > Walking);
        if (watching.Step(Time.deltaTime, isWalking, Now.Nook == Nook.None && Now.Struck < Ring.Midnight && !Castle.IsAtTable)) State.Blinks++;
        Now.Watched = watching.Used;
        State.IsHostHere = watching.IsHere;
        if (watching.IsHere) (State.HostAt, State.HostTurn, State.Gesture) = (watching.At, watching.Turn, watching.Pose);
```

OLD
```
    // He stands at a door where nobody looked, comes closer when nobody looks, and is gone when they look again.
    IEnumerator Visit()
```
NEW
```
    Room RoomOf(HostSpot spot)
```

OLD
```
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
```
NEW
```
        if (Castle.Here.Name == spot.Room) return Castle.Here;
        return Now.Port >= 0 && Now.Behind != Ring.Stone && Castle.Rooms[Now.Behind].Name == spot.Room ? Castle.Rooms[Now.Behind] : null;
    }

    Watching.Place? PlaceOf(HostSpot spot)
    {
        Room room = RoomOf(spot);
        if (room == null) return null;
        return new Watching.Place { At = room.transform.TransformPoint(spot.At), Turn = room.transform.eulerAngles.y + spot.Turn };
```

OLD
```
    Vector3? Unwatched()
```
NEW
```
    // He keeps his distance from both bodies, but what the computer sees nobody has seen.
    Watching.Look LookAt(HostSpot spot, Watching.Place place)
```

OLD
```
        int port = UnityEngine.Random.Range(0, CastleRules.Ports(Now.Room));
        Vector3? place = Sight.Floor(Castle.PortOf(Now.Room, port).TransformPoint(Inside));
        if (place == null || Sight.IsSeen(Players, place.Value)) return null;
        foreach (Player player in Players) if (Vector3.Distance(player.transform.position, place.Value) < FarAway) return null;
        return place;
```
NEW
```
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
```

## Assets/Editor/CastleSetup.cs

OLD
```


        // Over the old one, so that the scene keeps its number.
```
NEW
```

        // Over the old one, so that the scene keeps its number.
```

OLD
```


    // The first place from the middle outwards where nothing stands and the floor is flat. The other rooms lie at the same place, so they are not asked.
```
NEW
```

    // The first place from the middle outwards where nothing stands and the floor is flat. The other rooms lie at the same place, so they are not asked.
```

OLD
```
        Transform vented = Group("Wall with a vent");
        Fill(Put("Castle bare wall", vented));
        Put("Vent", vented).localPosition = V(0f, 1.45f, 0.03f);

```
NEW
```
```

OLD
```
        nook.Things = new[] { (Nook.Wall, wall), (Nook.Vent, vented), (Nook.Table, table), (Nook.Pyjamas, pyjamas), (Nook.Pillows, pillows), (Nook.Eye, eye) }.Select(t => new NookRoom.Thing { What = t.Item1, Root = t.Item2.gameObject }).ToArray();
```
NEW
```
        nook.Things = new[] { (Nook.Wall, wall), (Nook.Table, table), (Nook.Pyjamas, pyjamas), (Nook.Pillows, pillows), (Nook.Eye, eye) }.Select(t => new NookRoom.Thing { What = t.Item1, Root = t.Item2.gameObject }).ToArray();
```

OLD
```
        Face bro = FaceOf("4 The gym bro");
```
NEW
```
```

OLD
```
        voices.Bro = Mouth(Speaker.Bro, bro);
        voices.Tourist = Mouth(Speaker.Tourist, FaceOf("3 The tiny tourist"));
        voices.Guest = Mouth(Speaker.Guest, bro);
        faces.gameObject.SetActive(false);
```
NEW
```
        voices.Guest = Mouth(Speaker.Guest, FaceOf("4 The gym bro"));
        faces.gameObject.SetActive(false);

        var own = moving.gameObject.AddComponent<HostChair>();
        (own.Story, own.Chair) = (evening, Put("Dining hall chair", moving.transform).gameObject);
        own.Chair.SetActive(false);
```

## Assets/Resources/Parts/castle.json

OLD
```
    {"id":"castle.hour21.2","speaker":"Tourist","scene":"castle","trigger":"","text":"That is a compliment! Say thank you!","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.vent1.1","speaker":"Bro","scene":"castle","trigger":"","text":"Bro! We can hear you! The wall is talking!","variants":[]},
    {"id":"castle.vent1.2","speaker":"Tourist","scene":"castle","trigger":"","text":"The wall was talking before. It is very friendly.","variants":[]},
    {"id":"castle.vent2.1","speaker":"Bro","scene":"castle","trigger":"","text":"Our window is painted on.","variants":[]},
    {"id":"castle.vent2.2","speaker":"Tourist","scene":"castle","trigger":"","text":"It is a lovely painting. There is a man in it.","variants":[]},
    {"id":"castle.vent2.3","speaker":"Bro","scene":"castle","trigger":"","text":"There was no man, Pip.","variants":[]},
    {"id":"castle.vent3.1","speaker":"Bro","scene":"castle","trigger":"","text":"Twenty squats says there is nobody under my bed.","variants":[]},
    {"id":"castle.count.1","speaker":"Bro","scene":"castle","trigger":"","text":"One. Two.","variants":[]},
    {"id":"castle.three.1","speaker":"Host","scene":"castle","trigger":"","text":"Three.","variants":[]},
    {"id":"castle.right.1","speaker":"Bro","scene":"castle","trigger":"","text":"...Pip, that was you, right?","variants":[]},
    {"id":"castle.vent4.1","speaker":"Tourist","scene":"castle","trigger":"","text":"I looked at all my pictures. The host is in every one.","variants":[]},
    {"id":"castle.vent4.2","speaker":"Bro","scene":"castle","trigger":"","text":"Even the ones from the van?","variants":[]},
    {"id":"castle.vent4.3","speaker":"Tourist","scene":"castle","trigger":"","text":"Those too. He is waving.","variants":[]},
    {"id":"castle.vent5.1","speaker":"Bro","scene":"castle","trigger":"","text":"Hey. You are coming back for us, right?","variants":[]},
    {"id":"castle.vent5.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am asking for Pip.","variants":[]},
    {"id":"castle.room0.1","speaker":"Tourist","scene":"castle","trigger":"","text":"Is that the big hall? It sounds so empty!","variants":[]},
    {"id":"castle.room0.2","speaker":"Host","scene":"castle","trigger":"","text":"It is not.","variants":[]},
    {"id":"castle.room2.1","speaker":"Tourist","scene":"castle","trigger":"","text":"Squish, squish! Somebody washed the carpet!","variants":[]},
    {"id":"castle.room2.2","speaker":"Bro","scene":"castle","trigger":"","text":"At night? Who washes a carpet at night?","variants":[]},
    {"id":"castle.room2.3","speaker":"Tourist","scene":"castle","trigger":"","text":"Somebody with something to wash!","variants":[]},
    {"id":"castle.room3.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is that a library? Do they have my biography?","variants":[]},
    {"id":"castle.room3.2","speaker":"Tourist","scene":"castle","trigger":"","text":"Yes! It is very thin.","variants":[]},
    {"id":"castle.room3.3","speaker":"Bro","scene":"castle","trigger":"","text":"Lean, Pip. It is called lean.","variants":[]},
    {"id":"castle.room3.4","speaker":"Host","scene":"castle","trigger":"","text":"It has one chapter left.","variants":[]},
    {"id":"castle.room4.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is it getting smaller in there, or am I growing?","variants":[]},
    {"id":"castle.room4.2","speaker":"Tourist","scene":"castle","trigger":"","text":"You are in here with me. You are the same size.","variants":[]},
    {"id":"castle.room4.3","speaker":"Bro","scene":"castle","trigger":"","text":"Look again. I did push-ups.","variants":[]},
    {"id":"castle.room5.1","speaker":"Tourist","scene":"castle","trigger":"","text":"I smell thyme! And bay leaves! What a fancy bath!","variants":[]},
    {"id":"castle.room5.2","speaker":"Bro","scene":"castle","trigger":"","text":"Pip. That is not a bath. That is a recipe.","variants":[]},
    {"id":"castle.room5.3","speaker":"Tourist","scene":"castle","trigger":"","text":"Then I hope there are potatoes!","variants":[]},
```
NEW
```
```

OLD
```
    {"id":"castle.room8.1","speaker":"Tourist","scene":"castle","trigger":"","text":"What is that enormous ticking?","variants":[]},
    {"id":"castle.room8.2","speaker":"Bro","scene":"castle","trigger":"","text":"My heart. It is huge. Doctors were jealous.","variants":[]},
    {"id":"castle.room8.3","speaker":"Tourist","scene":"castle","trigger":"","text":"It sounds late.","variants":[]},
    {"id":"castle.room9.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is that the gallery? Which wall am I on?","variants":[]},
    {"id":"castle.room9.2","speaker":"Host","scene":"castle","trigger":"","text":"None yet. I am still measuring.","variants":[]},
    {"id":"castle.room9.3","speaker":"Bro","scene":"castle","trigger":"","text":"Wide, sir. Measure wide.","variants":[]},
    {"id":"castle.room11.1","speaker":"Bro","scene":"castle","trigger":"","text":"Do you smell that? That is protein.","variants":[]},
    {"id":"castle.room11.2","speaker":"Tourist","scene":"castle","trigger":"","text":"I smell candles. And a little bit of shoe.","variants":[]},
    {"id":"castle.room11.3","speaker":"Bro","scene":"castle","trigger":"","text":"Shoe is also protein.","variants":[]},

    {"id":"castle.loud.1","speaker":"Bro","scene":"castle","trigger":"","text":"Who screamed? That was really high.","variants":[]},
    {"id":"castle.loud.2","speaker":"Tourist","scene":"castle","trigger":"","text":"I thought it was you!","variants":[]},
    {"id":"castle.loud.3","speaker":"Bro","scene":"castle","trigger":"","text":"Mine are higher.","variants":[]},
    {"id":"castle.slam.1","speaker":"Bro","scene":"castle","trigger":"","text":"Easy on the doors! Some of us are hiding!","variants":[]},
    {"id":"castle.slam.2","speaker":"Tourist","scene":"castle","trigger":"","text":"From what?","variants":[]},
    {"id":"castle.slam.3","speaker":"Bro","scene":"castle","trigger":"","text":"From the doors, Pip.","variants":[]},

    {"id":"castle.false.1","speaker":"Bro","scene":"castle","trigger":"","text":"Good evening, bro. Please come in, bro.","variants":[]},
    {"id":"castle.false.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am having a pleasant time, bro.","variants":[]},
    {"id":"castle.real.1","speaker":"Bro","scene":"castle","trigger":"","text":"Bro? Who are you talking to?","variants":[]},
```
NEW
```
```
