# Speed
## 1. The pace in the test says how many rooms were drawn
He looks around beside the door that he came through, and that one is still open. No change to the game itself.

## Assets/Scripts/Night/NightHands.cs

OLD
```
        return $"{fps:0} fps, worst frame {worst * 1000f:0} ms";
```
NEW
```
        return $"{fps:0} fps, worst frame {worst * 1000f:0} ms, {House.Now.Rooms.Count(r => r != null && r.IsShown)} rooms drawn";
```
