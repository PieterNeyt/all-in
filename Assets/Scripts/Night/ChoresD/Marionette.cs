using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PuppetState : HeldState
{
    // How the cross is held: aside and up, both from -1 to 1.
    public Vector2 At;
    // How often its strings got into a knot.
    public int Knots;
    // She looks at whoever plays her, and does what he did.
    public bool IsTurned, HasTurned;
}

// The theatre, alone: let a marionette take the poses of the shadow behind her. Pull too hard and she falls down. Once she stops, turns around and plays you.
[DefaultExecutionOrder(27)]
public class Marionette : HeldChore<PuppetState>
{
    static readonly Vector2[] Scene = { new Vector2(0.75f, 0.25f), new Vector2(-0.7f, 0.6f), new Vector2(0.05f, -0.85f), new Vector2(-0.75f, -0.35f), new Vector2(0.1f, 0.9f) };
    const int TurnsAfter = 4;
    // What a step can be about.
    const int Posed = 0, PlayedBack = 1, Knotted = 2;
    // Degrees of the mouse from the middle to the end, how near is near enough and for how long.
    const float ToEnd = 26f, Near = 0.2f, Holds = 0.7f;
    // Degrees a second that the strings bear, and how long she lies there.
    const float Bears = 170f, Lies = 1.1f, FallHeard = 14f;
    // Seconds of what she remembers, and how long she only looks first.
    const float Remembers = 3.4f, Looks = 1.5f;

    public Transform StandAt, Booth, Cross;
    public PuppetFigure Her, Shadow;
    public MeshFilter Strings;

    readonly Queue<(float at, Vector2 pose)> did = new Queue<(float, Vector2)>();
    (float at, Vector2 pose)[] plays;
    RopeMesh rope;
    Vector2 at, shown, shade;
    float strain, speed, held, lies, looks, turned, down;
    int mine, posed = -1, knots = -1;
    bool wasTurned;

    protected override int Handles => 1;
    protected override Vector3 Stand(int handle) => InRoom(StandAt);

    void Awake()
    {
        var cords = new (int, int, Color)[PuppetFigure.Tied];
        for (int i = 0; i < cords.Length; i++) cords[i] = (2, 3, new Color(0.5f, 0.45f, 0.36f));
        rope = new RopeMesh(cords, new Bounds(Vector3.up, Vector3.one * 3f));
        Strings.sharedMesh = rope.Mesh;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (rope != null) Destroy(rope.Mesh);
    }

    int Step => Mathf.Max(Mine >= 0 ? mine : 0, Mathf.RoundToInt(State.Much * Scene.Length));

    // ---- Where it is decided

    protected override void Begin(float much) => State.HasTurned = Mathf.RoundToInt(much * Scene.Length) >= TurnsAfter;

    protected override void Dropped(int handle) => (State.At, State.IsTurned) = (Vector2.down * 0.5f, false);

    protected override void Did(HeldAsk ask, int body)
    {
        if (State.Hold[0] != body) return;
        if (ask.What == HeldWish.Move) State.At = ask.By;
        else if (ask.Which == PlayedBack) State.IsTurned = false;
        else if (ask.Which == Knotted)
        {
            State.Knots++;
            Blunder(Stand(0), FallHeard);
        }
        else
        {
            State.Much = Mathf.Min(1f, State.Much + 1f / Scene.Length);
            if (!State.HasTurned && Mathf.RoundToInt(State.Much * Scene.Length) == TurnsAfter) State.IsTurned = State.HasTurned = true;
        }
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle) => !IsOpen || !MayGrab(handle) ? "" : Mine != handle ? "Play the marionette" : State.IsTurned ? "" : lies > 0f ? "The strings are in a knot" : "Do what the shadow does";

    public override HandMove MoveOf(int handle)
    {
        if (Mine != handle) return HandMove.Hold;
        if (State.IsTurned || Step >= Scene.Length) return HandMove.None;
        Vector2 way = Scene[Step] - at;
        return Mathf.Abs(way.x) > Mathf.Abs(way.y) ? HandMove.Sides : way.y > 0f ? HandMove.Up : HandMove.Down;
    }

    protected override void Grabbed(int handle)
    {
        (mine, at, strain, speed, held, lies, looks) = (Mathf.RoundToInt(State.Much * Scene.Length), State.At, 0f, 0f, 0f, 0f, 0f);
        did.Clear();
    }

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        Lead(StandAt.position, Booth.position + Vector3.up * 0.4f + Booth.right * 0.19f, delta);
        if (State.IsTurned) PlayBack(delta);
        else if (Step < Scene.Length && lies <= 0f) Follow(hands, delta);
    }

    void Follow(Vector2 hands, float delta)
    {
        speed = Mathf.Lerp(speed, hands.magnitude / Mathf.Max(delta, 0.001f), ChoreKit.Near(9f, delta));
        strain = Mathf.Clamp01(strain + (speed > Bears ? 2.2f * (speed - Bears) / Bears : -1.6f) * delta);
        if (strain >= 1f)
        {
            (strain, speed, held) = (0f, 0f, 0f);
            Say(HeldWish.Step, Knotted);
            return;
        }
        at = Vector2.Max(-Vector2.one, Vector2.Min(Vector2.one, at + hands / ToEnd));
        did.Enqueue((Time.time, at));
        while (did.Peek().at < Time.time - Remembers) did.Dequeue();
        held = (at - Scene[Step]).magnitude < Near ? held + delta : 0f;
        if (MayTell()) Push(0, at);
        if (held < Holds) return;
        held = 0f;
        mine = Step + 1;
        Say(HeldWish.Step, Posed);
    }

    // First she only looks. Then she does what he did, the other way around.
    void PlayBack(float delta)
    {
        if (looks == 0f) plays = did.ToArray();
        looks += delta;
        float now = looks - Looks;
        if (now < 0f || plays.Length == 0) at = Vector2.Lerp(at, Vector2.zero, ChoreKit.Near(5f, delta));
        else
        {
            Vector2 pose = Array.FindLast(plays, p => p.at <= plays[0].at + now).pose;
            at = Vector2.Lerp(at, new Vector2(-pose.x, pose.y), ChoreKit.Near(12f, delta));
        }
        if (!MayTell()) return;
        if (now > Remembers) Say(HeldWish.Step, PlayedBack);
        else Push(0, at);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        BendOver(Booth.position + Vector3.up * 0.4f + Booth.right * 0.19f, 0.8f, 0.3f, delta);
        Set(Shadow, State.IsOn && !IsDone);
        Set(Strings, State.IsOn);
        if (!State.IsOn) return;
        Hear();
        lies -= delta;
        bool isPlayed = IsOpen && IsHeld(0);
        down = Mathf.MoveTowards(down, (isPlayed || IsDone) && lies <= 0f ? 0f : 1f, delta * (lies > 0f ? 6f : 2f));
        turned = Mathf.MoveTowards(turned, State.IsTurned ? 1f : 0f, 0.9f * delta);
        // In the end she bows by herself.
        Vector2 goal = IsDone ? new Vector2(0f, -0.6f + 0.6f * Mathf.Cos(Time.time * 0.8f)) : Mine == 0 ? at : State.At;
        float off = (goal - shown).magnitude;
        shown = Vector2.Lerp(shown, goal, ChoreKit.Near(14f, delta));
        Her.Pose(shown, down, turned * 180f, State.IsTurned ? Crew.Now.View.transform.position : (Vector3?)null);
        shade = Vector2.Lerp(shade, State.IsTurned || Step >= Scene.Length ? Vector2.zero : Scene[Step], ChoreKit.Near(5f, delta));
        Shadow.Pose(shade, 0f, 0f, null);
        Tie();
        if (!isPlayed) return;
        ChoreHands.Now.Put(Mine == 0 ? Me : Holder(0), 1, Cross, new Vector3(0.17f, 0f, -0.02f), Around(Vector3.forward, Vector3.left), true);
        Light.Show(State.IsTurned ? 0.8f : 0.45f, State.IsTurned ? new Color(1f, 0.6f, 0.5f) : new Color(1f, 0.86f, 0.7f));
        if (IsHeard && off > 0.04f) Mixer.Here.Keep("Strings creak", Cross, 0.7f, 0.9f + 0.3f * strain);
    }

    // The cross goes along with the hands, and from it go the strings.
    void Tie()
    {
        Cross.localPosition = new Vector3(0.05f * shown.x, 0.7f + 0.05f * shown.y - 0.26f * down, -0.02f);
        Cross.localRotation = Quaternion.Euler(-10f * shown.y, 0f, -26f * shown.x);
        for (int i = 0; i < PuppetFigure.Tied; i++)
        {
            RopeMesh.Cord cord = rope.Cords[i];
            cord.Path[0] = Booth.InverseTransformPoint(Cross.TransformPoint(PuppetFigure.On(i)));
            cord.Path[1] = Booth.InverseTransformPoint(Her.Ties[i].position);
            cord.Wide[0] = cord.Wide[1] = 0.0011f;
        }
        rope.Show();
    }

    void Hear()
    {
        if (posed >= 0 && Step > posed) Sound("Puppet claps", Booth.position, 0.7f, 0.94f + 0.03f * Step);
        posed = Counted(Step);
        if (knots >= 0 && State.Knots > knots)
        {
            Sound("Puppet falls", Booth.position, 1f);
            lies = Lies;
        }
        knots = Counted(State.Knots);
        if (State.IsTurned && !wasTurned) Sound("Puppet turns", Booth.position, 1f);
        wasTurned = State.IsTurned;
    }

    // From the empty pews.
    protected override void Finished() => Sound("One clap", World(new Vector3(-1.8f, 1f, -1.6f)), 1f);
}
