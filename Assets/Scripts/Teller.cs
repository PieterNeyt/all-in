using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What every part of the story can do: let the host walk, speak and creep, and wait for the players. Runs only on the machine that decides;
// the others get State, and Stage and HostActor show it.
public abstract class Teller : MonoBehaviour
{
    protected static float HostSpeed = 1.9f, HostTurning = 150f, Closest = 1.4f, FurthestCreep = 6f, LeftBehind = 7.5f, CaughtUp = 4.5f;
    const float SmallestStep = 1.05f, DoorAhead = 3.5f, TugRest = 15f, ListensEvery = 0.2f, Startled = 2.5f, HeardRest = 40f, HeardLoud = 0.35f, Shouting = 0.75f;
    // How fast he runs away, and how long he waits for somebody before they are warned and brought.
    const float Fleeing = 9f, Warned = 4f, Brought = 7f;
    // A blink of the candles: how fast it is black, for how long, and when it is surely black on every machine.
    public const float BlinkShut = 0.12f, BlinkBlack = 0.45f, BlinkOpens = 0.35f;
    protected const float SurelyBlack = 0.25f;
    // Shut and open together. The parts after dinner still count on the long one.
    public virtual float BlinkLasts => 1.6f;
    // Before somebody else speaks.
    public const float Breath = 0.25f;

    struct Said
    {
        public int Line;
        public float Gap;
    }

    public List<Player> Players = new List<Player>();
    public Transform HostBody;
    // He opens these as he comes past.
    public Door[] WayDoors;
    public Chain Chain;
    // For testing: where everybody is when a piece of the story starts.
    public Transform[] Starts;

    [NonSerialized] public StoryState State;

    readonly Queue<Said> next = new Queue<Said>();
    readonly List<Act> noticed = new List<Act>();
    readonly HashSet<Act> known = new HashSet<Act>();
    // The ways of saying something that were used, also in the parts before this one.
    static readonly HashSet<(int line, int variant)> used = new HashSet<(int, int)>();
    protected float quietSince;
    float unseen, patience = 2f, feltAt = float.NegativeInfinity, untilListen, listensUntil, scoldedAt = float.NegativeInfinity;
    Vector3 creepsFrom;
    protected bool isTelling;
    bool isCreeping;

    // How far the music goes, from the State alone: also asked on the other machine.
    public abstract float Dread { get; }
    // Where everybody stands after a jump.
    public abstract Transform StartsAt { get; }
    // Called once on the machine that decides, when everybody can walk.
    public abstract void Begin();
    // Every frame on the machine that decides.
    protected virtual void Watch() { }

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

    void Update()
    {
        if (!isTelling) return;
        Speak();
        Listen();
        Watch();
        if (isCreeping) ComeCloser();
    }

    // Stops everything that was going on.
    protected void Hush()
    {
        StopAllCoroutines();
        next.Clear();
        (isCreeping, quietSince) = (false, Time.time);
    }

    // Forgets what was still going to be said.
    protected void Interrupt() => next.Clear();

    protected void TuneHost()
    {
        Tune.Slider("Host/Walk", () => HostSpeed, v => HostSpeed = v, 0.2f, 5f);
        Tune.Slider("Host/Turning", () => HostTurning, v => HostTurning = v, 10f, 720f);
        Tune.Slider("Host/Waits for you after (m)", () => LeftBehind, v => LeftBehind = v, 1f, 20f);
        Tune.Slider("Host/Goes on within (m)", () => CaughtUp, v => CaughtUp = v, 1f, 20f);
        Tune.Slider("Host/Creeps no closer than (m)", () => Closest, v => Closest = v, 0.5f, 6f);
        Tune.Slider("Host/Creeps at most (m)", () => FurthestCreep, v => FurthestCreep = v, 0f, 20f);
        Tune.Above("Host/Show what he does", HostBody, () => $"{(State.IsHostWalking ? "Walks" : isCreeping ? "Creeps" : "Stands")}  {State.Gesture}\n{(Sight.IsSeen(Players, State.HostAt) ? "seen" : "not seen")}");
    }

    protected IEnumerator PointAt(Transform thing, string group)
    {
        yield return Face(() => thing.position);
        (State.Gesture, State.PointsAt) = (Gesture.Point, thing.position);
        Say(group, 0.6f);
        yield return Quiet();
        State.Gesture = Gesture.Folded;
    }

    // It does not shut on somebody, and opens again when somebody steps in between.
    protected static IEnumerator ShutAndLock(Door door)
    {
        door.Lock(true);
        while (!door.IsShut)
        {
            door.Shut();
            yield return null;
        }
    }

    // For good: whoever stays in the doorway, or slipped to the other side, is brought to this place.
    protected IEnumerator ShutAndLock(Door door, Vector3 place)
    {
        door.Lock(true);
        for (float t = 0f; !door.IsShut; t += Time.deltaTime)
        {
            door.Shut();
            if (t > Brought)
            {
                t = 0f;
                yield return Fetch(Players.FindAll(p => Flat(p.transform.position - door.transform.position).magnitude < 2f), place);
            }
            yield return null;
        }
        float side = door.transform.InverseTransformPoint(place).z;
        bool isBeyond(Player player) => door.transform.InverseTransformPoint(player.transform.position).z * side < 0f;
        // Again until it is so: a computer that just dropped out does not hear it.
        while (Players.Exists(isBeyond)) yield return Fetch(Players.FindAll(isBeyond), place);
    }

    protected static bool IsIn(BoxCollider room, Vector3 place)
    {
        Vector3 at = room.transform.InverseTransformPoint(place + Vector3.up * 0.5f) - room.center, half = room.size / 2f;
        return Mathf.Abs(at.x) < half.x && Mathf.Abs(at.y) < half.y && Mathf.Abs(at.z) < half.z;
    }

    protected IEnumerator Until(Func<bool> isSo, string nudge)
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
    protected IEnumerator UntilUnseen(Vector3 place, float most)
    {
        float hidden = 0f;
        for (float t = 0f; t < most; t += Time.deltaTime)
        {
            hidden = !IsQuiet || Sight.IsSeen(Players, place) ? 0f : hidden + Time.deltaTime;
            if (hidden > 0.4f) yield break;
            yield return null;
        }
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
    }

    // At one speed, without starting or stopping. Waits for whoever falls behind, but not for long: then they are brought.
    protected IEnumerator Walk(Transform[] way)
    {
        var points = new List<Vector3> { State.HostAt };
        foreach (Transform point in way) points.Add(point.position);
        float length = 0f, gone = 0f, waited = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector3.Distance(points[i - 1], points[i]);
        State.IsHostWalking = true;
        while (gone < length)
        {
            float limit = State.IsHostWalking ? LeftBehind : CaughtUp;
            List<Player> behind = Players.FindAll(p => Vector3.Distance(p.transform.position, State.HostAt) > limit && Along(points, p.transform.position) < gone + 2f);
            State.IsHostWalking = behind.Count == 0;
            if (!State.IsHostWalking)
            {
                float before = waited;
                waited += Time.deltaTime;
                if (before <= Warned && waited > Warned && IsQuiet) Quip("waiting", 0f);
                if (waited > Brought)
                {
                    waited = 0f;
                    Vector3 near = On(points, Mathf.Max(0f, gone - 1.6f));
                    yield return Fetch(behind, Sight.Floor(near) ?? near);
                }
                yield return null;
                continue;
            }
            waited = 0f;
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
        yield return FaceNearest();
    }

    protected IEnumerator FaceNearest() => Face(() => Nearest(State.HostAt).transform.position);

    // Turns around on the spot, like something on a music box.
    IEnumerator Face(Func<Vector3> place)
    {
        for (float off = 180f, t = 0f; Mathf.Abs(off) > 1f && t < 2f; t += Time.deltaTime)
        {
            off = Mathf.DeltaAngle(State.HostTurn, TurnTo(place()));
            State.HostTurn += Mathf.Clamp(off, -HostTurning * Time.deltaTime, HostTurning * Time.deltaTime);
            yield return null;
        }
    }

    // Whoever is not in the room by now is brought there.
    protected IEnumerator Gather(BoxCollider room, Transform place)
    {
        List<Player> outside = null;
        bool isWarned = false;
        for (float t = 0f; t < Brought; t += Time.deltaTime)
        {
            outside = Players.FindAll(p => !IsIn(room, p.transform.position));
            if (outside.Count == 0) yield break;
            if (!isWarned && t > Warned && IsQuiet)
            {
                isWarned = true;
                Quip("waiting", 0f);
            }
            yield return null;
        }
        yield return Fetch(outside, place.position);
    }

    // It is dark for them for a moment, and then they stand with the others and look at him.
    IEnumerator Fetch(List<Player> who, Vector3 place)
    {
        Vector3 to = Flat(State.HostAt - place);
        Bring(who, place, to.magnitude > 0.1f ? Quaternion.LookRotation(to).eulerAngles.y : State.HostTurn);
        yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
        State.Fetched = 0;
        // Long enough for the other machine to see that this one is over.
        yield return new WaitForSeconds(0.2f);
    }

    protected void Bring(List<Player> who, Vector3 place, float turn)
    {
        (State.Fetched, State.FetchAt, State.FetchTurn) = (0, place, turn);
        foreach (Player player in who) State.Fetched |= 1 << Players.IndexOf(player);
    }

    // Backwards, with his face to whoever is closest all the way.
    protected IEnumerator RunAway(Transform[] way)
    {
        var points = new List<Vector3> { State.HostAt };
        foreach (Transform point in way) points.Add(point.position);
        float length = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector3.Distance(points[i - 1], points[i]);
        State.IsHostRunning = true;
        for (float gone = 0f; gone < length;)
        {
            gone = Mathf.Min(length, gone + Fleeing * Time.deltaTime);
            Vector3 place = On(points, gone);
            State.HostAt = Sight.Floor(place) ?? place;
            State.HostTurn = TurnTo(Nearest(State.HostAt).transform.position);
            yield return null;
        }
        State.IsHostRunning = false;
    }

    protected float TurnTo(Vector3 place) => Mathf.Atan2(place.x - State.HostAt.x, place.z - State.HostAt.z) * Mathf.Rad2Deg;

    protected static Vector3 On(List<Vector3> points, float at)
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
    protected static float Along(List<Vector3> points, Vector3 who)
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

    public bool IsQuiet => next.Count == 0 && Time.time >= quietSince;

    protected WaitUntil Quiet() => new WaitUntil(() => IsQuiet);

    // About something that this part of the story does not know.
    public void Remark(string group) => Say(group, 0f);

    // All lines of a group, each after a pause. One voice at a time.
    protected void Say(string group, float gap)
    {
        foreach (int line in Lines.ByGroup(group)) next.Enqueue(new Said { Line = line, Gap = gap });
    }

    // Whether he says something about what the two do.
    protected virtual bool Answers => true;
    // A line of somebody who may not be heard now is not said at all.
    protected virtual bool MayBeHeard(Speaker who) => true;

    protected void Speak()
    {
        // What a guest did comes back later, when nobody says anything.
        if (IsQuiet && Time.time > quietSince + 1.5f && noticed.Count > 0 && Answers && State.IsHostHere && !State.IsHeld && !State.IsHushed)
        {
            Say(NameOf(noticed[0]), 0f);
            noticed.RemoveAt(0);
        }
        if (next.Count == 0 || Time.time < StoryLinks.ChatsUntil) return;
        Said now = next.Peek();
        Lines.Entry entry = Lines.All[now.Line];
        if (Time.time < quietSince + (entry.Who == Lines.All[State.Line].Who ? now.Gap : Mathf.Max(now.Gap, Breath))) return;
        next.Dequeue();
        if (!MayBeHeard(entry.Who))
        {
            // Nobody answers what nobody heard.
            if (next.Count > 0 && Lines.All[next.Peek().Line] is Lines.Entry answer && answer.Group == entry.Group && answer.Who != entry.Who) next.Dequeue();
            return;
        }
        (State.Line, State.Variant) = (now.Line, Unused(now.Line, entry.Ways));
        Line line = entry.Say(State.Variant);
        // Now and then his mouth is done before he is.
        State.MouthStops = line.Who == Speaker.Host && line.Text.Length > 30 && UnityEngine.Random.value < 0.2f ? 0.55f : 1f;
        State.Spoken++;
        quietSince = Time.time + line.Shown;
    }

    // Every way of saying it once, before one comes back.
    static int Unused(int line, int ways)
    {
        if (used.Count(u => u.line == line) >= ways) used.RemoveWhere(u => u.line == line);
        int variant;
        do variant = UnityEngine.Random.Range(0, ways); while (!used.Add((line, variant)));
        return variant;
    }

    // A remark that nobody needs: every way of saying it once in an evening, and then never again.
    void Quip(string group, float gap)
    {
        if (Lines.ByGroup(group).TrueForAll(line => used.Count(u => u.line == line) < Lines.All[line].Ways)) Say(group, gap);
    }

    // At the start of an evening.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    protected static void Forget() => used.Clear();

    protected void Notice(Act act)
    {
        if (isTelling && known.Add(act)) noticed.Add(act);
    }

    static string NameOf(Act act) => act.ToString().ToLowerInvariant();

    protected bool HasDone(Act act) => known.Contains(act);

    // Says something about it now instead of later, when they did it and he has not said so yet.
    protected void SayAbout(Act act, float gap)
    {
        if (noticed.Remove(act)) Say(NameOf(act), gap);
    }

    // The two pull at the chain. While he ties them he pulls himself.
    protected void Feel(Player who)
    {
        if (!isTelling || !Answers || !State.IsHostHere || State.IsHeld || State.IsHushed || State.IsHostRunning || Time.time - feltAt < TugRest) return;
        feltAt = Time.time;
        Quip("tugged", 0f);
    }

    // While he tells something he only turns his head to who is loud, and now and then has a word for shouting.
    // A part in which he hunts asks Heard itself.
    void Listen()
    {
        if (Time.time > listensUntil || !State.IsHostHere || State.IsHeld) State.HasHeard = false;
        untilListen -= Time.deltaTime;
        if (untilListen > 0f || !Answers || !State.IsHostHere || State.IsHeld) return;
        untilListen = ListensEvery;
        if (!Heard.Here.Listen(State.HostAt + Vector3.up * 1.7f, out Heard.Sound sound) || sound.Loud < HeardLoud || !State.HasHeard && sound.Made < 0.55f) return;
        (State.HasHeard, State.HeardAt, listensUntil) = (true, sound.From, Time.time + Startled);
        if (!sound.IsVoice || sound.Made < Shouting || !IsQuiet || State.IsHushed || State.IsHostRunning || Time.time - scoldedAt < HeardRest) return;
        scoldedAt = Time.time;
        Quip("heard", 0.8f);
    }

    protected void Creep(bool isOn) => (isCreeping, creepsFrom, unseen) = (isOn, State.HostAt, 0f);

    // Look away and he stands closer. Not every time: what always happens is not scary.
    protected void ComeCloser()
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

    protected Player Nearest(Vector3 place)
    {
        Player nearest = Players[0];
        foreach (Player player in Players) if ((player.transform.position - place).sqrMagnitude < (nearest.transform.position - place).sqrMagnitude) nearest = player;
        return nearest;
    }

    // Right in front of both of them, or as close to that as there is room.
    protected (Vector3, float) InFront()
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

    protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
