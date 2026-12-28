using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class DuetState : ChoreState
{
    // How many tunes are done, how many notes of this one, and how often it went wrong.
    public int Round, Step, Wrongs;
    // Side * 2, and one more for a long one. Side 0 is the west.
    public int[] Tune = new int[0];
    // Goes up when the horns on the wall begin. From just before that until they are done nobody else can blow.
    public int Calls;
    public bool IsCalling = true;
    // Who blows on each side, or -1; and who blew last.
    public int[] Blowers = { -1, -1 };
    public int Last = -1;
}

[Serializable]
public struct DuetAsk
{
    public DuetChore.Act What;
    public int Side;
    public float Seconds;
}

// Two horns high on the wall play a false tune, one on each side, and two trumpets on stands below have to give it back: the same side, and as long or as short. One player for each, or one who walks.
// After ThroneTrumpets, which also moves the horns on the wall.
[DefaultExecutionOrder(5)]
public class DuetChore : ChoreWork<DuetState, DuetAsk>
{
    public enum Act { Blow, Note }

    public const int Rounds = 3;
    public const float ShortFor = 0.24f, LongFor = 1.05f, LongFrom = 0.6f;
    const float Gap = 0.26f, Before = 1.1f, AgainAfter = 11f, Counted = 3f, MostBreath = 2.4f, Never = 1000f;
    const float Behind = 0.4f, Heard = 6f, WrongHeard = 14f, Lifts = 7f, Droops = 58f, Aims = 26f, ShriekFor = 1.6f;
    // The two do not fit together: that is how they were bought.
    static readonly float[] Pitches = { 1f, 1.36f };

    // Joints of the horns, the bell at their +z. West first.
    public Transform[] Trumpets, WallHorns;
    // Every horn on the wall, also those two.
    public Transform[] AllHorns;
    public ChoreLight Light;

    readonly AudioSource[] tones = new AudioSource[4];
    readonly float[] blows = new float[4];
    Quaternion[] rests, wallRests;
    float called = Never, wait, calling, silent, allFor, blown, shriek, untilNoise, droop;
    int calls = -1, round = -1, wrongs = -1, blowing = -1;

    void Awake() => (rests, wallRests) = (Array.ConvertAll(Trumpets, t => t.localRotation), Array.ConvertAll(AllHorns, h => h.localRotation));

    // Behind the mouthpiece.
    Vector3 StandAt(int side)
    {
        Vector3 at = Room.transform.InverseTransformPoint(Trumpets[side].TransformPoint(0f, 0f, -0.2f)), way = Room.transform.InverseTransformDirection(Trumpets[side].forward);
        way.y = 0f;
        at -= way.normalized * Behind;
        return new Vector3(at.x, 0f, at.z);
    }

    static float LengthOf(int note) => note % 2 == 1 ? LongFor : ShortFor;

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        State.Round = Mathf.Min(Rounds, Mathf.RoundToInt(progress * Rounds));
        if (State.Round < Rounds) Compose(Dice());
    }

    // One short and one long, one on each side: which comes first is all there is to remember.
    void Compose(System.Random chance)
    {
        int side = chance.Next(2), isLong = chance.Next(2);
        State.Tune = new[] { side * 2 + isLong, (1 - side) * 2 + 1 - isLong };
        Again(Before);
    }

    void Again(float after) => (State.Step, State.IsCalling, wait, silent) = (0, true, after, 0f);

    protected override void Decide()
    {
        for (int side = 0; side < 2; side++)
        {
            if (State.Blowers[side] < 0 || IsOpen && !State.IsCalling && CanWork(State.Blowers[side], StandAt(side), Reach)) continue;
            State.Blowers[side] = -1;
            Changed();
        }
        if (!IsOpen) return;
        if (State.Round >= Rounds)
        {
            // When not all of the work was counted, there is one more.
            allFor += Time.deltaTime;
            if (allFor < Counted) return;
            (allFor, State.Round) = (0f, Rounds - 1);
            Compose(new System.Random(Time.frameCount));
            Changed();
            return;
        }
        allFor = 0f;
        // They only play for whoever is there.
        if (!Crew.Now.Playing.Any(body => CanWork(body, Vector3.zero, 12f))) return;
        if (!State.IsCalling)
        {
            silent = State.Blowers.Any(b => b >= 0) ? 0f : silent + Time.deltaTime;
            if (silent < AgainAfter) return;
            Again(0f);
        }
        if (wait >= 0f)
        {
            wait -= Time.deltaTime;
            if (wait >= 0f) return;
            calling = State.Tune.Sum(LengthOf) + State.Tune.Length * Gap;
            State.Calls++;
            Changed();
            return;
        }
        calling -= Time.deltaTime;
        if (calling > 0f) return;
        State.IsCalling = false;
        Changed();
    }

    protected override void Judge(DuetAsk ask, int body)
    {
        if (!IsOpen || State.IsCalling || ask.Side < 0 || ask.Side > 1 || State.Round >= Rounds) return;
        if (ask.What == Act.Blow)
        {
            if (State.Blowers.Contains(body) || State.Blowers[ask.Side] >= 0 || !CanWork(body, StandAt(ask.Side), Reach)) return;
            (State.Blowers[ask.Side], silent) = (body, 0f);
            Changed();
            return;
        }
        if (State.Blowers[ask.Side] != body) return;
        (State.Blowers[ask.Side], State.Last) = (-1, body);
        if (State.Tune[State.Step] != ask.Side * 2 + (ask.Seconds >= LongFrom ? 1 : 0))
        {
            State.Wrongs++;
            Blunder(StandAt(ask.Side), WrongHeard);
            Again(ShriekFor + Before);
        }
        else if (++State.Step == State.Tune.Length)
        {
            State.Round++;
            if (State.Round < Rounds) Compose(new System.Random(Time.frameCount));
        }
        Changed();
    }

    // ---- The hands and the breath of whoever plays here

    public override string PromptOf(int side)
    {
        if (!IsOpen || State.Round >= Rounds) return "";
        int has = State.Blowers[side];
        if (has >= 0) return has == Me ? "" : Prompts.No($"{NameOf(has)} plays it");
        return State.IsCalling ? Prompts.No("Listen") : State.Step == 0 ? "Blow it back, short or long" : "Now the other one";
    }

    public override HandMove MoveOf(int side) => State.IsCalling ? HandMove.Listen : HandMove.Hold;

    public override bool IsHeldAt(int side) => IsOpen && State.Round < Rounds && !State.IsCalling && (State.Blowers[side] == Me || State.Blowers[side] < 0 && blowing < 0);

    public override void Use(int side)
    {
        if (IsHeldAt(side) && !State.Blowers.Contains(Me)) Ask(new DuetAsk { What = Act.Blow, Side = side });
    }

    // The breath ends with the key, see Handle.
    public override void LetGo(int side) { }

    protected override void Handle(float delta)
    {
        int now = Array.IndexOf(State.Blowers, Me);
        if (now < 0)
        {
            // Not again before the key was up.
            if (!Keys.Held(Do.Use)) blowing = -1;
            return;
        }
        if (blowing < 0) (blowing, blown, untilNoise) = (now, 0f, 0f);
        if (blown < 0f) return;
        Crew.Now.Mine.FeetBracedAt = Time.frameCount;
        Lead(Room.transform.TransformPoint(StandAt(now)), null, delta);
        blown += delta;
        untilNoise -= delta;
        if (untilNoise <= 0f)
        {
            untilNoise = 1f;
            Noise(Heard);
        }
        if (Keys.Held(Do.Use) && blown < MostBreath) return;
        Ask(new DuetAsk { What = Act.Note, Side = now, Seconds = blown });
        blown = -1f;
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!State.IsOn)
        {
            (calls, round, wrongs, called, blowing) = (-1, -1, -1, Never, -1);
            for (int i = 0; i < 4; i++) Tone(i, false, delta);
            return;
        }
        called += delta;
        if (round >= 0 && State.Round > round) Played();
        if (wrongs >= 0 && State.Wrongs > wrongs) Shriek();
        if (calls >= 0 && State.Calls > calls) called = 0f;
        (calls, round, wrongs) = (State.Calls, State.Round, State.Wrongs);
        shriek = Mathf.MoveTowards(shriek, 0f, delta / ShriekFor);
        int plays = State.IsCalling && !IsDone ? NoteAt(called) : -1;
        for (int side = 0; side < 2; side++)
        {
            Tone(side, !IsDone && State.Blowers[side] >= 0 && !(State.Blowers[side] == Me && blown < 0f), delta);
            Tone(2 + side, plays >= 0 && State.Tune[plays] / 2 == side, delta);
        }
        if (IsDone) return;
        for (int side = 0; side < 2; side++) if (State.Blowers[side] >= 0) Hold(side);
        if (plays >= 0 || shriek > 0f || State.Blowers.Any(b => b >= 0)) Light.Show(0.25f + 0.1f * State.Round + 0.2f * shriek, Color.Lerp(new Color(1f, 0.85f, 0.65f), new Color(1f, 0.4f, 0.3f), Mathf.Max(shriek, State.Round / 5f)));
    }

    // Which note of the tune sounds so long after it began, or -1 between two.
    int NoteAt(float since)
    {
        for (int i = 0; i < State.Tune.Length && since >= 0f; i++)
        {
            float length = LengthOf(State.Tune[i]);
            if (since < length) return i;
            since -= length + Gap;
        }
        return -1;
    }

    // One voice for each of the four: two trumpets, and two horns on the wall.
    void Tone(int which, bool sounds, float delta)
    {
        blows[which] = Mathf.MoveTowards(blows[which], sounds ? 1f : 0f, delta * 12f);
        Transform horn = which < 2 ? Trumpets[which] : WallHorns[which - 2];
        if (sounds && tones[which] == null && IsHeard)
        {
            tones[which] = Mixer.Here.Loop("Duet tone", horn, which < 2 ? 0.8f : 0.95f);
            // The horns of the wall sound lower.
            tones[which].pitch = Pitches[which % 2] * (which < 2 ? 1f : 0.75f);
        }
        if (sounds || tones[which] == null) return;
        tones[which].Stop();
        tones[which] = null;
        Sound("Duet ends", horn.position, 0.5f, Pitches[which % 2]);
    }

    void LateUpdate()
    {
        if (!Room.IsShown || !State.IsOn && droop == 0f) return;
        droop = Mathf.MoveTowards(droop, IsDone ? 1f : 0f, Time.deltaTime / 1.4f);
        for (int side = 0; side < 2; side++) Trumpets[side].localRotation = rests[side] * Quaternion.Euler(-Lifts * blows[side] + Trembling(blows[side], side), 0f, 0f);
        // Every round they turn a bit further to whoever plays below, and after a mistake all of them do.
        Vector3 eye = Crew.Now.View.transform.position;
        float turns = IsDone ? 0f : Mathf.Max(State.Round / (float)Rounds, shriek);
        for (int i = 0; i < AllHorns.Length; i++)
        {
            Transform horn = AllHorns[i];
            int own = Array.IndexOf(WallHorns, horn);
            float blow = Mathf.Max(own < 0 ? 0f : blows[2 + own], shriek);
            if (turns == 0f && blow == 0f && droop == 0f) continue;
            Quaternion aimed = Quaternion.RotateTowards(horn.parent.rotation * wallRests[i], Quaternion.LookRotation(eye - horn.position), Aims * turns);
            // Done: out of breath for good, each a little further than the next.
            horn.rotation = aimed * Quaternion.Euler(-4f * blow + Trembling(blow, i) + droop * droop * (Droops + 9f * Mathf.Sin(i * 2.1f)), 0f, 0f);
        }
    }

    static float Trembling(float much, int which) => much * (Settings.CalmCamera.IsOn ? 0.8f : 2.6f) * Mathf.Sin(Time.time * 47f + which);

    // The left hand ahead below the tube, the right one at the mouthpiece.
    void Hold(int side)
    {
        int body = State.Blowers[side];
        ChoreHands.Now.Put(body, 0, Trumpets[side], new Vector3(-0.02f, 0.05f, 0.24f), ChoreHands.Flat(0, new Vector3(0.6f, 0.2f, 0.5f), Vector3.up), true);
        ChoreHands.Now.Put(body, 1, Trumpets[side], new Vector3(0.02f, 0.03f, 0.02f), ChoreHands.Flat(1, new Vector3(-0.6f, 0.3f, 0.5f), Vector3.left), true);
    }

    void Played()
    {
        if (State.Last == Me) Chores.Now.Work(Chore.Task, Chores.Long / Rounds);
        Sound("Crown rattles", Trumpets[0].position, 0.5f, 0.8f);
    }

    void Shriek()
    {
        shriek = 1f;
        foreach (Transform horn in WallHorns) Sound("Throne fanfare", horn.position, 1f, 0.8f);
    }

    // Two notes were asked, and from far away comes a third one.
    protected override void Finished()
    {
        Sound("Duet dies", (WallHorns[0].position + WallHorns[1].position) / 2f);
        Sound("Duet answer", Crew.Now.View.transform.position + Room.transform.forward * -9f, 0.8f);
    }
}
