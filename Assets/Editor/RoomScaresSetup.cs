using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the chair for two and the things that go on by themselves in the torture room, the kitchen and the cellar. Called by NightSetup after ChoresDeepSetup, and before the hooks look for room.
public static class RoomScaresSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static string Models() => $"{RoomScares.All().Length} models of what is worse in the torture room, the kitchen and the cellar";

    public static void Add(House house)
    {
        Torture(house.Rooms[NightRing.Torture]);
        Kitchen(house.Rooms[NightRing.Kitchen]);
        Cellar(house.Rooms[NightRing.Cellar]);
    }

    // With everything of the plan in it.
    static Transform Begin(Room room)
    {
        Transform own = Place(room.transform, "Scares", Vector3.zero, Quaternion.identity);
        foreach (RoomPlan.Spot thing in RoomScares.In(room.Name)) Put(thing.Name, own, thing.At, Quaternion.Euler(0f, thing.Turn, 0f));
        return own;
    }

    static T New<T>(Transform own, string name) where T : MonoBehaviour => Place(own, name, Vector3.zero, Quaternion.identity).gameObject.AddComponent<T>();
    static void Reach(Transform on, string name, Vector3 at, Vector3 size, Component game, int handle) => ChoresBSetup.Touch(on, name, at, size, game, handle);

    // ---- The torture room

    static void Torture(Room room)
    {
        Transform own = Begin(room), chair = Thing(room, ComfortRoom.Chair), row = Thing(room, ComfortRoom.Waiting);
        var shock = New<ShockChair>(own, "Treatment for two");
        (shock.Room, shock.Number, shock.Chair, shock.Towels) = (room, NightRing.Torture, chair, Of(chair, "Towels"));
        // On the other side than the trolley, where whoever sits and whoever turns see each other.
        Vector3 aside = V(-1f, 0f, 0.55f);
        Quaternion turn = chair.localRotation * Quaternion.LookRotation(aside);
        Transform machine = Put(RoomScares.Machine, shock.transform, chair.localPosition + chair.localRotation * aside, turn);
        Put(RoomScares.Cable, shock.transform, chair.localPosition, chair.localRotation);
        Box(Group(room, "Solid"), "Shock machine", machine.localPosition + V(0f, RoomScares.MachineHigh / 2f, 0f), V(0.5f, RoomScares.MachineHigh, 0.38f), turn);
        (shock.Wheel, shock.Needle) = (Of(machine, "Wheel"), Of(machine, "Needle"));
        shock.Grip = Place(shock.Wheel, "Grip", V(RoomScares.HandleOut, 0f, RoomScares.HandleHigh), Quaternion.identity);
        shock.Handle = Place(machine, "Handle", Vector3.zero, Quaternion.identity);
        shock.StandAt = Place(machine, "Whoever turns", V(0f, 0f, 0.65f), Quaternion.Euler(0f, 180f, 0f));
        shock.UpAt = Place(chair, "Whoever gets up", V(0f, 0f, 1.25f), Quaternion.identity);
        shock.Cage = Of(Thing(room, "TortureRoom high cage"), "Cage");
        Transform iron = Place(chair, "Sparks", V(0f, 1.42f, -0.5f), Quaternion.Euler(-40f, 0f, 0f));
        shock.Sparks = iron.gameObject.AddComponent<Sparks>();
        (shock.Sparks.One, shock.Sparks.Ground, shock.Sparks.Count, shock.Sparks.Speed) = (ChoresBSetup.Hidden(Put("Lock spark", iron, Vector3.zero, Quaternion.identity)), chair, 22, 1.8f);
        Reach(chair, "Touch the seat", V(0f, 0.85f, 0.05f), V(0.86f, 0.5f, 0.95f), shock, ShockChair.Seat);
        Reach(machine, "Touch the wheel", RoomScares.WheelAt + V(0f, 0f, 0.05f), V(0.5f, 0.5f, 0.2f), shock, ShockChair.Crank);

        var waiting = New<WaitingSlippers>(own, "Whoever is next");
        (waiting.Room, waiting.Number) = (room, NightRing.Torture);
        // Before the seat where somebody had to be held.
        waiting.Slippers = Put(RoomScares.Slippers, own, V(-3.95f, 0f, 0.88f), Quaternion.Euler(0f, 90f, 0f));
        // Below what can lie on it.
        waiting.Drum = Place(row, "Drum", V(1.58f, 1.08f, 0.26f), Quaternion.identity);
        Reach(waiting.Drum, "Touch the numbers", Vector3.zero, V(0.3f, 0.22f, 0.2f), waiting, 0);
    }

    // ---- The kitchen

    static void Kitchen(Room room)
    {
        Transform own = Begin(room);
        Box(Group(room, "Solid"), "Meat grinder", V(1.62f, 0.66f, 4.1f), V(0.42f, 1.32f, 0.72f), Quaternion.identity);

        // The sill is 1.01 high, and the dark behind it 0.36 deep. On it lies what somebody can take, and three plates.
        const float sill = 1.012f, x = 2.35f;
        Quaternion ahead = Quaternion.Euler(0f, 180f, 0f);
        var service = New<ServiceBell>(own, "Service");
        service.Number = NightRing.Kitchen;
        service.Bell = Put(RoomScares.Bell, service.transform, V(2.12f, sill, 4.3f), Quaternion.identity);
        service.Out = Place(service.transform, "Out", V(x, sill + 0.045f, 4.47f), ahead);
        service.In = Place(service.transform, "In", V(x, sill + 0.045f, 4.89f), ahead);
        service.Hand = Put(RoomScares.Hand, service.transform, service.In.localPosition, ahead);
        service.Dish = Put(RoomScares.Dish, service.transform, V(x, sill, 4.31f), ahead);
        (service.Shutter, service.Drop) = (Of(Thing(room, "Kitchen hatch"), "Hatch"), 0.38f);
        Reach(service.Bell, "Touch the bell", V(0f, 0.04f, 0f), V(0.14f, 0.12f, 0.14f), service, 0);

        var slips = New<OrderSlips>(own, "Orders");
        Transform rail = Put(RoomScares.Orders, slips.transform, V(2.6f, 2.32f, 4.46f), ahead);
        slips.Slips = Enumerable.Range(0, Crew.Most).Select(i => Of(rail, $"Slip {i}")).ToArray();
        slips.Words = slips.Slips.Select(slip => Place(slip, "Words", V(0f, 0.02f - RoomScares.SlipSize.y / 2f, 0.002f), ahead)).ToArray();
        (slips.Clay, slips.Wide, slips.Size) = (Model.Clay(), RoomScares.SlipSize.x * 0.92f, 0.0032f);
    }

    // ---- The cellar

    static void Cellar(Room room)
    {
        Transform own = Begin(room), niche = Thing(room, CellarStories.Niche);
        var hand = New<NicheHand>(own, "Whoever is in the niche");
        (hand.Number, hand.Hand) = (NightRing.Cellar, Of(niche, "Hand"));
        Reach(niche, "Touch the hand", V(-0.1f, 1.19f, 0.17f), V(0.26f, 0.3f, 0.2f), hand, 0);

        // Between the cabinet and the alcove of the barrel, clear of both ways through the nave.
        Vector3 at = V(5.1f, 0f, -1.85f);
        var rocking = New<RockingChair>(own, "Whoever sat here");
        rocking.Number = NightRing.Cellar;
        rocking.Chair = Put(RoomScares.Rocker, own, at + V(0f, RoomScares.RockerRound, 0f), Quaternion.Euler(0f, -25f, 0f));
        Box(Group(room, "Solid"), "Rocking chair", at + V(0f, 0.55f, 0f), V(0.75f, 1.1f, 0.85f), Quaternion.identity);
    }
}
