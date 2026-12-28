using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Eats in the scene Night, alone. "safe": pressing eats nothing, holding does, and on the trip the demon leaves him alone while his hands take nothing. "whole": to the end of the finale, and a second one is refused. "last": the last day takes it all away. Each about 60 s.
// try-shroom.sh runs them all.
public static class TryShroom
{
    const string Log = "Temp/Shots/game_shroom.txt", SaveKey = "Night kept by name", Backup = "Night kept before the shroom";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static Trips Trips => Trips.Now;
    static Tripping Trip => Trips.Plan.Trip;

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, what + "\n");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        var errors = new List<string>();
        void Hear(string words, string where, LogType kind) { if (kind != LogType.Log && kind != LogType.Warning) errors.Add(words + "  " + where.Split('\n')[0]); }
        Application.logMessageReceived += Hear;
        var hands = new NightHands($"Temp/Shots/game_shroom_{what}_", seconds, Tell);
        try
        {
            await Begin(hands);
            await Eat(hands, Good.GreenShroom);
            if (what == "safe") await Safe(hands);
            else if (what == "whole") await Whole(hands);
            else await Last(hands);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            Application.logMessageReceived -= Hear;
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        foreach (string error in errors.Distinct().Take(6)) Tell("ERROR " + error);
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "SHROOM OK" : $"SHROOM NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static Task Begin(NightHands hands) => hands.Step("out of the bedroom", async () =>
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 14f);
        hands.Must(House.Now.Way(NightRing.Hall, NightRing.Drug).Count > 0, "the drug room is not in the order");
        House.Now.Bring(NightHands.Inside(NightRing.Drug));
        await hands.Wait(0.5f);
        return $"order {string.Join(" ", State.Order)}, {Bags.Now.State.Things.Count(t => t.At.Room == NightRing.Drug)} things lie in the drug room";
    });

    static BagThing Lying(Good what) => Bags.Now.State.Things.Find(t => t.What == what && !t.IsCarried && t.At.Room == NightRing.Drug);

    static Task Eat(NightHands hands, Good what) => hands.Step("eat one", async () =>
    {
        // Far away from here, or it is "Not now."
        Hunter.Now.enabled = false;
        Hunter.Now.State.Mood = HunterMood.Away;
        Maid.Now.enabled = false;
        Maid.Now.State.Mood = MaidMood.Away;
        foreach (TripKind kind in Enum.GetValues(typeof(TripKind))) hands.Must(Bags.Now.State.Things.Count(t => t.What == Goods.ShroomOf(kind) && t.At.Room == NightRing.Drug) == 2, $"not two {kind} ones");
        BagThing thing = Lying(what);
        RoomSpot at = NightHands.FreeAt(NightRing.Drug, thing.At.At);
        Mine.Place(House.Now.World(at), 0f, 0f);
        NightHands.LookAt(House.Now.World(thing.At));
        await hands.Wait(0.3f);
        hands.Shoot("before");
        await hands.Frame();
        await hands.Take(thing.Id);
        hands.Must(Trips.SecondsOf(Me) < 0f, "picking it up is eating it");
        BagThing other = Lying(Good.RedShroom);
        LootThing second = Bags.Now.ThingOf(other.Id);
        hands.Must(second.Prompt.Contains("One is enough"), $"of a second one it says {second.Prompt}");
        second.Use(Mine);
        await hands.Wait(0.3f);
        hands.Must(!NightHands.Thing(other.Id).IsCarried, "he has two of them");
        Bags.Now.State.Chosen[Me] = NightHands.Thing(thing.Id).Slot;
        NightHands.LookAt(Mine.Eye.position + Vector3.up * 2f + Mine.transform.forward);
        await hands.Wait(0.3f);
        hands.Shoot("in the hand");
        Bags.Now.Give(Me, Good.PocketWatch);
        await hands.Down(Do.Tool);
        await hands.Wait(0.3f);
        hands.Must(Mine.Told.Contains("Empty your pockets"), $"with loot in his pocket it says {Mine.Told}");
        hands.Shoot("full pockets");
        await hands.Wait(TripRules.Holds);
        await hands.Up();
        hands.Must(Trips.SecondsOf(Me) < 0f, "he eats with loot in his pocket");
        Bags.Now.State.Things.RemoveAll(t => t.Body == Me && t.What == Good.PocketWatch);
        for (int i = 0; i < 20; i++) await hands.Push(Do.Tool);
        hands.Must(Trips.SecondsOf(Me) < 0f, "pressing twenty times is a trip");
        await hands.Down(Do.Tool);
        await hands.Wait(1f);
        hands.Shoot("ring");
        await hands.Up();
        await hands.Wait(1f);
        hands.Must(Trips.SecondsOf(Me) < 0f, "letting go halfway is a trip");
        await hands.Down(Do.Tool);
        await hands.Until("the trip", () => Trips.SecondsOf(Me) > 0f && Trip.IsOn, TripRules.Holds + 1f);
        await hands.Wait(0.5f);
        hands.Shoot("eats");
        await hands.Up();
        hands.Must(!Bags.Now.Has(Me, what), "it is still in his hand");
        hands.Must(!Bags.Now.HasSpoils(Me), "he trips with loot on him");
        hands.Must(Mine.HasControl, "he cannot walk");
        await hands.Until("the words", () => Trips.SecondsOf(Me) > 4f, 5f);
        hands.Shoot("nothing");
        await hands.Frame();
        Trips.GoTo(10f);
        await hands.Wait(1f);
        hands.Shoot("glow");
        await hands.Frame();
        return $"acts {string.Join(" ", Trip.Parts.Select(p => p.Act.GetType().Name))}";
    });

    static Task Safe(NightHands hands) => hands.Step("he stands before him, and his hands take nothing", async () =>
    {
        BagThing thing = Lying(Good.RedShroom);
        LootThing loot = Bags.Now.ThingOf(thing.Id);
        hands.Must(Trips.Refuses(loot), "his hands listen");
        loot.Use(Mine);
        await hands.Wait(0.4f);
        hands.Must(!NightHands.Thing(thing.Id).IsCarried, "he takes something on a trip");
        hands.Must(!Chores.CanWork(Me), "he can do a task on a trip");
        Hunter.Now.enabled = true;
        object rules = typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
        typeof(HunterRules).GetMethod("Wander", Hidden).Invoke(rules, null);
        RoomSpot me = Crew.Now.At(Me), beside = NightHands.FreeAt(NightRing.Drug, me.At + Vector3.right * 2f);
        Hunter.Now.State.At = new RoomSpot(beside.Room, beside.At, Quaternion.LookRotation(me.At - beside.At).eulerAngles.y);
        Trips.GoTo(12f);
        for (float t = Time.time + 20f; Time.time < t; await hands.Frame())
            if (Hunter.Now.State.Mood is HunterMood.Hunts or HunterMood.Drags) throw new NightHands.Trouble($"he {Hunter.Now.State.Mood} at {Trips.SecondsOf(Me):0} s of the trip");
        hands.Shoot("beside him");
        return "20 s in sight of him";
    });

    static Task Whole(NightHands hands) => hands.Step("the finale", async () =>
    {
        float finale = Trip.Ending, wakes = TripRules.WakesAt(Trips.State.Acts[Me]);
        Trips.GoTo(finale - 1f);
        await hands.Until("the finale", () => Trips.SecondsOf(Me) > finale + 1.5f, 5f);
        hands.Must(!Mine.HasControl, "he still walks in the finale");
        hands.Shoot("finale");
        Trips.GoTo(wakes - 2f);
        await hands.Until("the end of it", () => Trips.SecondsOf(Me) < 0f, 5f);
        hands.Must(Trips.IsSafe(Me), "he is hunted at once");
        await hands.Wait(0.3f);
        hands.Shoot("awake");
        hands.Must(!Trip.IsOn && Mine.HasControl, "he is not awake");
        hands.Must(Trips.State.Had == 1 << Me && Trips.State.Ate == 1 << Me && Trips.State.Sick[Me] == 1, $"had {Trips.State.Had}, ate {Trips.State.Ate}, sick {Trips.State.Sick[Me]}");
        hands.Must(NightSave.Kept.Words.Any(w => w.Contains("\"HasHad\":true")), "it is not kept");
        await hands.Wait(TripRules.After + 0.2f);
        hands.Must(!Trips.IsSafe(Me), "he is left alone for ever");
        Bags.Now.Hand(Me, Good.BlueShroom);
        await hands.Wait(0.3f);
        await hands.Down(Do.Tool);
        await hands.Wait(0.3f);
        hands.Must(Mine.Told.Contains("One a night"), $"it says {Mine.Told}");
        hands.Shoot("one a night");
        await hands.Wait(TripRules.Holds + 0.3f);
        await hands.Up();
        hands.Must(Trips.SecondsOf(Me) < 0f && Bags.Now.Has(Me, Good.BlueShroom), "he eats a second one tonight");
        return "the finale, and no second one";
    });

    static Task Last(NightHands hands) => hands.Step("the last day", async () =>
    {
        Bags.Now.Hand(Me, Good.BlueShroom);
        typeof(LastDay).GetMethod("BeginToTry", Hidden).Invoke(LastDay.Now, null);
        await hands.Until("the end of the trip", () => !Trip.IsOn && Trips.SecondsOf(Me) < 0f, 3f);
        await hands.Until("the shrooms to go", () => !Bags.Now.State.Things.Exists(t => Goods.IsShroom(t.What)), 5f);
        return "no trip and no shrooms";
    });
}
