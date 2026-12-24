# turn: how he becomes the demon, as a film when time is up

## 1. His prefab gets the bones, the drops and the dark place

Assets/Editor/Models/Demon.cs
OLD
```
        Loose(model, "Blood drop", null, DemonGore.Drop());
```
NEW
```
        Loose(model, "Blood drop", null, DemonGore.Drop());
        // Only for DemonTurn.
        for (int i = 0; i < DemonBones.Ribs; i++) model.Part($"Rib {i}", chest, DemonBones.Foot(i), DemonBones.Rib(i));
        model.Part("Gash", chest, Vector3.zero, DemonBones.Gash());
        model.Part("Splinter", null, Vector3.zero, DemonBones.Splinter());
        model.Part("Flying drop", null, Vector3.zero, DemonBones.Blob());
        model.Part("Flying chip", null, Vector3.zero, DemonBones.Chip());
        model.Part("Dark place", null, Vector3.zero, DemonBones.Place());
```
OLD
```
        foreach (Transform hidden in new[] { look.Splash.Filter.transform, look.Drops.Drop.transform }) hidden.gameObject.SetActive(false);
```
NEW
```
        var rim = new GameObject("Rim").AddComponent<Light>();
        rim.transform.SetParent(root.transform, false);
        (rim.type, rim.color, rim.shadows) = (LightType.Point, new Color(0.55f, 0.7f, 1f), LightShadows.None);
        rim.GetUniversalAdditionalLightData().renderingLayers = Layer;
        look.Turn = new DemonTurn.Things { Gash = Named("Gash"), Splinter = Named("Splinter"), Place = Named("Dark place"), Blob = Named("Flying drop").gameObject, Chip = Named("Flying chip").gameObject, Rim = rim };
        look.Turn.Ribs = new Transform[DemonBones.Ribs];
        for (int i = 0; i < DemonBones.Ribs; i++) look.Turn.Ribs[i] = Named($"Rib {i}");
        look.Turn.Place.GetComponent<MeshRenderer>().renderingLayerMask &= ~Layer;
        look.Turn.Show(false);
        foreach (Transform hidden in new[] { look.Splash.Filter.transform, look.Drops.Drop.transform, look.Turn.Blob.transform, look.Turn.Chip.transform }) hidden.gameObject.SetActive(false);
```

## 2. DemonLook knows it

Assets/Scripts/Night/DemonLook.cs
OLD
```
    public DemonDrops Drops;

```
NEW
```
    public DemonDrops Drops;
    public DemonTurn.Things Turn;

```
OLD
```
    void Start() => Mixer.Here.Prepare(Sounds);
```
NEW
```
    void Start() => Mixer.Here.Prepare(Sounds);

    // After the film of NightTurn: the next frame he is at once as the night says.
    public void Forget()
    {
        danger = -1f;
        gait.Forget();
    }
```

## 3. The host starts it, and as long as it lasts the night stands still

Assets/Scripts/Night/Night.cs
OLD
```
    public int Rings;
}
```
NEW
```
    public int Rings;
    // Seconds that the film of his change still lasts; above 0 everything stands still.
    public float Turning;
    // Somebody saw all of it in this game: from now on the short one.
    public bool HasTurned;
    // Time is up, and he still has to change: he has somebody just then.
    public bool IsDue;
}
```
OLD
```
    public bool IsOpened(int room) =>
```
NEW
```
    public bool IsTurning => State.Turning > 0f;
    // How he looks, for Become. Until time is up never more than half a demon, so that the film changes him; what he can do follows Danger.
    public float Looks => State.Phase == NightPhase.Demon && !State.IsDue ? 1f : Mathf.Min(HalfDemon, Danger);
    public bool IsOpened(int room) =>
```
OLD
```
        if (NightSave.IsGoingOn) NightSave.Kept.GiveTo(rules);
        else rules.Begin(Free);
```
NEW
```
        if (NightSave.IsGoingOn) NightSave.Kept.GiveTo(rules);
        else rules.Begin(Free);
        State.HasTurned = NightSave.IsGoingOn && NightSave.Kept.HasTurned;
```
OLD
```
        else if (State.Phase == NightPhase.Out)
```
NEW
```
        // Only the host says when the film is over.
        else if (IsTurning) State.Turning = Mathf.Max(0.01f, State.Turning - Time.deltaTime);
        else if (State.Phase == NightPhase.Out)
```
OLD
```
        if (GreatDoor.IsEnd) return;
        IReadOnlyList<int> playing = Crew.Now.Playing;
```
NEW
```
        // Before everything else: whatever happens, it runs out.
        if (IsTurning)
        {
            State.Turning -= Time.deltaTime;
            if (!IsTurning) EndTurning();
            return;
        }
        if (GreatDoor.IsEnd) return;
        IReadOnlyList<int> playing = Crew.Now.Playing;
```
OLD
```
        bool isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
```
NEW
```
        bool isNew = rules.Advance(Time.deltaTime, all, inside, isDoorOpen);
        Turn(isNew);
```
OLD
```
    protected override void Judge(NightAsk ask, int body)
```
NEW
```
    // Time is up. Whom he has just then he first brings to bed; and with the front door blown out everybody runs, so it does not come.
    void Turn(bool isNew)
    {
        if (isNew) State.IsDue = State.Phase == NightPhase.Demon && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;
        if (!State.IsDue || Hunter.Now.State.Mood == HunterMood.Drags) return;
        State.IsDue = false;
        State.Turning = DemonTurn.Lasts(State.HasTurned);
        Changed();
    }

    // Only where it is decided.
    public void EndTurning()
    {
        (State.Turning, State.HasTurned) = (0f, true);
        Changed();
    }

    protected override void Judge(NightAsk ask, int body)
```
OLD
```
    public const float Length = 300f;
```
NEW
```
    public const float Length = 300f;
    const float HalfDemon = 0.6f;
```

Assets/Scripts/Night/NightSave.cs
OLD
```
        public int Number, Money, Opened;
```
NEW
```
        public int Number, Money, Opened;
        public bool HasTurned;
```
OLD
```
Opened = state.Opened, Names
```
NEW
```
Opened = state.Opened, HasTurned = state.HasTurned, Names
```

Assets/Scripts/Night/NightClock.cs
OLD
```
        over = left > 0f ? 0f : over + Time.deltaTime;
```
NEW
```
        over = left > 0f ? 0f : Night.Now.IsTurning ? over : over + Time.deltaTime;
```

Assets/Scripts/Night/GreatDoor.cs
OLD
```
        if (State.IsOpen || State.Left >= 0f || at.Room != NightRing.Hall
```
NEW
```
        if (Night.Now.IsTurning || State.IsOpen || State.Left >= 0f || at.Room != NightRing.Hall
```

## 4. He and whom he hunts stand still, and nobody else moves him

Assets/Scripts/Night/Hunter.cs
OLD
```
    HunterRules rules;
    HunterCastle castle;
```
NEW
```
    NightTurn turn;
    HunterRules rules;
    HunterCastle castle;
```
OLD
```
        Look.gameObject.SetActive(false);
        for (int i = 0; i < Crew.Most; i++) (walkers[i]
```
NEW
```
        Look.gameObject.SetActive(false);
        turn = gameObject.AddComponent<NightTurn>();
        turn.Look = Look;
        for (int i = 0; i < Crew.Most; i++) (walkers[i]
```
OLD
```
    void Decide()
    {
        LookAtPeople();
```
NEW
```
    void Decide()
    {
        if (Night.Now.IsTurning) return;
        LookAtPeople();
```
OLD
```
        if (isScaring || Phase is NightPhase.Locked
```
NEW
```
        if (isScaring || turn.IsOn || Phase is NightPhase.Locked
```
OLD
```
            Look.Become(Night.Now.Danger);
            Look.Scare(
```
NEW
```
            Look.Become(Night.Now.Looks);
            Look.Scare(
```
OLD
```
        Look.Become(Night.Now.Danger);
        (Look.HasMe
```
NEW
```
        Look.Become(Night.Now.Looks);
        (Look.HasMe
```

## 5. He drips from half a demon on, because before time is up he is never more

Assets/Scripts/Night/DemonLook.cs
OLD
```
        if (danger >= DemonPart.Stages[2] && Settings.Gore.IsOn
```
NEW
```
        if (danger >= DemonPart.Stages[1] && Settings.Gore.IsOn
```

## 6. The trials wait for the film, wherever they are, and their clock stands still with it

Assets/Scripts/Night/NightHands.cs
OLD
```
        await Task.Yield();
        if (Time.realtimeSinceStartup > end) throw
```
NEW
```
        await Task.Yield();
        if (Night.Now != null && Night.Now.IsTurning)
        {
            float begun = Time.realtimeSinceStartup;
            while (Night.Now != null && Night.Now.IsTurning) await Task.Yield();
            // The control comes back at the end of a frame.
            await Task.Yield();
            stood += Time.realtimeSinceStartup - begun;
        }
        if (Clock > end) throw
```
OLD
```
    static bool IsTaken => Hunter
```
NEW
```
    // Seconds, without those of the film of his change.
    public static float Clock => Time.realtimeSinceStartup - stood;
    static float stood;
    static bool IsTaken => Hunter
```
OLD
```
(shots, tell, Time.realtimeSinceStartup + seconds);
```
NEW
```
(shots, tell, Clock + seconds);
```
OLD
```
        for (float t = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < t;) await Frame();
```
NEW
```
        for (float t = Clock + seconds; Clock < t;) await Frame();
```
OLD
```
        for (float t = Time.realtimeSinceStartup + seconds; !isSo();)
```
NEW
```
        for (float t = Clock + seconds; !isSo();)
```
OLD
```
            if (Time.realtimeSinceStartup > t) throw new Trouble($"waited {seconds:0} s for {what}");
```
NEW
```
            if (Clock > t) throw new Trouble($"waited {seconds:0} s for {what}");
```
OLD
```
        for (float t = Time.realtimeSinceStartup + Keeps; !Mine.HasControl;)
```
NEW
```
        for (float t = Clock + Keeps; !Mine.HasControl;)
```
OLD
```
            if (IsTaken || Time.realtimeSinceStartup > t) throw new Trouble("he can do nothing: the game keeps the control");
```
NEW
```
            if (IsTaken || Clock > t) throw new Trouble("he can do nothing: the game keeps the control");
```
OLD
```
        float until = Time.realtimeSinceStartup + 0.4f;
```
NEW
```
        float until = Clock + 0.4f;
```
OLD
```
            return Time.realtimeSinceStartup < until;
```
NEW
```
            return Clock < until;
```
OLD
```
        float least = float.PositiveInfinity, since = Time.realtimeSinceStartup;
```
NEW
```
        float least = float.PositiveInfinity, since = Clock;
```
OLD
```
            if (off.magnitude < least - Closer) (least, since) = (off.magnitude, Time.realtimeSinceStartup);
```
NEW
```
            if (off.magnitude < least - Closer) (least, since) = (off.magnitude, Clock);
```
OLD
```
            if (isThere || Time.realtimeSinceStartup - since > StuckAfter) return false;
```
NEW
```
            if (isThere || Clock - since > StuckAfter) return false;
```
OLD
```
            for (float t = Time.realtimeSinceStartup + 1.5f; !House.Now.IsDoorOpen(room, port) && Time.realtimeSinceStartup < t;) await Frame();
```
NEW
```
            for (float t = Clock + 1.5f; !House.Now.IsDoorOpen(room, port) && Clock < t;) await Frame();
```
OLD
```
        for (float t = Time.realtimeSinceStartup + LooksFor; Time.realtimeSinceStartup < t;)
```
NEW
```
        for (float t = Clock + LooksFor; Clock < t;)
```
OLD
```
        float begun = Time.realtimeSinceStartup, worst = 0f;
```
NEW
```
        float begun = Clock, worst = 0f;
```
OLD
```
        while (Time.realtimeSinceStartup - begun < 2f)
```
NEW
```
        while (Clock - begun < 2f)
```
OLD
```
        float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - begun);
```
NEW
```
        float fps = (Time.frameCount - frames) / (Clock - begun);
```

Assets/Scripts/Night/NightTour.cs
OLD
```
        for (float t = Time.realtimeSinceStartup + 10f; !isSo() && Time.realtimeSinceStartup < t;) await hands.Frame();
```
NEW
```
        for (float t = NightHands.Clock + 10f; !isSo() && NightHands.Clock < t;) await hands.Frame();
```
OLD
```
        float end = Time.realtimeSinceStartup + seconds, look = 0f;
```
NEW
```
        float end = NightHands.Clock + seconds, look = 0f;
```
OLD
```
            if (Time.realtimeSinceStartup > end) throw new NightHands.Trouble(isDone ? $"the {OtherRole} is done, and here is nothing of {what}" : $"waited {seconds:0} s for {what}");
```
NEW
```
            if (NightHands.Clock > end) throw new NightHands.Trouble(isDone ? $"the {OtherRole} is done, and here is nothing of {what}" : $"waited {seconds:0} s for {what}");
```
OLD
```
            if (!isDone && Time.realtimeSinceStartup > look)
```
NEW
```
            if (!isDone && NightHands.Clock > look)
```
OLD
```
                look = Time.realtimeSinceStartup + 0.25f;
```
NEW
```
                look = NightHands.Clock + 0.25f;
```
OLD
```
                if (isDone) end = Mathf.Min(end, Time.realtimeSinceStartup + Late);
```
NEW
```
                if (isDone) end = Mathf.Min(end, NightHands.Clock + Late);
```
OLD
```
        float begun = Time.realtimeSinceStartup;
```
NEW
```
        float begun = NightHands.Clock;
```
OLD
```
        float took = Time.realtimeSinceStartup - begun;
```
NEW
```
        float took = NightHands.Clock - begun;
```
OLD
```
        for (float t = Time.realtimeSinceStartup + Answers; !File.Exists(theirs); await hands.Frame())
```
NEW
```
        for (float t = NightHands.Clock + Answers; !File.Exists(theirs); await hands.Frame())
```
OLD
```
            if (Time.realtimeSinceStartup > t) throw new TimeoutException($"the {OtherRole} does not answer any more");
```
NEW
```
            if (NightHands.Clock > t) throw new TimeoutException($"the {OtherRole} does not answer any more");
```

Assets/Scripts/Night/NightFour.cs
OLD
```
            for (float t = Time.realtimeSinceStartup + Answers; !File.Exists(FileOf(who)); await hands.Frame())
```
NEW
```
            for (float t = NightHands.Clock + Answers; !File.Exists(FileOf(who)); await hands.Frame())
```
OLD
```
                if (Time.realtimeSinceStartup > t) throw new TimeoutException($"number {who} does not answer any more");
```
NEW
```
                if (NightHands.Clock > t) throw new TimeoutException($"number {who} does not answer any more");
```
OLD
```
        float begun = Time.realtimeSinceStartup;
```
NEW
```
        float begun = NightHands.Clock;
```
OLD
```
        for (float since = 0f; since < 4f; since = Time.realtimeSinceStartup - begun)
```
NEW
```
        for (float since = 0f; since < 4f; since = NightHands.Clock - begun)
```
OLD
```
        float tied = Time.realtimeSinceStartup;
```
NEW
```
        float tied = NightHands.Clock;
```
OLD
```
        float late = Time.realtimeSinceStartup - tied;
```
NEW
```
        float late = NightHands.Clock - tied;
```
