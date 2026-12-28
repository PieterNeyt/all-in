using System;
using UnityEngine;

[Serializable]
public class StrapsState : HeldState
{
    // A bit for every strap that is loose, and how often one slapped back.
    public int Loose, Slaps;
    // Of every strap, how tight it is pulled now.
    public float[] Tight = new float[0];
}

// The torture room, together: somebody lies on the rack under a sheet. Undo the straps from the feet to the head, one of you at each side: pull it tight until the pin springs out, and then loose. He says thank you.
[DefaultExecutionOrder(27)]
public class RackStraps : HeldChore<StrapsState>
{
    public const int Rows = 3, Straps = Rows * 2;
    const float ToTight = 34f, ToLoose = 34f, Holds = 0.98f, SlapHeard = 14f, Speaks = 3.6f, GoneAfter = 5f, Hangs = -262f;

    // Of row 0 at the feet the left one and the right one, and so on to the head. The hinge of each is on the edge of the rack.
    public Transform[] Bands, StandAt;
    public Transform Guest, Head;

    readonly Quaternion[] rests = new Quaternion[Straps];
    readonly float[] fallen = new float[Straps], shown = new float[Straps];
    Quaternion headRest;
    float pull, out_, sinceDone = 100f, sinceStir = 100f;
    int loose = -1, slaps = -1;
    bool isPinOut, isGone;

    protected override int Handles => Straps;
    protected override Vector3 Stand(int handle) => InRoom(StandAt[handle]);

    void Awake()
    {
        for (int i = 0; i < Straps; i++) rests[i] = Bands[i].localRotation;
        headRest = Head.localRotation;
    }

    bool IsLoose(int strap) => State.IsOn && (State.Loose >> strap & 1) != 0;
    // The first row that is not loose on both sides.
    int Row
    {
        get
        {
            int row = 0;
            while (row < Rows - 1 && (State.Loose >> row * 2 & 3) == 3) row++;
            return row;
        }
    }

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        State.Loose = (1 << Mathf.FloorToInt(much * Straps + 0.01f)) - 1;
        State.Tight = new float[Straps];
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which < 0 || ask.Which >= Straps || State.Hold[ask.Which] != body || IsLoose(ask.Which)) return;
        if (ask.What == HeldWish.Move)
        {
            State.Tight[ask.Which] = Mathf.Clamp01(ask.To);
            return;
        }
        if (ask.Which / 2 != Row) return;
        State.Loose |= 1 << ask.Which;
        State.Hold[ask.Which] = -1;
        int count = 0;
        for (int i = 0; i < Straps; i++) if (IsLoose(i)) count++;
        State.Much = count / (float)Straps;
    }

    protected override void Dropped(int handle)
    {
        bool wasTight = State.Tight[handle] > 0.5f && !IsLoose(handle);
        State.Tight[handle] = 0f;
        if (!wasTight) return;
        State.Slaps++;
        Blunder(Stand(handle), SlapHeard);
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || IsLoose(handle) || !MayGrab(handle)) return "";
        if (handle / 2 != Row) return Prompts.No("From the feet to the head");
        return Mine != handle ? "Undo the strap" : isPinOut ? "Now pull it out" : "Pull it tight, until the pin springs out";
    }

    public override HandMove MoveOf(int handle) => Mine != handle ? HandMove.Hold : isPinOut ? HandMove.Up : HandMove.Down;

    public override void Use(int handle)
    {
        if (!Prompts.IsRefusal(PromptOf(handle))) base.Use(handle);
    }

    protected override void Grabbed(int handle) => (pull, out_, isPinOut) = (0f, 0f, false);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        if (IsLoose(Mine))
        {
            LetGo(Mine);
            return;
        }
        float hands = Hands().y;
        Lead(StandAt[Mine].position, Bands[Mine].position + Vector3.up * 0.08f, delta);
        if (!isPinOut)
        {
            pull = Mathf.Clamp01(pull - hands / ToTight);
            if (pull > Holds)
            {
                isPinOut = true;
                Sound("Chore buckle clicks", Bands[Mine].position, 0.9f);
            }
        }
        else
        {
            out_ = Mathf.Clamp01(out_ + hands / ToLoose);
            pull = 1f - out_;
        }
        if (!MayTell()) return;
        Say(HeldWish.Move, Mine, pull);
        if (out_ >= 1f) Say(HeldWish.Step, Mine);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn;
        sinceDone += delta;
        sinceStir += delta;
        if (!isOn) (isGone, sinceDone) = (false, 100f);
        // Later there is only an empty rack. Nobody saw him go.
        if (IsDone && sinceDone > GoneAfter && !isGone) isGone = !IsHeard || sinceDone > 90f || ChoreKit.IsUnseen(Guest.position);
        Set(Guest, isOn && !isGone);
        for (int i = 0; i < Straps; i++) Band(i, isOn, delta);
        Stir();
        Hear();
        if (IsOpen && Row > 0) Light.Show(0.18f * Row, new Color(0.85f, 0.92f, 1f));
    }

    void Band(int i, bool isOn, float delta)
    {
        Set(Bands[i], isOn);
        bool isLoose = IsLoose(i), isMine = Mine == i;
        fallen[i] = Mathf.MoveTowards(fallen[i], isLoose ? 1f : 0f, 3.2f * delta);
        shown[i] = Mathf.Lerp(shown[i], !isOn || isLoose ? 0f : isMine ? pull : State.Tight[i], ChoreKit.Near(16f, delta));
        // Over the edge, and it swings once more.
        float t = fallen[i], swing = t < 1f ? t * t : 1f;
        Bands[i].localRotation = rests[i] * Quaternion.Euler(Hangs * swing - (isMine && isPinOut ? 14f * out_ : 0f), 0f, 0f);
        Bands[i].localScale = new Vector3(1f, 1f, 1f - 0.12f * shown[i]);
        if (!IsOpen || isLoose || !IsHeld(i)) return;
        int body = isMine ? Me : Holder(i);
        ChoreHands.Now.Put(body, 1, Bands[i], new Vector3(0.02f, 0.05f, 0.02f), Around(Vector3.right, new Vector3(0f, 0.4f, 1f)), true);
        ChoreHands.Now.Put(body, 0, Bands[i], new Vector3(-0.12f, 0.02f, 0.05f), ChoreHands.Flat(0, new Vector3(0.3f, 0f, 1f), Vector3.up), false);
    }

    // He breathes, and what is loose begins to move.
    void Stir()
    {
        bool speaks = IsDone && sinceDone < Speaks;
        float breath = 0.02f * Mathf.Sin(Time.time * (speaks ? 3.4f : 1.7f)), jerk = sinceStir < 0.7f ? 0.05f * Mathf.Exp(-6f * sinceStir) * Mathf.Sin(sinceStir * 45f) : 0f;
        Guest.localScale = new Vector3(1f, 1f + breath + Mathf.Abs(jerk) * 2f, 1f + jerk);
        // At the end he lifts his head, towards whoever is nearest.
        float up = speaks ? Mathf.Clamp01(sinceDone * 1.6f) * Mathf.Clamp01((Speaks - sinceDone) * 2f) : 0f;
        Vector3 to = Head.parent.InverseTransformPoint(Crew.Now.View.transform.position);
        Head.localRotation = headRest * Quaternion.Euler(Mathf.Sign(to.z) * 24f * up, 0f, -32f * up);
    }

    void Hear()
    {
        int now = State.IsOn ? State.Loose : 0;
        if (loose >= 0 && now != loose)
            for (int i = 0; i < Straps; i++)
                if ((now & ~loose & 1 << i) != 0)
                {
                    sinceStir = 0f;
                    Sound("Chore strap falls", Bands[i].position, 0.9f);
                    if (!IsDone) Sound("Chore guest stirs", Head.position, 0.45f + 0.09f * i);
                }
        loose = Counted(now);
        if (slaps >= 0 && State.Slaps > slaps)
        {
            sinceStir = 0f;
            Sound("Chore strap slaps", Guest.position, 1f);
        }
        slaps = Counted(State.Slaps);
    }

    protected override void Finished()
    {
        sinceDone = 0f;
        Sound("Chore guest thanks", Head.position, 1f);
        if (House.Now.Here == Chore.Room) Tell("\"Thank you.\"", Speaks);
    }
}
