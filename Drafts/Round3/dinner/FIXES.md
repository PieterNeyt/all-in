# Dinner: bugs found by reading. Every OLD occurs exactly once in the file named above it.

## 1. A wrong card laid right after the fourth mistake stops the story for good
After the fourth mistake `StartOver` comes only about five seconds later; a wrong card in that time makes the story ask for `dinner.wrong5` or, after the restart, `dinner.wrong0`, `Lines.ByGroup` throws, the coroutine dies and the puzzle never ends.

### Assets/Scripts/DinnerRules.cs
OLD
```
        if (!IsPuzzle || card < 0) return false;
```
NEW
```
        // After the fourth mistake nothing counts until everything starts again.
        if (!IsPuzzle || card < 0 || State.Mistakes >= 4) return false;
```

### Assets/Scripts/Dinner.cs
Two mistakes quickly after each other (the third and the fourth) also leave a second message that is only read after the restart.
OLD
```
        int mistakes = Now.Mistakes;
        Interrupt();
```
NEW
```
        int mistakes = Now.Mistakes;
        // Everything already started again because of the one before.
        if (mistakes == 0) yield break;
        Interrupt();
```

## 2. The ending with two: the host leaves first, and pulls the guest out of the last picture
Both count eight seconds, the host is a moment ahead and shuts the network down: the guest is sent home by `Session.Stopped` and again by its own `Session.Home()` (the menu loads twice), reads "The other computer is gone." in the lobby afterwards, and when the scene goes before the count is over the sound stays at 0 in the menu. The same silence comes when somebody leaves during those eight seconds.

### Assets/Scripts/DinnerScreen.cs
OLD
```
        AudioListener.volume = Settings.Loudness;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
```
NEW
```
        // The guest leaves first, otherwise it is thrown out by the network.
        for (float t = 0f; t < 3f && Session.Decides && NetPlayer.Everybody.Count > 1; t += Time.unscaledDeltaTime) yield return null;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
```

OLD
```
    void Update()
    {
        since += Time.deltaTime;
```
NEW
```
    // Also when somebody leaves halfway through the last picture.
    void OnDestroy() => AudioListener.volume = Settings.Loudness;

    void Update()
    {
        since += Time.deltaTime;
```

## 3. Escape during TO BE CONTINUED freezes the game on a black screen when you play alone
The pause page (order 10) lies unseen behind the black (order 800) and stops the time, so the count never ends until somebody presses Escape again.

### Assets/Scripts/DinnerScreen.cs
OLD
```
        Transform paper = Paper.Screen("To be continued", 800).transform;
```
NEW
```
        foreach (Pause pause in FindObjectsByType<Pause>()) pause.enabled = false;
        Transform paper = Paper.Screen("To be continued", 800).transform;
```

## 4. Whoever runs is past the first corridor before the end begins to look
The door unlocks up to ten seconds before `Stop` starts (he waits until nobody looks at him), and `Stop` only looks in the first corridor: two who are already in the next one get no ending, only the hint about the key.

### Assets/Scripts/Dinner.cs
OLD
```
        for (float t = 0f; !IsAnybodyIn(Entrance); t += Time.deltaTime)
```
NEW
```
        for (float t = 0f; !IsAnybodyIn(Entrance) && !IsAnybodyIn(Arched); t += Time.deltaTime)
```

## 5. After the puzzle the friends keep staring at the players and turn against their own steps
At the end of `Reward` the cast thinks for them again, but the step stays `Reward`, so `Watch` still overwrites where they look every frame after the cast, and Gait turns their body after that.

### Assets/Scripts/Dinner.cs
OLD
```
        if (State.Step >= (int)DinnerStep.WayBack) return;
```
NEW
```
        // Once they think for themselves again they also look for themselves.
        if (State.Step >= (int)DinnerStep.WayBack || Net.Cast.enabled) return;
```

## 6. "I said I would." answers something nobody says any more
The host no longer promises the gym bro a seat anywhere before the dinner, so this line refers to nothing. Taking it out needs no new voices.

### Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.untie.3","speaker":"Host","scene":"dining","trigger":"","text":"I said I would.","variants":[]},
```
NEW: nothing (delete the line)

## 7. Space on a chair makes you hop when you stand up, however much later
`Jump()` sets the time since the key to 0 and it does not run on while you sit, so it still counts as "just pressed" on the first step beside the chair.

### Assets/Scripts/Player.cs
OLD
```
            (speed, went, wish, fall, bob, climb, sinceGround) = (Vector3.zero, Vector3.zero, transform.TransformDirection(steer.x, 0f, steer.y), 0f, 0f, 0f, 0f);
```
NEW
```
            (speed, went, wish, fall, bob, climb, sinceGround, sinceJumpKey) = (Vector3.zero, Vector3.zero, transform.TransformDirection(steer.x, 0f, steer.y), 0f, 0f, 0f, 0f, 1f);
```
