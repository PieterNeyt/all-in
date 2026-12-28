using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the suits that come when nobody looks, and the two tasks. Called by NightSetup, the tasks before the hooks look for room.
public static class ArmourySetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Row(Room[] rooms)
    {
        Room room = rooms[NightRooms.NumberOf(Armoury.Name)];
        var row = Place(room.transform, "One more", Vector3.zero, Quaternion.identity).gameObject.AddComponent<ArmouryRow>();
        row.Room = room;
        row.Suits = Armoury.Empty.Select(place => Put(Shared.SuitName, row.transform, place.at, Quaternion.Euler(0f, place.turn, 0f))).ToArray();
        row.Heads = row.Suits.Select(suit => Put(Shared.HelmetName, suit, Shared.SuitNeck, Quaternion.identity)).ToArray();
    }

    public static void Helmets(House house)
    {
        int number = NightRooms.NumberOf(Armoury.Name);
        var work = ChoresBSetup.Task<HelmetFit>(house.Rooms[number], number, false, "Put every helmet on its own suit", V(1.4f, 0.01f, 5.6f));
        Transform own = work.transform, rack = Place(own, "Rack", Armoury.Rack, Quaternion.Euler(0f, 180f, 0f));
        work.Rack = Place(rack, "Whoever takes one", V(0f, 0f, 0.9f), Quaternion.identity);
        work.Pegs = Enumerable.Range(0, HelmetFit.Count).Select(i => Place(rack, "Peg", V(ArmouryThings.ShelfX(i), ArmouryThings.ShelfHigh + 0.005f, ArmouryThings.ShelfAt), Quaternion.identity)).ToArray();
        ChoresBSetup.Touch(rack, "Touch the shelf", V(0f, ArmouryThings.ShelfHigh + 0.1f, 0.2f), V(2.1f, 0.5f, 0.4f), work, HelmetFit.Shelf);
        work.Necks = Armoury.Bare.Select(place => Place(own, "Neck", place.at + Shared.SuitNeck, Quaternion.Euler(0f, place.turn, 0f))).ToArray();
        work.StandAt = Armoury.Bare.Select(place => Place(own, "Whoever puts it on", new Vector3(place.at.x, ArmouryThings.StepHigh, place.at.z) + Quaternion.Euler(0f, place.turn, 0f) * V(0f, 0f, 0.68f), Quaternion.identity)).ToArray();
        // For the shortest arms, against the plinth.
        foreach ((Vector3 at, float turn) in Armoury.Bare)
        {
            Quaternion way = Quaternion.Euler(0f, turn, 0f);
            Vector3 step = new Vector3(at.x, 0f, at.z) + way * V(0f, 0f, 0.65f);
            Put(ArmouryThings.StepName, own, step, way);
            Box(Group(house.Rooms[number], "Solid"), "Step at a suit", step + Vector3.up * ArmouryThings.StepHigh / 2f, V(0.64f, ArmouryThings.StepHigh, 0.44f), way);
        }
        (work.Helmets, work.Touches) = (new Transform[HelmetFit.Count], new Collider[HelmetFit.Count]);
        for (int i = 0; i < HelmetFit.Count; i++)
        {
            ChoresBSetup.Touch(work.Necks[i], "Touch the suit", Vector3.zero, V(0.76f, 0.95f, 0.72f), work, i);
            Transform helmet = work.Helmets[i] = Put(Shared.HelmetName, own, Vector3.zero, Quaternion.identity);
            Put(Shared.CrestName(i), helmet, Vector3.zero, Quaternion.identity);
            ChoresBSetup.Touch(helmet, "Touch the helmet", V(0f, 0.26f, 0.06f), V(0.42f, 0.6f, 0.5f), work, HelmetFit.Helmet + i);
            work.Touches[i] = Of(helmet, "Touch the helmet").GetComponent<Collider>();
        }
        work.Hair = ChoresBSetup.Hidden(Put(ArmouryThings.HairName, own, Vector3.zero, Quaternion.identity));
    }

    public static void Heave(House house)
    {
        int number = NightRooms.NumberOf(Armoury.Name);
        var work = ChoresBSetup.Task<HeaveSuit>(house.Rooms[number], number, true, "Heave the fallen suit upright, a shoulder each", V(0.9f, 0.01f, 0.6f));
        // It tips over its toes.
        Vector3 toes = V(0f, 0f, 0.2f);
        Transform plinth = work.Plinth = Place(work.transform, "Plinth", Armoury.Heavy.at, Quaternion.Euler(0f, Armoury.Heavy.turn, 0f));
        // Already hanging, so that no hook comes where it will be.
        Transform body = work.Body = Place(plinth, "The heavy one", toes, Quaternion.Euler(HeaveSuit.Leans, 0f, 0f));
        Put(Shared.SuitName, body, -toes, Quaternion.identity);
        work.Head = Put(Shared.HelmetName, body, Shared.SuitNeck - toes, Quaternion.identity);
        Box(body, "Him", V(0f, 1.1f, -0.16f), V(0.6f, 1.5f, 0.3f), Quaternion.identity);
        work.Ring = Put(ArmouryThings.RingName, plinth, Armoury.HeavyRing, Quaternion.identity);
        (work.Chain, work.ChainAt) = (Put(ArmouryThings.ChainName, plinth, Vector3.zero, Quaternion.identity), V(0f, 1.45f, -0.1f) - toes);
        work.StandAt = Stonework.Sides.Select(side => Place(plinth, "Whoever heaves", V(side * 0.55f, -Armoury.PlinthHigh, 1.42f), Quaternion.identity)).ToArray();
        for (int i = 0; i < 2; i++) ChoresBSetup.Touch(body, "Touch the shoulder", V(Stonework.Sides[i] * 0.24f, 1.1f, -0.1f), V(0.44f, 0.6f, 0.56f), work, i);
    }
}
