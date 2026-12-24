# lamps: the high lamps of the hall reach less far, and one is gone

After all of parts3.txt, repair1, untie and polish.

Assets/Editor/HallPlaces.cs
OLD
```
                Glow("Wall light", parent, V(side * 12.4f, 2.2f, z), 5f, 5f, Candle);
```
NEW
```
                Glow("Wall light", parent, V(side * 12.4f, 2.2f, z), 4.5f, 5.2f, Candle);
```
OLD
```
            Glow("Wall light", parent, V(side * 4f, Upstairs + 2.2f, 26.3f), 5.5f, 6f, Candle);
            Glow("Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 9f, 22f, Amber);
```
NEW
```
            // On the left the lamp on the table shines for both.
            if (side > 0f) Glow("Wall light", parent, V(4f, Upstairs + 2.2f, 26.3f), 4.5f, 6.4f, Candle);
            Glow("Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 8f, 25f, Amber);
```
OLD
```
        Glow("Shelf light", parent, V(5.4f, 2.6f, 25.2f), 4f, 4f, Candle);
```
NEW
```
        Glow("Shelf light", parent, V(5.4f, 2.6f, 25.2f), 3.5f, 4.6f, Candle);
```
OLD
```
        Glow("Lamp light", parent, V(-2.75f, Upstairs + 1.15f, 26.2f), 5f, 6f, Candle);
```
NEW
```
        Glow("Lamp light", parent, V(-3.4f, Upstairs + 1.7f, 26.2f), 5f, 12f, Candle);
```
