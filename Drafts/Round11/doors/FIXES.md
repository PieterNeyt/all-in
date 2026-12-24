# doors

After all of parts3.txt and repair1. New files: Assets/Scripts/LeafRules.cs, Assets/Editor/HalfDoors.cs, Assets/Editor/HalfLeaf.cs.

## 1. A leaf is solid also while it is open

Everybody within 2.5 m walked through it until it was shut. Now it moves the player of this computer out of its way, and waits for everybody else.

Assets/Scripts/Door.cs
OLD
```
    const float Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
```
NEW
```
    const float Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
    // Between a body and the hinge line of a leaf, metres per second that a leaf moves somebody, and degrees per second when it was held back.
    const float Thick = 0.1f, Shoves = 3.5f, Returns = 200f;
    // The hunter gives way to no leaf: it goes along with him, further than it opens by itself.
    const float HunterWide = 0.4f, Furthest = 110f;
```
OLD
```
    Quaternion[] rests;
    Collider[] solids;
```
NEW
```
    Quaternion[] rests;
    // For every leaf in degrees: where it is, and where it would be if nobody stood in the way.
    float[] turned, wanted;
    float[] lengths;
    Collider[] solids;
```
OLD
```
    public bool IsShut => !Now.IsOpen && swung <= 0f;
```
NEW
```
    public bool IsShut => !Now.IsOpen && swung <= 0f && Array.TrueForAll(turned, t => t <= 0f);
    // Where the hunter walks in this room.
    [NonSerialized] public Vector3? Hunter;
```
OLD
```
        rests = Array.ConvertAll(Leaves, l => l.localRotation);
```
NEW
```
        rests = Array.ConvertAll(Leaves, l => l.localRotation);
        (turned, wanted) = (new float[Leaves.Length], new float[Leaves.Length]);
        lengths = Array.ConvertAll(Leaves, l =>
        {
            var box = l.GetComponentInChildren<BoxCollider>();
            return Mathf.Abs(box.center.x) + box.size.x / 2f;
        });
```
OLD
```
        float before = swung;
        // An old hinge
```
NEW
```
        // An old hinge
```
OLD
```
        if (swung != before) Pose();
        if (!IsShut) return;
        if (before > 0f && !isSlammed) Say(Thud);
```
NEW
```
        bool wasShut = IsShut;
        for (int i = 0; i < Leaves.Length; i++) Turn(i);
        if (!IsShut) return;
        if (!wasShut && !isSlammed) Say(Thud);
```
OLD
```
    // A leaf that moves would catch people, so whoever is near walks through it until it is shut.
```
NEW
```
    // What moves would catch people, so near a door Unity leaves them alone and Clear keeps them out of the leaves.
```
OLD
```
    void Pose()
    {
        float shaking = Mathf.Clamp01(1f - (Time.time - tried) / Trying);
        for (int i = 0; i < Leaves.Length; i++)
        {
            // The second leaf comes a moment later.
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swung * 1.15f - i * 0.15f)) * Widest + Mathf.Sin(Time.time * 70f) * 0.7f * shaking;
            float side = Mathf.Sign(transform.InverseTransformPoint(Leaves[i].position).x);
            Leaves[i].localRotation = rests[i] * Quaternion.Euler(0f, side * (Now.IsToFront ? open : -open), 0f);
        }
    }
```
NEW
```
    // At once where it belongs.
    void Pose()
    {
        for (int i = 0; i < Leaves.Length; i++)
        {
            turned[i] = wanted[i] = Open(i);
            Hang(i);
        }
    }

    // The second leaf comes a moment later.
    float Open(int leaf) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swung * 1.15f - leaf * 0.15f)) * Widest;

    void Turn(int leaf)
    {
        float open = Open(leaf), next = Mathf.MoveTowards(turned[leaf], open, Mathf.Abs(open - wanted[leaf]) + Returns * Time.deltaTime);
        wanted[leaf] = open;
        foreach (CharacterController person in passing) if (person != null && person.enabled) next = Clear(leaf, next, person);
        if (Hunter is Vector3 him && swung >= 1f) next = Mathf.Clamp(Held(leaf, next, Beside(leaf, him), HunterWide), 0f, Furthest);
        if (next == turned[leaf]) return;
        turned[leaf] = next;
        Hang(leaf);
    }

    void Hang(int leaf)
    {
        float shaking = Mathf.Clamp01(1f - (Time.time - tried) / Trying), open = turned[leaf] + Mathf.Sin(Time.time * 70f) * 0.7f * shaking;
        Leaves[leaf].localRotation = rests[leaf] * Quaternion.Euler(0f, SideOf(leaf) * (Now.IsToFront ? open : -open), 0f);
    }

    float SideOf(int leaf) => Mathf.Sign(transform.InverseTransformPoint(Leaves[leaf].position).x);

    // As LeafRules sees it.
    Vector2 Beside(int leaf, Vector3 place)
    {
        Vector3 to = transform.InverseTransformPoint(place) - transform.InverseTransformPoint(Leaves[leaf].position);
        return new Vector2(-SideOf(leaf) * to.x, Now.IsToFront ? to.z : -to.z);
    }

    // As far as it can turn before it touches somebody.
    float Held(int leaf, float next, Vector2 at, float room) => LeafRules.Held(at, turned[leaf], next, lengths[leaf], room);

    // Whoever plays here steps aside for it. For everybody else it waits: on his own computer he does the same.
    float Clear(int leaf, float next, CharacterController person)
    {
        float room = person.radius + Thick, length = lengths[leaf];
        if (person.TryGetComponent(out Player player) && player.Walks)
        {
            // Never into the leaf where it is now, and no faster than somebody steps out of the way of where it goes.
            Vector2 at = Beside(leaf, person.transform.position), step = LeafRules.Step(at, turned[leaf], length, room, LeafRules.SideOf(at, turned[leaf]));
            at += step;
            step += Vector2.ClampMagnitude(LeafRules.Dodge(at, turned[leaf], next, length, room, Now.IsOpen), Shoves * Time.deltaTime);
            if (step != Vector2.zero) player.StepAside(transform.TransformDirection(-SideOf(leaf) * step.x, 0f, Now.IsToFront ? step.y : -step.y));
        }
        return Mathf.Clamp(Held(leaf, next, Beside(leaf, person.transform.position), room), 0f, Widest);
    }

    // The end of a leaf, for whoever has to walk around it.
    public Vector3 EndOf(int leaf) => Leaves[leaf].TransformPoint(-SideOf(leaf) * lengths[leaf], 0f, 0f);
```

Assets/Scripts/Player.cs
OLD
```
    float blocked;
    string told = "";
```
NEW
```
    float blocked;
    int walkedAt = -1;
    string told = "";
```
OLD
```
    // A tug at the waist: half a step, and the knees give.
```
NEW
```
    // On his own feet, and moved by this computer.
    public bool Walks => Time.frameCount - walkedAt <= 1;

    // A door that comes past.
    public void StepAside(Vector3 step) => body.Move(step + (body.isGrounded ? Vector3.down * StepHeight : Vector3.zero));

    // A tug at the waist: half a step, and the knees give.
```
OLD
```
        bool isLow = crouch || height < Physique.Tall && IsBelowSomething();
```
NEW
```
        walkedAt = Time.frameCount;
        bool isLow = crouch || height < Physique.Tall && IsBelowSomething();
```

## 2. An open leaf goes along with the hunter

Assets/Scripts/Night/House.cs
OLD
```
        ulong now = Line.State.Open;
        foreach (RoomDoor door in Doors)
        {
```
NEW
```
        ulong now = Line.State.Open;
        int his = Hunter.Now.State.Mood == HunterMood.Away ? -1 : Hunter.Now.State.At.Room;
        foreach (RoomDoor door in Doors)
        {
            door.Door.Hunter = door.Room == his ? Him.transform.position : null;
```

## 3. The trial scripts walk around an open leaf

Assets/Scripts/Night/NightHands.cs
OLD
```
            for (int k = 0; k < way.Count && isThere; k++) isThere = await Straight(House.Now.World(new RoomSpot(goal.Room, way[k])), k == way.Count - 1 ? near : Corner);
```
NEW
```
            for (int k = 0; k < way.Count && isThere; k++)
            {
                Vector3 to = House.Now.World(new RoomSpot(goal.Room, way[k]));
                // A door has two of them.
                for (int past = 0; past < 2 && isThere && PastLeaf(to) is Vector3 end; past++) isThere = await Straight(end, Corner);
                isThere = isThere && await Straight(to, k == way.Count - 1 ? near : Corner);
            }
```
OLD
```
    // The stare and the scares take the control for a moment and give it back.
```
NEW
```
    // The map of a room does not know open leaves. Beyond the end of the first one that is in the way, or null.
    static Vector3? PastLeaf(Vector3 to)
    {
        Vector3 from = Mine.transform.position;
        Vector3? best = null;
        for (int port = 0; port < House.Ports(Here); port++)
        {
            Door door = House.Now.DoorOf(Here, port);
            if (door.Swung <= 0f) continue;
            for (int i = 0; i < door.Leaves.Length; i++)
            {
                Vector3 hinge = door.Leaves[i].position, along = Flat(door.EndOf(i) - hinge), beyond = hinge + along + along.normalized * 0.65f;
                if (!Crosses(from, to, hinge, hinge + along + along.normalized * Around)) continue;
                if (best == null || Flat(beyond - from).magnitude < Flat(best.Value - from).magnitude) best = beyond;
            }
        }
        return best;
    }

    // Seen from above.
    static bool Crosses(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float Side(Vector3 p, Vector3 q, Vector3 r) => (q.x - p.x) * (r.z - p.z) - (q.z - p.z) * (r.x - p.x);
        return Side(a, b, c) * Side(a, b, d) < 0f && Side(c, d, a) * Side(c, d, b) < 0f;
    }

    // The stare and the scares take the control for a moment and give it back.
```

## 4. Two leaves instead of one, so that they pass before whoever opens

Assets/Editor/NightSetup.cs
OLD
```
        Mesh dark = Dark();
```
NEW
```
        Mesh dark = Dark();
        HalfDoors.Begin();
```
OLD
```
        made.Door.SwingTime = DoorTime;
```
NEW
```
        made.Door.SwingTime = DoorTime;
        if (made.Door.Leaves.Length == 1) HalfDoors.Halve(made.Door);
```

Assets/Editor/NightBegin.cs
OLD
```
        // On the inside of the leaf, in the places of the leaf itself.
        Put("Night scratches", house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door.Leaves[0], Vector3.zero, 0f);
```
NEW
```
        // On the inside of the right leaf. They were drawn from 1.01 to 2.24 m on a door in one piece.
        Put("Night scratches", house.Doors.First(d => d.Room == NightRing.Bedroom && d.Port == NightRing.ToHall).Door.Leaves[1], V(-2.245f, 0f, 0f), 0f);
```
