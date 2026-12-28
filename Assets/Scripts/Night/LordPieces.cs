using System;
using System.Linq;
using UnityEngine;

[Serializable]
public struct PieceAsk
{
    // Whose rope is pulled.
    public int Which;
}

// What stands and hangs along the road back and comes down on Gerald, see RoadPieces. Decided where he is; every computer draws it by what it hears.
// Before he is drawn, after LordHunt.
[DefaultExecutionOrder(46)]
public class LordPieces : Post<PiecesState, PieceAsk>
{
    // Degrees: how far a cabinet falls on him, and on the floor. Metres: how high he holds up what lies on him.
    const float OnHim = 58f, OnFloor = 86f, Held = 0.75f, Shakes = 22f;
    const float Falls = 0.32f, HangsHigh = 3.1f, LeastHigh = 1.2f, Feels = 9f;

    public static LordPieces Now { get; private set; }

    // By the scene builder. Kinds: as PieceKind. Broken: what is left of each.
    public GameObject[] Kinds, Broken;

    class Shown
    {
        public RoadPiece Piece;
        public RoomThing Whole, Left;
        public PieceRope Rope;
        public float High = -1f, Since, Angle;
        public bool HasFallen, IsBroken;
    }

    RoadPieces rules;
    Shown[] shown = new Shown[0];

    protected override string Line => "lord pieces";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Only where it is decided

    public void Begin(IHunterWorld world, RoomSpot front)
    {
        rules = new RoadPieces(State);
        rules.Lay(world, LastDay.Now.Road.Skip(1).Reverse().ToList(), front, (int)(Night.Now.State.Seed % 100000));
        Changed();
    }

    public void End()
    {
        if (State.All.Count == 0) return;
        State.All.Clear();
        Changed();
    }

    public void Step(float delta, LordRules him, LordPrey[] people, RoomSpot bomb)
    {
        if (rules.Step(delta, him, people, bomb)) Changed();
    }

    protected override void Judge(PieceAsk ask, int body)
    {
        if (!LordHunt.IsOn || !Night.Now.IsLoose(body) || LordHunt.Now.IsDown(body) || !rules.Pull(ask.Which, Crew.Now.At(body))) return;
        Changed();
    }

    // From any computer.
    public void Pull(int which) => Ask(new PieceAsk { Which = which });

    // ---- On every computer

    void LateUpdate()
    {
        if (shown.Length != State.All.Count || shown.Length > 0 && shown[0].Piece.At.At != State.All[0].At.At) Lay();
        for (int i = 0; i < shown.Length; i++)
        {
            shown[i].Piece = State.All[i];
            Show(shown[i], Time.deltaTime);
        }
    }

    void Lay()
    {
        foreach (Shown old in shown)
        {
            Destroy(old.Whole.Root.gameObject);
            Destroy(old.Left.Root.gameObject);
        }
        shown = State.All.Select((piece, i) =>
        {
            // Whoever comes in later finds it on the floor.
            var one = new Shown { Piece = piece, Whole = new RoomThing(Kinds[(int)piece.Kind], transform), Left = new RoomThing(Broken[(int)piece.Kind], transform), HasFallen = piece.HasFallen, IsBroken = piece.HasFallen };
            one.Rope = one.Whole.Root.GetComponentInChildren<PieceRope>(true);
            if (one.Rope != null) one.Rope.Which = i;
            return one;
        }).ToArray();
    }

    void Show(Shown one, float delta)
    {
        RoadPiece piece = one.Piece;
        RoomSpot down = new RoomSpot(piece.At.Room, piece.Down, piece.At.Turn);
        if (!House.Now.IsPlaced(piece.At.Room))
        {
            one.Whole.Hide();
            one.Left.Hide();
            if (piece.HasFallen) (one.HasFallen, one.IsBroken) = (true, true);
            return;
        }
        if (piece.HasFallen && !one.HasFallen)
        {
            (one.HasFallen, one.Since) = (true, 0f);
            Vector3 from = House.Now.World(piece.At) + Vector3.up * 1.5f;
            Mixer.Here.Play(piece.Kind == PieceKind.Cabinet ? "Cabinet tips" : piece.Kind == PieceKind.Ceiling ? "Ceiling gives" : "Chain snaps", from, 1f);
        }
        one.Since += delta;
        if (one.IsBroken)
        {
            one.Whole.Hide();
            one.Left.Show(piece.Kind == PieceKind.Cabinet ? Ahead(piece.At, 1.05f) : down, 0f, Quaternion.identity);
            return;
        }
        if (piece.Kind == PieceKind.Cabinet) Tip(one);
        else Drop(one, down);
    }

    static RoomSpot Ahead(RoomSpot at, float far) => new RoomSpot(at.Room, at.At + Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * far, at.Turn);

    // He lies under it as long as he is held there, and after that he throws it to pieces.
    static bool IsOnHim(Shown one) => one.Piece.HasHit && LordHunt.IsOn && LordHunt.Now.State.Mood == LordMood.Pinned;

    void Tip(Shown one)
    {
        RoadPiece piece = one.Piece;
        if (one.Rope.Solid.enabled == one.HasFallen) one.Rope.Solid.enabled = !one.HasFallen;
        float part = one.HasFallen ? Mathf.Clamp01(one.Since / RoadPieces.Tips) : 0f, most = piece.HasHit ? OnHim : OnFloor, angle = most * part * part, goes = 420f * Time.deltaTime;
        bool isOnHim = IsOnHim(one);
        if (part >= 1f && isOnHim) angle -= Lifts();
        if (one.Since - Time.deltaTime < RoadPieces.Tips && part >= 1f && one.HasFallen) Land(one, House.Now.World(new RoomSpot(piece.At.Room, piece.Down)), "Cabinet falls");
        one.Angle = Mathf.MoveTowards(one.Angle, angle, goes);
        // Over its front edge.
        Quaternion tips = Quaternion.Euler(one.Angle, 0f, 0f);
        Vector3 edge = new Vector3(0f, 0f, PieceRope.Deep);
        one.Whole.Show(piece.At, 0f, tips);
        if (one.Whole.IsOn) one.Whole.Root.position += one.Whole.Turn * (edge - tips * edge);
        if (part >= 1f && one.Since > RoadPieces.Tips + 0.3f && !isOnHim) Break(one);
    }

    void Drop(Shown one, RoomSpot down)
    {
        PieceKind kind = one.Piece.Kind;
        if (one.High < 0f) one.High = LordActs.CeilingAt(down);
        float hangs = kind == PieceKind.Chandelier ? Mathf.Max(2.4f, Mathf.Min(one.High - 0.6f, HangsHigh)) : one.High, lies = kind == PieceKind.Chandelier ? LeastHigh * 0.8f : LeastHigh;
        float part = one.HasFallen ? Mathf.Clamp01(one.Since / Falls) : 0f, high = Mathf.Lerp(hangs, lies, part * part);
        bool isOnHim = IsOnHim(one);
        if (one.HasFallen && one.Since >= Falls && one.Since - Time.deltaTime < Falls) Land(one, House.Now.World(down), kind == PieceKind.Ceiling ? "Ceiling falls" : "Chandelier falls");
        if (part >= 1f && isOnHim) high += Lifts() * 0.02f;
        one.Whole.Show(down, high, Quaternion.Euler(part * 9f, 0f, part >= 1f ? 6f + 2f * Mathf.Sin(Time.time * Shakes) * Lifts() * 0.05f : 1.2f * Mathf.Sin(Time.time * 0.8f + down.At.x)));
        if (part >= 1f && one.Since > Falls + 0.3f && !isOnHim) Break(one);
    }

    // As LordPoses.Pinned pushes against it.
    static float Lifts() => 9f * Mathf.Max(0f, Mathf.Sin((LordHunt.Now.State.Since * 0.8f - 0.35f) * 2f * Mathf.PI));

    void Land(Shown one, Vector3 at, string sound)
    {
        Mixer.Here.Play(sound, at + Vector3.up * 0.5f, 1f).minDistance = 6f;
        LordActs.Now.Dust(at, one.Piece.At.Room, 1f);
        LordActs.Now.Shake(at, Feels);
    }

    void Break(Shown one)
    {
        one.IsBroken = true;
        Vector3 at = House.Now.World(new RoomSpot(one.Piece.At.Room, one.Piece.Down));
        Mixer.Here.Play("Furniture breaks", at + Vector3.up * 0.4f, 0.9f);
        LordActs.Now.Dust(at, one.Piece.At.Room, 0.6f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
