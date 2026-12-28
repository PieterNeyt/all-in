using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The lobby in the scene of the menu: four places before the front door, the four bodies, and the light on them.
public static class LobbySetup
{
    // The floor before the door, in the castle.
    const float Floor = 3f, Row = -15.05f;
    // Yours a little in front.
    static readonly Vector3[] Spots = { V(-0.72f, Floor, Row - 0.2f), V(0.78f, Floor, Row - 0.1f), V(-2.25f, Floor, Row), V(2.3f, Floor, Row) };
    static readonly string[] Cases = { "Suitcase pink", "Suitcase black", "Suitcase teal", "Suitcase green" };
    // The number of People.Friends of every Speaker.
    static readonly int[] Friends = { 1, 0, 2, 3 };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static LobbyStage Add(Transform castle)
    {
        var stage = new GameObject("Lobby stage").AddComponent<LobbyStage>();
        Transform root = stage.transform;
        root.SetParent(castle, false);
        stage.View = New("View", root, V(0f, Floor + 0.75f, -22.6f));
        stage.View.localRotation = Quaternion.LookRotation(V(0f, Floor + 0.68f, Row) - stage.View.localPosition);

        Transform lamps = New("Lamps", root, Vector3.zero);
        stage.Lamps = lamps.gameObject;
        // From the left before them, as if the moon and a lantern were there: the faces have to be read.
        Light key = Spot("Key", lamps, V(-3.4f, Floor + 3.6f, -21.5f), V(0f, Floor + 1.1f, Row), 52f, 15f, 62f, new Color(1f, 0.74f, 0.5f));
        (key.shadows, key.shadowStrength) = (LightShadows.Soft, 0.75f);
        Spot("Fill", lamps, V(4.6f, Floor + 1.6f, -20.5f), V(0.6f, Floor + 1.1f, Row), 60f, 13f, 20f, new Color(0.55f, 0.62f, 1f));

        foreach (float side in new[] { -1f, 1f }) Put("Floor candle", root, V(side * 3.3f, Floor, -14.95f), side * 40f);

        stage.Places = Spots.Select((at, i) => New("Place " + i, root, at)).ToArray();
        stage.Candles = Spots.Select((at, i) => Luggage(root, at, i)).ToArray();
        stage.Bodies = new Gait[Crew.Most];
        stage.Highs = new float[Crew.Most];
        for (int i = 0; i < Crew.Most; i++) stage.Bodies[i] = Body(root, (Speaker)i, out stage.Highs[i]);
        stage.Doors = new[] { MenuScene.Limb(castle, "Door L"), MenuScene.Limb(castle, "Door R") };
        stage.Within = Way(root);
        return stage;
    }

    static Transform New(string name, Transform parent, Vector3 place)
    {
        Transform made = new GameObject(name).transform;
        made.SetParent(parent, false);
        made.localPosition = place;
        return made;
    }

    static Transform Put(string model, Transform parent, Vector3 place, float turn, float size = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        if (prefab == null) throw new InvalidOperationException("No model " + model);
        Transform made = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        made.SetParent(parent, false);
        made.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        made.localScale = Vector3.one * size;
        return made;
    }

    static Light Spot(string name, Transform parent, Vector3 from, Vector3 to, float angle, float range, float intensity, Color color)
    {
        Light light = MenuScene.Glow(name, parent, from, range, intensity);
        light.transform.localRotation = Quaternion.LookRotation(to - from);
        (light.type, light.spotAngle, light.innerSpotAngle, light.color) = (LightType.Spot, angle, angle * 0.6f, color);
        return light;
    }

    // Somebody's case is here already, with candles before it: the place waits for him. The one who comes stands next to it.
    static Light Luggage(Transform root, Vector3 at, int which)
    {
        float side = Mathf.Sign(at.x);
        Vector3 place = at + V(side * 0.52f, 0f, 0.2f);
        Put(Cases[which] + " film", root, place, side * 14f, 0.85f);
        Put("Candle cluster", root, place + V(side * 0.12f, 0f, -0.36f), which * 70f, 0.8f);
        return MenuScene.Glow("Candle light", root, place + V(side * 0.05f, 0.45f, -0.6f), 2.6f, 1.6f);
    }

    static Gait Body(Transform root, Speaker who, out float high)
    {
        var body = new GameObject(Plan.Names[(int)who]);
        body.transform.SetParent(root, false);
        body.transform.localPosition = Spots[(int)who];
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{People.Friends[Friends[(int)who]].Name}.prefab"));
        Gait gait = FriendSetup.AddGait(body, model, who, 11 + (int)who);
        gait.Face = gait.Walker.gameObject.AddComponent<Face>();
        gait.Face.Find();
        // Lets the mouth move with the voice of the player.
        StorySetup.AddVoice(gait, who);
        high = model.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y) - body.transform.position.y + 0.12f;
        return gait;
    }

    // Behind the doors: dark walls, and one warm light deep inside.
    static Light Way(Transform root)
    {
        Paint dark = Paint.Of("#140d0c", 0.05f);
        var s = new Sculpt();
        foreach (float side in new[] { -1f, 1f }) s.Box(dark, V(side * 2.35f, Floor + 2.5f, -7f), V(0.1f, 2.8f, 6.2f), 0.02f);
        s.Box(dark, V(0f, Floor + 2.5f, -0.9f), V(2.4f, 2.8f, 0.1f), 0.02f);
        s.Box(dark, V(0f, Floor - 0.05f, -7f), V(2.4f, 0.05f, 6.2f), 0.02f);
        s.Box(dark, V(0f, Floor + 5.2f, -7f), V(2.4f, 0.1f, 6.2f), 0.02f);
        MenuScene.Part("Behind the door", root, Vector3.zero, s).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        return MenuScene.Glow("Light within", root, V(0f, Floor + 2.6f, -6.5f), 12f, 30f);
    }
}
