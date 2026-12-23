using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum CatchPhase { None, Stands, Searches, Silent, Runs, Waits, Holds, Carries }

[Serializable]
public class CatchState
{
    // Goes up with every phase, so that the same one twice is also news.
    public int Count, Body;
    public CatchPhase Phase;
    // Upside down over the edge of what is above somebody. At is his face then, and his feet otherwise.
    public bool IsAbove;
    public Vector3 At;
    public float Turn;
    public Vector3[] Way = new Vector3[0];
    // They hide in the last cubicle of the bath house. See TornDoor.
    public bool IsAtDoor;
}

[Serializable]
public struct CatchAsk
{
    public int Count;
    // Reached by him; otherwise: looked at him.
    public bool IsReached;
}

// Late for dinner: the host comes for you himself, wherever you are, and nobody is moved for it. In the open he stands in the distance until somebody
// looks at him, and runs. Whoever hides hears him search, and then nothing. After HostActor and Gait, before the chain is drawn.
[DefaultExecutionOrder(43)]
public class LateCatch : Post<CatchState, CatchAsk>
{
    const float StandsFor = 6f, LookedFor = 0.15f, LookedWithin = 12f, TurnedWithin = 50f, SearchesFor = 9f, SilentFor = 1.6f, WaitsFor = 3f, HoldsFor = 0.95f, LampEvery = 0.4f;
    const float BurstsAfter = 0.3f, AtDoorFor = 2.2f, InDoorFor = 0.4f;
    const int Rehearsals = 8;
    const float Reach = 0.95f, Level = 1.2f, FaceFar = 0.34f, FaceNear = 0.27f, FaceCarried = 0.36f, Lifted = 0.2f, Walks = 1.25f, Crumb = 0.3f, Beyond = 9f, Travels = 1.3f;
    static float Speed = 9f, CarrySpeed = 5.5f, Loudest = 1f;

    public Moving Castle;
    public HostActor Actor;
    public Gait Host;
    // In his hand; the light also shows his face.
    public Transform Candle;
    public Light Lamp;
    public AudioSource Scream, Hit;

    // Unpacked at the start, because nothing may stutter when he comes.
    public static readonly string[] Sounds = { "He comes", "He has you", "Polite cough", "Chain clink", "Host hammers", "Host hums", "Host step", "Creak", "Crate pushed", "Wood knock", "Body dragged", "Door flies open" };

    public static LateCatch Here { get; private set; }

    CatchPhase phase;
    CatchWay way, trail;
    CatchNet net, nextNet;
    Vector3 floor, towards, face, faceBefore, held;
    Quaternion heading = Quaternion.identity;
    float since, gone, looked;
    int count, step, rehearsed;
    bool isAsked, isGone;

    protected override string Line => "catch";

    static bool IsFewer => !Settings.JumpScares.IsOn;
    static bool IsOurs(Player body) => body == Stage.Me || IsAlone;
    static List<Player> Humans => Stage.Bodies.Where(IsHuman).ToList();
    static bool IsHuman(Player body) => body == Stage.Me || !IsAlone;
    Player Victim => Stage.Bodies[State.Body];
    Player Friend => Stage.Bodies[1 - State.Body];
    Walker Body => Host.Walker;

    void Awake()
    {
        Here = this;
        Candle.gameObject.SetActive(false);
        Lamp.enabled = false;
    }

    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        Tune.Slider("Late/He runs (m/s)", () => Speed, v => Speed = v, 2f, 14f, this);
        Tune.Slider("Late/He carries (m/s)", () => CarrySpeed, v => CarrySpeed = v, 1f, 10f, this);
        Tune.Slider("Late/Loudness", () => Loudest, v => Loudest = v, 0f, 1f, this);
        Tune.Text("Late/Now", () => $"{State.Phase} {since:0.0}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Here == this) Here = null;
    }

    // ---- What happens: only where it is decided ----

    public IEnumerator Fetch()
    {
        yield return Settle();
        Player whom = Humans.Find(b => !IsHidden(b)) ?? Humans[0];
        bool isOpen = !IsHidden(whom);
        int stands = -1;
        // Somebody who looks around leaves a place free behind them.
        for (float t = 0f; isOpen && stands < 0 && t < 2f; t += Time.deltaTime)
        {
            Renew(whom);
            stands = PlaceFor(whom);
            yield return null;
        }
        if (stands >= 0) yield return Stand(whom, net.At[stands]);
        else if (isOpen && FarDoor(whom) is int port)
        {
            Castle.Burst(port);
            yield return Stand(whom, Castle.PortOf(Castle.State.Room, port).TransformPoint(0f, 0f, 1.1f));
        }
        else yield return Search(whom);

        int exit = Exit();
        // The room behind the door costs a moment, so not in the frame in which he grabs.
        yield return new WaitForSeconds(BurstsAfter);
        if (exit >= 0 && Castle.State.Port < 0) Castle.Burst(exit);
        yield return new WaitForSeconds(HoldsFor - BurstsAfter);
        Tell(CatchPhase.Carries, State.At, WayOut(exit));
    }

    // The net grows while the lamps go out, one by one and never as fast as a flicker.
    IEnumerator Settle()
    {
        net = new CatchNet(FloorOf(Humans[0]));
        int most = Mathf.Max(0, Castle.Here.Lamps.Length - 1);
        for (float t = 0f; t < 1.6f || !net.IsDone && t < 4f; t += Time.deltaTime)
        {
            Castle.State.LampsOut = Mathf.Min(most, 1 + (int)(t / LampEvery));
            net.Grow(2.5f);
            yield return null;
        }
    }

    // Whoever walks on takes the net along.
    void Renew(Player whom)
    {
        if (nextNet == null && (FloorOf(whom) - net.Start).magnitude > 0.8f) nextNet = new CatchNet(FloorOf(whom));
        if (nextNet == null) return;
        nextNet.Grow(2f);
        if (nextNet.IsDone) (net, nextNet) = (nextNet, null);
    }

    void Tell(CatchPhase next, Vector3 at, IEnumerable<Vector3> along = null, bool isAbove = false, bool isAtDoor = false)
    {
        Vector3 to = Victim.transform.position - at;
        State = new CatchState { Count = State.Count + 1, Phase = next, Body = State.Body, At = at, Turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, IsAbove = isAbove, IsAtDoor = isAtDoor, Way = along == null ? new Vector3[0] : along.ToArray() };
        Changed();
    }

    static Vector3 FloorOf(Player body) => Sight.Floor(body.transform.position) ?? body.transform.position;

    static float Aside(Player body, Vector3 place) => Vector3.Angle(Vector3.ProjectOnPlane(body.Eye.forward, Vector3.up), Vector3.ProjectOnPlane(place - body.Eye.position, Vector3.up));

    // Something above the head, or walls close by on nearly every side.
    static bool IsHidden(Player body)
    {
        Vector3 eye = body.Eye.position;
        if (CatchNet.IsBetween(eye, eye + Vector3.up * 0.7f)) return true;
        int shut = 0;
        for (int i = 0; i < 12; i++) if (CatchNet.IsBetween(eye, eye + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 1.4f)) shut++;
        return shut >= 9;
    }

    static bool IsClearTo(Player body, Vector3 feet) => !CatchNet.IsBetween(body.Eye.position, feet + Vector3.up * 1.6f) && !CatchNet.IsBetween(body.Eye.position, feet + Vector3.up);

    static bool IsSeen(Vector3 feet) => Sight.IsSeen(Humans, feet);

    // Seven to fourteen metres away, beside the picture and not in it. Closer only when there is no more room.
    int PlaceFor(Player body)
    {
        int best = -1;
        float most = float.NegativeInfinity;
        for (int i = 0; i < net.At.Count; i++)
        {
            Vector3 at = net.At[i];
            float far = Vector3.Distance(at, body.transform.position);
            if (far < 4f || far > 14f) continue;
            float worth = Mathf.Min(far, 9f) - Mathf.Abs(Aside(body, at) - 95f) * 0.05f;
            if (worth <= most || !IsClearTo(body, at) || IsSeen(at)) continue;
            (best, most) = (i, worth);
        }
        return best;
    }

    // Behind a shut door nothing can be seen, so there he can be at once.
    int? FarDoor(Player body)
    {
        if (Castle.State.Port >= 0) return null;
        int? best = null;
        float most = 4f;
        for (int port = 0; port < CastleRules.Ports(Castle.State.Room); port++)
        {
            Transform at = Castle.PortOf(Castle.State.Room, port);
            float far = Vector3.Distance(at.position, body.transform.position);
            if (!IsWay(port) || far < most || !IsClearTo(body, at.position)) continue;
            (best, most) = (port, far);
        }
        return best;
    }

    bool IsWay(int port)
    {
        int behind = CastleRules.Behind(Castle.State.Room, port, Castle.State.Hour, out _);
        return behind != Ring.Stone && behind != CastleRules.Friends;
    }

    // The door that is open already, or the one to the table. -1: neither.
    int Exit()
    {
        if (Castle.State.Port >= 0) return Castle.State.Behind == Ring.Stone ? -1 : Castle.State.Port;
        int port = CastleRules.WayToTable(Castle.State.Room, Castle.State.Hour);
        return port >= 0 && IsWay(port) ? port : -1;
    }

    // Until somebody looks, and then until he has them.
    IEnumerator Stand(Player whom, Vector3 at)
    {
        State.Body = Array.IndexOf(Stage.Bodies, whom);
        Tell(CatchPhase.Stands, at);
        for (float t = 0f; State.Phase == CatchPhase.Stands && t < StandsFor; t += Time.deltaTime)
        {
            Renew(whom);
            yield return null;
        }
        if (State.Phase == CatchPhase.Stands) Run(at);
        yield return UntilHeld();
    }

    void Run(Vector3 from) => Tell(CatchPhase.Runs, from, net.WayFrom(net.Nearest(from)).Prepend(from));

    // Whoever he runs after says when he is there. A computer that says nothing does not stop him.
    IEnumerator UntilHeld()
    {
        for (float t = 0f; State.Phase != CatchPhase.Holds && t < 5f; t += Time.deltaTime) yield return null;
        if (State.Phase != CatchPhase.Holds) Tell(CatchPhase.Holds, floor);
    }

    // First everything around the hiding place, then nothing, and then he is there.
    IEnumerator Search(Player whom)
    {
        State.Body = Array.IndexOf(Stage.Bodies, whom);
        TornDoor door = Castle.Here.GetComponentInChildren<TornDoor>();
        if (door != null && door.HasInside(whom.transform.position))
        {
            yield return Tear(whom, door);
            yield break;
        }
        int[] hidden = Unseen();
        if (hidden.Length > 0)
        {
            // Past the hiding place, from one corner that nobody sees to another.
            int first = hidden[UnityEngine.Random.Range(0, hidden.Length)], last = hidden.OrderByDescending(i => (net.At[i] - net.At[first]).sqrMagnitude).First();
            Tell(CatchPhase.Searches, net.At[first], Past(net.WayFrom(first)).Concat(Past(net.WayFrom(last)).AsEnumerable().Reverse()));
        }
        else Tell(CatchPhase.Searches, FloorOf(whom));
        float lasts = hidden.Length > 0 ? Mathf.Min(SearchesFor, new CatchWay(State.Way).Length / Walks) : 5f;
        for (float t = 0f; State.Phase == CatchPhase.Searches && (t < lasts || hidden.Length > 0 && IsSeen(floor) && t < SearchesFor + 2f); t += Time.deltaTime)
        {
            Renew(whom);
            yield return null;
        }
        // Whoever still looks at him has found him.
        if (State.Phase == CatchPhase.Searches && hidden.Length > 0 && IsSeen(floor)) Run(floor);
        if (State.Phase != CatchPhase.Searches)
        {
            yield return UntilHeld();
            yield break;
        }
        Vector3 left = hidden.Length > 0 ? floor : State.At;
        Tell(CatchPhase.Silent, left);
        for (float t = 0f; t < SilentFor; t += Time.deltaTime)
        {
            Renew(whom);
            yield return null;
        }
        if (Above(whom) is Vector3 over) Tell(CatchPhase.Holds, over, null, true);
        else if (Behind(whom, true) is Vector3 back) yield return Wait(whom, back);
        else if (hidden.Length > 0 && !IsSeen(left))
        {
            Run(left);
            yield return UntilHeld();
        }
        else Tell(CatchPhase.Holds, Behind(whom, false) ?? FloorOf(whom) - whom.transform.forward * 0.6f);
    }

    int[] Unseen() => Enumerable.Range(0, net.At.Count).Where(i => net.Far[i] > 3f && net.Far[i] < 9f && !IsSeen(net.At[i])).ToArray();

    // The door shuts by itself, his shoes come up to it and stand still, and then he tears it open.
    IEnumerator Tear(Player whom, TornDoor door)
    {
        Tell(CatchPhase.Searches, door.Step, null, false, true);
        while (!door.IsShut)
        {
            if (!door.HasInside(whom.transform.position))
            {
                yield return Search(whom);
                yield break;
            }
            yield return null;
        }
        int[] hidden = Unseen();
        List<Vector3> path = hidden.Length > 0 ? door.Before(net.WayFrom(hidden[UnityEngine.Random.Range(0, hidden.Length)])) : new List<Vector3> { door.Step };
        Tell(CatchPhase.Searches, path[0], path, false, true);
        float lasts = new CatchWay(path).Length / Walks + 0.5f;
        for (float t = 0f; State.Phase == CatchPhase.Searches && t < lasts; t += Time.deltaTime) yield return null;
        // Otherwise the friend saw him from another hiding place.
        if (State.Phase == CatchPhase.Searches)
        {
            Tell(CatchPhase.Silent, door.Step, null, false, true);
            yield return new WaitForSeconds(AtDoorFor);
            Tell(CatchPhase.Waits, door.Step, null, false, true);
            for (float t = 0f; State.Phase == CatchPhase.Waits && t < WaitsFor; t += Time.deltaTime) yield return null;
            if (State.Phase == CatchPhase.Waits) Tell(CatchPhase.Holds, door.Step);
        }
        yield return UntilHeld();
    }

    // Right behind you, until you turn round. Whoever walks away does not get far.
    IEnumerator Wait(Player whom, Vector3 at)
    {
        Tell(CatchPhase.Waits, at);
        for (float t = 0f; State.Phase == CatchPhase.Waits && t < WaitsFor; t += Time.deltaTime)
        {
            Renew(whom);
            if ((whom.transform.position - at).magnitude > 1.8f) Run(at);
            yield return null;
        }
        if (State.Phase == CatchPhase.Waits) Tell(CatchPhase.Holds, at);
        yield return UntilHeld();
    }

    // Not closer than a step and a half: you see his shoes, and he does not see you.
    static List<Vector3> Past(List<Vector3> path)
    {
        var along = new CatchWay(path);
        var past = new List<Vector3> { path[0] };
        for (float far = 0.5f; far < along.Length - 1.5f; far += 0.5f) past.Add(along.At(far));
        return past;
    }

    // The first place, from where you look, at which nothing is above you any more.
    static Vector3? Above(Player body)
    {
        Vector3 eye = body.Eye.position;
        if (!CatchNet.IsBetween(eye, eye + Vector3.up * 0.7f)) return null;
        foreach (float turn in new[] { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 120f, -120f, 180f })
        {
            Vector3 along = Quaternion.Euler(0f, body.transform.eulerAngles.y + turn, 0f) * Vector3.forward;
            for (float far = 0.3f; far < 1.3f; far += 0.1f)
            {
                Vector3 at = eye + along * far;
                if (CatchNet.IsBetween(eye, at)) break;
                if (!CatchNet.IsBetween(at, at + Vector3.up * 1.2f)) return at + along * 0.16f;
            }
        }
        return null;
    }

    static Vector3? Behind(Player body, bool isUnseen)
    {
        Vector3 feet = FloorOf(body);
        foreach (float far in new[] { 0.95f, 0.7f })
            foreach (float turn in new[] { 180f, 150f, -150f, 115f, -115f })
            {
                Vector3 at = feet + Quaternion.Euler(0f, body.transform.eulerAngles.y + turn, 0f) * Vector3.forward * far;
                if (!CatchNet.IsBetween(body.Eye.position, at + Vector3.up * (body.Eye.position.y - feet.y)) && !(isUnseen && IsSeen(at))) return at;
            }
        return null;
    }

    // Through the door to the table and as far as there is room behind it. Without a door: as far away as the net goes.
    List<Vector3> WayOut(int port)
    {
        Vector3 feet = FloorOf(Victim);
        if (port < 0) return net.WayFrom(net.Far.IndexOf(net.Far.Max())).AsEnumerable().Reverse().Prepend(feet).ToList();
        Transform at = Castle.PortOf(Castle.State.Room, port);
        List<Vector3> path = net.WayFrom(net.Nearest(at.TransformPoint(0f, 0f, -0.7f))).AsEnumerable().Reverse().Prepend(feet).ToList();
        path.Add(at.position);
        float free = Physics.SphereCast(at.TransformPoint(0f, 1f, 0.8f), 0.3f, at.forward, out RaycastHit wall, Beyond, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? wall.distance : Beyond;
        path.Add(at.TransformPoint(0f, 0f, 0.8f + free));
        return path;
    }

    protected override void Judge(CatchAsk ask, int body)
    {
        // About something that is over already.
        if (ask.Count != State.Count) return;
        if (ask.IsReached) Tell(CatchPhase.Holds, floor);
        else if (State.Phase == CatchPhase.Waits) Tell(CatchPhase.Holds, State.At);
        else if (State.Phase == CatchPhase.Stands || State.Phase == CatchPhase.Searches) Run(floor);
    }

    // ---- What everybody sees and hears ----

    protected override void Update()
    {
        base.Update();
        if (State.Count != count) Begin();
        if (phase == CatchPhase.None) return;
        float delta = Time.deltaTime;
        since += delta;
        Mixer.Here.Hold(0.5f);
        Castle.Hurry();
        switch (phase)
        {
            case CatchPhase.Stands: Cough(); Watch(LookedWithin); break;
            case CatchPhase.Searches: WalkPast(delta); break;
            case CatchPhase.Runs: Chase(delta); break;
            case CatchPhase.Waits: Watch(TurnedWithin); break;
            case CatchPhase.Holds: Hold(delta); break;
            case CatchPhase.Carries: Carry(delta); break;
        }
    }

    void Begin()
    {
        bool wasRunning = phase == CatchPhase.Runs;
        (count, phase, since, looked, gone, step, isAsked) = (State.Count, State.Phase, 0f, 0f, 0f, 0, false);
        bool isAtDoor = phase == CatchPhase.Silent && State.IsAtDoor, isWalking = isAtDoor || phase == CatchPhase.Searches && State.Way.Length > 0, isPosed = phase >= CatchPhase.Runs || phase == CatchPhase.Stands;
        Actor.Elsewhere = isAtDoor ? new HostActor.Standing { At = State.At, Turn = State.Turn } : (HostActor.Standing?)null;
        TornDoor door = Castle.Here.GetComponentInChildren<TornDoor>();
        if (door != null) door.Show(State.IsAtDoor && phase != CatchPhase.Waits);
        (Actor.enabled, Host.enabled) = (!isPosed, !isPosed);
        Host.gameObject.SetActive(isPosed || isWalking);
        Candle.gameObject.SetActive(phase == CatchPhase.Stands);
        Lamp.enabled = isPosed;
        if (State.Way.Length > 0) way = new CatchWay(State.Way);
        if (phase == CatchPhase.Stands || phase == CatchPhase.Waits || phase == CatchPhase.Runs) (floor, heading) = (State.At, Quaternion.Euler(0f, State.Turn, 0f));
        switch (phase)
        {
            case CatchPhase.Searches: StartCoroutine(Rummage()); break;
            case CatchPhase.Runs: if (!IsFewer) Play(Scream, 0.35f); break;
            case CatchPhase.Holds: Grab(wasRunning); break;
            case CatchPhase.Carries:
                held = Victim.transform.position;
                trail = new CatchWay(new[] { Friend.transform.position, held });
                Mixer.Here.Play("Body dragged", held, 0.7f);
                break;
        }
    }

    static void Play(AudioSource source, float loudness)
    {
        source.volume = loudness * Loudest;
        source.Play();
    }

    // Every now and then, until somebody looks.
    void Cough()
    {
        if (since < 0.5f + step * 2.2f) return;
        step++;
        Mixer.Here.Play(step % 2 == 1 ? "Polite cough" : "Chain clink", floor + Vector3.up * 1.7f, 0.9f);
    }

    // Each computer watches its own eyes.
    void Watch(float within)
    {
        Vector3 head = floor + Vector3.up * 1.72f;
        Transform eye = Stage.Me.Eye;
        looked = Vector3.Angle(eye.forward, head - eye.position) < within && !CatchNet.IsBetween(eye.position, head) ? looked + Time.deltaTime : 0f;
        if (looked < LookedFor || isAsked || State.IsAtDoor && since < InDoorFor) return;
        isAsked = true;
        Ask(new CatchAsk { Count = count });
    }

    void WalkPast(float delta)
    {
        if (State.Way.Length == 0) return;
        gone += Walks * delta;
        floor = way.At(gone);
        Vector3 along = way.Along(gone);
        if (along != Vector3.zero) heading = Quaternion.RotateTowards(heading, Quaternion.LookRotation(along), 300f * delta);
        Actor.Elsewhere = new HostActor.Standing { At = floor, Turn = heading.eulerAngles.y };
        int now = (int)(gone / 0.62f);
        if (now > step) Mixer.Here.Play("Host step", floor, 1f);
        step = now;
        // Only from where there is room to run.
        if ((floor - Stage.Me.transform.position).magnitude > 2.5f) Watch(LookedWithin);
    }

    // He looks everywhere, politely.
    IEnumerator Rummage()
    {
        string[] things = { "Host hums", "Creak", "Crate pushed", "Host hums", "Wood knock" };
        int mine = count;
        for (int i = 0; count == mine; i++)
        {
            bool isThere = State.Way.Length > 0;
            Vector3 near = isThere ? floor : State.At + Quaternion.Euler(0f, i * 97f, 0f) * Vector3.forward * 4f;
            Mixer.Here.Play(things[i % things.Length], near + Vector3.up * 1.2f, 0.8f);
            if (!isThere) Mixer.Here.Play("Host step", near, 1f);
            yield return new WaitForSeconds(1.7f);
        }
    }

    void Chase(float delta)
    {
        // He starts in a few frames, and nobody outruns him.
        float speed = IsFewer ? Speed * 0.6f : since > 2.5f ? Speed * 1.25f : Speed;
        gone += speed * Mathf.Clamp01(since / 0.12f + 0.3f) * delta;
        Vector3 goal = Victim.transform.position;
        if ((goal - way.End).magnitude > Crumb) way.Add(goal);
        floor = way.At(gone);
        Vector3 along = way.Along(gone), rest = goal - floor;
        if (along != Vector3.zero) heading = Quaternion.RotateTowards(heading, Quaternion.LookRotation(along), 900f * delta);
        int now = CatchPose.StepOf(gone);
        if (now > step) Mixer.Here.Play("Host hammers", floor, 1f);
        step = now;
        if (!IsFewer) Scream.volume = Mathf.Lerp(1f, 0.35f, rest.magnitude / 10f) * Loudest;
        bool isThere = new Vector2(rest.x, rest.z).magnitude < Reach && Mathf.Abs(rest.y) < Level;
        if (Victim != Stage.Me || isAsked || !isThere) return;
        isAsked = true;
        Ask(new CatchAsk { Count = count, IsReached = true });
    }

    // From here on whoever is held has nothing to say about it.
    void Grab(bool wasRunning)
    {
        Scream.Stop();
        Play(Hit, IsFewer ? 0.3f : 1f);
        Vector3 eye = Victim.Eye.position;
        // On the other computer he can be a step behind; there he goes on from where he is.
        towards = Vector3.ProjectOnPlane((wasRunning ? floor : State.At) - eye, Vector3.up).normalized;
        if (towards == Vector3.zero) towards = Victim.transform.forward;
        face = faceBefore = State.IsAbove ? State.At : wasRunning ? Body.Head.TransformPoint(CatchPose.Face) : eye + towards * 0.8f;
        floor = FloorOf(Victim);
        if (IsOurs(Victim)) Victim.HasControl = false;
    }

    void Hold(float delta)
    {
        Vector3 eye = Victim.Eye.position, wanted = eye + towards * Mathf.Lerp(FaceFar, FaceNear, since / HoldsFor) * (IsFewer ? 1.7f : 1f) + Vector3.up * 0.02f;
        // Over the edge he stays where the edge is.
        if (State.IsAbove) wanted = Vector3.MoveTowards(State.At, eye + (State.At - eye).normalized * 0.42f, 0.2f);
        face = Vector3.Lerp(faceBefore, wanted, Mathf.SmoothStep(0f, 1f, since / 0.1f));
        if (Victim != Stage.Me) return;
        LookAt(Victim, face, 1f - Mathf.Exp(-22f * delta));
        // One blow, not a tremble.
        if (since < 0.35f && !Settings.CalmCamera.IsOn && !IsFewer) Victim.Look(new Vector2(0f, Mathf.Sin(since / 0.35f * Mathf.PI * 2f) * 30f * delta));
    }

    static void LookAt(Player body, Vector3 at, float much)
    {
        Vector3 to = (at - body.Eye.position).normalized;
        float aside = Mathf.DeltaAngle(body.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), up = Mathf.Asin(Mathf.Clamp(to.y, -1f, 1f)) * Mathf.Rad2Deg - body.State.Up;
        body.Look(new Vector2(aside, up) * much);
    }

    // Backwards out of the room, with him in front of you. The friend comes along on the chain.
    void Carry(float delta)
    {
        gone = Mathf.Min(gone + CarrySpeed * Mathf.SmoothStep(0.2f, 1f, since / 0.35f) * delta, way.Length);
        Vector3 along = way.Along(Mathf.Max(gone, 0.3f)), feet = way.At(gone);
        if (along != Vector3.zero) towards = Vector3.RotateTowards(towards, -along, 9f * delta, 0f).normalized;
        held = Vector3.Lerp(held, feet, 1f - Mathf.Exp(-14f * delta));
        held.y = feet.y;
        floor = held;
        // Whoever sat under a table comes up on the way.
        if (IsOurs(Victim)) Take(Victim, held + Vector3.up * Lifted * Mathf.SmoothStep(0f, 1f, since / 0.25f), Mathf.MoveTowards(Victim.Eye.localPosition.y, Victim.EyeHeight, 2f * delta));
        if ((held - trail.End).magnitude > 0.1f) trail.Add(held);
        if (IsOurs(Friend)) Take(Friend, trail.At(Mathf.Max(0f, trail.Length - Chain.Length * 0.9f)), Friend.EyeHeight);
        face = Victim.Eye.position + towards * FaceCarried + Vector3.up * 0.03f;
        if (Victim == Stage.Me) LookAt(Victim, face, 1f - Mathf.Exp(-12f * delta));
        int now = CatchPose.StepOf(gone);
        if (now > step) Mixer.Here.Play("Host hammers", held, 0.6f);
        step = now;
        if (since < Travels || isGone) return;
        isGone = true;
        // His smile stays in front of the eyes until the next part is there.
        Session.Take("Dinner", new PictureCover(false));
    }

    // The eyes stay their own.
    static void Take(Player body, Vector3 to, float eye)
    {
        BodyState now = body.State;
        body.Seated = eye;
        body.Place(to, now.Turn, now.Up);
    }

    // Draws everything of him once under the floor, while the picture is still shut.
    void Rehearse()
    {
        if (rehearsed == Rehearsals) return;
        bool isLast = ++rehearsed == Rehearsals;
        Transform eye = Stage.View.transform;
        Vector3 under = eye.position + Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * 8f + Vector3.down * 4.2f, before = under + new Vector3(0f, 1.6f, 1f);
        Actor.Elsewhere = isLast ? (HostActor.Standing?)null : new HostActor.Standing { At = under };
        Candle.gameObject.SetActive(!isLast);
        Lamp.enabled = !isLast;
        if (!Host.gameObject.activeSelf) return;
        var hands = new[] { before + Vector3.left * 0.2f, before + Vector3.right * 0.2f };
        switch (rehearsed % 4)
        {
            case 0: CatchPose.Stand(Body, under, Quaternion.identity, before); break;
            case 1: CatchPose.Run(Body, under, Quaternion.identity, 0f, before); break;
            case 2: CatchPose.Bend(Body, before, before + Vector3.forward, under.y, 9f, hands); break;
            case 3: CatchPose.Hang(Body, before, before + Vector3.forward, 6f, hands); break;
        }
        CatchPose.Look(Host.Face, 1f);
        Candle.position = before;
        Shine(before, 0.01f);
        if (!isLast) return;
        Host.Face.Mouth.Show(0f, 0f);
        Host.Face.Skin.Show(0f, 0f);
    }

    void LateUpdate()
    {
        if (count != State.Count) return;
        switch (phase)
        {
            case CatchPhase.None: Rehearse(); break;
            case CatchPhase.Stands:
            case CatchPhase.Waits:
                Vector3 candle = CatchPose.Stand(Body, floor, heading, Stage.View.transform.position);
                Candle.SetPositionAndRotation(candle, heading);
                Shine(candle + Vector3.up * 0.24f + heading * Vector3.forward * 0.1f, 1.5f);
                CatchPose.Look(Host.Face, 0f);
                break;
            case CatchPhase.Runs:
                CatchPose.Run(Body, floor, heading, gone, Victim.Eye.position);
                Shine(LampAt(Body.Head.TransformPoint(CatchPose.Face), Victim.Eye.position), 1.1f);
                CatchPose.Look(Host.Face, 1f);
                break;
            case CatchPhase.Holds:
            case CatchPhase.Carries: Clutch(); break;
        }
    }

    void Clutch()
    {
        bool isCarrying = phase == CatchPhase.Carries;
        Vector3 eye = Victim.Eye.position, side = Vector3.Cross(Vector3.up, towards) * 0.24f, near = towards * 0.06f;
        // His left hand is on your right.
        Vector3[] hands = { eye + side + near + Vector3.down * 0.3f, eye - side + near + Vector3.down * 0.27f };
        if (State.IsAbove && !isCarrying)
        {
            Vector3 edge = State.At + Vector3.up * 0.24f, along = Vector3.Cross(Vector3.up, (State.At - eye).normalized) * 0.35f;
            CatchPose.Hang(Body, face, eye, 6f, new[] { edge + along, edge - along });
        }
        else CatchPose.Bend(Body, face, eye, floor.y, isCarrying ? 9f : Mathf.Lerp(4f, 15f, since / HoldsFor), hands, gone, isCarrying ? 1f : 0f);
        // The scream is over at once; what stays is the smile.
        CatchPose.Look(Host.Face, isCarrying ? 0f : Mathf.Clamp01(1f - (since - 0.18f) / 0.2f));
        Shine(LampAt(face, eye), 0.3f);
        if (isCarrying) CatchPose.Dangle(Stage.Chain.Bodies[State.Body].Gait.Walker, Time.time, new[] { Body.Arms[0].End.position, Body.Arms[1].End.position });
    }

    static Vector3 LampAt(Vector3 face, Vector3 eye)
    {
        Vector3 to = (eye - face).normalized;
        return face + to * 0.24f + Vector3.Cross(Vector3.up, to).normalized * 0.16f + Vector3.down * 0.24f;
    }

    void Shine(Vector3 at, float power)
    {
        Lamp.transform.position = at;
        Lamp.intensity = power;
    }
}
