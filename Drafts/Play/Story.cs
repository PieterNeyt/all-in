using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Decides what happens and when. Runs only on the machine of the network host; the others get State and show it with Stage.
public class Story : MonoBehaviour
{
    const float HostSpeed = 1.45f, HostTurning = 150f, Closest = 1.4f, SmallestStep = 1.05f, FurthestCreep = 6f;
    const float LeftBehind = 7.5f, CaughtUp = 4.5f, DoorAhead = 3.5f, TugRest = 15f;
    // A blink of the candles: how fast it is black, for how long, and when it is surely black on every machine.
    public const float BlinkShut = 0.12f, BlinkBlack = 1.1f, BlinkOpens = 0.5f;
    const float SurelyBlack = 0.6f;

    struct Said
    {
        public int Line;
        public float Gap;
    }

    public List<Player> Players = new List<Player>();
    // Where he suddenly stands, and from there the way through the castle. The last point of each is where he stops.
    public Transform Foot;
    public Transform[] ToDining, ToFriends, ToBedroom;
    public Transform DiningDoor, Bed, UnderBed;
    public Transform[] FriendPlaces; // inside their room, in the order of StoryLinks.Friends
    public BoxCollider FriendsRoom, Bedroom; // triggers, the doorway included
    public Transform HostBody;
    // He opens these as he comes past. Locked in the scene; the doors of both bedrooms are not.
    public Door[] WayDoors;
    public Door FriendsDoor, BedroomDoor;
    public Chain Chain;
    // For testing: where everybody is when a chapter starts, in the order of Chapter.
    public Transform[] Starts;
    public Chapter From;

    [NonSerialized] public StoryState State;

    readonly Queue<Said> next = new Queue<Said>();
    readonly Queue<Act> noticed = new Queue<Act>();
    readonly HashSet<Act> known = new HashSet<Act>();
    float quietSince, unseen, patience = 2f, feltAt = float.NegativeInfinity;
    Vector3 creepsFrom;
    bool isTelling, isCreeping;

    void OnEnable()
    {
        StoryLinks.Done += Notice;
        Chain.Tugged += Feel;
    }

    void OnDisable()
    {
        StoryLinks.Done -= Notice;
        Chain.Tugged -= Feel;
    }

    // Called once on the machine that decides, when everybody can walk.
    public void Begin()
    {
        if (From == Chapter.Arrival) Tell(From);
        else Jump(From);
    }

    // Everything as it is when this chapter starts.
    public void Jump(Chapter chapter)
    {
        StopAllCoroutines();
        next.Clear();
        (isCreeping, quietSince) = (false, Time.time);
        Transform[] before = chapter == Chapter.FriendsRoom ? ToDining : chapter == Chapter.Bedroom ? ToFriends : ToBedroom;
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

    void Tell(Chapter from)
    {
        isTelling = true;
        StartCoroutine(TellFrom(from));
    }

    IEnumerator TellFrom(Chapter from)
    {
        for (State.Chapter = from; State.Chapter < Chapter.End; State.Chapter++) yield return Play(State.Chapter);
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

    // Time to look around while the friends talk. Then it gets too quiet.
    IEnumerator Arrive()
    {
        yield return new WaitForSeconds(6f);
        Say("hall", 1.8f);
        yield return Quiet();
        yield return new WaitForSeconds(4f);
        State.IsHushed = true;
        yield return new WaitForSeconds(3f);
    }

    IEnumerator Welcome()
    {
        yield return UntilUnseen(Foot.position, 14f);
        (State.HostAt, State.HostTurn, State.IsHostHere) = (Foot.position, Foot.eulerAngles.y, true);
        // He waits until somebody has found him. Whoever does not turn around hears him behind their back.
        float seen = 0f;
        for (float t = 0f; t < 6f && seen < 0.7f; t += Time.deltaTime)
        {
            if (Sight.IsSeen(Players, State.HostAt)) seen += Time.deltaTime;
            yield return null;
        }
        State.IsHushed = false;
        Creep(true);
        Say("welcome", 0.5f);
        yield return Quiet();
        Creep(false);
    }

    IEnumerator GoUpstairs()
    {
        foreach (Door door in WayDoors) door.Lock(false);
        foreach (INpc friend in StoryLinks.Friends) friend.Follow(HostBody);
        Say("stairs", 2.5f);
        yield return Walk(ToDining);
        yield return Quiet();
        yield return PointAt(DiningDoor, "dining");
    }

    IEnumerator ShutFriendsIn()
    {
        Say("corridor", 2f);
        yield return Walk(ToFriends);
        yield return Quiet();
        yield return PointAt(FriendPlaces[0], "friends");
        for (int i = 0; i < StoryLinks.Friends.Count; i++) StoryLinks.Friends[i].GoInto(FriendPlaces[i].position);
        // Whoever slips in at the last moment does not get locked in with them.
        do
        {
            FriendsDoor.Lock(false);
            yield return Until(AreFriendsAlone, "waiting");
            yield return ShutAndLock(FriendsDoor);
        }
        while (Players.Exists(p => IsIn(FriendsRoom, p.transform.position)));
        State.AreFriendsShutIn = true;
        // The silence after the door is longer than is comfortable.
        yield return new WaitForSeconds(2.6f);
        State.AreFriendsBanging = true;
        Say("banging", 1f);
        yield return Quiet();
        yield return new WaitForSeconds(1.5f);
        State.AreFriendsBanging = false;
    }

    IEnumerator ShowBedroom()
    {
        yield return Walk(ToBedroom);
        yield return Until(AreInBedroom, "waiting");
        yield return PointAt(Bed, "bed");
        Creep(true);
        yield return new WaitForSeconds(9f);
        yield return Quiet();
        Creep(false);
    }

    IEnumerator TieThem()
    {
        Say("alone", 0f);
        yield return Quiet();
        do
        {
            BedroomDoor.Lock(false);
            yield return Until(AreTogether, "together");
            yield return ShutAndLock(BedroomDoor);
        }
        while (!AreInBedroom());
        State.IsHushed = true;
        yield return new WaitForSeconds(1.6f);
        // Meanwhile somebody can have walked off.
        yield return Until(AreTogether, "together");

        // From here at most six seconds without control. He never comes closer in the picture, only in the dark.
        float heldSince = Time.time;
        next.Clear();
        State.IsHeld = true;
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        (State.HostAt, State.HostTurn) = InFront();
        (State.Gesture, State.IsTied) = (Gesture.Tie, true);
        yield return new WaitForSeconds(BlinkBlack + BlinkOpens - SurelyBlack);
        Say("tie", 0f);
        yield return new WaitUntil(() => IsQuiet || Time.time - heldSince > 5f);
        State.Tugs++;
        yield return new WaitForSeconds(0.5f);
        (State.IsHeld, State.Gesture) = (false, Gesture.Folded);

        Say("tight", 0.4f);
        Say("dinner", 1.2f);
        yield return Quiet();
        yield return UntilUnseen(State.HostAt, 24f, "stare");
        State.IsHostHere = false;
        yield return new WaitForSeconds(6f);
    }

    IEnumerator PointAt(Transform thing, string group)
    {
        (State.Gesture, State.PointsAt) = (Gesture.Point, thing.position);
        Say(group, 0.6f);
        yield return Quiet();
        State.Gesture = Gesture.Folded;
    }

    // It does not shut on somebody, and opens again when somebody steps in between.
    static IEnumerator ShutAndLock(Door door)
    {
        door.Lock(true);
        while (!door.IsShut)
        {
            door.Shut();
            yield return null;
        }
    }

    bool AreFriendsAlone()
    {
        // A guest may have shut it in the meantime.
        FriendsDoor.Open(State.HostAt);
        if (Players.Exists(p => IsIn(FriendsRoom, p.transform.position))) return false;
        for (int i = 0; i < StoryLinks.Friends.Count; i++) if (Flat(StoryLinks.Friends[i].Body.position - FriendPlaces[i].position).magnitude > 0.6f) return false;
        return true;
    }

    bool AreInBedroom() => Players.TrueForAll(p => IsIn(Bedroom, p.transform.position));

    bool AreTogether() => AreInBedroom() && Players.TrueForAll(p => Flat(p.transform.position - Players[0].transform.position).magnitude < Chain.Length);

    static bool IsIn(BoxCollider room, Vector3 place)
    {
        Vector3 at = room.transform.InverseTransformPoint(place + Vector3.up * 0.5f) - room.center, half = room.size / 2f;
        return Mathf.Abs(at.x) < half.x && Mathf.Abs(at.y) < half.y && Mathf.Abs(at.z) < half.z;
    }

    IEnumerator Until(Func<bool> isSo, string nudge)
    {
        float waited = 0f;
        while (!isSo())
        {
            waited += Time.deltaTime;
            if (waited > 9f)
            {
                waited = 0f;
                Say(nudge, 0f);
            }
            yield return null;
        }
    }

    // Until nobody looks at this place and nobody speaks. Whoever keeps staring at it gets a moment of darkness.
    IEnumerator UntilUnseen(Vector3 place, float most, string nudge = null)
    {
        float hidden = 0f;
        bool isNudged = nudge == null;
        for (float t = 0f; t < most; t += Time.deltaTime)
        {
            hidden = !IsQuiet || Sight.IsSeen(Players, place) ? 0f : hidden + Time.deltaTime;
            if (hidden > 0.4f) yield break;
            if (!isNudged && t > most / 2f)
            {
                isNudged = true;
                Say(nudge, 0f);
            }
            yield return null;
        }
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
    }

    // At one speed, without starting or stopping. Waits for whoever falls behind.
    IEnumerator Walk(Transform[] way)
    {
        var points = new List<Vector3> { State.HostAt };
        foreach (Transform point in way) points.Add(point.position);
        float length = 0f, gone = 0f, waited = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector3.Distance(points[i - 1], points[i]);
        State.IsHostWalking = true;
        while (gone < length)
        {
            float limit = State.IsHostWalking ? LeftBehind : CaughtUp;
            State.IsHostWalking = !Players.Exists(p => Vector3.Distance(p.transform.position, State.HostAt) > limit && Along(points, p.transform.position) < gone + 2f);
            if (!State.IsHostWalking)
            {
                waited += Time.deltaTime;
                if (waited > 8f)
                {
                    waited = 0f;
                    Say("waiting", 0f);
                }
                yield return null;
                continue;
            }
            gone = Mathf.Min(length, gone + HostSpeed * Time.deltaTime);
            // The corners are cut off, so he goes around them in a curve.
            float cut = Mathf.Min(0.6f, gone, length - gone);
            Vector3 place = (On(points, gone - cut) + On(points, gone) + On(points, gone + cut)) / 3f, moved = Flat(place - State.HostAt);
            if (moved.sqrMagnitude > 1e-8f) State.HostTurn = Mathf.MoveTowardsAngle(State.HostTurn, Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg, HostTurning * Time.deltaTime);
            foreach (Door door in WayDoors) if (Vector3.Distance(door.transform.position, State.HostAt) < DoorAhead) door.Open(State.HostAt);
            // Between two rooms there can be a gap in the floor.
            State.HostAt = Sight.Floor(place) ?? place;
            yield return null;
        }
        State.IsHostWalking = false;
        // Turns around on the spot, like something on a music box.
        for (float off = 180f; Mathf.Abs(off) > 1f;)
        {
            off = Mathf.DeltaAngle(State.HostTurn, TurnTo(Nearest(State.HostAt).transform.position));
            State.HostTurn += Mathf.Clamp(off, -HostTurning * Time.deltaTime, HostTurning * Time.deltaTime);
            yield return null;
        }
    }

    float TurnTo(Vector3 place) => Mathf.Atan2(place.x - State.HostAt.x, place.z - State.HostAt.z) * Mathf.Rad2Deg;

    static Vector3 On(List<Vector3> points, float at)
    {
        for (int i = 1; i < points.Count; i++)
        {
            float part = Vector3.Distance(points[i - 1], points[i]);
            if (at <= part) return Vector3.MoveTowards(points[i - 1], points[i], at);
            at -= part;
        }
        return points[points.Count - 1];
    }

    // How far along the way somebody is.
    static float Along(List<Vector3> points, Vector3 who)
    {
        float before = 0f, best = 0f, closest = float.MaxValue;
        for (int i = 1; i < points.Count; i++)
        {
            Vector3 part = points[i] - points[i - 1], way = part.normalized;
            float at = Mathf.Clamp(Vector3.Dot(who - points[i - 1], way), 0f, part.magnitude), off = Vector3.Distance(who, points[i - 1] + way * at);
            if (off < closest) (closest, best) = (off, before + at);
            before += part.magnitude;
        }
        return best;
    }

    void Update()
    {
        if (!isTelling) return;
        Speak();
        Watch();
        if (isCreeping) ComeCloser();
    }

    bool IsQuiet => next.Count == 0 && Time.time >= quietSince;

    WaitUntil Quiet() => new WaitUntil(() => IsQuiet);

    // All lines of a group, each after a pause. One voice at a time.
    void Say(string group, float gap)
    {
        foreach (int line in Lines.ByGroup(group)) next.Enqueue(new Said { Line = line, Gap = gap });
    }

    void Speak()
    {
        // What a guest did comes back later, when nobody says anything.
        if (IsQuiet && Time.time > quietSince + 1.5f && noticed.Count > 0 && State.IsHostHere && !State.IsHeld) Say(noticed.Dequeue().ToString().ToLowerInvariant(), 0f);
        if (next.Count == 0 || Time.time < quietSince + next.Peek().Gap) return;
        Said now = next.Dequeue();
        Lines.Entry entry = Lines.All[now.Line];
        (State.Line, State.Variant) = (now.Line, UnityEngine.Random.Range(0, entry.Ways));
        Line line = entry.Say(State.Variant);
        // Now and then his mouth is done before he is.
        State.MouthStops = line.Who == Speaker.Host && line.Text.Length > 30 && UnityEngine.Random.value < 0.2f ? 0.55f : 1f;
        State.Spoken++;
        quietSince = Time.time + line.Length + 0.3f;
    }

    void Notice(Act act)
    {
        if (isTelling && known.Add(act)) noticed.Enqueue(act);
    }

    // The two pull at the chain. While he ties them he pulls himself.
    void Feel(Player who)
    {
        if (!isTelling || !State.IsHostHere || State.IsHeld || Time.time - feltAt < TugRest) return;
        feltAt = Time.time;
        Say("tugged", 0f);
    }

    // What can be seen from the eyes of the players alone.
    void Watch()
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

    void Creep(bool isOn) => (isCreeping, creepsFrom, unseen) = (isOn, State.HostAt, 0f);

    // Look away and he stands closer. Not every time: what always happens is not scary.
    void ComeCloser()
    {
        unseen = Sight.IsSeen(Players, State.HostAt) ? 0f : unseen + Time.deltaTime;
        if (unseen < patience) return;
        Vector3 to = Flat(Nearest(State.HostAt).transform.position - State.HostAt);
        (State.HostTurn, unseen, patience) = (TurnTo(State.HostAt + to), 0f, UnityEngine.Random.Range(0.8f, 5f));
        float step = Mathf.Min(UnityEngine.Random.Range(1.2f, 2.4f), to.magnitude - Closest);
        if (step < SmallestStep) return;
        Vector3? place = Sight.Floor(State.HostAt + to.normalized * step);
        if (place == null || (place.Value - creepsFrom).magnitude > FurthestCreep || Sight.IsSeen(Players, place.Value) || !Sight.IsFree(State.HostAt, place.Value)) return;
        State.HostAt = place.Value;
    }

    Player Nearest(Vector3 place)
    {
        Player nearest = Players[0];
        foreach (Player player in Players) if ((player.transform.position - place).sqrMagnitude < (nearest.transform.position - place).sqrMagnitude) nearest = player;
        return nearest;
    }

    // Right in front of both of them, or as close to that as there is room.
    (Vector3, float) InFront()
    {
        Vector3 middle = Vector3.zero, ahead = Vector3.zero;
        foreach (Player player in Players) (middle, ahead) = (middle + player.transform.position / Players.Count, ahead + player.transform.forward);
        // Back to back there is no middle.
        if (ahead.magnitude < 0.2f) ahead = Players[0].transform.forward;
        foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f, 100f, -100f, 180f })
        {
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * ahead.normalized;
            Vector3? place = Sight.Floor(middle + way * 1.2f);
            if (place != null && Sight.IsFree(middle, place.Value)) return (place.Value, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg);
        }
        return (State.HostAt, State.HostTurn);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
