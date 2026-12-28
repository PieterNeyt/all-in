using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A little of a line, as points and never as a picture. Or a place where the floor was mopped.
[Serializable]
public class ChalkPiece
{
    public int Body, Room;
    // -1 for the room itself, or the port of a door times 4, and 2 for its right leaf and 1 for the outer half of a leaf that folds.
    public int On = -1;
    public bool Starts, IsWiped;
    public Vector3 Out;
    // In millimetres: x, y and z of every point.
    public List<int> At = new List<int>();
}

[Serializable]
public class ChalkState
{
    // Another number: everything before is gone. Count is how many pieces there are, First the number of the first one here.
    public int Book, Night, Count, First;
    public List<ChalkPiece> Pieces = new List<ChalkPiece>();
}

[Serializable]
public struct ChalkAsk
{
    // Whoever misses pieces asks for them from this number on; -1 for a piece that was drawn.
    public int From;
    public ChalkPiece Piece;
}

// Chalk to draw with on walls, doors and floors, seen by everybody while it is drawn. It stays for the night, and in the bedroom for good.
// The host keeps every piece in order and sends only the newest; every computer makes the same lines of them.
[DefaultExecutionOrder(28)]
public class ChalkLines : Post<ChalkState, ChalkAsk>, IKept
{
    // Metres in one piece of chalk.
    public const float Metres = 25f;
    const float Reach = 2.2f, Apart = 0.03f, Breaks = 0.35f, SendsEvery = 0.1f, AsksEvery = 0.4f, SoundEvery = 0.3f, Corner = 0.75f, Bends = 0.1f, Shortest = 0.25f;
    // So long the others get what somebody asked for: longer than Post waits, and shorter than Newest pieces take.
    const float AskedFor = 0.15f;
    const int Newest = 16, Chunk = 120;

    public static ChalkLines Now { get; private set; }

    public Material Chalk;

    readonly Dictionary<(int room, int on), ChalkMesh> meshes = new Dictionary<(int room, int on), ChalkMesh>();
    readonly HashSet<int> mopped = new HashSet<int>();
    // Old: so many pieces were drawn before this computer heard of the book.
    int book = -1, count, old, asked;
    float askedUntil, untilAsk, untilSound;
    // What is drawn here and was not sent yet.
    ChalkPiece mine;
    (int room, int on) on;
    Vector3 last, lastOut;
    float untilSend;
    bool isDrawing;

    protected override string Line => "chalk";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Wipe();
        if (Now == this) Now = null;
    }

    // From 100 to 0, for on the screen.
    public static int LeftOf(float used) => Mathf.CeilToInt(100f * Mathf.Clamp01(1f - used / Metres));
    // How long the piece in the hand still is.
    public static Vector3 SizeOf(BagThing thing) => thing.What == Good.Chalk ? new Vector3(1f, 1f, Mathf.Lerp(1f, Shortest, thing.Used / Metres)) : Vector3.one;

    // ---- The line

    protected override ChalkState ForGuest
    {
        get
        {
            int first = Time.unscaledTime < askedUntil ? asked : Mathf.Max(0, State.Pieces.Count - Newest);
            return new ChalkState { Book = State.Book, Night = State.Night, Count = State.Pieces.Count, First = first, Pieces = State.Pieces.GetRange(first, Mathf.Min(Chunk, State.Pieces.Count - first)) };
        }
    }

    protected override void Judge(ChalkAsk ask, int body)
    {
        if (ask.From >= 0)
        {
            (asked, askedUntil) = (Mathf.Min(ask.From, State.Pieces.Count), Time.unscaledTime + AskedFor);
            Changed();
            return;
        }
        if (!Tools.CanUse(body) || Bags.Now.Held(body) != Good.Chalk) return;
        ask.Piece.Body = body;
        Add(ask.Piece);
        if (Bags.Now.Holds(body).Used >= Metres) Bags.Now.Spend(body);
    }

    void Add(ChalkPiece piece)
    {
        State.Pieces.Add(piece);
        Make(piece, true);
        Changed();
    }

    protected override void Heard(ChalkState before)
    {
        if (book != State.Book)
        {
            Wipe();
            (book, count, old) = (State.Book, 0, State.Count);
        }
        for (int i = count - State.First; i >= 0 && i < State.Pieces.Count; i++, count++) Make(State.Pieces[i], count >= old);
    }

    // ---- Where it is decided

    void Decide()
    {
        if (State.Night != Night.Now.State.Number)
        {
            State.Night = Night.Now.State.Number;
            Turn(Kept());
        }
        foreach (MaidPatch patch in MaidFloor.Now.State.Wet)
        {
            if (!mopped.Add(patch.Id) || !meshes.TryGetValue((patch.At.Room, -1), out ChalkMesh floor) || floor.Strokes.Count == 0) continue;
            var piece = new ChalkPiece { Room = patch.At.Room, IsWiped = true };
            Write(piece, patch.At.At);
            Add(piece);
        }
    }

    // A new book with only this in it.
    void Turn(List<ChalkPiece> pieces)
    {
        Wipe();
        (State.Book, State.Pieces, askedUntil) = (State.Book + 1, pieces, 0f);
        foreach (ChalkPiece piece in pieces) Make(piece, false);
        Changed();
    }

    // Every line of the bedroom and its doors as one piece.
    List<ChalkPiece> Kept()
    {
        var kept = new List<ChalkPiece>();
        foreach (KeyValuePair<(int room, int on), ChalkMesh> one in meshes)
        {
            if (one.Key.room != Night.Now.Bedroom) continue;
            foreach (ChalkMesh.Stroke stroke in one.Value.Strokes)
            {
                ChalkPiece piece = null;
                for (int i = 0; i < stroke.At.Count; i++)
                {
                    if (piece == null || piece.Out != stroke.Out[i]) kept.Add(piece = new ChalkPiece { Body = stroke.Body, Room = one.Key.room, On = one.Key.on, Out = stroke.Out[i], Starts = i == 0 });
                    Write(piece, stroke.At[i]);
                }
            }
        }
        return kept;
    }

    public string KeptName => "chalk";
    public string Keep() => JsonUtility.ToJson(new ChalkState { Pieces = Kept() });
    public void GiveBack(string words) => Turn(JsonUtility.FromJson<ChalkState>(words).Pieces);

    // ---- On every computer

    static void Write(ChalkPiece piece, Vector3 at)
    {
        for (int i = 0; i < 3; i++) piece.At.Add(Mathf.RoundToInt(at[i] * 1000f));
    }

    static Vector3 Read(ChalkPiece piece, int i) => new Vector3(piece.At[i * 3], piece.At[i * 3 + 1], piece.At[i * 3 + 2]) / 1000f;

    void Make(ChalkPiece piece, bool isLive)
    {
        (int, int) key = (piece.Room, piece.On);
        if (!meshes.TryGetValue(key, out ChalkMesh mesh)) meshes.Add(key, mesh = new ChalkMesh { Look = Hang(piece.Room, piece.On) });
        if (piece.IsWiped)
        {
            mesh.Wipe(Read(piece, 0), MaidNumbers.Wide);
            return;
        }
        ChalkMesh.Stroke stroke = piece.Starts ? null : mesh.Last(piece.Body);
        if (stroke == null)
        {
            mesh.Begin(piece.Body);
            stroke = mesh.Last(piece.Body);
        }
        float far = 0f;
        for (int i = 0; i < piece.At.Count / 3; i++)
        {
            Vector3 at = Read(piece, i);
            if (stroke.At.Count > 0) far += (at - stroke.At[stroke.At.Count - 1]).magnitude;
            mesh.Add(stroke, at, piece.Out);
        }
        if (!isLive) return;
        // Everybody counts along, as with the goggles.
        BagThing chalk = Bags.Now.Holds(piece.Body);
        if (chalk != null && chalk.What == Good.Chalk) chalk.Used += Mathf.Max(far, 0.01f);
        if (untilSound > 0f || !House.Now.IsPlaced(piece.Room)) return;
        untilSound = SoundEvery;
        Mixer.Here.Play("Chalk writes", mesh.Look.transform.TransformPoint(Read(piece, 0)), 0.6f);
    }

    static House.RoomDoor DoorAt(int room, int port) => Array.Find(House.Now.Doors, d => d.Room == room && d.Port == port);

    static Transform Under(int room, int on)
    {
        if (on < 0) return House.Now.Rooms[room].transform;
        Door door = DoorAt(room, on / 4).Door;
        return (on % 2 == 1 ? door.Folds : door.Leaves)[on % 4 / 2];
    }

    MeshFilter Hang(int room, int on)
    {
        var made = new GameObject("Chalk lines");
        made.transform.SetParent(Under(room, on), false);
        var look = made.AddComponent<MeshFilter>();
        look.sharedMesh = new Mesh { name = "Chalk lines" };
        look.sharedMesh.MarkDynamic();
        var seen = made.AddComponent<MeshRenderer>();
        (seen.sharedMaterial, seen.shadowCastingMode, seen.forceRenderingOff) = (Chalk, UnityEngine.Rendering.ShadowCastingMode.Off, !House.Now.Rooms[room].IsShown);
        House.Mark(seen, room);
        return look;
    }

    void Wipe()
    {
        foreach (ChalkMesh mesh in meshes.Values)
        {
            if (mesh.Look == null) continue;
            Destroy(mesh.Look.sharedMesh);
            Destroy(mesh.Look.gameObject);
        }
        meshes.Clear();
    }

    protected override void Update()
    {
        base.Update();
        untilSound -= Time.deltaTime;
        if (Decides) Decide();
        else if (KnowsAll && count < State.Count && (untilAsk -= Time.deltaTime) <= 0f)
        {
            untilAsk = AsksEvery;
            Ask(new ChalkAsk { From = count });
        }
        Draw();
        foreach (ChalkMesh mesh in meshes.Values) if (mesh.IsDirty) mesh.Show();
    }

    // ---- With the chalk in the hand

    void Draw()
    {
        if (OneUse.IsPressed(Good.Chalk, "hold and draw")) isDrawing = true;
        isDrawing &= Bags.Now.Held(Me) == Good.Chalk && Tools.CanUse(Me) && Crew.Now.Mine.HasControl && Keys.Held(Do.Tool);
        untilSend -= Time.deltaTime;
        if (!isDrawing || !Finds(out (int room, int on) now, out Vector3 at, out Vector3 out_))
        {
            Send();
            last = Vector3.positiveInfinity;
            return;
        }
        float far = now == on ? (at - last).magnitude : float.PositiveInfinity;
        if (far < Apart) return;
        bool isNew = !(far < Breaks) || Vector3.Dot(out_, lastOut) < Corner;
        if (isNew || (out_ - lastOut).magnitude > Bends) Send();
        mine ??= new ChalkPiece { Room = now.room, On = now.on, Starts = isNew, Out = out_ };
        Write(mine, at);
        (on, last, lastOut) = (now, at, out_);
        if (untilSend <= 0f) Send();
    }

    void Send()
    {
        if (mine == null) return;
        Ask(new ChalkAsk { From = -1, Piece = mine });
        (mine, untilSend) = (null, SendsEvery);
    }

    // Where he looks: a door, or anything of the room that stands still.
    static bool Finds(out (int room, int on) what, out Vector3 at, out Vector3 out_)
    {
        (what, at, out_) = (default, default, default);
        Transform eye = Crew.Now.Mine.Eye;
        if (!Bags.Hits(eye.position, eye.forward, Reach, out RaycastHit hit)) return false;
        Transform solid = hit.collider.transform;
        var door = solid.GetComponentInParent<Door>();
        if (door != null)
        {
            int which = Array.FindIndex(House.Now.Doors, d => d.Door == door), leaf = Array.FindIndex(door.Leaves, l => solid.IsChildOf(l));
            if (which < 0 || leaf < 0) return false;
            Transform hinge = door.Leaves[leaf];
            bool isOuter = door.Folds.Length > 0 && Mathf.Abs(hinge.InverseTransformPoint(hit.point).x) > Mathf.Abs(hinge.InverseTransformPoint(door.Folds[leaf].position).x);
            what = (House.Now.Doors[which].Room, House.Now.Doors[which].Port * 4 + leaf * 2 + (isOuter ? 1 : 0));
        }
        else
        {
            if (solid.GetComponentInParent<IUsable>() != null || hit.collider.attachedRigidbody != null) return false;
            var room = solid.GetComponentInParent<Room>();
            what = (Array.IndexOf(House.Now.Rooms, room), -1);
            if (room == null || what.room < 0) return false;
        }
        Transform under = Under(what.room, what.on);
        (at, out_) = (under.InverseTransformPoint(hit.point), under.InverseTransformDirection(hit.normal));
        out_ = new Vector3(Mathf.Round(out_.x * 100f) / 100f, Mathf.Round(out_.y * 100f) / 100f, Mathf.Round(out_.z * 100f) / 100f);
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Now = null;
}
