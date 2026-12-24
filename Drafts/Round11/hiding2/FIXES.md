# hiding2: what a player cannot click, and what the trial does wrong
After all of parts2.txt.

## 1. The locks hung half a metre behind the shut door: now just before its leaves
## Assets/Editor/GeraldSetup.cs

OLD
```
        for (int i = 0; i < house.Rooms.Length; i++)
            for (int port = 0; house.Rooms[i] != null && port < NightRing.Ports(i); port++) AddLock(house.Rooms[i].At(NightRing.PortName(i, port)), i, port);
```
NEW
```
        foreach (House.RoomDoor one in house.Doors) AddLock(one.Door.transform, one.Room, one.Port);
```

## 2. Who can touch the lock can also work on it: the leaves stand 0.6 m inside the port
## Assets/Scripts/Night/Locks.cs

OLD
```
    const float LetsGo = 1.4f, Reach = 2.6f;
```
NEW
```
    const float LetsGo = 1.4f, Reach = 3f;
```

## 3. What the dot is on goes before what was aimed at: the broom kept the crowbar and the dynamite
## Assets/Scripts/TouchRules.cs

OLD
```
    public const float Wide = 25f, Stays = 5f, Refused = 12f;
```
NEW
```
    public const float Wide = 25f, Stays = 5f, Ahead = 6f, Refused = 12f;
```

## Assets/Scripts/Player.cs

OLD
```
        Vector3 feet = transform.position;
        int count = Physics.OverlapBoxNonAlloc(feet + Vector3.up * (TouchRules.Above - half),
```
NEW
```
        Vector3 feet = transform.position;
        IUsable ahead = Physics.Raycast(Eye.position, Eye.forward, out RaycastHit hit, TouchRules.Along(Eye.forward), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() : null;
        int count = Physics.OverlapBoxNonAlloc(feet + Vector3.up * (TouchRules.Above - half),
```

OLD
```
 - (usable == aimed ? TouchRules.Stays : 0f);
```
NEW
```
 - (usable == ahead ? TouchRules.Ahead : usable == aimed ? TouchRules.Stays : 0f);
```

## 4. Only for the trials: long things are tried at both ends too, and what cannot be touched is explained and photographed
## Assets/Scripts/Night/NightHands.cs

OLD
```
                    if (Aimed != null) instead = $"{Aimed.GetType().Name} \"{Prompts.Words(Aimed.Prompt)}\"";
                }
                if (stands.Count > 0) break;
            }
        throw new Trouble($"cannot touch {what} from any of {stood} places, a click is for {instead}");
    }
```
NEW
```
                    instead = $"{(Aimed == null ? "nothing" : $"{Aimed.GetType().Name} \"{Prompts.Words(Aimed.Prompt)}\"")}; {WhyNot(solid, place, spot)}";
                }
            }
        Shoot($"cannot touch {what}");
        await Frame();
        throw new Trouble($"cannot touch {what} from any of {stood} places, a click is for {instead}");
    }

    static string WhyNot(Collider solid, Vector3 place, RoomSpot spot)
    {
        Transform room = House.Now.Rooms[Here].transform;
        string dot = Physics.Raycast(Mine.Eye.position, Mine.Eye.forward, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? $"{hit.collider.name} of {hit.collider.transform.root.name} at {hit.distance:0.00} m" : "nothing";
        return $"in {Name(Here)} he stands at {At.At:0.00} and wanted {spot.At:0.00}, it is at {room.InverseTransformPoint(solid.transform.TransformPoint(place)):0.00} and says \"{UsableOf(solid).Prompt}\", the dot is on {dot}";
    }
```

## 5. The wall of the hall ran on behind the front door: after the bang nobody could walk out
## Assets/Editor/GeraldSetup.cs

OLD
```
        var front = new GameObject("Great door").AddComponent<GreatDoor>();
```
NEW
```
        BoxCollider wall = hall.GetComponentsInChildren<BoxCollider>(true).First(b => b.name == "Wall" && Flat(b.transform.localPosition).magnitude < 0.1f);
        foreach (float side in new[] { -1f, 1f })
        {
            BoxCollider beside = UnityEngine.Object.Instantiate(wall, wall.transform.parent);
            beside.name = "Wall";
            beside.transform.localPosition += Vector3.right * (side * 7.6f);
            beside.size = new Vector3(wall.size.x, wall.size.y, 10.8f);
        }
        UnityEngine.Object.DestroyImmediate(wall.gameObject);
        var front = new GameObject("Great door").AddComponent<GreatDoor>();
```

OLD
```
    static void AddGreatDoor(Transform hall)
```
NEW
```
    static Vector3 Flat(Vector3 at) => new Vector3(at.x, 0f, at.z);

    static void AddGreatDoor(Transform hall)
```
