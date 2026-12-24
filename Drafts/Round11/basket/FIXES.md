# Basket: it hangs free, nothing goes through anything

After `parts3.txt`, `repair1`, `untie`, `polish`. In Shop.cs only the fields, ShowBasket and Lie; `Speak` (polish) is not touched.

Assets/Editor/Models/GeraldShop.cs
OLD
```
BasketRest = new Vector3(1f, 0.55f, 0.7f), BasketHigh = new Vector3(0.98f, 1.75f, 0.62f), Pulley = new Vector3(0.97f, 2.95f, 0.6f),
```
NEW
```
BasketRest = new Vector3(1f, 0.62f, 1.14f), BasketHigh = new Vector3(1f, 1.75f, 1.14f), Pulley = new Vector3(1f, 2.95f, 1.14f),
```
OLD
```
        wheel.Box(Iron, V(Pulley.x, Pulley.y + 0.05f, 0.45f), V(0.012f, 0.012f, 0.17f), 0.003f, null, 1);
        foreach (float side in Sides) wheel.Box(Iron, Pulley + V(side * 0.016f, 0.015f, 0f), V(0.003f, 0.05f, 0.014f), 0.002f, null, 1);
        wheel.Lathe(Board, Pulley - V(0.012f, 0f, 0f), Vector3.right, 12, H(0f, 0f), H(0.036f, 0f), H(0.028f, 0.008f), H(0.028f, 0.016f), H(0.036f, 0.024f), H(0f, 0.024f));
        wheel.Tube(Rope, 0.0062f, 5, Pulley + V(0f, 0.034f, 0f), V(0.4f, 2.86f, -0.03f), V(0.12f, 2.6f, -0.2f), V(0.1f, 2.3f, -0.26f));
```
NEW
```
        // On an arm from the wall: the basket hangs clear of sill, candles and cushions, and its rope goes over the wheel and between the bars to him.
        Vector3 inside = V(0.1f, 2.52f, -0.16f), way = Vector3.ProjectOnPlane(inside - Pulley, Vector3.up).normalized, hub = Pulley + way * 0.034f;
        Quaternion along = Quaternion.LookRotation(way);
        wheel.Beam(Iron, V(1.5f, hub.y + 0.058f, hub.z), V(hub.x - 0.02f, hub.y + 0.058f, hub.z), 0.012f, 0.012f);
        foreach (float side in Sides) wheel.Box(Iron, hub + along * V(side * 0.016f, 0.015f, 0f), V(0.003f, 0.05f, 0.014f), 0.002f, along, 1);
        wheel.Lathe(Board, hub - along * V(0.012f, 0f, 0f), along * Vector3.right, 12, H(0f, 0f), H(0.036f, 0f), H(0.028f, 0.008f), H(0.028f, 0.016f), H(0.036f, 0.024f), H(0f, 0.024f));
        wheel.Tube(Rope, 0.0062f, 5, Pulley, hub + way * -0.024f + V(0f, 0.024f, 0f), hub + V(0f, 0.034f, 0f), inside, V(0.1f, 2.3f, -0.27f));
```

Assets/Editor/GeraldSetup.cs
OLD
```
        basket.gameObject.AddComponent<ShopBasket>();
```
NEW
```
        basket.gameObject.AddComponent<ShopBasket>();
        // Nobody stands in the basket or below it. On the layer that rays do not see, so everybody still looks and lays into it.
        var post = new GameObject("Basket room") { layer = IgnoreRaycast };
        post.transform.SetParent(root, false);
        Solid(post, new Vector3(shop.Rest.x, 1.35f, shop.Rest.z), new Vector3(0.48f, 2.7f, 0.48f));
```
OLD
```
public static class GeraldSetup
{
```
NEW
```
public static class GeraldSetup
{
    const int IgnoreRaycast = 2;

```

Assets/Scripts/Night/Shop.cs
OLD
```
    const float NightAfter = 6f, GreetAfter = 6f, FlinchLasts = 0.9f;
```
NEW
```
    const float NightAfter = 6f, GreetAfter = 6f, FlinchLasts = 0.9f;
    // The room in the basket: its bottom, how far from its middle, and how high below the knot of its ropes.
    const float Bottom = 0.012f, Around = 0.16f, Heap = 0.4f;
```
OLD
```
    readonly List<GameObject> load = new List<GameObject>();
```
NEW
```
    readonly List<GameObject> load = new List<GameObject>();
    // How high each of them is.
    readonly List<float> highs = new List<float>();
```
OLD
```
        while (load.Count < State.Load.Count) load.Add(Lie(State.Load[load.Count], load.Count));
        for (int i = 0; i < load.Count; i++) load[i].SetActive(i >= State.Paid);
```
NEW
```
        while (load.Count < State.Load.Count) load.Add(Lie(State.Load[load.Count], load.Count));
        Pile();
```
OLD
```
        load.Clear();
        paidBefore = 0;
    }

    // Big things are only as big as the basket.
```
NEW
```
        load.Clear();
        highs.Clear();
        paidBefore = 0;
    }

    // One on top of the other, together never higher than the ropes leave room for.
    void Pile()
    {
        float all = 0f, up = Bottom;
        foreach (float high in highs) all += high;
        float big = Mathf.Min(1f, Heap / all);
        for (int i = 0; i < load.Count; i++)
        {
            load[i].SetActive(i >= State.Paid);
            if (i < State.Paid) continue;
            load[i].transform.localPosition = Vector3.up * up;
            load[i].transform.localScale = Vector3.one * big;
            up += highs[i] * big;
        }
    }

    // Big things are only as big as the basket. Turned so that the wide ones lie between its three ropes.
```
OLD
```
        GameObject thing = Instantiate(Models[(int)good], Basket);
        foreach (Collider solid in thing.GetComponentsInChildren<Collider>()) Destroy(solid);
        Bounds all = thing.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
        foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>()) all.Encapsulate(part.sharedMesh.bounds);
        float big = Mathf.Min(1f, 0.34f / Mathf.Max(all.size.x, Mathf.Max(all.size.y * 0.6f, all.size.z)));
        thing.transform.localScale = Vector3.one * big;
        thing.transform.SetLocalPositionAndRotation(Quaternion.Euler(0f, number * 137f, 0f) * Vector3.forward * (number == 0 ? 0f : 0.07f) + Vector3.up * (0.02f + 0.05f * number), Quaternion.Euler(0f, number * 80f, number == 0 ? 0f : 14f));
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.3f);
        return thing;
```
NEW
```
        GameObject thing = Instantiate(Models[(int)good], Vector3.zero, Quaternion.identity);
        foreach (Collider solid in thing.GetComponentsInChildren<Collider>()) Destroy(solid);
        Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        float big = Mathf.Min(1f, Around / new Vector2(all.extents.x, all.extents.z).magnitude);
        highs.Add(all.size.y * big);
        var place = new GameObject("Load " + good);
        place.transform.SetParent(Basket, false);
        place.transform.localRotation = Quaternion.Euler(0f, 90f + number * 120f, 0f);
        thing.transform.SetParent(place.transform, false);
        thing.transform.localScale = Vector3.one * big;
        thing.transform.localPosition = new Vector3(-all.center.x, -all.min.y, -all.center.z) * big;
        if (IsSeen) Mixer.Here.Play("Shoe pat", Basket.position, 0.3f);
        return place;
```
