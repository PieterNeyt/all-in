using UnityEngine;

public enum RatDoes : byte { Hides, Runs, Looks, Sits, Gnaws }

// One rat: the way it goes and what it stops for. Everything in places of its room; RatNest gives it a way, RatBody shows it.
public class Rat
{
    public const float Step = LifePlaces.Step;
    const float Trots = 0.75f, Push = 13f, Brake = 11f, Ahead = 0.07f, Turns = 520f, TurnsScared = 1100f, Apart = 0.13f, Slants = 0.7f;
    const int MostStops = 8;

    struct Stop
    {
        public float At, Seconds;
        public RatDoes What;
    }

    readonly Stop[] stops = new Stop[MostStops];
    readonly Vector3[] way;
    int count, stopCount, nextStop;
    float gone, pause, aside;

    public RatBody Body;
    public RatDoes Does { get; private set; }
    public bool IsScared { get; private set; }
    // Runs over a foot and does not mind.
    public bool IsBold;
    public bool HasCrumb;
    // Until it runs from what it has seen; below 0 when it saw nothing.
    public float Startled = -1f;
    // Until it comes out by itself.
    public float Waits;
    public float Fast = 2.7f;
    public Vector3 At { get; private set; }
    public float Yaw { get; private set; }
    public float Speed { get; private set; }
    // Where it looks, when it has seen somebody.
    public Vector3? Sees;
    // The way over the open floor that it is on, or -1.
    public int Crossing = -1;
    // Which side of its way is the open floor: 1 for right, -1 for left. And how many others it goes past there, as RatNest says.
    public int Open = 1, Lane;
    public bool IsOut => Does != RatDoes.Hides;
    public float Gone => gone;
    public float Left => (count - 1) * Step - gone;

    public Rat(int longest) => way = new Vector3[longest];

    // ---- Making its way

    public void Begin() => (count, stopCount, nextStop, gone, pause, aside, IsScared, Startled, Sees, Crossing, HasCrumb, IsBold) = (0, 0, 0, 0f, 0f, 0f, false, -1f, null, -1, false, false);

    public void Add(Vector3 place) => way[count++] = place;

    public void AddStraight(Vector3 from, Vector3 to)
    {
        int steps = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / Step));
        for (int i = 1; i <= steps; i++) Add(Vector3.Lerp(from, to, i / (float)steps));
    }

    public float Length => (count - 1) * Step;

    public void StopAt(float at, float seconds, RatDoes what)
    {
        if (stopCount < MostStops) stops[stopCount++] = new Stop { At = at, Seconds = seconds, What = what };
    }

    // From the beginning of its way, with nothing behind it yet.
    public void Appear()
    {
        (At, gone, Speed, Does) = (way[0], 0f, 0f, RatDoes.Runs);
        Yaw = YawOf(Along(Ahead) - At);
    }

    // It has been here for a while.
    public void Stay(float yaw, RatDoes what)
    {
        (Yaw, Does, pause) = (yaw, what, float.PositiveInfinity);
    }

    public void Run(bool isScared) => (Does, IsScared, pause, Startled, Sees) = (RatDoes.Runs, isScared, 0f, -1f, null);

    public void Hide(float waits) => (Does, Waits, Speed) = (RatDoes.Hides, waits, 0f);

    // Stock-still.
    public void Freeze(float seconds, Vector3 sees)
    {
        (Startled, Sees) = (seconds, sees);
        if (Does == RatDoes.Runs || Does == RatDoes.Gnaws) (Does, pause) = (RatDoes.Looks, seconds + 0.2f);
    }

    static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

    Vector3 Straight(float along)
    {
        float f = Mathf.Clamp(along / Step, 0f, count - 1.001f);
        int i = (int)f;
        return Vector3.LerpUnclamped(way[i], way[i + 1], f - i);
    }

    // Its corners are round.
    Vector3 Along(float along) => (Straight(along - 0.045f) + Straight(along) * 2f + Straight(along + 0.045f)) / 4f;

    Vector3 Place(float along, float aside)
    {
        Vector3 on = Along(along), way = Straight(along + 0.2f) - Straight(along - 0.2f);
        return on + new Vector3(way.z, 0f, -way.x).normalized * aside;
    }

    // ---- Going it

    public void Move(float delta)
    {
        if (Does != RatDoes.Runs)
        {
            Speed = Mathf.MoveTowards(Speed, 0f, Brake * 2f * delta);
            gone += Speed * delta;
            At = Place(gone, aside);
            pause -= delta;
            if (pause <= 0f) Does = RatDoes.Runs;
            return;
        }
        float goal = !IsScared && nextStop < stopCount ? stops[nextStop].At : Length;
        float left = goal - gone;
        // Into the hole at full speed.
        float wanted = IsScared ? Fast : IsBold ? 1.7f : Trots;
        if (goal < Length) wanted = Mathf.Min(wanted, Mathf.Sqrt(2f * Brake * Mathf.Max(left, 0f)) + 0.05f);
        float beside = Open * Lane * Apart;
        Vector3 to = Place(gone + Ahead, Mathf.MoveTowards(aside, beside, Slants * Ahead)) - At;
        float off = Mathf.DeltaAngle(Yaw, YawOf(to)), most = (IsScared ? TurnsScared : Turns) * delta;
        Yaw += Mathf.Clamp(off, -most, most);
        wanted *= Mathf.Clamp(1.15f - Mathf.Abs(off) / 75f, 0.12f, 1f);
        Speed = Mathf.MoveTowards(Speed, wanted, (wanted > Speed ? Push : Brake * 1.6f) * delta);
        gone += Speed * delta;
        aside = Mathf.MoveTowards(aside, beside, Slants * Speed * delta);
        At = Place(gone, aside);
        if (gone < goal - 0.005f) return;
        if (goal >= Length)
        {
            Does = RatDoes.Hides;
            return;
        }
        Stop stop = stops[nextStop++];
        (Does, pause) = (stop.What, stop.Seconds);
    }
}
