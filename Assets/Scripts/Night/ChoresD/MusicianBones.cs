using System;
using UnityEngine;

[Serializable]
public class BonesState : HeldState
{
    // Of every bone who carries it, or -1, and how far it is turned at its joint. How often somebody got a wrong one, and who threw what.
    public int[] By = new int[0];
    public float[] Turns = new float[0];
    public int Given, Wrongs, Thrower, Thrown;
}

// The ballroom, alone: three musicians miss a bone. Take one out of the cello case, find whose it is and turn it until it fits. Whoever gets a wrong one throws it back. Complete they play one last waltz.
[DefaultExecutionOrder(27)]
public class MusicianBones : HeldChore<BonesState>
{
    // The handles: first the musicians, then their bones in the case, in the same order.
    public const int Many = 3;
    // Degrees for a degree of the mouse, how near is right and for how long, and how it lies in his hands at first.
    const float PerDegree = 2.2f, Fits = 9f, Holds = 0.45f, First = 130f, Click = 24f;
    const float ThrowHeard = 14f, Flies = 0.7f, Plays = 6.5f;
    static readonly string[] Takes = { "Take the forearm", "Take the skull", "Take the shin" }, Misses = { "He looks for his arm", "He looks for his head", "He looks for his shin" };

    // The bones are the parts of the musicians themselves: in place they are where the model has them.
    public Transform[] Bones, CaseAt, StandAt, Heads, Bows;
    // It stays away as long as its arm is gone.
    public Transform Bow;
    // Of every bone, around what it turns, as it sees it itself.
    public Vector3[] Axes;

    Vector3[] joints;
    Quaternion[] rests, heads, bows;
    readonly float[] shown = new float[Many];
    readonly int[] clicks = new int[Many];
    float turn, held, thrown = 10f, played = 20f;
    int given = -1, wrongs = -1;

    protected override int Handles => Many;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    void Awake()
    {
        joints = Array.ConvertAll(Bones, b => b.localPosition);
        rests = Array.ConvertAll(Bones, b => b.localRotation);
        heads = Array.ConvertAll(Heads, h => h.localRotation);
        bows = Array.ConvertAll(Bows, b => b.localRotation);
    }

    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    int CarriedBy(int body) => Array.IndexOf(State.By, body);

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        State.By = new[] { -1, -1, -1 };
        State.Turns = new float[Many];
        State.Given = (1 << Mathf.RoundToInt(much * Many)) - 1;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        int bone = CarriedBy(body), which = ask.Which;
        if (which >= Many && which < Many * 2) Lift(which - Many, bone, body);
        if (which is < 0 or >= Many || bone < 0 || Has(State.Given, which)) return;
        if (bone != which)
        {
            if (ask.What != HeldWish.Step || !CanWork(body, Stand(which), Reach)) return;
            State.By[bone] = -1;
            State.Wrongs++;
            (State.Thrower, State.Thrown) = (which, bone);
            Blunder(Stand(which), ThrowHeard);
        }
        else if (State.Hold[which] != body) return;
        else if (ask.What == HeldWish.Move) State.Turns[bone] = ask.To;
        else
        {
            State.By[bone] = -1;
            State.Given |= 1 << bone;
            int count = 0;
            for (int i = 0; i < Many; i++) if (Has(State.Given, i)) count++;
            State.Much = count / (float)Many;
        }
    }

    void Lift(int which, int bone, int body)
    {
        if (!CanWork(body, InRoom(CaseAt[which]), Reach)) return;
        if (bone == which) State.By[bone] = -1;
        else if (bone < 0 && State.By[which] < 0 && !Has(State.Given, which)) State.By[which] = body;
    }

    // Whoever is caught or gone does not take it along.
    protected override void Go(float delta)
    {
        for (int i = 0; i < Many; i++)
        {
            if (State.By[i] < 0 || CanWork(State.By[i], Vector3.zero, float.PositiveInfinity)) continue;
            State.By[i] = -1;
            Changed();
        }
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        int bone = CarriedBy(Me);
        if (handle >= Many)
        {
            int own = handle - Many;
            return Has(State.Given, own) ? "" : bone == own ? "Put it back" : bone < 0 && State.By[own] < 0 ? Free(Takes[own]) : "";
        }
        if (Has(State.Given, handle) || !MayGrab(handle)) return "";
        return bone < 0 ? Prompts.No(Misses[handle]) : Mine == handle ? "Turn it until it fits" : "Give him the bone";
    }

    public override HandMove MoveOf(int handle) => handle >= Many ? HandMove.None : Mine == handle ? HandMove.Sides : HandMove.Hold;
    public override bool IsHeldAt(int handle) => handle < Many;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        if (handle >= Many || CarriedBy(Me) != handle) Say(HeldWish.Step, handle);
        else base.Use(handle);
    }

    protected override void Grabbed(int handle) => (turn, held) = (handle % 2 == 0 ? First : -First, 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Lead(StandAt[Mine].position, Joint(Mine), delta);
        if (CarriedBy(Me) != Mine)
        {
            LetGo(Mine);
            return;
        }
        turn = Mathf.DeltaAngle(0f, turn + Hands().x * PerDegree);
        held = Mathf.Abs(turn) < Fits ? held + delta : 0f;
        if (held > Holds)
        {
            held = 0f;
            Say(HeldWish.Step, Mine);
        }
        else if (MayTell()) Say(HeldWish.Move, Mine, turn);
    }

    bool IsLoose(Transform part) => State.IsOn && Array.IndexOf(Bones, part) is int bone and >= 0 && !Has(State.Given, bone);
    Vector3 Joint(int bone) => Bones[bone].parent.TransformPoint(joints[bone]);

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (Mine >= 0) BendOver(Joint(Mine), 0.75f, 0.35f, delta);
        else BendOver(Bones[0].position, 0.75f, 0.35f, delta);
        thrown += delta;
        played += delta;
        if (State.IsOn) Hear();
        if (IsOpen && Mine >= 0) Light.Show(0.4f, new Color(1f, 0.85f, 0.65f));
        else if (played < Plays) Light.Show(0.55f, new Color(1f, 0.7f, 0.5f));
    }

    // They saw the air for one waltz, and then they all look at you.
    void Play()
    {
        float much = Mathf.Clamp01(played * 2f) * Mathf.Clamp01((Plays - played) * 2f);
        for (int i = 0; i < Bows.Length; i++) if (!IsLoose(Bows[i])) Bows[i].localRotation = bows[i] * Quaternion.Euler(0f, 13f * much * Mathf.Sin(played * 5.2f + i), 0f);
        Set(Bow, !IsLoose(Bones[0]));
        for (int i = 0; i < Many; i++)
        {
            if (IsLoose(Heads[i])) continue;
            Vector3 way = Heads[i].parent.InverseTransformPoint(Crew.Now.View.transform.position) - Heads[i].localPosition;
            float looks = Mathf.SmoothStep(0f, 1f, (played - Plays + 1.5f) * 2f) * (played < Plays + 4f ? 1f : 0f);
            Quaternion nods = heads[i] * Quaternion.Euler(0f, 0f, 9f * much * Mathf.Sin(played * 2.6f + i)), to = Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -80f, 80f), 0f);
            Heads[i].localRotation = Quaternion.Slerp(nods, to, looks);
        }
    }

    // After everybody has moved.
    void LateUpdate()
    {
        for (int i = 0; i < Many; i++)
        {
            Transform bone = Bones[i];
            if (!State.IsOn || Has(State.Given, i))
            {
                (bone.localPosition, bone.localRotation) = (joints[i], rests[i]);
                continue;
            }
            int body = State.By[i];
            bool isCarried = IsOpen && body >= 0 && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body);
            if (!isCarried) Lie(i);
            else if (IsHeld(i)) Fit(i, body);
            else Carry(i, body);
        }
        Play();
    }

    void Lie(int i)
    {
        Bones[i].SetPositionAndRotation(CaseAt[i].position, CaseAt[i].rotation);
        if (thrown > Flies || State.Thrown != i) return;
        float t = thrown / Flies;
        Bones[i].position = Vector3.Lerp(Joint(State.Thrower), CaseAt[i].position, t) + Vector3.up * 1.3f * Mathf.Sin(t * Mathf.PI);
        Bones[i].rotation = CaseAt[i].rotation * Quaternion.Euler(720f * t, 0f, 0f);
    }

    void Carry(int i, int body)
    {
        Player who = Crew.Now.Bodies[body];
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
        Vector3 held = who.Eye.position + heading * new Vector3(0.1f, body == Me ? -0.36f : -0.5f, 0.32f);
        Bones[i].SetPositionAndRotation(held, heading * Quaternion.Euler(0f, 90f, 0f));
        Grip(i, body, heading);
    }

    void Fit(int i, int body)
    {
        float goal = body == Me ? turn : State.Turns[i];
        shown[i] = Mathf.LerpAngle(shown[i], goal, ChoreKit.Near(16f, Time.deltaTime));
        Quaternion rest = Bones[i].parent.rotation * rests[i];
        // A little out of its joint until it is right.
        float off = Mathf.Lerp(0.012f, 0.07f, Mathf.Abs(shown[i]) / 90f);
        Bones[i].SetPositionAndRotation(Joint(i) + rest * Axes[i] * off, rest * Quaternion.AngleAxis(shown[i], Axes[i]));
        int click = Mathf.RoundToInt(shown[i] / Click);
        if (click != clicks[i]) Sound("Bone turns", Joint(i), 0.5f, 1.15f - Mathf.Abs(shown[i]) / 400f);
        clicks[i] = click;
        Grip(i, body, Quaternion.Euler(0f, Crew.Now.Bodies[body].transform.eulerAngles.y, 0f));
    }

    // Both palms around the middle of it.
    void Grip(int i, int body, Quaternion heading)
    {
        Transform bone = Bones[i];
        Vector3 middle = Axes[i] * 0.13f;
        for (int hand = 0; hand < 2; hand++)
        {
            Vector3 side = Quaternion.Inverse(bone.rotation) * heading * (hand == 0 ? Vector3.left : Vector3.right), ahead = Quaternion.Inverse(bone.rotation) * heading * Vector3.forward;
            ChoreHands.Now.Put(body, hand, bone, middle + side * (i == 1 ? 0.085f : 0.035f), ChoreHands.Flat(hand, ahead, -side), false);
        }
    }

    void Hear()
    {
        if (given >= 0 && State.Given != given) for (int i = 0; i < Many; i++) if (Has(State.Given & ~given, i)) Sound("Bone fits", Joint(i), 0.9f);
        given = Counted(State.Given);
        if (wrongs >= 0 && State.Wrongs > wrongs)
        {
            thrown = 0f;
            Sound("Bone thrown", Joint(State.Thrower), 1f);
        }
        wrongs = Counted(State.Wrongs);
    }

    protected override void Finished()
    {
        played = 0f;
        Sound("Dead waltz", Heads[1].position, 1f);
    }
}
