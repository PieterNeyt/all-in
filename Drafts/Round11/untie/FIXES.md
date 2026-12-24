# Untying: hands at a knot, not in the air above it

## Assets/Editor/Models/BedRopes.cs

OLD
```
    public static Sculpt Of(int body, Paint rope, Paint end)
    {
```
NEW
```
    // Past his feet, by number of the body: the small one is as long as whoever lies beside her, or a friend kneels on those feet.
    static readonly float[] Feet = { 1.2f, 1.46f, 1.4f, 1.34f };

    // Where a friend unties him: on the mattress, at both ends of the rope around the belly and of the one around the shins, and past his feet.
    public static Vector3[] Knots(int body) => new[] { BedRopePaths.All[body][1], BedRopePaths.All[body][3] }.SelectMany(p => new[] { p[0], p[p.Length - 1] }).Select(p => V(p.x + Mathf.Sign(p.x) * 0.06f, 0.012f, p.z + Beside / 2f)).Append(V(0f, 0.012f, Feet[body])).ToArray();

    public static void Add(Model model, int body, Paint rope, Paint end)
    {
        model.Part("Ropes", null, Vector3.zero, Of(body, rope, end));
        Vector3[] knots = Knots(body);
        for (int i = 0; i < knots.Length; i++) model.Joint($"Knot {i}", null, knots[i], Quaternion.Euler(0f, i == 4 ? 180f : knots[i].x < 0f ? 90f : -90f, 0f));
    }

    public static Sculpt Of(int body, Paint rope, Paint end)
    {
```

OLD
```
        for (int i = 0; i < 3; i++) Lean.Cord(s, rope, Enumerable.Range(0, 8).Select(k => knot + Quaternion.Euler(i * 24f - 24f, i * 62f, 20f - i * 20f) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.018f, 0f)).ToArray(), _ => 0.011f, 4);

```
NEW
```
        Vector3[] knots = Knots(body);
        // The rope runs on to the knots beside him, and between his legs to the one past his feet.
        Vector3 shins = paths[3][paths[3].Length / 2];
        Lean.Cord(s, rope, new[] { shins, V(0f, shins.y * 0.6f, shins.z + 0.05f), V(0f, 0.014f, shins.z + 0.12f), V(0f, 0.014f, (shins.z + knots[4].z) / 2f + 0.06f), knots[4] }, _ => Radius, 5);
        for (int i = 0; i < 4; i++)
        {
            Vector3[] path = paths[i < 2 ? 1 : 3];
            Vector3 from = i % 2 == 0 ? path[0] : path[path.Length - 1];
            Lean.Cord(s, rope, new[] { V(from.x, 0.014f, from.z), Vector3.Lerp(V(from.x, 0.014f, from.z), knots[i], 0.5f), knots[i] }, _ => Radius, 5);
        }
        foreach (Vector3 at in knots.Append(knot))
            for (int i = 0; i < 3; i++) Lean.Cord(s, rope, Enumerable.Range(0, 8).Select(k => at + Quaternion.Euler(i * 24f - 24f, i * 62f, 20f - i * 20f) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.018f, 0f)).ToArray(), _ => 0.011f, 4);

```

## Assets/Editor/Models/BedroomNight.cs

OLD
```
m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(0, Rope, RopeEnd))
```
NEW
```
m => BedRopes.Add(m, 0, Rope, RopeEnd)
```

OLD
```
m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(1, Rope, RopeEnd))
```
NEW
```
m => BedRopes.Add(m, 1, Rope, RopeEnd)
```

OLD
```
m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(2, Rope, RopeEnd))
```
NEW
```
m => BedRopes.Add(m, 2, Rope, RopeEnd)
```

OLD
```
m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(3, Rope, RopeEnd))
```
NEW
```
m => BedRopes.Add(m, 3, Rope, RopeEnd)
```

## Assets/Scripts/Night/TiedPoses.cs

OLD
```
    const float Begins = 4f;

```
NEW
```
    const float Begins = 4f, Bends = 2.5f, LooksAt = 45f;

```

OLD
```
    readonly Face[] faces = new Face[Crew.Most];

```
NEW
```
    readonly Face[] faces = new Face[Crew.Most];
    // Of whoever unties somebody: how far he is down at it, and which knot.
    readonly float[] bends = new float[Crew.Most];
    readonly Transform[] knots = new Transform[Crew.Most];
    Transform[][] places;

```

OLD
```
faces[i] = Walkers[i].GetComponent<Face>();

```
NEW
```
faces[i] = Walkers[i].GetComponent<Face>();
        places = Tied.Ropes.Select(r => r.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Knot ")).ToArray()).ToArray();

```

OLD
```
            if (!Night.Now.IsTied(i) || !Crew.Now.Bodies[i].gameObject.activeSelf) continue;

```
NEW
```
            if (!Crew.Now.Bodies[i].gameObject.activeSelf)
            {
                bends[i] = 0f;
                continue;
            }
            if (!Night.Now.IsTied(i))
            {
                // Nobody sees his own body bend, his eyes stay where they are.
                if (i != Crew.Now.Me) Help(i);
                continue;
            }
            bends[i] = 0f;

```

OLD
```
            Seen.Face(Walkers[i], faces[i], Crew.Now.Bodies[i].Eye.rotation);
        }
    }

```
NEW
```
            Seen.Face(Walkers[i], faces[i], Crew.Now.Bodies[i].Eye.rotation);
        }
    }

    void Help(int body)
    {
        Player who = Crew.Now.Bodies[body];
        int friend = who.Works ? LooksAtRopes(who) : -1;
        if (friend >= 0 && bends[body] == 0f) knots[body] = Untying.Nearest(places[friend], Tied.Ropes[friend].transform.position, Enumerable.Range(0, Crew.Most).Where(i => i != friend && Night.Now.IsTied(i)).Select(i => Tied.Ropes[i].transform.position).ToArray(), who.transform.position);
        bends[body] = Mathf.MoveTowards(bends[body], friend >= 0 ? 1f : 0f, Time.deltaTime * Bends);
        if (bends[body] > 0f) Untying.Pose(Walkers[body], knots[body], bends[body], Time.time);
    }

    // Over the network comes only that he keeps the key down, and where he looks.
    int LooksAtRopes(Player who)
    {
        int found = -1;
        float least = LooksAt;
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!Night.Now.IsTied(i) || places[i].Length == 0) continue;
            Vector3 eye = who.Eye.position, middle = Tied.Ropes[i].transform.position;
            float off = Vector3.Angle(who.Eye.forward, middle - eye);
            if ((middle - eye).magnitude < Player.HandsReach && off < least) (found, least) = (i, off);
        }
        return found;
    }

```

OLD
```
using UnityEngine;

// Everybody who is tied
```
NEW
```
using System.Linq;
using UnityEngine;

// Everybody who is tied
```

## Assets/Scripts/Player.cs

OLD
```
PushAgain = 0.4f, HandsReach = 3.5f;
```
NEW
```
PushAgain = 0.4f;
    public const float HandsReach = 3.5f;
```
