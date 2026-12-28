using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Listens in the scene Night whether the layers of the music go together: "green", "blue" or "red" a whole trip that is broken off at the end, "last" the stages of the last day one after another.
//   bash AgentScripts/trial.sh Night TryTunes TryTunes.Run "[\"last\",110]" 130
public static class TryTunes
{
    const string Log = "Temp/Shots/tunes.txt", SaveKey = "Night kept by name";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, Hidden).GetValue(from);

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, what + "\n");
        bool hadSave = PlayerPrefs.HasKey(SaveKey);
        string save = PlayerPrefs.GetString(SaveKey, "");
        var hands = new NightHands($"Temp/Shots/tunes_{what}_", seconds, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            if (what == "last") await Last(hands);
            else await Trip(hands, (TripKind)Enum.Parse(typeof(TripKind), what, true));
        }
        catch (TimeoutException) { File.AppendAllText(Log, "STOPPED: not everything was tried\n"); }
        finally
        {
            hands.LetGo();
            if (hadSave) PlayerPrefs.SetString(SaveKey, save); else PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
        File.AppendAllText(Log, hands.Wrongs == 0 ? "TUNES OK\n" : $"TUNES NOT OK: {hands.Wrongs} wrong\n");
        return "\n" + File.ReadAllText(Log);
    }

    // They have to stand at the same sample, and are at least read in the same block of sound.
    static string Together(NightHands hands, AudioSource[] layers)
    {
        int[] at = Array.ConvertAll(layers, l => l.timeSamples);
        int apart = at.Max() - at.Min();
        apart = Math.Min(apart, layers[0].clip.samples - apart);
        hands.Must(layers.All(l => l.isPlaying), "not all of them play");
        hands.Must(apart <= 1024, $"{apart} samples apart");
        return $"{apart} samples apart, loud {string.Join(" ", layers.Select(l => $"{l.volume:0.00}"))}, pitch {layers[0].pitch:0.000}";
    }

    static Task Trip(NightHands hands, TripKind kind) => hands.Step($"the music of {kind}", async () =>
    {
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        Hunter.Now.enabled = false;
        typeof(Trips).GetMethod("Begin", Hidden).Invoke(Trips.Now, new object[] { NightHands.Me, kind });
        await hands.Wait(1f);
        Tripping trip = Trips.Now.Plan.Trip;
        AudioSource[] layers = Of<AudioSource[][]>(trip.GetComponent<TripMusic>(), "pieces")[(int)kind];
        string said = "";
        foreach (float at in trip.Parts.Select(p => p.From).Append(trip.Ending + 7f))
        {
            Trips.Now.GoTo(at - 0.5f);
            await hands.Wait(4.5f);
            said += $"\n  {trip.Seconds:0} s: {Together(hands, layers)}, castle {1f - Mixer.Here.ForTrip:0.00}";
        }
        Trips.Now.Wake();
        Trips.Now.State.Seconds[NightHands.Me] = -1f;
        await hands.Wait(0.7f);
        hands.Must(layers.All(l => l.volume == 0f), "it goes on after the trip broke off");
        return said;
    });

    static Task Last(NightHands hands) => hands.Step("the music of the last day", async () =>
    {
        AudioSource[][] pieces = Of<AudioSource[][]>(LastDayMusic.Now, "pieces");
        var score = Of<LastDayScore>(LastDayMusic.Now, "score");
        FieldInfo stage = typeof(LastDayState).GetField("Stage");
        string said = "";
        foreach (EndStage next in new[] { EndStage.Road, EndStage.Mirror, EndStage.Flight, EndStage.Turning, EndStage.Slaughter, EndStage.Chase })
        {
            typeof(LastDay).GetMethod("Go", Hidden).Invoke(LastDay.Now, new object[] { next });
            await hands.Wait(next == EndStage.Turning ? 11f : 6f);
            hands.Must((EndStage)stage.GetValue(LastDay.Now.State) == next, $"it went on by itself to {LastDay.Now.State.Stage}");
            said += $"\n  {next}: {score.Phase}, {Together(hands, pieces[(int)score.Phase])}, {60f / LastDayMusic.Now.Beat:0} to the minute";
        }
        typeof(LastDay).GetMethod("Go", Hidden).Invoke(LastDay.Now, new object[] { EndStage.Out });
        await hands.Wait(0.3f);
        hands.Must(pieces.SelectMany(p => p).All(l => l.volume == 0f), "it is not silent when the door is open");
        return said;
    });
}
