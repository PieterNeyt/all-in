# Computer player: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/partner/FIXES.md`

## Assets/Scripts/Player.cs

OLD
```
    [System.NonSerialized] public float Heavy;
```
NEW
```
    [System.NonSerialized] public float Heavy;
    // The computer keeps up with somebody who runs because it can run a little faster.
    [System.NonSerialized] public float Haste = 1f;
```

OLD
```
 * (1f - 0.8f * Heavy);
```
NEW
```
 * (1f - 0.8f * Heavy) * Haste;
```
