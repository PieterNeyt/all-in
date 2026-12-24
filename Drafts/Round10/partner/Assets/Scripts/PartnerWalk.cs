using System.Collections.Generic;
using UnityEngine;

// How the computer walks along: beside you where there is room and behind you where there is none, never in a doorway, never in your way and never so far that the chain pulls.
// The places around you are tried and compared, as Ellie does it in The Last of Us (Game AI Pro 2, chapter 35).
public class PartnerWalk
{
    // Around whoever walks: aside and ahead, the one that is liked most first.
    static readonly Vector2[] Beside = { new Vector2(0.8f, -0.25f), new Vector2(-0.8f, -0.25f), new Vector2(0.55f, -0.7f), new Vector2(-0.55f, -0.7f), new Vector2(0f, -0.9f) };
    // Around whoever stands: how far to turn around him from where it is now.
    static readonly float[] Around = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f, 180f };
    static readonly float[] Fars = { 0.9f, 1.15f, 0.75f };
    // Ways past something, from straight on.
    static readonly float[] Past = { 30f, -30f, 60f, -60f, 90f, -90f, 125f, -125f };

    const float Crumb = 0.25f, Jump = 1.5f, Slack = 1.2f, Hurries = 1.25f, Behind = 0.9f, Tightest = 0.62f;
    // From the middle of an opening to where its door can shut.
    const float Threshold = 1.35f;
    // The feet step over what is lower.
    const float Low = 0.36f, Level = 0.15f;
    const float Compares = 0.15f, Leaves = 0.3f, InView = 28f, MayStandInView = 0.8f;
    // Without getting on: another way round, and then a place that nobody sees.
    const float TurnsAside = 0.3f, GetsFree = 1.1f;

    static readonly Collider[] found = new Collider[16];

    public Door[] Doors;
    // It stands somewhere else since this frame.
    public bool IsPlaced { get; private set; }
    public bool IsLeaving { get; private set; }

    readonly List<Vector3> trail = new List<Vector3>();
    Vector3 last, stood, heading, spot, around, past;
    Vector2 slot;
    int chosen = -1, lane;
    bool isAtSpot, hasSpot, isAround, isSure;
    float still, untilCompare, stuck, lost, pastLeft, laneLeft;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static Vector3 Turned(Vector3 way, float degrees) => Quaternion.Euler(0f, degrees, 0f) * way;

    public void Forget(Player body)
    {
        trail.Clear();
        (last, stood, heading) = (body.transform.position, Vector3.one * 1e6f, Vector3.zero);
        (chosen, lane, hasSpot, isAtSpot, still, untilCompare, stuck, lost, pastLeft, laneLeft) = (-1, 0, false, false, 1f, 0f, 0f, 0f, 0f, 0f);
    }

    // ---- With somebody

    public Vector3 With(Player leader, Player body, PartnerMind mind, float delta)
    {
        IsPlaced = isSure = false;
        Vector3 me = body.transform.position, ahead = leader.transform.position, to = Flat(me - ahead), speed = leader.Speed;
        bool isLevel = Mathf.Abs(me.y - ahead.y) < 1.2f;
        float gap = to.magnitude;
        Remember(leader, ahead);

        still = speed.magnitude > 0.35f ? 0f : still + delta;
        // Somebody who shifts his weight is not leaving. Whoever comes at it wants past.
        if (still > 0.25f && !IsLeaving) stood = ahead;
        bool wasLeaving = IsLeaving;
        IsLeaving = still < 0.25f && (IsLeaving || Flat(ahead - stood).magnitude > Leaves || gap > 1f || Vector3.Dot(speed, to) > 0.5f * gap);
        if (speed.magnitude > 0.35f) heading = heading == Vector3.zero || !wasLeaving ? speed.normalized : Vector3.RotateTowards(heading, speed.normalized, 5f * delta, 0f).normalized;
        if (IsLeaving != wasLeaving) (hasSpot, untilCompare) = (false, 0f);
        untilCompare -= delta;

        Vector3 way;
        if (IsLeaving) way = Follow(leader, body, me, ahead, to, mind.Closeness, delta);
        else if (mind.IsFrozen && gap < Slack) way = Vector3.zero;
        else way = Stay(leader, body, me, ahead, to, mind, delta);
        // Not through each other.
        if (isLevel && gap < Tightest && (way != Vector3.zero || gap < 0.4f))
        {
            Vector3 off = gap > 0.02f ? to / gap : body.transform.right;
            way += off * ((Tightest - gap) * 4f);
        }
        return Steer(leader, body, me, way, gap, delta);
    }

    Vector3 Follow(Player leader, Player body, Vector3 me, Vector3 ahead, Vector3 to, float close, float delta)
    {
        Vector3 right = Vector3.Cross(Vector3.up, heading), speed = leader.Speed;
        float along = Vector3.Dot(to, heading), across = Vector3.Dot(to, right);
        laneLeft -= delta;
        // It stands where you are going: out of the way first, or in front of you when there is no room.
        if (along > -0.1f && along < 1.6f && Mathf.Abs(across) < 0.62f && Mathf.Abs(me.y - ahead.y) < 1.2f)
        {
            if (laneLeft <= 0f)
            {
                int near = across < 0f ? -1 : 1;
                lane = IsFree(body, me, me + right * (0.75f * near)) ? near : IsFree(body, me, me - right * (0.75f * near)) ? -near : 0;
            }
            laneLeft = 0.4f;
            return lane == 0 ? heading * Mathf.Max(speed.magnitude, 1f) : right * (lane * 2f) + heading * (speed.magnitude * (along < 0.8f ? 0.75f : 0.35f));
        }
        if (untilCompare <= 0f)
        {
            untilCompare = Compares;
            // Further ahead for whoever runs.
            Compare(body, me, ahead, right, across, Mathf.Max(0.8f, speed.magnitude * 0.4f));
            Shorten(body, me);
        }
        if (chosen >= 0 && Mathf.Abs(ahead.y - me.y) < Level)
        {
            Vector2 wanted = Beside[chosen] * close;
            // Slides from one side to the other instead of jumping there.
            slot = new Vector2(Mathf.MoveTowards(slot.x, wanted.x, 2.5f * delta), Mathf.MoveTowards(slot.y, wanted.y, 2.5f * delta));
            Vector3 goal = ahead + right * slot.x + heading * slot.y;
            goal.y = ahead.y;
            Vector3 way = Vector3.ClampMagnitude(speed + Flat(goal - me) * 3f, Fastest(speed));
            if (IsFree(body, me, goal) && IsOpen(body, me, way)) return way;
            // Until the next time it compares, not back and forth.
            chosen = -1;
        }
        return Trace(body, me, speed, close);
    }

    // Where you went yourself there is always a way.
    Vector3 Trace(Player body, Vector3 me, Vector3 speed, float close)
    {
        while (trail.Count > 1 && (Flat(me - trail[0]).magnitude < 0.2f || Reaches(body, me, trail[1]))) trail.RemoveAt(0);
        isSure = true;
        float gap = Flat(trail[0] - me).magnitude;
        for (int i = 1; i < trail.Count; i++) gap += Vector3.Distance(trail[i - 1], trail[i]);
        return Flat(trail[0] - me).normalized * Mathf.Clamp(speed.magnitude + (gap - Behind * close) * 3f, 0f, Fastest(speed));
    }

    // Whoever runs is not caught up with by running just as fast.
    static float Fastest(Vector3 speed) => Mathf.Max(Player.SprintSpeed, speed.magnitude * Hurries);

    void Compare(Player body, Vector3 me, Vector3 ahead, Vector3 right, float across, float sees)
    {
        int best = -1;
        float least = float.PositiveInfinity;
        for (int i = 0; i < Beside.Length; i++)
        {
            Vector3 place = ahead + right * Beside[i].x + heading * Beside[i].y;
            float worth = i / 2 * 0.25f + Flat(place - me).magnitude * 0.35f - (i == chosen ? 0.3f : 0f);
            // Not across in front of or behind your back when it can stay on its side.
            if (Mathf.Abs(across) > 0.2f && Beside[i].x * across < 0f) worth += 0.6f;
            if (worth >= least || !Stands(body, ref place, ahead.y) || IsInDoorway(place) || !IsFree(body, ahead, place)) continue;
            // A wall right in front of it, or one that comes between the two.
            Vector3 next = place + heading * sees;
            if (Beside[i].x != 0f && (!IsFree(body, place, next) || !IsFree(body, ahead + heading * 0.4f, next))) continue;
            (best, least) = (i, worth);
        }
        if (best >= 0 && chosen < 0) slot = new Vector2(across, Vector3.Dot(Flat(me - ahead), heading));
        chosen = best;
    }

    // Whoever stands still has somebody near him who also stands still. It only goes when it has a reason.
    Vector3 Stay(Player leader, Player body, Vector3 me, Vector3 ahead, Vector3 to, PartnerMind mind, float delta)
    {
        chosen = -1;
        float gap = to.magnitude;
        if (untilCompare <= 0f && !(hasSpot && !isAtSpot && !mind.HasPlace))
        {
            untilCompare = Compares;
            if (mind.HasPlace)
            {
                if (!hasSpot || Flat(spot - mind.Place).magnitude > 0.05f)
                {
                    Vector3 place = mind.Place;
                    hasSpot = false;
                    if (Stands(body, ref place, ahead.y) && !IsInDoorway(place) && IsFree(body, ahead, place)) (spot, hasSpot, isAtSpot) = (place, true, false);
                    if (!hasSpot || !FindsWay(body, me, ahead)) mind.GiveUp();
                }
            }
            else
            {
                bool isInView = gap < 1.5f && still > MayStandInView && Vector3.Angle(Flat(leader.Eye.forward), to) < InView;
                float most = mind.Closeness < 1f ? 0.85f : Slack;
                if (gap > most || gap < Tightest || isInView || IsInDoorway(me)) FindSpot(leader, body, me, ahead, to, mind.Closeness);
                else hasSpot = false;
                // In a narrow place it waits until you go on.
                if (hasSpot && !FindsWay(body, me, ahead)) untilCompare = 1f;
            }
        }
        if (!hasSpot) return gap > Slack ? Trace(body, me, Vector3.zero, mind.Closeness) : Vector3.zero;
        Vector3 left = Flat(spot - me);
        isAtSpot = left.magnitude < (isAtSpot ? 0.3f : 0.1f);
        if (isAtSpot) return Vector3.zero;
        if (isAround && Flat(around - me).magnitude < 0.15f) isAround = false;
        // Unhurried, but not with the chain tight.
        float fastest = gap > Slack ? Player.SprintSpeed : mind.IsScared || IsInDoorway(me) ? Player.WalkSpeed : 1.5f;
        return Flat((isAround ? around : spot) - me).normalized * Mathf.Min(fastest, left.magnitude * 3f + 0.25f);
    }

    // Not through you when you are in between.
    bool FindsWay(Player body, Vector3 me, Vector3 ahead)
    {
        Vector3 way = Flat(spot - me), you = Flat(ahead - me);
        float share = Mathf.Clamp01(Vector3.Dot(you, way) / Mathf.Max(way.sqrMagnitude, 0.01f));
        Vector3 off = way * share - you;
        isAround = share > 0f && off.magnitude < Tightest;
        if (!isAround) return true;
        Vector3 side = (off.magnitude > 0.03f ? off.normalized : Vector3.Cross(Vector3.up, way.normalized)) * (Tightest + 0.1f);
        around = ahead + side;
        if (IsFree(body, me, around)) return true;
        around = ahead - side;
        return hasSpot = IsFree(body, me, around);
    }

    void FindSpot(Player leader, Player body, Vector3 me, Vector3 ahead, Vector3 to, float close)
    {
        Vector3 from = to.magnitude > 0.05f ? to.normalized : -Flat(leader.Eye.forward).normalized;
        float least = float.PositiveInfinity;
        hasSpot = false;
        foreach (float far in Fars)
            foreach (float turn in Around)
            {
                Vector3 way = Turned(from, turn), place = ahead + way * (far * close);
                float seen = Vector3.Angle(Flat(leader.Eye.forward), way);
                // At the edge of the picture it is company, in the middle it is in the way.
                float worth = Flat(place - me).magnitude + (seen < 40f ? 1.5f : seen > 120f ? 0.25f : 0f) + (far == Fars[0] ? 0f : 0.15f);
                if (worth >= least || !Stands(body, ref place, ahead.y) || IsInDoorway(place) || IsAcrossDoor(place, ahead) || !IsFree(body, ahead, place)) continue;
                (least, spot, hasSpot, isAtSpot) = (worth, place, true, false);
            }
    }

    // ---- On an errand

    public Vector3 Along(List<Vector3> errand, Player body, float delta)
    {
        IsPlaced = isSure = false;
        Vector3 me = body.transform.position;
        while (errand.Count > 0 && Flat(errand[0] - me).magnitude < 0.15f) errand.RemoveAt(0);
        trail.Clear();
        (hasSpot, chosen, IsLeaving) = (false, -1, false);
        if (errand.Count == 0) return Vector3.zero;
        Vector3 left = Flat(errand[0] - me);
        return Steer(null, body, me, left.normalized * Mathf.Min(Player.WalkSpeed, errand.Count > 1 ? Player.WalkSpeed : left.magnitude * 4f + 0.3f), 0f, delta);
    }

    // ---- Getting there

    // Around what is in the way, and free again when that does not help.
    Vector3 Steer(Player leader, Player body, Vector3 me, Vector3 way, float gap, float delta)
    {
        float wanted = way.magnitude, moved = Flat(me - last).magnitude;
        last = me;
        bool isStuck = wanted > 0.4f && moved < 0.25f * wanted * delta;
        stuck = isStuck ? stuck + delta : Mathf.Max(0f, stuck - delta * 2f);
        lost = isStuck || lost > 0f && gap > Slack && stuck > 0f ? lost + delta : 0f;
        if (lost > GetsFree && leader != null && GetFree(leader, body, me)) return Vector3.zero;
        pastLeft -= delta;
        if (wanted < 0.3f) return way;
        if (pastLeft > 0f && stuck < TurnsAside) return past * wanted;
        Vector3 on = way / wanted;
        // Down after you, but not over an edge by itself.
        bool mayFall = leader == null || leader.transform.position.y < me.y - 0.6f;
        if (stuck < TurnsAside && isSure) return way;
        if (stuck < TurnsAside && (mayFall ? IsFree(body, me, me + on * Soon(wanted)) : IsOpen(body, me, way))) return way;
        foreach (float turn in Past)
        {
            // The way that did not work is not tried again.
            Vector3 other = Turned(on, turn);
            if (stuck >= TurnsAside && pastLeft > -0.5f && Vector3.Dot(other, past) > 0.9f || !IsFree(body, me, me + other * 0.45f) || !mayFall && !HasFloor(me + other * 0.45f)) continue;
            if (stuck >= TurnsAside) stuck = 0f;
            (past, pastLeft) = (other, Mathf.Min(0.2f, 0.45f / wanted));
            return other * wanted;
        }
        return way;
    }

    // To the nearest crumb behind you. Only when you see neither where it is nor where it goes.
    bool GetFree(Player leader, Player body, Vector3 me)
    {
        if (Sight.Sees(leader.Eye, me)) return false;
        for (int i = trail.Count - 1; i >= 0; i--)
        {
            Vector3 place = trail[i];
            if (Flat(place - leader.transform.position).magnitude < 0.7f || IsInDoorway(place) || !Stands(body, ref place, place.y) || Sight.Sees(leader.Eye, place)) continue;
            body.Place(place, leader.transform.eulerAngles.y, 0f);
            trail.RemoveRange(0, i);
            (last, stuck, lost, hasSpot, chosen, IsPlaced) = (place, 0f, 0f, false, -1, true);
            return true;
        }
        return false;
    }

    void Remember(Player leader, Vector3 place)
    {
        if (trail.Count > 0)
        {
            Vector3 way = place - trail[trail.Count - 1];
            // Put somewhere else, there is no way to follow.
            if (way.magnitude > Jump) trail.Clear();
            else if (leader.InAir) return;
            // Up on a table or down over an edge: from there it has to find its own way.
            else if (Mathf.Abs(way.y) > 0.4f) trail.Clear();
        }
        if (trail.Count > 1 && Vector3.Distance(trail[trail.Count - 2], place) < Crumb) trail[trail.Count - 1] = place;
        else trail.Add(place);
        if (trail.Count > 80) trail.RemoveAt(0);
    }

    // Straight to the last crumb that it can reach.
    void Shorten(Player body, Vector3 me)
    {
        for (int i = trail.Count - 1; i > 0; i--)
        {
            if (!Reaches(body, me, trail[i])) continue;
            trail.RemoveRange(0, i);
            return;
        }
    }

    // ---- What is where

    // Nothing solid in between, from above a step to the head. The other body is not in the way. Stairs are walked crumb by crumb.
    static bool IsFree(Player body, Vector3 a, Vector3 b)
    {
        Vector3 way = b - a;
        if (Mathf.Abs(way.y) > Level) return false;
        float round = body.Physique.Radius;
        Vector3 low = a + Vector3.up * (Low + round), high = a + Vector3.up * (body.Physique.Tall - round - 0.05f);
        return !Physics.CapsuleCast(low, high, round, way.normalized, out RaycastHit hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;
    }

    static float Soon(float speed) => Mathf.Clamp(speed * 0.2f, 0.25f, 0.6f);

    // The next step that way, with a floor under it.
    static bool IsOpen(Player body, Vector3 me, Vector3 way) => IsFree(body, me, me + way.normalized * Soon(way.magnitude)) && HasFloor(me + way.normalized * 0.45f);

    static bool Reaches(Player body, Vector3 a, Vector3 b) => IsFree(body, a, b) && HasFloor((a + b) / 2f);

    static bool HasFloor(Vector3 place) => Physics.Raycast(place + Vector3.up * 0.5f, Vector3.down, 1.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    // Room for the whole body on a floor about as high as this. Puts the place on that floor.
    static bool Stands(Player body, ref Vector3 place, float high)
    {
        Vector3 over = new Vector3(place.x, high + 0.9f, place.z);
        if (!Physics.Raycast(over, Vector3.down, out RaycastHit floor, 1.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        if (!(floor.collider is CharacterController)) place.y = floor.point.y;
        else place.y = high;
        float round = body.Physique.Radius + 0.04f;
        int count = Physics.OverlapCapsuleNonAlloc(place + Vector3.up * (Low + round), place + Vector3.up * (body.Physique.Tall - round), round, found, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(found[i] is CharacterController)) return false;
        return true;
    }

    // Somebody on a threshold keeps the door open.
    bool IsInDoorway(Vector3 place)
    {
        foreach (Door door in Doors)
        {
            if (!door.Now.IsOpen) continue;
            Vector3 at = door.transform.InverseTransformPoint(place);
            if (Mathf.Abs(at.y) < 1f && Mathf.Abs(at.x) < door.Opening.x / 2f + 0.3f && Mathf.Abs(at.z) < Threshold) return true;
        }
        return false;
    }

    bool IsAcrossDoor(Vector3 place, Vector3 other)
    {
        foreach (Door door in Doors)
        {
            if (!door.Now.IsOpen) continue;
            Vector3 a = door.transform.InverseTransformPoint(place), b = door.transform.InverseTransformPoint(other);
            if (Mathf.Abs(b.y) < 1f && Mathf.Abs(b.z) < 3f && Mathf.Abs(b.z) > 0.3f && a.z * b.z < 0f) return true;
        }
        return false;
    }

    public static bool IsLow(Player body, Vector3 place) => Physics.Raycast(place + Vector3.up * 0.3f, Vector3.up, body.Physique.Tall - 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
}
