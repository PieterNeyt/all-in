using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: loose things for the open hall, the suitcase of the nerd, and what one needs to sit on the other. HallScene does the same when it makes the hall again.
public static class CarrySetup
{
    const string Holder = "Loose things";
    const int IgnoreRaycast = 2;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Where to look down from: it lands on whatever stands there.
    static readonly (string model, string name, string words, Vector3 above, float turn)[] Things =
    {
        ("Library book", "the library book", "", V(-9.1f, 1.7f, 16.3f), 20f),
        ("Puzzle candle", "the candle", "", V(-9.15f, 1.7f, 13.4f), 0f),
        ("Bedroom shoe", "the other shoe", "It is still warm.", V(3.4f, 0.8f, 2.6f), 130f),
        ("Cellar hat", "a hat", "", V(-3.2f, 0.8f, 9.5f), 40f),
        ("Cellar bucket", "the bucket", "", V(9.5f, 0.8f, 20f), 0f),
        // On the hat box, on the clock: only for two.
        ("Jam", "the last jam", "Strawberry. The label says: for two.", V(12.7f, 3.4f, 14.6f), 90f),
    };

    [MenuItem("Hotel/Parts/Carry things and each other")]
    public static void Add()
    {
        foreach (GameObject old in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Where(o => o.transform.parent == null && o.name == Holder).ToArray()) Object.DestroyImmediate(old);
        foreach (Friend old in Object.FindObjectsByType<Friend>()) Object.DestroyImmediate(old);
        CarryModels.Jam();
        Physics.SyncTransforms();
        var stage = Object.FindAnyObjectByType<Partner>();
        Transform root = new GameObject(Holder).transform;

        Transform box = New(CarryModels.HatBox(), root);
        box.position = Floor(V(12.7f, 3.4f, 14.6f));
        var solid = box.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (V(0f, CarryModels.BoxHigh / 2f, 0f), V(0.34f, CarryModels.BoxHigh, 0.34f));
        Physics.SyncTransforms();

        var carrying = root.gameObject.AddComponent<Carrying>();
        carrying.Castle = Object.FindAnyObjectByType<Fixed>();
        carrying.Things = Things.Select(t => AddThing(root, t.model, t.name, t.words, t.above, t.turn)).ToArray();
        carrying.Case = New(Load("Suitcase"), root);
        carrying.Case.localScale = Vector3.one * 0.8f;
        carrying.Case.name = "Suitcase of the nerd";
        foreach (Collider old in carrying.Case.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        OwnBody nerd = stage.Chain.Bodies[CarryRules.CaseBody];
        carrying.Case.position = nerd.Player.transform.position + V(-0.4f, 0f, 0f);

        var shoulders = root.gameObject.AddComponent<Shoulders>();
        (shoulders.Partner, shoulders.Carrying, carrying.Shoulders) = (stage, carrying, shoulders);
        shoulders.Hem = New(CarryModels.Hem(), root).gameObject;
        foreach (Renderer part in shoulders.Hem.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shoulders.Hem.SetActive(false);
        foreach (Player body in stage.Bodies)
        {
            var friend = body.gameObject.AddComponent<Friend>();
            (friend.Player, friend.Carrying) = (body, carrying);
        }
        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    static GameObject Load(string name)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (model == null) throw new FileNotFoundException($"There is no model {name}.");
        return model;
    }

    // The light of the hall is not baked for what can be moved.
    static Transform New(GameObject model, Transform parent)
    {
        var item = ((GameObject)PrefabUtility.InstantiatePrefab(model)).transform;
        item.SetParent(parent, false);
        foreach (Transform part in item.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
        return item;
    }

    static Vector3 Floor(Vector3 above)
    {
        if (!Physics.Raycast(above, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException($"There is nothing below {above}.");
        return hit.point;
    }

    static Loose AddThing(Transform root, string model, string name, string words, Vector3 above, float turn)
    {
        Transform item = New(Load(model), root);
        item.name = "Loose " + model;
        foreach (Collider old in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        Renderer[] parts = item.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        all.center -= item.position;

        var thing = item.gameObject.AddComponent<Loose>();
        (thing.Name, thing.Words, thing.Middle, thing.Down) = (name, words, all.center, -all.min.y);
        // Thrown it is a ball as high as the thing: that is how it comes to stand on the floor.
        thing.Size = all.extents.y;
        var box = item.gameObject.AddComponent<BoxCollider>();
        // Small things get a little more to hit.
        (box.center, box.size) = (all.center, Vector3.Max(all.size, Vector3.one * 0.08f));
        thing.Solid = box;
        item.SetPositionAndRotation(Floor(above) + Vector3.up * thing.Down, Quaternion.Euler(0f, turn, 0f));
        Physics.SyncTransforms();
        return thing;
    }
}
