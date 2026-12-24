# Seen by the others: changes to existing files

Goes after everything in parts.txt.

## 1. What somebody else holds hangs from his shoulder, not from his eyes

## Assets/Scripts/Walker.cs

OLD
```
    float ArmLength =>
```
NEW
```
    public float ArmLength =>
```

## Assets/Scripts/Night/Grips.cs

OLD
```
    const float Close = 0.06f, Below
```
NEW
```
    // Where the hand of somebody else is, from his shoulder and for an arm of this length: low enough to see his face. Usual is Place in most grips.
    static readonly Vector3 FromShoulder = V(-0.03f, -0.2f, 0.3f), Usual = V(0.2f, -0.2f, 0.4f);
    const float UsualArm = 0.53f, UsualRadius = 0.22f;

    static bool Points(Good what) => what is Good.Torch or Good.Horn or Good.Broom or Good.Crowbar;

    // As the others see it. What points goes along with the eyes; the rest stays level, or the jar would run out.
    public static void Carry(Walker walker, Transform thing, Good what, float radius, float up, Quaternion heading, Quaternion swing)
    {
        Grip grip = grips[what];
        Vector3 from = (FromShoulder + grip.Place - Usual) * (walker.ArmLength / UsualArm) + Vector3.forward * (radius - UsualRadius);
        Quaternion reach = heading * Quaternion.Euler(-Mathf.Clamp(up, -15f, 45f), 0f, 0f), turn = heading * Quaternion.Euler(-(Points(what) ? Mathf.Clamp(up, -70f, 70f) : Mathf.Clamp(up, -15f, 15f)), 0f, 0f) * swing;
        Vector3 at = walker.Has(1, walker.Arms[1].Upper.position + reach * from, turn * grip.Hand, !grip.IsOpen);
        thing.SetPositionAndRotation(at - turn * grip.Thing * grip.At, turn * grip.Thing);
    }

    const float Close = 0.06f, Below
```

OLD
```
        if (Vector3.Dot(on - other, heading * Vector3.right) < 0f) (on, other) = (other, on);
```
NEW
```
        if (Vector3.Dot(on - other, heading * Vector3.right) < 0f) (on, other) = (other, on);
        // Whoever crouches takes it lower.
        (on.y, other.y) = (Mathf.Min(on.y, walker.Arms[1].Upper.position.y + AboveShoulder), Mathf.Min(other.y, walker.Arms[0].Upper.position.y + AboveShoulder));
```

OLD
```
Below = 0.14f, Free = 0.08f;
```
NEW
```
Below = 0.14f, Free = 0.08f, AboveShoulder = 0.1f;
```

## Assets/Scripts/Night/Embrace.cs

OLD
```
        if (isMine) Press(who, heading, size, low, far, speed, delta);
```
NEW
```
        if (isMine) Press(who, heading, size, low, far, speed, delta);
        // Others do not look out of his eyes: lower and against the belly, so that they see his face and his hands get there.
        else (eye, pressed) = (eye - Lowers, Mathf.Lerp(Nearer, NearerLow, who.Crouched));
```

OLD
```
        Grips.Before(walker, thing.transform, what, thing.Bounds, feet, eye, who.Physique.Radius, heading, swing * rocks, Mathf.Min(pressed, Gives));
```
NEW
```
        Grips.Before(walker, thing.transform, what, thing.Bounds, feet, eye, who.Physique.Radius, heading, swing * rocks, isMine ? Mathf.Min(pressed, Gives) : pressed);
```

OLD
```
Steps = 0.8f;
```
NEW
```
Steps = 0.8f, Lowers = 0.15f, Nearer = 0.16f, NearerLow = 0.3f;
```

## Assets/Scripts/Gait.cs: down the stairs the shoes went through the steps

OLD
```
        spot += new Vector3(-hit.normal.x, 0f, -hit.normal.z).normalized * (Mathf.Clamp(along, 0.32f, 0.78f) - along) * Going;
```
NEW
```
        Vector3 up = new Vector3(-hit.normal.x, 0f, -hit.normal.z).normalized;
        // Going down it is the heel that has a step behind it.
        bool isDown = Vector3.Dot(up, transform.forward) < 0f;
        spot += up * (Mathf.Clamp(along, isDown ? 0.12f : 0.32f, isDown ? 0.4f : 0.78f) - along) * Going;
```

OLD
```
up * Ease(up > 0f ? t / 0.6f : (t - 0.05f) / 0.8f) +
```
NEW
```
up * Ease(up > 0f ? t / 0.6f : (t - 0.3f) / 0.7f) +
```

## 2. The goggles are on his head, and in a hiding place nothing is in his hands

## Assets/Scripts/Night/Bags.cs

OLD
```
gait.Load, isLaden ? 1f : 0f, delta * 2f);
```
NEW
```
gait.Load, isLaden || body != Me && who.Works ? 1f : 0f, delta * 2f);
```

OLD
```
    // The hand of a body on this computer,
```
NEW
```
    // What is seen in his hands: goggles that he looks through are on his head, and whoever hides puts it away.
    Good InFist(int body) => Hunter.Now.IsHidden(body) || Held(body) == Good.Goggles && Tools.Now.IsWearing(body) ? Good.None : Held(body);

    // The hand of a body on this computer,
```

OLD
```
        Good held = Held(body);
        gait.CaseHigh
```
NEW
```
        Good held = InFist(body);
        gait.CaseHigh
```

OLD
```
        untilStrain[body] = isLaden ?
```
NEW
```
        // Before what he holds takes one of the two hands away again.
        if (body != Me && who.Works) Seen.Work(gait.Walker, who.Eye.position, Quaternion.Euler(-who.State.Up, who.transform.eulerAngles.y, 0f), Time.time);
        untilStrain[body] = isLaden ?
```

OLD
```
        bool isHeld = rules.Held(now.Body)?.Id == now.Id && IsSeen(now.Body);
```
NEW
```
        bool isWorn = now.What == Good.Goggles && Tools.Now.IsWearing(now.Body), isHeld = IsSeen(now.Body) && (isWorn ? now.Body != Me : rules.Held(now.Body)?.Id == now.Id && !Hunter.Now.IsHidden(now.Body));
```

OLD
```
        Hold(now, thing, delta);
    }
```
NEW
```
        thing.transform.localScale = Vector3.one;
        if (isWorn) Seen.Wear(bodies[now.Body].Gait.Walker, bodies[now.Body].Gait.Face, thing.transform);
        else Hold(now, thing, delta);
    }
```

OLD
```
            thing.Forget();
            Mark(was, now.At.Room);
```
NEW
```
            thing.Forget();
            thing.transform.localScale = Vector3.one;
            Mark(was, now.At.Room);
```

OLD
```
        Quaternion view = Quaternion.Euler(-who.State.Up, who.transform.eulerAngles.y, 0f);
        Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position, view, now.What == Good.Broom ? Tools.Now.SwingOf(now.Body) : Quaternion.identity);
```
NEW
```
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), swing = now.What == Good.Broom ? Tools.Now.SwingOf(now.Body) : Quaternion.identity;
        if (now.Body == Me) Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position, heading * Quaternion.Euler(-who.State.Up, 0f, 0f), swing);
        else Grips.Carry(gait.Walker, thing.transform, now.What, who.Physique.Radius, who.State.Up, heading, swing);
```

## 3. The hands of whoever keeps the key down: untying, a lock. In the empty room behind InAir, so the line sends no byte more

## Assets/Scripts/Physique.cs

OLD
```
    public bool InAir;
```
NEW
```
    // Works: keeps the key down at something.
    public bool InAir, Works;
```

OLD
```
        InAir = t < 0.5f ? a.InAir : b.InAir,
```
NEW
```
        InAir = t < 0.5f ? a.InAir : b.InAir,
        Works = b.Works,
```

## Assets/Scripts/Player.cs

OLD
```
    public bool InAir => sinceGround > Forgiven;
```
NEW
```
    public bool InAir => sinceGround > Forgiven;
    public bool Works => isWorking || held != null && held.IsHeld;
```

OLD
```
InAir = InAir, Speed = speed, Wish = wish };
```
NEW
```
InAir = InAir, Works = Works, Speed = speed, Wish = wish };
```

OLD
```
    bool isRunning, isCrouching;
```
NEW
```
    // Only of a body that is moved on another computer.
    bool isWorking;
    bool isRunning, isCrouching;
```

OLD
```
        sinceGround = state.InAir ? Forgiven + 1f : 0f;
```
NEW
```
        sinceGround = state.InAir ? Forgiven + 1f : 0f;
        isWorking = state.Works;
```

## 4. Whoever is taken or hides while crouching lay or stood there folded up

OLD
```
    public float Crouched => Mathf.InverseLerp(
```
NEW
```
    public float Crouched => Seated > 0f ? 0f : Mathf.InverseLerp(
```

## 5. In bed, dragged and in a hiding place

## Assets/Scripts/Night/TiedPoses.cs

OLD
```
    const float Behind = 0.12f, Slope = 3f;
```
NEW
```
    const float Behind = 0.12f, Slope = 3f, Begins = 4f;

    readonly float[] wriggles = new float[Crew.Most];
    readonly Face[] faces = new Face[Crew.Most];

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) faces[i] = Walkers[i].GetComponent<Face>();
    }
```

OLD
```
            Walkers[i].transform.SetPositionAndRotation(neck - lies * Vector3.up * Crew.Now.Bodies[i].EyeHeight, lies);
```
NEW
```
            Walkers[i].transform.SetPositionAndRotation(neck - lies * Vector3.up * Crew.Now.Bodies[i].EyeHeight, lies);
            // Whoever is tied and still tries to walk.
            wriggles[i] = Mathf.MoveTowards(wriggles[i], Mathf.Clamp01(Crew.Now.StateOf(i).Wish.magnitude), Time.deltaTime * Begins);
            Seen.Wriggle(Walkers[i], wriggles[i], Time.time);
            Seen.Face(Walkers[i], faces[i], Crew.Now.Bodies[i].Eye.rotation);
```

## Assets/Scripts/Night/Hunter.cs

OLD
```
    readonly HunterPrey[] prey =
```
NEW
```
    readonly Face[] faces = new Face[Crew.Most];
    readonly HunterPrey[] prey =
```

OLD
```
        for (int i = 0; i < Crew.Most; i++) walkers[i] = Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true);
```
NEW
```
        for (int i = 0; i < Crew.Most; i++) (walkers[i], faces[i]) = (Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true), Crew.Now.Bodies[i].GetComponentInChildren<Face>(true));
```

OLD
```
        for (int i = 0; i < Crew.Most; i++) if (IsHidden(i) && castle.HideOf(State.Hidden[i]) is { Kind: HideKind.Low } place) Lay(i, place.transform.position - place.transform.right * (Crew.Now.Bodies[i].EyeHeight / 2f), place.transform.right);
```
NEW
```
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!IsHidden(i)) continue;
            Transform place = castle.HideOf(State.Hidden[i]).transform;
            HideKind kind = castle.HideOf(State.Hidden[i]).Kind;
            if (kind == HideKind.Low)
            {
                Lay(i, place.position - place.right * (Crew.Now.Bodies[i].EyeHeight / 2f - Seen.Curled / 2f), place.right);
                Seen.Curl(walkers[i], place.right);
            }
            else if (kind == HideKind.Cupboard && i != Crew.Now.Me) Seen.PutIn(walkers[i], place.position, place.forward);
        }
```

OLD
```
        DragPose.Lie(walkers[body], who.EyeHeight, head, demon, held, gone);
```
NEW
```
        DragPose.Lie(walkers[body], who.EyeHeight, head, demon, held, gone);
        Seen.Face(walkers[body], faces[body], who.Eye.rotation);
```

OLD
```
        if (Crew.Now.Bodies[body].gameObject.activeSelf) walkers[body].transform.SetPositionAndRotation(head + toFeet * Crew.Now.Bodies[body].EyeHeight + Vector3.up * BackHigh, Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
```
NEW
```
        if (!Crew.Now.Bodies[body].gameObject.activeSelf) return;
        walkers[body].transform.SetPositionAndRotation(head + toFeet * Crew.Now.Bodies[body].EyeHeight + Vector3.up * BackHigh, Quaternion.LookRotation(toFeet) * Quaternion.Euler(-90f, 0f, 0f));
        Seen.Face(walkers[body], faces[body], Crew.Now.Bodies[body].Eye.rotation);
```

## 6. Whoever talks nods along, so that one sees from afar who it is

## Assets/Scripts/Voice.cs

OLD
```
        Face.Mouth.Show(open, 0f);
        Face.Skin.Show(open, 0f);
    }
```
NEW
```
        Face.Mouth.Show(open, 0f);
        Face.Skin.Show(open, 0f);
        // It hangs on the head, and Gait puts that back every frame.
        transform.parent.localRotation *= Quaternion.Euler(-Nods * open, 0f, Nods * 0.4f * open * Mathf.Sin(Time.time * 4f));
    }
```

OLD
```
    const float Ordinary = 0.5f, UnderFriend = 0.35f;
```
NEW
```
    const float Ordinary = 0.5f, UnderFriend = 0.35f;
    // Degrees, for whoever shouts.
    const float Nods = 11f;
```
