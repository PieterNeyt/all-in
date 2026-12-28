using UnityEngine;

// How the bomb goes along: on the luggage trolley of the night porter, with a brass rail around it. Whoever leads has one end. Before him it turns with his eyes; with his back to it, it comes after him, through every door that he went through.
// It stands on its wheels, also when nobody has it, and shakes over every joint in the floor.
public class BombBody
{
    // Of the trolley, in metres: from the middle to the rail at its ends and at its sides, how high that is, how far the wheels are from the middle, and how high its axles are.
    public const float RailLong = 0.98f, RailWide = 0.47f, RailHigh = 0.94f, WheelAt = 0.72f, AxleHigh = 0.1f;
    // From its middle to the feet of whoever leads, and how much of that gives. Before the front door he still has to reach that: TouchRules.Far.
    const float Far = 1.3f, Gives = 0.1f, PushesBack = 4f, Caught = 0.5f, Frees = 1.2f;
    // Two balls stand for it: this far from the middle, this wide and this high above their floor.
    const float Ball = 0.42f, BallWide = 0.41f, BallHigh = 0.85f;
    // It looks where he looks, up to these angles; over them he has turned his back to it.
    const float Whole = 70f, None = 115f, Swings = 150f, Follows = 7f;
    const float Lifts = 0.09f, Blends = 0.4f;
    // Whoever has it before him sees past it: it goes a little to the left of him.
    const float ToTheLeft = 0.36f;
    // The spring that holds it upright, and how far it leans when it speeds up.
    const float Stiff = 46f, Damped = 4.6f, Leans = 1.5f, MostTilt = 11f, LurchSpeed = 75f;
    // Around the line from one end to the other: between these two the others walk along.
    const float Middle = 0.62f, RingInside = 0.64f, RingOutside = 0.95f, Draws = 5f;
    static readonly Collider[] around = new Collider[48];
    static readonly RaycastHit[] hits = new RaycastHit[32];

    Transform bomb;
    SphereCollider probe;
    // In the world: its middle at the height of the poles.
    Vector3 place, speed, from;
    // The way from whoever leads to its middle, and the slope of the poles. In degrees.
    float along, turning, slope, slopeFrom, since = 10f, stride, stuck, free;
    // Of the end that he has and of the other one.
    float near, far, nearSpeed, farSpeed, aside, wantsAside;
    Vector2 tilt, tiltSpeed;
    bool isNew = true, isHanging;

    // Degrees a second.
    public float Turning => turning;
    // The way it nearly fell last.
    public Vector3 Falling { get; private set; }
    public Vector3 Place => place;
    // Metres that it rolled, forwards and back: for its wheels.
    public float Rolled { get; private set; }
    // Which way its front looks.
    public float Front => along - 90f;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static Vector3 Way(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

    public void Begin(Transform bomb)
    {
        this.bomb = bomb;
        // Only for ComputePenetration, which wants a collider.
        probe = new GameObject("Bomb probe").AddComponent<SphereCollider>();
        probe.transform.SetParent(bomb.parent, false);
        (probe.radius, probe.isTrigger, probe.enabled) = (BallWide, true, false);
    }

    // Other hands, or none. He takes the end that is nearest.
    public void Change(Player leader)
    {
        (from, slopeFrom, since, stuck, free, isHanging) = (place, slope, 0f, 0f, 0f, false);
        if (leader == null) return;
        if (Vector3.Dot(place - leader.transform.position, Way(along)) < 0f) (along, slopeFrom, slope, near, far) = (along + 180f, -slope, -slope, far, near);
    }

    public void Follow(Player leader, bool isMine, int carriers, float delta)
    {
        Vector3 feet = leader.transform.position, way = Flat(place - feet);
        if (way.sqrMagnitude > 0.01f && way.sqrMagnitude < 16f) along = YawOf(way);
        float before = along, off = Mathf.DeltaAngle(along, leader.transform.eulerAngles.y);
        along += Mathf.Clamp(off * (1f - Mathf.Exp(-Follows * delta)), -Swings * delta, Swings * delta) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Whole, None, Mathf.Abs(off))));
        wantsAside = ToTheLeft * (1f - Mathf.InverseLerp(0f, Whole, Mathf.Abs(off)));
        // It was laid down against something: it comes to his hands and does not jump.
        float now = Mathf.Lerp(Mathf.Min(way.magnitude, 3f), Far, 1f - Mathf.Exp(-9f * delta));
        Vector3 middle = feet + Way(along) * (since < Blends ? now : Far);
        middle.y = feet.y;
        free -= delta;
        if (free <= 0f) middle = OutOfWalls(middle);
        float pulls = Flat(middle - feet).magnitude - Far;
        if (isMine && since > Blends && Mathf.Abs(pulls) > Gives) leader.StepAside(Way(along) * Mathf.Sign(pulls) * Mathf.Min(Mathf.Abs(pulls) - Gives, PushesBack * delta));
        // It hangs behind a corner: then it slips past.
        stuck = pulls > Gives ? stuck + delta : 0f;
        if (stuck > Caught) (stuck, free) = (0f, Frees);
        turning = Mathf.DeltaAngle(before, along) / delta;

        near = Mathf.SmoothDamp(near, Floor(middle - Way(along) * WheelAt, feet.y) + AxleHigh, ref nearSpeed, Lifts, 10f, delta);
        far = Mathf.SmoothDamp(far, Floor(middle + Way(along) * WheelAt, feet.y) + AxleHigh, ref farSpeed, Lifts, 10f, delta);
        slope = Mathf.Atan2(far - near, WheelAt * 2f) * Mathf.Rad2Deg;
        float pace = Mathf.Clamp01(Flat(leader.Speed).magnitude);
        stride += Flat(leader.Speed).magnitude * delta;
        // Small wheels over stones.
        middle.y = (near + far) / 2f + 0.006f * pace * Mathf.Abs(Mathf.Sin(stride * 9.3f));
        Settle(middle, delta, 0.5f / Mathf.Sqrt(carriers), pace * (0.5f * Mathf.Sin(stride * 7.1f) + 0.35f * Mathf.Sin(stride * 11.7f)));
    }

    // In arms that are not ours, across his chest. Pulled is how hard others are at it.
    public void Hang(Vector3 at, float front, float pulled, float delta)
    {
        isHanging = true;
        Rest(front, 11f, delta);
        (near, far) = (at.y, at.y);
        Settle(at, delta, 1f, pulled * 8f * Mathf.Sin(Time.time * 7f));
    }

    public void Lie(Vector3 at, float front, float delta)
    {
        Rest(front, 6f, delta);
        float floorNear = Floor(at - Way(along) * WheelAt, at.y), floorFar = Floor(at + Way(along) * WheelAt, at.y);
        (near, far) = (floorNear + AxleHigh, floorFar + AxleHigh);
        slope = Mathf.Lerp(slopeFrom, Mathf.Atan2(far - near, WheelAt * 2f) * Mathf.Rad2Deg, Mathf.Clamp01(since / Blends * 1.4f));
        at.y = (near + far) / 2f;
        Settle(at, delta, 0.35f, 0f);
    }

    void Rest(float front, float quick, float delta)
    {
        // Both ends are the same to it: no half turn.
        float wanted = front + 90f;
        if (isNew) along = wanted;
        along += Mathf.DeltaAngle(along, wanted) * (1f - Mathf.Exp(-quick * delta));
        (turning, wantsAside) = (0f, 0f);
        if (isHanging) slope = Mathf.Lerp(slopeFrom, 0f, Mathf.Clamp01(since / Blends));
    }

    // Out of balance the way it was pulled, and back again. Down it goes as fast as it falls.
    void Settle(Vector3 at, float delta, float loose, float rocks)
    {
        since += delta;
        float gone = Mathf.Clamp01(since / Blends);
        if (gone < 1f && !isNew && (from - at).sqrMagnitude < 9f)
        {
            Vector3 way = Vector3.Lerp(from, at, Mathf.SmoothStep(0f, 1f, gone));
            way.y = at.y < from.y ? Mathf.Lerp(from.y, at.y, gone * gone) : way.y;
            at = way;
        }
        bool isElsewhere = isNew || (at - place).sqrMagnitude > 4f;
        Vector3 before = speed;
        speed = isElsewhere ? Vector3.zero : Vector3.Lerp(speed, Flat(at - place) / delta, 1f - Mathf.Exp(-14f * delta));
        if (isElsewhere) (tilt, tiltSpeed) = (Vector2.zero, Vector2.zero);
        (place, isNew) = (at, false);
        Vector3 pulled = Vector3.ClampMagnitude((speed - before) / delta, 9f) * (Leans * loose);
        // Two small steps are still right when a frame takes long.
        for (int i = 0; i < 2; i++)
        {
            tiltSpeed += (-Stiff * (tilt + new Vector2(pulled.x, pulled.z)) - Damped * tiltSpeed) * (Mathf.Min(delta, 0.05f) / 2f);
            tilt = Vector2.ClampMagnitude(tilt + tiltSpeed * (Mathf.Min(delta, 0.05f) / 2f), MostTilt);
        }
        Rolled += Vector3.Dot(speed, Way(along)) * delta;
        // To the side it leans easily, over its ends hardly.
        Vector3 axis = Way(along), across = Vector3.Cross(Vector3.up, axis), leaning = new Vector3(tilt.x, 0f, tilt.y);
        Quaternion tips = Quaternion.AngleAxis(-Vector3.Dot(leaning, across) + rocks, axis) * Quaternion.AngleAxis(Vector3.Dot(leaning, axis) * 0.3f - slope, across);
        aside = Mathf.Lerp(aside, wantsAside, 1f - Mathf.Exp(-6f * delta));
        bomb.SetPositionAndRotation(place - across * aside - tips * Vector3.up * AxleHigh, tips * Quaternion.Euler(0f, along - 90f, 0f));
    }

    // It nearly goes. The same way on every computer.
    public void Lurch(int number)
    {
        float side = FilmTrack.Own(number, 4f) < 0.5f ? -1f : 1f;
        Falling = Way(along + side * 90f);
        tiltSpeed += new Vector2(Falling.x, Falling.z) * LurchSpeed;
        (nearSpeed, farSpeed) = (nearSpeed + 0.35f, farSpeed + 0.6f);
    }

    // How far beside its middle line, for a lying one that shuts nobody in.
    public float Beside(Vector3 who)
    {
        Vector3 off = Flat(who - place);
        return (off - Way(along) * Mathf.Clamp(Vector3.Dot(off, Way(along)), -Middle, Middle)).magnitude;
    }

    // Whoever walks along is drawn to it, and never stands in it. He slides past door posts by himself.
    public void Keep(Player who, float delta)
    {
        Vector3 off = Flat(who.transform.position - place);
        off -= Way(along) * Mathf.Clamp(Vector3.Dot(off, Way(along)), -Middle, Middle);
        float away = off.magnitude, wrong = away > RingOutside ? away - RingOutside : Mathf.Min(0f, away - RingInside);
        if (wrong == 0f || away < 0.01f) return;
        who.StepAside(-off / away * Mathf.Clamp(wrong, -Draws * delta, Draws * delta));
    }

    // On the rail, as near to his own shoulders as it goes: at an end on the bar across, beside it on the long one.
    public void Hands(Player who, Walker walker)
    {
        Vector3 feet = bomb.InverseTransformPoint(who.transform.position), right = bomb.InverseTransformDirection(who.transform.right);
        bool isAtEnd = Mathf.Abs(feet.x) / RailLong > Mathf.Abs(feet.z) / RailWide;
        for (int i = 0; i < 2; i++)
        {
            float mine = i == 0 ? -1f : 1f;
            // In places of the model: x is the way it goes, z to its front.
            Vector3 at = isAtEnd ? new Vector3(Mathf.Sign(feet.x) * RailLong, RailHigh, Rail(feet.z, right.z, mine, RailWide - 0.05f)) : new Vector3(Rail(feet.x, right.x, mine, RailLong - 0.1f), RailHigh, Mathf.Sign(feet.z) * RailWide);
            Vector3 bar = isAtEnd ? bomb.forward : bomb.right, thumb = bar * -mine * Mathf.Sign(Vector3.Dot(who.transform.right, bar));
            walker.Has(i, bomb.TransformPoint(at), Quaternion.LookRotation(thumb, bomb.up), true);
        }
    }

    // Both hands on one bar of that length, and never on the same place.
    static float Rail(float middle, float right, float mine, float half)
    {
        const float apart = 0.19f;
        return Mathf.Clamp(middle, apart - half, half - apart) + mine * apart * Mathf.Sign(right);
    }

    // ---- What is in the way: not people, not an open door and not itself

    bool IsSolid(Collider one)
    {
        if (one is CharacterController || one.isTrigger || one.transform.IsChildOf(bomb.parent)) return false;
        Door door = one.GetComponentInParent<Door>();
        return door == null || !door.Now.IsOpen;
    }

    // Each end finds its own way out, and that turns it too.
    Vector3 OutOfWalls(Vector3 middle)
    {
        Vector3 way = Way(along), one = Out(middle - way * Ball), other = Out(middle + way * Ball);
        if (Flat(other - one).sqrMagnitude > 0.01f) along = YawOf(other - one);
        Vector3 at = (one + other) / 2f;
        at.y = middle.y;
        return at;
    }

    Vector3 Out(Vector3 at)
    {
        at.y = Floor(at, at.y) + BallHigh;
        for (int step = 0; step < 3; step++)
        {
            int count = Physics.OverlapSphereNonAlloc(at, BallWide, around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 most = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                if (!IsSolid(around[i]) || !Physics.ComputePenetration(probe, at, Quaternion.identity, around[i], around[i].transform.position, around[i].transform.rotation, out Vector3 way, out float deep)) continue;
                Vector3 push = Flat(way) * deep;
                if (push.sqrMagnitude > most.sqrMagnitude) most = push;
            }
            if (most == Vector3.zero) break;
            at += most;
        }
        return at;
    }

    // Of the stairs or the floor there, never of a table.
    static float Floor(Vector3 at, float usual)
    {
        float floor = float.NegativeInfinity;
        int count = Physics.RaycastNonAlloc(new Vector3(at.x, usual + 0.75f, at.z), Vector3.down, hits, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (hits[i].collider is not CharacterController && hits[i].collider.GetComponentInParent<BombRun>() == null && hits[i].normal.y > 0.5f) floor = Mathf.Max(floor, hits[i].point.y);
        return float.IsNegativeInfinity(floor) ? usual : floor;
    }
}
