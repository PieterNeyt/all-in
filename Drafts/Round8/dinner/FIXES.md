## Assets/Scripts/DinnerRules.cs
OLD
```
// What happened and somebody has to say something about.
```
NEW
```
// The game after dinner: he stands up, laughs in the doorway, slams the door, and then it is on.
public enum DinnerPlay { None, Rises, Laughs, Stops, Slams, On }

// What happened and somebody has to say something about.
```

## Assets/Scripts/DinnerRules.cs
OLD
```
    public int Mistakes, HostSeat = Standing, Offered = -1;
```
NEW
```
    public DinnerPlay Play;
    // Refused: the chair that did not want the last card.
    public int Mistakes, HostSeat = Standing, Offered = -1, Refused = -1;
```

## Assets/Scripts/DinnerRules.cs
OLD
```
    public float HintLasts;
```
NEW
```
    public float HintLasts;

    public int CountRight()
    {
        int right = 0;
        for (int i = 0; i < 4; i++) if (Cards[i] == DinnerRules.RightChair[i]) right++;
        return right;
    }
```

## Assets/Scripts/DinnerRules.cs
OLD
```
and after the first time so does what lies right.
```
NEW
```
and so does what lies right.
```

## Assets/Scripts/DinnerRules.cs
OLD
```
if (rounds == 0 || !IsRight(i)) State
```
NEW
```
if (!IsRight(i)) State
```

## Assets/Scripts/Dinner.cs
OLD
```
            return "Every guest on the chandelier has a sign.
```
NEW
```
            return $"{Now.CountRight()} of 4 cards lie right. " + "Every guest on the chandelier has a sign.
```

## Assets/Scripts/Dinner.cs
OLD
```
IsHostHere = isAtTable,
```
NEW
```
IsHostHere = isAtTable && step != DinnerStep.Puzzle,
```

## Assets/Scripts/Dinner.cs
OLD
```
HostSeat = isAtTable ? DinnerState.HeadOfTable : DinnerState.Standing };
```
NEW
```
HostSeat = State.IsHostHere ? DinnerState.HeadOfTable : DinnerState.Standing, Play = step >= DinnerStep.Puzzle ? DinnerPlay.On : DinnerPlay.None };
        if (step == DinnerStep.Puzzle) State.HostAt = BehindDoor;
```

## Assets/Scripts/Dinner.cs
OLD
```
        HallDoor.Lock(step < DinnerStep.WayBack);
```
NEW
```
        HallDoor.ShutsAfter = DoorWaits;
        HallDoor.Shut();
        HallDoor.Lock(step < DinnerStep.WayBack);
```

## Assets/Scripts/Dinner.cs
OLD
```
        yield return new WaitForSeconds(1.6f);
        Say("dinner.rooms", 0.6f);
        yield return Quiet();
        yield return new WaitForSeconds(2.5f);
    }
```
NEW
```
        yield return StartGame();
    }

    const float DoorWaits = 6f, Strolls = 2.6f, GuardZ = -13f;
    static readonly Vector3 BehindDoor = new Vector3(0f, 0f, -16.45f);

    // He stands up, walks to the door, laughs, and shuts them in. Everybody can look and walk; nobody can leave.
    IEnumerator StartGame()
    {
        State.IsHushed = true;
        List<Player> close = Players.FindAll(p => p.transform.position.z < GuardZ);
        if (close.Count > 0)
        {
            Bring(close, new Vector3(0f, 0f, -11.5f), 0f);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        (State.HostAt, State.HostTurn) = (new Vector3(0f, 0f, 10.72f), 180f);
        Table.Change(s => (s.Play, s.HostSeat) = (DinnerPlay.Rises, DinnerState.Standing));
        yield return new WaitForSeconds(2f);
        yield return Stroll();
        Say("dinner.game2", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(0.5f);
        Table.Change(s => s.Play = DinnerPlay.Laughs);
        yield return new WaitForSeconds(DinnerLaugh.Length);
        Table.Change(s => s.Play = DinnerPlay.Stops);
        yield return new WaitForSeconds(1.4f);
        Say("dinner.game3", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(0.3f);
        Table.Change(s => s.Play = DinnerPlay.Slams);
        while (!HallDoor.IsShut)
        {
            if (HallDoor.Now.IsOpen) HallDoor.Slam();
            yield return null;
        }
        HallDoor.Lock(true);
        HallDoor.ShutsAfter = DoorWaits;
        State.IsHostHere = false;
        yield return new WaitForSeconds(3.4f);
        State.IsHushed = false;
        Table.Change(s => s.Play = DinnerPlay.On);
        Table.Hint("Four cards are hidden under the lids. Each belongs at one chair", 9f);
        Say("dinner.rooms", 0.3f);
    }

    // Along the side of the table where nobody is in his way, and around whoever is.
    IEnumerator Stroll()
    {
        float side = Players.FindAll(p => p.transform.position.x > 0f).Count > Players.Count / 2 ? -1f : 1f;
        var points = new List<Vector3> { State.HostAt, new Vector3(1.6f * side, 0f, 10.9f), new Vector3(3f * side, 0f, 9.6f), new Vector3(3f * side, 0f, -10.5f), new Vector3(0f, 0f, -13.5f), BehindDoor };
        float length = 0f, aside = 0f;
        for (int i = 1; i < points.Count; i++) length += Vector3.Distance(points[i - 1], points[i]);
        bool isOpened = false;
        for (float gone = 0f; gone < length;)
        {
            gone = Mathf.Min(length, gone + Strolls * Time.deltaTime);
            if (gone > 7f) Once("dinner.game");
            Vector3 place = (On(points, gone - 0.6f) + On(points, gone) + On(points, gone + 0.6f)) / 3f;
            bool isBlocked = Players.Exists(p => Flat(p.transform.position - place).magnitude < 1.5f) && Mathf.Abs(place.x) > 2.8f;
            aside = Mathf.MoveTowards(aside, isBlocked ? 0.9f : 0f, 1.8f * Time.deltaTime);
            place += Vector3.right * (side * aside);
            Vector3 moved = Flat(place - State.HostAt);
            if (moved.sqrMagnitude > 1e-8f) State.HostTurn = Mathf.MoveTowardsAngle(State.HostTurn, Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg, 220f * Time.deltaTime);
            State.HostAt = place;
            if (!isOpened && place.z < -10f)
            {
                isOpened = true;
                HallDoor.ShutsAfter = 0f;
                HallDoor.Lock(false);
                HallDoor.Open(place);
            }
            yield return null;
        }
        while (Mathf.Abs(Mathf.DeltaAngle(State.HostTurn, 0f)) > 1f)
        {
            State.HostTurn = Mathf.MoveTowardsAngle(State.HostTurn, 0f, HostTurning * Time.deltaTime);
            yield return null;
        }
        yield return Quiet();
    }
```

## Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.seat", 0f);
        yield return Quiet();
```
NEW
```
        Say("dinner.seat", 0.5f);
```

## Assets/Scripts/Dinner.cs
OLD
```
case DinnerNews.Right: Once("dinner.permanent", 0.5f); break;
```
NEW
```
case DinnerNews.Right:
                        Once("dinner.permanent", 0.5f);
                        Table.Hint($"{Now.CountRight()} of 4 cards lie right", 4f);
                        break;
```

## Assets/Scripts/Dinner.cs
OLD
```
        Table.Change(s => (s.IsFifthOut, s.HostSeat) = (true, DinnerState.HeadOfTable));
```
NEW
```
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        State.IsHostHere = true;
        Table.Change(s => (s.IsFifthOut, s.HostSeat) = (true, DinnerState.HeadOfTable));
        // His chair goes back first.
        yield return null;
        yield return null;
```

## Assets/Editor/DinnerSetup.cs
OLD
```
        "sit", "armour",
```
NEW
```
        "game", "game2", "game3", "sit", "armour",
```

## Assets/Editor/DinnerSetup.cs
OLD
```
        "Clock strike", "Dome lifted",
```
NEW
```
        "Host laughs", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Hall door slams", "Throne scrapes", "Armours rattle", "Pip shrieks", "Bell", "Clock strike", "Dome lifted",
```

## Assets/Editor/DinnerSetup.cs
OLD
```
        DinnerLay.MakeModels();
```
NEW
```
        DinnerLay.MakeModels();
        DinnerNightSetup.MakeModels();
```

## Assets/Editor/DinnerSetup.cs
OLD
```
        DinnerLay.Lay(dining.Things, table, show);
```
NEW
```
        DinnerLay.Lay(dining.Things, table, show);
        DinnerNightSetup.Add(root, dining, table, show, host, way.HallDoor);
```

## Assets/Editor/DinnerLay.cs
OLD
```
    static void Make(string name, Action<Sculpt> build)
```
NEW
```
    public static void Make(string name, Action<Sculpt> build)
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.rooms.1","speaker":"Host",
```
NEW
```
    {"id":"dinner.game.1","speaker":"Host","scene":"dining","trigger":"","text":"I do so love a little game after dinner.","variants":[]},
    {"id":"dinner.game2.1","speaker":"Host","scene":"dining","trigger":"","text":"An escape game.","variants":[]},
    {"id":"dinner.game3.1","speaker":"Host","scene":"dining","trigger":"","text":"Excuse me. Mind your fingers.","variants":[]},
    {"id":"dinner.rooms.1","speaker":"Host",
```

## Assets/Scripts/DinnerRules.cs
OLD
```
    public bool Lay(int body, int chair, int[] near)
```
NEW
```
    public bool Lay(int body, int chair)
```

## Assets/Scripts/DinnerRules.cs
OLD
```
        State.Mistakes++;
        // The seat of the host follows later, when nobody looks.
        NextSeat = SeatFor(State.Mistakes, near[body]);
        News.Enqueue(DinnerNews.Wrong);
        return Done();
    }

    public int NextSeat { get; private set; } = DinnerState.HeadOfTable;

    public void MoveHost() => State.HostSeat = Array.IndexOf(State.Seats, NextSeat) >= 0 ? SeatFor(State.Mistakes, NextSeat) : NextSeat;

    // Every time closer to whoever was wrong; the fourth time beside them.
    int SeatFor(int mistakes, int near)
    {
        float row = 7f + (RowOf(near) - 7f) * Math.Min(1f, mistakes / 4f), best = float.MaxValue;
        int found = -1;
        for (int i = 0; i < Chairs; i++)
        {
            if (IsTaken(i) || Array.IndexOf(RightChair, i) >= 0) continue;
            float off = Math.Abs(RowOf(i) - row) + (Side(i) == Side(near) ? 0f : 0.4f);
            if (off < best) (best, found) = (off, i);
        }
        return found;
    }
```
NEW
```
        State.Mistakes++;
        State.Refused = chair;
        News.Enqueue(DinnerNews.Wrong);
        return Done();
    }
```

## Assets/Scripts/DinnerRules.cs
OLD
```
chair == SeatOfTourist || chair == State.HostSeat || Array
```
NEW
```
chair == SeatOfTourist || Array
```

## Assets/Scripts/DinnerRules.cs
OLD
```

    public static float RowOf(int chair) => chair / 2;
```
NEW
```

```

## Assets/Scripts/DinnerTable.cs
OLD
```
chair == DinnerRules.SeatOfTourist || chair == State.HostSeat || Array
```
NEW
```
chair == DinnerRules.SeatOfTourist || Array
```

## Assets/Scripts/DinnerTable.cs
OLD
```
Rules.Lay(body, ask.Which, new[] { ChairNear(0), ChairNear(1) }),
```
NEW
```
Rules.Lay(body, ask.Which),
```

## Assets/Scripts/DinnerShow.cs
OLD
```
 || i == State.HostSeat || i == DinnerRules.SeatOfBro
```
NEW
```
 || i == DinnerRules.SeatOfBro
```

## Assets/Scripts/DinnerShow.cs
OLD
```
State.Mistakes <= i || State.Mistakes > Candles.Length
```
NEW
```
State.Mistakes <= i
```

## Assets/Scripts/DinnerBodies.cs
OLD
```
    public (Vector3 place, float turn) HostFloor()
    {
        if (State.HostSeat == DinnerState.HeadOfTable) return (Flat(HostChair.position), HostChair.eulerAngles.y);
        return (Flat(Chairs[State.HostSeat].position), Chairs[State.HostSeat].eulerAngles.y);
    }
```
NEW
```
    public (Vector3 place, float turn) HostFloor() => (Flat(HostChair.position), HostChair.eulerAngles.y);
```

## Assets/Scripts/DinnerTable.cs
OLD
```
    public int ChairNear(int body)
    {
        int nearest = 0;
        for (int i = 1; i < Chairs.Length; i++)
            if ((Chairs[i].position - Stage.Bodies[body].transform.position).sqrMagnitude < (Chairs[nearest].position - Stage.Bodies[body].transform.position).sqrMagnitude) nearest = i;
        return nearest;
    }

    // Everybody off their chair
```
NEW
```
    // Everybody off their chair
```

## Assets/Scripts/DinnerPoses.cs
OLD
```
SitHost(state.HostSeat);
```
NEW
```
SitHost();
```

## Assets/Scripts/DinnerPoses.cs
OLD
```
    void SitHost(int seat)
```
NEW
```
    void SitHost()
```

## Assets/Scripts/DinnerPoses.cs
OLD
```
seat == DinnerState.HeadOfTable ? SeatKind.Throne : SeatKind.Dining
```
NEW
```
SeatKind.Throne
```

## Assets/Scripts/Dinner.cs
OLD
```
    // Nobody saw him stand up.
    IEnumerator PunishWrong()
    {
        int mistakes = Now.Mistakes;
        // Everything already started again because of the one before.
        if (mistakes == 0) yield break;
        Interrupt();
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Table.Change(s => Rules.MoveHost());
        SeatHost();
        yield return new WaitForSeconds(BlinkBlack + 0.4f);
        Say("dinner.wrong" + mistakes, 0f);
        if (mistakes < 3) Once("dinner.closer" + mistakes, 0.5f);
        yield return Quiet();
        if (mistakes < 4) yield break;
        yield return new WaitForSeconds(1.2f);
        Table.Change(s => Rules.StartOver());
        said.Remove("dinner.idle");
        said.Remove("dinner.pee");
    }
```
NEW
```
    // He is not here, but he heard it: through the door, louder and longer every time (DinnerNight).
    IEnumerator PunishWrong()
    {
        int mistakes = Now.Mistakes;
        // Everything already started again because of the one before.
        if (mistakes == 0) yield break;
        Interrupt();
        if (mistakes < 4)
        {
            yield return new WaitForSeconds(DinnerLaugh.Answers + DinnerLaugh.Behind(mistakes).length + 0.4f);
            Say("dinner.wrong" + mistakes, 0f);
            if (mistakes < 3) Once("dinner.closer" + mistakes, 0.5f);
            if (mistakes == 1) Table.Hint("The card is back under its lid", 5f);
            yield break;
        }
        yield return new WaitForSeconds(DinnerLaugh.Answers + 1f);
        Table.Change(s => Rules.StartOver());
        yield return new WaitForSeconds(1.2f);
        Say("dinner.wrong4", 0f);
        said.Remove("dinner.idle");
        said.Remove("dinner.pee");
    }
```

## Assets/Scripts/Dinner.cs
OLD
```
                Player big = Players.Find(p => p.Physique.IsStrong);
                if (busy > Hint1 && Once("dinner.cap")) Table.Change(s => Rules.DropCap());
                else if (busy > Hint2 && Once("dinner.foot")) return;
                else if (busy > Hint3 && said.Add("hint low")) Table.Hint($"The big one at a chair: {Prompts.Key(Do.Use)} hold: Tip it over", 8f);
                if (big.Crouched > Low && (big.transform.position - State.HostAt).magnitude < 3.5f && Net.Other == big && Net.Partner.enabled && Once("dinner.shoes")) Say("dinner.shoesanswer", 0.6f);
```
NEW
```
                if (busy > Hint1 && Once("dinner.cap")) Table.Change(s => Rules.DropCap());
                else if (busy > Hint2 && Once("dinner.foot")) return;
                else if (busy > Hint3 && said.Add("hint low")) Table.Hint($"The big one at a chair: {Prompts.Key(Do.Use)} hold: Tip it over", 8f);
```

## Assets/Editor/DinnerSetup.cs
OLD
```
"notthatone", "shoes", "shoesanswer", "cap"
```
NEW
```
"notthatone", "cap"
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.wrong2.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong2","text":"Closer.","variants":[]}
```
NEW
```
    {"id":"dinner.wrong2.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong2","text":"I heard that.","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.wrong3.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong3","text":"Closer still.","variants":[]}
```
NEW
```
    {"id":"dinner.wrong3.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong3","text":"Shall I come in and help?","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.wrong4.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong4","text":"Now we are all very close.","variants":[]}
```
NEW
```
    {"id":"dinner.wrong4.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong4","text":"Never mind. Once more, from the top.","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.closer1.1","speaker":"Bro","scene":"dining","trigger":"","text":"He was over there. Pip. He was over there.","variants":[]}
```
NEW
```
    {"id":"dinner.closer1.1","speaker":"Bro","scene":"dining","trigger":"","text":"He is laughing. Why is he laughing?","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.closer1.2","speaker":"Tourist","scene":"dining","trigger":"","text":"He must really like you!","variants":[]}
```
NEW
```
    {"id":"dinner.closer1.2","speaker":"Tourist","scene":"dining","trigger":"","text":"He is having such a nice evening!","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.closer2.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Now I can see every single tooth!","variants":[]}
```
NEW
```
    {"id":"dinner.closer2.1","speaker":"Tourist","scene":"dining","trigger":"","text":"He sounds closer!","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.closer2.2","speaker":"Bro","scene":"dining","trigger":"","text":"How many is every?","variants":[]}
```
NEW
```
    {"id":"dinner.closer2.2","speaker":"Bro","scene":"dining","trigger":"","text":"There is no closer. There is a door.","variants":[]}
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.notthatone.3","speaker":"Bro","scene":"dining","trigger":"","text":"I do not snore. I lift in my sleep.","variants":[]},
    {"id":"dinner.shoes.1","speaker":"Driver","scene":"dining","trigger":"dinner.shoes","text":"His shoes are pointing at the door.","variants":[]},
    {"id":"dinner.shoesanswer.1","speaker":"Host","scene":"dining","trigger":"dinner.shoesanswer","text":"One of us should.","variants":[]},
```
NEW
```
    {"id":"dinner.notthatone.3","speaker":"Bro","scene":"dining","trigger":"","text":"I do not snore. I lift in my sleep.","variants":[]},
```

