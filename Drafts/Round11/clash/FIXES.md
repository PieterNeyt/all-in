# Clash: faults that only come from the parts together. Last, after everything in parts2.txt.

## 1. The finished game comes back under CONTINUE (finale with the shop)
The end can wait up to 60 s for a friend who still sells in the bedroom. Night stops keeping the game at the end and GreatDoor drops it, but a basket that Gerald is still paying kept it again afterwards.

Assets/Scripts/Night/Shop.cs
OLD
```
            isTraded = false;
            NightSave.Keep(Night.Now.State);
```
NEW
```
            isTraded = false;
            if (!GreatDoor.IsEnd) NightSave.Keep(Night.Now.State);
```

## 2. A game kept by 0.6.0 has another "Said" (gerald3 with older games)
There it was a number (ShopState), here it is a list. Under its own name nothing old is read into it. The list was never kept before, so nothing is lost.

Assets/Scripts/Night/Shop.cs
OLD
```
    public List<int> Said = new List<int>();
```
NEW
```
    public List<int> Lines = new List<int>();
```
OLD
```
Told = talk.Told, Said = talk.Said });
```
NEW
```
Told = talk.Told, Lines = talk.Said });
```
OLD
```
(kept.Told, kept.Said);
```
NEW
```
(kept.Told, kept.Lines);
```
