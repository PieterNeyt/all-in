using System;
using UnityEngine;

[Serializable]
public class HeldState : ChoreState
{
    // How far it is, from 0 to 1. Chores follows it.
    public float Much;
    // Of every handle who has it, -1 for nobody.
    public int[] Hold = new int[0];
}

public enum HeldWish : byte { Grab, Drop, Move, Step }

[Serializable]
public struct HeldAsk
{
    public HeldWish What;
    public int Which;
    public float To;
    public Vector2 By;
}

// A task with a few places to take hold of, one body for each. What the hands do is worked out where they are, and the host keeps how far the work is.
public abstract class HeldChore<TState> : ChoreWork<TState, HeldAsk> where TState : HeldState, new()
{
    const float OwesEvery = 0.2f, LeastOwed = 0.0005f;

    public ChoreShape Shape;
    public ChoreLight Light;

    // What this player has hold of, at once and not only when the host has heard it.
    protected int Mine { get; private set; } = -1;
    float untilOwe, mineFor, lean;

    protected abstract int Handles { get; }
    // On the floor of the room: where somebody stands who has this handle.
    protected abstract Vector3 Stand(int handle);
    // A step or a move of whoever has that handle, where it is decided.
    protected abstract void Did(HeldAsk ask, int body);
    protected abstract void Begin(float much);
    protected virtual void Go(float delta) { }
    protected virtual void Dropped(int handle) { }

    public int Holder(int handle) => State.IsOn && handle < State.Hold.Length ? State.Hold[handle] : -1;
    protected bool IsHeld(int handle) => Holder(handle) >= 0 || Mine == handle;

    protected override void Deal(float progress)
    {
        State.Much = progress;
        State.Hold = new int[Handles];
        Array.Fill(State.Hold, -1);
        Begin(progress);
    }

    public override bool IsHeldAt(int handle) => true;

    // Something in both arms, or in the hand, has to go first.
    protected string Free(string what) => Bags.Now.IsLaden(Me) ? Prompts.No("Your arms are full") : what;

    protected bool MayGrab(int handle) => IsOpen && (Mine == handle || Mine < 0 && (Holder(handle) < 0 || Holder(handle) == Me)) && !Bags.Now.IsLaden(Me);

    public override void Use(int handle)
    {
        if (Mine == handle || !MayGrab(handle)) return;
        (Mine, mineFor) = (handle, 0f);
        Ask(new HeldAsk { What = HeldWish.Grab, Which = handle });
        Grabbed(handle);
    }

    protected virtual void Grabbed(int handle) { }

    public override void LetGo(int handle)
    {
        if (Mine != handle) return;
        Mine = -1;
        Ask(new HeldAsk { What = HeldWish.Drop, Which = handle });
    }

    protected void Say(HeldWish what, int which, float to = 0f) => Ask(new HeldAsk { What = what, Which = which, To = to });

    protected void Push(int which, Vector2 by) => Ask(new HeldAsk { What = HeldWish.Move, Which = which, By = by });

    protected override void Judge(HeldAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.What <= HeldWish.Drop)
        {
            if (ask.Which < 0 || ask.Which >= State.Hold.Length) return;
            if (ask.What == HeldWish.Grab && State.Hold[ask.Which] < 0 && CanWork(body, Stand(ask.Which), Reach)) State.Hold[ask.Which] = body;
            else if (ask.What == HeldWish.Drop && State.Hold[ask.Which] == body) Loosen(ask.Which);
            else return;
        }
        else Did(ask, body);
        Changed();
    }

    void Loosen(int handle)
    {
        State.Hold[handle] = -1;
        Dropped(handle);
    }

    protected override void Decide()
    {
        if (!IsOpen) return;
        for (int i = 0; i < State.Hold.Length; i++)
        {
            if (State.Hold[i] < 0 || CanWork(State.Hold[i], Stand(i), Reach + 0.5f)) continue;
            Loosen(i);
            Changed();
        }
        Go(Time.deltaTime);
    }

    protected override void Update()
    {
        base.Update();
        if (!IsOpen && Mine >= 0) Mine = -1;
        mineFor += Time.deltaTime;
        // The host did not give it, or took it away.
        if (Mine >= 0 && mineFor > 1f && Holder(Mine) != Me) Mine = -1;
        Owe();
    }

    // The host tells Chores himself: whoever did it can be caught or gone by now.
    void Owe()
    {
        untilOwe -= Time.deltaTime;
        if (!Decides || !IsOpen || untilOwe > 0f) return;
        float owed = State.Much - Chores.Now.Progress(Chore.Task);
        if (owed < LeastOwed) return;
        untilOwe = OwesEvery;
        Chores.Now.Work(Chore.Task, owed * Chores.Long);
    }

    // Every frame, also when he has let go. His eyes go to this far before and above what he works at, and back.
    protected void BendOver(Vector3 over, float far, float high, float delta)
    {
        float before = lean;
        lean = Mathf.MoveTowards(lean, Mine >= 0 && Holder(Mine) == Me ? 1f : 0f, 2.5f * delta);
        if (before == 0f && lean == 0f) return;
        Player me = Crew.Now.Mine;
        Vector3 away = me.transform.position - over;
        away.y = 0f;
        me.EyeAt = lean == 0f ? null : Vector3.Lerp(me.transform.position + Vector3.up * me.EyeHeight, over + away.normalized * far + Vector3.up * high, Mathf.SmoothStep(0f, 1f, lean));
    }

    protected Vector3 World(Vector3 inRoom) => Room.transform.TransformPoint(inRoom);

    // What was counted until now, or -1 before the host was heard: whoever comes in later does not hear all of it again.
    protected int Counted(int count) => State.Night > 0 ? count : -1;

    protected static void Set(Component thing, bool isOn)
    {
        if (thing.gameObject.activeSelf != isOn) thing.gameObject.SetActive(isOn);
    }

    // For ChoreHands: a hand around a bar, from where the thumb points and where the fingers would point when it opens.
    protected static Quaternion Around(Vector3 thumb, Vector3 fingers) => Quaternion.LookRotation(thumb, -fingers);
}
