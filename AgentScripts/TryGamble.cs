using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The gambling room in the scene Night: pictures from the place of a player, every game once with the hands, and whether nobody can become rich here.
// bash AgentScripts/trial.sh Night TryGamble TryGamble.Run '["look,deal,win,lose,skulls,wheel,allin,demon,same,shut",300]' 320. Output: Temp/Shots/gamble.txt and gamble_*.png.
public static class TryGamble
{
    const string Log = "Temp/Shots/gamble.txt", SaveKey = "Night kept by name", Backup = "Night kept before the gambling";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Bones = 1.95f, Middle = 0f, Wheel = -1.95f;

    static NightHands hands;
    static GambleTable table;

    static int Number => table.Number;
    static GambleState State => table.State;
    static int Money { get => NightHands.State.Money; set => NightHands.State.Money = value; }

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
        hands = new NightHands("Temp/Shots/gamble_", seconds, Tell);
        try
        {
            await hands.Step("begin", Begin);
            foreach (string one in what.Split(',')) await hands.Step(one, StepOf(one));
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
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "GAMBLE OK" : $"GAMBLE NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static Func<Task<string>> StepOf(string one) => one switch
    {
        "look" => LookAround, "deal" => Deal, "win" => () => BonesOnce(true), "lose" => () => BonesOnce(false), "skulls" => Skulls, "mocked" => Mocked, "goggles" => () => SeesOn(Good.Goggles), "torch" => () => SeesOn(Good.Torch), "wheel" => WheelOnce, "chip" => () => Chip(true), "chiplost" => () => Chip(false), "allin" => AllIn, "demon" => Demon, "same" => Same, "shut" => Shut,
        _ => throw new ArgumentException($"There is no {one}."),
    };

    static async Task<string> Begin()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        table = UnityEngine.Object.FindAnyObjectByType<GambleTable>(FindObjectsInactive.Include);
        for (uint seed = 1; !NightRing.IsThere(NightHands.State.Order, Number); seed++)
        {
            hands.Must(seed < 400, "no castle has the gambling room");
            NightHands.State.Order = House.Now.Deal(seed, NightHands.State.Opened);
        }
        Money = 60;
        await hands.Wait(0.5f);
        return $"room {Number}, order {string.Join(" ", NightHands.State.Order)}";
    }

    // ---- Tools

    static Vector3 InRoom(Vector3 own) => House.Now.Rooms[Number].transform.InverseTransformPoint(table.transform.TransformPoint(own));

    // Before the table, at one of the games, and looks at him or at the felt.
    static async Task Stand(float x, float up = 1.3f, float z = 1.12f)
    {
        House.Now.Bring(NightHands.FreeAt(Number, InRoom(new Vector3(x, 0f, z))));
        await hands.Wait(0.4f);
        Look(x, up);
    }

    static void Look(float x, float up, float z = -0.4f) => NightHands.LookAt(table.transform.TransformPoint(new Vector3(x, up, z)));

    static async Task Shoot(string name)
    {
        hands.Shoot(name);
        await hands.Frame();
        await hands.Frame();
    }

    static MonoBehaviour TouchOf(int handle) => table.GetComponentsInChildren<Handle>(true).First(h => ReferenceEquals(h.Owner, table) && h.Number == handle);

    static Task Until(string what, GambleStep step, float seconds = 20f) => hands.Until(what, () => State.Step == step, seconds);

    static async Task Quiet()
    {
        await Until("the table to be free", GambleStep.Open, 30f);
        await hands.Until("the bones to lie", () => table.SinceRound > GambleTable.ThrowLong, 5f);
    }

    // Another seed until this pick wins or loses in the next round.
    static void Fix(GambleGame game, int pick, int stake, bool isWon)
    {
        for (uint seed = 1; seed < 5000; seed++)
        {
            NightHands.State.Seed = seed;
            if (GambleRules.Profit(game, pick, stake, table.LastSum) > 0 && GambleRules.Wins(game, seed, State.Round, pick, stake, table.LastSum) == isWon) return;
        }
        hands.Must(false, "no seed does that");
    }

    static async Task Lay(GambleGame game, int which)
    {
        await hands.Click(TouchOf(GambleTable.StakeHandle(game, which)));
        await Until("the stake to lie there", GambleStep.Laid, 2f);
    }

    // ---- Pictures

    static async Task<string> LookAround()
    {
        for (int port = 0; port < House.Ports(Number); port++)
        {
            House.Now.Bring(NightHands.Before(Number, port, 1.2f));
            await hands.Wait(0.5f);
            Look(0f, 1.4f);
            await hands.Frame();
            await Shoot("door " + NightRing.PortName(Number, port));
        }
        foreach ((string name, float x, float up) in new[] { ("bones", Bones, 1.05f), ("skulls", Middle, 1.05f), ("wheel", Wheel, 1.5f), ("boss", Middle, 1.8f) })
        {
            await Stand(x, up);
            await hands.Wait(0.8f);
            await Shoot(name);
        }
        House.Now.Bring(NightHands.FreeAt(Number, new Vector3(-2.9f, 0f, 2.6f)));
        await hands.Wait(0.3f);
        NightHands.LookAt(House.Now.Rooms[Number].transform.TransformPoint(new Vector3(-4.55f, 0.95f, 3.55f)));
        await hands.Wait(0.2f);
        await Shoot("who lost");
        return "";
    }

    static async Task<string> Deal()
    {
        House.Now.Bring(new RoomSpot(NightHands.Home, Vector3.zero, 0f));
        await hands.Until("him to forget the cards", () => State.Cards == 0, 3f);
        await Stand(Middle, 1.35f);
        foreach (float wait in new[] { 0.6f, 0.9f, 1.4f, 0.9f, 0.8f })
        {
            await hands.Wait(wait);
            await Shoot("deals");
        }
        await hands.Until("a card", () => State.Cards != 0, 4f);
        return $"he said {State.Said} lines, the last one \"{GambleWords.LineOf(State.Says).Text}\"";
    }

    // ---- The games

    static async Task<string> BonesOnce(bool isWon)
    {
        await Quiet();
        await Stand(Bones);
        int before = Money, net = State.Net;
        Fix(GambleGame.Bones, GambleRules.Higher, 5, isWon);
        await Lay(GambleGame.Bones, 1);
        hands.Must(Money == before, "the stake was paid before it was final");
        Look(Bones, 1f);
        await hands.Wait(0.5f);
        await Shoot("laid");
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Bones, GambleRules.Higher)));
        await Until("him to throw", GambleStep.Runs, 2f);
        hands.Must(Money == before - 5, "the stake was not paid");
        Look(Bones * 0.8f, 1.35f);
        foreach (float wait in new[] { 0.6f, 0.5f, 0.8f })
        {
            await hands.Wait(wait);
            await Shoot("throws");
        }
        await Until("the end", GambleStep.Shows, 5f);
        foreach (float wait in new[] { 0.3f, 0.5f, 0.5f, 0.6f })
        {
            await hands.Wait(wait);
            await Shoot(isWon ? "pays" : "eats");
        }
        hands.Must(State.Gain > 0 == isWon, $"gain {State.Gain}");
        hands.Must(Money == before + State.Gain && State.Net == net + State.Gain, $"purse {before} to {Money}, net {net} to {State.Net}, gain {State.Gain}");
        await Quiet();
        return $"purse {before} to {Money}";
    }

    static async Task<string> Skulls()
    {
        await Quiet();
        await Stand(Middle);
        int before = Money;
        Fix(GambleGame.Skulls, 1, 5, true);
        await Lay(GambleGame.Skulls, 1);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Skulls, 1)));
        await Until("the skulls to go around", GambleStep.Runs, 2f);
        Look(Middle, 1.25f);
        await hands.Wait(1.1f);
        await Shoot("eye");
        await hands.Until("the changes", () => table.Since > GambleTable.Shown + 0.4f, 3f);
        await Shoot("changes");
        await hands.Until("the dark", () => table.Since > GambleTable.Shown + GambleRules.DarkAfter(5) * GambleRules.SwapTime(5) + 0.6f, 5f);
        await Shoot("dark");
        await Until("him to wait", GambleStep.Points, 8f);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Skulls, 1)));
        await Until("the end", GambleStep.Shows, 2f);
        Look(Middle, 1.25f);
        await hands.Wait(table.Teases + 1f);
        await Shoot("lifted");
        hands.Must(Money == before + State.Gain && State.Gain > 0, $"purse {before} to {Money}, gain {State.Gain}");
        return $"purse {before} to {Money}";
    }

    // With goggles or a torch you can follow them in the dark.
    static async Task<string> SeesOn(Good tool)
    {
        await Quiet();
        await Stand(Middle);
        foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
        await hands.Frame();
        Bags.Now.Hand(NightHands.Me, tool);
        await hands.Wait(0.5f);
        await Lay(GambleGame.Skulls, 1);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Skulls, 1)));
        await Until("the skulls to go around", GambleStep.Runs, 2f);
        await hands.Push(Do.Tool);
        await hands.Until("them to be on", () => tool == Good.Torch ? Tools.Now.IsLit(NightHands.Me) : Tools.Now.IsWearing(NightHands.Me), 2f);
        Look(Middle, 1.05f);
        float dark = GambleTable.Shown + GambleRules.DarkAfter(5) * GambleRules.SwapTime(5);
        foreach (float wait in new[] { 0.3f, 0.7f, 1.1f })
        {
            await hands.Until("the dark", () => table.Since > dark + wait, 9f);
            await Shoot(tool.ToString());
        }
        hands.Must(GambleWords.MoodOf(State.Says) == (tool == Good.Torch ? GambleWords.Mood.Torch : GambleWords.Mood.Goggles), $"he said {GambleWords.LineOf(State.Says).Text}");
        await Until("him to wait", GambleStep.Points, 8f);
        return GambleWords.LineOf(State.Says).Text;
    }

    // The wrong skull: the light comes back with him before your face, and then he laughs.
    static async Task<string> Mocked()
    {
        await Quiet();
        await Stand(Middle);
        int before = Money;
        Fix(GambleGame.Skulls, 1, 5, false);
        await Lay(GambleGame.Skulls, 1);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Skulls, 1)));
        await Until("the skulls to go around", GambleStep.Runs, 2f);
        Look(Middle, 1.8f);
        float light = GambleTable.Shown + (GambleRules.DarkAfter(5) + GambleRules.DarkSwaps) * GambleRules.SwapTime(5);
        foreach (float wait in new[] { -0.8f, -0.05f, 0.15f, 0.6f })
        {
            await hands.Until("the light", () => table.Since > light + wait, 9f);
            await Shoot("back in the light");
        }
        await Until("him to wait", GambleStep.Points, 8f);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Skulls, 1)));
        await Until("the end", GambleStep.Shows, 2f);
        Look(Middle, 1.9f);
        for (int i = 0; i < 4; i++)
        {
            await hands.Until("him to laugh", () => table.Since > table.LaterFor + 0.3f + i * 0.35f, 6f);
            await Shoot("laughs");
        }
        hands.Must(Money == before - 5, $"purse {before} to {Money}");
        return $"purse {before} to {Money}";
    }

    static async Task<string> WheelOnce()
    {
        await Quiet();
        await Stand(Wheel);
        int before = Money;
        Fix(GambleGame.Wheel, GambleRules.Red, 1, true);
        await Lay(GambleGame.Wheel, 0);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Wheel, GambleRules.Red)));
        await Until("the choice", GambleStep.Picked, 2f);
        await hands.Click(TouchOf(GambleTable.Wheel));
        await Until("the wheel", GambleStep.Runs, 2f);
        Look(Wheel - 0.2f, 1.8f, -1f);
        await hands.Wait(1.5f);
        await Shoot("turns");
        await Until("the end", GambleStep.Shows, 8f);
        await hands.Wait(0.2f);
        await Shoot("stands");
        hands.Must(State.Gain == 1 && Money == before + 1, $"purse {before} to {Money}, gain {State.Gain}");
        return $"purse {before} to {Money}";
    }

    // One spin on the house: he looks at the chip first, a win is paid, a loss costs nothing, and the chip is gone.
    static async Task<string> Chip(bool isWon)
    {
        await Quiet();
        State.Net = 0;
        await Stand(Wheel);
        int before = Money, me = NightHands.Me;
        Visitors.Now.enabled = true;
        VisitorPage page = Visitors.Now.Book.Of(Session.PersonOf(me));
        if (page == null) Visitors.Now.Book.Pages.Add(page = new VisitorPage { Person = Session.PersonOf(me) });
        page.HasChip = true;
        await hands.Until("the chip", () => Visitors.HasChip(me), 2f);
        await hands.Wait(0.2f);
        await Shoot("chip at the edge");
        Fix(GambleGame.Wheel, GambleRules.Red, GambleRules.ChipWorth, isWon);
        await hands.Click(TouchOf(GambleTable.Chip));
        await Until("the chip to lie there", GambleStep.Laid, 2f);
        Look(Wheel + 0.6f, 1.75f, -0.5f);
        hands.Must(table.PromptOf(GambleTable.PickHandle(GambleGame.Wheel, GambleRules.Red)) == "", "he does not look at it first");
        foreach (float wait in new[] { 0.5f, 1.1f, 1.1f, 0.5f, 0.8f })
        {
            await hands.Wait(wait);
            await Shoot("chip doubts");
        }
        await hands.Until("him to have seen it", () => !table.IsInspecting, 3f);
        await hands.Click(TouchOf(GambleTable.PickHandle(GambleGame.Wheel, GambleRules.Red)));
        await Until("the choice", GambleStep.Picked, 2f);
        hands.Must(Visitors.HasChip(me), "the chip is gone before the spin");
        string prompt = await hands.Click(TouchOf(GambleTable.Wheel));
        await Until("the wheel", GambleStep.Runs, 2f);
        hands.Must(Money == before && !Visitors.HasChip(me), $"purse {before} to {Money}, the chip is {(Visitors.HasChip(me) ? "still there" : "gone")}");
        await Until("the end", GambleStep.Shows, 8f);
        await hands.Wait(1f);
        await Shoot("chip ends");
        int gain = isWon ? GambleRules.ChipWorth : 0;
        hands.Must(State.Gain == gain && Money == before + gain, $"purse {before} to {Money}, gain {State.Gain}");
        await Quiet();
        hands.Must(State.Chip < 0 && table.PromptOf(GambleTable.Chip) == "", "it can be laid again");
        return $"\"{prompt}\", purse {before} to {Money}";
    }

    // Everything on one skull, and it is gone.
    static async Task<string> AllIn()
    {
        await Quiet();
        await Stand(Middle);
        Fix(GambleGame.Skulls, 2, Money, false);
        int before = Money;
        await hands.Click(TouchOf(GambleTable.StakeHandle(GambleGame.Skulls, GambleTable.Everything)));
        await hands.Wait(0.3f);
        hands.Must(State.Step == GambleStep.Open, "everything was laid with one push");
        Look(GambleThingsX(GambleTable.Everything), 0.98f, 0.47f);
        await hands.Down(Do.Use);
        await Until("everything to lie there", GambleStep.Laid, 3f);
        await hands.Up();
        hands.Must(State.Stake == before, $"stake {State.Stake} of {before}");
        table.Use(GambleTable.PickHandle(GambleGame.Skulls, 0));
        await Until("him to wait", GambleStep.Points, 12f);
        table.Use(GambleTable.PickHandle(GambleGame.Skulls, 2));
        await Until("the end", GambleStep.Shows, 2f);
        Look(Middle, 1.35f);
        await hands.Wait(table.LaterFor + 1.2f);
        await Shoot("eats everything");
        hands.Must(Money == 0, $"there is {Money} left");
        await Quiet();
        hands.Must(Prompts.IsRefusal(table.PromptOf(GambleTable.StakeHandle(GambleGame.Bones, 0))), "he still takes a stake of nothing");
        Money = 60;
        return $"{before} coins lost, 0 left";
    }

    static float GambleThingsX(int which) => 0.48f - 0.32f * which;

    // ---- He is not the only one

    static void HimAt(RoomSpot at, HunterMood mood) => (Hunter.Now.State.At, Hunter.Now.State.Mood) = (at, mood);

    static async Task<string> Demon()
    {
        await Quiet();
        await Stand(Middle, 1.5f);
        await Lay(GambleGame.Skulls, 1);
        int money = Money, port = Enumerable.Range(0, House.Ports(Number)).First(p => House.Now.Behind(Number, p, out _) >= 0);
        HimAt(NightHands.Inside(House.Now.Behind(Number, port, out _)), HunterMood.Wanders);
        await hands.Until("him to hear it", () => State.Fear == GambleFear.Hears, 2f);
        Look(Middle, 1.5f);
        await hands.Wait(0.8f);
        await Shoot("hears him");
        await hands.Wait(1.2f);
        await Shoot("lamp out");
        HimAt(new RoomSpot(Number, new Vector3(-4f, 0f, -2.6f), 60f), HunterMood.Wanders);
        await hands.Until("him to bow", () => State.Fear == GambleFear.Here, 2f);
        await hands.Wait(2f);
        await Shoot("bows");
        await hands.Wait(17f);
        hands.Must(State.Step == GambleStep.Laid && State.Stake == 5 && Money == money, "the stake did not stay");
        HimAt(new RoomSpot(NightHands.Home, Vector3.zero, 0f), HunterMood.Away);
        await hands.Until("him to go on", () => State.Fear == GambleFear.None, 5f);
        string said = GambleWords.LineOf(State.Says).Text;
        await hands.Wait(1.5f);
        await Shoot("goes on");
        return $"afterwards: \"{said}\"";
    }

    // The same seed and the same round give the same.
    static async Task<string> Same()
    {
        await Quiet();
        await Stand(Bones);
        Fix(GambleGame.Bones, GambleRules.Lower, 5, true);
        int round = State.Round, net = State.Net;
        async Task<int> Once()
        {
            table.Use(GambleTable.StakeHandle(GambleGame.Bones, 1));
            table.Use(GambleTable.PickHandle(GambleGame.Bones, GambleRules.Lower));
            await Until("the end", GambleStep.Shows, 6f);
            return State.Gain;
        }
        int first = await Once();
        await Quiet();
        (State.Round, State.Net) = (round, net);
        await hands.Wait(GambleTable.ThrowLong + 0.3f);
        int second = await Once();
        hands.Must(first == second, $"first {first}, then {second}");
        string kept = table.Keep();
        await Quiet();
        return $"twice {first}; kept as {kept}";
    }

    // Wins until he has had enough.
    static async Task<string> Shut()
    {
        await Quiet();
        State.Net = 0;
        int before = Money = 200, rounds = 0;
        await Stand(Middle, 1.4f);
        for (; !State.IsShut && rounds < 6; rounds++)
        {
            table.Use(GambleTable.StakeHandle(GambleGame.Skulls, 2));
            await Until("the stake to lie there", GambleStep.Laid, 2f);
            Fix(GambleGame.Skulls, 1, State.Stake, true);
            table.Use(GambleTable.PickHandle(GambleGame.Skulls, 1));
            await Until("him to wait", GambleStep.Points, 12f);
            table.Use(GambleTable.PickHandle(GambleGame.Skulls, 1));
            await Until("the end", GambleStep.Shows, 2f);
            await Until("him to pay", GambleStep.Open, 9f);
        }
        hands.Must(State.IsShut && Money == before + GambleRules.Ceiling && State.Net == GambleRules.Ceiling, $"after {rounds} rounds {Money} coins, net {State.Net}, shut {State.IsShut}");
        // Far away in the ring, and awake: the bell has to bring him.
        int port = Enumerable.Range(0, House.Ports(Number)).First(p => House.Now.Behind(Number, p, out _) >= 0), door = House.Now.Behind(Number, port, out _);
        HimAt(NightHands.Inside(NightHands.Home == door ? NightRing.Hall : door == NightRing.Hall ? House.Now.Behind(NightRing.Hall, 0, out _) : NightRing.Hall), HunterMood.Wanders);
        Hunter.Now.enabled = true;
        RoomSpot from = Hunter.Now.State.At;
        await hands.Wait(1.7f);
        hands.Must(Hunter.Now.State.Mood is HunterMood.Listens or HunterMood.Hunts, $"the bell rang and he is {Hunter.Now.State.Mood}");
        await Shoot("out");
        await hands.Wait(1.8f);
        await Shoot("dark");
        await hands.Until("to stand at the door", () => NightHands.At.At.z < -3.5f, 4f);
        await hands.Wait(2f);
        Look(Middle, 1.5f);
        await hands.Frame();
        await Shoot("put out");
        await hands.Until("the demon behind the door", () => Hunter.Now.State.At.Room == door || Hunter.Now.State.At.Room == Number, 22f);
        string came = $"from {from.Room} to {Hunter.Now.State.At.Room}, the door leads to {door}";
        Hunter.Now.enabled = false;
        HimAt(new RoomSpot(NightHands.Home, Vector3.zero, 0f), HunterMood.Away);
        await Stand(Middle, 1.7f, 1.6f);
        await hands.Wait(1.5f);
        await Shoot("stares");
        hands.Must(table.PromptOf(GambleTable.StakeHandle(GambleGame.Bones, 0)) == "", "he still takes a stake");
        hands.Must(NightHands.Mine.HasControl, "whoever was put out is stuck");
        return $"{rounds} rounds, {before} to {Money}; he came {came}";
    }
}
