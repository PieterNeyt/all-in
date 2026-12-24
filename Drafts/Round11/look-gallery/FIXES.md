# look-gallery: changes to existing files (made by Check/fixes.mjs)

New files: `Assets/Editor/Models/Dragged.cs`, `DiningHallDread.cs`, `PortraitGalleryDread.cs`.

## Assets/Editor/Models/PortraitGallery.cs
OLD
```
public static class PortraitGallery
```
NEW
```
public static partial class PortraitGallery
```
OLD
```
        Bay(right, 0f, ("Portrait gallery empty frame", 0f, 0f), (Sitter + 6, -1.32f, 2.45f), (Sitter + 10, 1.36f, 2.6f), (Painting + 3, -1.32f, 1.53f), (Painting + 4, 1.32f, 1.53f), (Painting + 2, -1.4f, 4.1f), (Sitter + 4, 1.3f, 4.35f), (Painting + 1, 0f, 4.75f));
```
NEW
```
        Bay(right, 0f, ("Portrait gallery empty frame", 0f, 0f), (Sitter + 6, -1.32f, 2.45f), (Sitter + 10, 1.36f, 2.6f), (Nearer + 2, -1.32f, 1.53f), (Painting + 4, 1.32f, 1.53f), (Nearer + 1, -1.4f, 4.1f), (Sitter + 4, 1.3f, 4.35f), (Painting + 1, 0f, 4.75f));
```
OLD
```
        Bay(right, 3.82f, (Sitter + 9, -0.68f, 2.2f), (Sitter + 7, 0.72f, 2.05f), (Painting + 1, 0.65f, 3.35f), (Sitter + 8, -0.85f, 3.85f), (Sitter + 3, 0.6f, 4.75f), (Painting + 4, -0.6f, 5.05f));
```
NEW
```
        Bay(right, 3.82f, (Sitter + 9, -0.68f, 2.2f), (Sitter + 7, 0.72f, 2.05f), (Turned + 2, 0.65f, 3.35f), (Sitter + 8, -0.85f, 3.85f), (Sitter + 3, 0.6f, 4.75f), (Painting + 4, -0.6f, 5.05f));
```
OLD
```
        Bay(right, -3.82f, (Sitter + 5, 0.6f, 2.35f), (Sitter + 2, -0.8f, 2.05f), (Painting + 2, -0.95f, 3.65f), (Sitter + 1, 0.66f, 4.55f), (Painting + 1, -0.7f, 4.95f));
```
NEW
```
        Bay(right, -3.82f, (Sitter + 5, 0.6f, 2.35f), (Sitter + 2, -0.8f, 2.05f), (Painting + 2, -0.95f, 3.65f), (Sitter + 1, 0.66f, 4.55f));
```
OLD
```
        Bay(right, 7.27f, (Sitter + 1, 0.65f, 2.15f), (Sitter + 6, -0.75f, 2.1f), (Painting + 5, 0f, 3.6f), (Sitter + 4, -0.85f, 4.85f), (Painting + 3, 0f, 4.75f), (Sitter + 10, 0.86f, 4.85f));
```
NEW
```
        Bay(right, 7.27f, (Sitter + 1, 0.65f, 2.15f), (Scratched + 1, -0.75f, 2.1f), (Painting + 5, 0f, 3.6f), (Sitter + 4, -0.85f, 4.85f), (Painting + 3, 0f, 4.75f), (Sitter + 10, 0.86f, 4.85f));
```
OLD
```
        Bay(right, -7.27f, (Sitter + 3, -0.7f, 2.1f), (Sitter + 8, 0.72f, 1.95f), (Painting + 3, 0.72f, 3.1f), (Sitter + 7, 0.6f, 4.4f), (Painting + 4, -0.75f, 3.5f), (Painting + 1, -0.7f, 4.7f));
```
NEW
```
        Bay(right, -7.27f, (Sitter + 3, -0.7f, 2.1f), (Sitter + 8, 0.72f, 1.95f), (Painting + 3, 0.72f, 3.1f), (Turned + 1, 0.6f, 4.4f), (Painting + 4, -0.75f, 3.5f));
```
OLD
```
        Bay(left, -3.82f, (Sitter + 10, 0.75f, 2.05f), (Painting + 2, -0.9f, 2.1f), (Painting + 1, 0.68f, 3.4f), (Sitter + 9, -0.71f, 4f), (Sitter + 8, 0.75f, 4.7f), (Painting + 3, -0.1f, 2.2f));
```
NEW
```
        Bay(left, -3.82f, (Sitter + 10, 0.75f, 2.05f), (Painting + 2, -0.9f, 2.1f), (Turned + 2, 0.68f, 3.4f), (Sitter + 9, -0.71f, 4f), (Sitter + 8, 0.75f, 4.7f), (Painting + 3, -0.1f, 2.2f));
```
OLD
```
        Bay(left, -7.27f, (Sitter + 7, 0.72f, 2.1f), (Sitter + 6, -0.75f, 2.1f), (Painting + 5, 0f, 3.65f), (Sitter + 2, 0.88f, 4.9f), (Painting + 3, 0f, 4.85f), (Sitter + 4, -0.84f, 4.9f));
```
NEW
```
        Bay(left, -7.27f, (Sitter + 7, 0.72f, 2.1f), (Scratched + 2, -0.75f, 2.1f), (Painting + 5, 0f, 3.65f), (Sitter + 2, 0.88f, 4.9f), (Painting + 3, 0f, 4.85f), (Turned + 1, -0.84f, 4.9f));
```
OLD
```
        Bay(left, 7.27f, (Sitter + 8, -0.8f, 2.05f), (Sitter + 3, 0.6f, 2.15f), (Painting + 3, -0.8f, 3.25f), (Painting + 2, 0.98f, 4f), (Sitter + 1, -0.65f, 4.75f), (Painting + 4, 0.25f, 3.56f));
```
NEW
```
        Bay(left, 7.27f, (Sitter + 8, -0.8f, 2.05f), (Sitter + 3, 0.6f, 2.15f), (Painting + 2, 0.98f, 4f), (Sitter + 1, -0.65f, 4.75f), (Painting + 4, 0.25f, 3.56f));
```
OLD
```
        foreach (float end in Sides) spots.Add(EndWall(end).Spot("Portrait gallery supper", 0f, 5.05f, 0.03f));
```
NEW
```
        foreach (float end in Sides) spots.Add(EndWall(end).Spot(end < 0f ? "Portrait gallery supper" : "Portrait gallery supper over", 0f, 5.05f, 0.03f));
```
OLD
```
        Behind(panels);
```
NEW
```
        Behind(panels);
        Marks(panels);
```
OLD
```
    public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet(), Hideouts.MatModel("Portrait gallery bench cloth", Linen.Times(0.6f)), Hideouts.MatModel("Portrait gallery flap", Paint.Of("#33100f", 0.03f).With(Pattern.Cloth, "#150506", 1f)) }).ToArray();
```
NEW
```
    public static GameObject[] Things() => Sitters().Concat(Paintings()).Concat(Dread()).Concat(new[] { Supper(), EmptyFrame(), Bench(), Easel(), Carpet(), Hideouts.MatModel("Portrait gallery bench cloth", Linen.Times(0.6f)), Hideouts.MatModel("Portrait gallery flap", Paint.Of("#33100f", 0.03f).With(Pattern.Cloth, "#150506", 1f)) }).ToArray();
```

## Assets/Editor/Models/DiningHall.cs
OLD
```
        foreach ((int frame, float side) in new[] { (0, 1f), (1, -1f), (2, 1f), (3, -1f), (4, 1f), (5, -1f) }) yield return At("Dining hall cobweb", side * PostX, HammerHigh, Frames[frame], side > 0f ? 180f : 0f);
```
NEW
```
        foreach ((int frame, float side) in new[] { (0, 1f), (1, -1f), (2, 1f), (3, -1f), (4, 1f), (5, -1f) }) yield return At("Dining hall cobweb", side * PostX, HammerHigh, Frames[frame], side > 0f ? 180f : 0f);
        foreach (RoomPlan.Spot spot in Hanging()) yield return spot;
```
OLD
```
        model.Part("Dirt", null, Vector3.zero, Dirt());
```
NEW
```
        model.Part("Dirt", null, Vector3.zero, Dirt());
        model.Part("Rug", null, Vector3.zero, Carpet());
```
OLD
```
        for (int i = 0; i < Chairs; i++) things.Add(LitSign(i));
```
NEW
```
        for (int i = 0; i < Chairs; i++) things.Add(LitSign(i));
        things.AddRange(Dread());
```
OLD
```
            s.Tube(Brass, new[] { f.At(from.x, from.y - seat), f.At(from.x + way.x * reach * 0.5f, from.y - seat + way.y * reach * 0.5f), f.At(from.x + way.x * reach, from.y - seat + way.y * reach) }, k => Mathf.Lerp(0.03f, 0.004f, k), 8);
```
NEW
```
            s.Tube(Brass, new[] { f.At(from.x, from.y - seat), f.At(from.x + way.x * reach * 0.5f, from.y - seat + way.y * reach * 0.5f), f.At(from.x + way.x * reach, from.y - seat + way.y * reach) }, k => Mathf.Lerp(0.03f, 0.004f, k), 8);
            RayCandle(model, s, f.At(from.x + way.x * reach, from.y - seat + way.y * reach));
```

## Assets/Editor/Models/DiningHallNight.cs
OLD
```
        for (int i = 0; i < 5; i++) Filth.Nails(s, top, (i % 2 == 0 ? 0.62f : -0.62f), -5.2f + i * 2.9f, 0.0015f, 0.5f, i % 2 == 0 ? 0.9f : -0.9f, false);
```
NEW
```
        for (int i = 0; i < 5; i++) Filth.Nails(s, top, (i % 2 == 0 ? 0.62f : -0.62f), -5.2f + i * 2.9f, 0.0015f, 0.5f, i % 2 == 0 ? 0.9f : -0.9f, false);
        PulledOff(s, top);
```
OLD
```
        Color dull = Filth.Dull(color, 0.45f, 0.8f);
```
NEW
```
        Color dull = Filth.Dull(color, 0.45f, way.y > 0.7f && at.y < 0.01f ? 0.8f * Trodden(at) : 0.8f);
```
