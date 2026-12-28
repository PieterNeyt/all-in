using System;
using UnityEngine;

[Serializable]
public class ChoreState
{
    // The night for which it was dealt, and whether it is one of that night.
    public int Night;
    public bool IsOn;
    // He came to look for a mistake here once, and that is enough.
    public bool HasLured;
}

// The work of one task, the same on every computer. How far it is belongs to Chores; here is only how the things in the room stand and who has his hands on them.
// Whoever has hold of something works it out on his own computer and tells the host, so that it moves at once.
public abstract class ChoreWork<TState, TAsk> : Post<TState, TAsk>, IHandled, IShowsMove, ITonight where TState : ChoreState, new() where TAsk : struct
{
    const float TellsEvery = 0.08f, Steps = 4f, Turns = 160f;
    // As far as it can be touched, and from there to where the work is done: nearer than that a prompt would be refused without a word.
    protected const float Reach = TouchRules.Far + 1f;

    public Chore Chore;
    public Room Room;

    float untilTell, had;
    // Null until this computer has looked once: whoever comes later does not hear it end.
    bool? wasDone;

    protected override string Line => "chore " + Chore.Task;

    // Of tonight, and not finished.
    public bool IsOpen => State.IsOn && !IsDone && Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon;
    public bool IsDone => State.IsOn && Chores.Now.IsDone(Chore.Task);
    protected bool IsHeard => House.Now.IsPlaced(Chore.Room);

    // Where it is decided: how everything stands when nobody has begun, or as far as Progress says.
    protected abstract void Deal(float progress);
    // Where it is decided, every frame: whoever cannot go on loses his hold.
    protected abstract void Decide();
    protected abstract void Show(float delta);
    // Every frame, for whoever plays here and has hold of something.
    protected abstract void Handle(float delta);

    public abstract string PromptOf(int handle);
    public virtual HandMove MoveOf(int handle) => HandMove.None;
    public abstract bool IsHeldAt(int handle);
    public abstract void Use(int handle);
    public abstract void LetGo(int handle);

    protected override void Update()
    {
        if (Decides)
        {
            bool isOn = Chores.Now.IsTonight(Chore.Task);
            int night = Night.Now.State.Number;
            float progress = Chores.Now.Progress(Chore.Task);
            // Less than before: the same task was dealt again.
            if (State.Night != night || State.IsOn != isOn || progress < had - 0.01f)
            {
                State = new TState { Night = night, IsOn = isOn };
                if (isOn) Deal(progress);
                Changed();
            }
            had = progress;
            if (isOn) Decide();
        }
        base.Update();
        if (IsOpen) Handle(Time.deltaTime);
        if (State.Night > 0)
        {
            if (IsDone && wasDone == false) Finished();
            wasDone = IsDone;
        }
        Show(Time.deltaTime);
    }

    // On every computer, at the moment that it is done.
    protected virtual void Finished() { }

    // On his feet in this room, near that place of it.
    protected bool CanWork(int body, Vector3 place, float reach)
    {
        if (!Crew.Now.IsPlaying(body) || !Night.Now.IsLoose(body) || Hunter.Now.IsHidden(body) || Hunter.Now.Drags(body) || LastBlow.Now.Has(body) || Trips.Now.IsTripping(body)) return false;
        RoomSpot at = Crew.Now.At(body);
        Vector3 way = at.At - place;
        way.y = 0f;
        return at.Room == Chore.Room && way.magnitude < reach;
    }

    // The same night deals the same.
    protected System.Random Dice() => new System.Random(Cast);
    // A guest can hear of the new night here before he hears its seed.
    protected int Cast => unchecked((int)Night.Now.State.Seed * 31 + State.Night * 7 + Chore.Task);

    protected Vector3 InRoom(Transform thing) => Room.transform.InverseTransformPoint(thing.position);

    // True a few times a second, for what the host has to know while something moves.
    protected bool MayTell()
    {
        untilTell -= Time.deltaTime;
        if (untilTell > 0f) return false;
        untilTell = TellsEvery;
        return true;
    }

    // Whoever plays here made this noise.
    protected void Noise(float reach) => Hunter.Now.Noise(Crew.Now.At(Me), reach);

    // Where it is decided: a loud mistake at this place in the room.
    protected void Blunder(Vector3 at, float reach)
    {
        if (State.HasLured) return;
        State.HasLured = true;
        Hunter.Now.Noise(new RoomSpot(Chore.Room, at), reach);
        Changed();
    }

    protected AudioSource Sound(string name, Vector3 at, float loudness = 1f, float pitch = 1f)
    {
        if (!IsHeard) return null;
        AudioSource heard = Mixer.Here.Play(name, at, loudness);
        heard.pitch = pitch;
        return heard;
    }

    // The mouse is for the hands and the feet stand still, this frame. In degrees, up is up.
    protected static Vector2 Hands()
    {
        Player who = Crew.Now.Mine;
        who.HandsTurnedAt = who.FeetBracedAt = Time.frameCount;
        Vector2 turn = Player.Turning;
        return Settings.Invert.IsOn ? new Vector2(turn.x, -turn.y) : turn;
    }

    // Whoever plays here goes to where he can work, and as long as it lasts also looks there.
    protected static void Lead(Vector3 place, Vector3? looksAt, float delta)
    {
        Player who = Crew.Now.Mine;
        Vector3 off = place + ChoreHands.Now.Closer - who.transform.position;
        off.y = 0f;
        ChoreHands.Now.IsAtPlace = off.magnitude < 0.06f;
        if (off.magnitude > 0.02f) who.StepAside(Vector3.ClampMagnitude(off * Mathf.Min(1f, 8f * delta), Steps * delta));
        if (looksAt == null) return;
        Vector3 to = Quaternion.Inverse(who.Eye.rotation) * (looksAt.Value - (ChoreHands.Now.SawFrom ?? who.Eye.position));
        Vector2 turn = new Vector2(Mathf.Atan2(to.x, to.z), Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg;
        who.Look(Vector2.ClampMagnitude(turn * (1f - Mathf.Exp(-7f * delta)), Turns * delta));
    }

    protected static string NameOf(int body) => NetPlayer.NameOf(body);
}
