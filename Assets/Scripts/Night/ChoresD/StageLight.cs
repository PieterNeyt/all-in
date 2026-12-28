using System;
using UnityEngine;

public enum Slip : byte { NotYet, Now, Over }

[Serializable]
public class StageState : HeldState
{
    // Where the mirror looks, in degrees to the right and up.
    public Vector2 Aim;
    // How crooked every piece stands, in degrees, a bit for each that is right, and how often one fell.
    public float[] Tilts = new float[0];
    public int Right, Falls;
    // The light goes to the hall by itself, once.
    public Slip Slip;
}

// The theatre, together: one turns the candle mirror, the other sets the scenery straight in its light. Alone the mirror stays as you leave it. Once it looks at the pews, and somebody sits there.
[DefaultExecutionOrder(27)]
public class StageLight : HeldChore<StageState>
{
    public const int Mirror = 0, Pieces = 3;
    // Degrees for a degree of the mouse, how far it turns, and how wide its light is.
    const float PerDegree = 0.55f, Aside = 48f, High = 14f, Lit = 9.5f;
    // Degrees again: what is straight, what is so far over that it falls, and how it leans then.
    const float Tips = 0.6f, Upright = 2.4f, Over = 8.5f, Leans = 24f;
    const float Stays = 0.45f, FallHeard = 16f, Slips = 3.2f, Behind = 0.55f;

    public Transform Head, Shine;
    public Light Beam;
    // On the stage, and of each how high its middle is.
    public Transform[] Flats, StandAt;
    public float[] Middles;
    // On the pew.
    public Transform Guest;

    readonly float[] shown = new float[Pieces];
    Vector2 aim;
    float tilt, stood, slipped, power;
    int right = -1, falls = -1, slip = -1;

    protected override int Handles => 1 + Pieces;
    protected override Vector3 Stand(int handle) => handle == Mirror ? InRoom(Head) - Quaternion.Euler(0f, Aim.x, 0f) * Vector3.forward * Behind : InRoom(StandAt[handle - 1]);

    void Awake() => power = Beam.intensity;

    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    Vector2 Aim => Mine == Mirror ? aim : State.Aim;
    // In the room.
    Vector3 Way => Quaternion.Euler(-Aim.y, Aim.x, 0f) * Vector3.forward;
    Vector3 MiddleOf(int piece) => Flats[piece].position + Vector3.up * Middles[piece];
    bool IsLit(int piece) => State.Slip != Slip.Now && Vector3.Angle(Room.transform.TransformDirection(Way), MiddleOf(piece) - Head.position) < Lit;

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        int done = Mathf.FloorToInt(much * Pieces + 0.01f);
        State.Right = (1 << done) - 1;
        State.Tilts = new float[Pieces];
        for (int i = done; i < Pieces; i++) State.Tilts[i] = i % 2 == 0 ? Leans : -Leans;
        State.Aim = new Vector2(-32f, -6f);
        State.Slip = done > 1 ? Slip.Over : Slip.NotYet;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which < 0 || ask.Which >= Handles || State.Hold[ask.Which] != body) return;
        int piece = ask.Which - 1;
        if (ask.Which == Mirror)
        {
            if (State.Slip != Slip.Now) State.Aim = new Vector2(Mathf.Clamp(ask.By.x, -Aside, Aside), Mathf.Clamp(ask.By.y, -High, High));
        }
        else if (!Has(State.Right, piece))
        {
            State.Tilts[piece] = Mathf.Clamp(ask.To, -Leans, Leans);
            if (ask.What == HeldWish.Step) Settle(piece);
        }
    }

    // Straight, or on its other side.
    void Settle(int piece)
    {
        if (Mathf.Abs(State.Tilts[piece]) > Upright)
        {
            State.Falls++;
            Blunder(Stand(piece + 1), FallHeard);
            return;
        }
        State.Tilts[piece] = 0f;
        State.Right |= 1 << piece;
        int count = 0;
        for (int i = 0; i < Pieces; i++) if (Has(State.Right, i)) count++;
        State.Much = count / (float)Pieces;
        if (count == Pieces - 1 && State.Slip == Slip.NotYet) (State.Slip, slipped) = (Slip.Now, 0f);
    }

    protected override void Go(float delta)
    {
        if (State.Slip != Slip.Now || (slipped += delta) < Slips) return;
        State.Slip = Slip.Over;
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen || !MayGrab(handle)) return "";
        if (handle == Mirror) return Mine == Mirror ? "Light the crooked scenery" : "Turn the candle mirror";
        if (Has(State.Right, handle - 1)) return "";
        return !IsLit(handle - 1) ? Prompts.No("Too dark. Turn the mirror to it") : "Set it straight";
    }

    public override HandMove MoveOf(int handle) => Mine == handle ? HandMove.Sides : HandMove.Hold;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && prompt != "" && !Prompts.IsRefusal(prompt)) base.Use(handle);
    }

    protected override void Grabbed(int handle) => (aim, tilt, stood) = (State.Aim, handle == Mirror ? 0f : State.Tilts[handle - 1], 0f);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        Vector2 hands = Hands();
        if (Mine > Mirror)
        {
            Straighten(Mine - 1, hands.x, delta);
            return;
        }
        Lead(World(Stand(Mirror)), Head.position + Head.forward * 6f, delta);
        if (State.Slip == Slip.Now) return;
        aim += hands * PerDegree;
        aim = new Vector2(Mathf.Clamp(aim.x, -Aside, Aside), Mathf.Clamp(aim.y, -High, High));
        if (MayTell()) Push(Mirror, aim);
    }

    void Straighten(int piece, float hands, float delta)
    {
        Lead(StandAt[piece].position, MiddleOf(piece), delta);
        if (Has(State.Right, piece))
        {
            LetGo(Mine);
            return;
        }
        if (!IsLit(piece)) return;
        // To the right it leans to the right, seen from him.
        tilt = Mathf.Clamp(tilt - hands * Tips, -Leans, Leans);
        stood = Mathf.Abs(tilt) < Upright ? stood + delta : 0f;
        // The host knows from which side it came, for past the middle it is not told.
        bool isPast = Mathf.Sign(tilt) != Mathf.Sign(State.Tilts[piece]);
        if (isPast && Mathf.Abs(tilt) > Over)
        {
            Say(HeldWish.Step, Mine, Leans * Mathf.Sign(tilt));
            LetGo(Mine);
        }
        else if (!MayTell()) return;
        else if (stood > Stays) Say(HeldWish.Step, Mine, tilt);
        else if (!isPast) Say(HeldWish.Move, Mine, tilt);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (Mine > Mirror) BendOver(MiddleOf(Mine - 1), 1.15f, 0.1f, delta);
        else BendOver(Head.position, 0.75f, 0.52f, delta);
        bool isOn = State.IsOn && Room.IsShown;
        if (Beam.enabled != isOn) Beam.enabled = isOn;
        Set(Shine, isOn);
        Set(Guest, isOn && State.Slip == Slip.Now);
        if (!State.IsOn) return;
        Hear();
        for (int i = 0; i < Pieces; i++)
        {
            float goal = Mine == i + 1 ? tilt : State.Tilts[i];
            shown[i] = Mathf.Lerp(shown[i], goal, ChoreKit.Near(16f, delta));
            Flats[i].localRotation = Quaternion.Euler(0f, 0f, shown[i]);
        }
        Turn(delta);
        if (!IsOpen) return;
        Hold();
        // With the hall dark only the mirror counts.
        bool isBusy = false;
        for (int i = 0; i < Handles; i++) isBusy |= IsHeld(i);
        if (isBusy || State.Slip == Slip.Now) Light.Show(State.Slip == Slip.Now ? 0.88f : 0.62f, new Color(0.85f, 0.88f, 1f));
    }

    void Hold()
    {
        for (int i = 0; i < Handles; i++)
        {
            if (!IsHeld(i)) continue;
            int body = Mine == i ? Me : Holder(i);
            for (int hand = 0; hand < 2; hand++)
            {
                float side = hand == 0 ? -1f : 1f;
                if (i == Mirror) ChoreHands.Now.Put(body, hand, Head, new Vector3(side * 0.37f, 0f, 0f), Around(new Vector3(-side, 0f, 0f), Vector3.forward), true);
                else ChoreHands.Now.Put(body, hand, Flats[i - 1], new Vector3(side * 0.24f, Middles[i - 1], -0.03f), ChoreHands.Flat(hand, Vector3.up, Vector3.forward), false);
            }
        }
    }

    void Turn(float delta)
    {
        bool isSlipping = State.Slip == Slip.Now;
        Quaternion goal = isSlipping ? Quaternion.LookRotation(Guest.position + Vector3.up * 0.95f - Head.position) : Room.transform.rotation * Quaternion.LookRotation(Way), before = Head.rotation;
        Head.rotation = Quaternion.RotateTowards(before, Quaternion.Slerp(before, goal, ChoreKit.Near(10f, delta)), 150f * delta);
        if (IsHeard && Quaternion.Angle(before, Head.rotation) > 6f * delta) Mixer.Here.Keep("Mirror squeaks", Head, 0.5f);
        Beam.intensity = power * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 7f, 5f));
    }

    void Hear()
    {
        for (int i = 0; i < Pieces; i++) if (right >= 0 && Has(State.Right & ~right, i)) Sound("Flat stands", Flats[i].position, 0.9f);
        right = Counted(State.Right);
        if (falls >= 0 && State.Falls > falls) Sound("Flat falls", Flats[1].position, 1f);
        falls = Counted(State.Falls);
        if (slip >= 0 && (int)State.Slip > slip && State.Slip == Slip.Now) Sound("Somebody in the hall", Guest.position + Vector3.up, 1f);
        slip = Counted((int)State.Slip);
        if (Mine > Mirror && Mathf.Abs(shown[Mine - 1] - tilt) > 0.25f) Mixer.Here.Keep("Flat drags", Flats[Mine - 1], 0.6f);
    }

    // The pews are empty, and they like it.
    protected override void Finished()
    {
        for (int i = 0; i < 3; i++) Sound("One clap", World(new Vector3(-1.8f + 1.8f * i, 1f, -1.6f)), 0.8f, 0.92f + 0.08f * i);
    }
}
