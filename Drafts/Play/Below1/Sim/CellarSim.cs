using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Plays the rules of the cellar through: together, alone in either body, with somebody who leaves halfway, and against the grain.
class World : ICellarWorld
{
    public readonly List<string> Said = new List<string>();
    public float QuietAt, Now;
    public bool IsUnseen;
    public bool IsQuiet => Now >= QuietAt;
    public bool IsBookUnseen => IsUnseen;

    public void Say(string what)
    {
        Said.Add(what);
        QuietAt = Now + 3f;
    }
}

class Play
{
    const float Delta = 0.05f, Speed = 2.3f;

    public readonly World World = new World();
    public readonly CellarRules Rules;
    public readonly Vector3[] At = { new Vector3(-8.3f, 0f, -4.3f), new Vector3(-6.6f, 0f, -4.4f) };
    public int Computer = -1;
    readonly List<Vector3> way = new List<Vector3>();
    readonly List<Vector3>[] walks = { new List<Vector3>(), new List<Vector3>() };

    public Play(CellarStep step = CellarStep.Silence) => Rules = step == CellarStep.Silence ? new CellarRules(World) : CellarRules.At(step, World);
    public CellarState Now => Rules.Now;

    public void Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Delta) Tick();
    }

    public bool Until(Func<bool> isSo, float most)
    {
        for (float t = 0f; t < most && !isSo(); t += Delta) Tick();
        return isSo();
    }

    void Tick()
    {
        World.Now += Delta;
        for (int i = 0; i < 2; i++)
        {
            if (walks[i].Count == 0) continue;
            At[i] = Vector3.MoveTowards(At[i], walks[i][0], Speed * Delta);
            if (Vector3.Distance(At[i], walks[i][0]) < 0.01f) walks[i].RemoveAt(0);
        }
        Rules.Step(At[0], At[1], Computer, Delta);
        if (Computer >= 0) Help();
    }

    // As CellarGame leads the body of the computer.
    void Help()
    {
        CellarErrand errand = Rules.Errand;
        if (errand != CellarErrand.None)
        {
            int goal = CellarRules.PlaceOf(errand);
            if (CellarMap.Flat(At[Computer], CellarMap.Places[goal]) > 0.4f)
            {
                if (walks[Computer].Count == 0) Go(Computer, goal);
            }
            else if (errand == CellarErrand.Tongs) Climb(Computer);
            else if (errand == CellarErrand.Lever) Rules.Use(CellarUse.Lever, Computer);
            else if (errand == CellarErrand.Lamp && Now.LampBy != Computer) Rules.Use(CellarUse.Lamp, Computer);
        }
        else if (CellarMap.TunnelOf(At[1 - Computer]) >= 0) At[Computer] = At[1 - Computer];
    }

    public void Climb(int body)
    {
        At[body].y = CellarMap.CrateHigh;
        Rules.Step(At[0], At[1], Computer, 0.001f);
        Rules.Use(CellarUse.Tongs, body);
        At[body].y = 0f;
        Rules.Step(At[0], At[1], Computer, 0.001f);
    }

    public void Go(int body, int place)
    {
        if (!CellarMap.Find(At[body], place, body, Now.IsLeverPulled, way)) throw new Exception($"No way for {body} from {At[body]} to {place}.");
        walks[body].Clear();
        walks[body].AddRange(way);
    }

    public void Walk(int body, int place)
    {
        Go(body, place);
        if (!Until(() => walks[body].Count == 0, 60f)) throw new Exception("Never got there.");
    }

    public void Own(int body, int tunnel, float x, float z)
    {
        walks[body].Clear();
        At[body] = CellarMap.World(tunnel, new Vector3(x, 0f, z));
        Wait(0.1f);
    }
}

static class CellarSim
{
    static int failed, passed;

    static void Is(bool isSo, string what)
    {
        if (isSo) passed++;
        else failed++;
        if (!isSo) Console.WriteLine("WRONG  " + what);
    }

    static void Main()
    {
        Together();
        foreach (int me in new[] { CellarMap.Big, CellarMap.Nerd }) Alone(me);
        for (int stop = 0; stop < 5; stop++) foreach (int stays in new[] { 0, 1 }) Leaves(stop, stays);
        Refuses();
        Book();
        Tunnels();
        Map();
        Console.WriteLine($"{passed} right, {failed} wrong");
        Environment.Exit(failed == 0 ? 0 : 1);
    }

    static void PushAll(Play play, int who)
    {
        for (int i = 0; i < 20 && play.Now.Crate < 1f; i++)
        {
            play.Rules.Use(CellarUse.Crate, who);
            play.Wait(0.7f);
        }
    }

    static void TakeTongs(Play play)
    {
        play.Walk(1, CellarMap.CrateFront);
        play.Climb(1);
    }

    static void Together()
    {
        var play = new Play();
        play.Wait(10f);
        PushAll(play, 0);
        Is(play.Now.Crate == 1f, "the crate gets there");
        TakeTongs(play);
        Is(play.Now.HasTongs, "the tongs come off the hook");
        Is(play.World.Said.Count == 0, "nobody says anything in the first minute");
        play.Rules.Use(CellarUse.Squeeze, 0);
        play.Wait(2f);
        play.Rules.Use(CellarUse.Squeeze, 1);
        play.Wait(2f);
        Is(play.Now.Step < CellarStep.Loose, "one after the other does not cut");
        play.Rules.Use(CellarUse.Squeeze, 0);
        play.Wait(0.8f);
        play.Rules.Use(CellarUse.Squeeze, 1);
        Is(play.Now.Step == CellarStep.Loose, "together it cuts");
        Is(play.World.Said.SequenceEqual(new[] { "morning", "apart" }), "he wakes up and sees it: " + string.Join(" ", play.World.Said));
        play.Rules.Use(CellarUse.Case, 0);
        Is(!play.Now.IsCaseOpen, "first the lock");
        play.Rules.Use(CellarUse.Case, 1);
        Is(play.Now.IsCaseOpen && play.World.Said.Count == 2, "the case opens, and two people talk themselves");
        play.Walk(1, CellarMap.Lever);
        play.Rules.Use(CellarUse.Lever, 1);
        play.Walk(0, CellarMap.Lamp);
        play.Walk(1, CellarMap.Reader);
        play.Wait(20f);
        Is(!play.Now.IsRead, "in the dark nobody reads");
        play.Rules.Use(CellarUse.Lamp, 0);
        Is(play.Until(() => play.Now.IsRead, 8f), "in the light somebody does");
        play.Walk(0, CellarMap.Passage);
        Is(play.Now.LampBy < 0, "whoever walks away lets go of the lamp");
        play.Own(0, 0, 3.9f, 0.2f);
        Is(play.Now.Step == CellarStep.First, "the first junction");
    }

    static void Alone(int me)
    {
        string who = me == 0 ? "big one" : "nerd";
        var play = new Play { Computer = 1 - me };
        play.Wait(1f);
        PushAll(play, me);
        Is(play.Now.Crate == 1f, who + " alone: the crate");
        if (me == 1) TakeTongs(play);
        Is(play.Until(() => play.Now.HasTongs, 20f), who + " alone: the tongs");
        play.Rules.Use(CellarUse.Squeeze, me);
        Is(play.Until(() => play.Now.Step == CellarStep.Loose, 3f), who + " alone: the chain");
        Finish(play, me, who + " alone: ");
        for (int tunnel = 0; tunnel < 3; tunnel++)
        {
            play.Own(me, tunnel, 3.9f, -4.8f);
            play.Wait(2f);
            play.Own(me, tunnel, 8.5f, 0.2f);
            play.Own(me, tunnel, 8.5f, 4.9f);
        }
        Is(play.Now.Step == CellarStep.Gone, who + " alone: out");
        Is(play.Now.Tugged == me, who + " alone: feels the tug");
    }

    static void Finish(Play play, int me, string when)
    {
        if (me == 1 && play.Now.Step == CellarStep.Loose)
        {
            play.Walk(1, CellarMap.Lever);
            play.Rules.Use(CellarUse.Lever, 1);
        }
        Is(play.Until(() => play.Now.Step == CellarStep.Book, 40f), when + "door");
        play.Walk(me, me == 1 ? CellarMap.Reader : CellarMap.Lamp);
        if (me == 0) play.Rules.Use(CellarUse.Lamp, 0);
        Is(play.Until(() => play.Now.IsRead, 40f), when + "book");
    }

    // The computer takes over the body of whoever leaves, at any moment.
    static void Leaves(int stop, int stays)
    {
        var play = new Play();
        play.Wait(5f);
        if (stop > 0) PushAll(play, 0);
        if (stop > 1) TakeTongs(play);
        if (stop > 2)
        {
            play.Rules.Use(CellarUse.Squeeze, 0);
            play.Rules.Use(CellarUse.Squeeze, 1);
        }
        if (stop > 3)
        {
            play.Walk(1, CellarMap.Lever);
            play.Rules.Use(CellarUse.Lever, 1);
        }
        play.Computer = 1 - stays;
        play.Wait(0.1f);
        string when = $"{(stays == 0 ? "nerd" : "big one")} leaves at {stop}: ";
        PushAll(play, stays);
        if (stays == 1 && !play.Now.HasTongs) TakeTongs(play);
        Is(play.Until(() => play.Now.HasTongs, 20f), when + "tongs");
        play.Rules.Use(CellarUse.Squeeze, stays);
        Is(play.Until(() => play.Now.Step >= CellarStep.Loose, 3f), when + "chain");
        Finish(play, stays, when);
    }

    static void Refuses()
    {
        var play = new Play();
        play.Wait(0.1f);
        play.Rules.Use(CellarUse.Crate, 1);
        Is(play.Now.Crate == 0f, "the nerd does not move the crate");
        play.At[1] = new Vector3(-6.3f, 0f, -6f);
        play.Wait(0.1f);
        play.Rules.Use(CellarUse.Crate, 0);
        Is(play.Now.Crate == 0f, "not against somebody's shins");
        play.At[1] = new Vector3(-6.6f, 0f, -4.6f);
        play.Wait(0.1f);
        PushAll(play, 0);
        play.Rules.Use(CellarUse.Tongs, 1);
        Is(!play.Now.HasTongs, "not from the floor");
        play.Rules.Use(CellarUse.Case, 0);
        play.Rules.Use(CellarUse.Lever, 0);
        play.Rules.Use(CellarUse.Lamp, 0);
        Is(!play.Now.IsLockCut && !play.Now.IsLeverPulled && play.Now.LampBy < 0, "nothing of later before the chain is cut");
        play.Wait(200f);
        Is(play.Now.Hints >= 3 && CellarRules.HintOf(play.Now, 1) == "Climb the crate", "the hints come by themselves");
    }

    static void Book()
    {
        var play = new Play(CellarStep.Book);
        play.At[0] = CellarMap.Places[CellarMap.Lamp];
        play.At[1] = CellarMap.Places[CellarMap.Reader];
        play.Rules.Use(CellarUse.Book, 1);
        play.Wait(5f);
        Is(play.Now.IsBookShut, "shut as long as somebody looks");
        play.World.IsUnseen = true;
        play.Wait(0.2f);
        Is(!play.Now.IsBookShut, "open again when nobody looks");
        play.World.IsUnseen = false;
        play.Rules.Use(CellarUse.Book, 1);
        Is(play.Until(() => !play.Now.IsBookShut, 10f), "whoever keeps looking sees it open");
        play.Rules.Use(CellarUse.Pen, 1);
        play.Wait(30f);
        Is(play.Now.Written == 1, "the wrong name stays while somebody looks");
        play.World.IsUnseen = true;
        play.Wait(1f);
        Is(play.Now.Written == 2, "then it is the right one");
        play.Wait(25f);
        Is(play.Now.Written == 3, "and the other one as well");
    }

    static void Tunnels()
    {
        var play = new Play(CellarStep.First);
        for (int i = 0; i < 2; i++) play.Own(i, 0, 3.9f, 0.2f);
        for (int i = 0; i < 5; i++)
        {
            play.Rules.Use(CellarUse.Left, i % 2);
            play.Wait(5f);
        }
        Is(play.World.Said.SequenceEqual(new[] { "early", "warm", "tried" }), "three times left, three lines");
        Is(play.Now.Gerald == GeraldDoes.Away, "nobody flies at the first junction");

        play.Own(0, 1, 3.9f, -4.8f);
        Is(play.Until(() => play.Now.Gerald == GeraldDoes.Bars, 10f), "he lands at the second");
        play.Own(1, 1, 1.4f, 0.2f);
        Is(play.Now.Gerald == GeraldDoes.Sighs, "he sighs when somebody goes left");
        play.Own(1, 1, -6f, 0.2f);
        Is(play.Until(() => play.Now.Gerald == GeraldDoes.Bars, 5f), "and does it again");
        play.Own(0, 2, 3.9f, -4.8f);
        Is(play.Now.Gerald == GeraldDoes.Leaves && play.Now.GeraldAt == 1, "he goes when somebody is past him");
        Is(play.Until(() => play.Now.Gerald == GeraldDoes.Bars && play.Now.GeraldAt == 2, 15f), "and is at the third");
        Is(play.Until(() => play.Now.Gerald == GeraldDoes.Listens, 12f), "somebody calls him");
        Is(play.Until(() => play.Now.Gerald == GeraldDoes.Away, 20f), "he flies back");
        Is(play.World.Said.Skip(3).SequenceEqual(new[] { "fun", "fun", "nearly", "never" }), "in this order: " + string.Join(" ", play.World.Said.Skip(3)));
        play.Wait(30f);
        Is(play.Now.Gerald == GeraldDoes.Away, "and stays away");
        play.Own(0, 2, 8.5f, 4.9f);
        play.Wait(5f);
        Is(play.Now.Step == CellarStep.Third, "nobody leaves alone");
        play.Own(1, 2, 8.5f, 0.2f);
        Is(play.Now.Tugged == 1, "one of them feels the tug");
        play.Own(1, 2, 8.5f, 4.9f);
        Is(play.Now.Step == CellarStep.Gone, "together they do");

        var fast = new Play(CellarStep.First);
        for (int tunnel = 0; tunnel < 3; tunnel++) for (int i = 0; i < 2; i++) fast.Own(i, tunnel, 8.5f, 4.9f);
        Is(fast.Now.Step == CellarStep.Gone, "running straight through works");
    }

    static void Map()
    {
        for (int tunnel = 0; tunnel < 3; tunnel++)
        {
            var own = new Vector3(8.5f, 0f, 4.9f);
            Vector3 place = CellarMap.World(tunnel, own);
            Is(CellarMap.TunnelOf(place) == tunnel && Vector3.Distance(CellarMap.Own(tunnel, place), own) < 0.001f, "there and back in tunnel " + tunnel);
        }
        Is(Vector3.Distance(CellarMap.World(0, new Vector3(3.9f, 0f, -6f)), new Vector3(-10f, 0f, 0.65f)) < 0.001f, "the first tunnel begins at the cellar");
        for (int i = 0; i < 2; i++) Is(Vector3.Distance(CellarMap.World(i, new Vector3(8.5f, 0f, 6f)), CellarMap.World(i + 1, new Vector3(3.9f, 0f, -6f))) < 0.001f, "one tunnel begins where the other ends");
        Is(Mathf.Abs(CellarMap.Back % 2.5f) < 0.001f, "put back a whole number of pieces");
        var way = new List<Vector3>();
        Is(!CellarMap.Find(CellarMap.Places[CellarMap.Bed], CellarMap.Lamp, CellarMap.Big, false, way), "the big one does not get out by himself");
        Is(!CellarMap.Find(CellarMap.Places[CellarMap.Bed], CellarMap.Reader, CellarMap.Big, true, way), "and never to the book");
        Is(CellarMap.Closest(CellarMap.Places[CellarMap.Reader], CellarMap.Places[CellarMap.Bed], CellarMap.Big, true) == CellarMap.SecondOut, "but as close as he can");
    }
}
