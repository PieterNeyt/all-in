import fs from 'fs';
const S='Assets/Scripts/',ED='Assets/Editor/';
function ed(f,...pairs){let x=fs.readFileSync(f,'utf8');for(const [a,b] of pairs){const n=x.split(a).length-1;if(n!==1){console.log('BAD',n,f,a.slice(0,80));continue}x=x.replace(a,()=>b)}fs.writeFileSync(f,x)}

ed(S+'BentGame.cs',
[`    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered.`,`    // 0 nothing yet, 1 somebody else pulled, 2 you pulled back and it answered, 3 it has nowhere left to go.`],
[`MostTurn = 55f;`,`MostTurn = 55f, WatchFor = 3f, WatchAngle = 50f, NearCorner = 2.2f, Bows = 32f;`],
[`    public Transform Head;
`,`    public Transform Head;
    // Where the two halves meet on the inside: one goes back from here, the other to the right.
    public Transform Corner;
    // What stays behind.
    public GameObject Left;
`],
[`    float still, answer = -1f, walked, untilStep, extra;`,`    float still, answer = -1f, walked, untilStep, extra, watched;`],
[`    public override bool IsDone => State.Pulls == 2;`,`    public override bool IsDone => State.Pulls == 3;`],
[`PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : "";`,`PromptOf(int handle) => State.Pulls == 0 ? "Listen with him" : IsDone ? Prompts.No("He is not listening any more") : "";`],
[`        if (answer < 0f) return;
        answer -= delta;`,`        if (State.Pulls == 2)
        {
            bool isTrapped = Watches(0, 0) && Watches(1, 1) || Watches(0, 1) && Watches(1, 0);
            watched = isTrapped ? watched + delta : 0f;
            if (watched < WatchFor) return;
            State.Pulls = 3;
            Changed();
            return;
        }
        if (answer < 0f) return;
        answer -= delta;`],
[`    protected override string Hint(Player me) => `,`    // Alone the friend takes the half that you do not look into.
    bool Watches(int body, int half)
    {
        if (IsComputer(body)) return true;
        Player who = BodyOf(body);
        Vector3 at = Corner.InverseTransformPoint(who.transform.position), way = Corner.InverseTransformDirection(who.Eye.forward);
        at.y = way.y = 0f;
        return at.magnitude < NearCorner && Vector3.Angle(way, half == 0 ? Vector3.back : Vector3.right) < WatchAngle;
    }

    protected override string Hint(Player me) => State.Pulls == 2 ? "It is always in the half where nobody looks. Stand on the corner together and look both ways, one each." : `],
[`        if (IsHere(Me)) Follow(delta);`,`        if (IsHere(Me) && !IsDone) Follow(delta);`],
[`        if (!IsUnseen(Head.position)) return;`,`        if (!IsCatchingUp && !IsUnseen(Head.position)) return;
        Left.SetActive(IsDone);
        if (IsDone)
        {
            Head.localRotation = headRest * Quaternion.Euler(Bows, 0f, 0f);
            return;
        }`],
[`    Vector3 Corner()
`,`    Vector3 Unwatched()
`],
[`way = Corner() - me;`,`way = Unwatched() - me;`],
[`        way.y = 0f;
        Stage.Me.Nudge(`,`        way.y = 0f;
        if (IsDone)
        {
            // It runs both ways, and then it is out of its shoes.
            foreach (Transform end in Ends) Sound("Far steps", end.position, 0.8f, 1.2f);
            Sound("Breath", Corner.position + Vector3.up * 1.5f, 0.7f, 0.8f);
            return;
        }
        Stage.Me.Nudge(`],
[`Sound("Step carpet", Corner(),`,`Sound("Step carpet", Unwatched(),`],
[`        if (State.Pulls < 2) State.Pulls++;`,`        if (State.Pulls < 3) State.Pulls++;`]);

ed(S+'ArchedGame.cs',
[`    public bool IsDry;
}`,`    public bool IsDry;
    // On the door that is on its chain.
    public int Knocks;
}`],
[`{ Lift, Drop, Unblock }`,`{ Lift, Drop, Unblock, Knock }`],
[`    public const int Bars = 0, Hole = 1;`,`    public const int Bars = 0, Hole = 1, CrackDoor = 2;
    const int LastKnock = 4;`],
[`    public Collider Wet;
`,`    public Collider Wet;
    // The door on its chain, and the wall across from it.
    public Transform Hinge, Across;
`],
[`    float open, shown, waits;`,`    int knocks, answers;
    float untilAnswer, ajar = 1f;
    Quaternion hingeRest;
    float open, shown, waits;`],
[`    public override string PromptOf(int handle)
    {
`,`    void Awake() => hingeRest = Hinge.localRotation;

    public override string PromptOf(int handle)
    {
        if (handle == CrackDoor) return State.Knocks < LastKnock ? "Knock" : Prompts.No("Occupied");
`],
[`        if (!IsDone) Ask(new`,`        if (handle == CrackDoor) Ask(new ArchedAsk { What = ArchedWish.Knock });
        else if (!IsDone) Ask(new`],
[`        if (IsDone) return;
        if (ask.What == ArchedWish.Lift &&`,`        if (ask.What == ArchedWish.Knock && State.Knocks < LastKnock)
        {
            State.Knocks++;
            Changed();
        }
        if (IsDone || ask.What == ArchedWish.Knock) return;
        if (ask.What == ArchedWish.Lift &&`],
[`    protected override void Show(float delta)
    {
        float before = open;`,`    // Always one knock more than you gave. The last time nobody answers, and then somebody does, from the other wall.
    void Answer(float delta)
    {
        bool isLast = State.Knocks >= LastKnock;
        if (State.Knocks != knocks)
        {
            knocks = State.Knocks;
            for (int i = 0; i < knocks; i++) Mixer.Here.Play("Wood knock", Hinge.position + Vector3.up * 1.2f, 0.7f).PlayDelayed(i * 0.3f);
            (answers, untilAnswer) = (isLast ? 1 : knocks + 1, isLast ? 4.5f : 1.1f + 0.3f * knocks);
        }
        ajar = Mathf.MoveTowards(ajar, isLast && answers == 0 ? 0f : 1f, delta * 3f);
        Hinge.localRotation = Quaternion.Slerp(Quaternion.identity, hingeRest, ajar);
        if (answers == 0 || (untilAnswer -= delta) > 0f) return;
        (answers, untilAnswer) = (answers - 1, 0.42f);
        Sound("Wood knock", isLast ? Across.position : Hinge.position + Vector3.up * 0.4f, isLast ? 1f : 0.6f, 0.75f);
        if (isLast) Sound("Door shuts", Hinge.position + Vector3.up, 0.8f, 1.3f);
    }

    protected override void Show(float delta)
    {
        Answer(delta);
        float before = open;`]);

fs.writeFileSync(S+'ShrinkingShoes.cs',`using System;
using UnityEngine;

[Serializable]
public class ShoesState
{
    // One bit for every body that tried the place in the row.
    public int Tried;
    public bool HasShoes;
}

public struct ShoesAsk
{
    public bool IsTrying;
}

// The two free places at the end of the row of shoes. When both have tried theirs and nobody looks, there are shoes on them.
// Not a part of the puzzle: the walk goes on without it.
[DefaultExecutionOrder(-25)]
public class ShrinkingShoes : Post<ShoesState, ShoesAsk>, IHandled
{
    const float Seen = 65f;

    public Room Room;
    // For the thin one and for the big one.
    public GameObject[] Shoes;

    readonly Remark remark = new Remark();
    bool areThere;

    protected override string Line => "shoes " + Room.Name;

    static int PlaceOf(int body) => Stage.Bodies[body].Who == Speaker.Nerd ? 0 : 1;

    public string PromptOf(int handle)
    {
        bool isOwn = handle == PlaceOf(Me);
        return areThere ? Prompts.No(isOwn ? "Your size. Still warm" : "Not your size") : remark.Or(handle, "Try it with your foot");
    }

    public void Use(int handle)
    {
        if (areThere) return;
        bool isOwn = handle == PlaceOf(Me);
        remark.Say(handle, isOwn ? "It fits exactly" : "Not yours. It is for your friend");
        if (isOwn) Ask(new ShoesAsk { IsTrying = true });
    }

    public bool IsHeldAt(int handle) => false;

    public void LetGo(int handle) { }

    protected override void Judge(ShoesAsk ask, int body)
    {
        State.Tried |= IsAlone ? 3 : 1 << body;
        Changed();
    }

    static bool IsLooking(Player who, Vector3 place) => Vector3.Angle(who.Eye.forward, place - who.Eye.position) < Seen;

    protected override void Update()
    {
        base.Update();
        if (!Room.IsShown) return;
        Vector3 place = transform.position;
        if (Decides && State.Tried == 3 && !State.HasShoes && !IsLooking(Stage.Bodies[0], place) && !IsLooking(Stage.Bodies[1], place))
        {
            State.HasShoes = true;
            Changed();
        }
        if (State.HasShoes == areThere) return;
        areThere = State.HasShoes;
        foreach (GameObject pair in Shoes) pair.SetActive(areThere);
        Mixer.Here.Play("Shoe pat", place, 0.9f);
    }
}
`);

ed(S+'NookRoom.cs',
[`EyeGoes = 9f, Tightens = 6f;`,`EyeGoes = 9f, Tightens = 6f, Away = 75f, Closer = 0.5f;
    const int MostCloser = 3, FirstAgain = 6;`],
[`    public Transform Viewer;
`,`    public Transform Viewer;
    // Closer to the door every time you look away.
    public Transform Sleeper;
    // On the bare wall, another one every time.
    public GameObject[] Notes;
`],
[`    Vector3 chairRest, pillowRest, peeperRest;`,`    Vector3 chairRest, pillowRest, peeperRest, sleeperRest;
    int closer;
    bool wasAway;`],
[`    void Awake() => (chairRest, pillowRest, peeperRest) = (Chair.localPosition, Pillow.localPosition, Peeper.localPosition);

    public void Show(Nook nook, Transform port, Door door)`,`    void Awake() => (chairRest, pillowRest, peeperRest, sleeperRest) = (Chair.localPosition, Pillow.localPosition, Peeper.localPosition, Sleeper.localPosition);

    // Met is how many of these doors were opened, this one included.
    public void Show(Nook nook, Transform port, Door door, int met)`],
[`        Peeper.gameObject.SetActive(false);
`,`        Peeper.gameObject.SetActive(false);
        (Sleeper.localPosition, closer, wasAway) = (sleeperRest, 0, false);
        // The first wall comes second, the others after everything else.
        int note = met < FirstAgain ? 0 : 1 + (met - FirstAgain) % (Notes.Length - 1);
        for (int i = 0; i < Notes.Length; i++) Notes[i].SetActive(i == note);
`],
[`            case Nook.Pillows:`,`            case Nook.Pyjamas:
                bool isAway = Vector3.Angle(Viewer.forward, Sleeper.position + Vector3.up - Viewer.position) > Away;
                if (isAway && !wasAway && closer < MostCloser)
                {
                    closer++;
                    Sleeper.localPosition = sleeperRest + Vector3.forward * (Closer * closer);
                    Mixer.Here.Play("Step carpet", Sleeper.position, 0.5f);
                }
                wasAway = isAway;
                break;
            case Nook.Pillows:`]);
ed(S+'Moving.cs',[`doors[State.Room][State.Port] : null);
        if (port != null)`,`doors[State.Room][State.Port] : null, State.NooksMet);
        if (port != null)`]);
ed(ED+'CastleSetup.cs',
[`        RoomProps.Build();
`,`        RoomProps.Build();
        BathProps.Build();
`],
[`        Fill(Put("Castle bare wall", wall));
`,`        Fill(Put("Castle bare wall", wall));
        nook.Notes = Array.ConvertAll(new[] { "Not here.", "Not here either.", "You tried this one.", "It was open a minute ago.", "Dinner is the other way." }, words =>
        {
            Transform note = Group("Note");
            note.SetParent(wall, false);
            note.SetLocalPositionAndRotation(V(0.12f, 1.55f, 0.04f), Quaternion.Euler(0f, 180f, 3f));
            Put(RoomProps.Paper, note).localScale = V(0.5f, 0.34f, 1f);
            var writing = new GameObject("Words").AddComponent<Written>();
            writing.transform.SetParent(note, false);
            writing.transform.localPosition = V(0f, 0f, -0.003f);
            (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (Drawing.Words, Written.Hand.Host, words, 0.0045f, 0.22f, Model.Clay());
            return note.gameObject;
        });
`],
[`        Put("Castle sleeper", pyjamas).SetLocalPositionAndRotation(`,`        nook.Sleeper = Put("Castle sleeper", pyjamas);
        nook.Sleeper.SetLocalPositionAndRotation(`]);

ed(ED+'Models/BathHouse.cs',
[`        for (int i = 0; i < 16; i++) s.Tube(Brass, 0.004f, 5, V(0.27f`,`        // Pulled off, years ago.
        for (int i = 0; i < 4; i++) s.Tube(Brass, 0.004f, 5, V(0.27f`],
[`        s.Lathe(China, V(0.27f, 1.17f, 0.23f), Vector3.up, 12, H(0f, 0f), H(0.022f, 0.012f), H(0.024f, 0.04f), H(0.012f, 0.09f), H(0f, 0.1f));
`,``]);

fs.writeFileSync(ED+'BathProps.cs',"using UnityEditor;\nusing UnityEngine;\n\n// What the bath house needs for its tap and its drain.\npublic static class BathProps\n{\n    public const string Stream = \"Bath stream\", Pin = \"Bath pin\", Hook = \"Bath hook\", Bracket = \"Bath bracket\", Lever = \"Bath flush lever\";\n\n    static readonly Paint Iron = Paint.Of(\"#2a272b\", 0.4f, 0.6f), Brass = Paint.Of(\"#9a7238\", 0.6f, 0.8f), Rag = Paint.Of(\"#7c1d22\", 0.2f), Pouring = Paint.Of(\"#8fb8a8\", 0.95f), China = Paint.Of(\"#cfd2c0\", 0.8f), Rust = Paint.Of(\"#6a3a22\", 0.25f, 0.3f);\n\n    [MenuItem(\"Hotel/Parts/Rooms, bath props\")]\n    public static void Build()\n    {\n        void Save(string name, string part, Sculpt s)\n        {\n            var model = new Model(name);\n            model.Part(part, null, Vector3.zero, s);\n            model.Save();\n        }\n        Vector3[] Points(int count, System.Func<float, Vector3> at)\n        {\n            var points = new Vector3[count];\n            for (int i = 0; i < count; i++) points[i] = at(i / (count - 1f));\n            return points;\n        }\n\n        // One metre down from the origin, to be scaled; not quite round and thinner below.\n        var stream = new Sculpt();\n        stream.Tube(Pouring, Points(9, t => new Vector3(Mathf.Sin(t * 7f) * 0.008f, -t, Mathf.Cos(t * 5f) * 0.006f)), t => Mathf.Lerp(0.06f, 0.04f, t) + 0.004f * Mathf.Sin(t * 23f), 12);\n        Save(Stream, \"Stream\", stream);\n\n        // The bar lies along z, a ring and a red rag at the near end.\n        var pin = new Sculpt();\n        pin.Tube(Brass, 0.014f, 10, new Vector3(0f, 0f, -0.02f), new Vector3(0.002f, 0f, 0.12f), new Vector3(0f, 0f, 0.26f));\n        pin.Tube(Brass, 0.007f, 7, Points(17, t => new Vector3(Mathf.Sin(t * 2f * Mathf.PI) * 0.045f, Mathf.Cos(t * 2f * Mathf.PI) * 0.045f, -0.03f)));\n        pin.Box(Rag, new Vector3(0.012f, -0.09f, -0.032f), new Vector3(0.018f, 0.055f, 0.003f), 0.002f, Quaternion.Euler(4f, 0f, 9f), 1);\n        pin.Box(Rag, new Vector3(-0.016f, -0.08f, -0.028f), new Vector3(0.014f, 0.045f, 0.003f), 0.002f, Quaternion.Euler(-6f, 0f, -13f), 1);\n        Save(Pin, \"Pin\", pin);\n\n        // On a wall, z out of it.\n        var hook = new Sculpt();\n        hook.Box(Rust, new Vector3(0f, 0f, 0.01f), new Vector3(0.05f, 0.08f, 0.012f), 0.008f, Quaternion.Euler(0f, 0f, 4f), 1);\n        hook.Tube(Iron, 0.009f, 8, new Vector3(0f, 0.02f, 0.02f), new Vector3(0f, 0f, 0.07f), new Vector3(0f, -0.02f, 0.1f), new Vector3(0f, 0.03f, 0.12f));\n        Save(Hook, \"Hook\", hook);\n\n        var bracket = new Sculpt();\n        bracket.Box(Rust, new Vector3(0f, 0f, 0.01f), new Vector3(0.06f, 0.11f, 0.014f), 0.008f, null, 1);\n        bracket.Box(Iron, new Vector3(0f, 0f, 0.21f), new Vector3(0.018f, 0.03f, 0.2f), 0.006f, null, 1);\n        bracket.Tube(Iron, 0.011f, 8, Points(17, t => new Vector3(0f, Mathf.Sin(t * 2f * Mathf.PI) * 0.034f, 0.44f + Mathf.Cos(t * 2f * Mathf.PI) * 0.034f)));\n        Save(Bracket, \"Bracket\", bracket);\n\n        // Turns around the origin, on top of the cistern.\n        var lever = new Sculpt();\n        lever.Tube(Brass, 0.011f, 8, Vector3.zero, new Vector3(0.01f, 0.12f, 0.02f), new Vector3(0f, 0.2f, 0.07f));\n        lever.Lathe(Brass, new Vector3(0f, -0.01f, 0f), Vector3.up, 12, new Vector2(0.035f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.028f));\n        lever.Lathe(China, new Vector3(0f, 0.19f, 0.065f), new Vector3(0f, 0.7f, 0.7f), 12, new Vector2(0f, 0f), new Vector2(0.026f, 0.012f), new Vector2(0.03f, 0.04f), new Vector2(0.016f, 0.066f), new Vector2(0f, 0.07f));\n        Save(Lever, \"Lever\", lever);\n    }\n}\n");

ed(ED+'RoomPuzzleSetup.cs',
[`        Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), game, BathGame.Rack);
`,`        Box(herbs, "Touch", V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.12f), game, BathGame.Rack);

        // The tap: the wheel on the left wall, a bracket beside it, and the pin high in the corner across the room.
        const float wallX = -7.5f, wheelHigh = 1.2f, wheelZ = 2.55f, holeZ = 2.02f;
        game.Wheel = Of(Thing(room, "BathHouse tap"), "Wheel");
        Box(own, "Touch the wheel", V(-6.9f, wheelHigh, wheelZ), V(0.1f, 0.74f, 0.74f), game, BathGame.Wheels);
        Put(BathProps.Bracket, own, V(wallX, wheelHigh, holeZ), Quaternion.Euler(0f, 90f, 0f));
        Box(own, "Touch the hole", V(-7.2f, wheelHigh, holeZ - 0.03f), V(0.56f, 0.34f, 0.26f), game, BathGame.Hole);
        game.PinHome = Place(own, "Pin goes here", V(wallX + 0.44f, wheelHigh, holeZ - 0.04f), Quaternion.identity);
        Quaternion corner = Quaternion.LookRotation(V(-1f, 0f, 1f));
        Vector3 hook = V(6.5f, 2.32f, -4.5f) + corner * V(0.35f, 0f, 0.03f);
        Put(BathProps.Hook, own, hook, corner);
        game.Pin = Put(BathProps.Pin, own, hook + corner * V(0f, -0.045f, 0.1f), corner * Quaternion.Euler(90f, 0f, 0f));
        Box(own, "Touch the pin", hook + corner * V(0f, -0.02f, 0.1f), V(0.26f, 0.28f, 0.26f), game, BathGame.Hook);
        game.Stream = Put(BathProps.Stream, own, V(3.95f, 0.64f, middle), Quaternion.identity);

        // The drain: the cistern in the last cubicle, higher than the big one can reach.
        Vector3 cistern = V(3.05f, 2.03f, 5.3f);
        game.FlushArm = Put(BathProps.Lever, own, cistern, Quaternion.Euler(0f, 180f, 0f));
        Box(own, "Touch the lever", cistern + V(0f, 0.22f, -0.04f), V(0.34f, 0.3f, 0.24f), game, BathGame.Lever);
        game.Shoes = Thing(room, "BathHouse shoes");
        Transform Stand(Vector3 at, float turn) => Place(own, "Shoes stand", at, Quaternion.Euler(0f, turn, 0f));
        game.ShoePlaces = new[] { Stand(game.Shoes.localPosition, game.Shoes.localEulerAngles.y), Stand(V(0.45f, 0f, 4.45f), 160f), Stand(V(2.2f, 0f, 4.7f), 90f), Stand(V(1.15f, -deep, 0.95f), 100f) };

        // Things that answer.
        Collider cubicle = Solid(room, "Door 2");
        game.KnockedDoor = cubicle.transform;
        Touch(cubicle.gameObject, game, BathGame.Cubicle);
        Touch(Solid(room, "Basket").gameObject, game, BathGame.Basket);
        string[] wiped = { "Behind you", "No, the other behind you", "Better wet" };
        float[] basins = { 1.3f, 2.75f, 4.2f };
        game.Mirrors = new GameObject[wiped.Length];
        for (int i = 0; i < wiped.Length; i++)
        {
            Vector3 mirror = V(basins[i], 1.62f, -5.5f);
            Box(own, "Touch the mirror", mirror + V(0f, 0.05f, 0.06f), V(0.5f, 0.6f, 0.03f), game, BathGame.MirrorFrom + i);
            game.Mirrors[i] = Write(own, "In the steam", mirror + V(0f, 0f, 0.05f), Quaternion.Euler(0f, 180f, 0f), Drawing.Words, Written.Hand.Faded, wiped[i], 0.006f, 0.42f).gameObject;
            game.Mirrors[i].SetActive(false);
        }
`],
[`V(1.4f, 0f, 4.8f) };
`,`V(1.4f, 0f, 4.8f) };
    // On the carpet: around each of these the chair that turns away is chosen. The last one is below the window.
    static readonly Vector3[] OddsNear = { V(1.35f, 0f, -3.6f), V(-1.6f, 0f, 1f), V(1.5f, 0f, 4.4f), V(0.3f, 0f, 6.4f) };
`],
[`        crowd.Rows = Rows(seats, free);
`,`        crowd.Rows = Rows(seats, free);

        const int each = 3;
        game.Odds = OddsNear.SelectMany(near => free.OrderBy(i => Apart(i, near)).Take(each)).ToArray();
        Collider good = Solid(room, "Clean chair");
        game.Good = Place(game.transform, "Good chair", good.transform.localPosition + Vector3.down * 0.47f, Quaternion.identity);
        Touch(good.gameObject, game, ChairGame.GoodChair);
        // On the front of the back rest.
        Transform thanks = Place(game.transform, "Thanks", game.Good.localPosition + V(0f, 0.78f, 0.17f), Quaternion.Euler(10f, 0f, 0f));
        Put(RoomProps.Paper, thanks, Vector3.zero, Quaternion.identity).localScale = V(0.44f, 0.36f, 1f);
        Write(thanks, "Words", V(0f, 0f, -0.003f), Quaternion.identity, Drawing.Words, Written.Hand.Host, "Thank you for sitting. Two seats are now yours. Next to Barnaby.", 0.0028f, 0.19f);
        game.Thanks = thanks.gameObject;
        game.Thanks.SetActive(false);
        Box(game.transform, "Touch the curtain", V(-1.5f, 2f, 6.95f), V(1.1f, 1.8f, 0.06f), game, ChairGame.Curtain);
        // On top of the low stack: only the tall one reaches it.
        ChairRoom.Seat high = seats.Where(s => (s.At - V(2.4f, s.At.y, -1.5f)).sqrMagnitude < 0.01f).OrderBy(s => s.Above.y).Last();
        Quaternion turned = Quaternion.Euler(0f, high.Turn, 0f);
        Put(RoomProps.Paper, game.transform, high.At + turned * (high.Above + V(0.03f, 0.83f, -0.17f)), turned * Quaternion.Euler(10f, 180f, 6f)).localScale = V(0.38f, 0.2f, 1f);
        Box(game.transform, "Touch the ticket", V(2.4f, 2.43f, -1.5f), V(0.52f, 0.2f, 0.52f), game, ChairGame.Ticket);
`],
[`"Do not disturb", 0.0028f, 0.1f);
        game.Tag.gameObject.SetActive(false);
`,`"Do not disturb", 0.0028f, 0.1f);
        game.Tag.gameObject.SetActive(false);
        game.Hinge = Of(Thing(room, "Corridor crack door"), "Hinge");
        game.Across = Place(game.transform, "Across from the door", V(-1.95f, 1.5f, 2.625f), Quaternion.identity);
        Box(game.transform, "Touch the crack door", V(1.97f, 1.1f, 2.625f), V(0.06f, 1.7f, 0.7f), game, ArchedGame.CrackDoor);
`],
[`        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));
`,`        Ground(game.transform, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f));

        // Low enough to step over, high enough to look at.
        var row = Place(shoes, "New shoes", V(last - pair * 1.5f, 0f, 0f), Quaternion.identity).gameObject.AddComponent<ShrinkingShoes>();
        (row.Room, row.Shoes) = (room, new GameObject[2]);
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = V(pair * (0.5f - i), 0f, 0f);
            Box(row.transform, "Touch", at + Vector3.up * 0.12f, V(0.32f, 0.24f, 0.42f), row, i);
            Transform own = Put("BathHouse shoes", row.transform, at, Quaternion.identity);
            own.localScale = Vector3.one * (i == 0 ? 1.3f : 1.12f);
            row.Shoes[i] = own.gameObject;
            row.Shoes[i].SetActive(false);
        }
`],
[`        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
`,`        Box(game.Head, "Touch", V(0f, 0.12f, 0f), V(0.4f, 0.45f, 0.4f), game, 0);
        game.Corner = Place(game.transform, "Corner", V(-2.25f, 0f, 2.25f), Quaternion.identity);
        // In front of the one who listened, noses to the wall.
        game.Left = Put("BathHouse shoes", game.transform, V(-4.95f, 0f, 4.95f), Quaternion.Euler(0f, 315f, 0f)).gameObject;
        game.Left.SetActive(false);
`]);

ed(S+'BathGame.cs',["    protected override void Judge(BathAsk ask, int body)\n","    public override bool IsHeldAt(int handle) => handle == Wheels && Me == Strong && !State.IsPinned;\n\n    public override void LetGo(int handle) => Ask(new BathAsk { What = BathWish.LetGo });\n\n    protected override void Judge(BathAsk ask, int body)\n"]);
