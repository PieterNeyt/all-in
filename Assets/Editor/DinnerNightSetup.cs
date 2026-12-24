using System;
using System.Linq;
using UnityEngine;

// Editor: the game after dinner. What jumps, falls and lights up when the door slams and when a card lies right.
public static class DinnerNightSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(GameObject root, Room dining, DinnerTable table, DinnerShow show, Gait host, Door hallDoor)
    {
        var night = root.AddComponent<DinnerNight>();
        (night.Table, night.Host, night.HallDoor, night.HostChair) = (table, host, hallDoor, table.HostChair);
        (night.Chairs, night.PlaceCards, night.Helmets) = (table.Chairs, show.PlaceCards, show.Helmets);
        (night.Cards, night.LidPlates) = (show.Cards, show.LidPlates);
        (night.Lamps, night.Bounce) = (dining.Lamps, dining.GetComponentInChildren<RoomLight>(true));
        if (night.Bounce == null) throw new InvalidOperationException("The dining hall has no RoomLight.");
        Move(table.HostChair);
        night.Loose = dining.Things.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Place setting").ToArray();
        if (night.Loose.Length != DinnerRules.Chairs + 1) throw new InvalidOperationException($"{night.Loose.Length} place settings, not {DinnerRules.Chairs + 1}.");
        foreach (Transform setting in night.Loose) Move(setting);

        // Just before where the leaf comes in.
        night.Guard = new GameObject("Nobody leaves").AddComponent<BoxCollider>();
        night.Guard.transform.SetParent(root.transform, false);
        night.Guard.transform.position = dining.transform.TransformPoint(V(0f, 1.5f, -13.3f));
        (night.Guard.size, night.Guard.enabled) = (V(20f, 6f, 0.3f), false);

        night.Dust = DinnerLay.Put("Dinner dust", dining.transform, Vector3.zero, 0f);
        Move(night.Dust);
        night.TableLight = Spot(dining, "Light on the table", V(0f, 7.2f, 1f), 100f);
        night.FifthLight = Spot(dining, "Light on the fifth place", V(0f, 5f, -8.35f), 40f);
        (night.ChairSigns, night.Boards) = (show.LitSigns.Select(sign => sign.transform).ToArray(), table.Boards);
        night.WrongLights = new[] { "Light on the wrong chair", "Light on the guest" }.Select(name =>
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(dining.transform, false);
            (lamp.type, lamp.color, lamp.range, lamp.shadows, lamp.enabled) = (LightType.Point, new Color(1f, 0.42f, 0.25f), 1.8f, LightShadows.None, false);
            return lamp;
        }).ToArray();
        night.PlaceFlames = DinnerRules.Pictures.Select(_ =>
        {
            Transform candle = DinnerLay.Put("Dinner place candle", dining.transform, V(0f, 1f, 0f), 0f);
            Move(candle);
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(candle, false);
            lamp.transform.localPosition = V(0f, 0.2f, 0f);
            (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, new Color(1f, 0.66f, 0.32f), 2.6f, 0f, LightShadows.None);
            candle.gameObject.SetActive(false);
            return candle;
        }).ToArray();
    }

    // What moves in the game cannot be one with the room.
    static void Move(Transform thing)
    {
        foreach (Transform part in thing.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
    }

    static Light Spot(Room room, string name, Vector3 place, float wide)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(room.transform, false);
        lamp.transform.localPosition = place;
        lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        (lamp.type, lamp.spotAngle, lamp.innerSpotAngle, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Spot, wide, wide * 0.6f, new Color(1f, 0.8f, 0.55f), 12f, 0f, LightShadows.None);
        return lamp;
    }

    public static void MakeModels()
    {
        Paint grit = Paint.Of("#8d8577", 0.05f), wax = Paint.Of("#e9dcc0", 0.45f, 0f, 0.12f);
        DinnerLay.Make("Dinner dust", s =>
        {
            var random = new System.Random(5);
            float Any(float from, float to) => from + (to - from) * (float)random.NextDouble();
            for (int i = 0; i < 420; i++)
            {
                float size = i % 9 == 0 ? Any(0.012f, 0.03f) : Any(0.003f, 0.008f);
                s.Box(grit, V(Any(-6f, 6f), Any(0f, 3.5f), Any(-15f, 11f)), V(size, size * Any(0.4f, 1f), size), size * 0.2f, Quaternion.Euler(Any(0f, 90f), Any(0f, 90f), 0f), 1);
            }
        });
        DinnerLay.Make("Dinner place candle", s =>
        {
            s.Lathe(wax, Vector3.zero, Vector3.up, 16, new Vector2(0.022f, 0f), new Vector2(0.02f, 0.09f), new Vector2(0.012f, 0.094f), new Vector2(0f, 0.09f));
            s.Lathe(Castle.Light, V(0f, 0.1f, 0f), Vector3.up, 12, new Vector2(0.004f, 0f), new Vector2(0.011f, 0.014f), new Vector2(0.006f, 0.034f), new Vector2(0f, 0.052f));
        });
    }
}
