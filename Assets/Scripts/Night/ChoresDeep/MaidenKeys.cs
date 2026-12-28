using System;
using UnityEngine;

[Serializable]
public class KeysState : HeldState
{
    // Which key fits, a bit for every one that was tried, and how often something in there knocked.
    public int Right, Tried, Knocks;
    // For the others to see: the key before the lock, how deep it is in and how far it is turned.
    public int Key;
    public float Deep, Turned;
}

// The torture room, alone: the iron maiden and a ring with five keys. Feel how deep each one goes in; the one that goes all the way turns. She opens, and breathes out.
[DefaultExecutionOrder(27)]
public class MaidenKeys : HeldChore<KeysState>
{
    public const int Many = 5;
    const float PerKey = 13f, ToDepth = 45f, ToTurn = 60f, Outside = 0.05f, KnockHeard = 14f;
    const float PerTry = 0.15f, IsInMuch = 0.8f, Opens = -105f, OpensFor = 3.4f, Breathes = 3.2f, KeyLong = 0.075f, Apart = 38f, RingSize = 0.055f;

    public Transform Lid, Lock, Ring, RingRest, StandAt;
    public Transform[] KeyParts;
    public Material Mist;

    ChoreMist mist;
    Quaternion lidRest;
    float aside, deep, turned, shownDeep, shownTurned, fan, open, sinceDone = 100f, sinceKnock = 100f;
    int key, tried, knocks = -1, notch;
    bool isShown;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake() => (mist, lidRest) = (new ChoreMist(Mist, 14), Lid.localRotation);

    protected override void OnDestroy()
    {
        base.OnDestroy();
        mist?.Gone();
    }

    static int Count(int bits)
    {
        int count = 0;
        for (int i = 0; i < Many; i++) if ((bits >> i & 1) != 0) count++;
        return count;
    }

    // How far a key goes in: every one feels different, and only one goes in to the end.
    float DepthOf(int which) => which == State.Right ? 1f : 0.24f + 0.13f * ((which * 2 + State.Right) % Many);

    // ---- Where it is decided

    // What was tried before the room was left is not known any more, but it was not the right one.
    protected override void Begin(float much)
    {
        State.Right = Dice().Next(1, Many);
        for (int i = 0, left = Mathf.RoundToInt(Mathf.Min(much, IsInMuch) / PerTry); i < Many && left > 0; i++)
            if (i != State.Right) (State.Tried, left) = (State.Tried | 1 << i, left - 1);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body) return;
        if (ask.What == HeldWish.Move)
        {
            (State.Key, State.Deep, State.Turned) = (Mathf.Clamp(ask.Which, 0, Many - 1), ask.By.x, ask.By.y);
            return;
        }
        if (ask.Which == State.Right)
        {
            State.Much = ask.To >= 1f ? 1f : Mathf.Max(State.Much, IsInMuch);
            return;
        }
        if ((State.Tried >> ask.Which & 1) != 0) return;
        State.Tried |= 1 << ask.Which;
        State.Much = Mathf.Max(State.Much, Count(State.Tried) * PerTry);
        State.Knocks++;
        Blunder(Stand(0), KnockHeard);
    }

    protected override void Dropped(int handle) => (State.Deep, State.Turned) = (0f, 0f);

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(0)) return "";
        return Mine != 0 ? "Try the keys" : deep >= 1f ? "It fits. Turn it" : deep >= DepthOf(key) ? "It stops here. Pull it out" : deep > Outside ? "Feel how deep it goes" : "Choose a key, and push it in";
    }

    public override HandMove MoveOf(int handle) => Mine != 0 ? HandMove.Hold : deep >= 1f ? HandMove.Sides : deep >= DepthOf(key) ? HandMove.Down : HandMove.UpDown;

    protected override void Grabbed(int handle) => (key, aside, deep, turned, notch) = (State.Key, 0f, 0f, 0f, 0);

    protected override void Handle(float delta)
    {
        if (Mine != 0) return;
        Vector2 hands = Hands();
        Lead(StandAt.position, Lock.position, delta);
        float most = DepthOf(key);
        if (deep >= 1f)
        {
            turned = Mathf.Clamp01(turned + hands.x / ToTurn);
            if (turned >= 1f && MayTell()) Say(HeldWish.Step, key, 1f);
        }
        else if (deep <= Outside && Mathf.Abs(hands.x) > Mathf.Abs(hands.y)) Choose(hands.x);
        else
        {
            // Stiffer towards the place where it stops.
            deep = Mathf.Clamp(deep + hands.y / ToDepth * (hands.y > 0f ? Mathf.Lerp(1f, 0.45f, deep / most) : 1.6f), 0f, most);
            int now = Mathf.FloorToInt(deep * 7f);
            if (now > notch) Sound("Chore key scrapes", Lock.position, 0.5f, 0.85f + 0.07f * now);
            notch = now;
            if (deep >= most && (key == State.Right ? State.Much < IsInMuch : (State.Tried >> key & 1) == 0)) Say(HeldWish.Step, key);
        }
        if (MayTell()) Ask(new HeldAsk { What = HeldWish.Move, Which = key, By = new Vector2(deep, turned) });
    }

    void Choose(float by)
    {
        aside += by;
        if (Mathf.Abs(aside) < PerKey) return;
        int next = Mathf.Clamp(key + (int)Mathf.Sign(aside), 0, Many - 1);
        aside = 0f;
        if (next == key) return;
        key = next;
        Sound("Chore keys jingle", Ring.position, 0.6f, UnityEngine.Random.Range(0.9f, 1.15f));
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isAt = IsOpen && IsHeld(0), isMine = Mine == 0;
        // Over his own fist, or it is before the lock.
        BendOver(Lock.position + Vector3.Cross(Lock.forward, Vector3.up) * 0.16f, 0.42f, 0.24f, delta);
        sinceDone += delta;
        sinceKnock += delta;
        if (IsDone && !isShown) sinceDone = 100f;
        isShown = KnowsAll;
        float wanted = IsDone ? Mathf.SmoothStep(0f, 1f, sinceDone / OpensFor) : 0f;
        open = wanted < open - 0.5f ? wanted : Mathf.MoveTowards(open, wanted, delta);
        // It jumps when something hits it from inside.
        float jolt = sinceKnock < 0.5f ? 1.3f * Mathf.Exp(-9f * sinceKnock) * Mathf.Sin(sinceKnock * 60f) : 0f;
        Lid.localRotation = lidRest * Quaternion.Euler(0f, Opens * open - Mathf.Abs(jolt), 0f);
        Fan(isAt, isMine ? key : State.Key, isMine ? deep : State.Deep, isMine ? turned : State.Turned, delta);
        if (knocks >= 0 && State.Knocks > knocks)
        {
            sinceKnock = 0f;
            Sound("Chore maiden knocks", Lock.position, 1f, 1f - 0.06f * State.Knocks);
        }
        knocks = Counted(State.Knocks);
        if (isAt) Light.Show(0.45f, new Color(1f, 0.74f, 0.7f));
        if (!IsHeard) return;
        float breath = Mathf.Clamp01(sinceDone - 0.6f) * Mathf.Clamp01((Breathes - sinceDone) / 1.4f);
        mist.Show(Chore.Room, StandAt.position + Vector3.up * 1.25f + (Lid.parent.position - StandAt.position) * 0.35f, Lid.parent.forward * 1.5f, 0.9f, breath, new Color(0.55f, 0.5f, 0.52f));
    }

    // The chosen key points into the lock, and the others hang from the ring around it.
    void Fan(bool isAt, int which, float into, float twist, float delta)
    {
        Set(Ring, State.IsOn);
        fan = Mathf.MoveTowards(fan, isAt ? 1f : 0f, 4f * delta);
        shownDeep = Mathf.Lerp(shownDeep, isAt ? into : 0f, ChoreKit.Near(18f, delta));
        shownTurned = Mathf.Lerp(shownTurned, isAt ? twist : 0f, ChoreKit.Near(18f, delta));
        // The tip of the key at the hole, or in it.
        float back = KeyLong * (1f - shownDeep) + 0.012f;
        Quaternion before = Lock.rotation * Quaternion.Euler(0f, 0f, -90f * shownTurned);
        Vector3 bow = Lock.position + Lock.forward * (back + KeyLong);
        Ring.SetPositionAndRotation(Vector3.Lerp(RingRest.position, bow - Lock.up * RingSize, fan), Quaternion.Slerp(RingRest.rotation, Lock.rotation, fan));
        for (int i = 0; i < Many; i++)
        {
            bool isChosen = isAt && i == which, wasTried = (State.Tried >> i & 1) != 0;
            // Around the ring, and what was tried hangs apart from the rest.
            float angle = (i - (isAt ? which : 2)) * Apart * (wasTried ? 0.75f : 1f);
            Quaternion hangs = Ring.rotation * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, angle * 0.7f, 0f);
            Vector3 on = Ring.position + Ring.rotation * Quaternion.Euler(0f, 0f, angle * 0.6f) * Vector3.down * RingSize;
            float near = ChoreKit.Near(16f, delta);
            KeyParts[i].SetPositionAndRotation(isChosen ? bow : Vector3.Lerp(KeyParts[i].position, on, near), Quaternion.Slerp(KeyParts[i].rotation, isChosen ? before * Quaternion.Euler(0f, 180f, 0f) : hangs, near));
        }
        if (!isAt) return;
        int body = Mine == 0 ? Me : Holder(0);
        ChoreHands.Now.Put(body, 1, KeyParts[which], new Vector3(0f, 0f, -0.01f), Quaternion.LookRotation(Vector3.forward, Vector3.right), true);
        ChoreHands.Now.Put(body, 0, Ring, new Vector3(0.05f, -0.09f, 0.05f), Around(Vector3.up, Vector3.back), true);
    }

    protected override void Finished()
    {
        sinceDone = 0f;
        Sound("Chore lock gives", Lock.position, 1f);
        Sound("Chore maiden breathes", Lid.parent.position + Vector3.up * 1.5f, 1f);
    }
}
