using System;
using System.Linq;
using UnityEngine;

// Editor: the chairs and the table of the dining hall in the scene of the nights.
public static class DiningNightSetup
{
    public static void Add(House house, Crew crew)
    {
        Transform room = house.Rooms[DiningNight.Number].transform;
        Transform[] Named(string group, string name) => room.Find(group).Cast<Transform>().Where(t => t.name.StartsWith(name)).ToArray();
        var night = new GameObject("Dining night").AddComponent<DiningNight>();
        (night.Chairs, night.Solids) = (Named("Things", "Dining hall chair"), Named("Solid", "Chair "));
        if (night.Solids.Length != 2 * night.Chairs.Length) throw new InvalidOperationException($"{night.Chairs.Length} chairs and {night.Solids.Length} solids in the dining hall.");
        for (int i = 0; i < night.Solids.Length; i++) night.Solids[i].gameObject.AddComponent<TippedChair>().Which = i / 2;
    }
}
