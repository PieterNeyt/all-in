using System;
using UnityEngine;

[Serializable]
public class WhistleState
{
    // By body, only goes up: how often he whistled.
    public int[] Times = new int[Crew.Most];
}

[Serializable]
public struct WhistleAsk { }

// Somebody whistles to be found: his friends hear it up to three rooms away, out of the doorway that leads to him. The demon hears it too. After Hunter, which has moved him.
[DefaultExecutionOrder(29)]
public class Whistles : Post<WhistleState, WhistleAsk>
{
    // Metres along the way: how far the demon hears it, and where it is half as loud, with what a shut door adds.
    const float DemonHears = 20f, Halves = 10f, ShutDoor = 5f, Near = 5f, Loud = 0.8f;
    const int Rooms = 3;
    public const float Again = 1.6f;

    protected override string Line => "whistles";

    readonly int[] heard = new int[Crew.Most];
    readonly float[] last = new float[Crew.Most];
    float ready;

    static bool Can(int body) => Night.Now.IsLoose(body) && !Hunter.Now.IsHidden(body) && !Hunter.Now.Drags(body);

    protected override void Judge(WhistleAsk ask, int body)
    {
        // A slow line can bring two at once.
        if (!Can(body) || Time.time - last[body] < Again / 2f) return;
        last[body] = Time.time;
        State.Times[body]++;
        Hunter.Now.Noise(Crew.Now.At(body), DemonHears);
        Changed();
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(WhistleState before)
    {
        if (before == null) Array.Copy(State.Times, heard, heard.Length);
    }

    protected override void Update()
    {
        base.Update();
        if (Crew.Now.Mine.HasControl && Keys.Down(Do.Whistle) && Time.time >= ready && Can(Me))
        {
            ready = Time.time + Again;
            Ask(new WhistleAsk());
        }
        for (int body = 0; body < Crew.Most; body++)
        {
            if (heard[body] == State.Times[body]) continue;
            heard[body] = State.Times[body];
            Sound(body);
        }
    }

    // Everybody has a tone of his own. No numbers: those are variations to the Mixer.
    public static readonly string[] Names = { "Whistle first", "Whistle second", "Whistle third", "Whistle fourth" };

    static void Sound(int body)
    {
        string name = Names[body];
        RoomSpot at = Crew.Now.At(body);
        if (at.Room == House.Now.Here)
        {
            Mixer.Here.Play(name, Crew.Now.Bodies[body].transform.position + Vector3.up * 1.6f, Loud).minDistance = Near;
            return;
        }
        int[] order = Night.Now.State.Order;
        if (NightRing.Way(order, NightRooms.Every, at.Room, House.Now.Here).Count > Rooms || !House.Now.Hear(at, out Vector3 from, out float length, out int shut)) return;
        Mixer.Here.Play(name, from, Loud * Halves / (Halves + length + shut * ShutDoor)).minDistance = Near;
    }
}
