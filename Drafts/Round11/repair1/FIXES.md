# repair1

After all of parts3.txt. Code only: nothing has to be made again.

## 1. He lies on the floor after a broom or a rope

Hunter tilts him, but the gait (after it in the frame) put him upright again, so he stood still for 2 or 5 seconds.

Assets/Scripts/Night/DemonGait.cs
OLD
```
        Vector3 place = walker.transform.position;
        float ahead = walker.transform.eulerAngles.y;
```
NEW
```
        Vector3 place = walker.transform.position;
        Quaternion tilted = walker.transform.rotation;
        float ahead = walker.transform.eulerAngles.y;
```
OLD
```
        for (int i = 0; i < 2; i++) Hand(i, heading, place, arm, danger, wild, four, mood);
    }
```
NEW
```
        for (int i = 0; i < 2; i++) Hand(i, heading, place, arm, danger, wild, four, mood);
        walker.transform.rotation = tilted;
    }
```
