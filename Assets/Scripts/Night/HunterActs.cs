using UnityEngine;

// Which gesture belongs to this moment, only from what is on the line: his mood, his place, the door or the hiding place he is at. So every computer sees the same one, and nothing is sent for it.
public class HunterActs
{
    // From the hinges of a cupboard, in metres: with an ear against it, and how far his head is before his feet, both early and late. Seconds after which he makes room for the leaf. And back from a door that comes to him.
    const float EarFrom = 0.5f, EarFromLate = 1.2f, HeadBefore = 0.3f, HeadBeforeLate = 0.65f, MakesRoom = 2.6f, Beside = 2f, Arrives = 1.3f, Lags = 0.2f, Pulls = 0.5f;
    // Seconds after which he stands, and how long the gestures last.
    const float Stands = 0.15f, Misses = 1.8f, Hears = 1.1f, Trailing = 2.6f, Rests = 3f;
    // In metres: when he reaches for you, from where it is a miss, and how much further away again.
    const float ReachesFrom = 2.5f, ReachesAt = 1.5f, WasNear = 1.9f, Slipped = 0.5f, NearEnough = 3.2f;
    const float Gate = 0.95f, HandleHigh = 1.05f, WallHigh = 1.2f, NoseHigh = 1.65f, Cell = 2.5f;
    // How far he steps to a door at most and what he keeps before him, back from a leaf, and stays behind when he hears something.
    const float ToDoor = 0.45f, Arm = 0.6f, ArmLate = 0.9f, AtHandleLate = 1.25f, FromBench = 0.3f, LongArm = 0.52f, Halts = 0.34f, Behind = 0.3f;

    static readonly DemonDoes[] early = { DemonDoes.Collar, DemonDoes.HandsBack, DemonDoes.Dusts, DemonDoes.HandsBack }, later = { DemonDoes.Collar, DemonDoes.Sniffs, DemonDoes.Listens, DemonDoes.Dusts }, half = { DemonDoes.HoldsArm, DemonDoes.Sniffs, DemonDoes.HoldsArm, DemonDoes.Listens }, whole = { DemonDoes.Sniffs, DemonDoes.Listens };

    static readonly RaycastHit[] hits = new RaycastHit[16];
    readonly HunterCastle castle;
    DemonAct act;
    HunterMood mood;
    int prey = -1, chased = -1, before = -1;
    Vector3 stood, edge, leaf;
    // From those hinges, for as long as he is near them.
    float keeps;
    Transform swings;
    float stands, since, missed = float.PositiveInfinity, near = float.PositiveInfinity, far, trails, rests, ahead, aheadRate;
    bool isFirstLook, isOut, wasOpening;

    public HunterActs(HunterCastle castle) => this.castle = castle;

    public DemonAct Act => act;
    // In metres and metres per second: how far he is drawn before or behind the place he has.
    public float Ahead => ahead;
    public float AheadRate => aheadRate;
    // In seconds: how slowly his shoulders come round.
    public float Turns { get; private set; } = 0.1f;

    public void Forget()
    {
        (act, mood, prey, chased, before, isOut) = (default, HunterMood.Away, -1, -1, -1, false);
        (stands, since, missed, near, trails, rests, ahead, aheadRate, wasOpening, keeps) = (0f, 0f, float.PositiveInfinity, float.PositiveInfinity, 0f, 0f, 0f, 0f, false, 0f);
    }

    // At the bedroom he only stands like this for somebody he is not after: a noise of whoever is tied.
    public static bool IsPeeking(HunterState state) => state.Mood == HunterMood.Stares && state.Chased < 0;
    // Degrees of the door, this many seconds after he came to it.
    public static float Ajar(float since) => since > 0.45f && since < 2.6f ? 22f : 0f;

    // At is where he is drawn, in the world.
    public void Step(float delta, HunterState state, Vector3 at, Quaternion heading, float looks)
    {
        since += delta;
        missed += delta;
        stands = (state.At.At - stood).sqrMagnitude < 1e-6f ? stands + delta : 0f;
        stood = state.At.At;
        far = state.Prey >= 0 && Crew.Now.Bodies[state.Prey].gameObject.activeSelf ? Vector3.ProjectOnPlane(Crew.Now.Bodies[state.Prey].transform.position - at, Vector3.up).magnitude : float.PositiveInfinity;
        // He had you nearly, and now you are in a cupboard, behind your door or out of sight.
        if (mood == HunterMood.Hunts && state.Mood is HunterMood.Stares or HunterMood.Searches && near < NearEnough) missed = 0f;
        if (state.Mood != mood || state.Prey != prey)
        {
            isFirstLook = state.Mood == HunterMood.Hunts && chased != state.Prey && Night.Now.Danger < 1f;
            (since, near) = (0f, float.PositiveInfinity);
        }
        if (state.Mood == HunterMood.Hunts)
        {
            // Out of his hand while he ran.
            if (near < WasNear && far > near + Slipped && missed > Rests) (missed, near) = (0f, far);
            near = Mathf.Min(near, far);
        }
        bool wasHeard = mood == HunterMood.Wanders && state.Mood == HunterMood.Listens;
        if (wasHeard) isOut = true;
        else if (state.Mood != HunterMood.Listens) isOut = false;
        (mood, prey, chased) = (state.Mood, state.Prey, state.Chased);

        DemonAct next = Choose(state, at, heading, looks);
        next.Since = next.Does == act.Does ? act.Since + delta : 0f;
        act = next;
        if (act.Does is DemonDoes.Ear or DemonDoes.Opens) keeps = act.Does == DemonDoes.Opens || act.Since > MakesRoom ? edge.magnitude + Mathf.Lerp(HeadBefore, HeadBeforeLate, looks) : Mathf.Lerp(EarFrom, EarFromLate, looks);
        else if (state.Mood == HunterMood.Searches && stands == 0f) ComeTo(state, looks);
        float step = act.Does switch
        {
            DemonDoes.Handle when IsPulled(state, at) => -Free(at, heading, Pulls),
            DemonDoes.Handle or DemonDoes.Peeks => Mathf.Clamp(Vector3.Dot(act.At - at, heading * Vector3.forward) - Mathf.Lerp(Arm, act.Does == DemonDoes.Peeks ? ArmLate : AtHandleLate, looks), -Mathf.Lerp(Behind, Pulls, looks), ToDoor),
            DemonDoes.Ear or DemonDoes.Opens => -Free(at, heading, OffLeaf(at, heading)),
            DemonDoes.Under => -Free(at, heading, FromBench + 0.14f * looks),
            DemonDoes.Gap => -Free(at, heading, LongArm * looks),
            _ => isOut && since < Halts ? -Behind : state.Mood is HunterMood.Hunts or HunterMood.Drags || state.IsAtDoor ? 0f : -Mathf.Max(Nose(at, heading, looks), Free(at, heading, OffLeaf(at, heading))),
        };
        ahead = Mathf.SmoothDamp(ahead, step, ref aheadRate, act.Does == DemonDoes.Opens ? 0.1f : step == -Behind ? 0.13f : step != 0f ? 0.2f : 0.3f, Mathf.Infinity, delta);
        Turns = act.Does == DemonDoes.Looks && act.Since < 1.3f ? 0.5f : 0.1f;
    }

    DemonAct Choose(HunterState state, Vector3 at, Quaternion heading, float looks)
    {
        var next = new DemonAct { Hand = 1 };
        if (state.Mood is HunterMood.Away or HunterMood.Drags || state.Scared > 0f || state.Dazed > 0f) return next;
        if (missed < Misses)
        {
            (next.Does, next.Much) = (DemonDoes.Misses, stands > Stands ? 1f : 0f);
            return next;
        }
        if (state.IsAtDoor) return AtDoor(next, DemonDoes.Handle, state, at, heading);
        if (IsPeeking(state)) return AtDoor(next, DemonDoes.Peeks, state, at, heading);
        if (state.Mood == HunterMood.Waits) return Before(next, state, heading);
        if (state.Mood == HunterMood.Hunts && isFirstLook && since < HunterRules.FirstLook(Night.Now.Danger) + 0.15f)
        {
            next.Does = DemonDoes.Looks;
            return next;
        }
        if (Doorway(ref next, state, at, heading)) return next;
        if (state.Mood == HunterMood.Hunts)
        {
            if (looks >= DemonGait.OnArms || far > ReachesFrom) return next;
            (next.Does, next.At, next.Much, next.Hand) = (DemonDoes.Reaches, Crew.Now.Bodies[state.Prey].transform.position + Vector3.up * 1.2f, Mathf.InverseLerp(ReachesFrom, ReachesAt, far), looks > 0.5f ? 0 : 1);
            return next;
        }
        // The body of the rules turns to where the noise was; his ear is ahead of it.
        if (state.Mood == HunterMood.Listens && (stands > Stands || isOut && since < Hears)) return Still(next, state, DemonDoes.Listens);
        if (state.Mood == HunterMood.Searches && stands > Stands) return Still(next, state, DemonDoes.Sniffs);
        if (state.Mood == HunterMood.Wanders && stands > Stands)
        {
            DemonDoes[] from = looks < 0.2f ? early : looks < HourRules.Half ? later : looks < 0.9f ? half : whole;
            return Still(next, state, from[Chance(state.At, 2f) % from.Length]);
        }
        if (state.Mood is HunterMood.Wanders or HunterMood.Searches && stands == 0f) Trail(ref next, state, at, heading, looks);
        return next;
    }

    static DemonAct Still(DemonAct next, HunterState state, DemonDoes does)
    {
        (next.Does, next.Hand) = (does, Chance(state.At, 2f) / 7 % 2);
        return next;
    }

    // The same number for this spot on every computer.
    static int Chance(RoomSpot at, float perMetre)
    {
        unchecked
        {
            uint mixed = Night.Now.State.Seed * 2654435761u + (uint)at.Room * 73856093u + (uint)Mathf.RoundToInt(at.At.x * perMetre) * 19349663u + (uint)Mathf.RoundToInt(at.At.z * perMetre) * 83492791u;
            mixed = (mixed ^ mixed >> 15) * 2246822519u;
            return (int)((mixed ^ mixed >> 13) & 0xffffff);
        }
    }

    static int NearestPort(RoomSpot at)
    {
        int best = -1;
        float least = float.PositiveInfinity;
        for (int port = 0; port < House.Ports(at.Room); port++)
        {
            float length = (House.Now.PortOf(at.Room, port).At - at.At).sqrMagnitude;
            if (length < least) (best, least) = (port, length);
        }
        return best;
    }

    // The hand on the free edge of the nearest leaf.
    static DemonAct AtDoor(DemonAct next, DemonDoes does, HunterState state, Vector3 at, Quaternion heading)
    {
        Door door = House.Now.DoorOf(state.At.Room, NearestPort(state.At));
        Vector3 end = door.EndOf(0);
        if (door.Leaves.Length > 1 && Vector3.Dot(door.EndOf(1) - at, heading * Vector3.right) > Vector3.Dot(end - at, heading * Vector3.right)) end = door.EndOf(1);
        float aside = Vector3.Dot(end - at, heading * Vector3.right);
        (next.Does, next.Hand, next.Out, next.Much) = (does, aside < -0.15f ? 0 : 1, heading * Vector3.back, state.Chased >= 0 ? 1f : 0f);
        next.At = new Vector3(end.x, at.y + HandleHigh, end.z);
        return next;
    }

    DemonAct Before(DemonAct next, HunterState state, Quaternion heading)
    {
        HidePlace place = castle.HideOf(state.Before);
        Transform inside = place.transform;
        next.Out = inside.forward;
        next.Hand = state.Before % 2;
        if (place.Leaf == null)
        {
            next.Does = place.Kind == HideKind.Low ? DemonDoes.Under : DemonDoes.Gap;
            return next;
        }
        Vector3 hinge = inside.InverseTransformPoint(place.Leaf.position);
        (leaf, swings) = (next.At = inside.TransformPoint(0f, 0f, hinge.z), place.Leaf);
        if (before != state.Before || state.IsOpening && !wasOpening) edge = place.Leaf.InverseTransformPoint(inside.TransformPoint(-hinge.x, hinge.y, hinge.z));
        (before, wasOpening) = (state.Before, state.IsOpening);
        next.Does = DemonDoes.Ear;
        if (!state.IsOpening) return next;
        Vector3 end = place.Leaf.TransformPoint(edge);
        // His left is on the side where x of the place is positive.
        (next.Does, next.Hand, next.At) = (DemonDoes.Opens, hinge.x > 0f ? 1 : 0, new Vector3(end.x, inside.position.y + HandleHigh + 0.1f, end.z) + inside.forward * 0.05f);
        return next;
    }

    static bool Doorway(ref DemonAct next, HunterState state, Vector3 at, Quaternion heading)
    {
        int port = NearestPort(state.At);
        RoomSpot door = House.Now.PortOf(state.At.Room, port);
        Transform room = House.Now.Rooms[state.At.Room].transform;
        Vector3 middle = room.TransformPoint(door.At), off = Vector3.ProjectOnPlane(middle - at, Vector3.up);
        if (off.sqrMagnitude > Gate * Gate || !House.Now.IsDoorOpen(state.At.Room, port)) return false;
        Vector3 across = room.rotation * Quaternion.Euler(0f, door.Turn, 0f) * Vector3.right;
        // Which hand takes the post is a matter of the door.
        next.Hand = port % 2;
        float right = Vector3.Dot(across, heading * Vector3.right) * (next.Hand == 0 ? -1f : 1f);
        next.At = middle + across * (Mathf.Sign(right) * House.Now.DoorOf(state.At.Room, port).Opening.x / 2f) + Vector3.up * 1.5f;
        (next.Does, next.Much) = (DemonDoes.Doorway, Mathf.SmoothStep(0f, 1f, 1f - off.magnitude / Gate));
        return true;
    }

    // Now and then, for a few steps, along what is beside him.
    void Trail(ref DemonAct next, HunterState state, Vector3 at, Quaternion heading, float looks)
    {
        if (act.Does != DemonDoes.Trails)
        {
            rests += Time.deltaTime;
            trails = 0f;
            if (rests < Rests || Chance(state.At, 1f / Cell) % 5 > 1) return;
        }
        trails += Time.deltaTime;
        int hand = act.Does == DemonDoes.Trails ? act.Hand : Chance(state.At, 1f / Cell) / 11 % 2;
        Vector3 aside = heading * (hand == 0 ? Vector3.left : Vector3.right);
        float most = Mathf.Lerp(0.72f, 1.05f, looks);
        if (trails > Trailing || !Physics.Raycast(at + Vector3.up * WallHigh, aside, out RaycastHit hit, most, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController || Vector3.Dot(hit.normal, -aside) < 0.8f)
        {
            rests = act.Does == DemonDoes.Trails ? 0f : Rests - 0.4f;
            return;
        }
        (next.Does, next.Hand, next.At, next.Out) = (DemonDoes.Trails, hand, hit.point, hit.normal);
        next.Much = Mathf.SmoothStep(0f, 1f, trails / 0.5f) * Mathf.SmoothStep(0f, 1f, (Trailing - trails) / 0.4f);
    }

    // The longer his neck the further he stays from what is before him.
    static float Nose(Vector3 at, Quaternion heading, float looks)
    {
        float needs = Mathf.Lerp(0.3f, 0.75f, looks);
        return looks < HourRules.Half || !Physics.Raycast(at + Vector3.up * NoseHigh, heading * Vector3.forward, out RaycastHit hit, needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController ? 0f : needs - hit.distance;
    }

    // The next cupboard, already on his way to it: his head is there before his feet.
    void ComeTo(HunterState state, float looks)
    {
        foreach (HunterPlace place in castle.Places(state.At.Room))
        {
            HidePlace hide = castle.HideOf(place.Code);
            if (place.Code == before || hide.Leaf == null || Vector3.ProjectOnPlane(place.Front - state.At.At, Vector3.up).magnitude > Arrives) continue;
            Transform inside = hide.transform;
            (leaf, swings) = (inside.TransformPoint(0f, 0f, inside.InverseTransformPoint(hide.Leaf.position).z), hide.Leaf);
            keeps = Mathf.Lerp(EarFrom, EarFromLate, looks) + Lags * Mathf.Lerp(HunterRules.LookSpeed, HunterRules.LookSpeedLate, Night.Now.Danger);
            return;
        }
    }

    // The cupboard he was last at, less the more he has turned away from it.
    float OffLeaf(Vector3 at, Quaternion heading)
    {
        Vector3 to = Vector3.ProjectOnPlane(leaf - at, Vector3.up);
        return to.sqrMagnitude > Beside * Beside ? 0f : Mathf.Max(0f, keeps - to.magnitude) * Mathf.Clamp01(1.5f * Vector3.Dot(to.normalized, heading * Vector3.forward));
    }

    static bool IsPulled(HunterState state, Vector3 at)
    {
        Door door = House.Now.DoorOf(state.At.Room, NearestPort(state.At));
        return door.IsOneWay && door.transform.InverseTransformPoint(at).z < 0f;
    }

    // Behind him there may be a wall.
    float Free(Vector3 at, Quaternion heading, float wanted)
    {
        int count = Physics.RaycastNonAlloc(at + Vector3.up * 0.9f, heading * Vector3.back, hits, wanted + 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            // The leaf that he opens comes past there.
            if (swings == null || !hits[i].transform.IsChildOf(swings)) wanted = Mathf.Min(wanted, Mathf.Max(0f, hits[i].distance - 0.3f));
        return wanted;
    }
}
