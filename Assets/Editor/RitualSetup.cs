using UnityEngine;

// Editor: what moves in the witch room of the scene. Called by NightSetup, before NightBegin.
public static class RitualSetup
{
    const int Boxes = 6;

    public static void Add(Room room)
    {
        Transform inside = room.transform, things = inside.Find("Things");
        CastleSetup.Named(things, RitualThings.LoneName).gameObject.AddComponent<RitualRobe>().Room = room;
        // Between the solids, where a body that is dropped looks for its ground.
        Transform platform = CastleSetup.Named(things, "Platform");
        platform.SetParent(inside.Find("Solid"), true);
        CastleSetup.Named(things, WitchVault.ChainsName).SetParent(platform, true);
        // Boxes across each other are as good as round, and nothing gets under them when it is up.
        for (int i = 0; i < Boxes; i++)
        {
            Transform part = new GameObject("Platform solid").transform;
            part.SetParent(platform, false);
            part.SetLocalPositionAndRotation(Vector3.up * ((WitchCircle.Top - WitchCircle.Deep) / 2f), Quaternion.Euler(0f, i * 180f / Boxes, 0f));
            part.gameObject.AddComponent<BoxCollider>().size = new Vector3(2f * WitchCircle.Radius * Mathf.Tan(Mathf.PI / (2f * Boxes)), WitchCircle.Top + WitchCircle.Deep, 2f * WitchCircle.Radius);
        }
        WitchCircle.Add(room, platform, CastleSetup.Named(inside.Find("Lamps"), "Circle glow").GetComponent<Light>());

        var air = room.gameObject.AddComponent<WitchAir>();
        (air.Room, air.Foot, air.Head, air.High) = (room, new Vector3(0f, 0f, RitualStair.From), new Vector3(0f, RitualRoom.Deep, RitualStair.To), RitualStair.Head);
    }
}
