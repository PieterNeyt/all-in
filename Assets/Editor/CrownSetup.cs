using System;
using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the tasks of the throne room, the crown and the duet. Called by NightSetup after ThroneSetup, and before the hooks look for room.
public static class CrownSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Beside the carpet, and on both sides of it with the bells to the door.
    static readonly Vector3 StandAt = V(-2.7f, 0f, -0.3f);
    const float TrumpetX = 1.15f, TrumpetZ = -3.75f, WallZ = -5.6f;

    public static void Add(House house)
    {
        Room room = house.Rooms[NightRing.Throne];
        var light = room.gameObject.AddComponent<ChoreLight>();
        light.Room = room;
        Crown(room, light);
        Duet(room, light);
    }

    static void Crown(Room room, ChoreLight light)
    {
        var work = ChoreSetup.Task<CrownChore>(room, NightRing.Throne, false, "Polish the crown", StandAt + V(0.2f, 0.01f, -1.5f));
        Transform stand = Put(CrownModels.Stand, work.transform, StandAt, Quaternion.identity);
        Box(Group(room, "Solid"), "Crown stand", StandAt + Vector3.up * 0.5f, V(0.4f, 1f, 0.4f), Quaternion.identity);
        work.Light = light;
        work.Seat = Place(stand, "Seat", Vector3.up * CrownModels.SeatHigh, Quaternion.identity);
        work.Crown = Put(CrownModels.Crown, work.transform, StandAt + Vector3.up * CrownModels.SeatHigh, Quaternion.identity);
        // Over the edge of the cushion as long as nobody has it.
        work.Cloth = Put(CrownModels.Cloth, work.transform, StandAt + V(0.1f, CrownModels.SeatHigh - 0.05f, -0.185f), Quaternion.Euler(0f, 180f, 8f));
        work.Grime = Enumerable.Range(1, CrownChore.Pieces).Select(i => Of(work.Crown, "Grime " + i)).ToArray();
        // On the front, just under the soot.
        work.Behind = Put(CrownModels.Behind, work.Seat, Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
        work.Behind.gameObject.SetActive(false);
        Touch(Box(stand, "Touch the crown", V(0f, CrownModels.SeatHigh, 0f), V(0.42f, 0.3f, 0.42f), Quaternion.identity).gameObject, work, 0);
    }

    static void Duet(Room room, ChoreLight light)
    {
        var work = ChoreSetup.Task<DuetChore>(room, NightRing.Throne, true, "Play the false trumpet duet", V(0f, 0.03f, -1.6f));
        work.Light = light;
        work.AllHorns = room.GetComponent<ThroneTrumpets>().Horns;
        Transform inside = room.transform;
        Transform Wall(float side) => work.AllHorns.Where(h => inside.InverseTransformPoint(h.position).x * side > 0f).OrderBy(h => Mathf.Abs(inside.InverseTransformPoint(h.position).z - WallZ)).First();
        work.WallHorns = new[] { Wall(-1f), Wall(1f) };
        work.Trumpets = new[] { -1f, 1f }.Select((side, i) =>
        {
            Vector3 at = V(side * TrumpetX, 0f, TrumpetZ);
            Transform stand = Put(CrownModels.TrumpetStand, work.transform, at, Quaternion.Euler(0f, 180f, 0f));
            Box(Group(room, "Solid"), "Trumpet stand", at + Vector3.up * 0.6f, V(0.3f, 1.2f, 0.3f), Quaternion.identity);
            // The same as on the wall, without what it hangs on. Its middle lies in the fork.
            Transform whole = Put(ThroneThings.TrumpetName, stand, Vector3.zero, Quaternion.identity);
            Of(whole, "Bracket").gameObject.SetActive(false);
            Transform horn = Of(whole, ThroneThings.HornPart);
            Quaternion lies = Quaternion.Euler(-6f, 0f, 0f);
            horn.SetLocalPositionAndRotation(V(0f, CrownModels.ForkHigh - 0.04f, 0f) - lies * V(0f, 0f, 0.36f), lies);
            Touch(Box(horn, "Touch the trumpet", V(0.02f, 0.05f, 0.1f), V(0.3f, 0.3f, 0.7f), Quaternion.identity).gameObject, work, i);
            return horn;
        }).ToArray();
    }
}
