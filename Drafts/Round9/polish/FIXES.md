# Polish between the hall and the end of dinner

## 1. Nothing is loaded or drawn for the first time when he comes

Assets/Scripts/Mixer.cs
OLD
```
    // One sound at a place. Of "Chain clink 1" to "4" you ask for "Chain clink", and never get the same one twice in a row.
```
NEW
```
    // Unpacks sounds before they are needed, in the background (MixerSetup.Unpack).
    public void Prepare(string[] names)
    {
        foreach (string name in names)
            foreach (AudioClip clip in groups[name]) clip.LoadAudioData();
    }

    // One sound at a place. Of "Chain clink 1" to "4" you ask for "Chain clink", and never get the same one twice in a row.
```

Assets/Editor/MixerSetup.cs
OLD
```
    static AudioClip[] Clips() => AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => !clip.name.StartsWith("Menu") && !clip.name.StartsWith("Opening")).ToArray();
```
NEW
```
    static AudioClip[] Clips()
    {
        string[] paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal).ToArray();
        foreach (string path in paths) Unpack(path);
        return paths.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(clip => !clip.name.StartsWith("Menu") && !clip.name.StartsWith("Opening")).ToArray();
    }

    // What Mixer.Prepare asks for may not hold up a frame.
    static void Unpack(string path)
    {
        string group = System.IO.Path.GetFileNameWithoutExtension(path).TrimEnd(' ', '1', '2', '3', '4');
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        if (importer.loadInBackground || !LateCatch.Sounds.Contains(group) && !DinnerNight.Sounds.Contains(group)) return;
        importer.loadInBackground = true;
        importer.SaveAndReimport();
    }
```

Assets/Scripts/Scares/LateCatch.cs
OLD
```
    public Vector3[] Way = new Vector3[0];
}
```
NEW
```
    public Vector3[] Way = new Vector3[0];
    // They hide in the last cubicle of the bath house. See TornDoor.
    public bool IsAtDoor;
}
```
OLD
```
    const float Reach = 0.95f, Level
```
NEW
```
    const float BurstsAfter = 0.3f, AtDoorFor = 2.2f, InDoorFor = 0.4f;
    const int Rehearsals = 8;
    const float Reach = 0.95f, Level
```
OLD
```
    // Loaded with the scene, because nothing may stutter when he starts.
    public AudioSource Scream, Hit;
```
NEW
```
    public AudioSource Scream, Hit;

    // Unpacked at the start, because nothing may stutter when he comes.
    public static readonly string[] Sounds = { "He comes", "He has you", "Polite cough", "Chain clink", "Host hammers", "Host hums", "Host step", "Creak", "Crate pushed", "Wood knock", "Body dragged", "Door flies open" };
```
OLD
```
    int count, step;
    bool isAsked, isGone;
```
NEW
```
    int count, step, rehearsed;
    bool isAsked, isGone;
```
OLD
```
    void Start()
    {
```
NEW
```
    void Start()
    {
        Mixer.Here.Prepare(Sounds);
```
OLD
```
        int exit = Exit();
        if (exit >= 0 && Castle.State.Port < 0) Castle.Burst(exit);
        yield return new WaitForSeconds(HoldsFor);
```
NEW
```
        int exit = Exit();
        // The room behind the door costs a moment, so not in the frame in which he grabs.
        yield return new WaitForSeconds(BurstsAfter);
        if (exit >= 0 && Castle.State.Port < 0) Castle.Burst(exit);
        yield return new WaitForSeconds(HoldsFor - BurstsAfter);
```
OLD
```
    void LateUpdate()
    {
        if (count != State.Count) return;
        switch (phase)
        {
            case CatchPhase.Stands:
```
NEW
```
    // Draws everything of him once under the floor, while the picture is still shut.
    void Rehearse()
    {
        if (rehearsed == Rehearsals) return;
        bool isLast = ++rehearsed == Rehearsals;
        Transform eye = Stage.View.transform;
        Vector3 under = eye.position + Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized * 8f + Vector3.down * 4.2f, before = under + new Vector3(0f, 1.6f, 1f);
        Actor.Elsewhere = isLast ? (HostActor.Standing?)null : new HostActor.Standing { At = under };
        Candle.gameObject.SetActive(!isLast);
        Lamp.enabled = !isLast;
        if (!Host.gameObject.activeSelf) return;
        var hands = new[] { before + Vector3.left * 0.2f, before + Vector3.right * 0.2f };
        switch (rehearsed % 4)
        {
            case 0: CatchPose.Stand(Body, under, Quaternion.identity, before); break;
            case 1: CatchPose.Run(Body, under, Quaternion.identity, 0f, before); break;
            case 2: CatchPose.Bend(Body, before, before + Vector3.forward, under.y, 9f, hands); break;
            case 3: CatchPose.Hang(Body, before, before + Vector3.forward, 6f, hands); break;
        }
        CatchPose.Look(Host.Face, 1f);
        Candle.position = before;
        Shine(before, 0.01f);
        if (!isLast) return;
        Host.Face.Mouth.Show(0f, 0f);
        Host.Face.Skin.Show(0f, 0f);
    }

    void LateUpdate()
    {
        if (count != State.Count) return;
        switch (phase)
        {
            case CatchPhase.None: Rehearse(); break;
            case CatchPhase.Stands:
```

The laugh and the slam at dinner.

Assets/Scripts/DinnerNight.cs
OLD
```
    static readonly string[] Answers = {
```
NEW
```
    // Unpacked at the start, because nothing may stutter when he laughs and slams the door.
    public static readonly string[] Sounds = { "Throne scrapes", "Host laughs", "Hall door slams", "Armours rattle", "Cutlery", "Pip shrieks", "Door lock", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Castle moves", "Blink" };
    static readonly string[] Answers = {
```
OLD
```
    int locks, refused = -1;
```
NEW
```
    int locks, refused = -1, drawnUntil;
```
OLD
```
        Dust.gameObject.SetActive(false);
        Table.Told += Tell;
```
NEW
```
        Table.Told += Tell;
```
OLD
```
    void Start()
    {
```
NEW
```
    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        // The dust is drawn under the floor for a few frames, so that the slam is not the first time.
        drawnUntil = Time.frameCount + 6;
```
OLD
```
        if (fallen >= 1f) Dust.gameObject.SetActive(false);
```
NEW
```
        if (fallen >= 1f && Time.frameCount > drawnUntil) Dust.gameObject.SetActive(false);
```

## 2. The door of the last cubicle

Assets/Scripts/Scares/LateCatch.cs
OLD
```
    void Tell(CatchPhase next, Vector3 at, IEnumerable<Vector3> along = null, bool isAbove = false)
```
NEW
```
    void Tell(CatchPhase next, Vector3 at, IEnumerable<Vector3> along = null, bool isAbove = false, bool isAtDoor = false)
```
OLD
```
IsAbove = isAbove, Way =
```
NEW
```
IsAbove = isAbove, IsAtDoor = isAtDoor, Way =
```
OLD
```
        int[] hidden = Enumerable.Range(0, net.At.Count).Where(i => net.Far[i] > 3f && net.Far[i] < 9f && !IsSeen(net.At[i])).ToArray();
```
NEW
```
        TornDoor door = Castle.Here.GetComponentInChildren<TornDoor>();
        if (door != null && door.HasInside(whom.transform.position))
        {
            yield return Tear(whom, door);
            yield break;
        }
        int[] hidden = Unseen();
```
OLD
```
    // Right behind you, until you turn round. Whoever walks away does not get far.
```
NEW
```
    int[] Unseen() => Enumerable.Range(0, net.At.Count).Where(i => net.Far[i] > 3f && net.Far[i] < 9f && !IsSeen(net.At[i])).ToArray();

    // The door shuts by itself, his shoes come up to it and stand still, and then he tears it open.
    IEnumerator Tear(Player whom, TornDoor door)
    {
        Tell(CatchPhase.Searches, door.Step, null, false, true);
        while (!door.IsShut)
        {
            if (!door.HasInside(whom.transform.position))
            {
                yield return Search(whom);
                yield break;
            }
            yield return null;
        }
        int[] hidden = Unseen();
        List<Vector3> path = hidden.Length > 0 ? door.Before(net.WayFrom(hidden[UnityEngine.Random.Range(0, hidden.Length)])) : new List<Vector3> { door.Step };
        Tell(CatchPhase.Searches, path[0], path, false, true);
        float lasts = new CatchWay(path).Length / Walks + 0.5f;
        for (float t = 0f; State.Phase == CatchPhase.Searches && t < lasts; t += Time.deltaTime) yield return null;
        // Otherwise the friend saw him from another hiding place.
        if (State.Phase == CatchPhase.Searches)
        {
            Tell(CatchPhase.Silent, door.Step, null, false, true);
            yield return new WaitForSeconds(AtDoorFor);
            Tell(CatchPhase.Waits, door.Step, null, false, true);
            for (float t = 0f; State.Phase == CatchPhase.Waits && t < WaitsFor; t += Time.deltaTime) yield return null;
            if (State.Phase == CatchPhase.Waits) Tell(CatchPhase.Holds, door.Step);
        }
        yield return UntilHeld();
    }

    // Right behind you, until you turn round. Whoever walks away does not get far.
```
OLD
```
        bool isWalking = phase == CatchPhase.Searches && State.Way.Length > 0, isPosed = phase >= CatchPhase.Runs || phase == CatchPhase.Stands;
        Actor.Elsewhere = null;
```
NEW
```
        bool isAtDoor = phase == CatchPhase.Silent && State.IsAtDoor, isWalking = isAtDoor || phase == CatchPhase.Searches && State.Way.Length > 0, isPosed = phase >= CatchPhase.Runs || phase == CatchPhase.Stands;
        Actor.Elsewhere = isAtDoor ? new HostActor.Standing { At = State.At, Turn = State.Turn } : (HostActor.Standing?)null;
        TornDoor door = Castle.Here.GetComponentInChildren<TornDoor>();
        if (door != null) door.Show(State.IsAtDoor && phase != CatchPhase.Waits);
```
OLD
```
        if (looked < LookedFor || isAsked) return;
```
NEW
```
        if (looked < LookedFor || isAsked || State.IsAtDoor && since < InDoorFor) return;
```

Assets/Editor/RoomPuzzleSetup.cs
OLD
```
        game.Shoes = Thing(room, "BathHouse shoes");
```
NEW
```
        // The only one that somebody can hide in.
        var torn = game.gameObject.AddComponent<TornDoor>();
        (torn.Leaf, torn.Solid) = (AllOf(Group(room, "Things"), "BathHouse cubicle door")[5], (BoxCollider)Solid(room, "Door 6"));
        game.Shoes = Thing(room, "BathHouse shoes");
```

## 3. The fifth place without a black picture

Assets/Scripts/DinnerRules.cs
OLD
```
    public int Strokes, Rings;
```
NEW
```
    public int Strokes, Rings;
    // Only goes up: for a second nothing burns in the hall.
    public int Outs;
    // One bit for each chair that was tipped: its sign is lit on the back from then on.
    public int Signs;
```

Assets/Scripts/Dinner.cs
OLD
```
ChatRest = 2.5f;
```
NEW
```
ChatRest = 2.5f, StaredAt = 9f;
```
OLD
```
    float alone;
    bool wantsOut;
```
NEW
```
    readonly bool[] wasRight = new bool[4];
    // The chair that somebody sat down on without being seen.
    int taken;
    float alone, sinceTaken = 100f;
    bool wantsOut;
```
OLD
```
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        State.IsHostHere = true;
        Table.Change(s => (s.IsFifthOut, s.HostSeat) = (true, DinnerState.HeadOfTable));
        // His chair goes back first.
        yield return null;
        yield return null;
        SeatHost();
        yield return new WaitForSeconds(3f);
```
NEW
```
        // The fifth place comes out at the far end: whoever looks there has the head of the table behind them.
        Table.Change(s => s.IsFifthOut = true);
        yield return SitUnseen();
        yield return new WaitForSeconds(3f);
```
OLD
```
    IEnumerator Reward()
    {
```
NEW
```
    // At the head of the table again. Whoever keeps staring at it sees the lights of the hall go out for a moment.
    IEnumerator SitUnseen()
    {
        Vector3 seat = Bodies.HostFloor().place;
        float hidden = 0f;
        for (float t = 0f; hidden < 0.4f && t < StaredAt; t += Time.deltaTime)
        {
            hidden = Sight.IsSeen(Players, seat) ? 0f : hidden + Time.deltaTime;
            yield return null;
        }
        if (hidden < 0.4f)
        {
            Table.Change(s => s.Outs++);
            yield return new WaitForSeconds(0.5f);
        }
        State.IsHostHere = true;
        Table.Change(s => s.HostSeat = DinnerState.HeadOfTable);
        // His chair goes back first.
        yield return null;
        yield return null;
        SeatHost();
    }

    IEnumerator Reward()
    {
```

Assets/Scripts/DinnerNight.cs
OLD
```
sinceBang = 100f, sinceWrong = 100f, light = 1f, shiver;
```
NEW
```
sinceBang = 100f, sinceWrong = 100f, sinceOut = 100f, light = 1f, shiver;
```
OLD
```
    // The fourth mistake: for a second nothing burns.
    bool IsOut => State.Mistakes == 4 && sinceWrong > DinnerLaugh.Answers && sinceWrong < DinnerLaugh.Answers + 1.2f;
```
NEW
```
    // The fourth mistake, or he sits down before your eyes: for a second nothing burns.
    bool IsOut => sinceOut < 1.2f || State.Mistakes == 4 && sinceWrong > DinnerLaugh.Answers && sinceWrong < DinnerLaugh.Answers + 1.2f;
```
OLD
```
        if (now.IsFifthOpen && !before.IsFifthOpen) Play("Bell",
```
NEW
```
        if (now.Outs > before.Outs)
        {
            sinceOut = 0f;
            Play("Blink", HostChair.position + Vector3.up);
        }
        if (now.IsFifthOpen && !before.IsFifthOpen) Play("Bell",
```
OLD
```
        (since, sinceWrong) = (since + delta, sinceWrong + delta);
```
NEW
```
        (since, sinceWrong, sinceOut) = (since + delta, sinceWrong + delta, sinceOut + delta);
```
OLD
```
        if (IsOut) TableLight.intensity = 0f;
        FifthLight.intensity = Mathf.MoveTowards(FifthLight.intensity, !State.IsFifthOut || State.HasKey ? 0f : State.IsFifthOpen ? FifthPower * 1.8f : FifthPower, FifthPower * 0.9f * delta);
```
NEW
```
        FifthLight.intensity = Mathf.MoveTowards(FifthLight.intensity, !State.IsFifthOut || State.HasKey ? 0f : State.IsFifthOpen ? FifthPower * 1.8f : FifthPower, FifthPower * 0.9f * delta);
        if (IsOut) (TableLight.intensity, FifthLight.intensity) = (0f, 0f);
```

Assets/Scripts/DinnerShow.cs
OLD
```
            // Only empty ones turn away from the table. They all do, when nobody can see it.
```
NEW
```
            // Only empty ones turn away from the table, all together and for everybody to see.
```

## 4a. Lit signs on both sides of the chandelier, half as large again

Assets/Editor/Models/DiningHall.cs
OLD
```
    static GameObject Sign(int number)
    {
```
NEW
```
    static readonly Paint Lit = Paint.Of("#f3dca2", 0.3f, 0f, 0.9f);

    // On the back of a chair that was tipped once. Read from -z.
    static GameObject LitSign(int number)
    {
        var model = new Model("Dining hall lit sign " + (number + 1));
        var s = new Sculpt();
        var f = new WallFace(Vector3.zero, Vector3.right, Vector3.back);
        s.Lathe(Fine.Lying.Times(0.6f), Vector3.zero, Vector3.back, 22, H(0.2f, 0f), H(0.2f, 0.014f), H(0.185f, 0.022f), H(0.175f, 0.016f), H(0f, 0.016f));
        Draw(s, Lit, Glyphs[number], new WallFace(f.At(0f, 0f, 0.018f), f.Right, f.Out), 0f, 0f, 0.13f, 0.0065f);
        model.Part("Sign", null, Vector3.zero, s);
        return model.Save();
    }

    static GameObject Sign(int number)
    {
```
OLD
```
        for (int i = 0; i < Chairs; i++) things.Add(Sign(i));
```
NEW
```
        for (int i = 0; i < Chairs; i++) things.Add(Sign(i));
        for (int i = 0; i < Chairs; i++) things.Add(LitSign(i));
```
OLD
```
            Vector2[] shape = { H(-0.3f, -0.36f), H(0.3f, -0.36f), H(0.33f, -0.05f), H(0.3f, 0f), H(-0.3f, 0f), H(-0.33f, -0.05f) };
```
NEW
```
            Vector2[] shape = { H(-0.45f, -0.54f), H(0.45f, -0.54f), H(0.49f, -0.08f), H(0.45f, 0f), H(-0.45f, 0f), H(-0.49f, -0.08f) };
```
OLD
```
            // Seen from outside, right is -x.
            var front = new WallFace(Vector3.forward * 0.023f, Vector3.left, Vector3.forward);
            Draw(plate, Bone, who, front, -0.15f, -0.18f, 0.11f, 0.007f);
            Draw(plate, Bone, Glyphs[sign], front, 0.15f, -0.18f, 0.11f, 0.007f);
            plate.Tube(Iron, 0.005f, 5, front.At(0f, -0.06f), front.At(0f, -0.3f));
            foreach (float side in Sides) plate.Tube(Iron, 0.011f, 6, V(side * 0.22f, -0.03f, 0f), V(side * 0.22f, 0.05f, -0.02f));
```
NEW
```
            // Whoever stands on the table sees the inner side. Seen from outside, right is -x.
            foreach (float side in Sides)
            {
                var face = new WallFace(Vector3.forward * (side * 0.023f), Vector3.left * side, Vector3.forward * side);
                Draw(plate, Lit, who, face, -0.225f, -0.27f, 0.165f, 0.0095f);
                Draw(plate, Lit, Glyphs[sign], face, 0.225f, -0.27f, 0.165f, 0.0095f);
                plate.Tube(Iron, 0.006f, 5, face.At(0f, -0.09f), face.At(0f, -0.45f));
                plate.Tube(Iron, 0.011f, 6, V(side * 0.33f, -0.03f, 0f), V(side * 0.33f, 0.05f, -0.02f));
            }
```
OLD
```
plate, Quaternion.Euler(12f, angle, 0f));
```
NEW
```
plate, Quaternion.Euler(5f, angle, 0f));
```

Assets/Editor/DinnerLay.cs
OLD
```
V(0f, -0.18f, 0f), V(0.64f, 0.36f, 0.1f)).gameObject, table, DinnerUse.Guest, i);
```
NEW
```
V(0f, -0.27f, 0f), V(0.96f, 0.54f, 0.1f)).gameObject, table, DinnerUse.Guest, i);
```
OLD
```
        Make("Dinner soot", s => s.Box(Paint.Of("#0d0b0b", 0.05f), V(0f, -0.18f, 0.036f), V(0.3f, 0.165f, 0.006f), 0.005f, null, 1));
```
NEW
```
        Make("Dinner soot", s =>
        {
            foreach (float side in new[] { -1f, 1f }) s.Box(Paint.Of("#0d0b0b", 0.05f), V(0f, -0.27f, side * 0.036f), V(0.45f, 0.25f, 0.006f), 0.005f, null, 1);
        });
```

## 4b. A chair that was tipped keeps its sign, lit, on its back

Assets/Editor/DinnerLay.cs
OLD
```
        table.Chairs = new Transform[chairs.Length];
```
NEW
```
        (table.Chairs, show.LitSigns) = (new Transform[chairs.Length], new GameObject[chairs.Length]);
```
OLD
```
            sign.SetParent(seat, true);
```
NEW
```
            sign.SetParent(seat, true);
            Transform lit = Put("Dining hall lit sign " + (i + 1), seat, V(0f, 1.25f, -0.455f), 0f);
            // The back of the chair leans.
            lit.localRotation = Quaternion.Euler(-7.3f, 0f, 0f);
            show.LitSigns[i] = lit.gameObject;
```

Assets/Scripts/DinnerShow.cs
OLD
```
    public GameObject[] HiddenVents;
```
NEW
```
    public GameObject[] HiddenVents;
    // On the back of every chair.
    public GameObject[] LitSigns;
```
OLD
```
        for (int i = 0; i < Candles.Length; i++) Candles[i].gameObject.SetActive(State.Mistakes <= i);
```
NEW
```
        for (int i = 0; i < Candles.Length; i++) Candles[i].gameObject.SetActive(State.Mistakes <= i);
        for (int i = 0; i < LitSigns.Length; i++) LitSigns[i].SetActive((State.Signs & 1 << i) != 0);
```

Assets/Scripts/DinnerRules.cs
OLD
```
        (State.Tipped, State.Tips) = (chair, State.Tips + 1);
```
NEW
```
        (State.Tipped, State.Tips, State.Signs) = (chair, State.Tips + 1, State.Signs | 1 << chair);
```
OLD
```
            (State.Tipped, State.Tips) = (RightChair[(State.Tips + card) % 4], State.Tips + 1);
```
NEW
```
            int chair = RightChair[(State.Tips + card) % 4];
            (State.Tipped, State.Tips, State.Signs) = (chair, State.Tips + 1, State.Signs | 1 << chair);
```

## 4c. Cards nearly twice as large, except in the hand

Assets/Scripts/DinnerShow.cs
OLD
```
CardLies = 0.03f,
```
NEW
```
CardLies = 0.054f, CardLarge = 1.8f,
```
OLD
```
                card.gameObject.SetActive(true);
                continue;
```
NEW
```
                card.localScale = Vector3.Lerp(card.localScale, Vector3.one, Soft(12f));
                card.gameObject.SetActive(true);
                continue;
```
OLD
```
            bool isLaid = where >= 0;
```
NEW
```
            bool isLaid = where >= 0;
            card.localScale = Vector3.Lerp(card.localScale, Vector3.one * CardLarge, Soft(12f));
```

## 4d. The friends look at the chair that somebody takes

Assets/Scripts/Dinner.cs
OLD
```
        // The bro cannot take his eyes off the head of the table.
        Look(Bro, State.IsHostHere ? State.HostAt + Vector3.up * 1.45f : Net.Me.Eye.position);
        Look(Tourist, Nearest(Tourist.transform.position).Eye.position);
        FollowOnChair();
    }
```
NEW
```
        SeeWhoSits();
        Vector3 sitter = Table.Chairs[taken].position + Vector3.up * 1.3f;
        bool isNew = sinceTaken < 4f;
        // The bro cannot take his eyes off the head of the table.
        Look(Bro, isNew ? sitter : State.IsHostHere ? State.HostAt + Vector3.up * 1.45f : Net.Me.Eye.position);
        Look(Tourist, isNew ? sitter : Nearest(Tourist.transform.position).Eye.position);
        FollowOnChair();
    }

    void SeeWhoSits()
    {
        sinceTaken += Time.deltaTime;
        for (int i = 0; i < wasRight.Length; i++)
        {
            int seat = DinnerRules.RightChair[i];
            bool isRight = Now.Cards[i] == seat;
            if (isRight && !wasRight[i]) (taken, sinceTaken) = (seat, 0f);
            wasRight[i] = isRight;
        }
    }
```

## 4e. The lid that snores goes deeper with every card that lies right

Assets/Scripts/DinnerShow.cs
OLD
```
    int near = -1;
    AudioSource snoring;
```
NEW
```
    int near = -1;
```
OLD
```
        float up = State.IsSnoring ? 0.5f - 0.5f * Mathf.Cos(breath * 1.5f) : 0f;
        Snorer.localRotation = Quaternion.Euler(-3.2f * up, 0f, 0f);
        bool isHeard = State.IsSnoring && (View.position - Snorer.position).magnitude < 3.2f;
        if (isHeard && snoring == null) snoring = Mixer.Here.Loop("Breath", Snorer, 0.7f);
        if (isHeard || snoring == null) return;
        snoring.Stop();
        snoring = null;
    }
```
NEW
```
        // Every guest that sits makes it sleep deeper.
        int deep = State.CountRight();
        float up = State.IsSnoring ? 0.5f - 0.5f * Mathf.Cos(breath * 1.5f) : 0f;
        Snorer.localRotation = Quaternion.Euler(-(3.2f + 1.3f * deep) * up, 0f, 0f);
        if (State.IsSnoring && (View.position - Snorer.position).magnitude < 3.2f + deep) Mixer.Here.Keep("Breath", Snorer, 0.7f + 0.1f * deep);
    }
```
