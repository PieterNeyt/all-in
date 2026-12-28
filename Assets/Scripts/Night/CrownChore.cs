using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class CrownState : ChoreState
{
    // Of every piece of it: how far it shines, from 0 to 1.
    public float[] Shine = new float[0];
    // Who holds it, or -1.
    public int Holder = -1;
    public bool IsCross;
}

[Serializable]
public struct CrownAsk
{
    public CrownChore.Act What;
    public int Which;
    public float Shine;
    public bool IsCross;
}

// Alone: a black crown on a stand that does not want to be polished. One hand holds it, the mouse is the cloth. When it trembles, rubbing only does less. In the shine somebody stands behind you.
public class CrownChore : ChoreWork<CrownState, CrownAsk>
{
    public enum Act { Take, Rub, Shine, Leave }

    // How many pieces it has all around.
    public const int Pieces = 6;
    // Of the crown itself, in metres.
    public const float Radius = 0.135f, High = 0.085f;
    // The cloth: metres for a degree of the mouse, how far it goes, and how much it has to rub for one piece.
    const float PerTurn = 0.0042f, Wide = 0.075f, Tall = 0.05f, Needs = 1.1f, RubsEvery = 0.16f, Turns = 130f, Nearly = 12f;
    // Seconds that it is calm and that it trembles, and what is left of the rubbing then.
    const float CalmLeast = 5f, CalmMost = 8f, Trembles = 1.4f, Slower = 0.35f;
    const float Before = 0.55f, Counted = 3f;
    // From this piece on he stands in the shine, until you look away from it by so many degrees.
    const int ShowsFrom = 4;
    const float Away = 38f;

    // The silhouette on the front of the crown.
    public Transform Crown, Seat, Cloth, Behind;
    public Transform[] Grime;
    public ChoreLight Light;

    readonly float[] own = new float[Pieces];
    Vector3 clothRest;
    Quaternion clothTurn;
    float[] shown;
    Vector2 cloth;
    float untilCross, crossFor, rubbed, untilRattle, yaw, allFor;
    bool isHolding, isCross, wasSeen;

    void Awake()
    {
        (clothRest, clothTurn) = (Cloth.localPosition, Cloth.localRotation);
        shown = Enumerable.Repeat(1f, Pieces).ToArray();
    }

    // On the side of the door, so that he sees the throne behind it.
    Vector3 StandAt { get { Vector3 at = InRoom(Seat); return new Vector3(at.x, 0f, at.z - Before); } }

    // The first piece that is still dull.
    static int Front(float[] shine) => Mathf.Max(0, Array.FindIndex(shine, s => s < 1f));
    static float YawOf(int piece) => 180f - piece * 360f / Pieces;

    // ---- Where it is decided

    protected override void Deal(float progress) => State.Shine = Enumerable.Range(0, Pieces).Select(i => i < Mathf.RoundToInt(progress * Pieces) ? 1f : 0f).ToArray();

    protected override void Decide()
    {
        if (State.Holder >= 0 && !(IsOpen && CanWork(State.Holder, StandAt, Reach)))
        {
            (State.Holder, State.IsCross) = (-1, false);
            Changed();
        }
        // When the last of the work was not counted, a piece goes dull again.
        allFor = IsOpen && State.Shine.All(s => s >= 1f) ? allFor + Time.deltaTime : 0f;
        if (allFor < Counted) return;
        allFor = 0f;
        State.Shine[0] = 0f;
        Changed();
    }

    protected override void Judge(CrownAsk ask, int body)
    {
        if (!IsOpen || ask.Which < 0 || ask.Which >= Pieces) return;
        bool has = State.Holder == body;
        switch (ask.What)
        {
            case Act.Take when State.Holder < 0 && CanWork(body, StandAt, Reach): State.Holder = body; break;
            case Act.Leave when has: (State.Holder, State.IsCross) = (-1, false); break;
            case Act.Rub when has:
                State.IsCross = ask.IsCross;
                State.Shine[ask.Which] = Mathf.Max(State.Shine[ask.Which], Mathf.Min(ask.Shine, 0.99f));
                break;
            case Act.Shine when has: State.Shine[ask.Which] = 1f; break;
            default: return;
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (State.Holder == Me) return "Rub with the mouse";
        return State.Holder >= 0 ? Prompts.No($"{NameOf(State.Holder)} has it") : "Polish the crown";
    }

    public override HandMove MoveOf(int handle) => State.Holder == Me ? HandMove.Sides : HandMove.None;

    public override bool IsHeldAt(int handle) => IsOpen && (State.Holder == Me || State.Holder < 0);

    public override void Use(int handle)
    {
        if (IsOpen && State.Holder < 0) Ask(new CrownAsk { What = Act.Take });
    }

    public override void LetGo(int handle) => Ask(new CrownAsk { What = Act.Leave });

    protected override void Handle(float delta)
    {
        bool holds = State.Holder == Me;
        if (holds && !isHolding)
        {
            (cloth, isCross, untilCross) = (Vector2.zero, false, UnityEngine.Random.Range(CalmLeast, CalmMost));
            State.Shine.CopyTo(own, 0);
        }
        isHolding = holds;
        if (!holds) return;
        Vector2 before = cloth, wish = cloth + Hands() * PerTurn;
        cloth = new Vector2(Mathf.Clamp(wish.x, -Wide, Wide), Mathf.Clamp(wish.y, -Tall, Tall));
        float went = (cloth - before).magnitude;
        Lead(Room.transform.TransformPoint(StandAt), Seat.position + Vector3.up * 0.04f, delta);
        Tremble(delta);
        rubbed += went;
        if (rubbed > RubsEvery)
        {
            rubbed = 0f;
            Sound("Cloth rubs", Seat.position, 0.6f, UnityEngine.Random.Range(0.9f, 1.15f));
        }
        // Taken back by whoever decides, see Decide.
        for (int i = 0; i < Pieces; i++) if (own[i] >= 1f && State.Shine[i] == 0f) own[i] = 0f;
        int front = Front(own);
        // Not while it is still turning.
        if (own[front] < 1f && Mathf.Abs(Mathf.DeltaAngle(yaw, YawOf(front))) < Nearly)
        {
            own[front] = Mathf.Min(1f, own[front] + went * (isCross ? Slower : 1f) / Needs);
            if (own[front] >= 1f)
            {
                Ask(new CrownAsk { What = Act.Shine, Which = front });
                Chores.Now.Work(Chore.Task, Chores.Long / Pieces);
                return;
            }
        }
        if (MayTell()) Ask(new CrownAsk { What = Act.Rub, Which = front, Shine = own[front], IsCross = isCross });
    }

    void Tremble(float delta)
    {
        if (!isCross)
        {
            untilCross -= delta;
            if (untilCross <= 0f) (isCross, crossFor) = (true, 0f);
            return;
        }
        crossFor += delta;
        if (crossFor >= Trembles) (isCross, untilCross) = (false, UnityEngine.Random.Range(CalmLeast, CalmMost));
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        bool isOn = State.IsOn && State.Shine.Length == Pieces, isMine = isOn && isHolding && State.Holder == Me && !IsDone;
        float[] shine = isMine ? own : State.Shine;
        for (int i = 0; i < Pieces; i++)
        {
            shown[i] = Mathf.MoveTowards(shown[i], isOn ? 1f - shine[i] : 1f, 3f * delta);
            // It goes away from its edges to its middle.
            bool isDull = shown[i] > 0.02f;
            if (Grime[i].gameObject.activeSelf != isDull) Grime[i].gameObject.SetActive(isDull);
            Grime[i].localScale = new Vector3(Mathf.Sqrt(shown[i]), Mathf.Sqrt(shown[i]), 1f);
        }
        int front = isOn ? Front(shine) : 0;
        yaw = Mathf.MoveTowardsAngle(yaw, YawOf(front), Turns * delta);
        bool isWorked = isOn && !IsDone && State.Holder >= 0, trembles = isWorked && (isMine ? isCross : State.IsCross);
        OnSeat(trembles, delta);
        if (isWorked) Work(trembles, front);
        else Cloth.SetLocalPositionAndRotation(Vector3.Lerp(Cloth.localPosition, clothRest, 1f - Mathf.Exp(-8f * delta)), Quaternion.Slerp(Cloth.localRotation, clothTurn, 1f - Mathf.Exp(-8f * delta)));
        Reflect(isOn, front);
    }

    void OnSeat(bool trembles, float delta)
    {
        Vector3 at = Seat.position;
        Quaternion turn = Room.transform.rotation * Quaternion.Euler(0f, yaw, 0f);
        if (trembles)
        {
            float much = Settings.CalmCamera.IsOn ? 0.4f : 1f;
            at += new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Abs(Mathf.Sin(Time.time * 53f)), Mathf.Sin(Time.time * 63f)) * (0.004f * much);
            turn *= Quaternion.Euler(Mathf.Sin(Time.time * 57f) * 3f * much, 0f, Mathf.Sin(Time.time * 67f) * 3f * much);
            untilRattle -= delta;
            if (untilRattle <= 0f)
            {
                untilRattle = 0.22f;
                Sound("Crown rattles", at, 0.7f, UnityEngine.Random.Range(0.95f, 1.1f));
            }
        }
        Crown.SetPositionAndRotation(Vector3.Lerp(Crown.position, at, 1f - Mathf.Exp(-22f * delta)), turn);
    }

    void Work(bool trembles, int front)
    {
        // Others see the cloth go to and fro by itself.
        Vector2 at = State.Holder == Me ? cloth : new Vector2(Mathf.Sin(Time.time * 8f) * Wide * 0.8f, Mathf.Sin(Time.time * 3.1f) * Tall * 0.7f);
        Quaternion room = Room.transform.rotation, facing = room * Quaternion.Euler(0f, 180f - at.x / Radius * Mathf.Rad2Deg, 0f);
        Cloth.SetPositionAndRotation(Seat.position + facing * Vector3.forward * (Radius + 0.012f) + Vector3.up * (High * 0.5f + at.y), facing);
        ChoreHands.Now.Put(State.Holder, 1, Cloth, new Vector3(0f, 0f, 0.012f), ChoreHands.Flat(1, new Vector3(0.35f, 1f, 0f), Vector3.back), false);
        // The other one holds the rim, and does not go around with it.
        Quaternion back = Quaternion.Inverse(Crown.rotation) * room;
        ChoreHands.Now.Put(State.Holder, 0, Crown, back * new Vector3(-Radius * 0.96f, High * 0.5f, -0.03f), back * ChoreHands.Flat(0, new Vector3(0f, 0.5f, 1f), Vector3.right), false);
        float done = front / (float)Pieces;
        Light.Show(Mathf.Lerp(0.3f, 0.65f, done) + (trembles ? 0.12f : 0f), Color.Lerp(new Color(1f, 0.86f, 0.62f), new Color(1f, 0.55f, 0.4f), done));
    }

    // Under the soot of the last pieces somebody stands behind you. Nobody does.
    void Reflect(bool isOn, int front)
    {
        if (!isOn || front < ShowsFrom && !IsDone) wasSeen = false;
        Transform eye = Crew.Now.View.transform;
        bool isThere = isOn && State.Holder == Me && !IsDone && front >= ShowsFrom && !wasSeen || Behind.gameObject.activeSelf && !wasSeen;
        if (isThere && Vector3.Angle(eye.forward, Seat.position - eye.position) > Away) (isThere, wasSeen) = (false, true);
        if (isThere == Behind.gameObject.activeSelf) return;
        Behind.gameObject.SetActive(isThere);
        if (isThere) Sound("Breath behind", eye.position - eye.forward * 0.8f, 0.8f);
    }

    protected override void Finished() => Sound("Crown shines", Seat.position);
}
