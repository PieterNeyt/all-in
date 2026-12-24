# Triangles: changes to existing files

New file: `Assets/Editor/Models/Slim.cs`. Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/triangles/FIXES.md`

## Assets/Editor/Models/Model.cs

OLD
```
    const int WorthLods = 600, Lods = 3;
    const float SmallestShadow = 0.05f;
```
NEW
```
    const float SmallestShadow = 0.05f;
```
OLD
```
    public readonly GameObject Root;
```
NEW
```
    // How many times the usual number of triangles a face may have: everybody looks at it from close by.
    const float FaceWorth = 2f;

    public readonly GameObject Root;
```
OLD
```
        Mesh mesh = sculpt.ToMesh(name);
        if (ForBake && !Unwrapping
```
NEW
```
        if (!ForFilm) Sculpt.Lighten(1f, sculpt);
        Mesh mesh = sculpt.ToMesh(name);
        if (ForBake && !Unwrapping
```
OLD
```
        if (!ForFilm && mesh.GetIndexCount(0) / 3 > WorthLods) MeshLodUtility.GenerateMeshLods(mesh, Lods);
```
NEW
```
        if (!ForFilm) Slim.Levels(mesh);
```
OLD
```
        // A closed mouth has no surface, so the triangles come from the widest one.
        Mesh mesh = fullest.ToMesh(name);
        mesh.SetVertices(rest.Points);
        foreach ((string shapeName, Sculpt shape) in shapes)
        {
            if (shape.Count != rest.Count) throw new InvalidOperationException($"{name}: {shapeName} has {shape.Count} points instead of {rest.Count}.");
```
NEW
```
        foreach ((string shapeName, Sculpt shape) in shapes)
            if (shape.Count != rest.Count) throw new InvalidOperationException($"{name}: {shapeName} has {shape.Count} points instead of {rest.Count}.");
        // Without shapes the maker has stages of its own (the demon), which would no longer have the same points.
        bool isLighter = !ForFilm && shapes.Length > 0;
        if (isLighter) Sculpt.Lighten(FaceWorth, shapes.Select(s => s.shape).Prepend(rest).Prepend(fullest).Distinct().ToArray());
        // A closed mouth has no surface, so the triangles come from the widest one.
        Mesh mesh = fullest.ToMesh(name);
        if (isLighter) Slim.Levels(mesh, FaceWorth, shapes.Select(s => s.shape.Points.ToArray()).Prepend(rest.Points.ToArray()).ToArray());
        mesh.SetVertices(rest.Points);
        foreach ((string shapeName, Sculpt shape) in shapes)
        {
```

## Assets/Editor/Models/Sculpt.cs

OLD
```
    // The same thing, but the first points have moved.
```
NEW
```
    // Takes out every triangle that nobody would miss. The first one has the triangles, the others are the same thing in another shape.
    public static void Lighten(float worth, params Sculpt[] poses)
    {
        Sculpt first = poses[0];
        Vector3 low = first.points[0], high = low;
        foreach (Vector3 point in first.points) (low, high) = (Vector3.Min(low, point), Vector3.Max(high, point));
        float size = (high - low).magnitude, fine = Slim.Fine(size) / worth;
        int budget = Mathf.RoundToInt(Slim.Budget(size) * worth);
        // What changes shape brings its own soft normals.
        if (poses.Length == 1)
        {
            Vector3[] soft = Slim.Soften(first.points.ToArray(), first.normals.ToArray(), first.triangles);
            first.normals.Clear();
            first.normals.AddRange(soft);
        }
        var slim = new Slim(Array.ConvertAll(poses, p => p.points.ToArray()), first.normals.ToArray(), new[] { first.colors.ConvertAll(c => (Vector4)c).ToArray(), first.surfaces.ToArray(), first.seconds.ToArray() }, first.triangles);
        slim.To(fine);
        // Too much for its size: then the surface may move a little further, in a hall more than on a lamp.
        slim.To(Mathf.Clamp(0.0015f * size / worth, fine, fine * 4f), budget);

        int[] left = slim.Triangles(), place = new int[first.points.Count];
        var kept = new List<int>();
        foreach (int i in left) place[i] = 1;
        for (int i = 0; i < place.Length; i++)
        {
            if (place[i] == 0) continue;
            place[i] = kept.Count;
            kept.Add(i);
        }
        first.triangles.Clear();
        foreach (int i in left) first.triangles.Add(place[i]);
        void Keep<T>(List<T> all)
        {
            if (all.Count == 0) return;
            T[] some = kept.ConvertAll(i => all[i]).ToArray();
            all.Clear();
            all.AddRange(some);
        }
        foreach (Sculpt pose in poses)
        {
            Keep(pose.points);
            Keep(pose.normals);
            Keep(pose.colors);
            Keep(pose.surfaces);
            Keep(pose.seconds);
        }
    }

    // The same thing, but the first points have moved.
```

## Assets/Editor/Models/HallFurniture.cs

OLD
```
        s.Sheet(Web, (t, c) =>
        {
            float angle = c * 2f * Mathf.PI;
            Vector3 outward = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            return (Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)) + outward * thick, outward);
        }, pieces + 1, 4);
```
NEW
```
        // A flat ribbon that turns a quarter on its way, so that it never quite disappears from the side.
        int last = -1;
        for (int i = 0; i <= pieces; i++)
        {
            float t = i / (float)pieces, angle = t * Mathf.PI / 2f;
            Vector3 middle = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)), across = (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * (thick * 1.3f), normal = Vector3.Cross(across, along).normalized;
            int next = s.Add(middle - across, normal, Web);
            s.Add(middle + across, normal, Web);
            if (last >= 0)
            {
                s.BothSides(last, last + 1, next + 1);
                s.BothSides(last, next + 1, next);
            }
            last = next;
        }
```

## Assets/Editor/Models/HallDecay.cs

OLD
```
HallFurniture.Thread(s, hub, anchor, sag * 0.6f, thick * 1.3f, 12);
```
NEW
```
HallFurniture.Thread(s, hub, anchor, sag * 0.6f, thick * 1.3f, 5);
```
OLD
```
(1f + 0.6f * Mathf.Sin(i * 2.3f + ring * 1.7f)), thick, 6);
```
NEW
```
(1f + 0.6f * Mathf.Sin(i * 2.3f + ring * 1.7f)), thick, 2);
```
OLD
```
        Orb(s, hub, large, 17, 0.05f, 0.0012f, (spoke, ring) => (spoke * 7 + ring * 5) % 23 == 0 || (spoke == 13 || spoke == 14) && ring > 10 || spoke == 4 && ring > 13);
        Orb(s, V(0.15f, -0.17f, 0.14f), Around(0.62f), 11, 0.025f, 0.001f, (spoke, ring) => (spoke * 5 + ring * 3) % 13 == 0 || spoke == 8 && ring > 6);
```
NEW
```
        Orb(s, hub, large, 12, 0.05f, 0.0014f, (spoke, ring) => (spoke * 7 + ring * 5) % 23 == 0 || (spoke == 13 || spoke == 14) && ring > 7 || spoke == 4 && ring > 9);
        Orb(s, V(0.15f, -0.17f, 0.14f), Around(0.62f), 7, 0.025f, 0.0012f, (spoke, ring) => (spoke * 5 + ring * 3) % 13 == 0 || spoke == 8 && ring > 4);
```
OLD
```
0.05f + 0.015f * (i % 4), 0.0009f, 10);
```
NEW
```
0.05f + 0.015f * (i % 4), 0.0009f, 4);
```
OLD
```
        Orb(s, hub, anchors, 23, 0.045f, 0.0012f, (spoke, ring) => (spoke == 12 || spoke == 13) && ring > 9 || spoke == 14 && ring > 16 || spoke == 11 && ring > 19 || (spoke * 7 + ring * 3) % 29 == 0);
```
NEW
```
        Orb(s, hub, anchors, 15, 0.045f, 0.0014f, (spoke, ring) => (spoke == 12 || spoke == 13) && ring > 6 || spoke == 14 && ring > 10 || spoke == 11 && ring > 12 || (spoke * 7 + ring * 3) % 29 == 0);
```
OLD
```
        for (int i = 0; i < 60; i++)
        {
            for (int k = 0; k < 16; k++) HallFurniture.Thread(s, Hang(i, k / 16f), Hang(i, (k + 1f) / 16f), 0f, i % 4 == 0 ? 0.0016f : 0.0011f, 1);
            for (int k = 0; k < 3; k++) HallFurniture.Thread(s, Hang(i, 0.15f + 0.2f * k), Hang(i + 3, 0.22f + 0.2f * k), 0.04f + 0.02f * k, 0.0009f, 8);
```
NEW
```
        for (int i = 0; i < 45; i++)
        {
            for (int k = 0; k < 5; k++) HallFurniture.Thread(s, Hang(i, k / 5f), Hang(i, (k + 1f) / 5f), 0f, i % 4 == 0 ? 0.0017f : 0.0013f, 1);
            for (int k = 0; k < 2; k++) HallFurniture.Thread(s, Hang(i, 0.15f + 0.3f * k), Hang(i + 3, 0.22f + 0.3f * k), 0.04f + 0.03f * k, 0.0011f, 3);
```

## Assets/Editor/Models/Stonework.cs

OLD
```
        Vector2[] half = Inset(shape, bevel * 0.3f), front = Inset(shape, bevel);
        if (filled < d1 - bevel) Ring(shape, d0, shape, d1 - bevel, 1f);
        Ring(shape, d1 - bevel, half, d1 - bevel * 0.3f, 1f);
        Ring(half, d1 - bevel * 0.3f, front, d1, edge);
```
NEW
```
        Vector2[] front = Inset(shape, bevel);
        // One slope is enough, its normals make it round. A side of its own only where it sticks out.
        float low = Mathf.Max(d0, Mathf.Min(filled, d1 - bevel));
        if (d1 - bevel - low > 0.012f) Ring(shape, low, shape, low = d1 - bevel, 1f);
        Ring(shape, low, front, d1, edge);
```
OLD
```
        void Ring(Vector2[] outer, float low, Vector2[] inner, float high, float light)
```
NEW
```
        if (bevel == 0f)
        {
            Vector2 heart = shape.Aggregate(H(0f, 0f), (sum, p) => sum + p * (1f / shape.Length));
            int[] corners = shape.Select(p =>
            {
                Vector2 away = (p - heart).normalized * 0.45f;
                return s.Add(f.At(p.x, p.y, d1), (f.Out + f.Right * away.x + f.Up * away.y).normalized, paint(f.At(p.x, p.y, d1)));
            }).ToArray();
            bool isTurned = Vector3.Dot(Vector3.Cross(f.At(shape[1].x, shape[1].y) - f.At(shape[0].x, shape[0].y), f.At(shape[2].x, shape[2].y) - f.At(shape[0].x, shape[0].y)), f.Out) < 0f;
            for (int i = 1; i < corners.Length - 1; i++) s.Triangle(corners[0], corners[isTurned ? i + 1 : i], corners[isTurned ? i : i + 1]);
            return;
        }
        void Ring(Vector2[] outer, float low, Vector2[] inner, float high, float light)
```
OLD
```
            Laid(s, own, f, u, next, low, high, JointDeep, d, 0f, 0.022f, used,
```
NEW
```
            // Where nobody comes close the light makes the round edge alone.
            Laid(s, own, f, u, next, low, high, JointDeep, d, 0f, isUpright && low > 3.4f ? 0f : 0.022f, used,
```

## Assets/Editor/Models/MeshPile.cs

OLD
```
    const int WorthLods = 600, Lods = 3;

```
NEW
```
```
OLD
```
        if (Triangles > WorthLods) MeshLodUtility.GenerateMeshLods(mesh, Lods);
```
NEW
```
        Slim.Levels(mesh);
```

## Assets/Editor/CheapShadows.cs

OLD
```
            shadow.forceMeshLod = (short)(mesh.lodCount - 1);
            after += mesh.GetIndexCount(0, mesh.lodCount - 1) / 3;
```
NEW
```
            shadow.forceMeshLod = (short)Slim.ShadowLevel(mesh);
            after += mesh.GetIndexCount(0, Slim.ShadowLevel(mesh)) / 3;
```
