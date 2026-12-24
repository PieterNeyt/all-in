# Fixes of dread (only the first one; the others are listed in STATE.md)
## Assets/Editor/Sounds/VillainSound.cs
OLD
```
    static float[] Laugh(int from, int to)
```
NEW
```
    public static float[] Laugh(int from, int to)
```
