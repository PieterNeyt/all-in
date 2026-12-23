# The night, Cellar and Below: found by reading, nothing was run. Every OLD occurs exactly once in the file named above it.

After these: make the scenes Cellar and Below again (2 and 3 change their setups). No room has to be made again.

## 1. ONLY for the build that adds the night: the story never gets past the reward
`Stop()` never ends, so WayBack, Goodnight, Sleep, Drugged and both cellars cannot be reached. Leave this one out of the build that stops after the dining hall. `Stop()` itself is unused afterwards.

### Assets/Scripts/Dinner.cs
OLD
```
            // The night is not ready for guests yet: until then it stops at the door.
            if (step == (int)DinnerStep.Reward) yield return Stop();
```
NEW
```
```

## 2. Below: the big one can hardly touch lever A from under the press
He lies there with his eyes at 0.6 m; the box around the lever begins at 0.85 m, right behind the edge of the spikes (0.86 m). Only a centimetre of it can be hit. The box now goes down to 0.35 m.

### Assets/Editor/BelowSetup.cs
OLD
```
        Hold("Around lever A", Spot(comfort, "Lever A").position, V(0.4f, 0.8f, 0.5f), BelowUse.LeverA);
```
NEW
```
        // Down to where somebody looks who crawls below the press.
        Hold("Around lever A", Spot(comfort, "Lever A").position + V(0f, -0.25f, 0f), V(0.4f, 1.3f, 0.5f), BelowUse.LeverA);
```

## 3. Cellar: both cells and the tunnels are almost black
Also in `Temp/Shots/tour Cellar.png`. Lamps without a shadow, in the scene and not in the room. The strengths are an estimate: look at a new picture.

### Assets/Editor/CellarSetup.cs
OLD
```
        show.Drop = Put("Cellar drop", cellar.transform, V(CellarMap.CrateTo, 3f, CellarMap.CrateZ), Quaternion.identity);
```
NEW
```
        show.Drop = Put("Cellar drop", cellar.transform, V(CellarMap.CrateTo, 3f, CellarMap.CrateZ), Quaternion.identity);
        Lamp("First cell glow", cellar.transform, V(-7.1f, 2.2f, -4.4f), new Color(0.55f, 0.66f, 0.9f), 6f, 5f);
        Lamp("Second cell glow", cellar.transform, V(-2.2f, 2.1f, -4.2f), new Color(0.8f, 0.62f, 0.45f), 5f, 3.5f);
```

OLD
```
        local.Drafts = Enumerable.Range(0, tunnels.Length).Select(
```
NEW
```
        // Enough to see the floor and the walls. The corner stays the darkest, for the tug.
        for (int i = 0; i < tunnels.Length; i++)
        {
            Lamp("Glow at the way in", tunnels[i].transform, CellarMap.World(i, V(3.9f, 2.2f, -2.6f)), new Color(0.5f, 0.6f, 0.85f), 5.5f, 2.6f);
            Lamp("Glow on the right", tunnels[i].transform, CellarMap.World(i, V(6.2f, 2.2f, 0.2f)), new Color(0.45f, 0.62f, 0.75f), 5f, 2.2f);
            Lamp("Glow in the corner", tunnels[i].transform, CellarMap.World(i, V(8.5f, 2.5f, 0.2f)), new Color(0.42f, 0.62f, 0.72f), 4.5f, 1.4f);
        }
        local.Drafts = Enumerable.Range(0, tunnels.Length).Select(
```

## 4. Alone: go left in a tunnel and the computer walks back into the cell
The part of the cellar somebody is in is worked out from z only. In the left corridor that gives the first cell, so the computer goes to the gap instead of to the passage.

### Assets/Scripts/CellarGame.cs
OLD
```
Vector3.Distance(me, you) < 4f ? -1 : CellarMap.Closest(
```
NEW
```
Vector3.Distance(me, you) < 4f ? -1 : CellarMap.TunnelOf(you) >= 0 ? CellarMap.Passage : CellarMap.Closest(
```

## 5. Goodnight waits forever when somebody stays in the friends' room
Now that player is put outside after twelve seconds.

### Assets/Scripts/Dinner.cs
OLD
```
        while (Players.Exists(p => IsIn(FriendsRoom, p.transform.position))) yield return Until(() => !Players.Exists(p => IsIn(FriendsRoom, p.transform.position)), "dinner.guard");
```
NEW
```
        if (IsAnybodyIn(FriendsRoom)) Say("dinner.guard", 0f);
        for (float t = 0f; t < 12f && IsAnybodyIn(FriendsRoom); t += Time.deltaTime) yield return null;
        if (IsAnybodyIn(FriendsRoom))
        {
            Bring(Players.FindAll(p => IsIn(FriendsRoom, p.transform.position)), BroAtDoor.position, BroAtDoor.eulerAngles.y);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
```

## 6. Too long without anything to do
Taste, not a bug. Whoever does not find the bed waits 79 seconds; now at most 44. The dream takes 39 seconds without control, the last 14 of them black; now 29 and 8.5.

### Assets/Scripts/Dinner.cs
OLD
```
WearyAfter = 45f, WearyFor = 30f
```
NEW
```
WearyAfter = 20f, WearyFor = 20f
```

### Assets/Scripts/DinnerScreen.cs
OLD
```
SceneTimes = { 5.4f, 5.2f, 6f, 8f, 7f, 7f };
```
NEW
```
SceneTimes = { 4.6f, 4.4f, 5f, 6.5f, 6f, 2.5f };
```

The first hint in the cellar comes only after two minutes: one of silence (SCRIPT.md asks for that, so it stays) and one more.

### Assets/Scripts/CellarRules.cs
OLD
```
HintSeconds = 60f, HintAgain = 35f
```
NEW
```
HintSeconds = 25f, HintAgain = 25f
```
