# caught: the scare, his nose and the drag

## 1. A smaller snout: its wing hung as a flat plate before his eye

## Assets/Editor/Models/DemonSkull.cs

OLD
```
        head.Limb(V(0f, M(0.212f, 0.258f), M(0.11f, 0.134f)), V(0f, M(0.142f, 0.196f), M(0.14f, 0.182f)), M(0.0095f, 0.017f), M(0.015f, 0.022f), 0.016f);
```
NEW
```
        head.Limb(V(0f, M(0.212f, 0.258f), M(0.11f, 0.128f)), V(0f, M(0.142f, 0.188f), M(0.14f, 0.166f)), M(0.0095f, 0.012f), M(0.015f, 0.016f), 0.016f);
```

OLD
```
            head.Ball(V(side * M(0.01f, 0.026f), M(0.14f, 0.188f), M(0.135f, 0.17f)), V(M(0.008f, 0.018f), M(0.008f, 0.015f), M(0.008f, 0.018f)), 0.01f);
            head.CarveBall(V(side * M(0.008f, 0.0155f), M(0.13f, 0.184f), M(0.15f, 0.198f)), V(M(0.008f, 0.0105f), M(0.005f, 0.014f), 0.022f), 0.004f);
```
NEW
```
            head.Ball(V(side * M(0.01f, 0.015f), M(0.14f, 0.178f), M(0.135f, 0.155f)), V(M(0.008f, 0.012f), M(0.008f, 0.011f), M(0.008f, 0.014f)), 0.014f);
            head.CarveBall(V(side * M(0.008f, 0.012f), M(0.13f, 0.174f), M(0.15f, 0.178f)), V(M(0.008f, 0.0075f), M(0.005f, 0.0095f), 0.018f), 0.004f);
```

## Assets/Editor/Models/DemonHead.cs

OLD
```
new Vector2((p.x - side * s.M(0.008f, 0.0155f)) / s.M(0.006f, 0.0125f), (p.y - s.M(0.13f, 0.184f)) / s.M(0.004f, 0.016f))
```
NEW
```
new Vector2((p.x - side * s.M(0.008f, 0.012f)) / s.M(0.006f, 0.0085f), (p.y - s.M(0.13f, 0.174f)) / s.M(0.004f, 0.0105f))
```

## 2. The drag: feet first behind him, with his back, his hand and the floor in view

## Assets/Scripts/Player.cs

OLD
```
    // In degrees: x to the right, y up.
    public void Look(
```
NEW
```
    // How far the mouse wants to turn now, for whoever moves the head himself.
    public static Vector2 Turning => Keys.Turn(Sensitivity, Time.deltaTime);

    // In degrees: x to the right, y up.
    public void Look(
```

## Assets/Scripts/Night/DemonGait.cs

OLD
```
    public float Breath => breath;
```
NEW
```
    public float Breath => breath;
    // The ankle of whoever he drags.
    public Vector3 Held;
```

OLD
```
    float clock, low, untilTwitch,
```
NEW
```
    // From 0 to 1: how far he has turned round to whoever he drags.
    float round;
    float clock, low, untilTwitch,
```

OLD
```
        Quaternion fallen =
```
NEW
```
        // Upright and half round, otherwise his own back hides his face.
        round = Mathf.MoveTowards(round, mood == HunterMood.Drags && Vector3.Dot(lookAt - place, heading * Vector3.forward) < 0f ? 1f : 0f, delta * 2.5f);
        upright = Quaternion.Slerp(upright, Quaternion.Euler(-6f, 62f, 0f), Mathf.SmoothStep(0f, 1f, round));
        Quaternion fallen =
```

OLD
```
        float aside = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -80f, 80f), up =
```
NEW
```
        // Over his shoulder at whoever he drags a neck like his goes on turning, always past the same side.
        float around = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, most = mood == HunterMood.Drags ? 168f : 80f;
        if (mood == HunterMood.Drags && around < -90f) around += 360f;
        float aside = Mathf.Clamp(around, -most, most), up =
```

OLD
```
            at = place + heading * new Vector3(0.24f, 0.62f, -0.5f);
            turn = heading * Quaternion.Euler(38f, 0f, 0f);
```
NEW
```
            at = Held;
            turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(place - Held, Vector3.up)) * Quaternion.Euler(38f, 0f, 0f);
```

## Assets/Scripts/Night/DemonLook.cs

OLD
```
"Demon growls", "Host step" };
```
NEW
```
"Demon growls", "Host step", "Body dragged", "Heartbeat" };
```

OLD
```
    const float Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;
```
NEW
```
    const float Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;
    // The lamp: close to his face in the scare, then faint and wide over the floor. In seconds: how slowly your eyes open again.
    const float ScareRange = 2.2f, DragRange = 7f, DragLight = 2f, EyesOpen = 0.8f;
```

OLD
```
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl;
```
NEW
```
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl, lit;
```

OLD
```
    // The hand that drags whoever he has.
    public Transform Hand => Walker.Arms[1].End;
```
NEW
```
    // Whoever plays here is the one he drags. Set by the hunter, every frame.
    [NonSerialized] public bool HasMe;
    // Where he has the ankle of whoever he drags.
    public void Hold(Vector3 ankle) => gait.Held = ankle;
```

OLD
```
        if (scare != null)
        {
            Frighten(delta);
```
NEW
```
        // One frame later than done: by then everybody lies where he belongs.
        if (scare != null && scare.IsOver) Finish();
        if (scare != null)
        {
            Frighten(delta);
```

OLD
```
gapes = mood == HunterMood.Hunts ? 0.5f
```
NEW
```
gapes = mood == HunterMood.Drags && Vector3.Dot(lookAt - transform.position, transform.forward) < 0f ? 0.7f : mood == HunterMood.Hunts ? 0.5f
```

OLD
```
        Sheen.intensity = Mathf.Lerp(3f, 5f, danger);
    }
```
NEW
```
        Sheen.intensity = Mathf.Lerp(3f, 5f, danger);
        Lamp.enabled = HasMe && mood == HunterMood.Drags;
        if (!Lamp.enabled) return;
        lit = Mathf.MoveTowards(lit, 1f, Time.deltaTime / EyesOpen);
        (Lamp.range, Lamp.intensity) = (DragRange, DragLight * lit);
        Lamp.transform.position = Vector3.Lerp(Crew.Now.View.transform.position, gait.Held, 0.55f) + Vector3.up * 1.1f;
    }

    // Also when he is gone in the middle of it, the picture and the player have to come back.
    void OnDisable()
    {
        if (scare == null || view == null) return;
        if (!scare.IsOver) done();
        GiveBack();
    }
```

OLD
```
        foreach (Transform eye in Eyes) eye.rotation = Quaternion.LookRotation(view.transform.position - eye.position);
        (Lamp.enabled, Lamp.intensity, Lamp.transform.position) = (true, scare.Light, scare.LampAt);
```
NEW
```
        for (int i = 0; i < Eyes.Length; i++)
        {
            Eyes[i].rotation = Quaternion.LookRotation(view.transform.position - Eyes[i].position) * scare.Dart(i);
            Eyes[i].localScale = Vector3.one * scare.Bulge;
        }
        (Lamp.enabled, Lamp.range, Lamp.intensity, Lamp.transform.position) = (true, ScareRange, scare.Light, scare.LampAt);
```

OLD
```
        if (scare.IsOver) Finish();
    }
```
NEW
```
        // Whoever hears it may put you elsewhere while it is still black.
        if (scare.IsOver) done();
    }
```

OLD
```
        // Whoever hears it may put you elsewhere while it is still black.
        done();
        view.transform.localRotation = viewBefore;
```
NEW
```
        GiveBack();
        Change(wanted, false);
        gait.Forget();
    }

    void GiveBack()
    {
        view.transform.localRotation = viewBefore;
        foreach (Transform eye in Eyes) eye.localScale = Vector3.one;
```

OLD
```
        (scare, open) = (null, 0f);
        Change(wanted, false);
        gait.Forget();
```
NEW
```
        (scare, open, lit) = (null, 0f, 0f);
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
    const float NeckAside = 35f, NeckUp = 20f, LowEye = 0.25f, DragsBehind = 0.9f, DragEye = 0.35f, DragUp = -25f, BackHigh = 0.15f;
```
NEW
```
    const float NeckAside = 35f, NeckUp = 20f, LowEye = 0.25f, BackHigh = 0.15f;
    // In seconds since he took somebody: when he looks round at him, and how long.
    const float LooksBack = 3.4f, LooksFor = 1.6f, Beats = 0.8f;
    // Dragged: how far up you look, how much every step pulls, and how much room a wall leaves the head.
    const float DragUp = 13f, Tugs = 0.05f, WallRoom = 0.25f, WallHigh = 2f, HeadBounces = 0.015f;
```

OLD
```
    float lying;
```
NEW
```
    // Since he took somebody, and how many metres he dragged him.
    float taken, gone, untilBeat;
    Vector2 neck;
    Vector3 headBefore;
    float lying;
```

OLD
```
        ShowTaking();
        HearTaking();
    }
```
NEW
```
        taken = State.Mood == HunterMood.Drags ? taken + Time.deltaTime : 0f;
        ShowTaking();
        HearTaking();
    }

    // For the others: as long as the scare he stands before him.
    bool IsStill => State.Mood == HunterMood.Drags && !HoldsMe && taken < DemonScare.Length;
    bool IsLookingBack => State.Mood == HunterMood.Drags && taken >= LooksBack && taken < LooksBack + LooksFor;
```

OLD
```
            (isTaken, isScaring, Mine.HasControl) = (true, true, false);
```
NEW
```
            (isTaken, isScaring, Mine.HasControl, neck) = (true, true, false, Vector2.zero);
```

OLD
```
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
        if (!isSeen)
        {
            isDrawn = false;
            return;
```
NEW
```
        if (Look.gameObject.activeSelf != isSeen) Look.gameObject.SetActive(isSeen);
        if (!isSeen)
        {
            (isDrawn, gone) = (false, 0f);
            return;
```

OLD
```
        Look.Move(room * glide, LooksAt(room), State.Mood);
        if (State.Mood == HunterMood.Drags && !Night.Now.IsTied(State.Prey)) Drag(State.Prey, room * Quaternion.Euler(0f, drawn.Turn, 0f) * Vector3.forward);
    }

    // On his back with the head at the hand of the demon, on every computer; whoever it is moves his own body and looks at where he came from.
    void Drag(int body, Vector3 ahead)
    {
        Vector3 head = House.Now.World(drawn) - ahead * DragsBehind;
        if (body == Crew.Now.Me)
        {
            Mine.Seated = DragEye;
            Mine.Place(head + Vector3.up * 0.05f, Quaternion.LookRotation(-ahead).eulerAngles.y, DragUp);
        }
        Lay(body, head, -ahead);
    }
```
NEW
```
        Look.HasMe = HoldsMe;
        if (State.Mood == HunterMood.Drags && !IsStill && !Night.Now.IsTied(State.Prey)) Drag(State.Prey, House.Now.World(drawn));
        else gone = 0f;
        Look.Move(room * glide, LooksAt(room), IsStill ? HunterMood.Hunts : State.Mood);
    }

    // By one ankle, on his back. Whoever it is moves his own body, and the others see it where he says it is.
    void Drag(int body, Vector3 demon)
    {
        Player who = Crew.Now.Bodies[body];
        bool isNew = gone == 0f;
        if (body == Crew.Now.Me) Pull(demon, isNew);
        Vector3 head = who.transform.position, held = DragPose.Held(demon, head);
        float moved = isNew ? 0.001f : (head - headBefore).magnitude;
        // The room itself can be put elsewhere: that is no way he went.
        if (moved < Jump) gone += moved;
        headBefore = head;
        Look.Hold(held);
        if (!who.gameObject.activeSelf) return;
        DragPose.Lie(walkers[body], who.EyeHeight, head, demon, held, gone);
        Mixer.Here.Keep("Body dragged", walkers[body].Body, 1f);
        if (taken >= LooksBack && taken - Time.deltaTime < LooksBack) Mixer.Here.Play("Demon growls", Look.Walker.Head.position, 0.9f);
    }

    // The floor holds the head back: it only comes along when the leg is straight, and so it goes around corners behind him.
    void Pull(Vector3 demon, bool isNew)
    {
        Vector3 away = Vector3.ProjectOnPlane(Mine.transform.position - demon, Vector3.up), way = away.normalized;
        if (way == Vector3.zero) way = -Look.transform.forward;
        float reach = DragPose.Reach(walkers[Crew.Now.Me], Mine.EyeHeight) * (1f - Tugs * Mathf.Abs(Mathf.Sin(taken * 3f)));
        float far = Mathf.Min(isNew ? reach : away.magnitude, Free(demon, way, reach));
        neck += Player.Turning;
        neck = new Vector2(Mathf.Clamp(neck.x, -NeckAside, NeckAside), Mathf.Clamp(neck.y, -NeckUp, NeckUp));
        Mine.Seated = DragPose.EyeHigh + (Settings.CalmCamera.IsOn ? 0f : HeadBounces * Mathf.Sin(gone * 9f));
        Mine.Place(demon + way * far, Quaternion.LookRotation(-way).eulerAngles.y + neck.x, DragUp + neck.y);
        untilBeat -= Time.deltaTime;
        if (untilBeat > 0f) return;
        Mixer.Here.Play("Heartbeat", Mine.Eye.position, 0.8f);
        untilBeat = Beats;
    }

    // How far the head can lie behind him before a wall. Over what is low he goes, as before.
    static float Free(Vector3 demon, Vector3 way, float most)
    {
        foreach (RaycastHit hit in Physics.RaycastAll(demon + Vector3.up * DragPose.EyeHigh, way, most + WallRoom, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (hit.collider is not CharacterController && hit.collider.bounds.size.y > WallHigh) most = Mathf.Min(most, hit.distance - WallRoom);
        return Mathf.Max(most, WallRoom);
    }
```

OLD
```
        // Whom he drags he does not look at, but at where he goes.
        if (State.Prey >= 0 && State.Mood != HunterMood.Drags && Crew
```
NEW
```
        // Whom he drags he looks at once; otherwise at where he goes.
        if (State.Prey >= 0 && (State.Mood != HunterMood.Drags || IsStill || IsLookingBack) && Crew
```
