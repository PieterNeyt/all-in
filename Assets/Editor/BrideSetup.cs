using System;
using UnityEngine;

// Editor: puts the stone bride in the scene of the nights. Called by NightSetup, after the hunter, the maid and all the tasks.
public static class BrideSetup
{
    public static void Add(House house)
    {
        Transform figure = CastleSetup.Put("Stone bride", null).transform;
        var bride = figure.gameObject.AddComponent<Bride>();
        bride.Body = figure.Find("Dress").gameObject;
        bride.Poses = Array.ConvertAll((BridePose[])Enum.GetValues(typeof(BridePose)), pose => figure.Find(pose.ToString()).gameObject);
        bride.Face = figure.Find("Face");
        var solid = figure.gameObject.AddComponent<CapsuleCollider>();
        (solid.center, solid.radius, solid.height) = (new Vector3(0f, 0.85f, 0f), 0.28f, 1.7f);
        bride.Solid = solid;
        // Every lamp near her has to be able to flicker.
        foreach (Room room in house.Rooms)
            if (room != null && room.GetComponent<RoomLight>() != null && room.GetComponent<ChoreLight>() == null) room.gameObject.AddComponent<ChoreLight>().Room = room;
    }
}
