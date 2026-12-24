# glue: goes in last, after doors2

## An opening door still shoved whoever has something big in his arms

`Embrace.Press` pushes him back at 3 m/s from everything before the thing, also from a leaf that opens or is open. Shut doors still stop it.

Assets/Scripts/Night/Embrace.cs
OLD
```
!(hits[i].collider is CharacterController)) room =
```
NEW
```
!(hits[i].collider is CharacterController) && !IsOpenLeaf(hits[i].collider)) room =
```
OLD
```
    void Press(Player who,
```
NEW
```
    // A door makes way by itself.
    static bool IsOpenLeaf(Collider solid)
    {
        Door door = solid.GetComponentInParent<Door>();
        return door != null && door.Now.IsOpen;
    }

    void Press(Player who,
```
