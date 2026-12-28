using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: puts the bomb and its sign in the bedroom, between the bed and the door. Call it after LodgeSetup and before what hangs on "Bomb place".
public static class BombSetup
{
    public const string PlaceName = "Bomb place";
    // In the bedroom; its front looks at who gets out of bed and goes to the door.
    static readonly Vector3 Place = new Vector3(2.45f, 0f, -2.15f);
    const float Turn = 263f;

    public static string Models() => string.Join(", ", Bedroom.Bomb.Things().Select(t => t.name));

    public static BombLook Add(House house)
    {
        Room room = house.Rooms[NightRing.Bedroom];
        Transform place = new GameObject(PlaceName).transform;
        // Below Solid, because House only looks there for what one cannot walk through.
        place.SetParent(room.transform.Find("Solid"), false);
        place.SetPositionAndRotation(room.transform.TransformPoint(Place), room.transform.rotation * Quaternion.Euler(0f, Turn, 0f));

        Transform bomb = CastleSetup.Put(Bedroom.Bomb.Name, place), sign = CastleSetup.Put(Bedroom.Bomb.SignName, place);
        sign.localPosition = Vector3.up * SignHook;
        var look = place.gameObject.AddComponent<BombLook>();
        Transform Of(string name) => CastleSetup.Named(bomb, name);
        (look.Bomb, look.Load, look.Swing) = (bomb, Of(Bedroom.Bomb.LoadName), CastleSetup.Named(sign, Bedroom.Bomb.SwingName));
        (look.MinuteHand, look.Needle, look.Valve, look.Bell, look.Rockets, look.Hanger, look.Plunger) = (Of("Minute hand"), Of("Needle"), Of("Valve"), Of("Bell"), Of("Rockets"), Of("Hanger"), Of("Plunger"));
        look.Steps = Enumerable.Range(1, BombLook.Most).Select(i => Of($"{Bedroom.Bomb.StepName} {i}")).ToArray();
        look.Wheels = Bedroom.Bomb.WheelNames.Select(Of).ToArray();
        look.Teeth = Bedroom.Bomb.Teeth;
        look.Heights = Heights(bomb, look.Steps);

        var digits = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Bedroom.Bomb.DigitsName}.prefab").transform;
        look.Digits = Enumerable.Range(0, 10).Select(i => CastleSetup.Named(digits, $"{i}").GetComponent<MeshFilter>().sharedMesh).ToArray();
        Material clay = Model.Clay();
        look.Plates = Enumerable.Range(0, 6).Select(i =>
        {
            Transform plate = new GameObject($"Plate {i}").transform;
            plate.SetParent(CastleSetup.Named(sign, $"{Bedroom.Bomb.SlotName} {i}"), false);
            plate.gameObject.AddComponent<MeshRenderer>().sharedMaterial = clay;
            var filter = plate.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = look.Digits[0];
            // Before the first part both boards say 0.
            plate.gameObject.SetActive(i % 3 == 2);
            return filter;
        }).ToArray();

        look.Solid = new GameObject("Solid", typeof(BoxCollider)).GetComponent<BoxCollider>();
        look.Solid.transform.SetParent(place, false);
        (look.Solid.size, look.Solid.center) = (new Vector3(1.44f, 0.9f, 0.9f), Vector3.up * 0.45f);

        look.Sparks = Of(Bedroom.Bomb.SparksName).gameObject.AddComponent<Sparks>();
        (look.Sparks.One, look.Sparks.Ground, look.Sparks.Count, look.Sparks.Speed, look.Sparks.Lasts, look.Sparks.Size) = (CastleSetup.Put("Lock spark", look.Sparks.transform), bomb, 9, 1.1f, 0.42f, 0.6f);

        look.Brew = Lamp(Of("Demijohn"), new Color(0.5f, 1f, 0.35f), 1.1f, 0f);
        look.Brew.transform.localPosition = new Vector3(0.14f, 1.3f, 0.12f);
        Light above = Lamp(CastleSetup.Named(sign, Bedroom.Bomb.LampName), new Color(1f, 0.74f, 0.42f), 3.6f, 1.1f);
        room.Lamps = room.Lamps.Append(look.Brew).Append(above).ToArray();
        return look;
    }

    // Of the vault, right above it.
    const float SignHook = 5.5f;

    static Light Lamp(Transform on, Color color, float range, float bright)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(on, false);
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, color, range, bright, LightShadows.None);
        return lamp;
    }

    static float[] Heights(Transform bomb, Transform[] steps)
    {
        var heights = new float[steps.Length + 1];
        heights[0] = Bedroom.Bomb.Deck;
        for (int i = 0; i < steps.Length; i++) heights[i + 1] = Mathf.Max(heights[i], steps[i].GetComponentsInChildren<Renderer>(true).Max(r => r.bounds.max.y - bomb.position.y));
        return heights;
    }
}
