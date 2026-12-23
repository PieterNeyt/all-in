## Assets/Scripts/GuidePaper.cs
OLD
```
    const float Wide = 860f, High = 500f, Up = 66f, Below = 640f,
```
NEW
```
    const float Wide = 860f, High = 500f, Up = 52f, Below = 720f, Near = 1.22f,
```
OLD
```
        sheet.SetParent(canvas.transform, false);
```
NEW
```
        sheet.SetParent(canvas.transform, false);
        sheet.localScale = Vector3.one * Near;
```
OLD
```
            Paper.Write(plan, GuideRules.OnPlan(room, look), 13, at,
```
NEW
```
            // Beside the first room of the ring.
            if (look == RoomLook.Dining) at.x -= 10f;
            Paper.Write(plan, GuideRules.OnPlan(room, look), 13, at,
```
