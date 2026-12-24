using System;
using UnityEngine;

// Locked: the first night, looking for the key. Stare: he stands in the hall. Out: the clock runs. Demon: time is up and somebody is still outside.
// Home: the door is shut, sell and buy; the next night begins when somebody opens the door.
public enum NightPhase : byte { Locked, Stare, Out, Demon, Home }

[Serializable]
public class NightState
{
    public NightPhase Phase;
    public int Number = 1, Money, KeyPlace;
    public float Left = Night.Length;
    public bool HasKey;
    // A bit for every room, by number.
    public int Opened;
    // The rooms of the ring as they lie tonight.
    public int[] Order = new int[0];
    // A bit for every body that lies tied to its bed.
    public int Tied;
    public uint Seed;
}

[Serializable]
public struct NightAsk
{
    public int What, Which;
}

// Owner: night. The clock, the money and the locks. Everybody reads State; what changes it is only called where it is decided (Session.Decides).
public class Night : Post<NightState, NightAsk>
{
    // In seconds.
    public const float Length = 300f;
    public static Night Now { get; private set; }

    protected override string Line => "night";
    protected override void Judge(NightAsk ask, int body) => throw new NotImplementedException();

    // On every computer, when the phase is another one.
    public event Action<NightPhase> Turned;

    // From 0 at the start of a night to 1 when time is up. How strong he is and how he looks follows from this and nothing else.
    public float Danger => throw new NotImplementedException();
    public bool IsOpened(int room) => throw new NotImplementedException();
    public bool IsTied(int body) => throw new NotImplementedException();
    public void Earn(int coins) => throw new NotImplementedException();
    public bool Pay(int coins) => throw new NotImplementedException();
    public void Unlock(int room) => throw new NotImplementedException();
    // He got somebody: tied to the bed. With everybody tied the night is over.
    public void Tie(int body) => throw new NotImplementedException();
    public void Untie(int body) => throw new NotImplementedException();
    void Fire() => Turned?.Invoke(State.Phase);
}
