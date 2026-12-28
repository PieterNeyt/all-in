using System;
using UnityEngine;

[Serializable]
public class BarrelState : HeldState
{
    // On the floor of the room, and where it rolls to.
    public Vector3 At;
    public float Way;
    public int Bumps;
}

// The cellar, alone: a full barrel rolls to the empty cradle. Walk to push it and lean to one side to steer. Something rolls along inside, and always a little later.
[DefaultExecutionOrder(27)]
public class RollBarrel : HeldChore<BarrelState>
{
    public const float Radius = 0.44f, Long = 1.05f;
    // Metres and degrees in a second. A barrel against a wall comes back a little.
    const float Rolls = 1.35f, Back = 0.6f, Steers = 62f, PerDegree = 0.35f, Gains = 2.2f, Behind = 0.86f, BumpBack = 0.5f, BumpHeard = 14f, RollHeard = 4f, HeardEvery = 1.6f, BumpEvery = 0.8f;
    const float Finds = 0.75f, Unpushed = 0.96f, FallsLater = 0.55f, SettlesFor = 0.8f;

    public Transform Barrel, Push, Cradle;
    public Vector3 Start;
    public float StartWay;

    Vector3 at, before;
    float way, speed, rolled, untilNoise, untilBump, inside, insideSpeed, sinceDone = 100f;
    int bumps = -1, thumps, knocks;
    bool isShown;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => State.At - Quaternion.Euler(0f, State.Way, 0f) * Vector3.forward * Behind;

    Vector3 Goal => new Vector3(InRoom(Cradle).x, 0f, InRoom(Cradle).z);
    float GoalWay => Cradle.localEulerAngles.y;

    // ---- Where it is decided

    // Along the way that it would have gone: straight through the middle.
    protected override void Begin(float much) => (State.At, State.Way) = (Start, StartWay);

    protected override void Did(HeldAsk ask, int body)
    {
        // Once in its cradle it stays there.
        if (State.Hold[0] != body || State.Much >= 1f) return;
        if (ask.What == HeldWish.Move)
        {
            (State.At, State.Way) = (new Vector3(ask.By.x, 0f, ask.By.y), ask.To);
            float left = Vector3.Distance(State.At, Goal);
            State.Much = Mathf.Max(State.Much, Unpushed * (1f - left / Vector3.Distance(Start, Goal)));
            if (left < Finds) (State.At, State.Way, State.Much) = (Goal, GoalWay, 1f);
            return;
        }
        State.Bumps++;
        Blunder(State.At, BumpHeard);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(0) ? "" : Mine != 0 ? "Roll the barrel" : "Walk to roll it, and lean to steer";

    public override HandMove MoveOf(int handle) => Mine == 0 ? HandMove.Walk : HandMove.Hold;

    protected override void Grabbed(int handle) => (at, way, speed) = (State.At, State.Way, 0f);

    protected override void Handle(float delta)
    {
        if (Mine != 0) return;
        Vector2 walk = Keys.Walk;
        float hands = Hands().x, wanted = walk.y > 0f ? Rolls * walk.y : Back * walk.y;
        speed = Mathf.MoveTowards(speed, wanted, Gains * delta);
        // It only turns while it rolls.
        way += (walk.x * Steers * delta + hands * PerDegree) * Mathf.Clamp(speed / Rolls, -1f, 1f);
        Vector3 ahead = Quaternion.Euler(0f, way, 0f) * Vector3.forward, next = at + ahead * speed * delta;
        untilBump -= delta;
        if (MayRoll(next + ahead * (0.12f * Mathf.Sign(speed)))) at = next;
        else if (Mathf.Abs(speed) > 0.05f)
        {
            if (speed > 0.4f && untilBump <= 0f)
            {
                untilBump = BumpEvery;
                Say(HeldWish.Step, 0);
            }
            speed = -speed * BumpBack;
        }
        Lead(World(at - ahead * Behind), World(at + ahead * 1.6f) + Vector3.up * 0.5f, delta);
        untilNoise -= delta;
        if (Mathf.Abs(speed) > 0.3f && untilNoise <= 0f)
        {
            untilNoise = HeardEvery;
            Noise(RollHeard);
        }
        if (MayTell()) Ask(new HeldAsk { What = HeldWish.Move, By = new Vector2(at.x, at.z), To = way });
    }

    bool MayRoll(Vector3 place) => House.Now.Ground(Chore.Room).Stands(place, Radius, out _);

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn, isMine = isOn && IsOpen && Mine == 0;
        Vector3 to = !isOn ? Start : isMine ? at : State.At;
        float turn = !isOn ? StartWay : isMine ? way : State.Way, near = isMine || !isShown ? 1f : ChoreKit.Near(IsDone ? 4f : 9f, delta);
        Vector3 now = Vector3.Lerp(before, to, near);
        Quaternion heading = Quaternion.Slerp(Push.localRotation, Quaternion.Euler(0f, turn, 0f), near);
        // It rolls as far as it goes.
        float went = isShown ? Vector3.Dot(now - before, heading * Vector3.forward) : 0f;
        rolled += went / Radius * Mathf.Rad2Deg;
        before = now;
        Push.SetLocalPositionAndRotation(now + Vector3.up * Radius, heading);
        Barrel.localRotation = Quaternion.AngleAxis(rolled, Vector3.right) * Quaternion.LookRotation(Vector3.right, Vector3.up);
        if (isShown && isOn) Inside(went / delta, delta);
        Hear(Mathf.Abs(went) / delta);
        sinceDone += delta;
        if (IsDone && sinceDone < 10f) Knock();
        if (IsOpen && IsHeld(0))
        {
            Light.Show(0.3f, new Color(1f, 0.85f, 0.68f));
            int body = Mine == 0 ? Me : Holder(0);
            for (int hand = 0; hand < 2; hand++) ChoreHands.Now.Put(body, hand, Push, new Vector3(hand == 0 ? -0.22f : 0.22f, 0.25f, -0.38f), ChoreHands.Flat(hand, new Vector3(hand == 0 ? 1f : -1f, 0.4f, 0.2f), new Vector3(0f, -0.5f, 0.85f)), false);
        }
        isShown = KnowsAll;
    }

    // Somebody heavy is taken up with the side of the barrel and falls back again, also when the barrel already stands still.
    void Inside(float pace, float delta)
    {
        insideSpeed = Mathf.Lerp(insideSpeed, pace, ChoreKit.Near(1f / FallsLater, delta));
        inside += Mathf.Abs(insideSpeed) / Radius * delta;
        int now = Mathf.FloorToInt(inside / Mathf.PI);
        if (now > thumps) Sound("Chore barrel inside", Push.position, 0.75f, UnityEngine.Random.Range(0.92f, 1.08f));
        thumps = now;
    }

    void Hear(float pace)
    {
        if (IsHeard && isShown && pace > 0.15f) Mixer.Here.Keep("Chore barrel rolls", Push, Mathf.Clamp01(pace / Rolls) * 0.9f);
        if (bumps >= 0 && State.Bumps > bumps) Sound("Chore barrel bumps", Push.position, 1f);
        bumps = Counted(State.Bumps);
    }

    // When it lies still at last: thank you, from inside.
    void Knock()
    {
        int now = Mathf.Clamp(Mathf.FloorToInt((sinceDone - SettlesFor - 1.2f) / 0.38f) + 1, 0, 3);
        if (now > knocks) Sound("Wood knock", Push.position, 0.9f, 0.7f);
        knocks = now;
    }

    protected override void Finished()
    {
        (sinceDone, knocks) = (0f, 0);
        Sound("Chore barrel bumps", Push.position, 0.8f, 0.85f);
    }
}
