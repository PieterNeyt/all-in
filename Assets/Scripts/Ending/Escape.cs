using System;
using System.Collections;
using UnityEngine;

// The story of the way out. It is quiet here: nobody follows, and he only speaks when they are almost gone.
public class Escape : Teller, IHinted
{
    const float BroSilence = 8f, HostSilence = 4f, WheelWaits = 25f, LooksAtHand = 2.4f, WavesAlone = 14f, ComesEvery = 9f;

    public EscapeGame Game;
    // Behind them in the dark, at the top of the stairs, and at his own table.
    public Transform FarBehind, OnStairs, AtTable;
    public Transform BroPlace;

    EscapeStep told = (EscapeStep)(-1);
    bool isComing;

    // Quiet beside the bro. In the yard it comes back with every turn of the wheel, and it stays until they drive.
    public override float Dread => Game.State.Step switch
    {
        EscapeStep.Frames => 0.35f,
        EscapeStep.Yard => Game.State.IsGateOpen ? 0.7f : Game.State.IsHostShown ? 0.3f + 0.2f * Game.State.Wheel : 0f,
        EscapeStep.Away => 0.8f,
        _ => 0f,
    };

    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow => Game.HintNow;

    void Start()
    {
        TuneHost();
        foreach (EscapeStep step in Enum.GetValues(typeof(EscapeStep))) Tune.Button($"Time/Escape/{(int)step + 1} {step}", () => Jump(step), this);
    }

    public override void Begin()
    {
        State = new StoryState { MouthStops = 1f, IsHostHere = true, Jumps = State.Jumps };
        isTelling = true;
        Watch();
    }

    void Jump(EscapeStep step)
    {
        if (!Session.Decides || !isTelling) return;
        Game.Set(s => (s.IsHostShown, s.HostWave, s.IsOver) = (step == EscapeStep.Breakfast, 0, false));
        Game.Jump(step);
        told = (EscapeStep)(-1);
        Watch();
        State.Jumps++;
    }

    protected override void Watch()
    {
        EscapeStep now = Game.State.Step;
        State.Step = (int)now;
        if (now == told) return;
        (told, isComing) = (now, false);
        // Nothing is heard beside him, and nobody is scolded there.
        State.IsHushed = now == EscapeStep.LastDoor;
        // Before the yard he hears nothing and answers nobody.
        State.IsHostHere = now >= EscapeStep.Yard;
        Hush();
        if (now == EscapeStep.Frames) StartCoroutine(Frames());
        if (now == EscapeStep.LastDoor) StartCoroutine(LastDoor());
        if (now == EscapeStep.Yard) StartCoroutine(Yard());
        if (now == EscapeStep.Breakfast) StartCoroutine(Breakfast());
        if (now == EscapeStep.Morning) StartCoroutine(Morning());
    }

    void Put(Transform place) => (State.HostAt, State.HostTurn, State.Gesture) = (place.position, place.eulerAngles.y, Gesture.Folded);

    // What a player says is only said for them when nobody plays that body.
    static bool IsComputer(Speaker who) => ComputerBody.IsHere && NetStage.Now.Other.Who == who;

    IEnumerator Frames()
    {
        Put(FarBehind);
        while (!Game.State.HasSeenLast) yield return null;
        yield return new WaitForSeconds(2.5f);
        if (IsComputer(Speaker.Driver)) Say("escape.last", 0f);
    }

    IEnumerator LastDoor()
    {
        Put(FarBehind);
        while (!Players.Exists(p => (p.transform.position - BroPlace.position).sqrMagnitude < 16f)) yield return null;
        yield return new WaitForSeconds(BroSilence);
        // Somebody who already squeezed past has seen it.
        if (IsComputer(Speaker.Nerd) && !Game.State.IsOut[0] && !Game.State.IsOut[1]) Say("escape.bro", 2f);
    }

    IEnumerator Yard()
    {
        Put(FarBehind);
        yield return new WaitForSeconds(HostSilence);
        Say("escape.seat", 0f);
        Say("escape.liked", HostSilence);
        yield return Quiet();
        for (float t = 0f; t < WheelWaits && Game.State.Wheel < 0.3f; t += Time.deltaTime) yield return null;
        yield return UntilUnseen(OnStairs.position, 10f);
        Put(OnStairs);
        Game.Set(s => s.IsHostShown = true);
        yield return new WaitForSeconds(HostSilence);
        Say("escape.breakfast", 0f);
        Say("escape.included", HostSilence);
        yield return Quiet();
        while (!Game.State.IsGateOpen) yield return null;
        yield return new WaitForSeconds(2f);
        int waves = Game.State.Waves[0] + Game.State.Waves[1];
        Game.Set(s => s.HostWave = 1);
        for (float t = 0f; Game.State.Waves[0] + Game.State.Waves[1] == waves; t += Time.deltaTime)
        {
            if (t > WavesAlone && !isComing) StartCoroutine(Come());
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);
        Game.Set(s => s.HostWave = 2);
        yield return new WaitForSeconds(LooksAtHand);
        Game.Set(s => s.HostWave = 3);
        if (!isComing) StartCoroutine(Come());
    }

    // Down the stairs and to the van, only while nobody looks, and he never stops waving. He does nobody any harm.
    IEnumerator Come()
    {
        isComing = true;
        while (true)
        {
            Creep(true);
            yield return new WaitForSeconds(ComesEvery);
        }
    }

    // The candles go out for a moment and they stand at the table.
    IEnumerator Breakfast()
    {
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Put(AtTable);
        Game.Set(s => (s.IsHostShown, s.HostWave) = (true, 0));
        State.Jumps++;
    }

    IEnumerator Morning()
    {
        Put(AtTable);
        Game.Set(s => s.IsHostShown = true);
        yield return new WaitForSeconds(EscapeShow.SunAfter + EscapeShow.SunTime);
        Say("escape.morning", 1f);
        yield return Quiet();
        yield return new WaitForSeconds(3f);
        Game.Set(s => s.IsOver = true);
    }
}
