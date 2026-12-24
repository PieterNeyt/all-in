using System;
using System.Linq;
using UnityEngine;

// Editor: gives the chair room in the scene its crowd and its chairs to tip. Called by NightSetup.
public static class ChairSetup
{
    public static void Add(Room room, int number)
    {
        ChairRoom.Seat[] seats = ChairRoom.Seats;
        var crowd = room.gameObject.AddComponent<ChairCrowd>();
        (crowd.Room, crowd.Clay, crowd.Rows) = (room, Model.Clay(), new ChairCrowd.Row[0]);
        (crowd.At, crowd.Above, crowd.Size) = (Array.ConvertAll(seats, s => s.At), Array.ConvertAll(seats, s => s.Above), Array.ConvertAll(seats, s => s.Size));
        var chance = new System.Random(4);
        // A stack turns as one.
        crowd.Off = seats.Select(s => s.Above == Vector3.zero ? (float)chance.NextDouble() * 10f - 5f : 0f).ToArray();

        // The seats are the first things of the plan. From here on the crowd draws them.
        Transform things = room.transform.Find("Things");
        Transform[] chairs = seats.Select((s, i) => things.GetChild(i)).ToArray();
        for (int i = 0; i < seats.Length; i++) if (chairs[i].name != seats[i].Name) throw new InvalidOperationException($"{room.Name}: thing {i} is {chairs[i].name} and not {seats[i].Name}. Make the room again.");
        crowd.Kinds = seats.Select((s, i) => (s.Name, i)).GroupBy(s => s.Name).Select(g => new ChairCrowd.Kind { Mesh = chairs[g.First().i].GetComponentInChildren<MeshFilter>().sharedMesh, Seats = g.Select(s => s.i).ToArray() }).ToArray();
        foreach (Transform chair in chairs) UnityEngine.Object.DestroyImmediate(chair.gameObject);

        // One solid for every place, in the order of the seats.
        int[] places = Enumerable.Range(0, seats.Length).GroupBy(i => seats[i].At).Select(g => g.First()).ToArray();
        BoxCollider[] solids = room.transform.Find("Solid").Cast<Transform>().Where(t => t.name == "Chair").Select(t => t.GetComponent<BoxCollider>()).ToArray();
        if (solids.Length != places.Length) throw new InvalidOperationException($"{room.Name} has {solids.Length} solid chairs and {places.Length} places. Make the room again.");
        var loose = room.gameObject.AddComponent<LooseChairs>();
        (loose.Number, loose.Room, loose.Crowd, loose.Seats) = (number, room, crowd, ChairPlaces.LooseOf(seats));
        loose.Solids = Array.ConvertAll(loose.Seats, seat => solids[Array.IndexOf(places, seat)]);
        var falls = ChairPlaces.Falls(seats, ChairRoom.Plan);
        (loose.Away, loose.Lean) = (Array.ConvertAll(falls, f => f.away), Array.ConvertAll(falls, f => f.lean));
        for (int i = 0; i < loose.Solids.Length; i++)
        {
            var chair = loose.Solids[i].gameObject.AddComponent<LooseChair>();
            (chair.All, chair.Which) = (loose, i);
        }
    }
}
