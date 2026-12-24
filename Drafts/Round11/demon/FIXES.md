# Demon: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round11/demon/FIXES.md`

## Assets/Editor/Models/Host.cs

The demon starts as his face, so it asks for the same shapes. The host himself does not change.

OLD
```
    static Volume Shape()
```
NEW
```
    public static Volume Shape()
```

OLD
```
    static void Head(Model model, Transform joint)
    {
        Volume own = Shape(), mask = Shape();
        mask.Limb(V(0f, 0.212f, 0.11f), V(0f, 0.14f, 0.142f), 0.0095f, 0.015f, 0.012f);
        foreach (float side in Sides)
        {
            own.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.04f, 0.036f, 0.04f), 0.012f);
            own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
            own.CarveBall(V(side * 0.128f, 0.178f, -0.002f), V(0.008f, 0.026f, 0.014f), 0.006f, Quaternion.Euler(0f, side * 28f, side * -8f));
```
NEW
```
    public static Volume HairShape() => new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).Fold(p => 0.003f * (0.5f - Needle.Round(p.x * 210f + p.z * 25f))).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f);

    public static Volume MaskShape() => MaskShape(out _);

    static Volume MaskShape(out Vector3[][] slots)
    {
        Volume mask = Shape();
        mask.Limb(V(0f, 0.212f, 0.11f), V(0f, 0.14f, 0.142f), 0.0095f, 0.015f, 0.012f);
        foreach (float side in Sides)
        {
```

OLD
```
        var slots = new Vector3[2][];
        for (int k = 0; k < 2; k++)
```
NEW
```
        slots = new Vector3[2][];
        for (int k = 0; k < 2; k++)
```

OLD
```
        mask.Cut(V(0f, 0.15f, 0.022f), V(0f, 0.16f, -1f), 0.003f);

        var skin
```
NEW
```
        return mask.Cut(V(0f, 0.15f, 0.022f), V(0f, 0.16f, -1f), 0.003f);
    }

    static void Head(Model model, Transform joint)
    {
        Volume own = Shape(), mask = MaskShape(out Vector3[][] slots);
        foreach (float side in Sides)
        {
            own.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.04f, 0.036f, 0.04f), 0.012f);
            own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
            own.CarveBall(V(side * 0.128f, 0.178f, -0.002f), V(0.008f, 0.026f, 0.014f), 0.006f, Quaternion.Euler(0f, side * 28f, side * -8f));
        }

        var skin
```

OLD
```
        new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).Fold(p => 0.003f * (0.5f - Needle.Round(p.x * 210f + p.z * 25f))).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f).Dress(skin, Hair, Fine);
```
NEW
```
        HairShape().Dress(skin, Hair, Fine);
```

## Assets/Editor/Models/Sculpt.cs

For what changes shape: the side of a triangle may not depend on how one of the shapes happens to be folded.

OLD
```
    // For leaves and grass, which are thinner than anything.
```
NEW
```
    // As it is told, also when there is nothing of it to see yet.
    public void Exactly(int a, int b, int c) => triangles.AddRange(new[] { a, b, c });

    // For leaves and grass, which are thinner than anything.
```
