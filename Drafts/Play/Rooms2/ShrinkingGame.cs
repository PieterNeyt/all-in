using System;
using UnityEngine;

[Serializable]
public class ShrinkingState
{
    public int Pusher = -1;
    // From 0 to 1: out of the way.
    public float Pushed;
}

public struct ShrinkingAsk
{
    public bool IsPushing;
}

// The shrinking corridor: a crate stands behind the narrow end. The thin one gets past it and the strong one does not, so he pushes.
[DefaultExecutionOrder(-25)]
public class ShrinkingGame : RoomGame<ShrinkingState, ShrinkingAsk>
{
    const float PushTime = 7f, Reach = 2f, AtShoes = 1.5f, SoundEvery = 1.1f;

    public Transform Crate, From, To;

    float shown, sinceSound = SoundEvery;

    public override bool IsDone => State.Pushed >= 1f;
    protected override int Progress => (int)(State.Pushed * 3f);

    public override string PromptOf(int handle) => IsDone ? "" : State.Pusher == Me ? "Stop pushing" : Me == Strong ? "Push" : "It does not move for you";

    public override void Use(int handle)
    {
        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = State.Pusher != Me });
    }

    protected override void Judge(ShrinkingAsk ask, int body)
    {
        if (body != Strong || IsDone) return;
        State.Pusher = ask.IsPushing ? body : -1;
        Changed();
    }

    protected override void Decide(float delta)
    {
        if (IsHere(Me) && At(Stage.Me).z > AtShoes)
        {
            Friend(Strong, "rooms.shrinking.food");
            Friend(Thin, "rooms.shrinking.shoes");
        }
        if (IsDone) return;
        bool isNear = (BodyOf(Strong).transform.position - Crate.position).magnitude < Reach;
        if (State.Pusher >= 0 && !isNear) Judge(new ShrinkingAsk(), Strong);
        // Alone the big one pushes as long as he stands by it.
        if (State.Pusher < 0 && isNear && IsComputer(Strong)) Judge(new ShrinkingAsk { IsPushing = true }, Strong);
        if (State.Pusher < 0) return;
        State.Pushed = Mathf.Min(1f, State.Pushed + delta / PushTime);
        if (IsDone) State.Pusher = -1;
        Changed();
    }

    protected override string Hint(Player me) => Me == Strong ? "The crate moves, if you push." : "You fit past it. Your friend does not.";

    protected override void Show(float delta)
    {
        float before = shown;
        shown = Mathf.MoveTowards(shown, State.Pushed, delta);
        Crate.position = Vector3.Lerp(From.position, To.position, shown);
        sinceSound += delta;
        if (shown == before || sinceSound < SoundEvery) return;
        sinceSound = 0f;
        Sound("Crate pushed", Crate.position, 0.7f);
    }

    protected override void Skip() => State.Pushed = 1f;
}
