using System;
using System.Linq;
using UnityEngine;

// Editor: what lives in the corridors of the nights and in the upside room. Called by NightSetup.
public static class WaysSetup
{
    public static void Add(Room[] rooms)
    {
        foreach (Room room in rooms)
        {
            if (room == null) continue;
            switch (room.Name)
            {
                case Gullet.Name: Swallow(room); break;
                case Corkscrew.Name: Turn(room); break;
                case Cliff.Name: Fall(room); break;
                case LaundryCorridor.Name:
                    var sheets = room.gameObject.AddComponent<MovingSheets>();
                    (sheets.Room, sheets.Sheets) = (room, AllOf(room, LaundryCorridor.SheetName));
                    break;
                case BootCorridor.Name:
                    var boots = room.gameObject.AddComponent<WalkingBoots>();
                    (boots.Room, boots.Pairs) = (room, AllOf(room, BootCorridor.BootsName));
                    break;
                case DungeonCorridor.Name:
                    var torch = room.gameObject.AddComponent<TorchOut>();
                    (torch.Room, torch.Torch) = (room, CastleSetup.Named(room, DungeonCorridor.TorchLight).GetComponent<Light>());
                    break;
                case BreathingCorridor.Name:
                    var walls = room.gameObject.AddComponent<BreathingWalls>();
                    (walls.Room, walls.Tapestries) = (room, AllOf(room, BreathingCorridor.TapestryName));
                    break;
                case UpsideRoom.Name: Dine(room); break;
                case MirrorCorridor.Name:
                    var shade = room.gameObject.AddComponent<MirrorShade>();
                    (shade.Room, shade.Shade, shade.Mirrors) = (room, CastleSetup.Named(room, MirrorCorridor.ShadeName), MirrorCorridor.Mirrors);
                    break;
            }
        }
    }

    // By what their names begin with.
    static Transform[] AllOf(Room room, string name) => room.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(name)).ToArray();

    // Somebody sits at the table above you, and gets up.
    static void Dine(Room room)
    {
        room.IsUpside = true;
        Transform guest = CastleSetup.Put(UpsideThings.GuestName, room.transform), chair = CastleSetup.Put(ChairRoom.Medallion, room.transform);
        foreach (Transform thing in new[] { guest, chair }) thing.SetLocalPositionAndRotation(UpsideRoom.GuestAt, Quaternion.Euler(0f, 180f, 180f));
        var steps = room.gameObject.AddComponent<UpsideSteps>();
        (steps.Size, steps.Table, steps.Begins) = (new Vector3(UpsideRoom.HalfX, UpsideRoom.High, UpsideRoom.HalfZ), UpsideRoom.Table, UpsideRoom.GuestAt + new Vector3(0f, -UpsideRoom.High, 0.7f));
        steps.Prints = Enumerable.Range(0, 16).Select(_ => CastleSetup.Put(UpsideThings.PrintName, room.transform)).ToArray();
        var sitter = room.gameObject.AddComponent<UpsideGuest>();
        (sitter.Room, sitter.Chair, sitter.Steps, sitter.LeftAt, sitter.LeftTurn) = (room, chair, steps, UpsideRoom.GuestAt + new Vector3(-0.25f, 0f, 0.55f), 130f);
        sitter.Poses = Enumerable.Range(0, UpsideThings.Poses).Select(i => guest.Find(UpsideThings.PosePart + i).gameObject).ToArray();
    }

    static void Swallow(Room room)
    {
        var hall = room.gameObject.AddComponent<GulletHall>();
        (hall.Room, hall.Things, hall.Half) = (room, Resources.Load<ThroatThings>("Trip/Throat") ?? throw new InvalidOperationException("ThroatModels has to come before the gullet."), new Vector3(Gullet.Half, Gullet.Top / 2f, Gullet.End));
        hall.Arm = new Vector4(-Gullet.Out.Side, Gullet.Out.At - RoomPlan.HoleWide / 2f - 0.1f, Gullet.Out.At + RoomPlan.HoleWide / 2f + 0.1f, Gullet.Out.EndOf(Gullet.Half));
    }

    static void Turn(Room room)
    {
        Transform from = CastleSetup.Named(room, ScrewCorridor.HallName);
        var hall = from.gameObject.AddComponent<ScrewHall>();
        (hall.Room, hall.Guest) = (room, CastleSetup.Put(ScrewCorridor.GuestName, from));
    }

    static void Fall(Room room)
    {
        Transform from = CastleSetup.Named(room, ScrewCorridor.HallName);
        var hall = from.gameObject.AddComponent<CliffHall>();
        (hall.Room, hall.Hanging) = (room, CastleSetup.Put(ScrewCorridor.HangingName, from));
    }
}
