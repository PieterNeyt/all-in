using UnityEngine;

// Somebody in the room, as a rat sees him.
public struct RatFright
{
    public Vector3 At;
    public float Speed;
    // Has just come in.
    public bool IsNew;
}

// The rats of one room. A little mind: they come out when it is quiet, stop, listen, gnaw, and shoot into the nearest hole for people.
// For him they all run the same way, away from the door he is behind; that is the same on every computer, the rest need not be.
public class RatNest
{
    const float InHole = 0.5f, Mouth = 0.52f, Hidden = 0.7f, Calms = 9f, Stream = 0.16f, LeastOnward = 5f, Meets = 0.65f, AtHole = 0.3f, OtherDoor = 1f;

    readonly LifePlaces places;
    readonly Vector3[] line;
    // By point of the line: the hole there, or -1.
    readonly int[] holeAt;
    public readonly Rat[] Rats;
    readonly int[] order;
    float untilCalm, untilFoot = 40f;
    // The door of the last warning; none while he is in the room.
    Vector3? warned;
    public bool IsAlarmed { get; private set; }
    // Something ran, squeaked or gnawed: heard by SmallLife.
    public bool HasSqueak;

    public RatNest(LifePlaces places)
    {
        this.places = places;
        line = places.Points();
        holeAt = new int[line.Length];
        System.Array.Fill(holeAt, -1);
        for (int i = 0; i < places.Holes.Length; i++) holeAt[places.Holes[i].At] = i;
        order = new int[places.Holes.Length];
        Rats = new Rat[places.Rats];
        for (int i = 0; i < Rats.Length; i++) Rats[i] = new Rat(line.Length * 2 + 120) { Waits = Random.Range(2f, 14f), Fast = Random.Range(2.5f, 3.1f) };
    }

    // The door opened and nobody expected it: some sit in the middle of what they were doing.
    public void Surprise(Vector3 eye)
    {
        int left = Random.Range(1, Mathf.Min(4, Rats.Length) + 1);
        for (int k = 0; k < 40 && left > 0; k++)
        {
            Rat rat = Rats[left - 1];
            if (rat.IsOut) { left--; continue; }
            rat.Begin();
            float yaw;
            if (places.Crossings.Length > 0 && Random.value < 0.6f)
            {
                rat.Crossing = Random.Range(0, places.Crossings.Length);
                LifePlaces.Crossing over = places.Crossings[rat.Crossing];
                Vector3 a = line[over.From], b = line[over.To], at = Vector3.Lerp(a, b, Random.Range(0.35f, 0.65f));
                if (!IsFar(at, eye)) continue;
                rat.Add(at);
                rat.AddStraight(at, b);
                yaw = Quaternion.LookRotation(b - a).eulerAngles.y;
            }
            else
            {
                int i = Random.Range(0, line.Length);
                if (!IsFar(line[i], eye)) continue;
                rat.Add(line[i]);
                rat.Add(line[Next(i, 1)]);
                yaw = Quaternion.LookRotation(line[Next(i, 1)] - line[i]).eulerAngles.y;
            }
            rat.Appear();
            rat.Stay(yaw, Random.value < 0.4f ? RatDoes.Sits : RatDoes.Gnaws);
            (rat.Startled, rat.Sees) = (Random.Range(0.55f, 1.3f), eye);
            left--;
        }
    }

    static bool IsFar(Vector3 place, Vector3 eye) => (place - eye).sqrMagnitude is > 5f and < 90f;

    int Next(int i, int way) => (i + way + line.Length) % line.Length;

    // Eye: of whoever plays here. Door: where he is behind, when he is near. IsIn: he is in the room himself.
    public void Move(float delta, RatFright[] people, int count, Vector3 eye, Vector3? door, bool isIn)
    {
        HasSqueak = false;
        Listen(delta, door, isIn);
        bool isQuiet = !IsAlarmed && !isIn;
        untilFoot -= delta;
        MakeWay();
        for (int i = 0; i < Rats.Length; i++)
        {
            Rat rat = Rats[i];
            if (!rat.IsOut)
            {
                // Quicker when everybody stands still.
                rat.Waits -= delta * Stillness(people, count);
                if (rat.Waits <= 0f && isQuiet) ComeOut(rat, people, count, eye);
                continue;
            }
            if (isQuiet && !rat.IsScared && !rat.IsBold) Look(rat, people, count);
            // Stock-still for a moment before it runs.
            if (rat.Startled is > 0f and < 0.25f && rat.Does != RatDoes.Looks) rat.Freeze(rat.Startled, rat.Sees ?? eye);
            if (rat.Startled >= 0f && (rat.Startled -= delta) < 0f)
            {
                bool isHim = IsAlarmed || isIn;
                Flee(rat, isHim && door != null ? door.Value : rat.Sees ?? eye, isHim);
            }
            rat.Move(delta);
            if (!rat.IsOut) rat.Hide(Random.Range(6f, 26f));
        }
    }

    static float Stillness(RatFright[] people, int count)
    {
        float fastest = 0f;
        for (int i = 0; i < count; i++) fastest = Mathf.Max(fastest, people[i].Speed);
        return fastest > 3f ? 0.3f : fastest > 0.5f ? 0.8f : 1.6f;
    }

    // Each goes past the others on the side of the open floor. Whoever sits stays where it is.
    void MakeWay()
    {
        for (int i = 0; i < Rats.Length; i++)
        {
            Rat rat = Rats[i];
            if (!rat.IsOut || rat.Does != RatDoes.Runs) continue;
            rat.Lane = 0;
            if (IsAtHole(rat)) continue;
            for (int k = 0; k < Rats.Length; k++)
            {
                Rat other = Rats[k];
                if (k == i || !other.IsOut || other.Lane != rat.Lane || k > i && other.Does == RatDoes.Runs || (other.At - rat.At).sqrMagnitude > Meets * Meets || IsAtHole(other)) continue;
                rat.Lane++;
                k = -1;
            }
        }
    }

    bool IsAtHole(Rat rat)
    {
        foreach (LifePlaces.Hole hole in places.Holes) if ((rat.At - hole.Mouth).sqrMagnitude < (Vector3.Dot(rat.At - hole.Mouth, hole.In) > 0f ? Hidden * Hidden : AtHole * AtHole)) return true;
        return false;
    }

    // ---- He

    void Listen(float delta, Vector3? door, bool isIn)
    {
        if (door == null && !isIn)
        {
            untilCalm -= delta;
            if (untilCalm <= 0f) IsAlarmed = false;
            return;
        }
        untilCalm = Calms;
        bool isSame = warned == null || door == null || (door.Value - warned.Value).sqrMagnitude < OtherDoor * OtherDoor;
        warned = door;
        if (IsAlarmed && isSame) return;
        IsAlarmed = true;
        if (door == null)
        {
            foreach (Rat rat in Rats) if (rat.IsOut && !rat.IsScared) rat.Freeze(0f, rat.At);
            return;
        }
        // Also those that nobody saw: out of the holes nearest to him, one after the other, and past everybody.
        for (int i = 0; i < order.Length; i++) order[i] = i;
        for (int i = 1; i < order.Length; i++)
            for (int k = i; k > 0 && FromDoor(order[k], door.Value) < FromDoor(order[k - 1], door.Value); k--) (order[k], order[k - 1]) = (order[k - 1], order[k]);
        int from = 0;
        for (int i = 0; i < Rats.Length; i++)
        {
            Rat rat = Rats[i];
            if (rat.IsOut)
            {
                rat.IsBold = false;
                rat.Freeze(0.12f + 0.05f * i, door.Value);
                continue;
            }
            LifePlaces.Hole hole = places.Holes[order[from++ / 2 % Mathf.Min(3, order.Length)]];
            rat.Begin();
            LeaveHole(rat, hole);
            rat.Appear();
            rat.Stay(rat.Yaw, RatDoes.Looks);
            rat.Freeze(0.05f + Stream * i, door.Value);
        }
    }

    float FromDoor(int hole, Vector3 door) => (places.Holes[hole].Mouth - door).sqrMagnitude;

    // ---- People

    void Look(Rat rat, RatFright[] people, int count)
    {
        float worst = float.PositiveInfinity;
        int who = -1;
        for (int i = 0; i < count; i++)
        {
            float speed = people[i].Speed, minds = people[i].IsNew ? 7f : speed > 3f ? 5.5f : speed > 1.4f ? 3f : speed > 0.3f ? 1.8f : 0.8f;
            float near = Vector3.Distance(people[i].At, rat.At) / minds;
            if (near < worst) (worst, who) = (near, i);
        }
        if (worst < 1f)
        {
            if (rat.Startled < 0f) rat.Freeze(Random.Range(0.08f, 0.34f) * Mathf.Clamp01(worst + 0.2f), people[who].At);
        }
        // It has seen you, and waits what you do.
        else if (rat.Startled < 0f) rat.Sees = worst < 1.6f ? people[who].At : null;
    }

    // ---- Ways

    void LeaveHole(Rat rat, LifePlaces.Hole hole)
    {
        Vector3 inside = hole.Mouth + hole.In * InHole;
        rat.Add(inside);
        rat.AddStraight(inside, hole.Mouth);
        rat.AddStraight(hole.Mouth, line[hole.At]);
    }

    void GoIn(Rat rat, LifePlaces.Hole hole)
    {
        rat.AddStraight(line[hole.At], hole.Mouth);
        rat.AddStraight(hole.Mouth, hole.Mouth + hole.In * Hidden);
    }

    int Follow(Rat rat, int from, int to, int way)
    {
        rat.Open = -way;
        for (int i = from; i != to;) rat.Add(line[i = Next(i, way)]);
        return to;
    }

    // The next hole this way, and how far that is in points of the line.
    int HoleFrom(int from, int way, int least, out int far)
    {
        int i = from;
        for (far = 0; far < line.Length; far++, i = Next(i, way))
            if (far >= least && holeAt[i] >= 0) return holeAt[i];
        return holeAt[from];
    }

    void ComeOut(Rat rat, RatFright[] people, int count, Vector3 eye)
    {
        rat.Waits = Random.Range(2f, 5f);
        int start = -1;
        for (int k = 0; k < 6 && start < 0; k++)
        {
            int one = Random.Range(0, places.Holes.Length);
            Vector3 at = places.Holes[one].Mouth;
            bool isFree = (at - eye).sqrMagnitude < 120f;
            for (int i = 0; i < count; i++) isFree &= (at - people[i].At).sqrMagnitude > 9f;
            if (isFree) start = one;
        }
        if (start < 0) return;
        rat.Begin();
        LifePlaces.Hole hole = places.Holes[start];
        LeaveHole(rat, hole);
        rat.StopAt(Mouth, Random.Range(0.8f, 2.4f), RatDoes.Looks);
        int way = Random.value < 0.5f ? 1 : -1, from = hole.At;
        if (untilFoot <= 0f && OverFoot(rat, hole.At, people, count)) untilFoot = Random.Range(90f, 200f);
        else if (Random.value < 0.45f && NearCrossing(hole.At, out int crossing, out int to))
        {
            rat.Crossing = crossing;
            LifePlaces.Crossing over = places.Crossings[crossing];
            Shortest(hole.At, to, out way);
            Follow(rat, hole.At, to, way);
            int end = over.From == to ? over.To : over.From;
            float before = rat.Length;
            rat.AddStraight(line[to], line[end]);
            rat.StopAt(before - 0.1f, Random.Range(0.3f, 1f), RatDoes.Looks);
            rat.StopAt(Mathf.Lerp(before, rat.Length, Random.Range(0.4f, 0.6f)), Random.Range(2.5f, 6f), RatDoes.Gnaws);
            rat.HasCrumb = true;
            GoHome(rat, end, Random.value < 0.5f ? 1 : -1, 0);
        }
        else
        {
            float before = rat.Length;
            int goal = HoleFrom(from, way, Random.Range(20, 110), out int far);
            Follow(rat, from, places.Holes[goal].At, way);
            for (float along = before + Random.Range(0.4f, 1.3f); along < rat.Length - 0.4f; along += Random.Range(0.5f, 2.4f))
            {
                float what = Random.value;
                rat.StopAt(along, what < 0.5f ? Random.Range(0.25f, 0.9f) : Random.Range(1.4f, 3.6f), what < 0.5f ? RatDoes.Looks : what < 0.78f ? RatDoes.Sits : RatDoes.Gnaws);
            }
            GoIn(rat, places.Holes[goal]);
        }
        rat.Appear();
        HasSqueak = Random.value < 0.25f;
    }

    void GoHome(Rat rat, int from, int way, int least)
    {
        int goal = HoleFrom(from, way, least, out _);
        Follow(rat, from, places.Holes[goal].At, way);
        GoIn(rat, places.Holes[goal]);
    }

    int Shortest(int from, int to, out int way)
    {
        int ahead = Next(to, -from), back = line.Length - ahead;
        way = ahead <= back ? 1 : -1;
        return Mathf.Min(ahead, back);
    }

    bool NearCrossing(int from, out int crossing, out int end)
    {
        (crossing, end) = (-1, -1);
        for (int k = 0; k < 8 && places.Crossings.Length > 0; k++)
        {
            crossing = Random.Range(0, places.Crossings.Length);
            end = Random.value < 0.5f ? places.Crossings[crossing].From : places.Crossings[crossing].To;
            if (Shortest(from, end, out _) * Rat.Step < 5f) return true;
        }
        return false;
    }

    // Somebody has stood still for a while: straight over his toes.
    bool OverFoot(Rat rat, int from, RatFright[] people, int count)
    {
        for (int c = 0; c < places.Crossings.Length; c++)
            for (int p = 0; p < count; p++)
            {
                if (people[p].Speed > 0.1f) continue;
                Vector3 a = line[places.Crossings[c].From], b = line[places.Crossings[c].To], toe = people[p].At, along = b - a;
                float part = Vector3.Dot(toe - a, along) / along.sqrMagnitude;
                if (part is < 0.2f or > 0.8f) continue;
                Vector3 aside = toe - (a + along * part);
                aside.y = 0f;
                if (aside.magnitude > 0.7f) continue;
                Shortest(from, places.Crossings[c].From, out int way);
                Follow(rat, from, places.Crossings[c].From, way);
                int steps = Mathf.RoundToInt(along.magnitude / Rat.Step);
                for (int i = 1; i <= steps; i++) rat.Add(a + along * i / steps + aside * Mathf.Exp(-Mathf.Pow((i / (float)steps - part) * along.magnitude / 0.5f, 2f)));
                (rat.IsBold, rat.Crossing) = (true, c);
                GoHome(rat, places.Crossings[c].To, 1, 0);
                return true;
            }
        return false;
    }

    // From where it is to a hole: for people the nearest, for him one that lies further from his door.
    void Flee(Rat rat, Vector3 from, bool isHim)
    {
        Vector3 at = rat.At;
        // Only its head was out.
        if (!isHim)
            foreach (LifePlaces.Hole own in places.Holes)
            {
                if ((own.Mouth - at).sqrMagnitude > 0.02f || Vector3.Dot(at - own.Mouth, own.In) < -0.08f) continue;
                rat.Begin();
                rat.Add(at);
                rat.AddStraight(at, own.Mouth + own.In * Hidden);
                rat.Run(true);
                return;
            }
        int start = Nearest(at), crossing = rat.Crossing;
        bool isInHole = false;
        foreach (LifePlaces.Hole own in places.Holes) isInHole |= Vector3.Dot(at - own.Mouth, own.In) > 0f && (at - own.Mouth).sqrMagnitude < Hidden * Hidden;
        bool isOver = !isInHole && crossing >= 0 && (line[start] - at).sqrMagnitude > 0.03f;
        if (isOver)
        {
            int a = places.Crossings[crossing].From, b = places.Crossings[crossing].To;
            float Worth(int end) => Vector3.Distance(line[end], from) - 0.5f * Vector3.Distance(line[end], at);
            start = Worth(a) > Worth(b) ? a : b;
        }
        float dread = Vector3.Distance(at, from), best = float.PositiveInfinity;
        int goal = -1, way = 1;
        for (int side = -1; side <= 1; side += 2)
        {
            int i = start;
            float closest = dread, furthest = 0f;
            if (isHim) foreach (LifePlaces.Hole hole in places.Holes) furthest = Mathf.Max(furthest, Vector3.Distance(hole.Mouth, from));
            for (int far = 0; far < line.Length; far++, i = Next(i, side))
            {
                float away = Vector3.Distance(line[i], from);
                closest = Mathf.Min(closest, away);
                if (holeAt[i] < 0 || isHim && away < Mathf.Min(dread + LeastOnward, furthest - 0.5f)) continue;
                float worth = far * Rat.Step + (closest < dread * 0.75f - 0.1f ? 40f : 0f);
                if (worth < best) (best, goal, way) = (worth, holeAt[i], side);
                break;
            }
        }
        bool hasCrumb = rat.HasCrumb;
        rat.Begin();
        rat.HasCrumb = hasCrumb && !isHim;
        rat.Crossing = crossing;
        rat.Add(at);
        rat.AddStraight(at, line[start]);
        Follow(rat, start, places.Holes[goal].At, way);
        GoIn(rat, places.Holes[goal]);
        rat.Run(true);
        if (!isHim) HasSqueak = Random.value < 0.35f;
    }

    int Nearest(Vector3 place)
    {
        int best = 0;
        float least = float.PositiveInfinity;
        for (int i = 0; i < line.Length; i++)
        {
            float far = (line[i] - place).sqrMagnitude;
            if (far < least) (best, least) = (i, far);
        }
        return best;
    }

    // Out of sight: the next time it begins anew.
    public void Clear()
    {
        foreach (Rat rat in Rats) if (rat.IsOut) rat.Hide(Random.Range(2f, 14f));
    }
}
