using System;
using System.Linq;
using UnityEngine;

// Editor: puts the kettle at its spot in the witch room, with its lamp and what is solid about it. Called after RitualSetup.
public static class KettleSetup
{
    // Metres: half as wide as the belly, and how far from the middle somebody stands who stirs.
    const float Belly = 0.45f, Stands = 0.88f;
    const int Most = 4;

    public static Kettle Add(Room room)
    {
        Transform spot = CastleSetup.Named(room.transform.Find("Spots"), "Kettle"), pot = CastleSetup.Put(KettleModels.PotName, room.transform.Find("Solid"));
        pot.SetPositionAndRotation(spot.position, spot.rotation);
        var kettle = pot.gameObject.AddComponent<Kettle>();
        kettle.Ladle = CastleSetup.Named(pot, KettleModels.LadleName);
        kettle.Things = Array.ConvertAll(KettleModels.Things, name => CastleSetup.Named(pot, name));
        kettle.Steam = RitualBones.Cloud();

        // Below Solid, because House only looks there for what one can stand on. Three boxes through each other are six sides.
        for (int i = 0; i < 3; i++)
        {
            var solid = new GameObject("Solid", typeof(BoxCollider));
            solid.transform.SetParent(pot, false);
            solid.transform.SetLocalPositionAndRotation(Vector3.up * KettleModels.RimHigh / 2f, Quaternion.Euler(0f, i * 60f, 0f));
            solid.GetComponent<BoxCollider>().size = new Vector3(2f * Belly * Mathf.Tan(Mathf.PI / 6f), KettleModels.RimHigh, 2f * Belly);
        }

        // Around the front, a body apart, and each looks at the middle.
        for (int i = 0; i < Most; i++)
        {
            var place = new GameObject($"Stirs {i}").transform;
            place.SetParent(pot, false);
            Quaternion turn = Quaternion.Euler(0f, (i - (Most - 1) / 2f) * 55f, 0f);
            place.SetLocalPositionAndRotation(turn * Vector3.forward * Stands, turn * Quaternion.Euler(0f, 180f, 0f));
        }

        var lamp = new GameObject("Kettle light").AddComponent<Light>();
        lamp.transform.SetParent(pot, false);
        lamp.transform.localPosition = Vector3.up * 1.05f;
        (lamp.type, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, 4.5f, 0.25f, LightShadows.None);
        kettle.Lamp = lamp;
        // Goes out with the room, and dark in the scene of the return.
        room.Lamps = room.Lamps.Append(lamp).ToArray();
        return kettle;
    }
}
