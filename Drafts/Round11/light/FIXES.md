# light: changes to existing files

## Assets/Editor/Models/Sculpt.cs
Small things that are built once and then lie in one mesh with others, each at its own place.

OLD
```
    public int Count => points.Count;
```
NEW
```
    // Everything from this point on goes to another place.
    public void Move(int from, Vector3 place, Quaternion turn, float size)
    {
        for (int i = from; i < points.Count; i++) (points[i], normals[i]) = (place + turn * (points[i] * size), turn * normals[i]);
    }

    public int Count => points.Count;
```
