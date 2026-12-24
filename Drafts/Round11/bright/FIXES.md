# bright: the rooms of the ring, the last minute and the demon

## 1. Every room can lift its bounced light, and has a least light that comes from everywhere

## Assets/Scripts/RoomLight.cs

OLD
```
NumberOf = Shader.PropertyToID("_RoomNumber");
```
NEW
```
NumberOf = Shader.PropertyToID("_RoomNumber"), LeastOf = Shader.PropertyToID("_RoomLeast");
```

OLD
```
    [Range(0f, 1f)] public float Power = 1f;
```
NEW
```
    [Range(0f, 1f)] public float Power = 1f;
    // How much stronger than it was worked out.
    public float Gain = 1f;
    // Linear. Reaches every corner, from above a little more than from below.
    [ColorUsage(false, true)] public Color Least = Color.clear;
```

OLD
```
    static readonly Vector4[] half = new Vector4[Most], page = new Vector4[Most];
```
NEW
```
    static readonly Vector4[] half = new Vector4[Most], page = new Vector4[Most], least = new Vector4[Most];
```

OLD
```
            power[count++] = own.Power;
```
NEW
```
            least[count] = own.Least * own.Power;
            power[count++] = own.Gain * own.Power;
```

OLD
```
        Shader.SetGlobalFloatArray(PowerOf, power);
```
NEW
```
        Shader.SetGlobalFloatArray(PowerOf, power);
        Shader.SetGlobalVectorArray(LeastOf, least);
```

## Assets/Editor/NightSetup.cs

OLD
```
    // Before the foot of the bed, with the eyes on the door.
```
NEW
```
    // Bounced light of the ring and the dining hall: how much stronger than worked out, and the least light. Tried out with Drafts/Round11/bright/Check.
    static readonly (int room, float gain, float least)[] Bounced = { (2, 5f, 0.4f), (3, 8f, 0.7f), (5, 8f, 0.6f), (6, 5f, 0.5f), (9, 8f, 0.6f), (NightRing.Dining, 8f, 1f) };
    static readonly Color Moonlight = new Color(1f, 1.1f, 1.3f);
    // Before the foot of the bed, with the eyes on the door.
```

OLD
```
        rooms[NightRing.Hall] = hall.GetComponent<Room>();
```
NEW
```
        rooms[NightRing.Hall] = hall.GetComponent<Room>();
        foreach ((int room, float gain, float least) in Bounced)
        {
            var light = rooms[room].GetComponent<RoomLight>();
            (light.Gain, light.Least) = (gain, Moonlight * least);
        }
```

## 2. In the last minute the bounced light goes down for each room apart

## Assets/Scripts/Midnight.cs

OLD
```
    static float DimmedAt(float at)
```
NEW
```
    public static float DimmedAt(float at)
```

## Assets/Scripts/Night/NightClock.cs

OLD
```
    const float Elsewhere = 0.3f, High = 5f, Dying = 0.6f;
```
NEW
```
    const float Elsewhere = 0.3f, High = 5f, Dying = 0.6f;
    // How much of what the hall loses the other rooms lose: the way to the door stays visible.
    const float Milder = 0.5f;
```

OLD
```
    float over;
```
NEW
```
    (RoomLight light, float share)[] bounced;
    float over;
```

OLD
```
            .SelectMany(room => room.Lamps.Select((lamp, i) => (lamp, lamp.intensity, i, room.Lamps.Length))).ToArray();
```
NEW
```
            .SelectMany(room => room.Lamps.Select((lamp, i) => (lamp, lamp.intensity, i, room.Lamps.Length))).ToArray();
        bounced = House.Now.Rooms.Select((room, i) => (room, share: i == Ring.Hall ? 1f : Milder, i)).Where(r => r.room != null && r.i != Night.Now.Bedroom)
            .Select(r => (r.room.GetComponent<RoomLight>(), r.share)).ToArray();
```

OLD
```
        if (House.Now.Here == Night.Now.Bedroom) Shader.SetGlobalFloat(Dimmed, 0f);
```
NEW
```
        // Midnight dims everything alike; here every room has its own part.
        Shader.SetGlobalFloat(Dimmed, 0f);
        float dimmed = Midnight.DimmedAt(DialRules.Lamps(left, over));
        foreach ((RoomLight light, float share) in bounced) light.Power = 1f - share * dimmed;
```

## 3. A faint light that only reaches the demon

## Assets/Scripts/Night/DemonLook.cs

OLD
```
    public Light Lamp;
```
NEW
```
    public Light Lamp;
    // Only lights him, beside and above whoever looks, so that he is a figure in any dark.
    public Light Sheen;
```

OLD
```
        DropHat(delta);
    }

    void Change(
```
NEW
```
        DropHat(delta);
        Shine();
    }

    void Shine()
    {
        Vector3 way = Vector3.ProjectOnPlane(Crew.Now.View.transform.position - transform.position, Vector3.up).normalized;
        Sheen.transform.position = transform.position + way * 1.3f + Vector3.Cross(Vector3.up, way) * 0.9f + Vector3.up * 2.4f;
        // His clothes get darker and he gets larger.
        Sheen.intensity = Mathf.Lerp(3f, 5f, danger);
    }

    void Change(
```

## Assets/Editor/Models/Demon.cs

OLD
```
using UnityEngine;
using static DemonBody;
```
NEW
```
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static DemonBody;
```

OLD
```
    const int Last = 3;
```
NEW
```
    const int Last = 3;
    // Light Layer 1 of the project: nothing else is in it.
    const uint Layer = 2;
```

OLD
```
        look.Lamp = lamp;
```
NEW
```
        look.Lamp = lamp;
        var sheen = new GameObject("Sheen").AddComponent<Light>();
        sheen.transform.SetParent(root.transform, false);
        (sheen.type, sheen.range, sheen.color, sheen.shadows) = (LightType.Point, 5f, new Color(1f, 0.9f, 0.82f), LightShadows.None);
        sheen.GetUniversalAdditionalLightData().renderingLayers = Layer;
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>(true)) part.renderingLayerMask |= Layer;
        look.Sheen = sheen;
```
