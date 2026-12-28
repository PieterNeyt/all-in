using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// For the developer panel: shows all places where loot can lie, and says which are missing.
public class StashMap : MonoBehaviour
{
    const int PerRoom = 20;
    static readonly int[] WithLoot = { 2, 3, NightRing.Shrinking, 5, 6, NightRing.Clock, 9, NightRing.Crypt, NightRing.Drug, NightRing.Dining, NightRing.Throne, NightRing.Torture, NightRing.Cellar, NightRing.Kitchen, NightRooms.NumberOf("Orangery"), NightRooms.NumberOf("Jester theatre"), NightRooms.NumberOf("Ballroom"), NightRooms.NumberOf("Wedding hall"), NightRooms.NumberOf("Armoury"), NightRooms.NumberOf("Upside room"), NightRooms.NumberOf("Gambling room") };

    public House House;

    void Start()
    {
        foreach (int room in WithLoot)
            foreach (Stash stash in House.Rooms[room].GetComponentsInChildren<Stash>(true)) Tune.Box("Night/Show all places for loot", stash.transform, Vector3.up * High(stash) / 2f, Vector3.one * High(stash));
        Tune.Text("Night/Places for loot", Words, this);
    }

    static float High(Stash stash) => stash.Most == Size.Small ? 0.15f : stash.Most == Size.Medium ? 0.35f : 0.7f;

    string Words()
    {
        int all = 0;
        var missing = new List<string>();
        foreach (int room in WithLoot)
        {
            int count = House.Rooms[room].GetComponentsInChildren<Stash>(true).Select(s => s.Number).Distinct().Count();
            all += count;
            if (count < PerRoom) missing.Add($"{House.Rooms[room].Name} {count}");
        }
        return $"{all} of {WithLoot.Length * PerRoom}" + (missing.Count > 0 ? ", too few in " + string.Join(", ", missing) : "");
    }
}
