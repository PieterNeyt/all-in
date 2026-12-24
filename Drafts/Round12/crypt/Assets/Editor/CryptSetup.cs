using System;
using System.Linq;
using UnityEngine;

// Editor: gives the crypt in the scene its cords, bells and sleepers. Called by NightSetup, after RoomScenery.
public static class CryptSetup
{
    public static void Add(Room room, int number)
    {
        Transform things = room.transform.Find("Things");
        Crypt.Sleeper[] sleepers = Crypt.Sleepers;
        // The sleepers are the first things of the plan.
        Transform[] beds = Enumerable.Range(0, sleepers.Length).Select(things.GetChild).ToArray();
        for (int i = 0; i < beds.Length; i++) if (beds[i].name != CryptThings.SleeperName(sleepers[i].Model)) throw new InvalidOperationException($"{room.Name}: thing {i} is {beds[i].name} and no sleeper. Make the room again.");
        var crypt = room.gameObject.AddComponent<CryptSleepers>();
        (crypt.Number, crypt.Room) = (number, room);
        (crypt.From, crypt.To) = (Array.ConvertAll(sleepers, s => s.From), Array.ConvertAll(sleepers, s => s.To));
        (crypt.Heads, crypt.Blankets) = (Array.ConvertAll(beds, b => CastleSetup.Named(b, "Head")), Array.ConvertAll(beds, b => CastleSetup.Named(b, "Blanket")));
        crypt.Bells = Enumerable.Range(0, sleepers.Length).Select(i => CastleSetup.Named(things, $"Bell {i}")).ToArray();
        crypt.GuestHead = CastleSetup.Named(things, "Guest head");
        crypt.Shared = room.GetComponentsInChildren<HidePlace>(true).First(h => h.Leaf != null && h.Leaf.IsChildOf(CastleSetup.Named(things, CryptThings.DoubleModel)));
    }
}
