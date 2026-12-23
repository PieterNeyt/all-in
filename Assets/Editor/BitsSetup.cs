using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: lays out what the friends pick up for their bits: a candlestick and the case of the bro to lift, and a stamp on the desk.
// The words "weight" and "desk" in a name are how NpcCast finds them.
public static class BitsSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Parts/Things of the friends")]
    public static void Add()
    {
        foreach (NpcProp old in Object.FindObjectsByType<NpcProp>()) Object.DestroyImmediate(old.gameObject);
        Physics.SyncTransforms();
        Room[] rooms = Object.FindAnyObjectByType<NpcCast>().Rooms;
        Room hall = rooms.First(r => r.Name == "Hall"), friends = rooms.First(r => r.Name == "Bedroom of the friends");
        Weight("Dining hall candlestick", "Weight candlestick", hall, V(11.7f, 0f, 2.4f), 0f, 1f, V(0f, 0.22f, 0f), false);
        Weight("Suitcase", "Weight case", hall, V(3.6f, 0f, 1.05f), 0f, 0.8f, V(0f, 0.522f, 0f), true);
        Weight("Suitcase", "Weight case", friends, V(2.9f, 0f, -4.25f), 0f, 0.8f, V(0f, 0.522f, 0f), true);

        NpcProp stamp = Put(Stamp(), "Stamp", hall, V(-8.2f, 1.6f, 5.05f), 90f, 1f);
        (stamp.For, stamp.Grip) = (NpcAct.Stamp, V(0f, 0.09f, 0f));
        // The handle goes on where the fingers point.
        stamp.InHand = Quaternion.identity;
        EditorSceneManager.MarkSceneDirty(hall.gameObject.scene);
    }

    static void Weight(string model, string name, Room room, Vector3 place, float turn, float scale, Vector3 grip, bool hangs)
    {
        NpcProp weight = Put(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab"), name, room, place + Vector3.up * 0.5f, turn, scale);
        (weight.For, weight.Grip, weight.Hangs, weight.InHand) = (NpcAct.Curl, grip, hangs, Quaternion.Euler(90f, 0f, 0f));
    }

    // On whatever is below that place.
    static NpcProp Put(GameObject model, string name, Room room, Vector3 above, float turn, float scale)
    {
        Vector3 from = room.transform.TransformPoint(above);
        if (!Physics.Raycast(from, Vector3.down, out RaycastHit below, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) throw new System.InvalidOperationException($"Nothing to put {name} on in {room.Name}.");
        var item = (GameObject)PrefabUtility.InstantiatePrefab(model);
        item.name = name;
        // Below what NpcCast looks through.
        item.transform.SetParent(room.Things != null ? room.Things : room.transform, false);
        item.transform.SetPositionAndRotation(below.point, Quaternion.Euler(0f, room.transform.eulerAngles.y + turn, 0f));
        item.transform.localScale = Vector3.one * scale;
        foreach (Collider old in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        foreach (Transform part in item.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
        return item.AddComponent<NpcProp>();
    }

    static GameObject Stamp()
    {
        var model = new Model("Friends stamp");
        var s = new Sculpt();
        s.Box(Paint.Of("#1b1512", 0.3f), V(0f, 0.012f, 0f), V(0.035f, 0.012f, 0.026f), 0.004f, null, 1);
        s.Lathe(Paint.Of("#7a3a1c", 0.6f), V(0f, 0.022f, 0f), Vector3.up, 14, new Vector2(0.02f, 0f), new Vector2(0.011f, 0.018f), new Vector2(0.012f, 0.05f), new Vector2(0.021f, 0.072f), new Vector2(0.018f, 0.088f), new Vector2(0f, 0.094f));
        model.Part("Stamp", null, Vector3.zero, s);
        return model.Save();
    }
}
