# The later parts against the taste of the two players: the night, Cellar, Below, Escape, Home

Found by reading; nothing was played. Every OLD occurs exactly once in the current file. Block 1 comes first: 2 to 5 use it.
Times are estimates from the waits in the code and the length of the lines.

| Part | How long | Only listening or no control, now | After this | Do they know what to do |
|---|---|---|---|---|
| Table and toast | 2.5 min | 53 s of table talk, then up to 40 s in which nothing says "stand up" | 38 s, then at most 15 s | after 1b: yes |
| Set the table | 5 to 15 min | free | free | voices after 15 and 40 s, but focus said nothing |
| Fifth place | 1 to 3 min | free | free | first words only after 75 and 150 s |
| Way back, goodnight | 1 to 2 min | free, but the bed does nothing before the bro has finished | about 20 s shorter | "back to your room" did not say where |
| Falling asleep, dream | 45 to 85 s | 38 s without control | 27 s | nothing to do |
| Cellar, waking | 7.5 s | 7.5 s black, no control | 4.7 s | |
| Cellar | 5 to 10 min | free | free | first words after 85 s in the dark |
| Below | 8 to 15 min | whoever is caught hangs 70 s or lies 45 s when nobody comes | 40 s and 30 s | first words after 45 s, some of them riddles |
| Escape | 4 to 8 min | free | free | nothing at the last door |
| Breakfast ending | 40 s | 40 s, only looking | 34 s | |
| Home | 90 s | 90 s, only looking | 75 s | nothing to do |

## 1. Focus also asks the story of a part
Only the rooms of the castle have a game inside the room. In the later parts the game stands beside the rooms, so focus found nothing.

Assets/Scripts/Focus.cs
OLD
```
        IHinted game = now == null ? null : now.GetComponentInChildren<IHinted>();
```
NEW
```
        // After the castle a whole part is one game, and its story speaks for it.
        IHinted game = (now == null ? null : now.GetComponentInChildren<IHinted>()) ?? stage.Story as IHinted;
```

## 1b. Dinner and the night: hints for focus
From the state alone, so the guest gets them too.

Assets/Scripts/Dinner.cs
OLD
```
public class Dinner : Teller
```
NEW
```
public class Dinner : Teller, IHinted
```

Assets/Scripts/Dinner.cs
OLD
```
    public override Transform StartsAt => Starts[State.Step];
```
NEW
```
    public override Transform StartsAt => Starts[State.Step];

    public string HintNow => Now.Step switch
    {
        DinnerStep.Table => Now.Seats[Array.IndexOf(Net.Bodies, Net.Me)] < 0 ? "There are two empty plates in the middle of the table" : "",
        DinnerStep.Toast => "You can stand up and leave the table",
        DinnerStep.Puzzle => PuzzleHint,
        DinnerStep.Fifth => !Now.IsFifthOut ? "" : Now.Board < 0.9f ? "Something rings behind the sideboard. The big one can push it" : "One keeps pushing, the other pulls the cord",
        DinnerStep.Reward => Now.HasKey ? "" : "There is a key under the fifth lid",
        DinnerStep.WayBack => "The key fits the door you came through. Your room is at the end of the corridor",
        DinnerStep.Goodnight => "Your friends stop at their door, in the corridor",
        DinnerStep.Sleep => "You are so tired. There is a bed in your room",
        _ => "",
    };

    string PuzzleHint
    {
        get
        {
            bool isBig = Net.Me.Physique.IsStrong, isClean = Array.TrueForAll(DinnerRules.GuestOf, g => (Now.Wiped & (1 << g | 1 << g + 4)) != 0);
            if (!Array.TrueForAll(Now.Lids, l => l)) return "Lift the lids on the table";
            if (isBig && Now.Tips < 3) return "Crouch at an empty chair and tip it over. There is a sign below";
            if (!isBig && !isClean) return "Climb on a chair, then on the table. Wipe the chandelier";
            return "Every guest on the chandelier has a sign. Lay the card at the chair with the same sign";
        }
    }
```

## 1c. Dinner puzzle: words on the screen sooner
Laying the cards had one hint, after 75 s; the bell after 75 s, pulling together after 150 s.

Assets/Scripts/Dinner.cs
OLD
```
                if (busy > Hint3 && said.Add("hint lay"))
```
NEW
```
                if (busy > Hint2 && said.Add("hint lay"))
```

Assets/Scripts/Dinner.cs
OLD
```
            if (Time.time - since > Hint3 && said.Add("hint board"))
```
NEW
```
            if (Time.time - since > Hint2 && said.Add("hint board"))
```

Assets/Scripts/Dinner.cs
OLD
```
            if (Time.time - since > Hint3 * 2f && said.Add("hint together"))
```
NEW
```
            if (Time.time - since > Hint3 && said.Add("hint together"))
```

## 2. Dinner: less table talk
The third saucepan is something nobody sees, and the shower is about something nobody was at. Both only make the wait longer.
The bro who does not eat, the spice and the breakfast stay: the night needs them.

Assets/Scripts/Dinner.cs
OLD
```
        yield return Lull(5f);
        Say("dinner.armour", 0.8f);
        yield return Eating();
        yield return Lull(
```
NEW
```
        yield return Lull(
```

Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.taste", 1.6f);
```
NEW
```
        Say("dinner.taste", 0.8f);
```

Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.spice", 1.8f);
```
NEW
```
        Say("dinner.spice", 0.9f);
```

Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.armour.1","speaker":"Bro","scene":"dining","trigger":"dinner.armour","text":"Do not look now. The third saucepan is staring at me.","variants":[]},
    {"id":"dinner.armour.2","speaker":"Tourist","scene":"dining","trigger":"","text":"That one has no head.","variants":[]},
    {"id":"dinner.armour.3","speaker":"Bro","scene":"dining","trigger":"","text":"I know what I felt.","variants":[]},
    {"id":"dinner.noteating.1",
```
NEW
```
    {"id":"dinner.noteating.1",
```

Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.rooms.3","speaker":"Tourist","scene":"dining","trigger":"","text":"You got locked in a shower once.","variants":[]},
    {"id":"dinner.rooms.4","speaker":"Bro","scene":"dining","trigger":"","text":"From the inside. Nobody trains for that.","variants":[]},
    {"id":"dinner.seat.1",
```
NEW
```
    {"id":"dinner.seat.1",
```

Assets/Editor/DinnerSetup.cs
OLD
```
"saving", "armour", "noteating"
```
NEW
```
"saving", "noteating"
```

## 2b. Dinner: 40 seconds after the toast in which nothing happens
Heavy legs come faster too: whoever lies in bed already waits for the other one.

Assets/Scripts/Dinner.cs
OLD
```
ToastWaits = 40f, WearyAfter = 20f, WearyFor = 20f,
```
NEW
```
ToastWaits = 15f, WearyAfter = 20f, WearyFor = 12f,
```

## 3. The night: sooner to bed
Whoever walks straight to the bedroom could not lie down until the bro had said everything, after up to 20 s of waiting for somebody at his door.

Assets/Scripts/Dinner.cs
OLD
```
            if (t > 25f)
```
NEW
```
            if (t > 12f)
```

Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.smiled", 2.2f);
        yield return Quiet();
        yield return new WaitForSeconds(3f);
```
NEW
```
        Say("dinner.smiled", 1.2f);
        yield return Quiet();
        yield return new WaitForSeconds(1.5f);
```

Assets/Scripts/Dinner.cs
OLD
```
        for (float t = 0f; t < 20f && !Players.Exists(p => (p.transform.position - BroAtDoor.position).magnitude < 4f)
```
NEW
```
        for (float t = 0f; t < 9f && !Players.Exists(p => (p.transform.position - BroAtDoor.position).magnitude < 4f)
```

Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.nojoke", 1.8f);
```
NEW
```
        Say("dinner.nojoke", 1f);
```

Assets/Scripts/Dinner.cs
OLD
```
        yield return new WaitForSeconds(3f);
        Say("dinner.sleepwell", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(4f);
```
NEW
```
        yield return new WaitForSeconds(1.5f);
        Say("dinner.sleepwell", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(2f);
```

## 3b. The dream: the same pictures and lines, 22 s instead of 29
Every line still fits in its picture. The two files belong together.

Assets/Scripts/Dinner.cs
OLD
```
        float[] waits = { 1.4f, 1.6f, 1.8f, 2f, 4f, 0f };
```
NEW
```
        float[] waits = { 1.4f, 1.6f, 1.6f, 1.8f, 2.4f, 0f };
```

Assets/Scripts/DinnerScreen.cs
OLD
```
SceneTimes = { 4.6f, 4.4f, 5f, 6.5f, 6f, 2.5f };
```
NEW
```
SceneTimes = { 3.7f, 3.6f, 4.6f, 5.2f, 4.2f, 1f };
```

Assets/Scripts/DinnerScreen.cs
OLD
```
FlashAt = 2.4f,
```
NEW
```
FlashAt = 1.2f,
```

## 4. Cellar: hints for focus

Assets/Scripts/CellarStory.cs
OLD
```
public class CellarStory : Teller
```
NEW
```
public class CellarStory : Teller, IHinted
```

Assets/Scripts/CellarStory.cs
OLD
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];
```
NEW
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow
    {
        get
        {
            string hint = CellarRules.HintOf(Game.State, CellarGame.MyBody);
            // Only for whoever asks: until the third time left the tunnels say nothing by themselves.
            return hint == "" && Game.State.Step >= CellarStep.First ? "Cold air comes from outside" : hint;
        }
    }
```

## 4b. Cellar: no 85 seconds in the dark without a clue
The minute without voices stays. Only the words on the screen may come in it, after 25 s without anything new.

Assets/Scripts/CellarRules.cs
OLD
```
        if (Now.Step == CellarStep.Silence) return;
        untilHint -= delta;
```
NEW
```
        untilHint -= delta;
```

Assets/Scripts/CellarRules.cs
OLD
```
            case CellarStep.Work:
                if (now.HasTongs)
```
NEW
```
            case CellarStep.Silence:
            case CellarStep.Work:
                if (now.HasTongs)
```

Assets/Scripts/CellarRules.cs
OLD
```
"Somebody thin could get out" : "You fit between the bars"
```
NEW
```
"The thin one fits between the bars" : "You fit between the bars. The lever is outside"
```

## 4c. Cellar: "Read" made the nerd press E, and that shuts the book

Assets/Scripts/CellarRules.cs
OLD
```
"Hold it there" : "Read"
```
NEW
```
"Hold it there" : "Stand at the open book and read"
```

## 4d. Cellar: 7.5 s black without control, on top of the passage

Assets/Scripts/CellarArrive.cs
OLD
```
Darkness = 2.5f, Fade = 5f;
```
NEW
```
Darkness = 1.2f, Fade = 3.5f;
```

## 5. Below: hints for focus, and hints that say what to do

Assets/Scripts/Below.cs
OLD
```
public class Below : Teller
```
NEW
```
public class Below : Teller, IHinted
```

Assets/Scripts/Below.cs
OLD
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];
```
NEW
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow => BelowLook.HintOf(Game.State, Array.IndexOf(NetStage.Now.Bodies, NetStage.Now.Me));
```

Assets/Scripts/BelowState.cs
OLD
```
        if (now.Bound[body].By != BelowHold.None) return "";
```
NEW
```
        if (now.Bound[body].By != BelowHold.None) return "Only the other one can get you loose. Call";
        if (now.Bound[1 - body].By != BelowHold.None) return now.Bound[1 - body].By == BelowHold.Rail ? "Lift the other one off the hook" : "Turn the rack back, quickly";
        if (now.IsComing && now.Step != BelowStep.Maiden) return "He is coming. Crouch behind something";
```

Assets/Scripts/BelowState.cs
OLD
```
"One tool is missing on the wall"
```
NEW
```
"One tool is missing on the wall. Hang the cleaver there"
```

Assets/Scripts/BelowState.cs
OLD
```
            case BelowStep.First: return isBig ? "The plate holds the first lever" : "The first lever is below the press";
            case BelowStep.Second: return isBig ? "You fit below the press" : "Past the blade. Pull right after him";
            case BelowStep.Maiden: return isBig ? "Shut it on him. Then hide" : "Quiet time. You are thin enough";
```
NEW
```
            case BelowStep.First:
                if (isBig) return now.IsPulledA ? "Now pull your lever" : "Stand on the plate, past the blade. It holds the first lever";
                return now.IsPlateDown ? "Pull the lever below the press, and get out" : "The first lever is below the press. It needs the plate";
            case BelowStep.Second: return isBig ? "You fit below the press. Crawl to the lever" : now.IsPulledA ? "Now pull your lever" : "Past the blade. Pull right after the big one";
            case BelowStep.Maiden:
                if (now.IsLidShut) return isBig ? "Hide. Low, behind the desk" : "Stay in there. Quiet time";
                return isBig ? "Shut the maiden on the thin one. Then hide" : "Quiet time. You are thin enough for the maiden";
```

Assets/Scripts/BelowState.cs
OLD
```
("Return the cleaver first", false)
```
NEW
```
("Not without the cleaver", false)
```

## 5b. Below: caught and nobody comes, 70 and 45 s of hanging and lying; the first hint after 45 s

Assets/Scripts/BelowRules.cs
OLD
```
RailSeconds = 70f, RackSeconds = 45f,
```
NEW
```
RailSeconds = 40f, RackSeconds = 30f,
```

Assets/Scripts/BelowRules.cs
OLD
```
HintSeconds = 45f,
```
NEW
```
HintSeconds = 30f,
```

Assets/Scripts/BelowArrive.cs
OLD
```
Darkness = 1.4f, Fade = 2.2f,
```
NEW
```
Darkness = 0.3f, Fade = 0.9f,
```

## 6. Escape: hints for focus, and the last door gets one

Assets/Scripts/Ending/Escape.cs
OLD
```
public class Escape : Teller
```
NEW
```
public class Escape : Teller, IHinted
```

Assets/Scripts/Ending/Escape.cs
OLD
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];
```
NEW
```
    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow => Game.HintNow;
```

Assets/Scripts/Ending/EscapeGame.cs
OLD
```
    // A few words, and only for whoever takes long.
```
NEW
```
    public string HintNow
    {
        get
        {
            bool isStrong = Stage.Me.Physique.IsStrong;
            switch (State.Step)
            {
                case EscapeStep.Frames:
                    if (State.Holder < 0) return "Something flashes on the floor";
                    if (State.Holder == Me && !State.HasSeenLast) return "1 / 2  photos";
                    if (State.Bolts[isStrong ? EscapeRules.LowBolt : EscapeRules.HighBolt]) return "The other bolt is for the other one";
                    return isStrong ? "Two bolts on the door. The low one is yours" : "Two bolts on the door. The high one is yours";
                case EscapeStep.LastDoor: return State.IsOut[Me] ? "Wait for the other one" : "Squeeze past him, one by one";
                case EscapeStep.Yard: return State.IsGateOpen ? "The van is over there" : "One turns the wheel and holds it, one pushes the gate. A photo shows the way to turn";
                case EscapeStep.Breakfast: return "Two chairs are empty";
                default: return "";
            }
        }
    }

    // A few words, and only for whoever takes long. After the gate they choose for themselves.
```

Assets/Scripts/Ending/EscapeGame.cs
OLD
```
        if (State.Step == EscapeStep.Frames && State.Holder < 0) Tell("Something lies on the floor", 5f);
        else if (State.Step == EscapeStep.Frames && State.Holder == Me && !State.HasSeenLast) Tell("1 / 2  photos", 5f);
        else if (State.Step == EscapeStep.Frames) Tell("Two bolts. One high, one low", 5f);
        else if (State.Step == EscapeStep.Yard && !State.IsGateOpen) Tell("One turns and holds, one pushes", 5f);
```
NEW
```
        if (!State.IsGateOpen) Tell(HintNow, 5f);
```

Assets/Scripts/Ending/EscapeGame.cs
OLD
```
HintAfter = 35f,
```
NEW
```
HintAfter = 25f,
```

## 6b. Escape: the prompt was only a name nobody knows, not what E does

Assets/Scripts/Ending/EscapeGame.cs
OLD
```
"Barnaby. Extra egg"
```
NEW
```
"Give him his sandwich. Barnaby, extra egg"
```

## 6c. Escape: 4 s black at the start, 27 s at the breakfast table before the host speaks

Assets/Scripts/Ending/EscapeScreen.cs
OLD
```
Darkness = 1.4f, Fade = 2.5f,
```
NEW
```
Darkness = 0.3f, Fade = 1.2f,
```

Assets/Scripts/Ending/EscapeShow.cs
OLD
```
SunTime = 14f;
```
NEW
```
SunTime = 8f;
```

## 7. Home: 90 s in which one can only look around
Everything happens at a place on the road, so faster driving keeps the order. The question of the host still ends before the road does.

Assets/Scripts/Ending/HomeGame.cs
OLD
```
Fast = 8.5f;
```
NEW
```
Fast = 10.5f;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
Darkness = 1.6f, Fade = 3f,
```
NEW
```
Darkness = 0.8f, Fade = 2f,
```
