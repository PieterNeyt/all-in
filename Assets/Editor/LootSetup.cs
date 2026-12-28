using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: everything loose in the castle. The rooms bring their own places.
public static class LootSetup
{
    public static Bags Add(House house, Crew crew)
    {
        foreach (Room room in house.Rooms)
        {
            if (room == null || !LootSpawn.Rooms.TryGetValue(room.Name, out Good[] kinds)) continue;
            Stash[] places = room.GetComponentsInChildren<Stash>(true);
            if (places.Length < LootSpawn.PerRoom || kinds.Any(k => places.All(p => p.Most < Goods.Of(k).Size))) throw new InvalidOperationException($"{room.Name} has {places.Length} places, or none that is large enough for its loot.");
        }
        var bags = new GameObject("Loose things").AddComponent<Bags>();
        bags.Models = Enumerable.Range(0, Goods.Count).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Goods.Of((Good)i).Name}.prefab")).ToArray();
        foreach (Good good in LootSpawn.Rooms.Values.SelectMany(r => r).Concat(Enumerable.Range(0, Crew.Most).Select(Goods.BodyOf))) if (bags.Models[(int)good] == null) throw new FileNotFoundException($"There is no model of {good}.");
        return bags;
    }
}
