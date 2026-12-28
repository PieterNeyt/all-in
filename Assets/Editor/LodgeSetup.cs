using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Editor: puts everything that the players leave behind in the bedroom and the hall, all of it off. LodgeLook switches it on.
public static class LodgeSetup
{
    // On the left wall of the hall, next to the door of their room.
    const float Wall = -12.95f, PosterZ = 10.87f, TrophiesZ = 9.76f, TrophyApart = 0.31f, ToolsZ = 10.3f, CandlesZ = 10.85f;

    public static void Add(House house, Crew crew)
    {
        Room bedroom = house.Rooms[NightRing.Bedroom], hall = house.Rooms[NightRing.Hall];
        Transform inside = Root(bedroom), wall = Root(hall);
        var lodge = new GameObject("Lodge").AddComponent<Lodge>();
        var look = lodge.gameObject.AddComponent<LodgeLook>();
        (look.Lodge, look.Bedroom, look.Hall) = (lodge, bedroom, hall);

        GameObject In(string model) => Hidden(CastleSetup.Put(model, inside));
        look.Steps = Enumerable.Range(1, LodgeRules.Steps).Select(i => In($"{Bedroom.HomeStep} {i}")).ToArray();
        look.Changes = Enumerable.Range(1, LodgeRules.Changes).Select(i => In($"{Bedroom.HomeChange} {i}")).ToArray();
        look.Corners = Enumerable.Range(0, Crew.Most * LodgeRules.Levels).Select(i => In($"{Bedroom.HomeCorner} {i / LodgeRules.Levels} {i % LodgeRules.Levels + 1}")).ToArray();
        look.Sketches = Enumerable.Range(1, LodgeRules.Sketches).Select(i => In($"{Bedroom.HomeSketch} {i}")).ToArray();
        look.Ropes = Enumerable.Range(0, Crew.Most).Select(i => In($"{Bedroom.HomeRope} {i}")).ToArray();
        look.Hat = In(Bedroom.HomeHat);
        look.KnockedWall = In(Bedroom.HomeKnocked);

        // On the leaf with the scratches, on the half beyond its fold.
        Door door = house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door;
        Transform handle = CastleSetup.Put(Bedroom.HomeHandle, door.Leaves[1]);
        handle.localPosition = new Vector3(-2.245f, 0f, 0f);
        handle.SetParent(door.Folds[1], true);
        look.KnockedDoor = Hidden(handle);

        look.Tally = new GameObject("Tally", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshFilter>();
        look.Tally.transform.SetParent(inside, false);
        look.Tally.transform.SetLocalPositionAndRotation(Bedroom.TallyPlace, Quaternion.LookRotation(Vector3.back));
        look.Tally.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        Hidden(look.Tally.transform);

        GameObject On(string model, float z)
        {
            Transform thing = CastleSetup.Put(model, wall);
            thing.SetLocalPositionAndRotation(new Vector3(Wall, 0f, z), Quaternion.LookRotation(Vector3.right));
            return Hidden(thing);
        }
        look.Trophies = Enumerable.Range(0, Locks.All.Length).Select(i => On($"{Bedroom.HallTrophy} {i}", i == Locks.Mouth ? TrophiesZ - TrophyApart : TrophiesZ + i * TrophyApart)).ToArray();
        look.Tools = Enumerable.Range(0, Lodge.Tools.Length).Select(i => On($"{Bedroom.HallTool} {i}", ToolsZ)).ToArray();
        look.Posters = Enumerable.Range(1, LodgeRules.Posters).Select(i => On($"{Bedroom.HallPoster} {i}", PosterZ)).ToArray();
        look.Candles = Enumerable.Range(1, LodgeRules.Candles).Select(i => On($"{Bedroom.HallCandles} {i}", CandlesZ)).ToArray();

        var weary = lodge.gameObject.AddComponent<Weary>();
        weary.Walkers = crew.Bodies.Select(b => b.GetComponentInChildren<Walker>(true)).ToArray();
        (weary.EdgeX, weary.EdgeFrom, weary.EdgeTo, weary.EdgeHigh) = (1.36f, 1.75f, 3.9f, 0.88f);
    }

    static Transform Root(Room room)
    {
        Transform root = new GameObject("What they left").transform;
        root.SetParent(room.transform, false);
        return root;
    }

    // No shadows: it is small, flat or against a wall.
    static GameObject Hidden(Transform thing)
    {
        foreach (MeshRenderer part in thing.GetComponentsInChildren<MeshRenderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        thing.gameObject.SetActive(false);
        return thing.gameObject;
    }
}
