using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum HomeSpot { Stairs, Gate, Road, Gone, BackSeat }

[Serializable]
public class HomeState
{
    public float Distance = HomeGame.From;
    public bool IsDriving;
}

[Serializable]
public struct HomeAsk { }

// The way back down. Everything follows from the distance, which the deciding computer sends now and then.
[DefaultExecutionOrder(5)]
public class HomeGame : Post<HomeState, HomeAsk>
{
    // Measured along the road: from the yard, past the last bend behind which he can stand, to just before the end.
    public const float From = 12f, ThroughGate = 30f, GateFrom = 66f, RoadFrom = 252f, GoneFrom = 322f, RustleAt = 560f, End = 690f, RoadSpot = 240f;
    const float MouseSpeed = 0.09f, TellEvery = 1f, Shake = 0.35f;
    static float Slow = 2.4f, Fast = 8.5f;

    public Drive Van;
    // Per body.
    public Sitting[] Seats;

    float untilTell;
    bool isSitting;

    protected override string Line => "home";
    public float Distance => State.Distance;

    public static HomeSpot SpotAt(float distance) => distance < GateFrom ? HomeSpot.Stairs : distance < RoadFrom ? HomeSpot.Gate : distance < GoneFrom ? HomeSpot.Road : distance < RustleAt ? HomeSpot.Gone : HomeSpot.BackSeat;

    // Slowly through the gate, and then as fast as an old van dares.
    public static float SpeedAt(float distance) => Mathf.Lerp(Slow, Fast, Mathf.InverseLerp(ThroughGate, ThroughGate + 40f, distance));

    void Start()
    {
        Van.Place(Distance, 0f);
        Tune.Slider("Home/Slow", () => Slow, v => Slow = v, 0.5f, 10f);
        Tune.Slider("Home/Fast", () => Fast, v => Fast = v, 2f, 20f);
    }

    protected override void Judge(HomeAsk ask, int body) { }

    public void Go(float distance)
    {
        (State.Distance, State.IsDriving) = (distance, true);
        Changed();
    }

    // What comes in is a moment old; only a real difference is put right.
    protected override void Heard(HomeState before)
    {
        if (before != null && Mathf.Abs(before.Distance - State.Distance) < 4f) State.Distance = Mathf.Lerp(before.Distance, State.Distance, 0.2f);
    }

    protected override void Update()
    {
        if (!isSitting)
        {
            isSitting = true;
            foreach (Sitting seat in Seats) seat.Sit(true);
        }
        // Nobody walks here.
        if (Stage.Partner.enabled) Stage.Partner.enabled = false;
        if (State.IsDriving) State.Distance = Mathf.Min(End, State.Distance + SpeedAt(State.Distance) * Time.deltaTime);
        Van.Place(State.Distance, State.IsDriving ? Shake : 0f);
        untilTell -= Time.deltaTime;
        if (Decides && untilTell <= 0f)
        {
            untilTell = TellEvery;
            Changed();
        }
        if (Time.timeScale > 0f) Seats[Me].Look(Vector2.Scale(Mouse.current.delta.ReadValue(), Settings.Mouse) * MouseSpeed);
        base.Update();
    }
}
