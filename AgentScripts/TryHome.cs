using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Rides the whole way home in the van, through the question and the names, back to the menu. Nothing is skipped.
// bash AgentScripts/trial.sh Home TryHome TryHome.Run "" 240
public static class TryHome
{
    const float Longest = 225f;

    static readonly StringBuilder log = new StringBuilder();
    static readonly Dictionary<string, int> errors = new Dictionary<string, int>();
    static readonly HashSet<string> spoken = new HashSet<string>();
    static HomeGame game;
    static Home story;
    static HomeShow show;
    static HomeScreen screen;
    static int mine, shots, said;
    static float begun;
    static Transform look;

    static float Clock => Time.realtimeSinceStartup - begun;

    static void Tell(string words) => log.AppendLine($"{Clock,6:0.0} s  {words}");

    static void Hear(string words, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        string from = stack.Split('\n').FirstOrDefault(l => l.Contains("Assets/")) ?? "";
        string key = words.Split('\n')[0] + "  " + from.Trim();
        errors.TryGetValue(key, out int count);
        errors[key] = count + 1;
        if (count == 0) Tell("ERROR " + key);
    }

    // One frame, with the head turned to what matters. The seat decides how far a head can go.
    static async Task Step()
    {
        await Task.Yield();
        if (game == null || Passage.IsShut) return;
        if (story.State.Spoken != said)
        {
            said = story.State.Spoken;
            Lines.Entry line = Lines.All[story.State.Line];
            spoken.Add(line.id);
            Tell($"at {game.Distance:0} m \"{line.Say(story.State.Variant).Text}\" ({line.Who})");
        }
        if (look == null) return;
        Player me = NetStage.Now.Me;
        Vector3 way = look.position - me.Eye.position;
        float up = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        // Both seen from the seat, so that the head never goes round behind the neck.
        float ahead = game.Seats[mine].Eye.eulerAngles.y, wanted = Mathf.DeltaAngle(ahead, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), now = Mathf.DeltaAngle(ahead, me.transform.eulerAngles.y);
        game.Seats[mine].Look(new Vector2(wanted - now, up - me.State.Up) * (1f - Mathf.Exp(-6f * Time.deltaTime)));
    }

    static async Task Wait(float seconds)
    {
        for (float t = Clock + seconds; Clock < t && Clock < Longest;) await Step();
    }

    static async Task<bool> Until(string what, Func<bool> isSo, float most)
    {
        float from = Clock;
        while (!isSo())
        {
            if (Clock - from > most || Clock > Longest)
            {
                Tell($"HUNG on: {what}. After {Clock - from:0.0} s{(Clock > Longest ? ", no time left" : "")}.\n{State()}");
                return false;
            }
            await Step();
        }
        Tell($"{what} (after {Clock - from:0.0} s)");
        return true;
    }

    static string State()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (game == null) return $"          scene {scene}, dark {Passage.IsShut}";
        return $"          scene {scene}, dark {Passage.IsShut}, {game.Distance:0.0} m, driving {game.State.IsDriving}, {HomeGame.SpotAt(game.Distance)}, time scale {Time.timeScale}\n"
            + $"          host here {story.State.IsHostHere} at {story.State.HostAt.ToString("0.0")}, spoken {story.State.Spoken} ({string.Join(", ", spoken)}), quiet {story.IsQuiet}\n"
            + $"          black {screen.Black.enabled} {screen.Black.color.a:0.00}, names {screen.Credits.enabled} at {screen.Credits.rectTransform.anchoredPosition.y:0}, sound {AudioListener.volume:0.00}";
    }

    static async Task Shot(string what)
    {
        ScreenCapture.CaptureScreenshot($"Temp/Shots/home_{shots:00}.png");
        Tell($"picture home_{shots++:00}: {what}");
        await Step();
        await Step();
    }

    public static async Task<string> Run()
    {
        log.Clear();
        errors.Clear();
        spoken.Clear();
        (game, look, shots, said, begun) = (null, null, 0, 0, Time.realtimeSinceStartup);
        System.IO.Directory.CreateDirectory("Temp/Shots");
        Ending before = Endings.Last;
        Application.logMessageReceived += Hear;
        try
        {
            await Play();
        }
        catch (Exception problem)
        {
            Tell($"THE SCRIPT BROKE: {problem}");
        }
        finally
        {
            Application.logMessageReceived -= Hear;
            // The menu remembers again what it did before.
            Endings.Reach(before);
        }
        foreach (KeyValuePair<string, int> error in errors) log.AppendLine($"{error.Value} x {error.Key}");
        log.AppendLine($"{errors.Count} kinds of errors, {Clock:0} s, in {SceneManager.GetActiveScene().name}");
        return log.ToString();
    }

    static async Task Play()
    {
        if (!await Until("the scene is there", () => Object.FindAnyObjectByType<HomeGame>() != null && NetStage.Now != null, 15f)) return;
        (game, story, show, screen) = (Object.FindAnyObjectByType<HomeGame>(), Object.FindAnyObjectByType<Home>(), Object.FindAnyObjectByType<HomeShow>(), Object.FindAnyObjectByType<HomeScreen>());
        mine = Array.IndexOf(NetStage.Now.Bodies, NetStage.Now.Me);
        Tell($"plays {NetStage.Now.Me.Who}, the other is played by the computer: {ComputerBody.IsHere}");
        Endings.Reach(Ending.None);
        look = show.Mirror.transform;
        if (!await Until("the van drives", () => game.State.IsDriving, 20f)) return;
        if (!game.Seats[0].IsOn || !game.Seats[1].IsOn) Tell($"NOT EVERYBODY SITS: {game.Seats[0].IsOn} {game.Seats[1].IsOn}");
        await Until("it is light", () => !screen.Black.enabled, 8f);
        if (await Ride()) await Names();
    }

    static async Task<bool> Ride()
    {
        foreach ((HomeSpot spot, string what) in new[] { (HomeSpot.Stairs, "he waves on the stairs"), (HomeSpot.Gate, "he waves at the gate"), (HomeSpot.Road, "he waves beside the road"), (HomeSpot.Gone, "nobody is there"), (HomeSpot.BackSeat, "something on the back seat") })
        {
            HomeSpot wanted = spot;
            if (!await Until($"in the mirror: {what}", () => HomeGame.SpotAt(game.Distance) >= wanted, 45f)) return false;
            // The mirror looks for him for a moment.
            await Wait(spot == HomeSpot.Stairs ? 0.5f : 3f);
            if (show.Hands.IsUnseen != (spot == HomeSpot.Gone)) Tell($"WRONG: at {spot} the host is {(show.Hands.IsUnseen ? "not " : "")}drawn");
            await Shot(what);
        }
        // As far back as a head goes.
        look = show.BackSeat;
        await Wait(1.5f);
        await Shot("towards the back seat");
        look = show.Mirror.transform;
        await Until("the last question", () => spoken.Contains("home.there.1"), 25f);
        await Shot("the last question");
        string answer = NetStage.Now.Other.Who == Speaker.Nerd ? "home.eating.1" : "home.no.1";
        if (ComputerBody.IsHere && !spoken.Contains(answer)) Tell("NOT SAID: " + answer);
        return await Until("black in the middle of it", () => screen.Black.enabled && screen.Black.color.a >= 1f, 10f);
    }

    static async Task Names()
    {
        if (!await Until("the names begin", () => screen.Credits.enabled, 8f)) return;
        if (Endings.Last != Ending.Home) Tell($"THE ENDING IS NOT KEPT: {Endings.Last}");
        // As in HomeScreen.Roll.
        float high = 720f + screen.Credits.preferredHeight, takes = high / 46f;
        Tell($"the names are {screen.Credits.preferredHeight:0} high and take about {takes:0} s");
        for (int i = 1; i <= 3; i++)
        {
            float to = high * (i * 0.25f - 0.5f);
            if (!await Until($"the names are at {i} of 4", () => screen == null || !screen.Credits.enabled || screen.Credits.rectTransform.anchoredPosition.y >= to, takes / 2f + 4f)) return;
            if (screen == null || !screen.Credits.enabled)
            {
                Tell("THE NAMES STOPPED before the end, or somebody pressed space");
                break;
            }
            await Shot($"the names, {i} of 4");
        }
        if (!await Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu, takes / 2f + 15f)) return;
        await Until("the eyes open in the menu", () => !Passage.IsShut, 15f);
        await Wait(3f);
        await Shot("the menu");
        var advert = Object.FindAnyObjectByType<MenuAdvert>();
        Tell(advert == null ? "NO ADVERT in the menu" : $"advert of who went home {advert.Home.activeInHierarchy}, of breakfast {advert.Breakfast.activeInHierarchy}");
        Tell($"sound {AudioListener.volume:0.00} (settings {Settings.Loudness:0.00}), mouse {Cursor.lockState}, visible {Cursor.visible}, the night goes on with part {Chapters.Now}");
    }
}
