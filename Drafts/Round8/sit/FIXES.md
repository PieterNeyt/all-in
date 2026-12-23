# How everybody sits

Assets/Scripts/DinnerBodies.cs

OLD
```
    const float ChairSeat = 0.54f, HostSeat = 0.62f, Torso = 0.79f, Hips = 0.12f, Sole = 0.085f, Aside = 2.55f, OnBed = 0.34f;
```
NEW
```
    const float Aside = 2.55f, OnBed = 0.34f;
```

Assets/Scripts/DinnerBodies.cs

OLD
```
        player.Seated = ChairSeat + Torso * player.Physique.Tall / 1.95f;
```
NEW
```
        Vector3 eye = Seating.EyeOf(Stage.Chain.Bodies[body].Gait.Walker, SeatKind.Dining);
        player.Seated = eye.y;
```

Assets/Scripts/DinnerBodies.cs

OLD
```
player.Place(chair.position, ahead[body], up[body]);
```
NEW
```
player.Place(chair.position + chair.forward * eye.z, ahead[body], up[body]);
```

Assets/Scripts/DinnerBodies.cs

OLD
```
    public static void PoseSit(Walker walker, Vector3 floor, float turn, float seat, bool hasHands)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        Vector3 forward = heading * Vector3.forward, right = heading * Vector3.right;
        walker.transform.SetPositionAndRotation(floor, heading);
        walker.Body.position = floor + Vector3.up * (seat + Hips);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            walker.Legs[i].Reach(floor + forward * 0.42f + right * (walker.Apart(i) + side * 0.03f) + Vector3.up * Sole, forward + Vector3.up, forward);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(0f, side * 8f, 0f);
            if (!hasHands) continue;
            Vector3 knee = walker.Legs[i].Lower.position + Vector3.up * 0.09f - forward * 0.05f;
            walker.Arms[i].Reach(knee, right * side - forward * 0.4f, forward);
        }
    }
```
NEW
```
    static readonly Seating.Shape shape = new Seating.Shape();

    // Look is where they look, bite is as in Seating.
    public static void PoseSit(Walker walker, SeatKind kind, Vector3 floor, float turn, Vector2 look, float bite)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        walker.transform.SetPositionAndRotation(floor, heading);
        Seating.Work(shape, walker, kind, floor, heading, look, Time.time, bite);
        shape.Put(walker);
    }
```

Assets/Scripts/DinnerBodies.cs

OLD
```
    public float SeatOf(int seat) => seat == DinnerState.HeadOfTable ? HostSeat : ChairSeat;


```
NEW
```

```

Assets/Scripts/DinnerPoses.cs

OLD
```
    Vector3 casePlace;
```
NEW
```
    const float BiteTime = 1.8f;

    readonly int[] bites = new int[2];
    readonly float[] eaten = { 1f, 1f };
    Vector3 casePlace;
```

Assets/Scripts/DinnerPoses.cs

OLD
```
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit) DinnerBodies.PoseSit(walker, player.transform.position - Quaternion.Euler(0f, Bodies.AheadOf(i), 0f) * Vector3.forward * 0.12f, Bodies.AheadOf(i), 0.54f, true);
```
NEW
```
            eaten[i] = state.Bites[i] > bites[i] ? 0f : Mathf.Min(1f, eaten[i] + Time.deltaTime / BiteTime);
            bites[i] = state.Bites[i];
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit) SitDown(walker, player, state.Seats[i], Bodies.AheadOf(i));
```

Assets/Scripts/DinnerPoses.cs

OLD
```
    void SitHost(int seat)
    {
        (Vector3 floor, float turn) = Bodies.HostFloor();
        Walker walker = Host.Walker;
        Quaternion head = walker.Head.rotation;
        DinnerBodies.PoseSit(walker, floor, turn, Bodies.SeatOf(seat), false);
        walker.Head.rotation = head;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            walker.Legs[i].End.rotation = FrontDoor;
            // On the table, one on the other.
            walker.Hand(i, walker.Body.position + walker.transform.forward * 0.42f + walker.transform.right * side * 0.05f + Vector3.up * 0.4f, 0.5f);
        }
    }
```
NEW
```
    void SitDown(Walker walker, Player player, int seat, float ahead)
    {
        int meal = DinnerRules.MealAt(seat);
        BodyState now = player.State;
        DinnerBodies.PoseSit(walker, SeatKind.Dining, Bodies.Chairs[seat].position, ahead, new Vector2(Mathf.DeltaAngle(ahead, now.Turn), now.Up), meal >= 0 && eaten[meal] < 1f ? eaten[meal] : -1f);
    }

    void SitHost(int seat)
    {
        (Vector3 floor, float turn) = Bodies.HostFloor();
        Walker walker = Host.Walker;
        DinnerBodies.PoseSit(walker, seat == DinnerState.HeadOfTable ? SeatKind.Throne : SeatKind.Dining, floor, turn, Seating.LookOf(walker, turn), -1f);
        for (int i = 0; i < 2; i++) walker.Legs[i].End.rotation = FrontDoor;
    }
```

Assets/Scripts/NpcBody.cs

OLD
```
    const float Sole = 0.085f, HipsAboveSeat = 0.12f, FlashTime
```
NEW
```
    const float FlashTime
```

Assets/Scripts/NpcBody.cs

OLD
```
    [NonSerialized] public float Seat = 0.46f;

    NpcAct last;
    float since, sitting;
```
NEW
```
    [NonSerialized] public float Seat = 0.46f;

    readonly Sitter sitter = new Sitter();
    NpcAct last;
    float since;
```

Assets/Scripts/NpcBody.cs

OLD
```
        sitting = Mathf.MoveTowards(sitting, isDown ? 1f : Act == NpcAct.Sit ? sitting : 0f, Time.deltaTime / 0.7f);
        if (sitting > 0f) Sit(Ease(sitting));
```
NEW
```
        if (isDown) sitter.Sit(Seating.KindOf(Seat), transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        else if (Act != NpcAct.Sit) sitter.Stand();
        Gait.IsSeated = isDown;
        sitter.Show(Gait.Walker, Seating.LookOf(Gait.Walker, transform.eulerAngles.y), Time.deltaTime);
```

Assets/Scripts/NpcBody.cs

OLD
```

    // From how Gait lets them stand to the seat: hips down, feet in front, hands on the knees.
    void Sit(float much)
    {
        Walker walker = Gait.Walker;
        Vector3 forward = transform.forward, right = transform.right;
        var feet = new Vector3[2];
        for (int i = 0; i < 2; i++) feet[i] = walker.Legs[i].End.position;
        Vector3 hips = walker.Body.position;
        hips.y = transform.position.y + Seat + HipsAboveSeat;
        walker.Body.position = Vector3.Lerp(walker.Body.position, hips, much);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 foot = transform.position + forward * 0.42f + right * (walker.Apart(i) + side * 0.03f) + Vector3.up * Sole;
            walker.Legs[i].Reach(Vector3.Lerp(feet[i], foot, much), forward + Vector3.up, forward);
            walker.Legs[i].End.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, side * 8f, 0f);
            Vector3 knee = walker.Legs[i].Lower.position + Vector3.up * 0.09f - forward * 0.05f;
            walker.Arms[i].Reach(Vector3.Lerp(walker.Arms[i].End.position, knee, much), right * side - forward * 0.4f, forward);
        }
    }
}
```
NEW
```
}
```

Assets/Scripts/Gait.cs

OLD
```
    bool isPlaced, isWalking, isTurning, wasInAir;
```
NEW
```
    // On a chair only the head turns.
    [System.NonSerialized] public bool IsSeated;
    bool isPlaced, isWalking, isTurning, wasInAir;
```

Assets/Scripts/Gait.cs

OLD
```
isTurning = HasLook && !isWalking && !InAir
```
NEW
```
isTurning = HasLook && !IsSeated && !isWalking && !InAir
```

Assets/Scripts/Dinner.cs

OLD
```
        Sit(Bro, BroOnGuard);
```
NEW
```
        Sit(Bro, BroOnGuard, 0.56f);
```

Assets/Scripts/Dinner.cs

OLD
```
    static void Sit(Npc friend, Transform chair)
```
NEW
```
    static void Sit(Npc friend, Transform chair, float high = 0.54f)
```

Assets/Scripts/Dinner.cs

OLD
```
(friend.View.Act, friend.View.Seat) = (NpcAct.Sit, 0.54f);
```
NEW
```
(friend.View.Act, friend.View.Seat) = (NpcAct.Sit, high);
```
