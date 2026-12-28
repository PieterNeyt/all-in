using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Eats in the scene Night, alone, and sees the whole finale in the room with this number.
// Needs a person who has not seen it: Tune, Night/Trip/Everybody gets the finale again.
public static class TryGiant
{
    const string Log = "Temp/Shots/game_giant.txt", SaveKey = "Night kept", Backup = "Night kept before the shroom";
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
        var hands = new NightHands($"Temp/Shots/game_giant_{what}_", seconds, Tell);
        try
        {
            await Begin(hands);
            await Eat(hands);
            await Film(hands, int.Parse(what));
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
        // He would come and end it.
        Hunter.Now.enabled = false;
        State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 14f);
        hands.Must(Night.Now.State.Order.Length == 9 && Array.Exists(State.Order, j => j >> 10 == NightRing.Drug), "the drug room is not in the order");
        House.Now.Bring(NightHands.Inside(NightRing.Drug));
        await hands.Wait(0.5f);
        return $"order {string.Join(" ", State.Order)}, {Bags.Now.State.Things.Count(t => t.At.Room == NightRing.Drug)} things lie in the drug room";
    });

    static Task Eat(NightHands hands) => hands.Step("eat one", async () =>
    {
        Shroom shroom = Trips.Shrooms[0];
        hands.Must(shroom.Prompt == "Eat the green one", $"it says {shroom.Prompt}");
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

    static Task Film(NightHands hands, int room) => hands.Step($"the finale in room {room}", async () =>
    {
        House.Now.Bring(NightHands.Inside(room));
        await hands.Wait(0.5f);
        float finale = Trip.Ending, wakes = TripRules.WakesAt(Trips.State.Acts[Me]);
        string[] shown = Shown();
        Trips.GoTo(finale - 1f);
        foreach (float t in new[] { 0.2f, 3.2f, 5f, 6.6f, 8f, 9.6f, 12f, 15f, 18.4f, 26.4f, 29.4f, 30.6f, 31.3f })
        {
            await hands.Until("the next moment", () => Trips.SecondsOf(Me) > finale + t, 14f);
            hands.Shoot($"{t:00.0}");
            await hands.Frame();
        }
        Vector3 seen = Trip.View.transform.position; Quaternion saw = Trip.View.transform.rotation;
        string last = "";
        while (Trip.IsOn) { last = $" (last at {Trips.SecondsOf(Me) - finale:0.00}, moved {(Trip.View.transform.position - seen).magnitude:0.00}, frame {Time.unscaledDeltaTime * 1000f:0} ms)"; (seen, saw) = (Trip.View.transform.position, Trip.View.transform.rotation); await hands.Frame(); }
        last += $" next frame {Time.unscaledDeltaTime * 1000f:0} ms";
        await hands.Frame();
        string jump = $"the view jumps {(Trip.View.transform.position - seen).magnitude:0.00} m and {Quaternion.Angle(Trip.View.transform.rotation, saw):0.0} degrees at the end{last}";
        hands.Shoot("awake");
        await hands.Wait(0.5f);
        string[] now = Shown();
        hands.Must(Mine.HasControl, "he is not awake");
        hands.Must(shown.SequenceEqual(now), $"rooms before {string.Join(",", shown)} and after {string.Join(",", now)}");
        return jump;
    });

    static string[] Shown() => House.Now.Rooms.Where(r => r != null && r.IsShown).Select(r => r.Name).ToArray();
}
