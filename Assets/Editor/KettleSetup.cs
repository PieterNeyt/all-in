using System;
using System.Linq;
using UnityEngine;

// Editor: puts the kettle at its spot in the witch room, with its lamp and what is solid about it, what goes in it on the shelves, and the pages of the witch book. Called after RitualSetup.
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
        kettle.Flames = pot.GetComponentsInChildren<Transform>().Where(t => t.name == KettleModels.FlameName).ToArray();
        kettle.SootMarks = CastleSetup.Named(pot, KettleModels.SootName).gameObject;
        kettle.SootMarks.SetActive(false);
        kettle.Shelf = Shelves.Select(s => Fill(room, s.good, s.lies)).ToArray();
        AddPages(room);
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

    static readonly Quaternion Upright = Quaternion.identity;

    // How each lies on its place, seen from there.
    static readonly (Good good, (Vector3 at, Quaternion turn)[] lies)[] Shelves =
    {
        (Good.Salt, new[] { (new Vector3(-0.085f, 0f, 0.03f), Upright), (new Vector3(0.09f, 0f, -0.03f), Quaternion.Euler(0f, 130f, 0f)) }),
        (Good.Knuckles, new[] { (new Vector3(-0.1f, 0f, 0.02f), Upright), (new Vector3(0.005f, 0f, -0.05f), Quaternion.Euler(0f, 80f, 0f)), (new Vector3(0.105f, 0f, 0.03f), Quaternion.Euler(0f, 200f, 0f)) }),
        // On its belly, along the tray.
        (Good.Tail, new[] { (new Vector3(-0.165f, 0.024f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.right)) }),
        (Good.ToadSweat, new[] { (new Vector3(-0.12f, 0f, 0.02f), Upright), (new Vector3(0.01f, 0f, -0.06f), Quaternion.Euler(0f, 70f, 0f)), (new Vector3(0.125f, 0f, 0.03f), Quaternion.Euler(0f, 160f, 0f)) }),
        (Good.ColdMoon, new[] { (new Vector3(-0.12f, 0f, -0.03f), Quaternion.Euler(0f, -14f, 0f)), (new Vector3(-0.03f, 0f, 0.05f), Upright), (new Vector3(0.05f, 0f, -0.05f), Quaternion.Euler(0f, 20f, 0f)), (new Vector3(0.13f, 0f, 0.02f), Quaternion.Euler(0f, 9f, 0f)) }),
        (Good.WidowsBlush, new[] { (new Vector3(-0.125f, 0f, 0.03f), Upright), (new Vector3(0.01f, 0f, -0.05f), Quaternion.Euler(0f, 100f, 0f)), (new Vector3(0.13f, 0f, 0.02f), Quaternion.Euler(0f, 220f, 0f)) }),
        (Good.Nightshade, Bunch), (Good.Thistle, Bunch),
    };
    // Leaning to all sides in a crock.
    static (Vector3 at, Quaternion turn)[] Bunch => new[] { 20f, 140f, 260f }.Select(turn => (Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 0.018f, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(9f, 0f, 0f))).ToArray();

    static Ingredient Fill(Room room, Good good, (Vector3 at, Quaternion turn)[] lies)
    {
        Transform place = CastleSetup.Named(room, WitchJars.PlaceOf + good);
        foreach ((Vector3 at, Quaternion turn) in lies) CastleSetup.Put(Goods.Of(good).Name, place).SetLocalPositionAndRotation(at, turn);
        var solid = place.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new Vector3(0f, 0.12f, 0f), new Vector3(0.38f, 0.24f, 0.2f));
        var ingredient = place.gameObject.AddComponent<Ingredient>();
        ingredient.What = good;
        return ingredient;
    }

    static void AddPages(Room room)
    {
        Transform book = CastleSetup.Named(room, WitchBook.Name), pages = new GameObject("Witch pages", typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider)).transform;
        pages.SetParent(book, false);
        // Read from its -z, with the reader before the lectern.
        pages.SetLocalPositionAndRotation(WitchBook.Lies, WitchBook.Leans * Quaternion.LookRotation(Vector3.down, Vector3.back));
        var ink = pages.GetComponent<MeshRenderer>();
        (ink.sharedMaterial, ink.shadowCastingMode) = (Model.Clay(), UnityEngine.Rendering.ShadowCastingMode.Off);
        var solid = pages.GetComponent<BoxCollider>();
        (solid.center, solid.size) = (new Vector3(0f, 0f, -0.04f), new Vector3(2f * WitchPage.Wide, 2f * WitchPage.Deep, 0.12f));
        pages.gameObject.AddComponent<WitchPage>();
    }
}
