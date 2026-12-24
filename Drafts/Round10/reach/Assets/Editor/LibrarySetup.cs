using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Puts what can be touched at the shelves on the library that stands in the scene of the castle.
public static class LibrarySetup
{
    const float Up = 4.7f, Front = 7.98f, Foot = 0.16f, Shelf = 0.44f;

    // Which wall, how far along it, on which floor and on which shelf. All between the knees and the eyes of the smallest.
    static readonly (int wall, float along, float floor, int shelf)[] Places = { (0, 1.7f, 0f, 3), (7, -1.2f, 0f, 2), (4, 0.4f, Up, 3), (6, -1.3f, Up, 2) };

    public static void Add(Room room)
    {
        Transform own = new GameObject("Shelves").transform;
        own.SetParent(room.transform, false);
        var things = own.gameObject.AddComponent<LibraryThings>();
        (things.Case, things.Ladder) = (Of(Of(room.transform, "Library secret case"), "Case"), Of(room.transform, "Library ladder"));
        Transform solid = room.transform.Find("Solid");
        (things.CaseSolid, things.LadderSolid) = (Of(solid, "Secret case").GetComponent<Collider>(), Of(solid, "Ladder").GetComponent<Collider>());
        Touch(things.CaseSolid.gameObject, things, LibraryThings.CaseHandle);
        Touch(things.LadderSolid.gameObject, things, LibraryThings.LadderHandle);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/Library book.prefab");
        if (model == null) throw new FileNotFoundException("There is no model Library book.");
        things.Books = new Transform[Places.Length];
        things.Floors = Array.ConvertAll(Places, p => p.floor);
        for (int i = 0; i < Places.Length; i++)
        {
            (int wall, float along, float floor, int shelf) = Places[i];
            Quaternion way = Quaternion.Euler(0f, wall * 45f, 0f), inward = way * Quaternion.Euler(0f, 180f, 0f);
            float high = floor + Foot + shelf * Shelf;
            Transform book = things.Books[i] = ((GameObject)PrefabUtility.InstantiatePrefab(model)).transform;
            book.SetParent(own, false);
            book.SetLocalPositionAndRotation(way * new Vector3(along, high, Front), inward);
            // Wider than the book, and in front of the shelves: nobody has to aim.
            var box = new GameObject("Touch the book").AddComponent<BoxCollider>();
            box.transform.SetParent(own, false);
            box.transform.SetLocalPositionAndRotation(way * new Vector3(along, high + 0.17f, Front - 0.02f), inward);
            box.size = new Vector3(0.34f, 0.5f, 0.2f);
            Touch(box.gameObject, things, LibraryThings.FirstBook + i);
        }
    }

    static Transform Of(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new ArgumentException($"{root.name} has no {name}.");

    static void Touch(GameObject thing, LibraryThings owner, int number)
    {
        // The game that was here left its own.
        if (!thing.TryGetComponent(out Handle handle)) handle = thing.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (owner, number);
    }
}
