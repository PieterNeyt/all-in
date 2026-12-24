# light-rooms: changes to existing files (made by Check/blocks.mjs from Check/changes.txt)

New file: `Assets/Editor/Models/Spare.cs`.

## Assets/Editor/Models/Model.cs
OLD
```
    // The same part once more, with the same mesh.
```
NEW
```
    // A large part in pieces of a few metres, all with its name: what stands behind you is not drawn, not even in every side of a shadow, and what is far away gets simple.
    public Transform Spread(string name, Transform parent, Vector3 place, Sculpt sculpt, Quaternion? turn = null)
    {
        if (ForFilm) return Part(name, parent, place, sculpt, turn);
        Sculpt.Lighten(1f, sculpt);
        Transform first = null;
        foreach (Sculpt piece in sculpt.Apart(8f)) first = first == null ? Part(name, parent, place, piece, turn) : Part(name, first, Vector3.zero, piece).parent;
        return first;
    }

    // The same part once more, with the same mesh.
```

## Assets/Editor/Models/Sculpt.cs
OLD
```
    // Takes out every triangle that nobody would miss.
```
NEW
```
    // By squares of the floor of about this size. What hangs together stays together, so no slit can open.
    public IEnumerable<Sculpt> Apart(float square)
    {
        Vector3 low = points[0], high = low;
        foreach (Vector3 point in points) (low, high) = (Vector3.Min(low, point), Vector3.Max(high, point));
        int wide = Mathf.Max(1, Mathf.RoundToInt((high.x - low.x) / square)), deep = Mathf.Max(1, Mathf.RoundToInt((high.z - low.z) / square));
        var root = new int[points.Count];
        var spots = new Dictionary<Vector3Int, int>();
        int Root(int p) { while (root[p] != p) p = root[p] = root[root[p]]; return p; }
        for (int i = 0; i < root.Length; i++)
        {
            Vector3Int spot = Vector3Int.RoundToInt(points[i] * 5000f);
            if (!spots.TryGetValue(spot, out root[i])) spots[spot] = root[i] = i;
        }
        for (int t = 0; t < triangles.Count; t += 3) root[Root(triangles[t])] = root[Root(triangles[t + 1])] = Root(triangles[t + 2]);
        var boxes = new Dictionary<int, (Vector3 low, Vector3 high)>();
        for (int i = 0; i < root.Length; i++) boxes[Root(i)] = boxes.TryGetValue(Root(i), out var box) ? (Vector3.Min(box.low, points[i]), Vector3.Max(box.high, points[i])) : (points[i], points[i]);
        var pieces = new SortedDictionary<int, Sculpt>();
        var place = new Dictionary<int, int>();
        foreach (int corner in triangles)
        {
            var box = boxes[Root(corner)];
            Vector3 middle = (box.low + box.high) / 2f - low;
            int own = Mathf.Min((int)(middle.x / (high.x - low.x) * wide), wide - 1) * deep + Mathf.Min((int)(middle.z / (high.z - low.z) * deep), deep - 1);
            if (!pieces.TryGetValue(own, out Sculpt piece)) pieces[own] = piece = new Sculpt();
            if (!place.TryGetValue(corner, out int at))
            {
                place[corner] = at = piece.Count;
                piece.points.Add(points[corner]);
                piece.normals.Add(normals[corner]);
                piece.colors.Add(colors[corner]);
                piece.surfaces.Add(surfaces[corner]);
                piece.seconds.Add(seconds[corner]);
            }
            piece.triangles.Add(at);
        }
        return pieces.Values;
    }

    // Takes out every triangle that nobody would miss.
```

## Assets/Editor/Models/Stonework.cs
OLD
```
                Vector2[] shape = { H(a, low), H(b, low), H(b, high), H(a, high) }, front = Inset(shape, 0.007f);
                for (int k = 0; k < 4; k++)
                {
                    int next = (k + 1) % 4;
                    Flat(s, brick, f.Right * away[k].x + f.Up * away[k].y + f.Out * 0.5f, f.At(shape[k].x, shape[k].y, -0.021f), f.At(shape[next].x, shape[next].y, -0.021f), f.At(front[next].x, front[next].y, d), f.At(front[k].x, front[k].y, d));
                }
                Flat(s, brick, f.Out, front.Select(p => f.At(p.x, p.y, d)).ToArray());
```
NEW
```
                Spare.Tile(s, brick, f.Out, 0.12f, f.At(a, low, d), f.At(b, low, d), f.At(b, high, d), f.At(a, high, d));
```
OLD
```
        const float gap = 0.006f;
        Vector2[] away = { H(0f, -1f), H(1f, 0f), H(0f, 1f), H(-1f, 0f) };
```
NEW
```
        const float gap = 0.006f;
```
OLD
```
            s.Box(paint.Times(R(0.86f, 1.08f) * Mathf.Lerp(1.05f, 0.88f, worn)), at,
```
NEW
```
            Spare.Block(s, paint.Times(R(0.86f, 1.08f) * Mathf.Lerp(1.05f, 0.88f, worn)), at,
```
OLD
```
Quaternion.LookRotation(along, inward(i)) * Quaternion.Euler(0f, 0f, 3f * (Own(at, 4) - 0.5f)), 1);
```
NEW
```
Quaternion.LookRotation(along, inward(i)) * Quaternion.Euler(0f, 0f, 3f * (Own(at, 4) - 0.5f)));
```

## Assets/Editor/Models/Corridors.cs
OLD
```
            s.Box(Bone.Times(R(0.86f, 1.06f)), middle,
```
NEW
```
            Spare.Block(s, Bone.Times(R(0.86f, 1.06f)), middle,
```
OLD
```
Quaternion.LookRotation(along, heart - middle) * Quaternion.Euler(0f, 0f, R(-2f, 2f)), 2);
```
NEW
```
Quaternion.LookRotation(along, heart - middle) * Quaternion.Euler(0f, 0f, R(-2f, 2f)));
```
OLD
```
        ArchedFilth(walls);
        model.Part("Walls",
```
NEW
```
        ArchedFilth(walls);
        model.Spread("Walls",
```
OLD
```
            model.Part(half == 0 ? "Arches 1" : "Arches 2",
```
NEW
```
            model.Spread(half == 0 ? "Arches 1" : "Arches 2",
```

## Assets/Editor/Models/BathHouse.cs
OLD
```
        model.Part("Pipes", null, Vector3.zero, Pipes());
```
NEW
```
        model.Part("Pipes", null, Vector3.zero, Spare.Rough(Pipes()));
```
OLD
```
                    if (Area(piece) > 0.0006f) Plate(s, paint, Ground, piece, -0.014f, high, 0.006f);
```
NEW
```
                    if (Area(piece) > 0.0006f) Spare.Tile(s, paint, Vector3.up, 0.08f, piece.Select(p => V(p.x, high, p.y)).ToArray());
```
OLD
```
                Plate(s, paint.Times(R(0.82f, 1.1f)), Ground, tile, -BathDeep, -BathDeep + R(0.017f, 0.021f), 0.006f);
```
NEW
```
                Paint own = paint.Times(R(0.82f, 1.1f));
                float high = -BathDeep + R(0.017f, 0.021f);
                Spare.Tile(s, own, Vector3.up, 0.1f, tile.Select(p => V(p.x, high, p.y)).ToArray());
```
OLD
```
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Tiles", null, Vector3.zero, WallTiles());
        model.Part("Vault", null, Vector3.zero, Vault());
        model.Part("Bath", null, Vector3.zero, Bath());
```
NEW
```
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Tiles", null, Vector3.zero, WallTiles());
        model.Spread("Vault", null, Vector3.zero, Spare.Rough(Vault()));
        model.Spread("Bath", null, Vector3.zero, Bath());
```
OLD
```
                    if (p.width > 0.025f && p.height > 0.02f) Slab(s, own, f, p.xMin, p.xMax, p.yMin, p.yMax, 0f, lift, 0.008f);
```
NEW
```
                    if (p.width > 0.025f && p.height > 0.02f) Spare.Glazed(s, own, f.Out, 0.009f, lift, f.At(p.xMin, p.yMin, lift), f.At(p.xMax, p.yMin, lift), f.At(p.xMax, p.yMax, lift), f.At(p.xMin, p.yMax, lift));
```

## Assets/Editor/Models/DiningHall.cs
OLD
```
        model.Part("Walls", null, Vector3.zero, Walls());
```
NEW
```
        model.Spread("Walls", null, Vector3.zero, Walls());
```
OLD
```
        model.Part("Frames", null, Vector3.zero, Trusses());
```
NEW
```
        model.Spread("Frames", null, Vector3.zero, Trusses());
```
OLD
```
            foreach (float edge in new[] { -0.07f, 0f, 0.07f })
                s.Tube(Oak.Standing.Times(edge == 0f ? 1.1f : 1.35f), Enumerable.Range(0, 25).Select(i =>
```
NEW
```
            foreach (float edge in new[] { -0.07f, 0f, 0.07f })
                Spare.Welt(s, Oak.Standing.Times(edge == 0f ? 1.1f : 1.35f), Enumerable.Range(0, 25).Select(i =>
```
OLD
```
                }).ToArray(), t => edge == 0f ? 0.045f : 0.024f, 5);
```
NEW
```
                }).ToArray(), i => Round(start + way * (i / 24f) * 2f * Mathf.PI, 0f, 1f), t => edge == 0f ? 0.045f : 0.024f);
```

## Assets/Editor/Models/PortraitGallery.cs
OLD
```
        model.Part("Skylights", null, Vector3.zero, Skylights());
```
NEW
```
        model.Part("Skylights", null, Vector3.zero, Spare.Rough(Skylights()));
```
OLD
```
        model.Part("Walls", null, Vector3.zero, Walls());
```
NEW
```
        model.Spread("Walls", null, Vector3.zero, Walls());
```
OLD
```
        model.Part("Pillars", null, Vector3.zero, Pillars());
        model.Part("Vault", null, Vector3.zero, Vault());
```
NEW
```
        model.Spread("Pillars", null, Vector3.zero, Pillars());
        model.Spread("Vault", null, Vector3.zero, Spare.Rough(Vault()));
```
OLD
```
Vector3.forward, 6, H(wide * 0.12f, 0f), H(wide * 0.09f, wide * 0.1f), H(0f, wide * 0.13f));
```
NEW
```
Vector3.forward, 5, H(wide * 0.13f, 0f), H(0f, wide * 0.13f));
```
OLD
```
        s.Tube(paint, path, t => thick * (1f - 0.45f * t), 5);
```
NEW
```
        Spare.Welt(s, paint, path, i => Vector3.forward, t => thick * (1f - 0.45f * t));
```

## Assets/Editor/Models/ChairRoom.cs
OLD
```
        model.Part("Ceiling", null, Vector3.zero, Ceiling());
```
NEW
```
        model.Spread("Ceiling", null, Vector3.zero, Ceiling());
```
OLD
```
        model.Part(name, null, place + Vector3.down * Dry, s, turn);
```
NEW
```
        model.Spread(name, null, place + Vector3.down * Dry, s, turn);
```
OLD
```
            s.Box(Stone.Times(R(0.8f, 1.1f)), f.At(
```
NEW
```
            Spare.Block(s, Stone.Times(R(0.8f, 1.1f)), f.At(
```
OLD
```
turn * Quaternion.Euler(0f, R(-1.5f, 1.5f), 0f), 1);
```
NEW
```
turn * Quaternion.Euler(0f, R(-1.5f, 1.5f), 0f));
```
OLD
```
        Vector2[] shape = { H(-1f, 0.4f), H(-1f, -0.35f), H(-0.8f, -0.8f), H(-0.35f, -1.05f), H(0.35f, -1.05f), H(0.8f, -0.8f), H(1f, -0.35f), H(1f, 0.4f) };
```
NEW
```
        Vector2[] shape = { H(-1f, 0.4f), H(-1f, -0.35f), H(-0.45f, -1.02f), H(0.45f, -1.02f), H(1f, -0.35f), H(1f, 0.4f) };
```

## Assets/Editor/Models/Library.cs
OLD
```
        model.Part("Walls", null, Vector3.zero, Walls());
        model.Part("Cases below", null, Vector3.zero, Cases(false));
        model.Part("Cases above", null, Vector3.zero, Cases(true));
```
NEW
```
        model.Spread("Walls", null, Vector3.zero, Walls());
        model.Spread("Cases below", null, Vector3.zero, Cases(false));
        model.Spread("Cases above", null, Vector3.zero, Cases(true));
```
OLD
```
        model.Part("Railings", null, Vector3.zero, Railings());
```
NEW
```
        model.Spread("Railings", null, Vector3.zero, Railings());
```
OLD
```
                s.Lathe(number % 3 == 0 ? Brass : iron, knot, Vector3.up, 6,
```
NEW
```
                s.Lathe(number % 3 == 0 ? Brass : iron, knot, Vector3.up, 5,
```

## Assets/Editor/Models/Shared.cs
OLD
```
    static void Rivet(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size) => s.Lathe(paint, at, outward, 8, H(size, 0f), H(size * 0.8f, size * 0.55f), H(size * 0.35f, size * 0.9f), H(0f, size));
```
NEW
```
    static void Rivet(Sculpt s, Paint paint, Vector3 at, Vector3 outward, float size) => s.Lathe(paint, at, outward, 6, H(size, 0f), H(0f, size * 0.9f));
```
OLD
```
            s.Tube(paint, Enumerable.Range(0, pieces + 1).Select(i => At(t, Mathf.Lerp(from, to, i / (float)pieces), lift)).ToArray(), _ => thick, 4);
```
NEW
```
            Spare.Welt(s, paint, Enumerable.Range(0, pieces + 1).Select(i => At(t, Mathf.Lerp(from, to, i / (float)pieces), lift)).ToArray(), i => Away(t, Mathf.Lerp(from, to, i / (float)pieces)), _ => thick);

        Vector3 Away(float t, float angle) => At(t, angle, 1f) - At(t, angle);
```
OLD
```
            s.Tube(paint, Enumerable.Range(0, pieces + 1).Select(i => At(Mathf.Lerp(t, toT, i / (float)pieces), Mathf.Lerp(angle, toAngle, i / (float)pieces), lift)).ToArray(), x => thick * Mathf.Lerp(end, 1f, Mathf.Sin(x * Mathf.PI)), 4);
```
NEW
```
            Spare.Welt(s, paint, Enumerable.Range(0, pieces + 1).Select(i => At(Mathf.Lerp(t, toT, i / (float)pieces), Mathf.Lerp(angle, toAngle, i / (float)pieces), lift)).ToArray(), i => Away(Mathf.Lerp(t, toT, i / (float)pieces), Mathf.Lerp(angle, toAngle, i / (float)pieces)), x => thick * Mathf.Lerp(end, 1f, Mathf.Sin(x * Mathf.PI)));
```
OLD
```
        model.Part("Basket", null, Vector3.zero, s);
```
NEW
```
        model.Part("Basket", null, Vector3.zero, Spare.Rough(s));
```
OLD
```
        model.Part("Threshold", null, Vector3.zero, Threshold());
```
NEW
```
        model.Part("Threshold", null, Vector3.zero, Spare.Rough(Threshold()));
```

## Assets/Editor/Models/SharedSeams.cs
OLD
```
        model.Part("Threshold", null, Vector3.zero, Threshold());
```
NEW
```
        model.Part("Threshold", null, Vector3.zero, Spare.Rough(Threshold()));
```

## Assets/Editor/Models/HallFurniture.cs
OLD
```
        model.Part("Holder", null, Vector3.zero, s);
        model.Part("Tube", null, Vector3.zero, glass);
```
NEW
```
        model.Part("Holder", null, Vector3.zero, Spare.Rough(s));
        model.Part("Tube", null, Vector3.zero, glass);
```

## Assets/Editor/Models/Bedroom.cs
OLD
```
        model.Part("Floor", null, Vector3.zero, Floor());
```
NEW
```
        model.Part("Floor", null, Vector3.zero, Spare.Rough(Floor()));
```
