using System;
using System.Collections.Generic;
using UnityEngine;

public enum NpcDoing { Stand, Follow, Visit, Sit, Rise, Go, Aside, Back, Mistake, Perform }

// What everybody can see somebody do. This one number is all that is sent of it. After Sit come the bits, see NpcBits and NpcPose.
public enum NpcAct : byte { None, Photo, Pictures, Flex, Wink, Squats, Lift, Hips, Startled, Sit, Mirror, Curl, TooClose, Pat, Stretch, Sideways, CloseUp, Copy, Knight, Stamp, Spot, HighFive, StandStill }

// The choices and the steps of one friend. Knows nothing of Unity but its numbers, so it can be tried out without the game.
public partial class NpcMind
{
    const float Fastest = 4.6f, Personal = 1.05f, Shoulders = 0.3f, BeforeChair = 0.75f, GuardsFor = 1.8f;
    // How far the head goes in degrees, and from where on a look is let go.
    const float Neck = 50f, MostUp = 25f, LetsGo = 80f, Straight = 15f;
    static readonly float[] Detours = { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f };

    public readonly NpcPerson Me;
    readonly NpcWorld world;
    readonly NpcNature nature;
    public NpcNature Nature => nature;
    readonly System.Random chance;

    // What comes out
    public Vector3 Velocity { get; private set; }
    public float Turn { get; private set; }
    public Vector3 LookAt { get; private set; }
    public bool HasLook { get; private set; }
    public NpcAct Act { get; private set; }
    public float Seat { get; private set; }
    // Has to be put here at once; nobody can see either place. Whoever moves the body makes it null again.
    public Vector3? PutAt;
    // Somebody wants in where only the friends belong: this is where to stand in the way, for a moment.
    public Vector3? Guard;

    public NpcDoing Doing { get; private set; }
    public NpcPerson Leader { get; private set; }
    public string Scene { get; private set; } = "";
    // Down onto a chair and up again: straight through it, without bumping.
    public bool Glides => Doing == NpcDoing.Sit || Doing == NpcDoing.Rise;
    public bool IsOrdered => order != null || seat != null && !isOwnSeat;
    public bool IsIdle => Doing == NpcDoing.Stand && Act == NpcAct.None && world.Talk.Speaking != Me.Who;

    readonly List<Vector3> way = new List<Vector3>();
    readonly Dictionary<NpcThing, float> seen = new Dictionary<NpcThing, float>();
    readonly HashSet<string> rooms = new HashSet<string>();
    readonly List<(float at, Action what)> later = new List<(float, Action)>();
    NpcPerson chosen, watchedPerson;
    NpcThing thing, scare, watchedThing, shared, glanced;
    NpcGround here;
    Speaker? listensTo;
    Vector3? order, seat;
    (float turn, NpcAct act, float seconds)? task; // what to do at the place of the order
    Vector3 goal, faced, rise, watchedPoint, turnsTo;
    float seatTurn, curious, restless, tired, fear, since, orderedAt, acting, leash, untilChoice, untilRoute, untilThought, untilIdle, untilScare, untilGlance, untilBump, turnSpeed, stuck, lost, side = 1f, otherIsCloser, stared, hostAt = -1f, eyesOn, untilListen, strained, neck, guarded, through;
    bool isOwnSeat, isPoint, faces, turnsBody, hasWay = true, isLate, mayMistake;

    public NpcMind(NpcWorld world, NpcPerson me, NpcNature nature, int seed)
    {
        (this.world, Me, this.nature, chance) = (world, me, nature, new System.Random(seed));
        (curious, restless, leash, goal) = (Between(0.2f, 0.7f), Between(0f, 0.5f), nature.Leash + 1f, me.Place);
        (untilIdle, untilGlance) = (Between(40f, 90f), Between(0.5f, 2f));
    }

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static Vector3 Turned(Vector3 v, float degrees)
    {
        float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
        return new Vector3(v.x * cos + v.z * sin, v.y, -v.x * sin + v.z * cos);
    }

    static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

    // ---- For the story. Following nobody means: with whichever player is closest.

    public void Follow(NpcPerson whom)
    {
        (chosen, order, task) = (whom, null, null);
        GetUp();
        // What they were looking at can wait: the tour begins.
        if (whom != null && !Glides) Go(NpcDoing.Follow);
    }

    public void GoInto(Vector3 place)
    {
        GetUp();
        (order, goal, orderedAt, lost, guarded, task, untilBit) = (place, place, world.Time, 0f, 0f, null, Latest);
        if (Doing != NpcDoing.Rise) Go(NpcDoing.Go);
    }

    public void Perform(Vector3 place, float turn, NpcAct act, float seconds)
    {
        GoInto(place);
        task = (turn, act, seconds);
    }

    // On the floor below the middle of the seat; the turn is the way the chair faces.
    public void SitOn(Vector3 place, float turn, float high)
    {
        GetUp();
        (seat, seatTurn, Seat, order, task, orderedAt, lost) = (place, turn, high, null, null, world.Time, 0f);
        goal = place + Turned(Vector3.forward, turn) * BeforeChair;
        if (Doing != NpcDoing.Rise) Go(NpcDoing.Go);
    }

    // A room moved: ways and goals of before are worth nothing.
    public void Forget()
    {
        way.Clear();
        untilRoute = 0f;
        if (!Glides) Stand(nature.Leash + 1f);
    }

    public bool CanAnswer(NpcMind who) => who != null && (who.Me.Place - Me.Place).magnitude < 7f && world.Map.On(who.Me.Place) == world.Map.On(Me.Place);

    void Later(float seconds, Action what) => later.Add((world.Time + seconds, what));

    // Nobody reacts at once.
    float Late => Between(nature.LateShort, nature.LateLong) * (1f - 0.4f * fear);

    public void Step(float delta)
    {
        Turn = Me.Turn;
        since += delta;
        for (int i = later.Count - 1; i >= 0; i--)
        {
            if (later[i].at > world.Time) continue;
            Action what = later[i].what;
            later.RemoveAt(i);
            what();
        }
        ChooseLeader(delta);
        if (Leader == null) return;
        Feel(delta);
        StepBit(delta);
        Decide(delta);
        Walk(delta);
        Attend(delta);
    }

    void ChooseLeader(float delta)
    {
        if (chosen != null)
        {
            Leader = chosen;
            return;
        }
        NpcPerson nearest = null;
        float closest = 1e9f;
        foreach (NpcPerson person in world.People)
        {
            float far = (person.Place - Me.Place).magnitude;
            if (person.IsPlayer && person.IsHere && far < closest) (nearest, closest) = (person, far);
        }
        // Not back and forth between two players who walk together.
        bool isBetter = Leader != null && nearest != Leader && closest + 3f < (Leader.Place - Me.Place).magnitude;
        otherIsCloser = isBetter ? otherIsCloser + delta : 0f;
        if (Leader == null || !Leader.IsPlayer || !Leader.IsHere || otherIsCloser > 2.5f) Leader = nearest;
    }

    // ---- What comes in.

    void Feel(float delta)
    {
        bool isResting = Doing == NpcDoing.Stand && Leader.Still > 1f;
        fear = Mathf.Max(0f, fear - 0.03f * delta);
        curious = Mathf.Min(1.5f, curious + nature.Curious * delta);
        tired = Mathf.Min(1.5f, tired + nature.Tired * delta);
        if (isResting) restless = Mathf.Min(1.5f, restless + nature.Restless * delta);
        untilScare -= delta;
        untilBump -= delta;
        if (world.Talk.Speaking == null) untilIdle -= delta;
        if (untilIdle < 0f && isResting && !IsOrdered)
        {
            untilIdle = Between(70f, 150f);
            world.Talk.Ask(Me.Who, "idle", 1f, 0f);
        }

        NpcGround room = here = world.Map.On(Me.Place);
        if (room != null && room.Name != Scene)
        {
            Scene = room.Name;
            // Not about the room where they stand when the game starts.
            if (rooms.Add(Scene) && rooms.Count > 1) world.Talk.Ask(Me.Who, room.Room(Me.Place) < 1.7f ? "corridor.enter" : "room.enter", 1.2f, Between(0.8f, 2.5f), 5f);
        }

        foreach (NpcPerson person in world.People)
        {
            Vector3 to = Flat(person.Place - Me.Place);
            if (person.Who == Speaker.Host) Meet(person, to);
            else if (person.IsPlayer && untilBump < 0f && to.magnitude < 0.6f && Vector3.Dot(person.Speed, to) < -0.4f * to.magnitude)
            {
                untilBump = 30f;
                world.Talk.Ask(Me.Who, "player.bump", 2f, 0.2f);
                Watch(person, 1.5f);
            }
        }
    }

    // The host is polite and comes too close.
    void Meet(NpcPerson host, Vector3 to)
    {
        bool isNear = host.IsHere && to.magnitude < 9f;
        if (isNear) hostAt = world.Time;
        else if (hostAt >= 0f && world.Time - hostAt > 2f)
        {
            hostAt = -1f;
            world.Talk.Ask(Me.Who, "host.gone", 1.5f, Late, 6f);
        }
        float close = Leader == host ? 1f : 2f;
        if (!isNear || to.magnitude > close || Mathf.Abs(host.Place.y - Me.Place.y) > 1.5f || Doing == NpcDoing.Back || Glides || isLate || bit != null && bit.IsAsked) return;
        isLate = true;
        Later(Late, () =>
        {
            isLate = false;
            Watch(host, Between(2f, 3.5f));
            fear = Mathf.Min(1f, fear + 0.35f);
            if (!Glides && Back(Flat(Me.Place - host.Place), close + 0.6f)) world.Talk.Ask(Me.Who, "host.near", 1.5f, 0.6f);
        });
    }

    public void Hear(string kind, Vector3 place, float loudness)
    {
        float far = (place - Me.Place).magnitude;
        if (far > 8f + loudness * 25f) return;
        // Not everybody at the same moment.
        float late = Late + nature.Row * 0.15f;
        // Sometimes it seemed to come from the other side.
        if (Between(0f, 1f) < 0.22f && kind != "clock")
        {
            Vector3 wrong = Me.Eye + Turned(place - Me.Eye, Between(110f, 200f));
            Later(late, () => Watch(wrong, 0.9f));
            late += Between(0.6f, 0.9f);
        }
        Later(late, () =>
        {
            fear = Mathf.Min(1f, fear + loudness * nature.Jumpy * 0.6f);
            // Nobody goes on with that after a bang.
            if (bit != null && !bit.IsAsked && loudness > 0.5f) End();
            Watch(place, Between(1.5f, 3f));
            if (loudness > 0.7f && far < 12f && !Glides && !IsOrdered && Back(Flat(Me.Place - place), Between(0.5f, 0.9f))) faces = false;
        });
        world.Talk.Ask(Me.Who, "sound." + kind, 1f + loudness, late + 0.5f);
    }

    public void See(string trigger, Vector3 place)
    {
        if ((place - Me.Place).magnitude > 8f || world.Map.On(place) != world.Map.On(Me.Place)) return;
        Later(Late, () => Watch(place + Vector3.up, Between(1.5f, 3f)));
        world.Talk.Ask(Me.Who, trigger, 1.5f, Late + 0.6f);
    }

    // Backwards, with the eyes on it. False when there is a wall.
    bool Back(Vector3 away, float metres)
    {
        if (away == Vector3.zero) away = Me.Travel;
        foreach (float detour in Detours)
        {
            Vector3 to = Me.Place + Turned(away.normalized, detour) * metres;
            if (!world.Map.Stands(to, Shoulders, out Vector3 floor) || !world.Map.Sees(Me.Place, floor) || world.Map.IsDoorway(floor) || IsTaken(floor)) continue;
            Go(NpcDoing.Back);
            goal = floor;
            Begin(NpcAct.Startled, 0.9f);
            return true;
        }
        return false;
    }

    // ---- The choice.

    void Decide(float delta)
    {
        Vector3 me = Me.Place, away = Flat(me - Leader.Place);
        bool isLevel = Mathf.Abs(me.y - Leader.Place.y) < 1.2f, isStrolling = Leader.Still < 0.3f, isTour = !Leader.IsPlayer;
        if (order != null) Obey(delta);
        float far = isLevel ? away.magnitude : 99f, left = Flat(goal - me).magnitude;
        if (Act != NpcAct.None && Act != NpcAct.Sit && (acting -= delta) < 0f) Finish();

        if (Doing != NpcDoing.Aside && Doing != NpcDoing.Back && !Glides && StepsAside()) return;
        if (CatchUp(delta, far)) return;

        switch (Doing)
        {
            case NpcDoing.Stand:
                if (bit != null) break;
                if (IsOrdered)
                {
                    if (seat != null || left > 0.45f) Go(NpcDoing.Go);
                }
                // With the host they walk on as soon as he does.
                else if (isTour && isStrolling && far > 1.6f) Go(NpcDoing.Follow);
                else if ((far > leash * (1f - 0.3f * fear) || isStrolling && far > 1.5f && world.Map.IsDoorway(me)) && !isLate) Starts();
                else if (!isStrolling && world.Map.IsDoorway(me) && Leaves()) break;
                else if (!isTour && Leader.Still > 2f && !IsHostNear && (untilThought -= delta) < 0f)
                {
                    untilThought = 1f;
                    Think();
                }
                break;
            case NpcDoing.Follow:
                if ((untilChoice -= delta) < 0f)
                {
                    untilChoice = 0.4f;
                    Choose();
                    left = Flat(goal - me).magnitude;
                }
                if (Doing == NpcDoing.Follow && !isStrolling && left < 0.35f && Mathf.Abs(goal.y - me.y) < 1f) Stand(nature.Leash);
                break;
            case NpcDoing.Mistake:
                if (left > 0.5f && since < 5f) break;
                Stand(99f);
                Watch(Me.Eye + Turned(Me.Travel, Between(-60f, 60f)) * 4f, 0.8f);
                Later(Between(0.7f, 1.2f), () =>
                {
                    leash = nature.Leash;
                    if (Doing != NpcDoing.Stand || IsOrdered) return;
                    Go(NpcDoing.Follow);
                    world.Talk.Ask(Me.Who, "mistake.back", 1.3f, 0.6f);
                });
                break;
            case NpcDoing.Visit:
                if (far > 6f || IsHostNear) Starts();
                else if (left < 0.3f) Arrive();
                break;
            case NpcDoing.Go:
                // A chair of their own choice is not worth staying behind for.
                if (isOwnSeat && far > 6f) GetUp();
                else if (Mathf.Abs(goal.y - me.y) > 1f || left > (seat == null ? 0.3f : 0.2f)) break;
                else if (seat is Vector3 chair) SitDown(chair);
                else
                {
                    Stand(1e9f);
                    // Turned to who brought them here, or to what they came for.
                    (faced, faces) = (Leader.Place, true);
                    if (task == null) break;
                    faced = me + Turned(Vector3.forward, task.Value.turn) * 3f;
                    Begin(task.Value.act, task.Value.seconds);
                }
                break;
            case NpcDoing.Sit:
                // Up again when the others leave, unless the story put them there.
                if (isOwnSeat && since > 2f && (far > 6f || isStrolling && far > 2.5f)) GetUp();
                break;
            case NpcDoing.Rise:
                if (left < 0.08f || since > 6f) Stand(nature.Leash);
                break;
            case NpcDoing.Aside:
                if (left < 0.15f || since > 1.2f) Stand(Mathf.Clamp(leash, nature.Leash, nature.Leash + 1.5f));
                break;
            case NpcDoing.Back:
                if (left < 0.12f || since > 1.3f) Stand(Mathf.Clamp(far + 0.8f, nature.Leash, nature.Leash + 2.5f));
                break;
        }
        // Whoever gets nowhere stops trying for a while; an order is tried again another way around.
        stuck = Doing != NpcDoing.Stand && !Glides && !Waits() && Me.Speed.magnitude < 0.12f && since > 0.6f ? stuck + delta : 0f;
        if (stuck < 1.2f) return;
        (stuck, untilRoute, side) = (0f, 0f, -side);
        // Whoever has to be somewhere does not wait for a player who stands in the way.
        if (IsOrdered) through = 1.5f;
        if (Doing != NpcDoing.Go) Stand(Mathf.Clamp(far + 0.8f, nature.Leash, nature.Leash + 2.5f));
    }

    bool IsHostNear => hostAt >= 0f;

    // Where they were sent, or for a moment in the way of somebody who wants in as well.
    void Obey(float delta)
    {
        if (Guard != null) guarded += delta;
        if (bit == null && Doing == NpcDoing.Stand || Doing == NpcDoing.Go) goal = Guard != null && guarded < GuardsFor ? Guard.Value : order.Value;
    }

    void Go(NpcDoing what)
    {
        (Doing, since, stuck, untilRoute, untilChoice, hasWay) = (what, 0f, 0f, 0f, 0f, true);
        way.Clear();
        if (what != NpcDoing.Visit) thing = null;
        if (what == NpcDoing.Back) return;
        (Act, faces, scare) = (NpcAct.None, false, null);
    }

    void Stand(float longest)
    {
        (Doing, leash, since, stuck, untilThought) = (NpcDoing.Stand, longest, 0f, 0f, Between(1f, 4f));
        // What was asked and got interrupted goes on.
        if (order != null) goal = order.Value;
        else if (seat != null) goal = seat.Value + Turned(Vector3.forward, seatTurn) * BeforeChair;
        else goal = Me.Place;
        if (seat != null && isOwnSeat) (seat, isOwnSeat) = (null, false);
        way.Clear();
    }

    // Sees a moment later that the others are leaving.
    void Starts()
    {
        if (Doing == NpcDoing.Visit) Stand(nature.Leash + 1.5f);
        isLate = true;
        Later(Late * 0.7f, () =>
        {
            isLate = false;
            if (Doing == NpcDoing.Stand && !IsOrdered) Go(NpcDoing.Follow);
        });
    }

    void Begin(NpcAct act, float seconds) => (Act, acting) = (act, seconds);

    // A few wishes; one of the best three wins, not always the best.
    void Think()
    {
        if (fear > 0.6f || Act != NpcAct.None || bit != null) return;
        var ideas = new List<(float worth, Action what)>();
        foreach (NpcThing one in world.Things)
        {
            float far = Flat(one.Place - Me.Place).magnitude, near = 1f / (1f + far * 0.12f);
            // Those are only there for the bits.
            if (one.Kind == "table" || one.Kind == "desk" || one.Kind == "weight") continue;
            if (far > 11f || Flat(one.Place - Leader.Place).magnitude > 8f || Mathf.Abs(one.Place.y - Me.Place.y) > 1f) continue;
            if (world.Friends.Exists(f => f != this && f.thing == one) || here != world.Map.On(one.Place + one.Front * 1.3f)) continue;
            float news = seen.TryGetValue(one, out float last) ? Mathf.Clamp01((world.Time - last - 60f) / 400f) : 1f;
            float worth = curious * nature.Taste(one.Kind) * news * near;
            if (one.Kind == "chair") worth = tired * near * 0.8f;
            if (one.Kind == "chair" && IsTaken(one.Place)) continue;
            if (worth > 0.35f) ideas.Add((worth, one.Kind == "chair" ? () => Rest(one) : (Action)(() => Visit(one))));
        }
        if (restless > 0.5f && Leader.Still > 4f) ideas.Add((restless * 0.8f, Play));
        if (ideas.Count == 0) return;
        ideas.Sort((a, b) => b.worth.CompareTo(a.worth));
        int count = Mathf.Min(3, ideas.Count), pick = 0;
        float at = 0f;
        for (int i = 0; i < count; i++) at += ideas[i].worth;
        at = Between(0f, at);
        while (pick < count - 1 && (at -= ideas[pick].worth) > 0f) pick++;
        ideas[pick].what();
    }

    void Visit(NpcThing one)
    {
        seen[one] = world.Time;
        // Whoever wants to lift it has to be able to reach it.
        float near = one.Kind == "heavy" && IsBro ? ArmsReach : 1.15f;
        // Beside whoever already looks at it, and not in the chain.
        foreach (float turn in Detours)
        {
            Vector3 spot = one.Place + Turned(one.Front, turn * 0.7f) * (near + Mathf.Abs(turn) * 0.004f);
            if (!world.Map.Stands(spot, Shoulders + 0.05f, out Vector3 floor) || world.Map.IsDoorway(floor) || IsTaken(floor) || IsBetweenPlayers(floor)) continue;
            Go(NpcDoing.Visit);
            (thing, goal) = (one, floor);
            Watch(one, 6f);
            return;
        }
    }

    void Arrive()
    {
        NpcThing one = thing;
        Stand(nature.Leash + 1.5f);
        (curious, faced, faces) = (0f, one.Middle, true);
        Watch(one, Between(3f, 4.5f));
        bool isBro = Me.Who == Speaker.Bro, isAdmirer = one.Kind == "armour" || one.Kind == "mirror" || one.Kind == "statue";
        if (!isBro) Begin(NpcAct.Photo, 3f);
        else if (one.Kind == "portrait") Begin(NpcAct.Wink, 2.6f);
        else if (isAdmirer) Begin(NpcAct.Flex, 3.4f);
        else if (one.Kind == "heavy") Begin(NpcAct.Lift, SecondsOf(NpcAct.Lift));
        else Begin(NpcAct.Hips, 5f);
        // The armour moved, or did it.
        if (isBro && untilScare < 0f && (isAdmirer || one.Kind == "portrait") && Between(0f, 1f) < 0.45f) (scare, untilScare) = (one, Between(150f, 300f));
        else world.Talk.Ask(Me.Who, one.Kind == "heavy" && isBro ? "play.lift" : "look." + one.Kind, 1.3f, isBro ? 1.2f : 2.1f, 6f);
    }

    void Play()
    {
        restless = 0f;
        bool isBro = Me.Who == Speaker.Bro;
        Begin(isBro ? NpcAct.Squats : NpcAct.Pictures, isBro ? 9f : 6f);
        world.Talk.Ask(Me.Who, isBro ? "play.squats" : "play.pictures", 1.2f, isBro ? 8.5f : 3f, 6f);
    }

    void Finish()
    {
        NpcThing one = scare;
        (Act, faces, thing, scare) = (NpcAct.None, false, null, null);
        // Done looking: from now on it counts again how far the others are.
        leash = Mathf.Min(leash, nature.Leash + 1.5f);
        if (one == null || Doing != NpcDoing.Stand || !Back(Flat(Me.Place - one.Place), 1.2f)) return;
        fear = Mathf.Min(1f, fear + 0.4f);
        Watch(one, 3f);
        world.Talk.Ask(Me.Who, "scared." + one.Kind, 2f, 0.35f);
    }

    void Rest(NpcThing chair)
    {
        if (!world.Map.Stands(chair.Place + chair.Front * BeforeChair, 0.2f, out _)) return;
        SitOn(chair.Place, Heading(chair.Front), chair.Seat);
        (isOwnSeat, thing) = (true, chair);
    }

    void SitDown(Vector3 chair)
    {
        (rise, tired) = (Me.Place, 0f);
        NpcThing one = thing;
        Go(NpcDoing.Sit);
        (goal, Act, thing) = (chair, NpcAct.Sit, one);
        world.Talk.Ask(Me.Who, "sit.down", 1.1f, 1.5f);
    }

    void GetUp()
    {
        (seat, isOwnSeat) = (null, false);
        if (Doing == NpcDoing.Sit)
        {
            Go(NpcDoing.Rise);
            goal = rise;
        }
        else if (Doing == NpcDoing.Go) Stand(nature.Leash);
    }

    // ---- Where to walk.

    void Choose()
    {
        if (Leader.Still < 0.05f) mayMistake = since > 3f;
        // Now and then somebody walks on a few metres before they notice that the others stopped.
        else if (mayMistake)
        {
            mayMistake = false;
            Vector3 on = Me.Place + Me.Travel * Between(3f, 4.5f);
            if (Me.Speed.magnitude > 0.9f && Between(0f, 1f) < 0.15f && world.Map.Stands(on, 0.5f, out on) && world.Map.Sees(Me.Place, on) && !world.Map.IsDoorway(on) && Beside(Me.Place, on, Leader.Place) > 0.8f)
            {
                Go(NpcDoing.Mistake);
                goal = on;
                return;
            }
        }
        NpcGround room = world.Map.On(Leader.Place);
        bool isNarrow = room == null || room != world.Map.On(Me.Place) || room.Room(Leader.Place) < 1.7f || world.Map.IsDoorway(Leader.Place);
        if (isNarrow || !InRing(out Vector3 spot)) spot = InRow();
        goal = spot;
    }

    // One behind the other, over the same floor as the leader.
    Vector3 InRow()
    {
        int before = 0;
        foreach (NpcMind friend in world.Friends) if (friend != this && friend.Leader == Leader && friend.nature.Row < nature.Row && !friend.IsOrdered) before++;
        float back = (Leader.IsPlayer ? 1.35f : 1.9f) + before * 1.15f;
        bool isStill = Leader.Still > 0.4f;
        for (int i = 0; i < 10; i++, back += 0.5f)
        {
            bool isLong = Leader.Behind(back, out Vector3 spot);
            // Standing still they leave the middle free.
            Vector3 across = Vector3.Cross(Vector3.up, Leader.Travel) * (before % 2 == 0 ? 0.6f : -0.6f);
            if (isStill && world.Map.Stands(spot + across, Shoulders, out Vector3 beside)) spot = beside;
            if (isStill && (world.Map.IsDoorway(spot) || IsTaken(spot) || Flat(spot - Leader.Place).magnitude < 1f) && isLong) continue;
            // No trail yet: stay, unless that is in another room.
            return isLong || world.Map.On(Me.Place) != world.Map.On(Leader.Place) ? spot : Me.Place;
        }
        return Me.Place;
    }

    // Around the leader, like a friend who looks where there is room.
    bool InRing(out Vector3 best)
    {
        best = Vector3.zero;
        float lowest = 1e9f, much = (1f - 0.25f * fear) * (Leader.IsPlayer ? 1f : 1.25f);
        Vector3 middle = Leader.Place + Leader.Speed * 0.3f, me = Me.Place;
        for (int i = 0; i < 24; i++)
        {
            float turn = i / 2 * 30f, radius = (i % 2 == 0 ? nature.Near : nature.Far) * much;
            if (!world.Map.Stands(middle + Turned(Leader.Travel, turn) * radius, 0.4f, out Vector3 spot) || world.Map.IsDoorway(spot) || IsTaken(spot) || !world.Map.Sees(spot, Leader.Place)) continue;
            float score = Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0f, turn)) - nature.Angle) / 60f + Flat(spot - me).magnitude * 0.16f + Flat(spot - goal).magnitude * 0.35f;
            // Never past the nose of the player, not in the middle of the view, and not in the chain.
            if (Beside(me, spot, Leader.Place) < 0.9f) score += 1.4f;
            if (Vector3.Angle(Flat(spot - Leader.Place), Flat(Leader.View)) < 22f) score += 1.5f;
            if (IsBetweenPlayers(spot)) score += 2.5f;
            // Going on from here would mean a wall.
            if (Leader.Still < 0.3f && !world.Map.Stands(spot + Leader.Travel * 1.2f, 0.2f, out _)) score += 0.8f;
            if (score < lowest) (lowest, best) = (score, spot);
        }
        return lowest < 1e9f;
    }

    // How far somebody is from the line between a and b.
    static float Beside(Vector3 a, Vector3 b, Vector3 who)
    {
        Vector3 line = Flat(b - a), to = Flat(who - a);
        return (to - line * Mathf.Clamp01(Vector3.Dot(to, line) / Mathf.Max(0.01f, line.sqrMagnitude))).magnitude;
    }

    // The players can be tied to each other.
    bool IsBetweenPlayers(Vector3 spot)
    {
        NpcPerson first = null;
        foreach (NpcPerson person in world.People)
        {
            if (!person.IsPlayer || !person.IsHere) continue;
            if (first != null && Flat(first.Place - person.Place).magnitude < 3f && Beside(first.Place, person.Place, spot) < 0.8f) return true;
            first = person;
        }
        return false;
    }

    bool IsTaken(Vector3 spot, NpcMind but = null)
    {
        foreach (NpcMind friend in world.Friends)
            if (friend != this && friend != but && Vector3.Distance(friend.Doing == NpcDoing.Stand || friend.Glides ? friend.Me.Place : friend.goal, spot) < Personal) return true;
        foreach (NpcPerson person in world.People)
            if (person.IsHere && person != Leader && (person.IsPlayer || person.Who == Speaker.Host) && Vector3.Distance(person.Place, spot) < (person.IsPlayer ? Personal : 2.2f)) return true;
        return false;
    }

    // Out of a doorway, to the first free place beside it.
    bool Leaves()
    {
        for (float far = 1f; far < 4f; far += 0.5f)
            for (int i = 0; i < 12; i++)
            {
                if (!world.Map.Stands(Me.Place + Turned(Vector3.forward, i * 30f) * far, Shoulders, out Vector3 spot) || world.Map.IsDoorway(spot) || IsTaken(spot) || !world.Map.Sees(Me.Place, spot)) continue;
                Go(NpcDoing.Aside);
                goal = spot;
                return true;
            }
        return false;
    }

    // Somebody comes straight at them. Between two walls that means going flat against one.
    bool StepsAside()
    {
        foreach (NpcPerson person in world.People)
        {
            if (!person.IsHere || !person.IsPlayer && person.Who != Speaker.Host || person.Speed.magnitude < 0.5f || Mathf.Abs(person.Place.y - Me.Place.y) > 1.2f) continue;
            Vector3 away = Flat(Me.Place - person.Place), towards = person.Speed - Velocity, on = person.Speed.normalized, across = Vector3.Cross(Vector3.up, on);
            float when = Vector3.Dot(away, towards) / Mathf.Max(0.01f, towards.sqrMagnitude);
            if (away.magnitude > 2.6f || when <= 0f || when > 1.2f || (away - towards * when).magnitude > 0.7f || Vector3.Dot(away, on) < 0f) continue;
            float off = Vector3.Dot(away, across), where = off >= 0f ? 1f : -1f;
            Go(NpcDoing.Aside);
            foreach (float much in new[] { 0.95f, -0.95f, 0.75f, -0.75f })
            {
                Vector3 spot = Me.Place + across * (where * much - off) + on * 0.25f;
                if (!world.Map.Stands(spot, 0.28f, out goal)) continue;
                return true;
            }
            goal = Me.Place + on * 1.6f;
            return true;
        }
        return false;
    }

    // Left behind, or no way there: first faster, then on from somewhere behind the players where nobody looks.
    bool CatchUp(float delta, float far)
    {
        bool isLost = IsOrdered ? Doing == NpcDoing.Go && (!hasWay || world.Time - orderedAt > 12f) : far > 13f || Doing == NpcDoing.Follow && !hasWay;
        lost = isLost ? lost + delta : Mathf.Max(0f, lost - delta);
        if (lost < 3f || Glides || world.IsSeen(Me.Place)) return false;
        if (IsOrdered)
        {
            // Must always get there.
            if (world.IsSeen(goal)) return false;
            (PutAt, lost) = (goal, 0f);
            return true;
        }
        for (float back = 5f; back < 20f && Leader.Behind(back, out Vector3 spot); back += 1f)
        {
            if (!world.Map.Stands(spot, Shoulders, out spot) || world.IsSeen(spot) || IsTaken(spot)) continue;
            // Steps must not begin right behind somebody.
            if (world.People.Exists(p => p.IsPlayer && Flat(p.Place - spot).magnitude < 4.5f) || !world.Map.Route(spot, Leader.Place, way)) continue;
            Go(NpcDoing.Follow);
            (PutAt, goal, lost) = (spot, Leader.Place, 0f);
            world.Talk.Ask(Me.Who, "follow.lost", 1.4f, 2.5f, 6f);
            return true;
        }
        return false;
    }

    // ---- The steps.

    void Walk(float delta)
    {
        Vector3 me = Me.Place, wanted = Vector3.zero;
        if (Glides)
        {
            Velocity = Vector3.ClampMagnitude(Flat(goal - me) / Mathf.Max(delta, 0.05f), 0.9f);
            // Not through a player who stands there.
            if (world.People.Exists(p => p.IsPlayer && p.IsHere && Flat(p.Place - me).magnitude < 0.75f && Vector3.Dot(p.Place - me, Velocity) > 0f)) Velocity = Vector3.zero;
            Turn = Mathf.MoveTowardsAngle(Me.Turn, seatTurn, 220f * delta);
            return;
        }
        float aside = Slip(Flat(Velocity).normalized, delta);
        bool isBacking = Doing == NpcDoing.Aside || Doing == NpcDoing.Back;
        if (Doing != NpcDoing.Stand && !Waits())
        {
            Lead(delta, isBacking);
            if (way.Count > 0 && Flat(way[0] - me).magnitude > 0.05f)
            {
                Vector3 to = Flat(way[0] - me), ahead = isBacking ? to.normalized : Around(to.normalized, to.magnitude);
                float left = to.magnitude, lead = Doing == NpcDoing.Follow ? Leader.Speed.magnitude : 0f;
                for (int i = 1; i < way.Count; i++) left += Flat(way[i] - way[i - 1]).magnitude;
                // Slows down in time, and falls in with somebody who walks.
                float most = Mathf.Clamp(lead * 1.4f, left > 7f ? 3.4f : Doing == NpcDoing.Visit || Doing == NpcDoing.Perform ? 1.35f : Doing == NpcDoing.Go && !isOwnSeat ? 3f : 2.3f, Fastest);
                float fast = isBacking ? 2.2f : Mathf.Min(Mathf.Max(1.25f, lead) + Mathf.Max(0f, left - 1f) * 0.7f, Mathf.Sqrt(3.4f * left) + lead * 0.95f, most);
                if (!isBacking)
                {
                    // First turns, then goes.
                    fast *= Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(35f, 110f, Mathf.Abs(Mathf.DeltaAngle(Me.Turn, Heading(ahead) + aside))));
                    Turn = Mathf.SmoothDampAngle(Me.Turn, Heading(ahead) + aside, ref turnSpeed, 0.2f, 280f, delta);
                }
                wanted = ahead * fast;
            }
        }
        if ((Doing == NpcDoing.Stand || isBacking) && (faces || turnsBody)) Turn = Mathf.SmoothDampAngle(Me.Turn, Heading((faces ? faced : turnsTo) - me), ref turnSpeed, 0.3f, isBacking ? 280f : 140f, delta);
        else if (Doing == NpcDoing.Stand) turnSpeed = 0f;

        // Nobody stands inside somebody else.
        through -= delta;
        foreach (NpcPerson person in world.People)
        {
            if (through > 0f) break;
            Vector3 away = Flat(me - person.Place);
            float room = person.IsPlayer ? 0.7f : 0.6f;
            if (person == Me || !person.IsHere || away.magnitude > room || Mathf.Abs(me.y - person.Place.y) > 1f) continue;
            wanted += (away.magnitude > 0.01f ? away.normalized : Turned(Vector3.forward, Me.Turn + 90f)) * (room - away.magnitude) * 5f;
        }
        Velocity = Vector3.MoveTowards(Velocity, wanted, (isBacking ? 11f : 5.5f) * delta);
        // Never pushes a player.
        foreach (NpcPerson person in world.People)
        {
            Vector3 to = Flat(person.Place - me);
            if (through > 0f || !person.IsPlayer || to.magnitude > 0.8f || to.magnitude < 0.01f || Mathf.Abs(me.y - person.Place.y) > 1f) continue;
            float into = Vector3.Dot(Velocity, to.normalized) - Mathf.Max(0f, Vector3.Dot(person.Speed, to.normalized));
            if (into > 0f) Velocity -= to.normalized * into;
        }
        if (Doing == NpcDoing.Stand && Velocity.magnitude < 0.03f) Velocity = Vector3.zero;
    }

    // Keeps the way up to date and drops the corners that are reached.
    void Lead(float delta, bool isBacking)
    {
        if ((untilRoute -= delta) < 0f || way.Count == 0)
        {
            untilRoute = 0.35f;
            way.Clear();
            if (isBacking) way.Add(goal);
            else hasWay = world.Map.Route(Me.Place, goal, way);
        }
        else if (Doing == NpcDoing.Follow && way.Count == 1 && Leader.Still < 0.3f) way[0] += Leader.Speed * delta;
        while (way.Count > 1 && Flat(way[0] - Me.Place).magnitude < 0.35f) way.RemoveAt(0);
    }

    // In a narrow place the leader comes back towards them: against the wall until they are past.
    bool Waits()
    {
        if (Doing != NpcDoing.Follow || Leader.Speed.magnitude < 0.5f) return false;
        Vector3 to = Flat(Me.Place - Leader.Place);
        return to.magnitude < 3.5f && Vector3.Angle(to, Leader.Speed) < 40f && !world.Map.IsDoorway(Me.Place) && world.Map.On(Me.Place) is NpcGround room && room.Room(Me.Place) < 1.7f;
    }

    // The nearest free direction to the one that is wanted.
    Vector3 Around(Vector3 to, float part)
    {
        foreach (NpcPerson person in world.People)
        {
            Vector3 there = Flat(person.Place - Me.Place), across = Vector3.Cross(Vector3.up, to);
            float along = Vector3.Dot(there, to), off = Vector3.Dot(there, across);
            if (person == Me || !person.IsHere || along < 0f || along > Mathf.Min(1.8f, part + 0.3f) || Mathf.Abs(off) > 0.8f || Mathf.Abs(person.Place.y - Me.Place.y) > 1.2f) continue;
            to = (to + across * (off > 0f ? -1f : 1f) * (0.8f - Mathf.Abs(off)) * 1.5f / Mathf.Max(0.5f, along)).normalized;
        }
        // The floors of two rooms end at the threshold; there it is always straight on.
        if (world.Map.IsDoorway(Me.Place)) return to;
        float reach = Mathf.Min(0.6f, part);
        foreach (float detour in Detours)
        {
            Vector3 there = Turned(to, detour * side);
            if (!world.Map.Stands(Me.Place + there * reach, 0.25f, out _)) continue;
            // Keeps going around on the same side.
            if (detour < 0f) side = -side;
            return there;
        }
        return to;
    }

    // ---- Where the eyes are.

    void Watch(NpcPerson who, float seconds) => (watchedPerson, watchedThing, isPoint, untilGlance) = (who, null, false, seconds);
    void Watch(NpcThing what, float seconds) => (watchedPerson, watchedThing, isPoint, untilGlance) = (null, what, false, seconds);
    void Watch(Vector3 point, float seconds) => (watchedPerson, watchedThing, watchedPoint, isPoint, untilGlance) = (null, null, point, true, seconds);
    void LookAhead(float seconds) => (watchedPerson, watchedThing, isPoint, untilGlance) = (null, null, false, seconds);

    void Attend(float delta)
    {
        untilGlance -= delta;
        Listen(delta);
        Notice(delta);
        if (untilGlance < 0f) Glance();
        if (watchedPerson != null) Aim(watchedPerson.Eye, delta);
        else if (watchedThing != null) Aim(watchedThing.Middle, delta);
        else if (isPoint) Aim(watchedPoint, delta);
        else (HasLook, turnsBody, strained) = (false, false, 0f);
    }

    // The eyes and the head go first, the body comes after when the neck is at its end. Whoever walks, or stands for something, lets it go.
    void Aim(Vector3 point, float delta)
    {
        Vector3 to = point - Me.Eye;
        float across = Mathf.DeltaAngle(Turn, Heading(to)), up = Mathf.Atan2(to.y, Flat(to).magnitude) * Mathf.Rad2Deg;
        // Right behind is as much left as right: stay on the side it was.
        if (HasLook && Mathf.Abs(across) > 140f) across = Mathf.Abs(across) * Mathf.Sign(neck);
        bool canTurn = (Doing == NpcDoing.Stand || Doing == NpcDoing.Back) && !faces;
        HasLook = canTurn || Mathf.Abs(across) < LetsGo;
        strained = HasLook && canTurn && Mathf.Abs(across) > Neck ? strained + delta : 0f;
        turnsBody = HasLook && canTurn && Mathf.Abs(across) > (turnsBody ? Straight : Neck) && (turnsBody || strained > 0.25f);
        turnsTo = point;
        if (!HasLook)
        {
            LookAhead(0.8f);
            return;
        }
        neck = Mathf.Clamp(across, -Neck, Neck);
        float high = Mathf.Clamp(up, -MostUp, MostUp) * Mathf.Deg2Rad;
        LookAt = Me.Eye + (Turned(Vector3.forward, Turn + neck) * Mathf.Cos(high) + Vector3.up * Mathf.Sin(high)) * Mathf.Max(1f, to.magnitude);
    }

    // Looks at whoever speaks, a moment later, and now and then away: nobody keeps staring at a mouth.
    void Listen(float delta)
    {
        Speaker? who = world.Talk.Speaking;
        if (who != listensTo) (listensTo, untilListen) = (who, Between(0.15f, 0.6f) + nature.Row * 0.1f);
        if (who == null || Act == NpcAct.Startled || (untilListen -= delta) > 0f) return;
        // Whoever speaks looks at the one they talk to.
        NpcPerson person = who == Me.Who ? Leader : world.People.Find(p => p.Who == who);
        float seconds = Between(1.6f, 3.2f);
        untilListen = seconds + Between(0.7f, 1.6f);
        if (person != null && person.IsHere && (person.Place - Me.Place).magnitude < 10f) Watch(person, seconds);
    }

    // Follows the eyes of the leader, and looks back when looked at.
    void Notice(float delta)
    {
        if (!Leader.IsPlayer || world.Talk.Speaking != null) return;
        NpcThing found = null;
        float closest = 9f;
        foreach (NpcThing one in world.Things)
        {
            float angle = Vector3.Angle(one.Middle - Leader.Eye, Leader.View);
            if (angle < closest && one.Room == here && (one.Middle - Leader.Eye).magnitude < 9f) (found, closest) = (one, angle);
        }
        eyesOn = found != null && found == shared ? eyesOn + delta : 0f;
        shared = found;
        float late = 0.8f + nature.Row * 0.35f;
        if (IsIdle && found != null && eyesOn >= late && eyesOn - delta < late && Draws(found) > 0f) Watch(found, Between(1.5f, 3f));

        NpcPerson looks = world.People.Find(p => p.IsPlayer && (Me.Eye - p.Eye).magnitude < 5f && Vector3.Angle(Me.Eye - p.Eye, p.View) < 9f);
        float before = stared;
        stared = looks != null ? stared + delta : Mathf.Max(0f, stared - delta);
        if (looks == null || Doing != NpcDoing.Stand || Act != NpcAct.None) return;
        if (before < 0.6f && stared >= 0.6f) Watch(looks, Between(1f, 2f));
        if (before >= 3.5f || stared < 3.5f) return;
        Watch(looks, 2.5f);
        if (Me.Who == Speaker.Bro) Begin(NpcAct.Flex, 3f);
        world.Talk.Ask(Me.Who, "player.stare", 1.5f, 0.3f);
    }

    // Not too long at anything, and only at what is in front: a glance does not turn the whole body.
    void Glance()
    {
        float choice = Between(0f, 1f), shift = fear * 0.3f;
        LookAhead(Between(nature.GlanceShort, nature.GlanceLong) * 0.4f);
        if (Doing != NpcDoing.Stand && Doing != NpcDoing.Sit)
        {
            // Whoever walks looks where they go, with now and then an eye on the leader or on something they pass.
            if (choice < 0.2f && IsAhead(Leader.Eye)) Watch(Leader, Between(0.5f, 1.1f));
            else if (choice < 0.45f) GlanceAtThing(0.6f, 1.2f);
        }
        else if (choice < 0.25f + shift) Watch(Me.Eye + Turned(Vector3.forward, Me.Turn + Between(-40f, 40f)) * 5f + Vector3.up * Between(-0.4f, 0.8f), Between(0.7f, 2f));
        else if (choice < 0.45f + shift && IsAhead(Leader.Eye)) Watch(Leader, Between(1f, 2.2f));
        else if (choice < 0.6f)
        {
            NpcPerson person = world.People[chance.Next(world.People.Count)];
            if (person != Me && person.IsHere && IsAhead(person.Eye) && (person.Place - Me.Place).magnitude < 7f) Watch(person, Between(1f, 2.2f));
        }
        else GlanceAtThing(1.2f, 3f);
    }

    void GlanceAtThing(float shortest, float longest)
    {
        NpcThing best = null;
        float most = 0f;
        foreach (NpcThing one in world.Things)
        {
            float worth = Draws(one) * Between(0.5f, 1f);
            if (one != glanced && worth > most && IsAhead(one.Middle)) (best, most) = (one, worth);
        }
        glanced = best;
        if (best != null) Watch(best, Between(shortest, longest));
        else if (IsAhead(Leader.Eye)) Watch(Leader, Between(shortest, longest) * 0.7f);
    }

    // How much a thing pulls at the eyes; nothing when it is behind a wall, too far, at their feet or above their heads.
    float Draws(NpcThing one)
    {
        Vector3 to = one.Middle - Me.Eye;
        float far = Flat(to).magnitude;
        return one.Room != here || far > 9f || Mathf.Abs(to.y) > far * 0.5f || one.Kind == "carpet" || one.Kind == "door" ? 0f : nature.Taste(one.Kind) / (1f + far * 0.2f);
    }

    bool IsAhead(Vector3 point) => Mathf.Abs(Mathf.DeltaAngle(Me.Turn, Heading(point - Me.Place))) < Neck;
}
