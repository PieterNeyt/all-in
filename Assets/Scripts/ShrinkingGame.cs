using System;
using UnityEngine;

[Serializable]
public class ShrinkingState
{
    // Somebody stands where it has to go.
    public bool IsBlocked;
    // From 0 to 1: out of the way.
    public float Pushed;
}

[Serializable]
public struct ShrinkingAsk
{
    public bool IsPushing;
}

// The shrinking corridor: a crate stands behind the narrow end. The thin one gets past it and the strong one does not, so they push: he quickly, the thin one slowly, from either side.
[DefaultExecutionOrder(-25)]
public class ShrinkingGame : RoomGame<ShrinkingState, ShrinkingAsk>
{
    const float StrongPushes = 4.5f, ThinPushes = 12f, Reach = 2.9f, Half = 0.4f, Beside = 0.15f, AtShoes = 1.5f, SoundEvery = 1.1f;

    public Transform Crate, From, To;

    readonly Effort effort = new Effort();
    float shown, sinceSound = SoundEvery;

    public override bool IsDone => State.Pushed >= 1f;
    protected override int Progress => (int)(State.Pushed * 3f);

    public override string PromptOf(int handle) => IsDone ? "" : State.IsBlocked ? "Push. Somebody stands in its way" : Me == Strong ? "Push" : "Push. It goes slowly, for you";

    public override bool IsHeldAt(int handle) => !IsDone;

    public override void Use(int handle)
    {
        if (!IsDone) Ask(new ShrinkingAsk { IsPushing = true });
    }

    public override void LetGo(int handle) => Ask(new ShrinkingAsk());

    protected override void Judge(ShrinkingAsk ask, int body)
    {
        if (ask.IsPushing) effort.Keep(body);
        else effort.End(body);
    }

    protected override void Decide(float delta)
    {
        if (IsHere(Me) && At(Stage.Me).z > AtShoes)
        {
            Friend(Strong, "rooms.shrinking.food");
            Friend(Thin, "rooms.shrinking.shoes");
        }
        if (IsDone) return;
        // Alone the big one pushes as long as he stands by it.
        if (IsComputer(Strong)) effort.Keep(Strong);
        effort.Step(delta);
        float pace = 0f;
        for (int i = 0; i < 2; i++) if (effort.Is(i) && Flat(BodyOf(i).transform.position, Crate.position) < Reach) pace += 1f / (i == Strong ? StrongPushes : ThinPushes);
        bool isBlocked = pace > 0f && (IsInWay(0) || IsInWay(1));
        if (isBlocked != State.IsBlocked)
        {
            State.IsBlocked = isBlocked;
            Changed();
        }
        if (pace == 0f || isBlocked) return;
        State.Pushed = Mathf.Min(1f, State.Pushed + delta * pace);
        Changed();
    }

    // Between the crate and the wall it goes to.
    bool IsInWay(int body)
    {
        Vector3 off = At(BodyOf(body)) - Room.transform.InverseTransformPoint(Crate.position);
        float round = BodyOf(body).Physique.Radius;
        return off.x < -Half * 0.5f && off.x > -Half - round - Beside && Mathf.Abs(off.z) < Half + round;
    }

    // It also comes a little towards whoever pushes from the far side: he steps back.
    void MakeRoom(int body)
    {
        Vector3 off = At(BodyOf(body)) - Room.transform.InverseTransformPoint(Crate.position);
        float room = Half + BodyOf(body).Physique.Radius + 0.03f;
        if (Mathf.Abs(off.x) > Half || off.z < 0f || off.z > room || off.y > Half) return;
        BodyOf(body).GetComponent<CharacterController>().Move(Room.transform.forward * (room - off.z));
    }

    protected override string Hint(Player me) => Me == Strong ? "The crate moves, if you keep pushing." : "You fit past it. Your friend does not. Push along, from either side.";

    protected override void Show(float delta)
    {
        float before = shown;
        shown = Mathf.MoveTowards(shown, State.Pushed, delta);
        Crate.position = Vector3.Lerp(From.position, To.position, shown);
        if (shown != before && !IsCatchingUp)
            for (int i = 0; i < 2; i++) if (IsMine(i) && IsHere(i)) MakeRoom(i);
        sinceSound += delta;
        if (shown == before || sinceSound < SoundEvery) return;
        sinceSound = 0f;
        Sound("Crate pushed", Crate.position, 0.7f);
    }

    protected override void Skip() => State.Pushed = 1f;
}
