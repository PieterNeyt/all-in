using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the cage with the soul in it, and its flight. After GeraldSetup, because it is him, and after LastDaySetup, that makes the mirrored bedroom.
public static class SoulSetup
{
    const float GripWide = 0.52f;
    // An empty place in the mirrored bedroom, by LastDaySetup.
    const string Place = "Soul cage";

    static Transform Part(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    public static string Models()
    {
        return Model.Report(SoulCageModel.Make(), 60000);
    }

    public static void Add(House house)
    {
        int room = System.Array.FindIndex(house.Rooms, r => r != null && r.transform.Find(Place) != null);
        if (room < 0) throw new System.InvalidOperationException($"No room has a place '{Place}': LastDaySetup.Add has to come before SoulSetup.Add.");
        var cage = new GameObject("Cage of the soul").AddComponent<SoulCage>();
        cage.transform.SetParent(house.Rooms[room].transform.Find(Place), false);
        cage.Room = room;
        cage.All = new GameObject("All").transform;
        cage.All.SetParent(cage.transform, false);
        Transform model = CastleSetup.Put("Soul cage", cage.All);
        Transform[] Many(string name, int count) => Enumerable.Range(0, count).Select(i => Part(model, $"{name} {i}")).ToArray();
        (cage.Swing, cage.Crown, cage.Bars, cage.Hoops, cage.Padlocks, cage.Wraps) = (Part(model, "Swing"), Part(model, "Crown"), Many("Bar", SoulPlace.Bars), Many("Hoop", SoulPlace.Hoops * 2), Many("Padlock", SoulPlace.Hoops), Many("Wrap", SoulPlace.Hoops));

        var grip = new GameObject("Grip");
        grip.transform.SetParent(cage.All, false);
        var solid = grip.AddComponent<CapsuleCollider>();
        (solid.radius, solid.height, solid.center) = (GripWide, SoulPlace.High + 0.5f, Vector3.up * (SoulPlace.Base + SoulPlace.High / 2f));
        grip.AddComponent<SoulGrip>().Cage = cage;

        cage.Soul = Soul(cage.All);
        var flight = cage.gameObject.AddComponent<SoulFlight>();
        flight.Cage = cage;
        flight.Maid = CastleSetup.Put("Cleaning lady", cage.transform).GetComponent<MaidLook>();
    }

    static SoulBody Soul(Transform on)
    {
        var soul = new GameObject("Soul").AddComponent<SoulBody>();
        soul.transform.SetParent(on, false);
        soul.transform.localPosition = Vector3.up * SoulPlace.Hips;
        Transform he = CastleSetup.Put("Gerald at the window", soul.transform);
        if (PrefabUtility.IsPartOfPrefabInstance(he)) PrefabUtility.UnpackPrefabInstance(he.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        he.localPosition = -SoulPlace.GeraldHips;
        Transform seat = Part(he, "Seat");
        Object.DestroyImmediate(seat.GetComponent<MeshRenderer>());
        var face = he.gameObject.AddComponent<Face>();
        face.Find();
        var lamp = new GameObject("Soul light").AddComponent<Light>();
        lamp.transform.SetParent(soul.transform, false);
        lamp.transform.localPosition = new Vector3(0f, 0.45f, 0.42f);
        (lamp.type, lamp.range, lamp.intensity, lamp.color, lamp.shadows) = (LightType.Point, 7f, 2.6f, new Color(0.5f, 0.86f, 1f), LightShadows.None);
        GeraldMoves moves = GeraldBuild.Moves(he, face, lamp);
        (soul.He, soul.Body) = (he, moves.Body);
        Object.DestroyImmediate(moves);

        Material[] Both(string kind) => new[] { SoulCageModel.Look("Soul depth" + kind, "All In/Soul", true), SoulCageModel.Look("Soul light" + kind, "All In/Soul", false) };
        Material[] whole = Both(""), hem = Both(" hem");
        soul.Parts = he.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer part in soul.Parts)
        {
            part.sharedMaterials = part.name == "Shirt" ? hem : whole;
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var veil = new GameObject("Veil", typeof(MeshFilter), typeof(MeshRenderer));
        veil.transform.SetParent(soul.transform, false);
        soul.VeilLook = veil.GetComponent<MeshRenderer>();
        soul.VeilLook.sharedMaterial = SoulCageModel.Look("Soul veil", "All In/Soul veil", false);
        soul.VeilLook.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        soul.Veil = new SoulVeil { Filter = veil.GetComponent<MeshFilter>() };
        return soul;
    }
}
