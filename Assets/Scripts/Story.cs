using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Decides what happens and when. Runs only on the machine of the network host; the others get State and show it with Stage.
public class Story : Teller
{
    // Alone with each other, before the hours begin.
    const float Last = 3.5f;
    // The friends get this long to walk into their room.
    const float FriendsWalk = 7f;
    // Free time in the hall. Whoever calls him sees him sooner.
    const float FreeTime = 18f, Soonest = 6f, Upstairs = 1.5f;
    // How long the story waits for friends who cross the hall, and for guests who look at their room.
    const float FriendsCross = 7f, LookingAround = 5f;

    // Where he suddenly stands, and from there the way through the castle. The last point of each is where he stops.
    public Transform Foot;
    public Transform[] ToClock, ToFriends, ToBedroom;
    // Back through the corridor, into the dark.
    public Transform[] Flight;
    public Door[] FlightDoors;
    // Where the two stand while they are tied, with him between them and the door.
    public Transform Bound, Binder;
    public Transform UnderBed;
    public Transform[] FriendPlaces; // inside their room, in the order of StoryLinks.Friends
    // What the friends do in the hall, in the same order: a sofa, the cases of other guests, and listening to him.
    public Transform[] AtSofa, AtCases, AtWelcome;
    public Transform HisChair; // in the bedroom
    public BoxCollider Bedroom; // a trigger, the doorway included
    public Door FriendsDoor, BedroomDoor;
    public Chapter From;

    protected override bool MayBeHeard(Speaker who)
    {
        INpc friend = StoryLinks.Friends.Find(f => f.Who == who);
        return friend == null || NpcCast.IsInTheOpen(Players, friend);
    }

    // Called once on the machine that decides, when everybody can walk.
    public override void Begin()
    {
        foreach (Chapter chapter in Enum.GetValues(typeof(Chapter))) Tune.Button($"Time/Chapters/{chapter}", () => Jump(chapter), this);
        Tune.Text("Time/Chapter", () => State.Chapter.ToString(), this);
        TuneHost();
        if (From == Chapter.Arrival) Tell(From);
        else Jump(From);
    }

    // Everything as it is when this chapter starts.
    public void Jump(Chapter chapter)
    {
        Hush();
        Transform[] before = chapter == Chapter.FriendsRoom ? ToClock : chapter == Chapter.Bedroom ? ToFriends : ToBedroom;
        Transform place = chapter <= Chapter.Upstairs ? Foot : before[before.Length - 1];
        StoryState old = State;
        State = new StoryState
        {
            Line = old.Line, Variant = old.Variant, MouthStops = 1f, Spoken = old.Spoken, Blinks = old.Blinks, Tugs = old.Tugs, Jumps = old.Jumps + 1,
            Chapter = chapter, HostAt = place.position, HostTurn = place.eulerAngles.y,
            IsHostHere = chapter > Chapter.Welcome && chapter < Chapter.End, AreFriendsShutIn = chapter > Chapter.FriendsRoom, IsTied = chapter == Chapter.End,
        };
        foreach (Door door in WayDoors) door.Lock(chapter < Chapter.Upstairs);
        FriendsDoor.Lock(State.AreFriendsShutIn);
        BedroomDoor.Lock(chapter == Chapter.End);
        for (int i = 0; i < StoryLinks.Friends.Count; i++)
        {
            INpc friend = StoryLinks.Friends[i];
            Transform start = Starts[(int)chapter];
            if (State.AreFriendsShutIn) friend.Put(FriendPlaces[i].position, FriendPlaces[i].eulerAngles.y);
            else friend.Put(start.position - start.forward * 1.2f + start.right * i, start.eulerAngles.y);
            friend.Follow(chapter == Chapter.FriendsRoom ? HostBody : null);
        }
        Tell(chapter);
    }

    // How far the music goes in each chapter.
    static readonly float[] Dreads = { 0.12f, 0.4f, 0.28f, 0.5f, 0.55f, 0.8f, 0.6f };

    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => State.IsDoorFlung ? 1f : Dreads[(int)State.Chapter];
    public override Transform StartsAt => Starts[(int)State.Chapter];

    void Tell(Chapter from)
    {
        isTelling = true;
        StartCoroutine(TellFrom(from));
    }

    IEnumerator TellFrom(Chapter from)
    {
        for (State.Chapter = from; State.Chapter < Chapter.End; State.Chapter++) yield return Play(State.Chapter);
        // They go on where they stand, so both have to be inside.
        List<Player> outside = Players.FindAll(p => !IsIn(Bedroom, p.transform.position));
        if (outside.Count > 0)
        {
            Bring(outside, Bound.position, Bound.eulerAngles.y);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        yield return new WaitForSeconds(Last);
        Session.Go("Castle");
    }

    IEnumerator Play(Chapter chapter) => chapter switch
    {
        Chapter.Arrival => Arrive(),
        Chapter.Welcome => Welcome(),
        Chapter.Upstairs => GoUpstairs(),
        Chapter.FriendsRoom => ShutFriendsIn(),
        Chapter.Bedroom => ShowBedroom(),
        Chapter.Tied => TieThem(),
        _ => throw new ArgumentOutOfRangeException(nameof(chapter)),
    };

    // The friends keep themselves busy while the players look around, and then it gets too quiet.
    IEnumerator Arrive()
    {

        Coroutine playing = StartCoroutine(PlayAround());
        for (float t = 0f; t < FreeTime && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;
        StopCoroutine(playing);
        Interrupt();
        yield return Quiet();
        State.IsHushed = true;
        yield return new WaitForSeconds(1.2f);
    }

    bool IsCalled => HasDone(Act.RangBell) || Players.Exists(p => p.transform.position.y > Foot.position.y + Upstairs);

    IEnumerator PlayAround()
    {
        Say("hall", 0.8f);
        yield return Quiet();
        yield return new WaitForSeconds(1f);
        Send(AtSofa, NpcAct.Hips, NpcAct.Lift, 6f);
        Say("sofa", 0.5f);
        yield return Until(AtSofa);
        Say("lift", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(1f);
        Send(AtCases, NpcAct.Photo, NpcAct.Hips, 3f);
        Say("cases", 0.6f);
        yield return Until(AtCases);
        Say("bell", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(0.5f);
        Send(AtCases, NpcAct.Pictures, NpcAct.Squats, 20f);
        Say("squats", 0.9f);

    }

    void Send(Transform[] places, NpcAct tourist, NpcAct bro, float seconds)
    {
        for (int i = 0; i < StoryLinks.Friends.Count; i++) StoryLinks.Friends[i].Perform(places[i], StoryLinks.Friends[i].Who == Speaker.Bro ? bro : tourist, seconds);
    }

    WaitUntil Until(Transform[] places)
    {
        float latest = Time.time + FriendsCross;
        return new WaitUntil(() => IsQuiet && (AreFriendsAt(places) || Time.time > latest));
    }

    // Everybody can walk on while he explains.
    IEnumerator Welcome()
    {
        yield return UntilUnseen(Foot.position, 2f);
        (State.HostAt, State.HostTurn, State.IsHostHere) = (Foot.position, Foot.eulerAngles.y, true);
        // Whoever does not turn around hears him behind their back.
        float seen = 0f;
        for (float t = 0f; t < 2.5f && seen < 0.5f; t += Time.deltaTime)
        {
            if (Sight.IsSeen(Players, State.HostAt)) seen += Time.deltaTime;
            yield return null;
        }
        State.IsHushed = false;
        SayAbout(Act.RangBell, 0f);
        Say("welcome", 0.2f);
        yield return Quiet();
        Send(AtWelcome, NpcAct.Hips, NpcAct.Squats, 40f);
        yield return FaceNearest();
        // He tells the rest on the way.
        Say("rules", 0.6f);
    }

    IEnumerator GoUpstairs()
    {
        foreach (Door door in WayDoors) door.Lock(false);
        foreach (INpc friend in StoryLinks.Friends) friend.Follow(HostBody);
        Say("stairs", 0.7f);
        yield return Walk(ToClock);
        yield return Quiet();
        Say("clock", 0.4f);
        yield return Quiet();
    }

    IEnumerator ShutFriendsIn()
    {
        Say("corridor", 0.8f);
        yield return Walk(ToFriends);
        yield return Quiet();
        FriendsDoor.Lock(false);
        for (int i = 0; i < StoryLinks.Friends.Count; i++) StoryLinks.Friends[i].GoInto(FriendPlaces[i].position);
        (State.Gesture, State.PointsAt) = (Gesture.Point, FriendsDoor.transform.position + Vector3.up * 1.3f);
        Say("friends", 0.3f);
        for (float t = 0f; t < FriendsWalk && !AreFriendsAt(FriendPlaces); t += Time.deltaTime)
        {
            // A guest may have shut it in the meantime.
            FriendsDoor.Open(State.HostAt);
            yield return null;
        }
        if (!AreFriendsAt(FriendPlaces)) yield return PutFriendsInside();
        yield return ShutAndLock(FriendsDoor, Vector3.Lerp(State.HostAt, ToBedroom[0].position, 0.5f));
        State.AreFriendsShutIn = true;
        yield return Quiet();
        State.Gesture = Gesture.Folded;
        // The silence after the door is a little longer than is comfortable.
        yield return new WaitForSeconds(1.2f);
        State.AreFriendsBanging = true;
        Say("banging", 0.4f);
    }

    IEnumerator PutFriendsInside()
    {
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        for (int i = 0; i < StoryLinks.Friends.Count; i++)
        {
            StoryLinks.Friends[i].Put(FriendPlaces[i].position, FriendPlaces[i].eulerAngles.y);
            StoryLinks.Friends[i].GoInto(FriendPlaces[i].position);
        }
    }

    // They still bang on their door while he walks on. In the room the players look around, and he tells them what is his.
    IEnumerator ShowBedroom()
    {
        Say("yours", 0.5f);
        yield return Walk(ToBedroom);
        yield return Gather(Bedroom, Bound);
        Session.Prepare("Castle");
        State.AreFriendsBanging = false;
        yield return Quiet();
        // Null when the door was shut already.
        Coroutine shutting = StartCoroutine(ShutAndLock(BedroomDoor));
        Say("bed", 0f);
        Say("room", 0.8f);
        yield return Quiet();
        yield return PointAt(HisChair, "chair");
        yield return FaceNearest();
        Say("look", 0.8f);
        yield return Quiet();
        yield return new WaitForSeconds(LookingAround);
        yield return Quiet();
        // Somebody can still stand in the door; from here on the next part shuts it.
        if (shutting != null) StopCoroutine(shutting);
    }

    IEnumerator TieThem()
    {
        Say("ready", 0f);
        // Null when the door was shut already.
        Coroutine shutting = StartCoroutine(ShutAndLock(BedroomDoor));
        yield return Quiet();
        State.IsHushed = true;
        yield return new WaitForSeconds(0.8f);

        // From here at most six seconds without control. He never comes closer in the picture, only in the dark.
        float heldSince = Time.time;
        Interrupt();
        State.IsHeld = true;
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        // Also whoever walked off, and both look at the door behind him.
        Bring(Players, Bound.position, Bound.eulerAngles.y);
        (State.HostAt, State.HostTurn) = (Binder.position, Binder.eulerAngles.y);
        (State.Gesture, State.IsTied) = (Gesture.Tie, true);
        yield return new WaitForSeconds(BlinkBlack + BlinkOpens - SurelyBlack);
        State.Fetched = 0;
        Say("tie", 0f);
        yield return new WaitUntil(() => IsQuiet || Time.time - heldSince > 5f);
        State.Tugs++;
        yield return new WaitForSeconds(0.5f);
        (State.IsHeld, State.IsHushed, State.Gesture) = (false, false, Gesture.Folded);

        Say("tight", 0.3f);
        Say("dinner", 0.5f);
        yield return Quiet();
        if (shutting != null) StopCoroutine(shutting);
        yield return Flee();
    }

    // The door flies open, everything is silent, and then he is gone.
    IEnumerator Flee()
    {
        State.IsHushed = true;
        foreach (Door door in FlightDoors)
        {
            door.Lock(false);
            door.Open(State.HostAt);
        }
        State.IsDoorFlung = true;
        yield return new WaitForSeconds(1f);
        State.IsHushed = false;
        yield return RunAway(Flight);
        // At the end he stands and looks, and then the candles are out.
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        State.IsHostHere = false;
        // Not on somebody who runs after him.
        for (float t = 0f; t < 2f && !BedroomDoor.Slam(); t += Time.deltaTime) yield return null;
        BedroomDoor.Lock(true);
        yield return new WaitForSeconds(1f);
        State.IsDoorFlung = false;
    }

    static bool AreFriendsAt(Transform[] places)
    {
        for (int i = 0; i < StoryLinks.Friends.Count; i++) if (Flat(StoryLinks.Friends[i].Body.position - places[i].position).magnitude > 0.6f) return false;
        return true;
    }

    // What can be seen from the eyes of the players alone.
    protected override void Watch()
    {
        if (!State.IsHostHere) return;
        foreach (Player player in Players)
        {
            if (player.Crouched < 0.6f) continue;
            Vector3 way = UnderBed.position - player.Eye.position;
            if (way.magnitude < 2.8f && Vector3.Angle(player.Eye.forward, way) < 35f) Notice(Act.LookedUnderBed);
            else if (Vector3.Distance(player.transform.position, State.HostAt) < 8f && State.Chapter < Chapter.Bedroom) Notice(Act.Crouched);
        }
    }
}
