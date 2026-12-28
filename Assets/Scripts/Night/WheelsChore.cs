using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum CogPlace { Lies, Carried, Loose, Meshed }

[Serializable]
public class WheelsState : ChoreState
{
    public CogPlace[] Places = new CogPlace[0];
    // In the room, on the floor.
    public Vector3[] At = new Vector3[0];
    // Who carries it, or has his hand on it while it sits loose on its axle; -1 is nobody.
    public int[] Holders = new int[0];
    // On its axle: how far it still has to turn, in degrees.
    public float[] Off = new float[0];
}

[Serializable]
public struct WheelsAsk
{
    public WheelsChore.Act What;
    public int Which;
    public float Off;
    public Vector3 At;
}

// Two wheels fell out of the movement of the clock. Carry each to its axle, and turn it until its mark points at the brass needle: then it clicks in between the others. When both run it strikes, once too often.
// After Bags, which says how fast he may walk, and after MidnightChore, which turns all wheels.
[DefaultExecutionOrder(29)]
public class WheelsChore : ChoreWork<WheelsState, WheelsAsk>
{
    public enum Act { Lift, Drop, Put, Touch, Turn, Leave, Mesh, Rattle }

    // The numbers of the handles: the wheels on the floor, and after them their axles.
    const int Axles = 2;
    const float Before = 0.98f, Aside = 0.12f;
    const float LeastOff = 65f, MostOff = 150f, Fits = 10f, FitsFor = 0.25f, PerTurn = 1.7f, Heavy = 6f, Rattles = 190f, RattleEvery = 1.5f, Loud = 9f, Teeth = 18f;
    // How far a loose wheel sticks out, how fast one falls over, and the strikes.
    const float Out = 0.055f, FallsOver = 0.5f, StrikeEvery = 0.75f, LastAfter = 3.2f;

    public MidnightChore Midnight;
    public Transform Movement;
    // The wheels that fell out, their size and what is solid of them when they lie on the floor.
    public Transform[] Cogs;
    public float[] Radii, Thick;
    public Collider[] Solids;
    public ChoreLight Light;

    Vector3[] rests;
    Quaternion[] turns;
    CogPlace[] was = new CogPlace[0];
    // As this computer shows them: how far it lies down, and how far it is in.
    float[] down, inside, off, sinceTooth;
    int mine = -1, strikes;
    float wish, fits, untilRattle, untilBeat, untilStrike, mayPutAt;
    bool isAsked;

    void Awake()
    {
        (rests, turns) = (Cogs.Select(c => c.localPosition).ToArray(), Cogs.Select(c => c.localRotation).ToArray());
        int count = Cogs.Length;
        (down, inside, off, sinceTooth) = (new float[count], new float[count], new float[count], new float[count]);
    }

    int Steps => Cogs.Length * 2;
    Vector3 AxleAt(int i) => InRoom(Movement) + rests[i];
    Vector3 StandAt(int i) => new Vector3(AxleAt(i).x + Aside, 0f, AxleAt(i).z - Before);
    int CarriedBy(int body) => Array.FindIndex(State.Holders, h => h == body) is int i && i >= 0 && State.Places[i] == CogPlace.Carried ? i : -1;

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        int count = Cogs.Length, done = Mathf.RoundToInt(progress * Steps);
        System.Random chance = Dice();
        State.Places = Enumerable.Range(0, count).Select(i => i < done / 2 ? CogPlace.Meshed : i == done / 2 && done % 2 == 1 ? CogPlace.Loose : CogPlace.Lies).ToArray();
        State.Holders = Enumerable.Repeat(-1, count).ToArray();
        State.Off = Enumerable.Range(0, count).Select(_ => Crooked(chance)).ToArray();
        State.At = new Vector3[count];
        var taken = new List<Vector3>();
        for (int i = 0; i < count; i++)
        {
            State.At[i] = Free(chance, taken);
            taken.Add(State.At[i]);
        }
    }

    static float Crooked(System.Random chance) => Mathf.Lerp(LeastOff, MostOff, (float)chance.NextDouble()) * (chance.Next(2) == 0 ? -1f : 1f);

    // Free floor, out of the way of the pendulum, far from the movement and from the other wheels.
    Vector3 Free(System.Random chance, List<Vector3> taken)
    {
        Vector3 best = Vector3.zero;
        float most = float.MinValue;
        for (int i = 0; i < 60; i++)
        {
            float angle = (float)chance.NextDouble() * 2f * Mathf.PI, far = Mathf.Lerp(3f, 5.6f, (float)chance.NextDouble());
            var at = new Vector3(Mathf.Sin(angle) * far, 0f, Mathf.Cos(angle) * far);
            if (Mathf.Abs(at.z) < 1.7f || !House.Now.Ground(Chore.Room).Stands(at, 0.5f, out Vector3 floor) || floor.y > 0.2f) continue;
            float apart = taken.Append(InRoom(Movement)).Min(t => (t - at).magnitude);
            if (apart > most) (best, most) = (floor, apart);
        }
        return best;
    }

    protected override void Decide()
    {
        for (int i = 0; i < Cogs.Length; i++)
        {
            int body = State.Holders[i];
            if (body < 0) continue;
            if (State.Places[i] == CogPlace.Carried)
            {
                if (IsOpen && CanWork(body, Vector3.zero, 9f) && Bags.Now.Held(body) == Good.None) continue;
                Fall(i, Crew.Now.At(body));
            }
            else if (IsOpen && CanWork(body, StandAt(i), Reach)) continue;
            State.Holders[i] = -1;
            Changed();
        }
    }

    // Before the feet of whoever had it, or where he is when that is not free.
    void Fall(int i, RoomSpot from)
    {
        Vector3 at = from.Room == Chore.Room ? from.At : Vector3.back * 5f, ahead = at + Quaternion.Euler(0f, from.Turn, 0f) * Vector3.forward * 0.55f;
        NpcGround ground = House.Now.Ground(Chore.Room);
        State.At[i] = ground.Stands(ahead, 0.3f, out Vector3 floor) ? floor : ground.Stands(at, 0.2f, out floor) ? floor : new Vector3(at.x, 0f, at.z);
        State.Places[i] = CogPlace.Lies;
    }

    protected override void Judge(WheelsAsk ask, int body)
    {
        int i = ask.Which;
        if (!IsOpen || i < 0 || i >= Cogs.Length) return;
        CogPlace place = State.Places[i];
        bool has = State.Holders[i] == body;
        if (ask.What == Act.Lift)
        {
            if (place != CogPlace.Lies || State.Holders.Contains(body) || Bags.Now.Held(body) != Good.None || !CanWork(body, State.At[i], Reach)) return;
            (State.Places[i], State.Holders[i]) = (CogPlace.Carried, body);
        }
        else if (ask.What == Act.Touch)
        {
            if (place != CogPlace.Loose || State.Holders[i] >= 0 || State.Holders.Contains(body) || !CanWork(body, StandAt(i), Reach)) return;
            State.Holders[i] = body;
        }
        else if (!has) return;
        else if (ask.What == Act.Put && place == CogPlace.Carried) Step(i, CogPlace.Loose);
        else if (ask.What == Act.Drop && place == CogPlace.Carried)
        {
            Fall(i, Crew.Now.At(body));
            State.Holders[i] = -1;
        }
        else if (place != CogPlace.Loose) return;
        else if (ask.What == Act.Turn) State.Off[i] = ask.Off;
        else if (ask.What == Act.Leave) State.Holders[i] = -1;
        else if (ask.What == Act.Rattle) Blunder(StandAt(i), Loud);
        else if (ask.What == Act.Mesh) Step(i, CogPlace.Meshed);
        Changed();
    }

    void Step(int i, CogPlace next)
    {
        (State.Places[i], State.Holders[i]) = (next, -1);
        Chores.Now.Work(Chore.Task, Chores.Long / Steps);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int i = handle % Axles, carried = CarriedBy(Me);
        int has = State.Holders[i];
        if (handle < Axles) return State.Places[i] != CogPlace.Lies ? "" : carried >= 0 || Bags.Now.Held(Me) != Good.None ? Prompts.No("It takes both hands") : "Lift the wheel";
        if (State.Places[i] == CogPlace.Meshed) return "";
        if (State.Places[i] == CogPlace.Loose) return has >= 0 && has != Me ? Prompts.No($"{NameOf(has)} has it") : has == Me ? "Turn its mark to the needle" : carried >= 0 ? Prompts.No("It takes both hands") : "Turn the wheel until it clicks";
        return carried == i ? "Put it on the axle" : carried >= 0 ? Prompts.No("It does not fit on this axle") : Prompts.No("A wheel is missing");
    }

    public override HandMove MoveOf(int handle) => IsHeldAt(handle) ? HandMove.Sides : IsOpen && (CarriedBy(Me) >= 0 || handle < Axles && State.Places[handle] == CogPlace.Lies) ? HandMove.Walk : HandMove.None;

    public override bool IsHeldAt(int handle) => IsOpen && handle >= Axles && State.Places[handle - Axles] == CogPlace.Loose && CarriedBy(Me) < 0 && (State.Holders[handle - Axles] < 0 || State.Holders[handle - Axles] == Me);

    public override void Use(int handle)
    {
        string prompt = PromptOf(handle);
        if (prompt == "" || Prompts.IsRefusal(prompt)) return;
        int i = handle % Axles;
        if (handle < Axles)
        {
            Ask(new WheelsAsk { What = Act.Lift, Which = i });
            Tell($"{Prompts.Key(Do.Put)} Lay it down", 4f);
        }
        else if (State.Places[i] == CogPlace.Carried)
        {
            // The answer of the host takes a moment.
            if (Time.time < mayPutAt) return;
            mayPutAt = Time.time + 1f;
            Ask(new WheelsAsk { What = Act.Put, Which = i });
        }
        else if (State.Holders[i] != Me) Ask(new WheelsAsk { What = Act.Touch, Which = i });
    }

    public override void LetGo(int handle)
    {
        if (handle >= Axles) Ask(new WheelsAsk { What = Act.Leave, Which = handle - Axles });
    }

    protected override void Handle(float delta)
    {
        untilRattle -= delta;
        int carried = CarriedBy(Me);
        if (carried >= 0) Carry(carried);
        int now = carried >= 0 ? -1 : Array.IndexOf(State.Holders, Me);
        if (now != mine)
        {
            mine = now;
            if (mine >= 0) (wish, fits, isAsked) = (State.Off[mine], 0f, false);
            if (mine >= 0) off[mine] = wish;
        }
        if (mine < 0 || isAsked) return;
        float pushed = Hands().x;
        Lead(Room.transform.TransformPoint(StandAt(mine)), Cogs[mine].position, delta);
        wish -= pushed * PerTurn;
        float before = off[mine];
        off[mine] = Mathf.Lerp(before, wish, 1f - Mathf.Exp(-Heavy * delta));
        if (Mathf.Abs(off[mine] - before) / delta > Rattles && untilRattle <= 0f)
        {
            untilRattle = RattleEvery;
            Sound("Crank jams", Cogs[mine].position, 0.7f, 1.3f);
            Ask(new WheelsAsk { What = Act.Rattle, Which = mine });
        }
        fits = Mathf.Abs(Mathf.DeltaAngle(off[mine], 0f)) < Fits ? fits + delta : 0f;
        if (fits > FitsFor)
        {
            isAsked = true;
            Ask(new WheelsAsk { What = Act.Mesh, Which = mine });
        }
        else if (MayTell()) Ask(new WheelsAsk { What = Act.Turn, Which = mine, Off = off[mine] });
    }

    void Carry(int i)
    {
        Player who = Crew.Now.Mine;
        who.MayNotRun = who.HasArmsFull = true;
        if (Keys.Down(Do.Put)) Ask(new WheelsAsk { What = Act.Drop, Which = i });
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn && State.Places.Length == Cogs.Length;
        for (int i = 0; i < Cogs.Length; i++)
        {
            CogPlace place = isOn ? State.Places[i] : CogPlace.Meshed;
            bool isNew = was.Length == 0;
            CogPlace before = isNew ? place : was[i];
            Solids[i].enabled = place == CogPlace.Lies;
            if (place == CogPlace.Lies)
            {
                if (isNew || before == CogPlace.Meshed) down[i] = 1f;
                else if (before == CogPlace.Carried)
                {
                    down[i] = 0f;
                    Sound("Cog falls", House.Now.Rooms[Chore.Room].transform.TransformPoint(State.At[i]));
                }
                Lie(i, delta);
            }
            else if (place == CogPlace.Carried) Carried(i);
            else
            {
                if (place == CogPlace.Loose && before == CogPlace.Carried) (inside[i], off[i]) = (0f, State.Off[i]);
                if (place == CogPlace.Loose && before == CogPlace.Carried) Sound("Crank ticks", Cogs[i].position, 1f, 0.7f);
                if (place == CogPlace.Meshed && before == CogPlace.Loose) Sound("Cog meshes", Cogs[i].position);
                Sit(i, place, delta);
            }
        }
        was = isOn ? (CogPlace[])State.Places.Clone() : new CogPlace[0];
        if (!isOn) return;
        if (!IsDone)
        {
            if (State.Holders.Any(h => h >= 0)) Light.Show(0.4f, new Color(0.8f, 0.85f, 1f));
            return;
        }
        Strike(delta);
        // It runs by itself again.
        untilBeat -= delta;
        if (untilBeat > 0f) return;
        untilBeat = 0.86f;
        Midnight.Runs += 9f;
        Sound("Crank ticks", Movement.position + Vector3.up, 0.35f, 0.9f);
    }

    // From its edge flat on the floor.
    void Lie(int i, float delta)
    {
        down[i] = Mathf.MoveTowards(down[i], 1f, delta / FallsOver);
        float lies = down[i] * down[i];
        Vector3 place = State.At[i] + Vector3.up * Mathf.Lerp(Radii[i], Thick[i], lies);
        Cogs[i].SetPositionAndRotation(Room.transform.TransformPoint(place), Room.transform.rotation * Quaternion.Euler(0f, i * 70f, 0f) * Quaternion.Euler(lies * 90f, 0f, 0f));
    }

    // Upright before his chest, with both hands on the rim.
    void Carried(int i)
    {
        Player who = Crew.Now.Bodies[State.Holders[i]];
        // From his eyes and not from his chest, which leans to what he holds.
        Cogs[i].SetPositionAndRotation(who.Eye.position + who.transform.forward * 0.26f - Vector3.up * 0.69f, who.transform.rotation * Quaternion.Euler(18f, 0f, 0f));
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? -1f : 1f;
            ChoreHands.Now.Put(State.Holders[i], hand, Cogs[i], new Vector3(side * Radii[i] * 0.93f, -0.03f, 0f), ChoreHands.Flat(hand, new Vector3(0f, 0.35f, 1f), Vector3.left * side), false);
        }
    }

    void Sit(int i, CogPlace place, float delta)
    {
        inside[i] = Mathf.MoveTowards(inside[i], place == CogPlace.Meshed ? 1f : 0f, delta / 0.12f);
        if (place == CogPlace.Meshed)
        {
            Cogs[i].localPosition = rests[i] + Vector3.back * (Out * (1f - inside[i]));
            // Its turn is that of all wheels, see MidnightChore.
            return;
        }
        float before = off[i];
        if (i != mine) off[i] = Mathf.Lerp(off[i], State.Off[i], 1f - Mathf.Exp(-12f * delta));
        sinceTooth[i] += Mathf.Abs(off[i] - before);
        if (sinceTooth[i] > Teeth)
        {
            sinceTooth[i] = 0f;
            Sound("Crank ticks", Cogs[i].position, 0.45f, 1.25f);
        }
        Cogs[i].localPosition = rests[i] + Vector3.back * Out;
        Cogs[i].localRotation = turns[i] * Quaternion.Euler(0f, 0f, off[i]);
        if (State.Holders[i] < 0) return;
        // One hand flat on the rim, below, where it hides neither the mark nor the needle; it goes along a little and takes hold again.
        float grip = Mathf.Repeat(off[i] + 30f, 60f) - 30f - 65f;
        Vector3 at = Quaternion.Euler(0f, 0f, grip) * Vector3.right * (Radii[i] * 0.8f);
        Vector3 rim = Quaternion.Inverse(Cogs[i].localRotation) * (at + Vector3.back * Thick[i]);
        ChoreHands.Now.Put(State.Holders[i], 1, Cogs[i], rim, Quaternion.Inverse(Cogs[i].localRotation) * ChoreHands.Flat(1, new Vector3(-0.5f, 0.8f, 0f), Vector3.forward), false);
    }

    protected override void Finished()
    {
        Sound("Clock gears", Movement.position + Vector3.up, 0.8f);
        (strikes, untilStrike) = (13, 1f);
    }

    // Twelve, and when everybody thinks that it was all, one more.
    void Strike(float delta)
    {
        if (strikes == 0) return;
        if (strikes == 1 && untilStrike < 1f) Light.Show(1f, new Color(1f, 0.42f, 0.3f));
        if ((untilStrike -= delta) > 0f) return;
        strikes--;
        untilStrike = strikes == 1 ? LastAfter : StrikeEvery;
        Sound("Clock strike", Midnight.HourHand.position, 0.9f, strikes == 0 ? 0.7f : 1f);
    }
}
