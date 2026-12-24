# Loot and carrying: changes to existing files

Goes after net, night and castle. Nothing for the old scenes changes.

## Assets/Scripts/Player.cs

OLD
```
    [System.NonSerialized] public float Heavy;
```
NEW
```
    [System.NonSerialized] public float Heavy;
    // No running and no jumping with something big in both arms.
    [System.NonSerialized] public bool HasArmsFull;
```

OLD
```
    public void Jump() => sinceJumpKey = 0f;
```
NEW
```
    public void Jump()
    {
        if (!HasArmsFull) sinceJumpKey = 0f;
    }
```

OLD
```
        bool isSprinting = sprint && !isLow && steer.y > 0f;
```
NEW
```
        bool isSprinting = sprint && !isLow && !HasArmsFull && steer.y > 0f;
```

OLD
```
        return IsOpen(JumpHeight, JumpHeight + Physique.Tall) ? $"{Prompts.Key(Do.Jump)} Jump" : "";
```
NEW
```
        return !HasArmsFull && IsOpen(JumpHeight, JumpHeight + Physique.Tall) ? $"{Prompts.Key(Do.Jump)} Jump" : "";
```

## Assets/Scripts/Gait.cs

OLD
```
    public float CaseHigh;
```
NEW
```
    public float CaseHigh;
    // From 0 to 1: bent over something big in both arms.
    public float Load;
```

OLD
```
        Quaternion turn = Quaternion.Euler(Mathf.Lerp(lean, 24f, back) + Crouch * 32f +
```
NEW
```
        Quaternion turn = Quaternion.Euler(Mathf.Lerp(lean, 24f, back) + Crouch * 32f + Load * 13f +
```

OLD
```
 + 0.62f * Crouch) - dip - sag;
```
NEW
```
 + 0.62f * Crouch + 0.07f * Load) - dip - sag;
```

## Assets/Scripts/Hud.cs

OLD
```
    bool IsHolding => carrying != null && carrying.NameIn(carrying.InHand) != "";
```
NEW
```
    bool IsHolding => Bags.Now != null ? Bags.Now.IsHolding : carrying != null && carrying.NameIn(carrying.InHand) != "";
```

OLD
```
        To("hold: Throw it", Do.Put, () => IsHolding),
        new Lesson { Words = "Take it in your hand", Keys = () => Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot1 + Filled), IsUseful = () => carrying != null && !IsHolding && Filled >= 0 },
        To("Into the suitcase", Do.Case, () => IsHolding && carrying.HasCase),
```
NEW
```
        To("hold: Throw it", Do.Put, () => carrying != null && IsHolding),
        new Lesson { Words = "Take it in your hand", Keys = () => Prompts.Key(Keys.IsPad ? Do.NextPage : Do.Slot1 + Filled), IsUseful = () => !IsHolding && Filled >= 0 },
        To("Into the suitcase", Do.Case, () => carrying != null && IsHolding && carrying.HasCase),
```

OLD
```
    void ShowThings()
    {
```
NEW
```
    void ShowBags(Bags bags)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Cap = Keys.IsPad ? "" : Keys.Cap(Do.Slot1 + i);
            Good what = bags.InSlot(i);
            bool isHeld = bags.ChosenSlot == i;
            slots[i].Show(what == Good.None ? "" : Goods.Of(what).Name, () => LootInk.Draw(what), isHeld);
            slots[i].Place.gameObject.SetActive(true);
            slots[i].Place.anchoredPosition = At(i, 0) + Vector2.up * (isHeld ? Raised : 0f);
        }
        inCase.Show("", null, false);
    }

    void ShowThings()
    {
        if (Bags.Now != null)
        {
            ShowBags(Bags.Now);
            return;
        }
```

## Assets/Scripts/Keys.cs

OLD
```
        new Deed("Put down, throw", "Keyboard/g", "", "Gamepad/rightTrigger"),
```
NEW
```
        new Deed("Put down", "Keyboard/g", "", "Gamepad/rightTrigger"),
```

## Assets/Scripts/Hud.cs

OLD
```
    int Filled => System.Array.FindIndex(slots, s => s.Place.gameObject.activeSelf);
```
NEW
```
    int Filled => Bags.Now != null ? System.Array.FindIndex(new[] { 0, 1, 2 }, i => Bags.Now.InSlot(i) != Good.None) : System.Array.FindIndex(slots, s => s.Place.gameObject.activeSelf);
```
