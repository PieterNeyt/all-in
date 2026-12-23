# scare: late for dinner without black. After seamless (needs its `Session.Take` and `PictureCover`).

Assets/Scripts/Evening.cs
OLD
```
        if (!isOnTime) Now.LampsOut = int.MaxValue;
        StartCoroutine(Leave(isOnTime ? 2.5f : 6f));
```
NEW
```
        StartCoroutine(isOnTime ? Leave(2.5f) : LateCatch.Here.Fetch());
        if (!isOnTime) StartCoroutine(Serve());
```
OLD
```
    IEnumerator Leave(float after)
```
NEW
```
    // While he looks for somebody who hides.
    IEnumerator Serve()
    {
        yield return new WaitUntil(() => LateCatch.Here.State.Phase == CatchPhase.Searches);
        Say("castle.served", 1.8f);
    }

    IEnumerator Leave(float after)
```

Assets/Resources/Parts/castle.json
OLD
```
    {"id":"castle.cold.1",
```
NEW
```
    {"id":"castle.served.1","speaker":"Host","scene":"castle","trigger":"","text":"Dinner is served. I know you are in here.","variants":[]},
    {"id":"castle.cold.1",
```

Assets/Scripts/Moving.cs
OLD
```
        if (!State.WereLate) return;
        Mixer.Here.Hold(3f);
        Transform eye = Stage.View.transform;
        Mixer.Here.Play("Far steps", eye.position - eye.forward * 6f, 1f);
    }
```
NEW
```
        if (!State.WereLate) return;
        Mixer.Here.Hold(3f);
        Transform eye = Stage.View.transform;
        Mixer.Here.Play("Far steps", eye.position - eye.forward * 6f, 1f);
    }

    // For the host, when the evening is over: this door flies open, locked or not.
    public void Burst(int port)
    {
        State.Behind = CastleRules.Behind(State.Room, port, State.Hour, out State.BehindPort);
        (State.Port, State.IsOpen, State.IsSlammed, State.Nook) = (port, true, false, global::Nook.None);
    }

    // The doors that are open now go as fast as they can.
    public void Hurry()
    {
        if (State.Port < 0) return;
        doors[State.Room][State.Port].Hurry();
        if (State.Behind != Ring.Stone) doors[State.Behind][State.BehindPort].Hurry();
    }
```

Assets/Editor/CastleSetup.cs
OLD
```
        AddVoices(moving, evening, host, vents, viewer);
```
NEW
```
        AddVoices(moving, evening, host, vents, viewer);
        CatchSetup.Add(moving, Root("Host actor").GetComponent<HostActor>(), host);
```

Assets/Scripts/Dinner.cs
OLD
```
        yield return UntilUnseen(State.HostAt, 0.1f);
        (Vector3 place, float turn) = InFront();
        (State.HostAt, State.HostTurn, State.IsHostHere) = (place, turn, true);
        yield return new WaitForSeconds(BlinkBlack);
        Say("dinner.ontime", 0.4f);
```
NEW
```
        (Vector3 place, float turn)? behind = null;
        for (float t = 0f; t < 6f && (behind = Behind()) == null; t += Time.deltaTime) yield return null;
        if (behind == null) yield return UntilUnseen(State.HostAt, 0f);
        (Vector3 place, float turn) = behind ?? InFront();
        (State.HostAt, State.HostTurn, State.IsHostHere) = (place, turn, true);
        // They turn round to his voice.
        Say("dinner.ontime", 0.4f);
```
OLD
```
    // At most six seconds: his face, the corridor, and you sit.
    IEnumerator Fetch()
    {
        State.Blinks++;
        State.IsHeld = true;
        State.IsHushed = true;
        yield return new WaitForSeconds(SurelyBlack);
        State.IsHushed = false;
        State.Tugs++;
        State.IsHostHere = true;
        State.HostAt = Bodies.Screen.DragFrom.position;
        Table.Change(s => s.Fetch = 1);
        Say("dinner.late", 0f);
        yield return new WaitForSeconds(FaceTime);
        State.IsHostHere = false;
        HallDoor.Lock(false);
        HallDoor.Open(Bodies.Screen.DragFrom.position);
        Table.Change(s => s.Fetch = 2);
        Say("dinner.drag", 0f);
        yield return new WaitForSeconds(HeldAtMost - SurelyBlack - FaceTime - SurelyBlack);
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Table.Change(s => (s.Fetch, s.Seats) = (0, new[] { DinnerRules.PlateOfBig, DinnerRules.PlateOfNerd }));
        (State.IsHeld, State.IsTied) = (false, false);
        TakeSeat();
        yield return new WaitForSeconds(1.6f);
        Say("dinner.entrance", 0f);
```
NEW
```
    // Behind everybody, where nobody looks.
    (Vector3, float)? Behind()
    {
        foreach (Player who in Players)
            foreach (float turn in new[] { 180f, 150f, -150f, 120f, -120f })
                if (Sight.Floor(who.transform.position + Quaternion.Euler(0f, turn, 0f) * who.transform.forward * 2f) is Vector3 place && Sight.IsFree(who.transform.position, place) && !Sight.IsSeen(Players, place))
                {
                    Vector3 to = who.transform.position - place;
                    return (place, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                }
        return null;
    }

    // He has them already: through the corridor on their backs, and up on their chairs. The one who drags is behind their heads.
    IEnumerator Fetch()
    {
        State.IsHeld = true;
        HallDoor.Lock(false);
        HallDoor.Open(Bodies.Screen.DragFrom.position);
        Table.Change(s => s.Fetch = 2);
        Say("dinner.drag", 0f);
        yield return new WaitForSeconds(DinnerScreen.Dragging);
        // They still look back to where they came from.
        TakeSeat();
        Table.Change(s => s.Fetch = 3);
        yield return new WaitForSeconds(DinnerScreen.Lifting);
        Table.Change(s => (s.Fetch, s.Seats) = (0, new[] { DinnerRules.PlateOfBig, DinnerRules.PlateOfNerd }));
        (State.IsHeld, State.IsTied) = (false, false);
        yield return new WaitForSeconds(0.8f);
        Say("dinner.late", 0f);
        yield return Quiet();
        Say("dinner.entrance", 0.6f);
```
OLD
```
HeldAtMost = 5.6f, FaceTime = 2.3f, 
```
NEW
```
HeldAtMost = 5.6f, 
```

Assets/Scripts/DinnerScreen.cs
OLD
```
Dragging = 3.4f, 
```
NEW
```

```
OLD
```
    // Of the last pictures: how long each can be seen.
```
NEW
```
    public const float Dragging = 2.6f, Lifting = 0.9f;
    // Of the last pictures: how long each can be seen.
```
OLD
```
    float since, shut, stairs;
```
NEW
```
    float since, shut, stairs;
    // Where the eyes were when they were lifted.
    readonly (Vector3 eye, float turn, float up)[] lifted = new (Vector3, float, float)[2];
```
OLD
```
    public bool HasHost => IsCarried;
```
NEW
```
    public bool HasHost => State.Fetch == 2 || State.Scene >= 0;
```
OLD
```
            if (fetch == 2 || scene == 3) Mixer.Here.Play("Body dragged", View.position);
```
NEW
```
            if (fetch == 2 || scene == 3) Mixer.Here.Play("Body dragged", View.position);
            for (int i = 0; i < 2 && fetch == 3; i++) lifted[i] = (NetStage.Now.Bodies[i].Eye.position, NetStage.Now.Bodies[i].transform.eulerAngles.y, NetStage.Now.Bodies[i].State.Up);
```
OLD
```
        bool isStairs = State.Scene == 3;
```
NEW
```
        if (State.Fetch == 3 && fetch == 3)
        {
            float t = Mathf.SmoothStep(0f, 1f, since / Lifting);
            (Vector3 eye, float turn, float up) = Story.Bodies.OnChair(body, body == 0 ? DinnerRules.PlateOfBig : DinnerRules.PlateOfNerd);
            return (Vector3.Lerp(lifted[body].eye, eye, t) + Vector3.up * 0.35f * Mathf.Sin(t * Mathf.PI), Mathf.LerpAngle(lifted[body].turn, turn, t), Mathf.Lerp(lifted[body].up, up, t));
        }
        bool isStairs = State.Scene == 3;
```
OLD
```
State.Fetch == 2 && fetch == 2 ? since / Dragging : 0f;
```
NEW
```
State.Fetch == 3 ? 1f : fetch == 2 ? since / Dragging : 0f;
```
OLD
```
isStairs ? 34f : State.Fetch == 1 ? 40f : 68f);
```
NEW
```
isStairs ? 34f : 68f);
```
OLD
```
        if (State.Fetch == 1 && host.gameObject.activeInHierarchy) Bend(host, 0.52f, 0f);
```
NEW
```
```

Assets/Scripts/DinnerBodies.cs
OLD
```
                Lay(i, head, turn, angle, !wasCarried);
```
NEW
```
                Lay(i, head, turn, angle, !wasCarried || State.Fetch == 3);
```
OLD
```
    void Sit(int body, Transform chair, bool isNew)
```
NEW
```
    public (Vector3 eye, float turn, float up) OnChair(int body, int seat)
    {
        Vector3 eye = Seating.EyeOf(Stage.Chain.Bodies[body].Gait.Walker, SeatKind.Dining);
        return (Chairs[seat].position + Chairs[seat].forward * eye.z + Vector3.up * eye.y, Chairs[seat].eulerAngles.y, -8f);
    }

    void Sit(int body, Transform chair, bool isNew)
```

Assets/Scripts/Scares/Scares.cs
OLD
```
        if (ScareShow.IsHost(call.What)) Story.State.Blinks++;
```
NEW
```
```
OLD
```
        isHostAway = true;
        yield return new WaitForSeconds(Teller.BlinkBlack + Teller.BlinkOpens);
```
NEW
```
        isHostAway = true;
        // He is there before anybody looks. Never looked at: gone again.
        for (float t = 0f; t < 10f && isHostAway && !IsInView(call.Place); t += Time.deltaTime) yield return null;
```
OLD
```
                    if (IsNear(spot.position, 7f, 22f) && IsInView(spot.position) &&
```
NEW
```
                    if (IsNear(spot.position, 7f, 22f) && !Sees(spot.position) && Array.Exists(Net.Bodies, b => IsHuman(b) && IsClear(b.Eye.position, spot.position + Vector3.up * 1.6f)) &&
```
OLD
```
!(InFront(what == Scare.Towel ? 1.7f : HostClose) is Vector3 close)
```
NEW
```
!(Behind(what == Scare.Towel ? 1.7f : HostClose) is Vector3 close)
```
OLD
```
    Vector3? InFront(float metres)
```
NEW
```
    // Where they do not look, but will when they hear something.
    Vector3? Behind(float metres)
```
OLD
```
            foreach (float turn in new[] { 0f, 20f, -20f, 40f, -40f })
            {
                Vector3? place
```
NEW
```
            foreach (float turn in new[] { 110f, -110f, 140f, -140f, 180f })
            {
                Vector3? place
```
OLD
```
Array.TrueForAll(Net.Bodies, b => !IsWithin(b, place.Value, 0f, 1.4f))) return place;
```
NEW
```
Array.TrueForAll(Net.Bodies, b => !IsWithin(b, place.Value, 0f, 1.4f)) && !Sees(place.Value)) return place;
```

Assets/Scripts/Scares/ScareShow.cs
OLD
```
        yield return new WaitForSeconds(Black);
        Host.Elsewhere = new HostActor.Standing { At = call.Place, Turn = call.Turn };
```
NEW
```
        Host.Elsewhere = new HostActor.Standing { At = call.Place, Turn = call.Turn };
```
OLD
```
        // Together with the first light.
        yield return new WaitForSeconds(Teller.BlinkBlack - Black);
        if (call.What == Scare.HostIsClose) Sound("Scare jumps", call.Place + Vector3.up * 1.8f);
        if (call.What == Scare.HostFarAway) Sound("Creak", call.Place, 0.7f);
```
NEW
```
        Sound(call.What == Scare.HostFarAway ? "Creak" : "Breath behind", call.Place + Vector3.up * 1.6f);
        if (call.What != Scare.HostIsClose) yield break;
        // The blow comes with the look, not with him.
        while (!Sight.Sees(Me.Eye, call.Place) || !Scares.IsAhead(Me, call.Place + Vector3.up * 1.6f, 40f)) yield return null;
        Sound("Scare jumps", call.Place + Vector3.up * 1.8f);
```
