using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Editor: what stands on the platform of the witch room, and what lets the two move. For NightBegin, after RitualSetup.
public static class CircleSetup
{
    const float Even = 0.02f, Thin = 0.02f;

    public static void Add(Ritual ritual, Room room)
    {
        Transform platform = CastleSetup.Named(room.transform.Find("Solid"), "Platform"), spot = CastleSetup.Named(CastleSetup.Named(room, "Spots"), "Circle");
        Check(room, platform, spot);
        Transform circle = CastleSetup.Put(CircleModel.Name, platform);
        circle.SetPositionAndRotation(spot.position, spot.rotation);
        Transform films = CastleSetup.Put(CircleModel.Films, circle);
        // What one looks at to use it. Two squares, a turn of an eighth apart, are as good as round.
        float square = CircleModel.Size * 1.44f;
        foreach (float turn in new[] { 0f, 45f })
        {
            var floor = new GameObject("Circle floor").AddComponent<BoxCollider>();
            floor.transform.SetParent(circle, false);
            floor.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            floor.size = new Vector3(square, Thin, square);
        }

        var look = circle.gameObject.AddComponent<RitualCircle>();
        look.Top = CastleSetup.Named(circle, "Top");
        List<Transform> all = circle.GetComponentsInChildren<Transform>(true).ToList();
        int count = all.Count(t => t.name.StartsWith("Flame "));
        Transform[] Each(string name) => Enumerable.Range(0, count).Select(i => all.First(t => t.name == $"{name} {i}")).ToArray();
        (look.Candles, look.Bends, look.Flames) = (Each("Candle"), Each("Bend"), Each("Flame"));
        // Those in the hands stand further out than the ones between them.
        float[] far = look.Candles.Select(c => c.localPosition.magnitude).ToArray();
        look.Rings = far.Select(f => f > (far.Max() + far.Min()) / 2f ? 0 : 1).ToArray();
        (look.Blood, look.Stain) = (CastleSetup.Named(films, "Blood").GetComponent<Renderer>(), CastleSetup.Named(films, "Stain").GetComponent<Renderer>());
        look.Stair = new GameObject("Stair whispers").transform;
        look.Stair.SetParent(room.transform, false);
        look.Stair.localPosition = new Vector3(0f, RitualStair.Level(4.5f) + 1.2f, 4.5f);
        (ritual.Look, ritual.Platform) = (look, platform.gameObject.AddComponent<RitualPlatform>());
    }

    // It has to lie flat on the platform, and nobody may get under that when it is up.
    static void Check(Room room, Transform platform, Transform spot)
    {
        Physics.SyncTransforms();
        for (int i = 0; i < 12; i++)
        {
            Vector3 at = spot.position + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * CircleModel.Size;
            bool isHit = Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!isHit || !hit.collider.transform.IsChildOf(platform) || Mathf.Abs(hit.point.y - spot.position.y) > Even)
                throw new InvalidOperationException($"The circle does not fit on the platform: {i * 30} degrees from its front lies {(isHit ? $"{hit.collider.name}, {hit.point.y - spot.position.y:F2} m higher" : "nothing")}.");
        }
        if (platform.GetComponentsInChildren<Collider>().Min(c => c.bounds.min.y) > room.transform.position.y - RitualPlatform.High) throw new InvalidOperationException($"The platform has to go on {RitualPlatform.High} m below the floor, or somebody gets under it.");
        if (!platform.IsChildOf(room.transform.Find("Solid"))) throw new InvalidOperationException("The platform has to be in Solid, or a body that is dropped on it sinks in.");
    }
}
