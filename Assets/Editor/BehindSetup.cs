using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the behind of Gerald on its throne, and what can be pushed over around it. The room brings the spots: "Throne" on the cushion, "Pillar 1" and on for a pedestal, and "Cord 1" and on for two posts with a cord along its x.
public static class BehindSetup
{
    public static void Add(House house)
    {
        Room room = house.Rooms[NightRing.Throne];
        Transform spots = room.transform.Find("Spots"), throne = spots.Find("Throne");
        var seat = new GameObject("Place of " + Goods.Of(Good.Behind).Name).AddComponent<PartSpot>();
        seat.transform.SetParent(room.transform, false);
        seat.transform.SetPositionAndRotation(throne.position, throne.rotation);
        (seat.What, seat.Room) = (Good.Behind, NightRing.Throne);

        var run = new GameObject("The behind").AddComponent<BehindRun>();
        (run.Seat, run.Room) = (seat, room);
        run.Pillars = spots.Cast<Transform>().Where(s => s.name.StartsWith("Pillar ") || s.name.StartsWith("Cord ")).Select((spot, i) => Pillar(room, spot, i)).ToArray();
        if (run.Pillars.Length == 0) throw new InvalidOperationException($"{room.Name} has nothing to push over.");
    }

    static ThronePillar Pillar(Room room, Transform spot, int number)
    {
        bool isCord = spot.name.StartsWith("Cord ");
        Transform model = CastleSetup.Put(isCord ? "Cord stand" : "Throne pedestal", room.Things);
        model.SetPositionAndRotation(spot.position, spot.rotation);
        // In the group of the solids, so that whoever walks here by himself goes around it.
        var solid = new GameObject(spot.name + " to push", typeof(BoxCollider));
        solid.transform.SetParent(room.transform.Find("Solid"), false);
        solid.transform.SetPositionAndRotation(spot.position, spot.rotation);
        var box = solid.GetComponent<BoxCollider>();
        (box.center, box.size) = isCord
            ? (new Vector3(0f, ThroneBarriers.PostHigh / 2f, 0f), new Vector3(2f * (ThroneBarriers.Post + ThroneBarriers.PostFoot), ThroneBarriers.PostHigh, 0.12f))
            : (new Vector3(0f, ThroneBarriers.High / 2f, 0f), new Vector3(2f * ThroneBarriers.Foot, ThroneBarriers.High, 2f * ThroneBarriers.Foot));
        var made = solid.AddComponent<ThronePillar>();
        (made.Number, made.Model, made.Solid, made.IsCord, made.Falls) = (number, model, box, isCord, isCord ? "Cords fall" : "Pillar falls");
        (made.Long, made.Wide, made.Edge) = isCord ? (ThroneBarriers.PostHigh, ThroneBarriers.Post + ThroneBarriers.PostFoot, ThroneBarriers.PostFoot) : (ThroneBarriers.High, ThroneBarriers.Foot, ThroneBarriers.Foot);
        return made;
    }
}
