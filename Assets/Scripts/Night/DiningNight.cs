using System;
using UnityEngine;

[Serializable]
public class DiningState
{
    public int Night;
    // A bit for every chair that lies on its back.
    public int Tipped;
    // How many times something fell off the table, and where the last time, in the room.
    public int Falls;
    public Vector3 FellAt;
}

[Serializable]
public struct DiningAsk
{
    public int Chair;
}

// The dining hall at night: chairs that anybody can tip over, and a table from which something falls now and then.
public class DiningNight : Post<DiningState, DiningAsk>
{
    public const int Number = 12;
    const float ChairHeard = 5f, FallHeard = 8f, Reach = 2.6f, TipTime = 0.6f, LiesAt = 85f, HindFeet = -0.425f, Shortest = 45f, Longest = 110f, Away = 50f;

    public static DiningNight Now { get; private set; }

    public Transform[] Chairs;
    // Of every chair the seat and the back, one after the other.
    public Transform[] Solids;

    Pose[] chairs, solids;
    float[] tipped;
    bool[] isSolid;
    int falls;
    float untilFall = Shortest;

    protected override string Line => "dining";

    void Awake()
    {
        Now = this;
        (chairs, solids) = (Array.ConvertAll(Chairs, Of), Array.ConvertAll(Solids, Of));
        (tipped, isSolid) = (new float[Chairs.Length], new bool[Chairs.Length]);
        Array.Fill(isSolid, true);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    static Pose Of(Transform thing) => new Pose(thing.localPosition, thing.localRotation);

    public bool IsDown(int chair) => (State.Tipped >> chair & 1) == 1;
    public void Tip(int chair) => Ask(new DiningAsk { Chair = chair });

    protected override void Judge(DiningAsk ask, int body)
    {
        if (ask.Chair < 0 || ask.Chair >= Chairs.Length || IsDown(ask.Chair)) return;
        RoomSpot by = Crew.Now.At(body);
        if (by.Room != Number || (by.At - chairs[ask.Chair].position).magnitude > Reach) return;
        State.Tipped |= 1 << ask.Chair;
        Bags.Now.Spill(new RoomSpot(Number, chairs[ask.Chair].position));
        Changed();
        Hunter.Now.Noise(new RoomSpot(Number, chairs[ask.Chair].position), ChairHeard);
    }

    // Whoever comes in later finds them on the floor.
    protected override void Heard(DiningState before)
    {
        if (before != null) return;
        for (int i = 0; i < Chairs.Length; i++) tipped[i] = IsDown(i) ? 1f : 0f;
        falls = State.Falls;
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        for (int i = 0; i < Chairs.Length; i++) Show(i);
        if (falls == State.Falls) return;
        falls = State.Falls;
        Sound("Cutlery", State.FellAt, 1f);
    }

    void Decide()
    {
        NightState night = Night.Now.State;
        // They stand again before anybody comes back.
        if (State.Night != night.Number)
        {
            (State.Night, State.Tipped) = (night.Number, 0);
            Changed();
        }
        if (night.Phase != NightPhase.Out && night.Phase != NightPhase.Demon || !IsAnybodyHere()) return;
        untilFall -= Time.deltaTime;
        if (untilFall > 0f) return;
        untilFall = UnityEngine.Random.Range(Shortest, Longest);
        State.Falls++;
        State.FellAt = new Vector3(UnityEngine.Random.value < 0.5f ? -1.4f : 1.4f, 0f, UnityEngine.Random.Range(-7f, 9f));
        Changed();
        Hunter.Now.Noise(new RoomSpot(Number, State.FellAt), FallHeard);
    }

    static bool IsAnybodyHere()
    {
        foreach (int body in Crew.Now.Playing) if (Crew.Now.At(body).Room == Number) return true;
        return false;
    }

    static void Sound(string name, Vector3 at, float loudness)
    {
        if (House.Now.IsPlaced(Number)) Mixer.Here.Play(name, House.Now.World(new RoomSpot(Number, at)), loudness);
    }

    void Show(int i)
    {
        bool isDown = IsDown(i);
        if (isDown && tipped[i] < 1f)
        {
            tipped[i] = Mathf.Min(1f, tipped[i] + Time.deltaTime / TipTime);
            if (tipped[i] == 1f) Sound("Loot thuds", chairs[i].position, 0.9f);
        }
        else if (!isDown) tipped[i] = 0f;

        float angle = LiesAt * tipped[i] * tipped[i];
        Quaternion lean = chairs[i].rotation * Quaternion.Euler(-angle, 0f, 0f) * Quaternion.Inverse(chairs[i].rotation);
        Vector3 feet = chairs[i].position + chairs[i].rotation * new Vector3(0f, 0f, HindFeet);
        Pose Leant(Pose rest) => new Pose(feet + lean * (rest.position - feet), lean * rest.rotation);
        Put(Chairs[i], Leant(chairs[i]));

        // Not solid while it falls, nor as long as this player stands where it lies.
        if (tipped[i] < 1f) isSolid[i] = tipped[i] == 0f;
        else if (!isSolid[i]) isSolid[i] = !IsInTheWay(i);
        for (int k = 2 * i; k < 2 * i + 2; k++)
        {
            Pose at = Leant(solids[k]);
            if (!isSolid[i]) at.position += Vector3.down * Away;
            Put(Solids[k], at);
        }
    }

    bool IsInTheWay(int i)
    {
        RoomSpot me = Crew.Now.At(Crew.Now.Me);
        if (me.Room != Number) return false;
        Vector3 off = Quaternion.Inverse(chairs[i].rotation) * (me.At - chairs[i].position);
        return Mathf.Abs(off.x) < 0.9f && off.z > -3f && off.z < 0.9f;
    }

    static void Put(Transform thing, Pose at)
    {
        if (thing.localPosition != at.position || thing.localRotation != at.rotation) thing.SetLocalPositionAndRotation(at.position, at.rotation);
    }
}
