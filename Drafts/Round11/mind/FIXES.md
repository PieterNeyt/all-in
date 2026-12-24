# mind: weaker eyes early, and no second pause without a goal
Against Drafts/Round11/Merged of 24-12, 13:15. Nothing to rebuild.

## Assets/Scripts/Night/HunterRules.cs
At the start he sees half as far (6 m by a lamp or torch, 3.5 m in the dark), from halfway as far as now. Ears stay as they are, so noise is what gives you away early.

OLD
```
ConeLate = 70f, SensesLate = 1.5f,
```
NEW
```
ConeLate = 70f, SeesEarly = 0.5f, SensesLate = 1.5f,
```

OLD
```
? SeesLit : SeesDark) * (IsDemon ? SensesLate : 1f);
```
NEW
```
? SeesLit : SeesDark) * (IsDemon ? SensesLate : Mathf.Lerp(SeesEarly, 1f, danger * 2f));
```

When no goal was found he paused a second time, up to 5 s, and the half second of GoFar was lost. Now he tries again at once.

OLD
```
        if (!hasGoal) Choose();
        if (!Walk(IsDemon
```
NEW
```
        if (!hasGoal)
        {
            Choose();
            if (!hasGoal) return;
        }
        if (!Walk(IsDemon
```
