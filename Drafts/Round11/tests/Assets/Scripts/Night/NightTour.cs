#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only in the test build of AgentScripts/TourBuild.cs: a host and a guest on one computer play two nights together. AgentScripts/night-exe.sh starts both and reads what they say.
// Both do the same steps. Where they compare, each writes down what it sees and reads what the other one wrote.
public static class NightTour
{
    const float Longest = 540f, Patience = 100f, Answers = 150f;

    static string role, folder;
    static NightHands hands;
    static int swaps;

    static bool IsHost => role == "host";
    static string OtherRole => IsHost ? "guest" : "host";
    static int Other => Crew.Now.Playing.First(b => b != NightHands.Me);
    static int Guest => IsHost ? Other : NightHands.Me;
    static int Host => IsHost ? NightHands.Me : Other;

    // -night host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void Begin()
    {
        string[] words = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(words, "-night");
        if (at < 0) return;
        (role, folder) = (words[at + 1], words[at + 2]);
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Settings.Volume.Value = 0;
        hands = new NightHands(Path.Combine(folder, $"nightexe_{role}_"), Longest, Say);
        bool isDone = false;
        try
        {
            await Play();
            isDone = true;
        }
        catch (TimeoutException) { Say("STOPPED out of time"); }
        catch (Exception e) { Say($"STOPPED {e.GetType().Name} {e.Message}"); }
        hands.LetGo();
        bool isRight = isDone && hands.Wrongs == 0;
        if (isRight) Say("EXE OK");
        Application.Quit(isRight ? 0 : 1);
    }

    static void Say(string words) => Debug.Log("NIGHT " + words);

    // Both do their part, and only go on when the other one is done too, also when it went wrong.
    static async Task Both(string name, Func<Task<string>> what)
    {
        await hands.Step(name, what);
        await Meet();
    }

    // Without this one the rest says nothing.
    static async Task Need(string name, Func<Task<string>> what)
    {
        if (!await hands.Step(name, what)) throw new Exception($"cannot go on after \"{name}\"");
        await Meet();
    }

    static async Task Play()
    {
        await Need("on the network", Connect);
        await Need("in the bedroom", Arrive);
        await Same("at the start");
        await Need("the guest finds the key", FindKey);
        await Need("the host opens the door, both see the stare", Stare);
        await Same("after the stare");
        await Both("the guest goes to another room", GoApart);
        await Both("in two rooms", AreApart);
        await Same("from two rooms");
        await Both("the guest takes loot", TakeLoot);
        await Same("with loot in the hands of the guest");
        await Need("both home", ComeHome);
        await Need("the guest shuts the door", ShutDoor);
        await Same("at home");
        await Both("the guest sells", Sell);
        await Same("after selling");
        await Need("the host opens the door for the next night", NextNight);
        await Same("in the next night");
        await Free("the host frees the guest", true);
        await Free("the guest frees the host", false);
        await Need("both home again", ComeHome);
        await Need("the guest shuts the door again", ShutDoor);
        await Same("at the end");
        await hands.Step("goodbye", async () =>
        {
            // The guest goes first, otherwise it is sent back to the menu.
            if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 30f);
            return "";
        });
    }

    // ---- To the night, the way of the lobby without its buttons, as ExeTour does it

    static async Task<string> Connect()
    {
        await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu, Patience);
        await hands.Wait(1f);
        var menu = UnityEngine.Object.FindAnyObjectByType<Menu>();
        MethodInfo use = typeof(Menu).GetMethod("Use", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("Menu has no Use any more: change NightTour.");
        use.Invoke(menu, new object[] { menu.Planks.First(p => p.What == Choice.Friend) });
        if (IsHost) Session.Open().Host(false);
        else Session.Open().Join("127.0.0.1");
        await hands.Until("the network", () => Session.Now.IsOn && NetPlayer.Mine != null && NetWorld.Now != null, Patience);
        // night-exe.sh starts the guest when it reads this.
        Say("on the network");
        await hands.Until("the other one", () => NetPlayer.Everybody.Count == 2, Patience);
        // The lobby has to hear of the network first.
        await hands.Wait(1f);
        if (!IsHost) NetPlayer.Mine.IsReady = true;
        else
        {
            await hands.Until("the guest to be ready", () => NetPlayer.Everybody.TrueForAll(p => p == NetPlayer.Mine || p.IsReady), Patience);
            NightSave.Choose(false);
            NetWorld.Now.StartRpc();
        }
        return $"{NetPlayer.Mine.Who}";
    }

    static async Task<string> Arrive()
    {
        await hands.Until("both to be in", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, Patience);
        await hands.Wait(1.5f);
        // The hunter is for TryNightLoop.Hunted: here he stays Away.
        Hunter.Now.enabled = false;
        await hands.Until("the other body", () => Crew.Now.Bodies[Other].gameObject.activeInHierarchy, 10f);
        hands.Must(NightHands.Me != Other && NightHands.Here == NightHands.Home, $"{(Speaker)NightHands.Me} in {NightHands.Name(NightHands.Here)}");
        hands.Shoot("begin");
        return $"{(Speaker)NightHands.Me}, sees {(Speaker)Other}";
    }

    // ---- Two nights

    static async Task<string> FindKey()
    {
        if (IsHost)
        {
            await hands.Until("the guest to find the key", () => NightHands.State.HasKey, Patience);
            return "heard of it";
        }
        var key = UnityEngine.Object.FindAnyObjectByType<NightKey>();
        KeySpot spot = key.Spots[NightHands.State.KeyPlace];
        await hands.Click(spot);
        await hands.Until("the key to be seen", () => key.Model.activeSelf, 3f);
        await hands.Wait(0.6f);
        await hands.Click(key);
        await hands.Until("the key", () => NightHands.State.HasKey, 3f);
        return $"in place {spot.Number}";
    }

    static async Task<string> Stare()
    {
        if (IsHost) await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the stare", () => NightHands.State.Phase == NightPhase.Stare, Patience);
        await hands.Wait(1.5f);
        hands.Shoot("stare");
        hands.Must(NightHands.Here == NightRing.Hall && House.Now.Him.gameObject.activeInHierarchy, $"in {NightHands.Name(NightHands.Here)}, the demon is {(House.Now.Him.gameObject.activeInHierarchy ? "" : "not ")}there");
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 10f);
        await hands.Wait(0.5f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the stare");
        return $"now in {NightHands.Name(NightHands.Here)}";
    }

    static async Task<string> GoApart()
    {
        if (IsHost) return "the host waits in the hall";
        BagThing loot = NightHands.Nearest(_ => true) ?? throw new NightHands.Trouble("no loot in any open room");
        await hands.Go(loot.At.Room);
        return NightHands.Name(NightHands.Here);
    }

    static async Task<string> AreApart()
    {
        await hands.Wait(0.5f);
        hands.Must(Crew.Now.At(Guest).Room != NightRing.Hall && Crew.Now.At(Host).Room == NightRing.Hall, "they are not in two rooms");
        return $"guest in {NightHands.Name(Crew.Now.At(Guest).Room)}, host in {NightHands.Name(Crew.Now.At(Host).Room)}";
    }

    static async Task<string> TakeLoot()
    {
        if (!IsHost) return await hands.Take((NightHands.Nearest(t => Goods.Of(t.What).Size != Size.Large) ?? throw new NightHands.Trouble("no small loot in any open room")).Id);
        await hands.Until("the guest to have something", () => Bags.Now.State.Things.Exists(t => t.Body == Guest), Patience);
        return $"sees {Bags.Now.Held(Guest)} in the hand of the guest";
    }

    static async Task<string> ComeHome()
    {
        await hands.Go(NightHands.Home);
        // Out of the way of the door.
        await hands.WalkTo(new RoomSpot(NightHands.Home, NightHands.Inside(NightHands.Home).At + Vector3.right * (IsHost ? 0.7f : -0.7f)), 0.3f);
        return $"with {NightHands.Mines.Count} things";
    }

    static async Task<string> ShutDoor()
    {
        await hands.Wait(0.5f);
        hands.Must(NightHands.State.Phase == NightPhase.Out, $"{NightHands.State.Phase} before the door was shut");
        if (!IsHost) await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 20f);
        return $"night {NightHands.State.Number} over";
    }

    static async Task<string> Sell()
    {
        string sold = "";
        if (!IsHost) foreach (int id in NightHands.Mines.Select(t => t.Id).ToArray()) sold += await hands.Sell(id) + ", ";
        await hands.Until("coins", () => NightHands.State.Money > 0, IsHost ? Patience : 3f);
        return $"{sold}{NightHands.State.Money} coins";
    }

    static async Task<string> NextNight()
    {
        int number = NightHands.State.Number;
        if (IsHost) await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 20f);
        hands.Must(NightHands.State.Number == number + 1, $"night {NightHands.State.Number} after night {number}");
        await hands.Go(NightRing.Hall);
        return $"night {NightHands.State.Number}";
    }

    // Night.Tie is what the hunter calls when nobody came to help; only the host may.
    static async Task Free(string name, bool isGuestTied)
    {
        int tied = isGuestTied ? Guest : Host;
        bool isMe = tied == NightHands.Me;
        await Both(name + ": tied", async () =>
        {
            if (IsHost) Night.Now.Tie(tied);
            await hands.Until("the ropes", () => Night.Now.IsTied(tied), 15f);
            await hands.Wait(1.5f);
            if (isMe)
            {
                hands.Shoot("tied");
                hands.Must(NightHands.Here == NightHands.Home && NightHands.Mine.IsTied && NightHands.Mine.Seated > 0f, $"tied, but in {NightHands.Name(NightHands.Here)}");
            }
            hands.Must(NightHands.State.Phase == NightPhase.Out, $"{NightHands.State.Phase} while somebody is still loose");
            hands.Must(Crew.Now.At(tied).Room == NightHands.Home, $"seen in {NightHands.Name(Crew.Now.At(tied).Room)}");
            return $"{(Speaker)tied} lies in {NightHands.Name(Crew.Now.At(tied).Room)}";
        });
        await Same(name + ", tied");
        await Both(name, async () =>
        {
            if (!isMe)
            {
                await hands.Go(NightHands.Home);
                hands.Shoot("sees him tied");
                await hands.Untie(tied);
            }
            await hands.Until("the ropes to come off", () => !Night.Now.IsTied(tied), Patience);
            await hands.Wait(1f);
            if (isMe)
            {
                hands.Must(NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f, "he is free and cannot get up");
                await hands.WalkTo(NightHands.Inside(NightHands.Home), 0.3f);
            }
            return $"{(Speaker)tied} is free";
        });
        await Same(name + ", free");
    }

    // ---- The two exes to each other, in files next to the pictures

    static string FileOf(string whose) => Path.Combine(folder, $"nightexe_{whose}_{swaps:00}.txt");

    static async Task<string> Swap(string mine)
    {
        string own = FileOf(role), other = FileOf(OtherRole);
        swaps++;
        // Whole at once, never half written.
        File.WriteAllText(own + ".part", mine);
        File.Move(own + ".part", own);
        for (float t = Time.realtimeSinceStartup + Answers; !File.Exists(other); await hands.Frame())
            if (Time.realtimeSinceStartup > t) throw new TimeoutException($"the {OtherRole} does not answer any more");
        return File.ReadAllText(other);
    }

    // Goes on when both are here.
    static Task Meet() => Swap("");

    static Task<bool> Same(string when) => hands.Step($"the same {when}", async () =>
    {
        await Meet();
        await hands.Wait(1.5f);
        List<string> different = Differences(await Swap(Seen()));
        if (different.Count > 0)
        {
            // Something can just have been on its way.
            await hands.Wait(2f);
            different = Differences(await Swap(Seen()));
        }
        foreach (string one in different) hands.Must(false, one);
        return $"{NightHands.State.Phase}, night {NightHands.State.Number}, {NightHands.State.Money} coins, {Bags.Now.State.Things.Count} things, doors {House.Now.Line.State.Open:x}";
    });

    static string last;

    // A line for every subject, words with a space between.
    static string Seen()
    {
        NightState now = NightHands.State;
        string Place(RoomSpot at) => FormattableString.Invariant($"{at.Room} {at.At.x:0.00} {at.At.y:0.00} {at.At.z:0.00}");
        var lines = new List<string>
        {
            $"phase {now.Phase} night {now.Number} key {now.HasKey}",
            $"money {now.Money}",
            FormattableString.Invariant($"clock {now.Left:0.0}"),
            $"rooms {string.Join(" ", now.Order)} opened {now.Opened}",
            $"tied {now.Tied}",
            // A letter in front: this is no number to be nearly the same.
            $"doors x{House.Now.Line.State.Open:x}",
            $"places x{string.Join("x", Bags.Now.State.Open.OrderBy(k => k))}",
        };
        lines.AddRange(Crew.Now.Playing.Select(b => $"{(Speaker)b} at {Place(Crew.Now.At(b))}"));
        lines.AddRange(Bags.Now.State.Things.OrderBy(t => t.Id).Select(t => $"thing {t.Id} {t.What} of {t.Body} slot {t.Slot} " + (t.IsCarried ? "" : Place(t.At))));
        return last = string.Join("\n", lines);
    }

    static List<string> Differences(string theirs)
    {
        string[] mine = last.Split('\n'), other = theirs.Split('\n');
        var found = new List<string>();
        if (mine.Length != other.Length) found.Add($"{mine.Length} lines here, {other.Length} at the {OtherRole}");
        for (int i = 0; i < Math.Min(mine.Length, other.Length) && found.Count < 5; i++)
            if (!IsNearly(mine[i], other[i])) found.Add($"\"{mine[i]}\" here, \"{other[i]}\" at the {OtherRole}");
        return found;
    }

    // The clock runs on while they look, and a body arrives a moment later. Everything that is counted has steps of 1.
    static bool IsNearly(string a, string b)
    {
        string[] mine = a.Split(' '), other = b.Split(' ');
        float loose = mine[0] == "clock" ? 1.5f : 0.3f;
        return mine.Length == other.Length && mine.Zip(other, (x, y) => x == y || Number(x, out float m) && Number(y, out float n) && Mathf.Abs(m - n) < loose).All(same => same);
    }

    static bool Number(string word, out float value) => float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
#endif
