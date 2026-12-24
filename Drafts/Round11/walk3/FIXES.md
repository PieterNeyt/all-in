# walk3

After everything that is in Assets now, and after walk. Read point 1 of NEEDS.md first: without it your own feet limp in curves and up the stairs, and now you hear that. New files: Assets/Scripts/Footfalls.cs, Assets/Scripts/Stride.cs, Assets/Scripts/Night/HandLag.cs.

## 1. A step sounds when a foot lands, also of the others

The sound had its own ruler (0.6, 0.8 or 1.2 m) that knew nothing of the feet, and the steps of the others were never heard: only Player.Move made them.

Assets/Scripts/OwnBody.cs
OLD
```
        isInside = true;
    }
```
NEW
```
        isInside = true;
        gameObject.AddComponent<Footfalls>().Begin(this);
    }
```

Assets/Scripts/Night/Hunter.cs
OLD
```
    public bool HoldsMe => State.Mood == HunterMood.Drags && State.Prey == Crew.Now.Me;
```
NEW
```
    public bool HoldsMe => Drags(Crew.Now.Me);
    public bool Drags(int body) => State.Mood == HunterMood.Drags && State.Prey == body;
```

Assets/Scripts/Player.cs
OLD
```
        float next = stride + moved.magnitude / (isLow ? 0.6f : isSprinting ? 1.2f : 0.8f);
        if (body.isGrounded && Mathf.Floor(next) > Mathf.Floor(stride)) Step(isLow ? 0.3f : isSprinting ? 1f : 0.6f);
        stride = next % 2f;
```
NEW
```
        stride.Walk(isWalking ? moved.magnitude : 0f, isLow ? 0.6f : isSprinting ? 1.2f : 0.8f, delta);
```
OLD
```
    void Step(float loudness) => Mixer.Here.Step(transform.position, loudness);
```
NEW
```
    void Step(float loudness) => Mixer.Here.Step(transform.position, loudness);

    // A foot that is seen comes down, 0 is the left one. Also of a body that is moved on another computer.
    public void Landed(int foot)
    {
        stride.Landed(foot);
        Step(Crouched > 0.5f ? 0.3f : Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.5f, SprintSpeed, went.magnitude)));
    }
```

## 2. The head goes along with the feet that are seen

Lowest when a foot lands, and over the leg that carries. Never higher than before, and lower with the short steps of the small ones.

OLD
```
    float height, pitch, fall, stride, bob, climb, sinceGround, sinceJumpKey = 1f, dip, stumbling;
```
NEW
```
    readonly Stride stride = new Stride();
    float height, pitch, fall, bob, climb, sinceGround, sinceJumpKey = 1f, dip, dipSpeed, stumbling;
```
OLD
```
        if (bob < 0.0005f) stride = 0.5f;
```
NEW
```
        if (bob < 0.0005f) stride.Stand();
```
OLD
```
    // The head is at its lowest when a foot lands, and leans from one leg to the other.
    void Pose()
```
NEW
```
    // How far the steps move the eye, seen from the body.
    public Vector3 Sway => stride.Sway * (Settings.CalmCamera.IsOn ? 0f : bob * Bobbing);

    void Pose()
```
OLD
```
        float moving = Settings.CalmCamera.IsOn ? 0f : 1f, sway = bob * Bobbing * moving;
        Eye.localPosition = new Vector3(Mathf.Sin(stride * Mathf.PI) * sway * 0.6f, (Seated > 0f ? Seated : EyeHeight - (Physique.Tall - height)) + climb - dip * moving - Mathf.Cos(stride * Mathf.PI * 2f) * sway - 0.07f * leaning, 0.08f * leaning);
```
NEW
```
        float moving = Settings.CalmCamera.IsOn ? 0f : 1f;
        Eye.localPosition = Sway + new Vector3(0f, (Seated > 0f ? Seated : EyeHeight - (Physique.Tall - height)) + climb - dip * moving - 0.07f * leaning, 0.08f * leaning);
```

## 3. The knees give, instead of the view jumping down in one frame

After a jump the eye was 15 cm lower in one frame. Now it goes on down as fast as it fell, just as deep, and comes up again.

OLD
```
        speed += push;
        dip = 0.07f;
```
NEW
```
        speed += push;
        Sink(0.07f);
```
OLD
```
        (stumbling, dip) = (0.45f, 0.15f);
    }

    public void Stagger(float seconds) => (stumbling, dip) = (seconds, 0.16f);
```
NEW
```
        stumbling = 0.45f;
        Sink(0.15f);
    }

    public void Stagger(float seconds)
    {
        stumbling = seconds;
        Sink(0.16f);
    }

    // So fast that it comes this deep.
    void Sink(float deep) => dipSpeed = Mathf.Max(dipSpeed, deep * 2f * 2.718f / DipTime);
```
OLD
```
    const float Tap = 0.35f, LeastPush = 0.5f, PushAgain = 0.4f;
```
NEW
```
    const float DipTime = 0.19f;
    const float Tap = 0.35f, LeastPush = 0.5f, PushAgain = 0.4f;
```
OLD
```
            dip = Mathf.Min(0.16f, landing * 0.035f);
```
NEW
```
            Sink(Mathf.Min(0.16f, landing * 0.035f));
```
OLD
```
        dip *= Mathf.Exp(-9f * delta);
```
NEW
```
        dip = Mathf.SmoothDamp(dip, 0f, ref dipSpeed, DipTime, 100f, delta);
```

## 4. What is in your hand comes a moment later

It was nailed to the screen. Now it follows the view at most 4 degrees late, and rocks half as much as the head. Not with a calm camera.

Assets/Scripts/Night/Bags.cs
OLD
```
    readonly Embrace[] embraces = new Embrace[Crew.Most];
```
NEW
```
    readonly Embrace[] embraces = new Embrace[Crew.Most];
    readonly HandLag lag = new HandLag();
```
OLD
```
        if (now.Body == Me) Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position, heading * Quaternion.Euler(-who.State.Up, 0f, 0f), swing);
```
NEW
```
        if (now.Body == Me) Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position - who.transform.rotation * who.Sway * 0.5f, lag.Follow(who, delta), swing);
```
