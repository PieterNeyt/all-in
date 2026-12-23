using System;
using System.Collections;
using UnityEngine;

// The story of the way home: he waves, he waves, he waves, and then for a long time nothing.
public class Home : Teller
{
    public HomeGame Game;
    // In the order of HomeSpot. Where he is gone he is far behind.
    public Transform[] Spots;

    public override float Dread => HomeShow.DreadAt(Game.Distance);
    public override Transform StartsAt => Starts[0];

    void Start()
    {
        foreach ((string name, float at) in new[] { ("Leaving", HomeGame.From), ("Gate", HomeGame.GateFrom), ("Roadside", HomeGame.RoadFrom - 10f), ("Nothing", HomeGame.GoneFrom), ("In the road", HomeShow.Coughs - 20f), ("Back seat", HomeGame.RustleAt - 10f) })
            Tune.Button("Time/Home/" + name, () => Jump(at), this);
    }

    public override void Begin() => Jump(HomeGame.From);

    void Jump(float distance)
    {
        if (!Session.Decides) return;
        Hush();
        State = new StoryState { MouthStops = 1f, IsHostHere = true, Line = State.Line, Variant = State.Variant, Spoken = State.Spoken, Blinks = State.Blinks, Tugs = State.Tugs, Jumps = State.Jumps };
        isTelling = true;
        Game.Go(distance);
        Watch();
        StartCoroutine(Drive());
    }

    protected override void Watch()
    {
        Transform spot = Spots[(int)HomeGame.SpotAt(Game.Distance)];
        (State.HostAt, State.HostTurn) = (spot.position, spot.eulerAngles.y);
    }

    static bool IsComputer(Speaker who) => ComputerBody.IsHere && NetStage.Now.Other.Who == who;

    IEnumerator Drive()
    {
        while (Game.Distance < HomeGame.RustleAt - 20f) yield return null;
        State.IsHushed = true;
        while (Game.Distance < HomeGame.RustleAt + 34f) yield return null;
        if (IsComputer(Speaker.Nerd)) Say("home.eating", 0f);
        yield return Quiet();
        yield return new WaitForSeconds(1.4f);
        if (IsComputer(Speaker.Driver)) Say("home.no", 0f);
        while (Game.Distance < HomeGame.RustleAt + 100f) yield return null;
        Say("home.there", 0f);
    }
}
