# The new doors of the dining hall

## Assets/Editor/HallPlaces.cs
What burns behind the doors: one lamp for the window above them, one for the gap under them.

OLD
```
                // Beside the doors of the dining hall hang its own lanterns.
                if (side > 0f && z < 12f)
                {
                    Glow("Dining lantern", parent, V(12.3f, DiningPortal.LanternHigh, 8f + Mathf.Sign(z - 8f) * DiningPortal.LanternX), 8f, 13f, Amber);
                    continue;
                }
```
NEW
```
                // Beside the doors of the dining hall it stays dark: they have a light of their own.
                if (side > 0f && z < 12f) continue;
```

## Assets/Editor/HallPlaces.cs


OLD
```
        Put("Dining doors", V(13f, 0f, 8f), 90f).name = DiningDoors.Name;
```
NEW
```
        Put("Dining doors", V(13f, 0f, 8f), 90f).name = DiningDoors.Name;
        Glow("Dining light", parent, V(12f, 3.9f, 8f), 5f, 1.4f, Ember);
        Glow("Dining light", parent, V(12.3f, 0.25f, 8f), 5f, 1f, Ember);
```

## Assets/Editor/HallScene.cs


OLD
```
l.name != "Dining lantern" &&
```
NEW
```
l.name != "Dining light" &&
```

## Assets/Editor/HallScene.cs


OLD
```
        doors.Flames = All(dining, n => n == "Candle");
        doors.Lanterns = doors.Flames.Select(f => lamps.Where(l => l.name == "Dining lantern").OrderBy(l => (l.transform.position - f.position).sqrMagnitude).First()).ToArray();
        (doors.Waiting, doors.Served) = (All(dining, n => n == "Light waiting")[0].gameObject, All(dining, n => n == "Light served")[0].gameObject);
```
NEW
```
        Transform Of(string name) => All(dining, n => n == name)[0];
        doors.Lamps = lamps.Where(l => l.name == "Dining light").ToArray();
        (doors.Waiting, doors.Served) = (Of("Light waiting").gameObject, Of("Light served").gameObject);
        (doors.Gap, doors.Seam, doors.Leaf) = (Of("Gap").gameObject, Of("Seam").gameObject, Of("Leaf L"));
        doors.Feet = All(dining, n => n == "Feet");
```

## Assets/Editor/Trailer/TrailerSet.cs


OLD
```
        foreach (DiningDoors doors in All<DiningDoors>())
        {
            doors.Waiting.SetActive(true);
            doors.Served.SetActive(false);
        }
```
NEW
```
        foreach (DiningDoors doors in All<DiningDoors>()) doors.Show(false);
```

