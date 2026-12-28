using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: finding things in a room and putting things in it, for every setup of a task.
public static class RoomPuzzleSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // ---- Finding

    public static Transform[] AllOf(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();

    public static Transform Of(Transform root, string name)
    {
        Transform[] found = AllOf(root, name);
        return found.Length > 0 ? found[0] : throw new ArgumentException($"{root.name} has no {name}.");
    }

    public static Transform Group(Room room, string group) => room.transform.Find(group) ?? throw new ArgumentException($"{room.Name} has no {group}.");
    public static Transform Thing(Room room, string name) => Of(Group(room, "Things"), name);
    public static Collider Solid(Room room, string name) => Of(Group(room, "Solid"), name).GetComponent<Collider>();

    // ---- Making

    public static Transform Place(Transform parent, string name, Vector3 at, Quaternion turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    public static Transform Put(string model, Transform parent, Vector3 at, Quaternion turn)
    {
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(RoomProps.Load(model))).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, turn);
        return item;
    }

    public static void Touch(GameObject thing, Component game, int number)
    {
        var handle = thing.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (game, number);
    }

    public static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Quaternion turn)
    {
        var box = Place(parent, name, at, turn).gameObject.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    static BoxCollider Box(Transform parent, string name, Vector3 at, Vector3 size, Component game, int number)
    {
        BoxCollider box = Box(parent, name, at, size, Quaternion.identity);
        Touch(box.gameObject, game, number);
        return box;
    }

    // Lies over the floor and is only there for the steps.
    public static BoxCollider Ground(Transform parent, Floor floor, Vector3 at, Vector3 size, float turn = 0f)
    {
        BoxCollider box = Box(parent, floor.ToString(), at, size, Quaternion.Euler(0f, turn, 0f));
        box.isTrigger = true;
        box.gameObject.AddComponent<Ground>().Floor = floor;
        return box;
    }

    public static Written Write(Transform parent, string name, Vector3 at, Quaternion turn, Drawing what, Written.Hand by, string words, float size, float wide)
    {
        var writing = Place(parent, name, at, turn).gameObject.AddComponent<Written>();
        (writing.What, writing.By, writing.Words, writing.Size, writing.Wide, writing.Clay) = (what, by, words, size, wide, Model.Clay());
        return writing;
    }

    // A paper with something written on it. Read from its -z.
    public static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
    {
        Transform paper = Put(RoomProps.Paper, parent, at, turn);
        (paper.name, paper.localScale) = (name, V(size.x, size.y, 1f));
        Write(parent, name + ", words", at + turn * V(0f, 0f, -0.003f), turn, Drawing.Words, by, words, letters, size.x * 0.86f);
    }
}
