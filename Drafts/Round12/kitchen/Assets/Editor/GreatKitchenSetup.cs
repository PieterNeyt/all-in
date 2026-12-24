using System;
using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: gives the great kitchen in the scene its swinging pans and its notes. Called by NightSetup.
public static class GreatKitchenSetup
{
    public static void Add(Room room, int number)
    {
        Transform[] all = Group(room, "Things").Cast<Transform>().Where(t => t.name.StartsWith("Great kitchen pan ")).ToArray();
        if (all.Length != 2 * Pans.PerRow) throw new InvalidOperationException($"{room.Name} has {all.Length} pans. Make the room again.");
        var pans = room.gameObject.AddComponent<Pans>();
        (pans.Number, pans.Room, pans.All) = (number, room, all);
        (pans.Low, pans.Half) = (Array.ConvertAll(all, p => GreatKitchenPlaces.LowOf(p.name)), Array.ConvertAll(all, p => GreatKitchenPlaces.HalfOf(p.name)));

        Transform own = Place(room.transform, "Kitchen notes", Vector3.zero, Quaternion.identity);
        void Pinned(string spot, Vector2 size, Written.Hand by, string words, float letters)
        {
            RoomPlan.Spot at = GreatKitchen.Plan.Spots.First(s => s.Name == spot);
            Note(own, spot, at.At, Quaternion.Euler(0f, at.Turn, 0f), size, by, words, letters);
        }
        Pinned("Menu", new Vector2(0.42f, 0.62f), Written.Hand.Host, "Tonight. Starter: the small one. Main: the wide one. Side: the strong one. Broth: the long thin one. Pudding: whoever is left.", 0.0042f);
        Pinned("Bath note", new Vector2(0.3f, 0.24f), Written.Hand.Neat, "Your bath is ready. Please stay in until soft.", 0.0034f);
        Pinned("Oven note", new Vector2(0.24f, 0.3f), Written.Hand.Neat, "Guests who hide in the oven save us a step.", 0.0031f);
        Pinned("Cutter note", new Vector2(0.3f, 0.3f), Written.Hand.Host, "Measured while they slept. All four fit.", 0.0036f);
        Pinned("Man note", new Vector2(0.28f, 0.3f), Written.Hand.Faded, "He was on the table when I went to bed.", 0.0033f);
    }
}
