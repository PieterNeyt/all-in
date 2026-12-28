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

// Only in the test build of AgentScripts/TourBuild.cs: a host and a guest on one computer play three nights together. AgentScripts/night-exe.sh starts both and reads what they say.
// Both do the same steps and wait for each other after every one. Where they compare, each writes down what it sees and reads what the other one wrote.
// What fails is told and then put right by the trial, so that one run says as much as possible.
public static partial class NightTour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Longest = 520f, Patience = 100f, Answers = 110f, Late = 4f;

    static string role, folder, told = "";
    static NightHands hands;
    static int swaps, me, other, money;

    static bool IsHost => role == "host";
    static string OtherRole => IsHost ? "guest" : "host";
    static int Guest => IsHost ? other : me;
    static int Host => IsHost ? me : other;
    static NightState Now => NightHands.State;
    static int DoorOut => Night.Now.DoorOut;
    static bool IsRunning => Now.Phase is NightPhase.Out or NightPhase.Demon;
    static bool IsHome => NightHands.Here == NightHands.Home;

    // -night host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin() => Run("-night", Longest, Play);

    static async void Run(string plan, float longest, Func<Task> play)
    {
        string[] words = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(words, plan);
        if (at < 0) return;
        (role, folder) = (words[at + 1], words[at + 2]);
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Settings.Volume.Value = 0;
        Slot.Lighten(IsHost);
        hands = new NightHands(Path.Combine(folder, $"nightexe_{role}_"), longest * Slot.Longer, Say);
        bool isDone = false;
        try
        {
            await play();
            isDone = true;
        }
        catch (Exception e)
        {
            Say($"STOPPED {e.GetType().Name} {e.Message}");
            File.WriteAllText(Stopped(role), e.Message);
            hands.Shoot("stopped");
            // The picture is only made at the end of a frame.
            for (float t = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < t;) await Task.Yield();
        }
        hands.LetGo();
        bool isRight = isDone && hands.Wrongs == 0;
        Say(isRight ? "EXE OK" : $"EXE NOT OK, {hands.Wrongs} wrong");
        Application.Quit(isRight ? 0 : 1);
    }

    // For NightFour, that has its own steps.
    public static void Lend(string who, NightHands his) => (role, hands) = (who, his);
    public static void Grab(int body) => (typeof(HunterRules).GetMethod("Grab", Hidden) ?? throw new Exception("HunterRules has no Grab any more: change NightTour.")).Invoke(Rules, new object[] { body });

    static void Say(string words)
    {
        bool isStep = words.StartsWith("OK ") || words.StartsWith("WRONG");
        if (isStep) told = words;
        Debug.Log("NIGHT " + words + (isStep ? $"  [{Time.realtimeSinceStartup:0} s, {1f / Time.smoothDeltaTime:0} fps]" : ""));
        if (words.StartsWith("WRONG") || words.StartsWith("STOPPED")) Debug.Log("NIGHT STATE " + Where());
    }

    // For whoever only reads the log.
    static string Ropes()
    {
        var knots = UnityEngine.Object.FindAnyObjectByType<Knots>();
        var freer = UnityEngine.Object.FindAnyObjectByType<Freer>();
        return $", helpers {string.Join(" ", knots.State.Helper)}, worn {string.Join(" ", knots.State.Worn)}, freeing {freer.Friend} there {freer.IsThere}, dragged {string.Join(" ", Crew.Now.Playing.Where(Hunter.Now.Drags))}, hooks {string.Join(" ", Crew.Now.Playing.Where(NightTied.IsHung).Select(b => $"{b} at {NightTied.Now.SpotOf(b).Room} {NightTied.Now.SpotOf(b).At:0.0}"))}";
    }

    public static string Where()
    {
        string where = $"scene {SceneManager.GetActiveScene().name}, network {(Session.IsTogether ? "on" : "off")} with {NetPlayer.Everybody.Count}, problem \"{(Session.Now == null ? "" : Session.Now.Problem)}\"{(Passage.IsShut ? ", covered" : "")}{(Passage.IsUnderWay ? ", under way" : "")}";
        if (Crew.Now == null || House.Now == null || Night.Now == null || Bags.Now == null || Hunter.Now == null) return where;
        Player mine = Crew.Now.Mine;
        return where + $", {(Speaker)Crew.Now.Me} {(Crew.Now.IsIn ? "plays" : "waits")} in {NightHands.Name(NightHands.Here)} at {NightHands.At.At:0.0}, control {mine.HasControl}, seated {mine.Seated:0.0}, has {string.Join(" ", NightHands.Mines.Select(t => t.What))}"
            + $"; {Now.Phase} of night {Now.Number} with {Now.Left:0} s left, key {Now.HasKey}, {Now.Money} coins, tied {Now.Tied}, dead {Now.Dead}, lives {string.Join(" ", Now.Lives)}, {Now.Late:0} s to one, playing {string.Join(" ", Crew.Now.Playing)}, doors {House.Now.Line.State.Open:x}, order {string.Join(" ", Now.Order)}, hunter {Hunter.Now.State.Mood} after {Hunter.Now.State.Prey}" + Ropes();
    }

    // Both do their part, and only go on when the other one is done too. IsSo is what the rest needs: did one of them fail, then Mend sees to it, and only without that it stops.
    static async Task Both(string name, Func<Task<string>> what, Func<bool> isSo = null, Action mend = null)
    {
        bool isRight = await hands.Step(name, what);
        if (!isRight) hands.Shoot("wrong " + name.Replace(",", ""));
        bool isAll = await Swap(isRight ? "right" : "wrong") == "right" && isRight;
        if (isAll || isSo == null) return;
        if (!isSo()) mend?.Invoke();
        for (float t = NightHands.Clock + 10f; !isSo() && NightHands.Clock < t;) await hands.Frame();
        bool isMended = isSo();
        Say($"MENDED {name}: {(isMended ? "goes on" : "in vain")}");
        if (await Swap(isMended ? "right" : "wrong") != "right" || !isMended) throw new Exception($"cannot go on after \"{name}\"");
    }

    // For what the other one does: it also ends when he is done and it still is not so.
    static async Task Heard(string what, Func<bool> isSo, float seconds = Patience)
    {
        float end = NightHands.Clock + seconds, look = 0f;
        string done = FileOf(OtherRole);
        bool isDone = false;
        while (!isSo())
        {
            if (NightHands.Clock > end) throw new NightHands.Trouble(isDone ? $"the {OtherRole} is done, and here is nothing of {what}" : $"waited {seconds:0} s for {what}");
            if (!isDone && NightHands.Clock > look)
            {
                look = NightHands.Clock + 0.25f;
                isDone = File.Exists(done);
                if (isDone) end = Mathf.Min(end, NightHands.Clock + Late);
            }
            await hands.Frame();
        }
    }

    static void BringHome()
    {
        if (!IsHome) House.Now.Bring(NightHands.Inside(NightHands.Home));
    }

    static void SetDoor(bool isOpen)
    {
        if (IsHost) House.Now.Open(NightHands.Home, DoorOut, isOpen);
    }

    static async Task Play()
    {
        await Both("on the network", Connect, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        await Same("at the start");

        // The first night: a door, loot and coins that both see.
        await Both("the guest finds the key", FindKey, () => Now.HasKey, GiveKey);
        await Both("the host opens the door, both see the stare", Stare, () => Now.Phase == NightPhase.Out, () => SetDoor(true));
        await Same("after the stare");
        await Both("the guest takes loot", () => Fetch(false));
        await Same("in two rooms, loot in the hands of the guest");
        await Both("the host takes loot", () => Fetch(true));
        await Both("home, first the guest and then the host", ComeHome, () => IsHome, BringHome);
        await Both("they see each other", SeeEachOther);
        await Both("the guest shuts the door", () => Shut(false), IsOver, EndIt);
        await Same("after the first night");
        await Both("the guest sells", () => Sell(false));
        await Both("the host sells, into the same purse", () => Sell(true));
        await Same("after selling");

        // The second night: one is caught and the other plays on. Then one leaves with loot and comes back.
        await NextNight("the host opens the door for the second night");
        await Same("in the second night");
        await Both("the guest takes loot again", () => Fetch(false));
        await Both("the demon takes the guest", Caught, () => Night.Now.IsTied(Guest), CatchGuest);
        await Both("the demon goes away again", CalmDown);
        await Same("with the guest tied");
        await Both("the host plays on and picks up what fell", PlaysOn);
        await Free("the host unties the guest", true);
        await Both("the guest takes loot before he leaves", () => Fetch(false));
        await Both("the guest leaves in the night", Leave, () => IsHost ? Crew.Now.Playing.Count == 1 : !NightHands.IsPlaying);
        await Both("the guest comes back and waits", ComeBack, () => Crew.Now != null && !Passage.IsShut && NetPlayer.Everybody.Count == 2);
        await Same("with the guest waiting");
        await Both("the host ends the night alone, the guest plays along again", EndAlone, () => IsOver() && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, EndIt);
        await Same("after the second night");
        await Both("the host sells what the guest had found", () => Sell(true));

        // The third night: the other way round, and then both caught.
        await NextNight("the host opens the door for the third night");
        await Both("the host is tied", () => Tied(Host), () => Night.Now.IsTied(Host), () => { if (IsHost) Night.Now.Tie(Host); });
        await Free("the guest unties the host", false);
        await Both("time is up, both see him change", Turns);
        await Same("after he changed");
        await Both("both caught, and both get themselves loose", BothCaught, IsOver, EndIt);
        await Same("at the end");
        await hands.Step("goodbye", async () =>
        {
            // The guest goes first, otherwise it is sent back to the menu.
            if (!IsHost) return "";
            await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            await hands.Wait(1f);
            return "the guest is gone";
        });
    }

    // ---- To the night, the way of the lobby without its buttons, as ExeTour does it

    public static async Task Knock()
    {
        await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, Patience);
        await hands.Wait(1f);
        var menu = UnityEngine.Object.FindAnyObjectByType<Menu>();
        MethodInfo use = typeof(Menu).GetMethod("Use", Hidden) ?? throw new Exception("Menu has no Use any more: change NightTour.");
        use.Invoke(menu, new object[] { menu.Planks.First(p => p.What == Choice.Friend) });
        Session session = Session.Open();
        if (IsHost) session.Host(false);
        else session.Join("127.0.0.1");
        await hands.Until("the network", () => session.Problem != "" || session.IsOn && NetPlayer.Mine != null && NetWorld.Now != null, 40f);
        if (session.Problem != "") throw new NightHands.Trouble($"the game says \"{session.Problem}\"");
    }

    static async Task<string> Connect()
    {
        await Knock();
        // night-exe.sh starts the guest when it reads this.
        Say("on the network");
        await hands.Until("the other one", () => NetPlayer.Everybody.Count == 2, Patience);
        // The lobby has to hear of the network first.
        await hands.Wait(1f);
        (me, other) = ((int)NetPlayer.Mine.Who, (int)NetPlayer.Everybody.First(p => p != NetPlayer.Mine).Who);
        hands.Must(me != other, "both have the same body");
        if (IsHost)
        {
            NightSave.Choose(false);
            NetWorld.Now.StartRpc();
        }
        return $"{(Speaker)me}, with {(Speaker)other}";
    }

    static async Task<string> Arrive()
    {
        if (IsHost)
        {
            Intro film = null;
            await hands.Until("the opening film", () => (film = UnityEngine.Object.FindAnyObjectByType<Intro>()) != null && !Passage.IsShut, Patience);
            film.Skip();
        }
        await hands.Until("both to be in", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, Patience);
        await hands.Wait(1.5f);
        // He only comes when he is asked, see Caught.
        Hunter.Now.enabled = false;
        await hands.Until("the other body", () => Crew.Now.Bodies[other].gameObject.activeInHierarchy, 10f);
        hands.Must(NightHands.Me == me, $"has body {NightHands.Me} and not {me}");
        hands.Must(IsHome, $"begins in {NightHands.Name(NightHands.Here)}");
        hands.Must(Now.Phase == NightPhase.Locked && Now.Number == 1 && Now.Money == 0, $"not a new game: {Now.Phase}, night {Now.Number}, {Now.Money} coins");
        hands.Shoot("begin");
        // The network drops a computer that stands still for too long.
        return $"{(Speaker)me} sees {(Speaker)other}, order {string.Join(" ", Now.Order)}, {Bags.Now.State.Things.Count} things, the longest frame of the change took {Passage.Last.longest:0.0} s";
    }

    // ---- The first night

    static async Task<string> FindKey()
    {
        if (IsHost)
        {
            await Heard("the key", () => Now.HasKey);
            return "heard of it";
        }
        var key = UnityEngine.Object.FindAnyObjectByType<NightKey>();
        KeySpot spot = key.Spots[Now.KeyPlace];
        await hands.Click(spot);
        await hands.Until("the key to be seen", () => key.Model.activeSelf, 3f);
        await hands.Wait(0.6f);
        await hands.Click(key);
        await hands.Until("the key", () => Now.HasKey, 3f);
        return $"in place {spot.Number}";
    }

    static void GiveKey()
    {
        if (!IsHost) return;
        Night.Now.Look(Now.KeyPlace);
        Night.Now.TakeKey();
    }

    static async Task<string> Stare()
    {
        if (IsHost) await hands.ClickDoor(NightHands.Home, DoorOut);
        await Heard("the stare", () => Now.Phase == NightPhase.Stare);
        await hands.Wait(1.5f);
        hands.Shoot("stare");
        hands.Must(NightHands.Here == NightRing.Hall, $"stands in {NightHands.Name(NightHands.Here)} during the stare");
        hands.Must(House.Now.Him.gameObject.activeInHierarchy, "the demon is not there");
        await hands.Until("the clock to run", () => Now.Phase == NightPhase.Out, 10f);
        await hands.Wait(0.5f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the stare");
        // Not only on the line: the leaves themselves.
        float swung = House.Now.DoorOf(NightHands.Home, DoorOut).Swung;
        hands.Must(swung > 0.3f, $"the leaves of the bedroom have only turned {swung:0.00}");
        return $"now in {NightHands.Name(NightHands.Here)}, the door has turned {swung:0.0}";
    }

    // One of them goes for loot. The other one stays where he is and hears of it.
    static async Task<string> Fetch(bool isHosts)
    {
        int whom = isHosts ? Host : Guest;
        if (whom != me)
        {
            await Heard($"loot with the {OtherRole}", () => Bags.Now.State.Things.Exists(t => t.Body == whom));
            return $"sees {Bags.Now.Held(whom)} with him in {NightHands.Name(Crew.Now.At(whom).Room)}, is in {NightHands.Name(NightHands.Here)} himself";
        }
        BagThing loot = NightHands.Nearest(t => Goods.Of(t.What).Size != Size.Large) ?? throw new NightHands.Trouble("no loot for one hand in any open room");
        return $"{await hands.Take(loot.Id)} in {NightHands.Name(NightHands.Here)}, {Now.Left:0} s left";
    }

    // Not at the same moment: two at one door shut it for each other.
    static async Task<string> ComeHome()
    {
        if (IsHost) await Heard("the guest at home", () => Crew.Now.At(Guest).Room == NightHands.Home);
        await GoIn();
        return $"with {NightHands.Mines.Count} things, {Now.Left:0} s left";
    }

    // Inside, out of the way of the door and of the other one.
    static async Task GoIn()
    {
        await hands.Go(NightHands.Home);
        RoomSpot inside = NightHands.Inside(NightHands.Home);
        await hands.WalkTo(NightHands.FreeAt(NightHands.Home, inside.At + Quaternion.Euler(0f, inside.Turn, 0f) * new Vector3(IsHost ? 0.7f : -0.7f, 0f, 0.4f)), 0.3f);
    }

    static async Task<string> SeeEachOther()
    {
        await hands.Wait(1f);
        Player him = Crew.Now.Bodies[other];
        hands.Must(him.gameObject.activeInHierarchy, "the body of the other one is not shown");
        float off = (him.transform.position - House.Now.World(Crew.Now.At(other))).magnitude;
        hands.Must(off < 0.4f, $"his body stands {off:0.0} m from where he is");
        Good held = Bags.Now.Held(other);
        hands.Must(held == Good.None || Bags.Now.InHand(other) != null, $"he holds {held}, and here it is not in his hand");
        NightHands.LookAt(him.Eye.position);
        await hands.Wait(0.3f);
        hands.Shoot("the other one");
        await hands.Wait(0.2f);
        return $"{(Speaker)other} with {held}";
    }

    static bool IsOver() => Now.Phase == NightPhase.Home && IsHome;

    static void EndIt()
    {
        if (NightHands.IsPlaying) BringHome();
        SetDoor(false);
    }

    static async Task<string> Shut(bool isHosts)
    {
        hands.Must(IsRunning, $"{Now.Phase} before the door was shut");
        int number = Now.Number;
        if (isHosts == IsHost)
        {
            await hands.ClickDoor(NightHands.Home, DoorOut);
            // It does not shut on whoever stands in it.
            await GoIn();
        }
        await Heard("the end of the night", () => Now.Phase == NightPhase.Home, 25f);
        await hands.Wait(1f);
        hands.Must(Now.Number == number, $"night {Now.Number} after shutting the door of night {number}");
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the night");
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, DoorOut), "the door is open again");
        return $"night {number} over, order {string.Join(" ", Now.Order)}, still has {NightHands.Mines.Count} things";
    }

    static async Task<string> Sell(bool isHosts)
    {
        // Some evenings he is not there, and everybody sees his note.
        if (!Shop.Now.IsHere) return "Gerald is away";
        int before = money;
        string sold = "";
        if (isHosts == IsHost)
        {
            int[] mine = NightHands.Mines.Select(t => t.Id).ToArray();
            if (mine.Length == 0) throw new NightHands.Trouble("he has nothing to sell");
            foreach (int id in mine) sold += await hands.Sell(id) + ", ";
        }
        else
        {
            await Heard("the coins", () => Now.Money > before);
            await hands.Wait(2f);
        }
        money = Now.Money;
        return $"{sold}{before} coins became {money}";
    }

    // ---- The second night

    static Task NextNight(string name)
    {
        int number = Now.Number;
        return Both(name, async () =>
        {
            if (IsHost) await hands.ClickDoor(NightHands.Home, DoorOut);
            await Heard("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
            hands.Must(Now.Number == number + 1, $"night {Now.Number} after night {number}");
            await hands.Go(NightRing.Hall);
            int loot = Bags.Now.State.Things.Count(t => Goods.IsLoot(t.What) && t.At.Room != NightHands.Home);
            hands.Must(loot > 0, "there is no new loot");
            money = Now.Money;
            return $"night {Now.Number}, {Now.Left:0} s left, {loot} pieces of loot, {money} coins";
        }, () => IsRunning && NightHands.Here == NightRing.Hall, () =>
        {
            SetDoor(true);
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
        });
    }

    // Private: the mind of the hunter, only there on the host.
    public static HunterRules Rules => (HunterRules)(typeof(Hunter).GetField("rules", Hidden) ?? throw new Exception("Hunter has no rules any more: change NightTour.")).GetValue(Hunter.Now);

    // He himself, put before the guest. From there on everything is the game: the scare, what he has falls, the ride, the hook.
    static async Task<string> Caught()
    {
        int where = Crew.Now.At(Guest).Room, had = Bags.Now.State.Things.Count(t => t.Body == Guest);
        Hunter.Now.enabled = true;
        if (IsHost)
        {
            await hands.Until("the hunter to begin", () => Hunter.Now.State.Mood != HunterMood.Away, 3f);
            Hunter.Now.State.At = Beside(Crew.Now.At(Guest));
            Grab(Guest);
        }
        await Heard("him with the guest", () => Hunter.Now.State.Mood == HunterMood.Drags && Hunter.Now.State.Prey == Guest, 10f);
        float begun = NightHands.Clock;
        await hands.Wait(1.2f);
        if (!IsHost) hands.Shoot("scare");
        await hands.Wait(1.8f);
        hands.Must(!Bags.Now.State.Things.Exists(t => t.Body == Guest), "what the guest had did not fall");
        await hands.Wait(1f);
        if (!IsHost) hands.Shoot("dragged");
        await hands.Until("the hook", () => Night.Now.IsTied(Guest), 40f);
        float took = NightHands.Clock - begun;
        await hands.Wait(1.5f);
        Hangs(Guest);
        hands.Must(HookRoom(Guest) != where, "he hangs in the room where he was caught");
        return $"in {NightHands.Name(where)} with {had} things, {took:0.0} s until he hangs in {NightHands.Name(HookRoom(Guest))}";
    }

    public static RoomSpot Beside(RoomSpot him)
    {
        for (int i = 0; i < 16; i++)
            if (House.Now.Ground(him.Room).Stands(him.At + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, 0.35f, out Vector3 floor)) return new RoomSpot(him.Room, floor, i * 22.5f + 180f);
        throw new NightHands.Trouble($"no floor for the demon beside {him.At:0.0} in {NightHands.Name(him.Room)}");
    }

    static void CatchGuest()
    {
        if (!IsHost) return;
        Bags.Now.DropAll(Guest);
        Night.Now.Tie(Guest);
    }

    // For the rest of the night, on both.
    static async Task<string> CalmDown()
    {
        if (IsHost) Rules.GoAway();
        await Heard("him going away", () => Hunter.Now.State.Mood == HunterMood.Away, 10f);
        await hands.Wait(0.5f);
        hands.Must(!House.Now.Him.gameObject.activeInHierarchy, "he is still drawn");
        Hunter.Now.enabled = false;
        return "";
    }

    static int HookRoom(int body) => NightTied.Now.HookOf(body).Room;

    static void Hangs(int body)
    {
        int room = HookRoom(body);
        hands.Must(IsRunning, $"{Now.Phase} while somebody is still loose");
        hands.Must(room != NightHands.Home && room != NightRing.Hall && room != NightRing.Ritual, $"he hangs in {NightHands.Name(room)}");
        hands.Must(Crew.Now.At(body).Room == room, $"whoever hangs in {NightHands.Name(room)} is seen in {NightHands.Name(Crew.Now.At(body).Room)}");
        hands.Must(NightHands.Mine.HasControl, "he can do nothing at all");
        if (body != me)
        {
            hands.Must(!NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f, "the other one is tied as well");
            return;
        }
        hands.Shoot("tied");
        hands.Must(NightHands.Here == room && NightHands.Mine.IsTied && NightHands.Mine.Seated > 0f, $"tied, he is in {NightHands.Name(NightHands.Here)}, seated {NightHands.Mine.Seated:0.0}");
    }

    static async Task<string> PlaysOn()
    {
        if (!IsHost)
        {
            await Heard("loot with the host", () => Bags.Now.State.Things.Exists(t => t.Body == Host));
            Hangs(me);
            return $"still hangs, sees {Bags.Now.Held(Host)} with the host";
        }
        BagThing fallen = Bags.Now.State.Things.Find(t => !t.IsCarried && t.HasFallen && Goods.IsLoot(t.What) && t.At.Room != NightHands.Home);
        hands.Must(fallen != null, "nothing of the guest lies there");
        BagThing loot = fallen ?? NightHands.Nearest(t => Goods.Of(t.What).Size != Size.Large) ?? throw new NightHands.Trouble("and there is no other loot");
        return $"{await hands.Take(loot.Id)} in {NightHands.Name(NightHands.Here)}, {Now.Left:0} s left";
    }

    static async Task Free(string name, bool isGuestTied)
    {
        int tied = isGuestTied ? Guest : Host;
        await Both(name, async () =>
        {
            if (tied != me)
            {
                await hands.Go(HookRoom(tied));
                await hands.Wait(0.3f);
                hands.Must(Crew.Now.Bodies[tied].gameObject.activeInHierarchy, "whoever is tied is not shown");
                NightHands.LookAt(Crew.Now.Bodies[tied].Eye.position);
                await hands.Wait(0.2f);
                hands.Shoot("sees him tied");
                await hands.Untie(tied);
            }
            await Heard("the ropes coming off", () => !Night.Now.IsTied(tied));
            // He comes down first, see Freeing.Lasts.
            await hands.Wait(3f);
            hands.Must(IsRunning, $"{Now.Phase} after untying");
            if (tied == me) hands.Must(NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f, "he is free and cannot get up");
            if (tied == me) await hands.WalkTo(NightHands.Inside(NightHands.Here), 0.3f);
            return $"{(Speaker)tied} is free, {Now.Left:0} s left";
        }, () => !Night.Now.IsTied(tied), () => { if (IsHost) Night.Now.Untie(tied); });
        await Same(name);
    }

    static async Task<string> Leave()
    {
        int[] his = Bags.Now.State.Things.Where(t => t.Body == Guest).Select(t => t.Id).ToArray();
        if (!IsHost)
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
            hands.Must(Session.Now.Problem == "", $"the menu says \"{Session.Now.Problem}\"");
            return $"left with {his.Length} things";
        }
        await Heard("the guest leaving", () => Crew.Now.Playing.Count == 1 && NetPlayer.Everybody.Count == 1, 40f);
        await hands.Wait(1f);
        hands.Must(IsRunning && NightHands.Mine.HasControl, $"{Now.Phase}, control {NightHands.Mine.HasControl}");
        hands.Must(his.Length > 0, "the guest had nothing to drop");
        hands.Must(his.All(id => NightHands.Thing(id) is BagThing thing && !thing.IsCarried), "what he had did not fall");
        hands.Must(!Crew.Now.Bodies[Guest].gameObject.activeSelf, "his body is still there");
        return $"plays on alone, {his.Length} things fell, {Now.Left:0} s left";
    }

    static async Task<string> ComeBack()
    {
        if (IsHost)
        {
            await Heard("the guest in the castle", () => NetPlayer.Everybody.Count == 2 && NetPlayer.Everybody.TrueForAll(p => p.Stands == NightSave.Scene));
            hands.Must(!Crew.Now.IsPlaying(Guest), "he plays along at once");
            return "he waits in the bedroom";
        }
        await Knock();
        await hands.Until("the castle", () => SceneManager.GetActiveScene().name == NightSave.Scene && Crew.Now != null && !Passage.IsShut, 60f);
        Hunter.Now.enabled = false;
        await hands.Until("the night of the host", () => IsRunning && Bags.Now.State.Things.Count > 0, 10f);
        await hands.Wait(1f);
        hands.Must(NightHands.Me == me, $"came back as {(Speaker)NightHands.Me} and not as {(Speaker)me}");
        hands.Must(!Crew.Now.IsIn && !NightHands.Mine.HasControl && IsHome, $"does not wait in the bedroom: in {NightHands.Name(NightHands.Here)}, plays {Crew.Now.IsIn}, control {NightHands.Mine.HasControl}");
        hands.Shoot("waits");
        return $"waits as {(Speaker)NightHands.Me}, night {Now.Number}, {Now.Left:0} s left";
    }

    static async Task<string> EndAlone()
    {
        string said = "";
        if (IsHost)
        {
            await hands.Go(NightHands.Home);
            said = await Shut(true) + ", ";
        }
        await Heard("the end of the night", () => Now.Phase == NightPhase.Home);
        await hands.Until("both to play", () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2, 10f);
        await hands.Until("him to be out of bed", () => NightHands.Mine.HasControl, 20f);
        hands.Must(IsHome, $"in {NightHands.Name(NightHands.Here)}");
        hands.Must(Crew.Now.Bodies[other].gameObject.activeInHierarchy, "the body of the other one is not shown");
        return said + "both play";
    }

    // ---- The third night

    // Without the ride Night.Tie looks for a hook itself; only the host may.
    static async Task<string> Tied(int whom)
    {
        if (IsHost) Night.Now.Tie(whom);
        await Heard("the ropes", () => Night.Now.IsTied(whom), 10f);
        await hands.Wait(1.5f);
        Hangs(whom);
        return $"{(Speaker)whom} hangs in {NightHands.Name(HookRoom(whom))}";
    }

    // NightHands.Frame waits until the film is over, so not here.
    static async Task<string> Turns()
    {
        if (IsHost)
        {
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            Now.Left = 1f;
        }
        for (float t = Time.realtimeSinceStartup + 15f; !Night.Now.IsTurning; await Task.Yield())
            if (Time.realtimeSinceStartup > t) throw new NightHands.Trouble("time is up and the film does not come");
        float begun = Time.realtimeSinceStartup, worst = 0f;
        float[] moments = { 0.8f, 2f, 3.2f, 4.4f, 5.6f, 6.6f, 7.4f };
        int next = 0;
        await Task.Yield();
        while (Night.Now.IsTurning && Time.realtimeSinceStartup < begun + 15f)
        {
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (next < moments.Length && Time.realtimeSinceStartup - begun > moments[next])
            {
                hands.Must(Hunter.Now.IsFilmed && Hunter.Now.Look.gameObject.activeInHierarchy, $"no film after {moments[next]:0.0} s");
                hands.Shoot($"film {moments[next++] * 10f:0}");
            }
            await Task.Yield();
        }
        float took = Time.realtimeSinceStartup - begun;
        await hands.Wait(0.5f);
        hands.Must(next == moments.Length, $"the film was over after {took:0.0} s");
        hands.Must(Now.Phase == NightPhase.Demon && Now.HasTurned && Night.Now.Looks == 1f, $"{Now.Phase}, looks {Night.Now.Looks:0.0} after the film");
        hands.Must(!Hunter.Now.IsFilmed && NightHands.Mine.HasControl, "he cannot walk after the film");
        hands.Must(Crew.Now.View.transform.localPosition.magnitude < 0.1f, "the view did not come back");
        hands.Shoot("after the film");
        await hands.Wait(0.2f);
        return $"{took:0.0} s, worst frame {worst * 1000f:0} ms";
    }

    static async Task<string> BothCaught()
    {
        int number = Now.Number;
        if (IsHost) await hands.Go(NightRing.Hall);
        else await hands.Until("the host in the hall", () => Crew.Now.At(Host).Room == NightRing.Hall, 40f);
        await Tied(Guest);
        if (IsHost)
        {
            await hands.Wait(1.5f);
            Night.Now.Tie(Host);
        }
        await hands.Until("both to hang", () => Night.Now.IsTied(Host) && Night.Now.IsTied(Guest), 8f);
        await hands.Wait(3f);
        hands.Shoot("both caught");
        hands.Must(IsRunning && NightTied.IsHung(me), $"{Now.Phase}, tied {Now.Tied}: the night has to go on");
        float took = await hands.PullLoose();
        await hands.Until("both to be loose", () => Now.Tied == 0, 20f);
        await hands.Until("him to stand on his feet", () => NightHands.Mine.HasControl && !NightHands.Mine.IsTied, 6f);
        EndIt();
        await hands.Until("the night to be over", () => Now.Phase == NightPhase.Home, 8f);
        await hands.Wait(1.5f);
        hands.Must(IsHome, $"the night is over and he still stands in {NightHands.Name(NightHands.Here)}");
        hands.Must(Now.Tied == 0 && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f && NightHands.Mine.HasControl, "cannot walk after the night");
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, DoorOut), "the door of the bedroom is open");
        hands.Must(Now.Number == number && Now.Money == money, $"night {Now.Number} with {Now.Money} coins instead of night {number} with {money}");
        if (IsHost) hands.Must(NightSave.Has && NightSave.Kept.Number == number && NightSave.Kept.Money == money, "the host did not keep this night");
        return $"loose after {took:0.0} s, night {number} over, {money} coins";
    }

    // ---- The two exes to each other, in files next to the pictures

    static string FileOf(string whose) => Path.Combine(folder, $"nightexe_{whose}_{swaps:00}.txt");
    static string Stopped(string whose) => Path.Combine(folder, $"nightexe_{whose}_stopped.txt");

    // Goes on when both are here.
    static async Task<string> Swap(string mine)
    {
        string own = FileOf(role), theirs = FileOf(OtherRole);
        swaps++;
        // Whole at once, never half written.
        File.WriteAllText(own + ".part", mine);
        File.Move(own + ".part", own);
        for (float t = NightHands.Clock + Answers; !File.Exists(theirs); await hands.Frame())
        {
            if (File.Exists(Stopped(OtherRole))) throw new Exception($"the {OtherRole} stopped, see there");
            if (NightHands.Clock > t) throw new TimeoutException($"the {OtherRole} does not answer any more");
        }
        return File.ReadAllText(theirs);
    }

    static Task<bool> Same(string when) => hands.Step($"the same {when}", async () =>
    {
        await Swap("");
        await hands.Wait(1.5f);
        List<string> different = Differences(await Swap(Seen()));
        if (different.Count > 0)
        {
            // Something can just have been on its way.
            await hands.Wait(2f);
            different = Differences(await Swap(Seen()));
        }
        foreach (string one in different) hands.Must(false, one);
        return $"{Now.Phase}, night {Now.Number}, {Now.Money} coins, {Bags.Now.State.Things.Count} things, {Now.Left:0} s left, doors {House.Now.Line.State.Open:x}";
    });

    static string last;

    // A line for every subject, words with a space between.
    public static string Seen()
    {
        string Place(RoomSpot at) => FormattableString.Invariant($"{at.Room} {at.At.x:0.00} {at.At.y:0.00} {at.At.z:0.00}");
        var lines = new List<string>
        {
            $"phase {Now.Phase} night {Now.Number} key {Now.HasKey}",
            $"money {Now.Money}",
            FormattableString.Invariant($"clock {Now.Left:0.0} late {Now.Late:0.0}"),
            $"rooms {string.Join(" ", Now.Order)} opened {string.Join(", ", NightRooms.NamesOf(Now.Opened))}",
            $"tied {Now.Tied} hooks {string.Join(" ", Now.Hook)} dead {Now.Dead} lives {string.Join(" ", Now.Lives)}",
            // A letter in front: this is no number to be nearly the same.
            $"doors x{House.Now.Line.State.Open:x}",
            $"places x{string.Join("x", Bags.Now.State.Open.OrderBy(k => k))}",
        };
        lines.AddRange(Crew.Now.Playing.Select(b => $"{(Speaker)b} at {Place(Crew.Now.At(b))}"));
        lines.AddRange(Bags.Now.State.Things.OrderBy(t => t.Id).Select(t => $"thing {t.Id} {t.What} of {t.Body} slot {t.Slot} " + (t.IsCarried ? "" : Place(t.At))));
        return last = string.Join("\n", lines);
    }

    public static List<string> Differences(string theirs)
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
