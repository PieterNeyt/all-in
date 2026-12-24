using System;
using UnityEngine;

// When and where the host watches from far, without a scene around it, so that a whole evening can be tried out in a second. Runs only on the machine that decides.
// He is there before anybody looks, never comes closer, and is gone as soon as they look away or come near. A place where he was seen is not used again.
// The first half minute is an ordinary evening. After that a few times nobody can miss him, and all the others leave room for doubt.
public class Watching
{
    // Where something is in the world now.
    public struct Place
    {
        public Vector3 At;
        public float Turn;
    }

    // How the ones who play here have a place before them.
    public struct Look
    {
        // In the picture. And hidden: not even at the edge of it.
        public bool IsSeen, IsHidden;
        // To the closest body, and how far from straight ahead for whoever has it most in front.
        public float Far, Aside;
        // Behind a door that opens now.
        public bool IsNextRoom;
    }

    public static float RestShort = 4f, RestLong = 21f;
    const float First = 25f, NotAlike = 4f, LooksEvery = 0.2f, Ahead = 100f, Settles = 4f, Further = 2f;
    const float Noticed = 0.3f, LookedAway = 0.35f, NeverSeen = 14f, StareShort = 1.2f, StareLong = 3f, ClearStare = 2.5f, Slips = 0.4f, UntilBlack = 0.25f;

    readonly System.Random chance;
    readonly Func<HostSpot, Place?> find;
    readonly Func<HostSpot, Place, Look> look;
    // One bit for every place where he was seen.
    public ulong Used;

    HostSpot spot;
    Place place;
    readonly int mostClear;
    float rest, lastRest, waits, untilLook, here, seen, hidden, stares, leaves;
    int which;
    bool isSlipping, isGoing;

    public bool IsHere { get; private set; }
    public Vector3 At { get; private set; }
    public float Turn => place.Turn;
    public Gesture Pose => spot.Pose;
    public int Times { get; private set; }
    public int TimesSeen { get; private set; }

    // Find gives null when the room of a place is not there now.
    public Watching(int seed, ulong used, Func<HostSpot, Place?> find, Func<HostSpot, Place, Look> look)
    {
        (chance, Used, this.find, this.look) = (new System.Random(seed), used, find, look);
        rest = lastRest = First + Between(0f, 6f);
        mostClear = chance.Next(3, 5);
    }

    float Between(float least, float most) => least + (most - least) * (float)chance.NextDouble();

    public void Hurry() => rest = 0f;

    // Only walking brings him closer. May: nothing else needs him. True when the candles have to go out for a moment.
    public bool Step(float delta, bool isWalking, bool may)
    {
        if (IsHere) return Stay(delta, may);
        if (isWalking) rest -= delta;
        if (rest > 0f || !may) return false;
        waits += delta;
        untilLook -= delta;
        if (untilLook > 0f) return false;
        untilLook = LooksEvery;
        Appear();
        return false;
    }

    int CountClear()
    {
        int count = 0;
        for (int i = 0; i < HostSpots.All.Length; i++) if ((Used >> i & 1) != 0 && HostSpots.All[i].IsClear) count++;
        return count;
    }

    void Appear()
    {
        int clear = CountClear();
        // The first one that is met in a row that is different every time, but somebody at the end of the next room goes first, and so does the first time that nobody can miss.
        float best = 0f;
        for (int i = 0; i < HostSpots.All.Length; i++)
        {
            HostSpot now = HostSpots.All[i];
            if ((Used >> i & 1) != 0 || now.IsClear && clear >= mostClear || !(find(now) is Place there)) continue;
            Look sight = look(now, there);
            if (!sight.IsHidden || sight.Far < now.Near + Further || !sight.IsNextRoom && sight.Aside > Ahead && waits < Settles) continue;
            float much = Between(0.1f, 1f) + (sight.IsNextRoom ? 1f : 0f) + (now.IsClear && clear == 0 ? 1f : 0f);
            if (much <= best) continue;
            (best, which, spot, place) = (much, i, now, there);
        }
        if (best == 0f) return;
        (IsHere, At, here, seen, hidden, stares, isSlipping, isGoing) = (true, place.At, 0f, 0f, 0f, Between(StareShort, StareLong) + (spot.IsClear ? ClearStare : 0f), false, false);
        Times++;
    }

    bool Stay(float delta, bool may)
    {
        if (isSlipping || isGoing)
        {
            leaves += delta;
            if (isSlipping) At = place.At + Quaternion.Euler(0f, place.Turn, 0f) * spot.Slip * Mathf.SmoothStep(0f, 1f, leaves / Slips);
            if (leaves > (isSlipping ? Slips : UntilBlack)) Go();
            return false;
        }
        here += delta;
        // His room is gone.
        if (!(find(spot) is Place now))
        {
            Go();
            return false;
        }
        (place, At) = (now, now.At);
        Look sight = look(spot, place);
        if (sight.IsSeen)
        {
            bool isNew = seen <= Noticed;
            seen += delta;
            hidden = 0f;
            if (isNew && seen > Noticed)
            {
                Used |= 1UL << which;
                TimesSeen++;
            }
        }
        else if (sight.IsHidden) hidden += delta;
        bool isDone = !may || sight.Far < spot.Near || seen > stares;
        if (sight.IsHidden && (isDone || seen > 0f && hidden > LookedAway || here > NeverSeen))
        {
            Go();
            return false;
        }
        if (!isDone) return false;
        // Somebody looks at him now: he slips behind something, or the candles go out.
        leaves = 0f;
        isSlipping = spot.Slip != Vector3.zero;
        isGoing = !isSlipping;
        return isGoing;
    }

    void Go()
    {
        IsHere = false;
        (waits, untilLook) = (0f, 0f);
        // Never twice about as long.
        float before = lastRest;
        lastRest = Between(RestShort, RestLong);
        if (Mathf.Abs(lastRest - before) < NotAlike) lastRest = before > (RestShort + RestLong) / 2f ? Between(RestShort, before - NotAlike) : Between(before + NotAlike, RestLong);
        rest = lastRest;
    }
}
