using System;
using UnityEngine;

[Serializable]
public class DuctState
{
    public uint Seed;
    // Two entrances for every duct, by their number in Ends.
    public int[] Ways = Array.Empty<int>();
    // For every body the entrance that opens for him, by its number in Ends; -1 for none.
    public int[] Opens = { -1, -1, -1, -1 };
}

[Serializable]
public struct DuctAsk
{
    public int Opens;
}

// One of the two shapes: what is drawn of it, the parts over its mouths that belong to a wall and to a hatch (first and second end), and the stub of a candle halfway.
[Serializable]
public class DuctBody
{
    public Transform Root;
    public GameObject[] Ceilings, Shafts;
    public Light Candle;
    public GameObject Flame;
}

// The secret ducts of tonight. There is only one to be seen on a computer: that of the room where its player is. It hangs on the entrance in that room,
// and whoever crawls is never moved: halfway, where no mouth can be seen, House puts the other room at the other end.
// After the hunter, so that nobody who is caught stays in it, and after Gait, for the bodies that crawl.
[DefaultExecutionOrder(44)]
public class Ducts : Post<DuctState, DuctAsk>
{
    const float Pace = 1.15f, SmallPace = 1.95f, TallPace = 2.1f, Gathers = 5f, GlideTime = 1.2f;
    // Behind a cupboard: how long the back is in the way before he goes, and how long he walks.
    const float BackTurns = 0.55f, StepsThrough = 1.1f;
    // Where he stands beside a painting or a bookcase that turns open into the room, and how fast he steps back to there.
    static readonly Vector3 Beside = new Vector3(0.5f, 0f, -1.55f);
    const float StepsBack = 2.6f;
    // Metres between two who make room for each other, and how fast.
    const float MakesRoom = 1.6f, Sidles = 1.2f;
    // What stands up on a head.
    const float HairHigh = 0.2f;
    // How far beside a mouth a body is drawn on both sides of it.
    const float Astride = 0.9f;
    // Seconds before the candle goes out and something pushes him to the nearest mouth, how fast, and between two pushes.
    public const float Longest = 45f;
    const float Pushed = 0.9f, Pushes = 2.2f;
    const float Bright = 0.55f, BrightTall = 1.5f, DraughtLoud = 0.22f, VoiceTurns = 1.5f;

    public static Ducts Now { get; private set; }

    public DuctEnd[] Ends;
    public DuctBody Low, Tall;

    readonly float[] stays = new float[Crew.Most];
    readonly CrawlPose[] poses = new CrawlPose[Crew.Most];
    readonly Walker[] walkers = new Walker[Crew.Most];
    // The duct that stands here and which of its ends is in this room; -1 for none.
    int way = -1, near;
    int[] shown;
    int shownWay = -2;

    // Going in or out: three places in the duct, the middle one is only passed by.
    Vector3 from, over, to, going;
    float glides = 1f, waits, takes, turnsTo;
    bool isOut;
    DuctEnd glidesAt;
    // Before the mouth that is nearest, for when the ducts of another night come while he is in one.
    RoomSpot front;

    // The one that stands here.
    public DuctShape Shape { get; private set; } = DuctShape.Low;
    DuctBody Shown => Shape == DuctShape.Tall ? Tall : Low;
    public Transform Body => Shown.Root;

    protected override string Line => "ducts";
    static Player Mine => Crew.Now.Mine;

    protected override void Judge(DuctAsk ask, int body)
    {
        State.Opens[body] = ask.Opens;
        Changed();
    }

    void Awake()
    {
        Now = this;
        foreach (DuctBody body in new[] { Low, Tall })
        {
            House.Mark(body.Root, NightRing.Duct);
            House.MarkLamp(body.Candle, NightRing.Duct);
            body.Root.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) (poses[i], walkers[i]) = (new CrawlPose(Crew.Now.Bodies[i]), Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true));
        for (int i = 0; i < Ends.Length; i++)
        {
            DuctEnd end = Ends[i];
            Tune.Button($"Night/Ducts/{House.Now.Rooms[end.Room].Name}", () => House.Now.Bring(new RoomSpot(end.Room, end.Front.At, end.Front.Turn + 180f)), this);
        }
        Tune.Text("Night/Ducts", () => string.Join(", ", Array.ConvertAll(State.Ways, end => House.Now.Rooms[Ends[end].Room].Name)), this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Where

    DuctEnd End(int i) => Ends[State.Ways[i]];

    DuctShape ShapeOf(int which) => DuctShape.Of(End(which * 2).Kind);

    // The duct of this end in its room.
    Pose In(int i) => DuctShape.In(End(i).Mouth, End(i).Kind, i % 2);

    // Whether that place of a room lies in one of tonight's ducts, and where in it.
    bool IsIn(RoomSpot spot, out int which, out Vector3 place)
    {
        for (int i = 0; i < State.Ways.Length; i++)
        {
            if (End(i).Room != spot.Room) continue;
            Pose duct = In(i);
            (which, place) = (i / 2, Quaternion.Inverse(duct.rotation) * (spot.At - duct.position));
            return ShapeOf(i / 2).Has(place);
        }
        (which, place) = (-1, default);
        return false;
    }

    // For everything that only knows rooms: whoever is in a duct stands before its nearest mouth.
    public RoomSpot Before(RoomSpot spot) => IsIn(spot, out int which, out Vector3 place) ? End(which * 2 + DuctShape.EndAt(place)).Front : spot;

    public bool Holds(int body) => IsIn(Crew.Now.Stands(body), out _, out _);

    // In the duct that stands here.
    public bool Has(Vector3 world) => way >= 0 && Shape.Has(Body.InverseTransformPoint(world));
    public bool HasMe => (Mine.Crawls != null || Spectate.Now.IsOn) && Has(Mine.transform.position);
    // Somebody in it, and where he is seen.
    bool IsSeenIn(int body, out Vector3 place)
    {
        place = way < 0 ? default : Body.InverseTransformPoint(Crew.Now.Bodies[body].transform.position);
        return way >= 0 && Crew.Now.Bodies[body].gameObject.activeSelf && IsIn(Crew.Now.Stands(body), out int which, out _) && which == way;
    }
    // For a camera that hangs back: whether it would be in the stone.
    public bool IsInWall(Vector3 eye, Vector3 world) => Has(eye) && !Shape.Has(Body.InverseTransformPoint(world), -0.14f);

    // How the room of that spot would stand here if it is one of somebody in a duct. False when he is in none.
    public bool Leads(RoomSpot spot, out bool isHere, out Pose room)
    {
        (isHere, room) = (false, default);
        if (!IsIn(spot, out int which, out _)) return false;
        isHere = which == way;
        if (isHere) room = RoomAt(End(which * 2).Room == spot.Room ? which * 2 : which * 2 + 1);
        return true;
    }

    // Where the room of this end stands when its mouth fits the duct as it lies here.
    Pose RoomAt(int i)
    {
        Pose duct = In(i);
        Quaternion back = Quaternion.Inverse(duct.rotation), turn = Body.rotation * back;
        return new Pose(Body.position - turn * duct.position, turn);
    }

    // ---- For House

    // Past the middle: the room at the other end, and where it has to stand.
    public bool Passes(out int room, out Pose at)
    {
        (room, at) = (-1, default);
        if (!DuctShape.IsPast(Body.InverseTransformPoint(Mine.transform.position), near)) return false;
        int other = way * 2 + 1 - near;
        (room, at) = (End(other).Room, RoomAt(other));
        return true;
    }

    // After the rooms have been placed.
    public void Stand()
    {
        int here = Array.FindIndex(State.Ways, end => Ends[end].Room == House.Now.Here);
        bool isInside = HasMe;
        (way, near) = here < 0 ? (-1, 0) : (here / 2, here % 2);
        if (way >= 0) Shape = ShapeOf(way);
        foreach (DuctBody body in new[] { Low, Tall }) if (body.Root.gameObject.activeSelf != (way >= 0 && body == Shown)) body.Root.gameObject.SetActive(!body.Root.gameObject.activeSelf);
        if (way >= 0 && !isInside)
        {
            Transform room = House.Now.Rooms[House.Now.Here].transform;
            Pose duct = In(here);
            Body.SetPositionAndRotation(room.TransformPoint(duct.position), room.rotation * duct.rotation);
        }
        if (shown == State.Ways && shownWay == way) return;
        (shown, shownWay) = (State.Ways, way);
        for (int i = 0; i < Ends.Length; i++)
        {
            int at = Array.IndexOf(State.Ways, i);
            Ends[i].IsLive = at >= 0;
            Ends[i].Stone.SetActive(at < 0);
            Ends[i].Sign.SetActive(at >= 0);
            Ends[i].Black.SetActive(at >= 0 && at / 2 != way);
        }
        if (way < 0 || Shape == DuctShape.Tall) return;
        for (int end = 0; end < 2; end++)
        {
            bool isHatch = End(way * 2 + end).Kind == DuctKind.Hatch;
            Low.Ceilings[end].SetActive(!isHatch);
            Low.Shafts[end].SetActive(isHatch);
        }
    }

    // The mouth in this room in the world: its middle at the bottom, and the way in.
    void Mouth(out Vector3 at, out Vector3 inwards, out Vector3 right, out Vector3 up)
    {
        DuctEnd end = End(way * 2 + near);
        Transform mouth = end.transform;
        bool isHatch = end.Kind == DuctKind.Hatch;
        (at, inwards, right, up) = isHatch ? (mouth.TransformPoint(0f, 0f, -Shape.GapHalf), -mouth.up, mouth.right, mouth.forward) : (mouth.position, mouth.forward, mouth.right, mouth.up);
    }

    // What an eye in a room sees of the duct.
    public void Cut(Vector3 eye, Vector4[] planes, int first)
    {
        if (way < 0)
        {
            Sightlines.Nothing(planes, first);
            return;
        }
        if (Has(eye)) return;
        Mouth(out Vector3 at, out Vector3 inwards, out Vector3 right, out Vector3 up);
        Vector3 a = at - right * Shape.GapHalf, b = at + right * Shape.GapHalf;
        Sightlines.Through(eye, a, b, a + up * Shape.GapHigh, b + up * Shape.GapHigh, inwards, planes, first);
    }

    // How far whatever turns open there comes into the wall.
    public float LeafDeep => Shape == DuctShape.Low ? 0.46f : End(way * 2 + near).Kind == DuctKind.Cupboard ? 0.95f : 0.25f;

    // On the side of the room, and this far into the wall: seen from the duct nothing else may stick into it.
    public Vector4 RoomSide(float into)
    {
        Mouth(out Vector3 at, out Vector3 inwards, out _, out _);
        return Sightlines.Past(at + inwards * into, -inwards);
    }

    // For ThroughDoorway: the mouth as a doorway between the room and the duct.
    public bool LetsLight(out Vector4 at, out Vector4 inwards)
    {
        (at, inwards) = (default, default);
        if (way < 0) return false;
        Mouth(out Vector3 place, out Vector3 way3, out _, out _);
        DuctEnd end = End(way * 2 + near);
        float open = end.Kind == DuctKind.Grate ? Mathf.Lerp(0.6f, 1f, end.Open) : end.Open;
        (at, inwards) = (new Vector4(place.x, place.y, place.z, House.Now.Here + 1), new Vector4(way3.x, way3.y, way3.z, Shape.GapHalf * open));
        return true;
    }

    // The number a body is drawn with, when that is not the one of a room: halfway through a mouth it is cut by nothing.
    public bool Draws(int body, out int number)
    {
        number = 0;
        Player who = Crew.Now.Bodies[body];
        if (way < 0 || !who.gameObject.activeSelf) return false;
        if (IsSeenIn(body, out Vector3 place))
        {
            if (Shape.Deep(place) > Astride) number = NightRing.Duct + 1;
            return true;
        }
        DuctEnd end = End(way * 2 + near);
        return end.Open > 0f && Crew.Now.Stands(body).Room == House.Now.Here && (end.transform.position - who.transform.position).sqrMagnitude < Astride * Astride;
    }

    // ---- For the ears

    // What is left of a sound at that place, for an ear here.
    public float Lets(Vector3 ear, Vector3 place) => !Has(ear) || Has(place) ? 1f : DuctShape.Lets(Body.InverseTransformPoint(ear));

    // For TalkVoice: somebody near the other mouth is heard through the duct, though his room does not stand here.
    public NightTied.Call? CallOf(int body)
    {
        if (way < 0) return null;
        Vector3 ear = Crew.Now.View.transform.position;
        int other = way * 2 + 1 - near;
        RoomSpot his = Crew.Now.Stands(body);
        if (his.Room != End(other).Room) return null;
        Vector3 mine = Body.InverseTransformPoint(ear);
        bool isInside = Shape.Has(mine);
        float eyes = Shape.Eyes;
        // Out of the bend that is nearest to this ear.
        Vector3 place = Body.TransformPoint(isInside ? new Vector3(near == 0 ? DuctShape.Wide : 0f, eyes, DuctShape.Leg) : near == 0 ? new Vector3(0f, eyes, 0f) : DuctShape.FromOther(new Vector3(0f, eyes, 0f)));
        return new NightTied.Call(place, (his.At - End(other).Mouth.position).magnitude + (isInside ? DuctShape.Leg : 2f * DuctShape.Leg + DuctShape.Wide) + VoiceTurns, 0);
    }

    // ---- Whoever plays here

    public void Enter(DuctEnd end)
    {
        if (way < 0 || end != End(way * 2 + near)) return;
        Vector3 at = Body.InverseTransformPoint(Mine.transform.position);
        if (end.Kind == DuctKind.Cupboard)
        {
            Glide(end, false, at, new Vector3(0f, 0f, 0.2f), new Vector3(0f, 0f, Shape.First + 0.1f), BackTurns, StepsThrough);
            return;
        }
        if (Shape == DuctShape.Tall)
        {
            Glide(end, false, near == 1 ? DuctShape.FromOther(Beside) : Beside, new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, Shape.First + 0.1f), BackTurns, StepsThrough);
            return;
        }
        bool isHatch = end.Kind == DuctKind.Hatch;
        Glide(end, false, at, isHatch ? new Vector3(0f, DuctShape.Drop, Shape.Half) : new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, isHatch ? 0.7f : 0.95f), 0f, GlideTime);
    }

    void Leave()
    {
        Vector3 place = Body.InverseTransformPoint(Mine.transform.position);
        DuctEnd at = End(way * 2 + DuctShape.EndAt(place));
        if (at.Kind == DuctKind.Cupboard)
        {
            LeaveBy(at, place);
            return;
        }
        if (Shape == DuctShape.Tall)
        {
            Glide(at, true, place, new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, -1.35f), BackTurns, StepsThrough);
            return;
        }
        bool isHatch = at.Kind == DuctKind.Hatch;
        float high = isHatch ? DuctShape.Drop : 0f;
        Glide(at, true, place, new Vector3(0f, high, isHatch ? Shape.Half : -0.2f), new Vector3(0f, high, isHatch ? Shape.Half - 1.05f : -0.85f), 0f, GlideTime);
    }

    // Through the back into the cupboard, and there he is hidden as anybody.
    void LeaveBy(DuctEnd end, Vector3 place)
    {
        if (Hunter.Now.IsTaken(end.Cupboard))
        {
            Mine.Tell("Somebody is in there.");
            return;
        }
        Hunter.Now.Hide(end.Cupboard, true);
        Vector3 inside = end.transform.InverseTransformPoint(end.Cupboard.Eye.position);
        Glide(end, true, place, new Vector3(0f, 0f, 0.2f), new Vector3(inside.x, 0.06f, inside.z), BackTurns, StepsThrough);
    }

    // The places are those from the mouth he goes through.
    void Glide(DuctEnd end, bool isLeaving, Vector3 start, Vector3 middle, Vector3 last, float after, float seconds)
    {
        (waits, takes) = (after, seconds);
        bool isSecond = near == 1;
        (from, over, to) = (start, isSecond ? DuctShape.FromOther(middle) : middle, isSecond ? DuctShape.FromOther(last) : last);
        (glides, isOut, glidesAt, going) = (0f, isLeaving, end, Vector3.zero);
        turnsTo = Body.eulerAngles.y + (isSecond != isLeaving ? 180f : 0f);
        Mine.Crawls = Crawl;
        Ask(new DuctAsk { Opens = Array.IndexOf(Ends, end) });
    }

    // One moment of crawling, from Player.Move. Gives how high the eyes are.
    float Crawl(Vector2 steer, float delta)
    {
        float pace = Shape == DuctShape.Tall ? TallPace : Mine.Who == Speaker.Tourist ? SmallPace : Pace, eyes = Shape == DuctShape.Tall ? Mine.EyeHeight : Shape.Eyes;
        if (glides < 1f)
        {
            waits -= delta;
            if (waits <= 0f) glides = Mathf.Min(1f, glides + delta / takes);
            float t = Mathf.SmoothStep(0f, 1f, glides);
            Mine.transform.position = waits > 0f ? Vector3.MoveTowards(Mine.transform.position, Body.TransformPoint(from), StepsBack * delta) : Body.TransformPoint(Vector3.Lerp(Vector3.Lerp(from, over, t), Vector3.Lerp(over, to, t), t));
            float turns = 1f - Mathf.Exp(-7f * delta);
            Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, turnsTo), -Mine.State.Up) * turns);
            if (glides < 1f) return eyes;
            Ask(new DuctAsk { Opens = -1 });
            if (!isOut) return eyes;
            // Somebody was in that cupboard a moment sooner.
            if (glidesAt.Kind == DuctKind.Cupboard && !Hunter.Now.IsHidden(Crew.Now.Me))
            {
                Enter(glidesAt);
                return eyes;
            }
            Mine.Crawls = null;
            Mine.Place(Mine.transform.position + Vector3.up * 0.03f, Mine.transform.eulerAngles.y, Mine.State.Up);
            return eyes;
        }
        Vector3 wish = Body.InverseTransformDirection(Mine.transform.TransformDirection(new Vector3(steer.x, 0f, steer.y)));
        Vector3 place = Body.InverseTransformPoint(Mine.transform.position);
        bool isPushed = stays[Crew.Now.Me] > Longest;
        if (isPushed) wish = Shape.ToMouth(place);
        going = Vector3.MoveTowards(going, Vector3.ClampMagnitude(wish, 1f) * (isPushed ? Pushed : pace), Gathers * delta);
        Vector3 next = Shape.OnRail(place + (going + Aside(place)) * delta);
        Mine.transform.position = Body.TransformPoint(next);
        bool isSecond = DuctShape.EndAt(next) == 1;
        if (Shape.Deep(next) < Shape.First + 0.02f && (isSecond ? wish.z : -wish.z) > 0.5f) Leave();
        return eyes;
    }

    // Upright two can pass: each keeps to his own right of the other.
    Vector3 Aside(Vector3 place)
    {
        if (Shape != DuctShape.Tall) return Vector3.zero;
        foreach (int body in Crew.Now.Playing)
        {
            if (body == Crew.Now.Me || !IsSeenIn(body, out Vector3 his)) continue;
            Vector3 to = his - place;
            to.y = 0f;
            if (to.magnitude < MakesRoom) return Vector3.Cross(Vector3.up, to.normalized) * Sidles;
        }
        return Vector3.zero;
    }

    // Caught, tied, struck or brought elsewhere.
    void LookAtMe()
    {
        int me = Crew.Now.Me;
        // In the throat of the Glutton he crawls too, see Woods.
        if (Mine.Crawls == null || Woods.Holds(me))
        {
            if (State.Opens[me] >= 0) Ask(new DuctAsk { Opens = -1 });
            return;
        }
        if (HasMe) front = Crew.Now.At(me);
        if (Hunter.Now.HoldsMe || LastBlow.Now.Has(me) || Maid.Now.Has(me) || !Night.Now.IsLoose(me))
        {
            Mine.Crawls = null;
            if (Has(Mine.transform.position)) House.Now.Bring(front);
        }
        else if (glides == 1f && !HasMe)
        {
            Mine.Crawls = null;
            if (House.Now.Here == front.Room && !Array.Exists(State.Ways, end => Ends[end].Room == front.Room)) House.Now.Bring(front);
        }
    }

    // ---- Everybody

    protected override void Update()
    {
        if (Decides && Night.Now.State.Seed != State.Seed) Deal();
        base.Update();
        LookAtMe();
        OpenCovers();
        foreach (int body in Crew.Now.Playing) Breathe(body);
        bool isLit = way < 0 || !Array.Exists(stays, s => s > Longest);
        if (Shown.Flame.activeSelf != isLit) Shown.Flame.SetActive(isLit);
        Shown.Candle.intensity = isLit ? (Shape == DuctShape.Tall ? BrightTall : Bright) * (0.86f + 0.14f * Mathf.PerlinNoise(Time.time * 3.1f, 0f)) : 0f;
        if (way >= 0) Mixer.Here.Keep("Corridor draught", End(way * 2 + near).Sign.transform, DraughtLoud);
    }

    void Deal()
    {
        NightState night = Night.Now.State;
        // The last day has one road only.
        State = new DuctState { Seed = night.Seed, Ways = Night.Now.IsLastDay ? Array.Empty<int>() : DuctRules.Deal(night.Seed, night.Order, night.Known, Array.ConvertAll(Ends, end => end.Room), Array.ConvertAll(Ends, end => end.Kind)) };
        Changed();
    }

    // Whoever comes through opens it.
    void OpenCovers()
    {
        foreach (DuctEnd end in Ends) end.IsWanted = false;
        if (Mine.Crawls != null && glides < 1f) glidesAt.IsWanted = true;
        foreach (int body in Crew.Now.Playing)
        {
            if (Crew.Now.IsGone(body)) continue;
            if (State.Opens[body] >= 0) Ends[State.Opens[body]].IsWanted = true;
            RoomSpot spot = Crew.Now.Stands(body);
            if (IsIn(spot, out int which, out Vector3 place))
            {
                if (ShapeOf(which).Deep(place) < ShapeOf(which).First - 0.03f) End(which * 2 + DuctShape.EndAt(place)).IsWanted = true;
                continue;
            }
            if (Hunter.Now.IsHidden(body)) continue;
            foreach (DuctEnd end in Ends) if (end.IsInSwing(spot)) end.IsWanted = true;
            BodyState state = Crew.Now.StateOf(body);
            for (int i = 0; i < State.Ways.Length; i++)
                if (End(i).Room == spot.Room && (End(i).Kind == DuctKind.Cupboard ? IsInside(End(i), spot) : DuctShape.Of(End(i).Kind) == DuctShape.Low && state.Crouched >= 0.6f && IsAgainst(End(i), spot, state.Turn))) End(i).IsWanted = true;
        }
    }

    // Nobody stands in a cupboard but whoever goes through its back.
    static bool IsInside(DuctEnd end, RoomSpot spot)
    {
        Vector3 to = Quaternion.Inverse(end.Mouth.rotation) * (spot.At - end.Mouth.position);
        return Mathf.Abs(to.x) < 0.45f && to.z > -0.76f && to.z <= 0f && Mathf.Abs(to.y) < 0.5f;
    }

    static bool IsAgainst(DuctEnd end, RoomSpot spot, float turn)
    {
        Vector3 to = Quaternion.Inverse(end.Mouth.rotation) * (spot.At - end.Mouth.position);
        if (end.Kind == DuctKind.Hatch) return Mathf.Abs(to.x) < 0.7f && Mathf.Abs(to.z) < 0.9f && Mathf.Abs(to.y) < 0.5f;
        return Mathf.Abs(to.x) < 0.45f && to.z > -0.75f && to.z < 0.1f && Mathf.Abs(to.y) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(turn, end.Mouth.rotation.eulerAngles.y)) < 50f;
    }

    // Nobody can stay: something takes him to the nearest mouth, and everybody near hears it.
    void Breathe(int body)
    {
        bool isIn = !Crew.Now.IsGone(body) && Holds(body);
        float before = stays[body] - Longest;
        stays[body] = isIn ? stays[body] + Time.deltaTime : 0f;
        float now = stays[body] - Longest;
        if (now < 0f || before >= 0f && Mathf.Floor(before / Pushes) == Mathf.Floor(now / Pushes)) return;
        Player who = Crew.Now.Bodies[body];
        if (who.gameObject.activeSelf) Mixer.Here.Play("Passage pushes", who.transform.position + Vector3.up * 0.6f, 0.8f);
        if (body == Crew.Now.Me) Mine.Nudge(Vector3.zero);
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            poses[i].Step(Shape == DuctShape.Low && !Crew.Now.IsGone(i) && IsSeenIn(i, out _), Low.Root, Time.deltaTime);
            Narrow(i);
        }
    }

    // Shoulders are wider than the hole and a head is higher: sideways and bent through it.
    void Narrow(int i)
    {
        if (way < 0 || Shape != DuctShape.Tall || !Crew.Now.Bodies[i].gameObject.activeSelf) return;
        Vector3 place = Body.InverseTransformPoint(Crew.Now.Bodies[i].transform.position);
        int end = DuctShape.EndAt(place);
        if (end == 1) place = DuctShape.FromOther(place);
        if (Mathf.Abs(place.x) > Shape.GapHalf) return;
        float much = End(way * 2 + end).Open * Mathf.SmoothStep(0f, 1f, Mathf.Min((place.z + 0.8f) / 0.35f, (0.9f - place.z) / 0.4f));
        if (much > 0f) Seen.Narrow(walkers[i], much, Mathf.Max(0f, Physique.Of((Speaker)i).Tall + HairHigh - Shape.GapHigh));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
