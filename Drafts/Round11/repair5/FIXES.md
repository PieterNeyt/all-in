# repair5: against the Assets of 16:09

A locked door opens to the front during the stare (House.ShowDoors gives IsToFront). The fold of doors2 only knew the back: its second half turned the wrong way. To the front the leaf now stays in one piece, as it was before doors2. This does NOT repair the two WRONG lines of the tools trial.

Assets/Scripts/Door.cs
OLD
```
        if (Folds.Length > 0) Folds[leaf].localRotation = Quaternion.Euler(0f, SideOf(leaf) * (turned[leaf] + rules[leaf].Fold(turned[leaf])), 0f);
```
NEW
```
        // The pins are on the back, so to the front it stays in one piece.
        if (Folds.Length > 0) Folds[leaf].localRotation = Quaternion.Euler(0f, Now.IsToFront ? 0f : SideOf(leaf) * (turned[leaf] + rules[leaf].Fold(turned[leaf])), 0f);
```
