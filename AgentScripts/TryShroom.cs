using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Eats in the scene Night, alone. "caught": the demon takes him in the middle of the trip. "whole": to the end of the finale, and then a blue one that ends with the landing. "rainbow": the giant one, every act for a moment. Each about 60 s.
// try-shroom.sh runs them all.
public static class TryShroom
{
    const string Log = "Temp/Shots/game_shroom.txt", SaveKey = "Night kept", Backup = "Night kept before the shroom";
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
            await Eat(hands, what == "rainbow" ? TripKind.Rainbow : TripKind.Green);
            if (what == "caught") await Caught(hands);
            else if (what == "whole") await Whole(hands);
            else await Rainbow(hands);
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
        hands.Must(Night.Now.State.Order.Length == 9 && Array.Exists(State.Order, j => j >> 10 == NightRing.Drug), "the drug room is not in the order");
        House.Now.Bring(NightHands.Inside(NightRing.Drug));
        await hands.Wait(0.5f);
        return $"order {string.Join(" ", State.Order)}, {Bags.Now.State.Things.Count(t => t.At.Room == NightRing.Drug)} things lie in the drug room";
    });

    static Task Eat(NightHands hands, TripKind kind) => hands.Step("eat one", async () =>
    {
        Shroom shroom = Array.Find(Trips.Shrooms, s => s.Kind == kind);
        hands.Must(shroom.Prompt == $"Eat the {kind.ToString().ToLowerInvariant()} one", $"it says {shroom.Prompt}");
        Vector3 at = House.Now.Rooms[NightRing.Drug].transform.InverseTransformPoint(shroom.transform.position);
        Mine.Place(House.Now.World(NightHands.FreeAt(NightRing.Drug, at)), 0f, 0f);
        NightHands.LookAt(shroom.transform.position);
        await hands.Wait(0.3f);
        hands.Shoot("before");
        await hands.Frame();
        NightHands.LookAt(House.Now.Rooms[NightRing.Drug].transform.TransformPoint(House.Now.Rooms[NightRing.Drug].Bounds.center.x, 1.2f, 0f));
        shroom.Use(Mine);
        await hands.Wait(0.75f);
        hands.Shoot("eats");
        await hands.Wait(0.4f);
        hands.Must(Trips.SecondsOf(Me) > 0f && Trip.IsOn, "there is no trip");
        hands.Must(!shroom.IsHere && Trips.Shrooms.Count(s => s.IsHere) == Trips.Shrooms.Length - 1, "it still stands there");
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

    static Task Caught(NightHands hands) => hands.Step("he comes in the middle", async () =>
    {
        Trips.GoTo(Trip.Parts[1].From + 3f);
        await hands.Wait(1f);
        object rules = typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
        RoomSpot me = Crew.Now.At(Me);
        RoomSpot beside = NightHands.FreeAt(NightRing.Drug, me.At + Vector3.right);
        // With his face to him: he only knows where somebody is whom he sees.
        Hunter.Now.State.At = new RoomSpot(beside.Room, beside.At, Quaternion.LookRotation(me.At - beside.At).eulerAngles.y);
        // As when he has just seen him.
        var known = (Array)typeof(HunterRules).GetField("known", Hidden).GetValue(rules);
        object memory = known.GetValue(Me);
        memory.GetType().GetField("Last").SetValue(memory, me);
        known.SetValue(memory, Me);
        typeof(HunterRules).GetMethod("Enter", Hidden).Invoke(rules, new object[] { HunterMood.Hunts, Me });
        string seen = "";
        for (float t = Time.time + 12f, next = 0f; !Hunter.Now.HoldsMe; await hands.Frame())
        {
            if (Time.time > next) (seen, next) = ($"{seen}{Hunter.Now.State.Mood} {(Hunter.Now.State.At.At - Crew.Now.At(Me).At).magnitude:0.0} m, ", Time.time + 1f);
            if (Time.time > t) { hands.Shoot("not caught"); throw new NightHands.Trouble($"he did not take me in 12 s: {seen}I stand at {Crew.Now.At(Me).At:0.0}, he at {Hunter.Now.State.At.At:0.0} in room {Hunter.Now.State.At.Room}"); }
        }
        hands.Must(!Trip.IsOn, "the trip goes on in his arms");
        await hands.Wait(0.5f);
        hands.Shoot("scare");
        hands.Must(Trips.SecondsOf(Me) < 0f && Trips.State.Had == 0, $"seconds {Trips.SecondsOf(Me)}, had {Trips.State.Had}");
        await hands.Until("the bed", () => State.Phase == NightPhase.Home, 25f);
        await hands.Until("the control", () => Mine.HasControl, 5f);
        hands.Must(Trips.Keep().Contains("\"HasHad\":false") && Trips.Shrooms.All(s => s.IsHere), "it counts, or one is gone");
        hands.Must(Trips.Shrooms[0].Prompt.Contains("Not now"), $"at home it says {Trips.Shrooms[0].Prompt}");
        return "back in bed, and he may eat again";
    });

    static Task Whole(NightHands hands) => hands.Step("the finale", async () =>
    {
        float finale = Trip.Ending, wakes = TripRules.WakesAt(Trips.State.Acts[Me]);
        Trips.GoTo(finale - 1f);
        await hands.Until("the finale", () => Trips.SecondsOf(Me) > finale + 1.5f, 5f);
        hands.Must(!Mine.HasControl && Trips.IsRapt(Me), "he still walks in the finale");
        hands.Shoot("finale");
        Trips.GoTo(wakes - 2f);
        await hands.Until("the end of it", () => Trips.SecondsOf(Me) < 0f, 5f);
        await hands.Wait(0.3f);
        hands.Shoot("awake");
        hands.Must(!Trip.IsOn && Mine.HasControl, "he is not awake");
        hands.Must(Trips.State.Had == 1 << Me && Trips.State.Sick[Me] == 1, $"had {Trips.State.Had}, sick {Trips.State.Sick[Me]}");
        hands.Must(NightSave.Kept.Words.Any(w => w.Contains("\"HasHad\":true")), "it is not kept");
        hands.Must(Trips.Shrooms.All(s => s.IsHere && s.Prompt.StartsWith("Eat the")), $"it says {Trips.Shrooms[0].Prompt}");
        Shroom blue = Array.Find(Trips.Shrooms, s => s.Kind == TripKind.Blue);
        Mine.Place(House.Now.World(NightHands.FreeAt(NightRing.Drug, House.Now.Rooms[NightRing.Drug].transform.InverseTransformPoint(blue.transform.position))), 0f, 0f);
        blue.Use(Mine);
        await hands.Until("the second trip", () => Trips.SecondsOf(Me) > 0.3f, 2f);
        hands.Must(!Trip.HasFinale, "he gets the finale twice");
        Trips.Shrooms[0].Use(Mine);
        await hands.Wait(0.3f);
        hands.Must(Trips.State.Shroom[Me] == blue.Number && Trips.Shrooms[0].Prompt == "", "he eats while he trips");
        Trips.GoTo(Trip.Ending - 0.5f);
        await hands.Until("the nausea", () => Trips.SecondsOf(Me) > Trip.Ending + TripRules.LandingSick - 0.6f, 5f);
        hands.Must(Mine.HasControl, "he cannot walk in the landing");
        hands.Shoot("landing");
        await hands.Until("the end of the landing", () => Trips.SecondsOf(Me) < 0f, 6f);
        await hands.Frame();
        hands.Must(Trips.State.Sick[Me] == 2 && Quaternion.Angle(Trip.View.transform.localRotation, Quaternion.identity) < 0.01f, $"sick {Trips.State.Sick[Me]}, view {Trip.View.transform.localEulerAngles}");
        hands.Shoot("level");
        return "the finale once, and after that the landing";
    });

    static Task Rainbow(NightHands hands) => hands.Step("all of them", async () =>
    {
        hands.Must(Trip.Parts.Length == 10 && Trip.HasFinale, $"{Trip.Parts.Length} parts");
        float worst = 0f;
        foreach (Tripping.Part part in Trip.Parts)
        {
            Trips.GoTo(part.From - 0.3f);
            for (float t = Time.time + 2.6f; Time.time < t; await hands.Frame()) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            hands.Shoot(part.Act.GetType().Name);
            await hands.Frame();
        }
        return $"worst frame {worst * 1000f:0} ms";
    });
}
