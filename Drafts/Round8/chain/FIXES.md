# A shorter chain, softer, and everything within its reach

1. 1.55 m instead of 2 (22 percent shorter). The pull grows from nothing, only the plan counts, it bends around what stands in between, and it is wound in slowly after somebody was put elsewhere.
Assets/Scripts/Chain.cs
OLD
```
    // Between the middles of the two bodies. It pulls from a little before the end.
    public const float Length = 2f, Soft = 0.15f;
    // Newton per metre, newton per metre per second, and the most it pulls. Tried out with a quarter of a second between two computers.
    static float Stiff = 3000f, Damping = 300f, Strongest = 1500f, Blow = 15f;
```
NEW
```
    // Between the middles of the two bodies, on the plan. It pulls from a little before the end.
    public const float Length = 1.55f, Soft = 0.2f;
    // Newton per metre, newton per metre per second, and the most it pulls. Tried out with a quarter of a second between two computers.
    // Blow: metres per second apart at which feet lose their hold. More than two who walk.
    static float Stiff = 3000f, Damping = 300f, Strongest = 1500f, Blow = 4.8f;
    // Nobody walks this far past the end, so then somebody was put there. Metres per second: how fast it is wound in again, and how fast it gives way where there is no way round.
    const float PutAway = 0.6f, WindsIn = 0.8f, GivesWay = 1.6f, MostLoose = 1f;
    // Higher apart than this there is a floor between them.
    const float Storey = 1.2f;
    // Where a way round is looked for: this far beside the straight line, on both sides, at these shares of it.
    static readonly float[] Asides = { 0.35f, -0.35f, 0.75f, -0.75f, 1.1f, -1.1f, 1.5f, -1.5f, 1.9f, -1.9f }, Alongs = { 0.5f, 0.2f, 0.8f };
```
OLD
```
    float grown, tight, sinceClink, sinceTug = TugPause;
```
NEW
```
    float grown, tight, sinceClink, sinceTug = TugPause, loose;
    readonly RaycastHit[] between = new RaycastHit[8];
```
OLD
```
        (grown, tight, sinceClink) = (0f, 1f, 0f);
```
NEW
```
        (grown, tight, sinceClink, loose) = (0f, 1f, 0f, 0f);
```
OLD
```
        Vector3 way = (ghost?.Place ?? other.transform.position) - who.transform.position;
        float high = Mathf.Abs(way.y);
        way.y = 0f;
        // With a floor between them only the distance on the plan counts, otherwise nobody gets back to the stairs.
        float flat = way.magnitude, apart = high > 1.8f ? flat : Mathf.Sqrt(flat * flat + high * high), longer = apart - (Length - Soft);
        float force = 0f;
        if (longer > 0f && flat > 0.1f)
        {
            way /= flat;
            float rate = Vector3.Dot((ghost?.Speed ?? other.State.Speed) - who.State.Speed, way);
            force = Mathf.Clamp(longer * Stiff + rate * Damping, 0f, Strongest);
        }
        // Longer than a frame should last it would shoot past.
        delta = Mathf.Min(delta, 0.04f);
        ghost?.Step(Time.time, delta, way * (-force / other.Physique.Mass * delta));
        if (force / who.Physique.Mass > Blow) who.Stumble();
        return force > 0f ? way * (force / who.Physique.Mass * delta) : Vector3.zero;
    }
```
NEW
```
        Vector3 here = who.transform.position, there = ghost?.Place ?? other.transform.position, way = there - here;
        way.y = 0f;
        // Only on the plan: a ladder, a stair or a floor between them costs nothing.
        float apart = way.magnitude;
        if (apart > Length + loose + PutAway) loose = apart - Length + Soft;
        float longer = apart - loose - (Length - Soft), force = 0f;
        // Longer than a frame should last it would shoot past.
        delta = Mathf.Min(delta, 0.04f);
        Vector3 mine = Vector3.zero, theirs = Vector3.zero;
        if (longer > 0f)
        {
            way /= apart;
            float rate = Vector3.Dot((ghost?.Speed ?? other.State.Speed) - who.State.Speed, way);
            // From nothing, so that nobody feels where it begins.
            float tension = longer < Soft ? longer * longer / (2f * Soft) : longer - Soft / 2f;
            force = Mathf.Clamp(tension * Stiff + rate * Damping * Mathf.Clamp01(longer / Soft), 0f, Strongest);
            if (rate > Blow) who.Stumble();
            if (Mathf.Abs(there.y - here.y) > Storey) (mine, theirs) = (way, -way);
            else if (Bend(who, here, there, out Vector3 myCorner, out Vector3 theirCorner)) (mine, theirs) = (Towards(here, myCorner), Towards(there, theirCorner));
            else
            {
                (mine, theirs) = (way, -way);
                loose = Mathf.Min(loose + GivesWay * delta, Mathf.Max(loose, MostLoose));
            }
        }
        ghost?.Step(Time.time, delta, theirs * (force / other.Physique.Mass * delta));
        return mine * (force / who.Physique.Mass * delta);
    }

    static Vector3 Towards(Vector3 from, Vector3 to) => new Vector3(to.x - from.x, 0f, to.z - from.z).normalized;

    // Where it goes around what stands between them: a table leg, a pillar, a corner, the leaf of a door. Near is where this one is pulled to, far the other. False: there is no way round.
    bool Bend(Player who, Vector3 here, Vector3 there, out Vector3 near, out Vector3 far)
    {
        const float Thin = 0.08f;
        float wide = who.Physique.Radius * 0.9f;
        (near, far) = (there, here);
        if (IsFree(who, here, there, wide)) return true;
        // The same side for both, also on the other computer.
        Vector3 across = Vector3.Cross(Vector3.up, Towards(Bodies[0].transform.position, Bodies[1].transform.position));
        foreach (float aside in Asides)
        {
            foreach (float along in Alongs)
            {
                near = far = Vector3.Lerp(here, there, along) + across * aside;
                if (IsFree(who, here, near, wide) && IsFree(who, near, there, Thin)) return true;
            }
            // Something broad: first sideways, then past it.
            (near, far) = (here + across * aside, there + across * aside);
            if (IsFree(who, here, near, wide) && IsFree(who, near, far, wide) && IsFree(who, far, there, Thin)) return true;
        }
        (near, far) = (there, here);
        return IsFree(who, here, there, Thin);
    }

    // From above a step to the shoulders; whoever crouches is pulled under a table.
    bool IsFree(Player who, Vector3 from, Vector3 to, float wide)
    {
        const float Step = 0.35f;
        Vector3 way = to - from, low = from + Vector3.up * (Step + wide), high = from + Vector3.up * Mathf.Max(Step + wide, Mathf.Lerp(who.Physique.Tall, who.Physique.Low, who.Crouched) - wide - 0.1f);
        int count = Physics.CapsuleCastNonAlloc(low, high, wide, way.normalized, between, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (between[i].distance > 0f && !(between[i].collider is CharacterController)) return false;
        return true;
    }
```
OLD
```
        Tune.Slider("Chain/Stumble from", () => Blow, v => Blow = v, 5f, 40f);
```
NEW
```
        Tune.Slider("Chain/Stumble from (m/s)", () => Blow, v => Blow = v, 1f, 10f);
```
OLD
```
        if (now > 0.86f && tight <= 0.86f && rate > 0.1f
```
NEW
```
        if (now > Clinks && tight <= Clinks && rate > 0.1f
```
OLD
```
    const float Growing = 0.5f,
```
NEW
```
    // Just when it begins to pull.
    const float Clinks = 0.76f;
    const float Growing = 0.5f,
```
OLD
```
        if (!isSeen) return;
        Swing(Time.deltaTime);
```
NEW
```
        if (!isSeen) return;
        loose = Mathf.MoveTowards(loose, 0f, WindsIn * Time.deltaTime);
        Swing(Time.deltaTime);
```

2. The friend of the computer walks closer, or it would hang on the chain all the time.
Assets/Scripts/Partner.cs
OLD
```
    const float Behind = 1.25f, Near = 1.15f, Far = 1.6f;
```
NEW
```
    const float Behind = 1f, Near = 0.95f, Far = 1.25f;
```

3. The talk about the tight chain and the third tug counted on two metres.
Assets/Scripts/Evening.cs
OLD
```
Taut = 1.88f, Discussing = 2f, Beside = 1.4f,
```
NEW
```
Taut = Chain.Length - 0.12f, Discussing = 2f, Beside = 1.15f,
```

4. Clock room: one before and one behind the pendulum stood 1.5 m apart. Now 1.2; the bob with the big one in front of it needs 0.54 to each side.
Assets/Scripts/ClockGame.cs
OLD
```
Beside = 0.75f,
```
NEW
```
Beside = 0.6f,
```

5. Who is late for dinner is put on two chairs with the table between them, 3.4 m apart, still tied. Now it is off when the eyes open; the host says his line about it as before.
Assets/Scripts/Dinner.cs
OLD
```
        State.IsHeld = false;
        TakeSeat();
        yield return new WaitForSeconds(1.6f);
```
NEW
```
        (State.IsHeld, State.IsTied) = (false, false);
        TakeSeat();
        yield return new WaitForSeconds(1.6f);
```
