using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: puts GeraldMoves on the model of Gerald, with his arms and what is in his pockets.
public static class GeraldBuild
{
    static Transform Part(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    // With his other bodies, if it has them: see Model.Grown.
    public static Face.Shape Shape(Transform part)
    {
        var filter = part.GetComponent<MeshFilter>();
        Mesh first = filter.sharedMesh;
        var all = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(first)).OfType<Mesh>().ToDictionary(m => m.name);
        // Not the first one by its name: Unity gives the first mesh of a file the name of the file.
        Mesh[] later = Enumerable.Range(1, 7).Select(i => $"{part.name} {i}").Where(all.ContainsKey).Select(n => all[n]).ToArray();
        return new Face.Shape { Filter = filter, Source = first, Others = later.Length == 0 ? later : later.Prepend(first).ToArray() };
    }

    public static GeraldMoves Moves(Transform he, Face face, Light lamp)
    {
        Transform things = CastleSetup.Put("Gerald things", he);
        var moves = he.gameObject.AddComponent<GeraldMoves>();
        (face.Skin.Others, face.Mouth.Others) = (Shape(face.Skin.Filter.transform).Others, Shape(face.Mouth.Filter.transform).Others);
        moves.Body = new GeraldBody
        {
            Root = he, Body = Part(he, "Body"), Head = Part(he, "Head"), Beard = Part(he, "Beard"), Hat = Part(he, "Hat"), Seat = Part(he, "Seat"), Face = face, Shirt = Shape(Part(he, "Shirt")),
            Lamp = lamp, Bright = lamp.intensity, Chest = Part(he, "Chest"), SeatAt = GeraldShop.Hips, HatRest = Part(he, "Hat").localPosition,
            Left = Arm(he, things, -1f, "L", GeraldThing.Spoon, GeraldThing.Book, GeraldThing.Watch), Right = Arm(he, things, 1f, "R", GeraldThing.Rag, GeraldThing.Pencil, GeraldThing.Coin),
        };
        moves.Counted = Enumerable.Range(0, 4).Select(i => Part(things, "Counted " + i).gameObject).ToArray();
        foreach (GameObject coin in moves.Counted) coin.SetActive(false);
        return moves;
    }

    static GeraldArm Arm(Transform he, Transform things, float side, string which, params GeraldThing[] own)
    {
        var arm = new GeraldArm { Side = side, Shoulder = Part(he, "Upper arm " + which), Elbow = Part(he, "Lower arm " + which), Hand = Part(he, "Hand " + which), Fingers = Shape(Part(he, "Fingers " + which)), Things = new Transform[(int)GeraldThing.Watch + 1] };
        foreach (GeraldThing thing in own)
        {
            Transform part = arm.Things[(int)thing] = Part(things, thing.ToString());
            part.SetParent(arm.Hand, false);
            part.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            part.gameObject.SetActive(false);
        }
        return arm;
    }
}
