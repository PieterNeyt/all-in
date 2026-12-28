using System;
using System.Collections.Generic;
using UnityEngine;

// One body on its way to a hook, see DragWay: from where his head lies to where the minion stops. Where the room changes there is a door.
[Serializable]
public class MinionRide
{
    public int Body;
    // In seconds: below 0 the demon still has him, at 0 the portal opens.
    public float Since;
    public bool IsDone;
    public List<RoomSpot> Way = new List<RoomSpot>();
    // From his head to the feet of the minion.
    public float Reach;

    // Out of the portal, has him by the ankle; and how long it takes to pull him up.
    public const float Comes = 1f, Grabs = 1.5f, Hoists = 2.4f;
    // From the portal to the ankle.
    const float Out = 1.2f;
    // However far it is, it takes this many seconds. He slows down in the last part.
    const float Faster = 1.4f, Least = 6f, Most = 11f, Slows = 0.08f;

    [NonSerialized] float[] upto;

    // How many metres to every point of the way.
    float[] Marks
    {
        get
        {
            if (upto != null) return upto;
            upto = new float[Way.Count];
            for (int i = 1; i < upto.Length; i++) upto[i] = upto[i - 1] + (Way[i].Room == Way[i - 1].Room ? (Way[i].At - Way[i - 1].At).magnitude : 0f);
            return upto;
        }
    }

    public float Upto(int point) => Marks[point];
    public float Length => Marks[Way.Count - 1];
    float Runs => Mathf.Clamp((Length - Reach) / (Player.SprintSpeed * Faster), Least, Most);
    // Metres per second.
    public float Pace => (Length - Reach) / Runs;
    // Below the hook, and when he hangs.
    public float Ends => Grabs + Runs;
    public float Hangs => Ends + Hoists;
    public float Hung => Since - Ends;

    // What the minion walked: from the portal to the ankle, and from there on with him.
    public float Far => Since < Grabs ? Out * Mathf.InverseLerp(Comes, Grabs, Since) : Out + (Length - Reach) * Slowed(Mathf.Clamp01((Since - Grabs) / Runs));
    // The same on the way of the body: where its holder is.
    public float Holder => Reach + Mathf.Max(0f, Far - Out);

    static float Slowed(float part)
    {
        float fast = 1f / (1f - Slows / 2f), left = 1f - part;
        return left > Slows ? fast * part : 1f - fast * left * left / (2f * Slows);
    }

    // Where the minion is, and he looks where he goes. The portal is further along the way, so he comes back for him and does not pull him through himself.
    public RoomSpot At() => At(Far);

    public RoomSpot At(float far)
    {
        if (far >= Out) return Along(Reach + far - Out);
        RoomSpot spot = Along(Reach + Out - far);
        spot.Turn += 180f;
        return spot;
    }

    public RoomSpot Along(float metres)
    {
        float at = Mathf.Clamp(metres, 0f, Length - 0.001f);
        for (int i = 1; i < Way.Count; i++)
        {
            float part = Marks[i] - Marks[i - 1];
            if (part < 0.001f || at > Marks[i]) continue;
            Vector3 step = Way[i].At - Way[i - 1].At;
            return new RoomSpot(Way[i].Room, Way[i - 1].At + step * ((at - Marks[i - 1]) / part), Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg);
        }
        return Way[Way.Count - 1];
    }
}

[Serializable]
public class MinionState
{
    public List<MinionRide> Rides = new List<MinionRide>();
}

[Serializable]
public struct MinionAsk { }

// Whoever the demon takes is brought to a hook or a cross by a minion: out of a portal, by one ankle through the castle, and up. The host knows the way and how far; every computer draws it, and moves only its own body.
// After Hunter, before DemonLook.
[DefaultExecutionOrder(44)]
public class Minions : Post<MinionState, MinionAsk>
{
    // A door opens so many seconds before he is there. The minion and the body together are so many metres long.
    const float Stays = 0.15f, OpensAhead = 0.9f, BodyLong = 2.6f, Shoulders = 0.3f;
    const float PortalHigh = 0.6f, PortalShuts = 2.1f;
    // Seconds that the body takes to turn round on the chain, and from when.
    const float TwistsFrom = 1.5f, TwistsTo = 2.3f, Settles = 0.4f;
    // Of his own eyes while he is pulled up: before his face, and how fast they turn to his feet.
    const float FaceAhead = 0.16f, ToFeet = 10f;
    const float NeckAside = 60f, NeckUp = 30f, DragUp = 13f, Tugs = 0.02f, HeadBounces = 0.012f, Beats = 0.8f;
    const float Turns = 0.07f, Dripped = 0.3f, FreeBehind = 1.1f;
    // How far before whoever hangs he laughs, and metres between two places of his way there.
    const float BeforeFace = 0.8f, Low = 0.35f;
    const int RoundParts = 6, FlightParts = 6;
    // Of the portal he goes back into, above the head of whoever is on a cross.
    const float WallPortal = 1.45f;
    const float LampsApart = 3.2f, LampRange = 7f, LampLight = 2f;

    static readonly string[] Sounds = { "Portal opens", "Portal shuts", "Minion giggles", "Minion runs", "Minion squeals", "Body dragged", "Chain clink", "Hook closes", "Chain hoists", "Rope creaks", "Wood knock" };

    public static Minions Now { get; private set; }

    public GameObject Minion, Portal;

    class Shown
    {
        public Transform Minion, Portal, Ring, Hole;
        public MinionRig Rig;
        public readonly MinionPose Pose = new MinionPose();
        public MinionChain Chain;
        // Also when it is over already: where he was on it.
        public MinionRide Ride;
        public RoomSpot Spot, Behind;
        public float Turn, Turning, Dripped, Leaving, Raised;
        // Only when he leaves: whom he hung up, or -1, and where to.
        public int Hung;
        public MinionRide Goes;
        public float Rounds;
        public int Marked;
    }

    readonly Shown[] shown = new Shown[Crew.Most];
    // Of whoever is pulled up a cross: as he lay, before it, on it, and on his way.
    readonly Stance lies = new Stance(), dangles = new Stance(), ties = new Stance(), half = new Stance(), raised = new Stance();
    readonly List<Shown> leaving = new List<Shown>();
    readonly Walker[] walkers = new Walker[Crew.Most];
    readonly Face[] faces = new Face[Crew.Most];
    Light lamp;
    Vector2 neck;
    float untilBeat;

    protected override string Line => "minions";
    static Player Mine => Crew.Now.Mine;

    void Awake() => Now = this;

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) (walkers[i], faces[i]) = (Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true), Crew.Now.Bodies[i].GetComponentInChildren<Face>(true));
        lamp = Instantiate(Hunter.Now.Look.Lamp, transform);
        (lamp.enabled, lamp.range) = (false, LampRange);
        Mixer.Here.Prepare(Sounds);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- For everybody

    MinionRide Of(int body) => State.Rides.Find(r => r.Body == body);

    // From the moment the demon takes him until he hangs.
    public bool Has(int body) => Of(body) != null;
    public bool IsBusy => State.Rides.Count > 0;
    // The demon still stands before him.
    public bool IsWaiting(int body) => Of(body) is MinionRide ride && ride.Since < 0f;
    // Where the minion is that has him; ask Has first. The body is a leg behind it.
    public RoomSpot At(int body) => Of(body).At();

    static Hook HookOf(int body) => NightTied.Now.Hooks[Night.Now.State.Hook[body]];

    // ---- Where it is decided

    protected override void Judge(MinionAsk ask, int body) { }

    // The demon has him, and stands before him for this many seconds. Night has chosen the hook.
    public void Take(int body, RoomSpot demon, float seconds)
    {
        State.Rides.Add(new MinionRide { Body = body, Since = -seconds, Way = DragWay.To(Crew.Now.At(body), HookOf(body)), Reach = DragPose.Reach(walkers[body], Crew.Now.Bodies[body].EyeHeight, DragPose.ByMinion) });
        Changed();
    }

    // Ends the ride at once, wherever he is: the minion flees, and he stands on free floor. Not for whoever LastBlow has: from then on he is his. Whoever is not dragged stays as he is.
    public void Drop(int body)
    {
        if (State.Rides.RemoveAll(r => r.Body == body && !r.IsDone) > 0) Changed();
    }

    // A horn that carries this far. The demon still has whoever is below 0, and he answers for himself.
    public void Scare(RoomSpot at, float reach) => LetGoIf(minion => Stretch.Between(at, minion) <= reach);

    // True when a broom from here hits one.
    public bool Hit(RoomSpot at) => LetGoIf(minion => BroomRules.IsHit(at, minion));

    bool LetGoIf(Predicate<RoomSpot> isNear)
    {
        List<MinionRide> all = State.Rides.FindAll(r => !r.IsDone && r.Since >= 0f && isNear(r.At()));
        foreach (MinionRide ride in all) Hunter.Now.LetGo(ride.Body);
        return all.Count > 0;
    }

    void Decide()
    {
        for (int i = State.Rides.Count - 1; i >= 0; i--)
        {
            MinionRide ride = State.Rides[i];
            if (ride.IsDone ? ride.Since > ride.Hangs + Stays : !Crew.Now.IsPlaying(ride.Body) || !Night.Now.IsLoose(ride.Body) || GreatDoor.IsEnd || Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon))
            {
                State.Rides.RemoveAt(i);
                Changed();
                continue;
            }
            if (ride.Since >= 0f && ride.Since - Time.deltaTime < 0f) Bags.Now.DropAll(ride.Body);
            if (ride.IsDone || ride.Since < -OpensAhead) continue;
            OpenDoors(ride);
            if (ride.Since < ride.Hangs) continue;
            ride.IsDone = true;
            GreatDoor.Now.CountCatch(ride.Body);
            Night.Now.Tie(ride.Body);
            Changed();
        }
    }

    // Before he is there, and as long as the body lies in it. Whoever fell before a door lies in it from the beginning.
    static void OpenDoors(MinionRide ride)
    {
        float last = ride.Holder + (ride.Since < MinionRide.Grabs ? BodyLong : 1f + ride.Pace * OpensAhead);
        for (int i = 1; i < ride.Way.Count; i++)
        {
            (int room, int next) = (ride.Way[i - 1].Room, ride.Way[i].Room);
            if (room == next || ride.Upto(i) < ride.Holder - BodyLong || ride.Upto(i) > last) continue;
            int port = 0;
            while (port < House.Ports(room) - 1 && House.Now.Behind(room, port, out _) != next) port++;
            if (!House.Now.IsDoorOpen(room, port)) House.Now.Open(room, port, true);
        }
    }

    // ---- On every computer

    // The word of the host comes a moment late: nobody jumps back for that.
    protected override void Heard(MinionState before)
    {
        if (before == null) return;
        foreach (MinionRide ride in State.Rides)
        {
            MinionRide was = before.Rides.Find(r => r.Body == ride.Body);
            if (was != null && Mathf.Abs(was.Since - ride.Since) < 0.5f) ride.Since = was.Since;
        }
    }

    protected override void Update()
    {
        foreach (MinionRide ride in State.Rides) ride.Since += Time.deltaTime;
        if (Decides) Decide();
        base.Update();
    }

    void LateUpdate()
    {
        lamp.enabled = false;
        for (int i = 0; i < Crew.Most; i++)
        {
            MinionRide ride = Of(i);
            if (ride != null && !ride.IsDone && ride.Since >= 0f) Show(ride, shown[i] ??= Make(ride));
            else if (shown[i] != null) Leave(i, ride != null || Night.Now.IsTied(i));
        }
        for (int i = leaving.Count - 1; i >= 0; i--)
        {
            Vanish(leaving[i]);
            if (leaving[i].Leaving < Lasts(leaving[i])) continue;
            Destroy(leaving[i].Minion.gameObject);
            Destroy(leaving[i].Portal.gameObject);
            leaving.RemoveAt(i);
        }
    }

    static float Lasts(Shown now) => now.Hung < 0 ? MinionPoses.SquealLasts : HookOf(now.Hung).IsCross ? MinionPoses.WallLasts - MinionPoses.WallTied : MinionPoses.GloatLasts;

    Shown Make(MinionRide ride)
    {
        Transform minion = Instantiate(Minion, transform).transform, portal = Instantiate(Portal, transform).transform;
        var now = new Shown { Minion = minion, Portal = portal, Ring = portal.Find("Ring"), Hole = portal.Find("Hole"), Rig = new MinionRig(minion, Settings.Gore.IsOn), Turn = WorldTurn(ride.At()), Marked = -2 };
        now.Pose.Floor = place => OnFloor(now, place);
        if (ride.Body == Me) (neck, untilBeat) = (Vector2.zero, 0f);
        if (ride.Since < MinionRide.Comes && House.Now.IsPlaced(ride.At(0f).Room)) Mixer.Here.Play("Portal opens", House.Now.World(ride.At(0f)) + Vector3.up * PortalHigh, 1f);
        return now;
    }

    static Vector3 OnFloor(Shown now, Vector3 place)
    {
        if (!House.Now.IsPlaced(now.Spot.Room)) return place;
        Transform room = House.Now.Rooms[now.Spot.Room].transform;
        return room.TransformPoint(DragWay.Floor(now.Spot.Room, room.InverseTransformPoint(place)));
    }

    static float WorldTurn(RoomSpot spot) => House.Now.Rooms[spot.Room].transform.eulerAngles.y + spot.Turn;
    static bool IsSeen(RoomSpot spot, bool isMine) => House.Now.IsPlaced(spot.Room) && (isMine || House.Now.Rooms[spot.Room].IsShown);
    static float Ease(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));

    // In the world. The room behind a door may not be there yet; then it goes on straight from the minion, this many metres.
    static Pose PoseOf(Shown now, RoomSpot spot, float ahead)
    {
        if (House.Now.IsPlaced(spot.Room) && House.Now.IsJoined(now.Spot.Room, spot.Room)) return new Pose(House.Now.World(spot), Quaternion.Euler(0f, WorldTurn(spot), 0f));
        Quaternion heading = Quaternion.Euler(0f, WorldTurn(now.Spot), 0f);
        return new Pose(House.Now.World(now.Spot) + heading * (Vector3.forward * ahead), heading);
    }

    void Show(MinionRide ride, Shown now)
    {
        bool isMine = ride.Body == Me;
        (now.Ride, now.Spot, now.Behind) = (ride, ride.At(), ride.Along(ride.Since < MinionRide.Grabs ? 0f : ride.Holder - FreeBehind));
        RoomSpot head = ride.Along(ride.Holder - ride.Reach);
        if (isMine && !House.Now.IsPlaced(head.Room)) House.Now.Bring(head);
        Mark(now, isMine ? -1 : House.Now.DrawnIn(now.Spot));
        bool isSeen = IsSeen(now.Spot, isMine);
        now.Minion.gameObject.SetActive(isSeen && ride.Since >= MinionPoses.Shows);
        ShowPortal(ride, now, isMine);
        if (!isSeen) return;
        if (ride.Hung >= 0f && HookOf(ride.Body).IsCross) Raise(ride, now, isMine);
        else if (ride.Hung >= 0f) Hoist(ride, now, isMine);
        else Drag(ride, now, isMine);
    }

    void Drag(MinionRide ride, Shown now, bool isMine)
    {
        now.Turn = Mathf.SmoothDamp(now.Turn, MinionPoses.TurnsTo(now.Turn, WorldTurn(now.Spot), ride.Since), ref now.Turning, Turns);
        float metres = MinionPoses.Metres(ride.Far, ride.Since);
        Pose Way(float far) => PoseOf(now, ride.At(far), far - ride.Far);
        now.Minion.SetPositionAndRotation(Way(metres).position, Quaternion.Euler(0f, now.Turn, 0f));
        now.Minion.localScale = Vector3.one * MinionPoses.Size(ride.Since);
        Trail(ride, now);
        Walker him = walkers[ride.Body];
        MinionPoses.Ride(now.Pose, now.Minion, Way, metres, ride.Since, new Pose(now.Portal.position, now.Portal.rotation), MinionPoses.Ankle(him, 1), isMine ? Mine.Eye.position : him.Head.position);
        now.Rig.Put(now.Pose);
        if (ride.Since >= MinionRide.Grabs) Drip(ride, now);
        if (ride.Since >= MinionRide.Comes) Mixer.Here.Keep("Minion runs", now.Minion, 0.8f);
    }

    void ShowPortal(MinionRide ride, Shown now, bool isMine)
    {
        RoomSpot stands = ride.At(0f);
        bool isOpen = ride.Since < PortalShuts && IsSeen(stands, isMine);
        now.Portal.gameObject.SetActive(isOpen);
        if (!isOpen) return;
        now.Portal.SetPositionAndRotation(House.Now.World(stands) + Vector3.up * PortalHigh, Quaternion.Euler(0f, WorldTurn(stands), 0f));
        Spin(now, Ease(0f, 0.9f, ride.Since) * (1f - Ease(PortalShuts - 0.3f, PortalShuts, ride.Since)));
    }

    static void Spin(Shown now, float open)
    {
        now.Portal.localScale = Vector3.one * Mathf.Max(0.001f, open);
        now.Ring.localRotation = Quaternion.Euler(0f, 0f, Time.time * 140f);
        now.Hole.localRotation = Quaternion.Euler(0f, 0f, Time.time * -90f);
    }

    static void Mark(Shown now, int room)
    {
        if (now.Marked == room) return;
        now.Marked = room;
        House.Mark(now.Minion, room);
        House.Mark(now.Portal, room);
    }

    // What falls from his hands and his chin.
    static void Drip(MinionRide ride, Shown now)
    {
        if (!Settings.Gore.IsOn || ride.Far - now.Dripped < Dripped) return;
        now.Dripped = ride.Far;
        Hunter.Now.Look.Drops.Leave(now.Minion.position - now.Minion.forward * 0.3f, House.Now.Rooms[now.Spot.Room].transform);
    }

    // ---- Whoever is dragged

    // By one ankle, on his back, head and hips each on the way that was walked: so around a corner and over stairs too. The others say late where they are, and nobody needs that here.
    void Trail(MinionRide ride, Shown now)
    {
        int body = ride.Body;
        Player who = Crew.Now.Bodies[body];
        Walker him = walkers[body];
        bool isHeld = ride.Since >= MinionRide.Grabs;
        float gone = ride.Holder - ride.Reach, reach = ride.Reach * (1f - Tugs * Mathf.Abs(Mathf.Sin(gone * 1.5f)));
        Vector3 Place(float metres) => PoseOf(now, ride.Along(metres), metres - ride.Holder).position;
        Vector3 head = Place(ride.Holder - reach), hip = Place(ride.Holder - reach + DragPose.Trunk(him, who.EyeHeight)), holder = Place(ride.Holder);
        // Until it has him he lies where he fell, with his feet to the portal.
        Vector3 ankle = AnkleOf(holder, hip, Place(ride.Holder - DragPose.HeldNear).y, Mathf.Lerp(0.1f, DragPose.ByMinion, Ease(MinionRide.Grabs - 0.2f, MinionRide.Grabs, ride.Since)));
        if (body == Me) Look(head, holder - head, gone);
        if (!who.gameObject.activeSelf) return;
        DragPose.Trail(him, head, hip, ankle, gone);
        Seen.Face(him, faces[body], who.Eye.rotation);
        if (isHeld) Mixer.Here.Keep("Body dragged", him.Body, 1f);
        if (body == Me) Shine(head + Vector3.up * DragPose.EyeHigh, ankle, DragPose.Flat(holder - head), gone);
    }

    static Vector3 AnkleOf(Vector3 holder, Vector3 hip, float floor, float high)
    {
        Vector3 held = DragPose.Held(holder, hip, 0f);
        return new Vector3(held.x, floor + high, held.z);
    }

    // The neck stays his own.
    void Look(Vector3 head, Vector3 way, float gone)
    {
        Neck();
        Mine.Seated = DragPose.Sees(walkers[Me]) + (Settings.CalmCamera.IsOn ? 0f : HeadBounces * Mathf.Sin(gone * 2.5f));
        float steep = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        Mine.Place(head, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + neck.x, DragUp + steep + neck.y);
        untilBeat -= Time.deltaTime;
        if (untilBeat > 0f) return;
        Mixer.Here.Play("Heartbeat", Mine.Eye.position, 0.8f);
        untilBeat = Beats;
    }

    void Neck()
    {
        neck += Player.Turning;
        neck = new Vector2(Mathf.Clamp(neck.x, -NeckAside, NeckAside), Mathf.Clamp(neck.y, -NeckUp, NeckUp));
    }

    // As if lamps went by above: bright from the feet to the face, faint on its way back.
    void Shine(Vector3 eye, Vector3 ankle, Vector3 toFeet, float gone)
    {
        float turn = gone * 2f * Mathf.PI / LampsApart;
        (lamp.enabled, lamp.intensity) = (true, LampLight * (0.75f + 0.5f * Mathf.Sin(turn)));
        lamp.transform.position = Vector3.Lerp(eye, ankle, 0.55f) + Vector3.up * 1.1f + toFeet * (0.9f * Mathf.Cos(turn));
    }

    // ---- Up

    // The chain goes through the ring and around his ankle, and he comes off the floor: hips first, his head last. Only a function of the time.
    void Hoist(MinionRide ride, Shown now, bool isMine)
    {
        float t = ride.Hung, up = MinionPoses.Raised(t);
        Player who = Crew.Now.Bodies[ride.Body];
        Walker him = walkers[ride.Body];
        Hook hook = HookOf(ride.Body);
        // As he lay when they stopped.
        Vector3 Place(float metres) => PoseOf(now, ride.Along(metres), metres - ride.Length).position;
        Vector3 holder = Place(ride.Length), headLay = Place(ride.Length - ride.Reach), hipLay = Place(ride.Length - ride.Reach + DragPose.Trunk(him, who.EyeHeight));
        Vector3 ring = hook.transform.position + Vector3.up * hook.High, held = AnkleOf(holder, hipLay, holder.y, DragPose.ByMinion), away = DragPose.Flat(headLay - held), ankle = Vector3.Lerp(held, ring, up);
        float floor = holder.y, tall = who.EyeHeight;
        DragPose.Hang(him, tall, held, floor, away, out Vector3 hipWas, out Vector3 headWas);
        DragPose.Hang(him, tall, ankle, floor, away, out Vector3 hip, out Vector3 head);
        float back = hipWas.y - floor, soft = 1f - Ease(0f, Settles, t), lift = DragPose.Lift(him, tall, hip, floor);
        hip += (hipLay + Vector3.up * back - hipWas) * soft;
        head += (headLay + Vector3.up * back - headWas) * soft;
        // At the end he looks to where a friend would stand.
        float twist = Vector3.SignedAngle(away, hook.transform.forward, Vector3.up) * Ease(TwistsFrom, TwistsTo, t);
        Vector3 turned = Quaternion.AngleAxis(twist, Vector3.up) * away;
        if (Mathf.Abs(twist) > 0f) (hip, head) = (Around(hip, ankle, twist), Around(head, ankle, twist));

        now.Turn = Mathf.SmoothDamp(now.Turn, now.Turn + Mathf.DeltaAngle(now.Turn, Mathf.Atan2(held.x - holder.x, held.z - holder.z) * Mathf.Rad2Deg), ref now.Turning, Turns);
        Quaternion heading = Quaternion.Euler(0f, now.Turn, 0f);
        now.Minion.SetPositionAndRotation(holder, heading);
        now.Minion.localScale = Vector3.one;
        if (isMine) Dangle(him, head, turned, floor, back, lift);
        if (who.gameObject.activeSelf)
        {
            DragPose.Put(him, head, hip, turned, ankle, floor, lift, ride.Length - ride.Reach);
            Seen.Face(him, faces[ride.Body], who.Eye.rotation);
        }
        if (isMine) Shine(head, ankle, -away, ride.Length - ride.Reach);
        float metres = ride.Far;
        MinionPoses.Hoist(now.Pose, now.Minion, far => new Pose(holder + heading * (Vector3.forward * (far - metres)), heading), metres, ride.Since, t, MinionPoses.Ankle(him, 1), ring, isMine ? Mine.Eye.position : him.Head.position);
        now.Rig.Put(now.Pose);
        now.Chain ??= new MinionChain(transform, Minion.GetComponentInChildren<MeshRenderer>(true).sharedMaterial, isMine ? -1 : now.Spot.Room);
        now.Chain.Show(MinionPoses.Hands(now.Pose, now.Minion, t), ring, ankle, floor, Mathf.InverseLerp(MinionPoses.Throws, MinionPoses.Rings, t), Mathf.InverseLerp(MinionPoses.Rings, MinionPoses.Locks, t));
        Hear(now, t, ring, ankle, up);
    }

    static Vector3 Around(Vector3 place, Vector3 axis, float turn) => axis + Quaternion.AngleAxis(turn, Vector3.up) * (place - axis);

    static void Hear(Shown now, float t, Vector3 ring, Vector3 ankle, float up)
    {
        bool Is(float at) => t >= at && t - Time.deltaTime < at;
        if (Is(MinionPoses.Rings)) Mixer.Here.Play("Chain clink", ring, 0.9f);
        if (Is(MinionPoses.Locks)) Mixer.Here.Play("Hook closes", ankle, 0.9f);
        // At every pull.
        if (up > now.Raised && (int)(up * 3f + 0.99f) != (int)(now.Raised * 3f + 0.99f)) Mixer.Here.Play("Chain hoists", ring, 0.8f);
        now.Raised = up;
    }

    // His own eyes: from the minion at his feet up along the chain, until the room is upside down. Back is how high the middle of him lay.
    void Dangle(Walker him, Vector3 head, Vector3 away, float floor, float back, float lift)
    {
        float was = Mine.transform.eulerAngles.y - neck.x;
        Neck();
        float ahead = Mathf.LerpAngle(was, Mathf.Atan2(-away.x, -away.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-ToFeet * Time.deltaTime));
        Vector3 belly = away * lift + Vector3.up * Mathf.Sqrt(1f - lift * lift), eye = head + belly * Mathf.Lerp(DragPose.Sees(him) - back, FaceAhead, lift);
        Mine.Seated = eye.y - floor;
        Mine.Place(new Vector3(eye.x, floor, eye.z), ahead + neck.x, DragUp + neck.y);
        Mine.Eye.SetPositionAndRotation(eye, Quaternion.Euler(0f, ahead, 0f) * Quaternion.Euler(-180f * Mathf.SmoothStep(0f, 1f, lift), 0f, 0f) * Quaternion.Euler(-DragUp - neck.y, neck.x, 0f));
    }

    // ---- On a cross

    // He jumps on the wall above it and pulls him up by a rope around his wrists: on his feet, off the floor, round, and with his back against the planks. Only a function of the time.
    void Raise(MinionRide ride, Shown now, bool isMine)
    {
        float t = ride.Hung, tied = Ease(MinionPoses.Turned - 0.15f, MinionPoses.Tied, t);
        Player who = Crew.Now.Bodies[ride.Body];
        Walker him = walkers[ride.Body];
        Hook hook = HookOf(ride.Body);
        Transform cross = hook.Top;
        // As he lay when they stopped.
        Vector3 Place(float metres) => PoseOf(now, ride.Along(metres), metres - ride.Length).position;
        Vector3 holder = Place(ride.Length), head = Place(ride.Length - ride.Reach), hip = Place(ride.Length - ride.Reach + DragPose.Trunk(him, who.EyeHeight)), held = AnkleOf(holder, hip, holder.y, DragPose.ByMinion), away = DragPose.Flat(head - held);
        DragPose.Trail(him, head, hip, held, ride.Length - ride.Reach);
        lies.Read(him);
        float turn = Vector3.SignedAngle(-away, hook.transform.forward, Vector3.up) * Ease(0.9f, MinionPoses.Turned, t);
        CrossBody.Dangle(dangles, him, cross, Quaternion.AngleAxis(turn, Vector3.up) * Quaternion.LookRotation(-away));
        CrossBody.Hang(ties, him, cross, default);
        half.Mix(lies, dangles, Ease(MinionPoses.Lassos, MinionPoses.Lifts, t));
        raised.Mix(half, ties, tied);
        raised.Put(him);
        raised.Ease(him);
        Seen.Face(him, faces[ride.Body], who.Eye.rotation);
        if (isMine) Rise(him, head + Vector3.up * DragPose.Sees(him), Quaternion.LookRotation(-away).eulerAngles.y + turn, holder.y, t);
        if (tied > 0.8f) hook.Bind(him);

        float wall = MinionPoses.WallTime(t);
        MinionPoses.OnWall(now.Minion, cross, cross.InverseTransformPoint(holder), CrossBody.Top(him), wall);
        // Until he is up they have the rope, and then the wrists.
        Vector3 hands = cross.TransformPoint(0f, CrossBody.Top(him) + 0.22f, 0.36f), wrists = (him.Arms[0].End.position + him.Arms[1].End.position) / 2f;
        MinionGrip Grip(int arm)
        {
            MinionGrip grip = MinionPoses.Wrist(him, arm, cross.forward);
            grip.At = Vector3.Lerp(hands + cross.right * (0.05f * Stance.Side(arm)), grip.At, tied);
            return grip;
        }
        MinionPoses.Wall(now.Pose, now.Minion, cross, wall, Grip(0), Grip(1), isMine ? Mine.Eye.position : him.Head.position);
        now.Rig.Put(now.Pose);
        now.Chain ??= new MinionChain(transform, Minion.GetComponentInChildren<MeshRenderer>(true).sharedMaterial, isMine ? -1 : now.Spot.Room);
        now.Chain.Show(hands, hands, wrists, hands.y, tied > 0.5f ? 0f : Mathf.InverseLerp(0.3f, 0.4f, t), Mathf.InverseLerp(0.3f, MinionPoses.Lassos + 0.1f, t));
        void At(float moment, string name) { if (t >= moment && t - Time.deltaTime < moment) Mixer.Here.Play(name, hook.Ring.position, 0.9f); }
        At(MinionPoses.Lassos, "Chain clink");
        At(0.8f, "Chain hoists");
        At(MinionPoses.Tied - 0.1f, "Wood knock");
        At(MinionPoses.Tied, "Rope creaks");
    }

    // His own eyes: the wall comes to him, and then he looks into the room. Lay is where they were on the floor.
    void Rise(Walker him, Vector3 lay, float ahead, float floor, float t)
    {
        Neck();
        float up = Mathf.Lerp(DragUp, 0f, Ease(MinionPoses.Lifts, MinionPoses.Tied, t)) + neck.y;
        Vector3 eye = Vector3.Lerp(lay, Freeing.Eye(raised, him), Ease(0f, MinionPoses.Lifts, t));
        Mine.Seated = eye.y - floor;
        Mine.Place(new Vector3(eye.x, floor, eye.z), ahead + neck.x, up);
        Mine.Eye.SetPositionAndRotation(eye, Quaternion.Euler(-up, ahead + neck.x, 0f));
    }

    // ---- Away

    void Leave(int body, bool isDone)
    {
        Shown now = shown[body];
        shown[body] = null;
        leaving.Add(now);
        if (now.Chain != null) now.Chain.Remove();
        bool isCross = HookOf(body).IsCross;
        if (isCross && !isDone) HookOf(body).Unbind();
        // On his feet where the minion just came by: there is floor, and he does not stand in him.
        if (body == Me && !isDone && !LastBlow.Now.Has(body))
        {
            Mine.Seated = 0f;
            House.Now.Bring(now.Behind);
        }
        now.Hung = isDone ? body : -1;
        now.Goes = new MinionRide { Way = isDone && !isCross ? BeforeHim(now, HookOf(body)) : Flight(now) };
        now.Rounds = isDone && !isCross ? now.Goes.Upto(RoundParts) : 0f;
        if (!House.Now.IsPlaced(now.Spot.Room)) return;
        Mixer.Here.Play(isDone ? "Minion giggles" : "Minion squeals", now.Minion.position + Vector3.up, 0.9f);
        Mixer.Here.Play("Portal shuts", End(now).position, 0.9f);
    }

    static Pose End(Shown now) => PoseOf(now, now.Goes.Along(now.Goes.Length), 0f);

    static RoomSpot SpotIn(int room, Vector3 place) => new RoomSpot(room, House.Now.Rooms[room].transform.InverseTransformPoint(place));

    // Around whoever hangs until he is before his face, and from there into his portal.
    static List<RoomSpot> BeforeHim(Shown now, Hook hook)
    {
        Vector3 middle = hook.transform.position, from = now.Minion.position - middle, last = middle;
        float first = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, near = new Vector2(from.x, from.z).magnitude, turn = Mathf.DeltaAngle(first, hook.transform.eulerAngles.y), other = turn - Mathf.Sign(turn) * 360f;
        Vector3 At(float part, float round) => middle + Quaternion.Euler(0f, first + round * part, 0f) * Vector3.forward * Mathf.Lerp(near, BeforeFace, part);
        bool IsShut(float round) => IsShutAt(middle, At(0.5f, round) - middle);
        if (IsShut(turn) && !IsShut(other)) turn = other;
        var way = new List<RoomSpot>();
        for (int i = 0; i <= RoundParts; i++) way.Add(SpotIn(now.Spot.Room, last = At(i / (float)RoundParts, turn)));
        way.Add(SpotIn(now.Spot.Room, last + Away(last, hook.transform.rotation) * Vector3.forward * MinionPoses.Flees));
        return way;
    }

    static bool IsShutAt(Vector3 from, Vector3 way) => Bags.Hits(from + Vector3.up * Low, way.normalized, way.magnitude + Shoulders, out _);

    // Further along the way he was on: there is floor for it. At the end of it, or while he still comes, only straight.
    static List<RoomSpot> Flight(Shown now)
    {
        MinionRide ride = now.Ride;
        var way = new List<RoomSpot>();
        if (ride.Since >= MinionRide.Grabs && ride.Holder + MinionPoses.Flees + Shoulders < ride.Length)
        {
            for (int i = 0; i <= FlightParts; i++) way.Add(ride.Along(ride.Holder + MinionPoses.Flees * i / FlightParts));
            return way;
        }
        Vector3 at = now.Minion.position;
        Quaternion ahead = ride.Since < MinionRide.Grabs ? now.Minion.rotation * Quaternion.Euler(0f, 180f, 0f) : now.Minion.rotation;
        way.Add(SpotIn(now.Spot.Room, at));
        way.Add(SpotIn(now.Spot.Room, at + Away(at, ahead) * Vector3.forward * MinionPoses.Flees));
        return way;
    }

    // Straight on, or aside when something stands there.
    static Quaternion Away(Vector3 at, Quaternion ahead)
    {
        foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f })
        {
            Quaternion way = ahead * Quaternion.Euler(0f, turn, 0f);
            if (!IsShutAt(at, way * Vector3.forward * MinionPoses.Flees)) return way;
        }
        return ahead;
    }

    void Vanish(Shown now)
    {
        now.Leaving += Time.deltaTime;
        bool isSeen = IsSeen(now.Spot, false) && (now.Hung < 0 || Night.Now.IsTied(now.Hung));
        now.Portal.gameObject.SetActive(isSeen);
        now.Minion.gameObject.SetActive(isSeen);
        if (!isSeen) return;
        float t = now.Leaving;
        if (now.Hung >= 0 && HookOf(now.Hung).IsCross)
        {
            Cling(now, MinionPoses.WallTied + t);
            return;
        }
        Pose end = End(now);
        now.Portal.SetPositionAndRotation(end.position + Vector3.up * PortalHigh, end.rotation * Quaternion.Euler(0f, 180f, 0f));
        if (now.Hung < 0) Flee(now, t);
        else Gloat(now, t);
        now.Rig.Put(now.Pose);
    }

    // His face before the other one, and up into the wall.
    void Cling(Shown now, float t)
    {
        Walker him = walkers[now.Hung];
        Transform cross = HookOf(now.Hung).Top;
        float top = CrossBody.Top(him);
        now.Portal.SetPositionAndRotation(cross.TransformPoint(0f, top + WallPortal, 0.03f), cross.rotation);
        Spin(now, Ease(1.7f, 2f, t) * (1f - Ease(2.35f, MinionPoses.WallLasts, t)));
        MinionPoses.OnWall(now.Minion, cross, Vector3.zero, top, t);
        MinionPoses.Wall(now.Pose, now.Minion, cross, t, MinionPoses.Wrist(him, 0, cross.forward), MinionPoses.Wrist(him, 1, cross.forward), now.Hung == Me ? Mine.Eye.position : him.Head.position);
        now.Rig.Put(now.Pose);
    }

    static void Flee(Shown now, float t)
    {
        Spin(now, Ease(0f, 0.2f, t) * (1f - Ease(0.9f, MinionPoses.SquealLasts, t)));
        float metres = MinionPoses.Fled(t);
        Pose Way(float far) => PoseOf(now, now.Goes.Along(far), far);
        Pose at = Way(metres);
        now.Turn = Mathf.SmoothDamp(now.Turn, now.Turn + Mathf.DeltaAngle(now.Turn, at.rotation.eulerAngles.y), ref now.Turning, Turns);
        now.Minion.SetPositionAndRotation(at.position, Quaternion.Euler(0f, now.Turn, 0f));
        now.Minion.localScale = Vector3.one * MinionPoses.SizeFled(t);
        MinionPoses.Squeal(now.Pose, now.Minion, Way, metres, t, Mine.Eye.position);
    }

    // He keeps his face to whoever hangs, all the way.
    void Gloat(Shown now, float t)
    {
        Spin(now, Ease(1.3f, 1.65f, t) * (1f - Ease(2.15f, MinionPoses.GloatLasts, t)));
        Hook hook = HookOf(now.Hung);
        float metres = now.Rounds * MinionPoses.Rounds(t) + (now.Goes.Length - now.Rounds) * MinionPoses.Retreats(t);
        Vector3 at = PoseOf(now, now.Goes.Along(metres), 0f).position;
        Quaternion heading = Quaternion.LookRotation(DragPose.Flat(hook.transform.position - at));
        now.Minion.SetPositionAndRotation(at, heading);
        now.Minion.localScale = Vector3.one * MinionPoses.SizeGone(t);
        MinionPoses.Gloat(now.Pose, now.Minion, far => new Pose(PoseOf(now, now.Goes.Along(far), 0f).position, heading), metres, t, now.Hung == Me ? Mine.Eye.position : walkers[now.Hung].Head.position);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
