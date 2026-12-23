using System.Collections.Generic;
using UnityEngine;

// A friend without a player. Stands and looks most of the time, and has a reason for every walk.
[RequireComponent(typeof(CharacterController))]
public class Companion : MonoBehaviour
{
    const float Skin = 0.03f, Upstairs = 5.4f, Gravity = 9.81f;
    static float Fastest = 4.6f, Personal = 1.1f;

    enum Doing { Stand, Follow, Visit, Aside }

    // Where somebody likes to be around the player, and how restless they are. The angle is from the way the player goes.
    struct Nature
    {
        public float Near, Far, Leash, Angle, RestShort, RestLong, GlanceShort, GlanceLong;
    }

    static Nature Nerd = new Nature { Near = 1.6f, Far = 2.1f, Leash = 2.8f, Angle = 150f, RestShort = 25f, RestLong = 50f, GlanceShort = 0.7f, GlanceLong = 2f };
    static Nature Tourist = new Nature { Near = 1.8f, Far = 2.7f, Leash = 3.6f, Angle = 100f, RestShort = 7f, RestLong = 15f, GlanceShort = 2f, GlanceLong = 4.5f };
    static Nature Bro = new Nature { Near = 2.1f, Far = 2.8f, Leash = 3.4f, Angle = 38f, RestShort = 18f, RestLong = 34f, GlanceShort = 2.4f, GlanceLong = 5f };

    // The way through the hall where you cannot see where you are going: around the stairs, up them, and along the gallery.
    static readonly Vector3[] Points =
    {
        new Vector3(0f, 0f, 12.2f), new Vector3(0f, Upstairs, 22.5f),
        new Vector3(-6.9f, 0f, 11f), new Vector3(6.9f, 0f, 11f), new Vector3(-6.3f, 0f, 21f), new Vector3(6.3f, 0f, 21f), new Vector3(0f, 0f, 22.5f),
        new Vector3(-6f, Upstairs, 24.6f), new Vector3(6f, Upstairs, 24.6f), new Vector3(-9.6f, Upstairs, 22.5f), new Vector3(9.6f, Upstairs, 22.5f),
        new Vector3(-11.7f, Upstairs, 18.2f), new Vector3(11.7f, Upstairs, 18.2f), new Vector3(-11.7f, Upstairs, 2f), new Vector3(11.7f, Upstairs, 2f),
    };
    const int Foot = 0, Top = 1;
    static readonly (int, int)[] Ways = { (0, 1), (0, 2), (0, 3), (2, 3), (2, 4), (3, 5), (4, 6), (5, 6), (1, 7), (1, 8), (7, 9), (8, 10), (9, 11), (10, 12), (11, 13), (12, 14) };
    static readonly float[,] Lengths = Measure();
    static readonly float[] Detours = { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f };
    static readonly List<Companion> Everybody = new List<Companion>();

    public Speaker Who;
    public Player Leader;
    public Transform[] Sights;
    public AudioSource Clock; // the voice of the great clock
    public Gait Gait;
    public int Seed;

    CharacterController body;
    System.Random chance;
    ref Nature nature => ref Who == Speaker.Nerd ? ref Nerd : ref Who == Speaker.Tourist ? ref Tourist : ref Bro;
    Doing doing;
    Vector3 goal, next, speed, leaderLast, leaderSpeed, travel;
    float leash, rest, untilRoute, untilChoice, fall, turnSpeed, side = 1f, sinceStart, stuck, behind;
    Transform sight, watched, shared;
    Vector3 point;
    float untilGlance, watching, looking, posing, untilPose, clockHeard;
    bool isPoint;

    float Between(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    Vector3 Lane => Vector3.right * ((int)Who - 2) * 0.8f;

    void OnEnable() => Everybody.Add(this);

    void OnDisable() => Everybody.Remove(this);

    void Start()
    {
        body = GetComponent<CharacterController>();
        chance = new System.Random(Seed);
        // The player walks through a friend rather than being held up by one; stepping aside keeps it from showing.
        Physics.IgnoreCollision(body, Leader.GetComponent<CharacterController>());
        leaderLast = Leader.transform.position;
        travel = Leader.transform.forward;
        goal = next = transform.position;
        AddTo();
        // Nobody hurries to the player before the player has moved.
        (leash, rest, untilGlance, untilPose) = (Mathf.Max(nature.Leash, Flat(transform.position - leaderLast).magnitude + 0.8f), Between(nature.RestShort, nature.RestLong), Between(0.5f, 2f), Between(6f, 12f));
    }

    void AddTo()
    {
        string name = $"Friends/{(Who == Speaker.Nerd ? "The IT nerd" : Who == Speaker.Tourist ? "The tiny tourist" : "The gym bro")}";
        Tune.Slider("Friends/Fastest", () => Fastest, v => Fastest = v, 1f, 8f);
        Tune.Slider("Friends/Room for themselves", () => Personal, v => Personal = v, 0.4f, 3f);
        Tune.Slider($"{name}/Nearest", () => nature.Near, v => nature.Near = v, 0.6f, 5f, this);
        Tune.Slider($"{name}/Furthest", () => nature.Far, v => nature.Far = v, 0.6f, 8f, this);
        Tune.Slider($"{name}/Follows after (m)", () => nature.Leash, v => nature.Leash = v, 1f, 12f, this);
        Tune.Slider($"{name}/Rests at least (s)", () => nature.RestShort, v => nature.RestShort = v, 1f, 90f, this);
        Tune.Slider($"{name}/Rests at most (s)", () => nature.RestLong, v => nature.RestLong = v, 1f, 90f, this);
        Tune.Slider($"{name}/Looks at least (s)", () => nature.GlanceShort, v => nature.GlanceShort = v, 0.2f, 15f, this);
        Tune.Slider($"{name}/Looks at most (s)", () => nature.GlanceLong, v => nature.GlanceLong = v, 0.2f, 15f, this);
        Tune.Above("Friends/Show what they do", Gait.Walker.Head, () => $"{doing}  {speed.magnitude:0.0} m/s\nlooks at {(watched != null ? watched.name : isPoint ? "nothing" : "the way")}");
    }

    void Update() => Step(Time.deltaTime);

    public void Step(float delta)
    {
        if (delta <= 0f) return;
        Vector3 place = Leader.transform.position;
        leaderSpeed = Vector3.Lerp(leaderSpeed, Flat(place - leaderLast) / delta, 1f - Mathf.Exp(-8f * delta));
        leaderLast = place;
        if (leaderSpeed.magnitude > 0.5f) travel = Vector3.Slerp(travel, leaderSpeed.normalized, 1f - Mathf.Exp(-3f * delta));
        Decide(delta);
        Walk(delta);
        Attend(delta);
    }

    void Decide(float delta)
    {
        Vector3 me = transform.position, away = Flat(me - Leader.transform.position);
        bool isLevel = Mathf.Abs(me.y - Leader.transform.position.y) < 1.2f, isStrolling = leaderSpeed.magnitude > 0.5f;
        float far = isLevel ? away.magnitude : 99f;
        sinceStart += delta;
        if (doing != Doing.Aside && isLevel && IsInTheWay(away))
        {
            StepAside(away);
            return;
        }
        switch (doing)
        {
            case Doing.Stand:
                rest -= delta;
                // The bro wants to be the first one everywhere.
                behind = Who == Speaker.Bro && isStrolling && Vector3.Dot(away, travel) < 0.5f ? behind + delta : 0f;
                if (far > leash || behind > 0.7f) Go(Doing.Follow);
                else if (rest < 0f && !isStrolling && !IsStriking) Wander(far);
                break;
            case Doing.Follow:
                untilChoice -= delta;
                if (untilChoice < 0f)
                {
                    untilChoice = 0.4f;
                    Follow();
                }
                else goal += leaderSpeed * delta;
                if (Flat(goal - me).magnitude < 0.3f && Mathf.Abs(goal.y - me.y) < 1f && !isStrolling) Stand(nature.Leash);
                break;
            case Doing.Visit:
                if (far > 7.5f) Go(Doing.Follow);
                else if (Flat(goal - me).magnitude < 0.25f)
                {
                    Stand(7.5f);
                    rest = Between(6f, 11f);
                    Watch(sight, Between(4f, 7f));
                    if (Who == Speaker.Tourist) Pose(Gait.Posture.Hold, 5f);
                }
                break;
            case Doing.Aside:
                if (Flat(goal - me).magnitude < 0.15f || sinceStart > 1.1f) Stand(Mathf.Max(leash, nature.Leash));
                break;
        }
        // Somebody who gets nowhere stops trying for a while.
        stuck = doing != Doing.Stand && speed.magnitude < 0.12f && sinceStart > 0.5f ? stuck + delta : 0f;
        if (stuck > 1.2f) Stand(Mathf.Max(nature.Leash, far + 0.8f));
    }

    void Go(Doing what)
    {
        (doing, sinceStart, stuck, untilRoute, untilChoice, behind) = (what, 0f, 0f, 0f, 0f, 0f);
        Gait.Arms = Gait.Posture.Hang;
    }

    void Stand(float longest)
    {
        (doing, leash, rest, stuck) = (Doing.Stand, longest, Between(nature.RestShort, nature.RestLong), 0f);
        if (Who == Speaker.Nerd) Pose(Gait.Posture.Hold, 1e6f);
        else if (Who == Speaker.Bro && Between(0f, 1f) < 0.5f) Pose(Gait.Posture.Hips, Between(5f, 12f));
    }

    void Pose(Gait.Posture arms, float seconds) => (Gait.Arms, posing) = (arms, seconds);

    void Follow()
    {
        if (Choose(Leader.transform.position + leaderSpeed * 0.3f, nature, travel, nature.Angle, out Vector3 spot)) goal = spot;
        // Too narrow to choose: towards the player, no closer than is polite.
        else goal = Leader.transform.position + Flat(transform.position - Leader.transform.position).normalized * nature.Near;
    }

    // The tourist goes and looks at things, the others only stand somewhere else.
    void Wander(float far)
    {
        rest = Between(nature.RestShort, nature.RestLong);
        if (Who != Speaker.Tourist || leash > nature.Leash && far > nature.Leash)
        {
            Go(Doing.Follow);
            return;
        }
        var close = new List<Transform>();
        foreach (Transform thing in Sights)
        {
            float distance = Flat(thing.position - Leader.transform.position).magnitude, high = thing.position.y - transform.position.y;
            if (thing != sight && distance < 6.5f && high > -0.5f && high < 3.2f) close.Add(thing);
        }
        if (close.Count == 0) return;
        Transform wanted = close[chance.Next(close.Count)];
        Vector3 floor = wanted.position;
        floor.y = transform.position.y;
        Vector3 to = Flat(transform.position - floor);
        if (!Choose(floor, new Nature { Near = 1.2f, Far = 1.6f }, to.normalized, 0f, out Vector3 spot)) return;
        sight = wanted;
        Go(Doing.Visit);
        goal = spot;
    }

    // Tries places in a ring, like a friend who looks where there is room.
    bool Choose(Vector3 middle, Nature ring, Vector3 ahead, float angle, out Vector3 best)
    {
        best = Vector3.zero;
        float lowest = float.MaxValue;
        Vector3 me = transform.position;
        float start = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
        for (int i = 0; i < 24; i++)
        {
            float turn = i / 2 * 30f, radius = i % 2 == 0 ? ring.Near : ring.Far;
            Vector3 spot = middle + Quaternion.Euler(0f, start + turn, 0f) * Vector3.forward * radius;
            if (!IsInside(spot) || !Physics.Raycast(spot + Vector3.up * 1.3f, Vector3.down, out RaycastHit floor, 2.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f) continue;
            // Not on top of a chair: only on the floor, upstairs, or on the slope of the stairs.
            if (floor.normal.y > 0.97f && Mathf.Abs(floor.point.y) > 0.1f && Mathf.Abs(floor.point.y - Upstairs) > 0.1f) continue;
            spot.y = floor.point.y;
            if (Physics.CheckSphere(spot + Vector3.up * 0.75f, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            // Something in between means that it is in another room. A thing itself may be in the way of its own middle.
            if (Hits(spot, middle, 0.15f, out RaycastHit wall) && wall.distance < radius - 0.9f) continue;
            if (IsTaken(spot)) continue;
            float score = Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0f, turn)) - angle) / 60f + Flat(spot - me).magnitude * 0.16f;
            if (doing == Doing.Follow) score += Flat(spot - goal).magnitude * 0.35f;
            // Never past the nose of the player, and not in the middle of the view.
            Vector3 view = Flat(spot - Leader.transform.position);
            if (Beside(me, spot, Leader.transform.position) < 0.9f) score += 1.4f;
            if (view.magnitude < 4f && Vector3.Angle(view, Leader.transform.forward) < 20f) score += 1.5f;
            if (score < lowest) (lowest, best) = (score, spot);
        }
        return lowest < float.MaxValue;
    }

    // How far somebody is from the line between a and b.
    static float Beside(Vector3 a, Vector3 b, Vector3 who)
    {
        Vector3 way = Flat(b - a), to = Flat(who - a);
        return (to - way * Mathf.Clamp01(Vector3.Dot(to, way) / Mathf.Max(0.01f, way.sqrMagnitude))).magnitude;
    }

    bool IsTaken(Vector3 spot)
    {
        foreach (Companion other in Everybody)
            if (other != this && (Vector3.Distance(other.doing == Doing.Stand ? other.transform.position : other.goal, spot) < Personal)) return true;
        return false;
    }

    // Inside the walls, with room for shoulders.
    static bool IsInside(Vector3 p) => p.z > 0.6f && p.z < 26.5f && Mathf.Abs(p.x) < 12.5f && 8f * Mathf.Abs(p.x) + 5f * p.z < 194f;

    bool IsInTheWay(Vector3 away)
    {
        if (leaderSpeed.magnitude < 0.5f || away.magnitude > 2.4f) return false;
        Vector3 towards = leaderSpeed - speed;
        float when = Vector3.Dot(away, towards) / Mathf.Max(0.01f, towards.sqrMagnitude);
        return when > 0f && when < 1.1f && (away - towards * when).magnitude < 0.65f;
    }

    void StepAside(Vector3 away)
    {
        Vector3 ahead = leaderSpeed.normalized, across = Vector3.Cross(Vector3.up, ahead), me = transform.position;
        float off = Vector3.Dot(away, across), where = off >= 0f ? 1f : -1f;
        if (Hits(me, me + across * where, 0.25f, out _)) where = -where;
        Vector3 to = across * (where * 0.95f - off);
        Go(Doing.Aside);
        // Between two walls there is only one way to go.
        goal = me + (Hits(me, me + to, 0.25f, out _) ? ahead * 1.6f : to + ahead * 0.25f);
    }

    // What somebody of this width bumps into on the way. The floor and the player do not count.
    bool Hits(Vector3 from, Vector3 to, float wide, out RaycastHit hit)
    {
        Vector3 way = to - from;
        return Physics.SphereCast(from + Vector3.up * 0.65f, wide, way.normalized, out hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y < 0.6f && hit.transform != Leader.transform;
    }

    static bool IsOnStairs(Vector3 p) => p.y > 0.3f && p.y < Upstairs - 0.2f;

    // Walks from a to b in one line?
    bool Sees(Vector3 a, Vector3 b)
    {
        if (IsOnStairs(a) != IsOnStairs(b) || !IsOnStairs(a) && Mathf.Abs(a.y - b.y) > 0.6f) return false;
        return !Hits(a, b, 0.24f, out _);
    }

    bool SeesPoint(Vector3 from, int i) => IsOnStairs(from) ? i == Foot || i == Top : Sees(from, Points[i]);

    static float[,] Measure()
    {
        int count = Points.Length;
        var far = new float[count, count];
        for (int i = 0; i < count; i++) for (int j = 0; j < count; j++) far[i, j] = i == j ? 0f : 1e6f;
        foreach ((int a, int b) in Ways) far[a, b] = far[b, a] = Vector3.Distance(Points[a], Points[b]);
        for (int k = 0; k < count; k++) for (int i = 0; i < count; i++) for (int j = 0; j < count; j++) far[i, j] = Mathf.Min(far[i, j], far[i, k] + far[k, j]);
        return far;
    }

    // The first point on the shortest way to the goal, or the goal itself.
    Vector3 Route()
    {
        Vector3 me = transform.position;
        // Close by the feelers find the way around a chair by themselves.
        if (Sees(me, goal) || IsOnStairs(me) == IsOnStairs(goal) && Mathf.Abs(me.y - goal.y) < 0.6f && Flat(goal - me).magnitude < 4.5f) return goal;
        float shortest = float.MaxValue;
        Vector3 first = goal;
        for (int a = 0; a < Points.Length; a++)
        {
            Vector3 from = Points[a] + (a <= Top ? Lane : Vector3.zero);
            float start = Vector3.Distance(me, from);
            if (!SeesPoint(me, a)) continue;
            for (int b = 0; b < Points.Length; b++)
            {
                float length = start + Lengths[a, b] + Vector3.Distance(Points[b], goal);
                if (length >= shortest || !SeesPoint(goal, b)) continue;
                shortest = length;
                // Close enough to this one: on to the one after it.
                first = start > 0.8f ? from : a == b ? goal : After(a, b);
            }
        }
        return first;
    }

    Vector3 After(int a, int b)
    {
        foreach ((int i, int j) in Ways)
        {
            int other = i == a ? j : j == a ? i : -1;
            if (other >= 0 && Mathf.Abs(Vector3.Distance(Points[a], Points[other]) + Lengths[other, b] - Lengths[a, b]) < 0.01f) return Points[other] + (other <= Top ? Lane : Vector3.zero);
        }
        return Points[b];
    }

    void Walk(float delta)
    {
        Vector3 me = transform.position, wanted = Vector3.zero;
        if (doing != Doing.Stand)
        {
            untilRoute -= delta;
            if (untilRoute < 0f || Flat(next - me).magnitude < 0.5f)
            {
                untilRoute = 0.25f;
                next = doing == Doing.Aside ? goal : Route();
            }
            else if (doing == Doing.Follow) next += IsLastPart ? leaderSpeed * delta : Vector3.zero;
            Vector3 way = Flat(next - me);
            float left = Flat(goal - me).magnitude + (next - goal).magnitude, lead = doing == Doing.Follow ? leaderSpeed.magnitude : 0f;
            // Slows down in time, and falls in with somebody who walks.
            float fast = doing == Doing.Aside ? 2.4f : Mathf.Min(Mathf.Max(1.25f, lead) + Mathf.Max(0f, left - 1f) * 0.7f, Mathf.Sqrt(3.4f * left) + lead * 0.95f, Mathf.Clamp(lead * 1.4f, left > 7f ? 3.2f : 2.3f, Fastest));
            if (way.magnitude > 0.05f)
            {
                Vector3 ahead = Around(way.normalized, way.magnitude, delta);
                float turn = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, turn));
                if (doing != Doing.Aside)
                {
                    transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(transform.eulerAngles.y, turn, ref turnSpeed, 0.17f, 400f, delta), 0f);
                    // First turns, then goes.
                    fast *= Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(35f, 110f, off));
                }
                wanted = ahead * fast;
            }
        }
        // Nobody stands inside somebody else.
        foreach (Companion other in Everybody) if (other != this) wanted += Apart(other.transform.position);
        wanted += Apart(Leader.transform.position);
        speed = Vector3.MoveTowards(speed, wanted, (doing == Doing.Aside ? 11f : 5.5f) * delta);
        if (doing == Doing.Stand && speed.magnitude < 0.03f) speed = Vector3.zero;

        bool isGrounded = body.isGrounded;
        fall = isGrounded ? 0f : fall + Gravity * delta;
        body.Move(speed * delta + Vector3.down * (isGrounded ? 0.3f : fall * delta));
        Vector3 moved = Flat(transform.position - me) / delta;
        // What a wall took away is gone.
        if (moved.magnitude < speed.magnitude) speed = Vector3.Lerp(speed, moved, 0.5f);
    }

    bool IsLastPart => (next - goal).sqrMagnitude < 0.25f;

    Vector3 Apart(Vector3 other)
    {
        Vector3 away = Flat(transform.position - other);
        float distance = away.magnitude;
        if (distance > 0.55f || Mathf.Abs(transform.position.y - other.y) > 1f) return Vector3.zero;
        return (distance > 0.01f ? away / distance : transform.right) * (0.55f - distance) * 5f;
    }

    // The nearest free direction to the one that is wanted, from a few short feelers.
    Vector3 Around(Vector3 way, float left, float delta)
    {
        foreach (Companion other in Everybody) if (other != this) way = Pass(way, other.transform.position, left);
        way = Pass(way, Leader.transform.position, left);
        Vector3 me = transform.position, floor = Vector3.up;
        if (Physics.Raycast(me + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) floor = hit.normal;
        float reach = Mathf.Min(0.9f, left);
        foreach (float detour in Detours)
        {
            Vector3 there = Quaternion.Euler(0f, detour * side, 0f) * way;
            if (Hits(me, me + Vector3.ProjectOnPlane(there, floor).normalized * reach, 0.27f, out _)) continue;
            // Keeps going around on the same side.
            if (detour < 0f) side = -side;
            return there;
        }
        return way;
    }

    Vector3 Pass(Vector3 way, Vector3 other, float left)
    {
        Vector3 to = Flat(other - transform.position), across = Vector3.Cross(Vector3.up, way);
        float ahead = Vector3.Dot(to, way), off = Vector3.Dot(to, across);
        if (ahead < 0f || ahead > Mathf.Min(1.8f, left + 0.3f) || Mathf.Abs(off) > 0.75f || Mathf.Abs(other.y - transform.position.y) > 1.2f) return way;
        return (way + across * (off > 0f ? -1f : 1f) * (0.75f - Mathf.Abs(off)) * 1.5f / Mathf.Max(0.5f, ahead)).normalized;
    }

    bool IsStriking => Clock != null && Clock.isPlaying;

    // What the eyes are on: the clock, what the player looks at, the player, or anything.
    void Attend(float delta)
    {
        posing -= delta;
        untilPose -= delta;
        if (posing < 0f && Gait.Arms != Gait.Posture.Hang) Gait.Arms = Gait.Posture.Hang;
        untilGlance -= delta;
        Notice(delta);
        clockHeard = IsStriking ? clockHeard + delta : 0f;
        // Not everybody at the same moment.
        if (clockHeard > 0.15f + (int)Who * 0.17f) Watch(Clock.transform, 1f);
        else if (untilGlance < 0f) Glance();
        Gait.HasLook = watched != null || isPoint;
        if (Gait.HasLook) Gait.LookAt = watched != null ? watched.position : point;
    }

    void Watch(Transform thing, float seconds) => (watched, isPoint, untilGlance) = (thing, false, seconds);

    // Follows the eyes of the player, and looks back when looked at.
    void Notice(float delta)
    {
        Vector3 eye = Leader.Eye.position, view = Leader.Eye.forward;
        Transform found = null;
        float closest = 9f;
        foreach (Transform thing in Sights)
        {
            float angle = Vector3.Angle(thing.position - eye, view);
            if (angle < closest && (thing.position - eye).sqrMagnitude < 200f) (found, closest) = (thing, angle);
        }
        watching = found != null && found == shared ? watching + delta : 0f;
        shared = found;
        float late = 0.8f + (int)Who * 0.25f;
        if (doing == Doing.Stand && found != null && watching >= late && watching - delta < late) Watch(found, Between(2.5f, 5f));

        bool isSeen = Vector3.Angle(Gait.Walker.Head.position - eye, view) < 9f && (transform.position - Leader.transform.position).magnitude < 5f;
        looking = isSeen ? looking + delta : 0f;
        if (looking < 0.5f || looking - delta >= 0.5f || doing != Doing.Stand) return;
        Watch(Leader.Eye, Between(1.5f, 3f));
        if (Who != Speaker.Bro || untilPose > 0f) return;
        untilPose = Between(14f, 28f);
        Pose(Gait.Posture.Flex, Between(2.4f, 3.8f));
    }

    void Glance()
    {
        (watched, isPoint, untilGlance) = (null, false, Between(nature.GlanceShort, nature.GlanceLong));
        float choice = Between(0f, 1f);
        // Whoever walks looks where they go, with now and then an eye on the player.
        if (doing != Doing.Stand)
        {
            if (choice < 0.3f) (watched, untilGlance) = (Leader.Eye, Between(0.6f, 1.4f));
            return;
        }
        float nervous = Who == Speaker.Nerd ? 0.45f : 0.12f;
        if (choice < nervous)
        {
            isPoint = true;
            point = Gait.Walker.Head.position + transform.rotation * Quaternion.Euler(Between(-28f, 8f), Between(-66f, 66f), 0f) * Vector3.forward * 5f;
        }
        else if (choice < nervous + 0.25f && IsAhead(Leader.Eye)) watched = Leader.Eye;
        else if (choice < nervous + 0.4f)
        {
            Companion other = Everybody[chance.Next(Everybody.Count)];
            if (other != this && IsAhead(other.Gait.Walker.Head)) watched = other.Gait.Walker.Head;
        }
        else if (Sights.Length > 0)
        {
            Transform thing = Sights[chance.Next(Sights.Length)];
            if (IsAhead(thing)) watched = thing;
        }
    }

    // Only a reason turns the whole body, not a glance.
    bool IsAhead(Transform thing) => Vector3.Angle(Flat(thing.position - transform.position), transform.forward) < 65f;
}
