# repair3: against the Assets of 15:48

## 1. The film of his change was only mist

It is filmed 300 m below the castle, and the mist gets thicker the lower you are: there it hid everything, on every computer. During the film there is no mist.

Assets/Scripts/Night/NightTurn.cs
OLD
```
    float zoom;
```
NEW
```
    float zoom, mist;
```
OLD
```
        isOn = true;
        foreach (Canvas other in others) other.enabled = false;
```
NEW
```
        isOn = true;
        // So far below the floor it would hide everything.
        (mist, House.Now.Air.Density) = (House.Now.Air.Density, 0f);
        House.Now.Air.Set();
        foreach (Canvas other in others) other.enabled = false;
```
OLD
```
        isOn = false;
        Quiet();
```
NEW
```
        isOn = false;
        House.Now.Air.Density = mist;
        House.Now.Air.Set();
        Quiet();
```

## 2. The trial with four switched the hunter off before the guests heard that he went away

Assets/Scripts/Night/NightFour.cs
OLD
```
        await hands.Until("him going away", () => Hunter.Now.State.Mood == HunterMood.Away, 10f);
```
NEW
```
        await hands.Until("him going away", () => Hunter.Now.State.Mood == HunterMood.Away, 10f);
        await hands.Wait(0.5f);
```
