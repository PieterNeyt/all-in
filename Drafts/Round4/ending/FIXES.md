# Fixes for Escape and Home

In this order. After them make both scenes again: Hotel/Ending/Escape and Hotel/Ending/Home.

## 1. Friend stays on both players without its Carrying: looking at the other player within reach throws every frame, and focus (Z) too. As CastleSetup and CellarSetup do. Needs both scenes made again.
Assets/Editor/Ending/EndingScene.cs
OLD
```
        foreach (OwnBody body in Partner.Chain.Bodies)
            if (body.GetComponentInChildren<Voice>(true) == null)
```
NEW
```
        // There is nothing to carry here, and Friend asks Carrying.
        foreach (Player body in Partner.Bodies) foreach (Friend part in body.GetComponents<Friend>()) Object.DestroyImmediate(part);
        foreach (OwnBody body in Partner.Chain.Bodies)
            if (body.GetComponentInChildren<Voice>(true) == null)
```

## 2. On the computer that decides, the E that sits you down (van, breakfast) also gets you up in the same frame: with E you could never sit first.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
    readonly bool[] isSat = new bool[2];
```
NEW
```
    readonly bool[] isSat = new bool[2];
    readonly int[] satAt = new int[2];
```

## 2b.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
                on[i] = SeatOf(i, State.Seats[i]);
```
NEW
```
                satAt[i] = Time.frameCount;
                on[i] = SeatOf(i, State.Seats[i]);
```

## 2c. The key that sat you down does not count.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
            if (canStand && isUsing) Wish(EscapeWish.Stand);
```
NEW
```
            if (canStand && isPressed && Time.frameCount > satAt[Me]) Wish(EscapeWish.Stand);
```

## 3. The wheel and the gate let go at once with a gamepad or another key for Use. And at the end of the wide gate the middle of it was out of reach, so pushing did nothing there.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
        bool isDown = Keyboard.current.eKey.isPressed || Mouse.current.leftButton.isPressed;
        if (isDown && Stage.Me.HasControl && !State.IsGateOpen && (held.transform.position - Stage.Me.Eye.position).sqrMagnitude < HoldReach * HoldReach) return;
```
NEW
```
        Vector3 eye = Stage.Me.Eye.position;
        if (Keys.Held(Do.Use) && Stage.Me.HasControl && !State.IsGateOpen && (held.GetComponent<Collider>().ClosestPoint(eye) - eye).sqrMagnitude < HoldReach * HoldReach) return;
```

## 3b. The same key everywhere: stand up, flash, wave.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
isUsing = Keyboard.current.eKey.wasPressedThisFrame, isPressed = isUsing || Mouse.current.leftButton.wasPressedThisFrame;
```
NEW
```
isPressed = Keys.Down(Do.Use);
```

## 3c.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
            on[Me].Look(Vector2.Scale(Mouse.current.delta.ReadValue(), Settings.Mouse) * MouseSpeed);
```
NEW
```
            on[Me].Look(Keys.Turn(MouseSpeed, Time.deltaTime));
```

## 3d.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
            me.Say(canStand ? "E  get up" : "");
```
NEW
```
            me.Say(canStand ? $"{Keys.Cap(Do.Use)}  get up" : "");
```

## 3e.
Assets/Scripts/Ending/EscapeGame.cs
OLD
```
using UnityEngine;
using UnityEngine.InputSystem;
```
NEW
```
using UnityEngine;
```

## 3f. The photos also with the page keys and the gamepad. 1 and 2 stay: Carrying is not in this scene, so nothing else listens to them.
Assets/Scripts/Ending/PipCamera.cs
OLD
```
        int way = wheel < 0f || keys.digit2Key.wasPressedThisFrame ? 1 : wheel > 0f || keys.digit1Key.wasPressedThisFrame ? -1 : 0;
```
NEW
```
        int way = wheel < 0f || keys.digit2Key.wasPressedThisFrame || Keys.Down(Do.NextPage) ? 1 : wheel > 0f || keys.digit1Key.wasPressedThisFrame || Keys.Down(Do.LastPage) ? -1 : 0;
```

## 4. Breakfast: one second after the sun is up the light of the room fell back to night, just before "Good morning".
Assets/Scripts/Ending/EscapeShow.cs
OLD
```
        if (sun < SunAfter || sun > SunAfter + SunTime + 1f) return;
        for (int i = 0; i < SunLamps.Length; i++) SunLamps[i].intensity = sunPower[i] * t;
        for (int i = 0; i < Windows.Length; i++)
```
NEW
```
        if (sun < SunAfter) return;
        for (int i = 0; i < SunLamps.Length; i++) SunLamps[i].intensity = sunPower[i] * t;
        // Light() makes it night again every frame, the windows stay as they are.
        for (int i = 0; i < Windows.Length && sun < SunAfter + SunTime + 1f; i++)
```

## 5. The yard went as dark as the corridor as soon as you walked past the front of the wing: the whole way to the castle doors and beside the wing.
Assets/Scripts/Ending/EscapeShow.cs
OLD
```
        float t = !isOpen ? 0f : Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(2.5f, -2f, View.transform.position.z - Doorway.position.z));
```
NEW
```
        Vector3 at = View.transform.position - Doorway.position;
        // The outer walls of the corridor and the hall of frames, see EndingModels.
        bool isInWing = at.z > 0f && at.z < 13.5f && at.x > -2.1f && at.x < (at.z < 8.4f ? 2.1f : 17.6f);
        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = isInWing ? 0f : Mathf.InverseLerp(0.85f, 2.1f, Mathf.Abs(at.x));
        float t = !isOpen ? 0f : Mathf.Lerp(0.12f, 1f, Mathf.Max(ahead, beside));
```

## 6. Beside each gate tower the wall you see had a hole of about 0.7 m without a collider: the thin one walked out of the yard and off the end of the ground. Needs Escape made again.
Assets/Editor/Ending/EscapeSetup.cs
OLD
```
            Box("Gate tower", solid, V(side * 5.4f, 5f, -44f), V(3.7f, 10f, 3.7f));
```
NEW
```
            // As far as the first piece of the yard wall.
            Box("Gate tower", solid, V(side * 5.9f, 5f, -44f), V(4.7f, 10f, 3.7f));
            // Behind the corner towers the ground ends.
            Box("Behind the castle", solid, V(side * 39f, 5f, -3f), V(10f, 10f, 1f));
```

## 7. Leaving during the credits, or a host who skips them first: the menu stayed silent, and the guest never got the ending.
Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        yield return Roll();
        Endings.Reach(Ending.Home);
        AudioListener.volume = Settings.Loudness;
```
NEW
```
        // Before the names: the other computer can end the game while they roll.
        Endings.Reach(Ending.Home);
        yield return Roll();
```

## 7b.
Assets/Scripts/Ending/HomeScreen.cs
OLD
```
    // The last line of the game is over.
```
NEW
```
    void OnDestroy() => AudioListener.volume = Settings.Loudness;

    // The last line of the game is over.
```

## 7c. The same for breakfast.
Assets/Scripts/Ending/EscapeScreen.cs
OLD
```
        bool isBreakfast = Game.State.IsOver;
```
NEW
```
        bool isBreakfast = Game.State.IsOver;
        if (isBreakfast) Endings.Reach(Ending.Breakfast);
```

## 7d.
Assets/Scripts/Ending/EscapeScreen.cs
OLD
```
        Endings.Reach(Ending.Breakfast);
        Cursor.lockState = CursorLockMode.None;
```
NEW
```
        Cursor.lockState = CursorLockMode.None;
```

## 7e.
Assets/Scripts/Ending/EscapeScreen.cs
OLD
```
    void Dim(float dark)
```
NEW
```
    void OnDestroy() => AudioListener.volume = Settings.Loudness;

    void Dim(float dark)
```

## 8. The unseen host stood right behind the start, heard you shout and answered "You need not shout. I am never far." He is only there from the yard on.
Assets/Scripts/Ending/Escape.cs
OLD
```
        State.IsHushed = now == EscapeStep.LastDoor;
```
NEW
```
        State.IsHushed = now == EscapeStep.LastDoor;
        // Before the yard he hears nothing and answers nobody.
        State.IsHostHere = now >= EscapeStep.Yard;
```

## 9. Alone: the computer always follows on your side of the van, walked against it and only got in after 13 seconds.
Assets/Scripts/Ending/ComputerBody.cs
OLD
```
Waits = 1.6f, Near = 0.45f, Lost = 12f;
```
NEW
```
Waits = 1.6f, Near = 0.45f, Lost = 12f, GetsIn = 3f;
```

## 9b.
Assets/Scripts/Ending/ComputerBody.cs
OLD
```
        if (walking < Lost || doing
```
NEW
```
        if (walking < (doing == EscapeErrand.Sit ? GetsIn : Lost) || doing
```

## 10. In the van you could not look around with a gamepad.
Assets/Scripts/Ending/HomeGame.cs
OLD
```
Seats[Me].Look(Vector2.Scale(Mouse.current.delta.ReadValue(), Settings.Mouse) * MouseSpeed);
```
NEW
```
Seats[Me].Look(Keys.Turn(MouseSpeed, Time.deltaTime));
```

## 10b.
Assets/Scripts/Ending/HomeGame.cs
OLD
```
using UnityEngine;
using UnityEngine.InputSystem;
```
NEW
```
using UnityEngine;
```
