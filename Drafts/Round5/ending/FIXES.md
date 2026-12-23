# Fixes for Escape and Home

## 1. The Mixer groups its clips by name without the number, so "Creak 3" does not exist and Play throws. As soon as the gate is pushed EscapeShow.Update throws in every frame, for good: the gate is never seen to open and stays solid, the host never waves, the light stops changing, and breakfast never appears.
Assets/Scripts/Ending/EscapeShow.cs
OLD
```
Mixer.Here.Play("Creak 3", Gates[0].position, 1f);
```
NEW
```
Mixer.Here.Play("Creak", Gates[0].position, 1f);
```

## 1b. The same when the wheel is turned to the left, in every frame as long as it is held.
Assets/Scripts/Ending/EscapeShow.cs
OLD
```
Mixer.Here.Play("Chain clink 2", Wheel.position, 0.9f);
```
NEW
```
Mixer.Here.Play("Chain clink", Wheel.position, 0.9f);
```

## 2. Alone, one of the two outside: whoever changes body in the last 0.4 s before the computer sets off (1.6 s) loses Partner in the middle of the glide, and the camera hangs between the two bodies until the computer is done. The computer now waits again after a change.
Assets/Scripts/Ending/ComputerBody.cs
OLD
```
        if (next != doing) (doing, waited, walking) = (next, 0f, 0f);
```
NEW
```
        // Also after a change of body, so that the camera gets there first.
        if (next != doing || which != played) (doing, played, waited, walking) = (next, which, 0f, 0f);
```

## 2b.
Assets/Scripts/Ending/ComputerBody.cs
OLD
```
    EscapeErrand doing;
```
NEW
```
    EscapeErrand doing;
    int played = -1;
```
