using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the scene Night alone, from the key to CONTINUE in the menu. AgentScripts/night-loop.sh runs it. The hands are Assets/Scripts/Night/NightHands.cs.
public static class TryNightLoop
{
    const string Log = "Temp/Shots/night_loop.txt", Backup = "Night kept before the trial";

    // The whole evening, without the hunter.
    public static Task<string> Run(float seconds) => Play("night_", seconds, async hands =>
    {
        await Begin(hands, false);
        await FindKey(hands);
        await Leave(hands);
        await hands.Tour();
        await Collect(hands);
        await ComeHome(hands);
        await Trade(hands);
        await NextNight(hands);
        await GetCaught(hands);
        await GoOn(hands);
    });

    // Every room and every door of the castle, with all locks taken away.
    public static Task<string> Rooms(float seconds) => Play("night_all_", seconds, async hands =>
    {
        await Begin(hands, false);
        // What Locks calls when a tool has done its work; buying all three would cost 220 coins.
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        await hands.Tour();
        await hands.Step("through the dining hall", hands.WalkDining);
    });

    // Only with the real hunter: he takes him, and the night is over.
    public static Task<string> Hunted(float seconds) => Play("night_hunter_", seconds, async hands =>
    {
        await Begin(hands, true);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        await MeetHim(hands);
    });

    static async Task<string> Play(string pictures, float seconds, Func<NightHands, Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        KeepSave();
        var hands = new NightHands("Temp/Shots/" + pictures, seconds, Tell);
        try { await play(hands); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            GiveSaveBack();
        }
        Tell(hands.Wrongs == 0 ? "NIGHT OK" : $"NIGHT NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    // The game that the player kept himself stays his, also when an earlier trial was broken off.
    static string SaveKey => (string)(typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("NightSave has no Key any more: change TryNightLoop.")).GetRawConstantValue();

    static void KeepSave()
    {
        if (PlayerPrefs.HasKey(Backup)) return;
        PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
    }

    static void GiveSaveBack()
    {
        string words = PlayerPrefs.GetString(Backup);
        if (words == "") PlayerPrefs.DeleteKey(SaveKey);
        else PlayerPrefs.SetString(SaveKey, words);
        PlayerPrefs.DeleteKey(Backup);
        PlayerPrefs.Save();
    }

    // ---- The steps

    static Task<bool> Begin(NightHands hands, bool hasHunter) => hands.Step("begin", async () =>
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        await hands.Wait(1f);
        // So that the rest can be tried in peace: he stays Away.
        Hunter.Now.enabled = hasHunter;
        hands.Shoot("begin");
        NightState state = NightHands.State;
        hands.Must(state.Phase == NightPhase.Locked && !state.HasKey && state.Number == 1 && state.Money == 0, $"not a new game: {state.Phase}, night {state.Number}, {state.Money} coins");
        hands.Must(NightHands.Here == NightHands.Home, $"he begins in {NightHands.Name(NightHands.Here)}");
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Wait(1f);
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut), "the door opens without the key");
        // It keeps saying so for a while, also to whoever has the key by then.
        await hands.Until("the door to stop saying that it is locked", () => !Prompts.IsRefusal(House.Now.DoorOf(NightHands.Home, Night.Now.DoorOut).Prompt), 4f);
        return $"{(Speaker)NightHands.Me} in {NightHands.Name(NightHands.Here)}, door locked, order {string.Join(" ", state.Order)}, {Bags.Now.State.Things.Count} pieces of loot, vsync {QualitySettings.vSyncCount}, hunter {(hasHunter ? "on" : "off")}";
    });

    static async Task FindKey(NightHands hands)
    {
        await hands.Step("the six places of the key", async () =>
        {
            string said = "";
            foreach (KeySpot spot in UnityEngine.Object.FindAnyObjectByType<NightKey>().Spots)
            {
                try
                {
                    said += $"{spot.Number} {await hands.Click(spot)}, ";
                    await hands.Until($"place {spot.Number} to open", () => NightRules.Has(NightHands.State.Searched, spot.Number), 2f);
                }
                catch (NightHands.Trouble e) { hands.Must(false, $"place {spot.Number}: {e.Message}"); }
            }
            await hands.Wait(0.7f);
            hands.Shoot("searched");
            return said;
        });
        await hands.Step("the key", async () =>
        {
            await hands.Click(UnityEngine.Object.FindAnyObjectByType<NightKey>());
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            return $"it lay in place {NightHands.State.KeyPlace}";
        });
        if (!NightHands.State.HasKey) await TakeKeyAtOnce(hands);
    }

    // The questions that the clicks ask, without walking.
    static Task<bool> TakeKeyAtOnce(NightHands hands) => hands.Step("the key without searching", async () =>
    {
        Night.Now.Look(NightHands.State.KeyPlace);
        Night.Now.TakeKey();
        await hands.Until("the key", () => NightHands.State.HasKey, 2f);
        return "asked for, not clicked";
    });

    static async Task Leave(NightHands hands)
    {
        if (await See(hands) || NightHands.State.Phase == NightPhase.Out) return;
        // Everything after this needs the clock to run.
        await hands.Step("the stare, with the door opened by the trial", async () =>
        {
            if (NightHands.State.Phase == NightPhase.Locked) House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 10f);
            return $"he stands in {NightHands.Name(NightHands.Here)}";
        });
    }

    static Task<bool> See(NightHands hands) => hands.Step("door open and the stare", async () =>
    {
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the stare", () => NightHands.State.Phase == NightPhase.Stare, 3f);
        float begun = Time.realtimeSinceStartup;
        await hands.Wait(1.5f);
        hands.Shoot("stare");
        hands.Must(NightHands.Here == NightRing.Hall, $"he stands in {NightHands.Name(NightHands.Here)} during the stare");
        hands.Must(House.Now.Him.gameObject.activeInHierarchy, "the demon is not there");
        hands.Must(!NightHands.Mine.HasControl, "he can walk during the stare");
        await hands.Wait(2.5f);
        hands.Shoot("he leaves");
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 7f);
        float took = Time.realtimeSinceStartup - begun;
        await hands.Wait(0.3f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the stare");
        hands.Must(NightHands.State.Left > Night.Length - 5f && NightHands.State.Left < Night.Length, $"{NightHands.State.Left:0} s left");
        return $"took {took:0.0} s, he stands at {NightHands.At.At:0.0} in {NightHands.Name(NightHands.Here)}, {NightHands.State.Left:0} s left";
    });

    // One thing that lies open, one that is shut in, and something for both arms.
    static async Task Collect(NightHands hands)
    {
        await Take(hands, "loot in sight", t => Goods.Of(t.What).Size != Size.Large && !NightHands.IsShutIn(t));
        await Take(hands, "loot that is shut in", t => Goods.Of(t.What).Size != Size.Large && NightHands.IsShutIn(t));
        await hands.Step("something large", async () =>
        {
            BagThing large = NightHands.Nearest(t => Goods.Of(t.What).Size == Size.Large);
            string how = "";
            if (large == null)
            {
                // Not every night has one in an open room.
                Bags.Now.Lay(Good.Bust, NightHands.Beside());
                (large, how) = (Bags.Now.State.Things.Last(), ", laid there by the trial");
                await hands.Wait(0.5f);
            }
            string name = await hands.Take(large.Id);
            await hands.Wait(0.7f);
            hands.Shoot("large");
            hands.Must(Bags.Now.IsLaden(NightHands.Me) && NightHands.Mine.HasArmsFull, "his arms are not full");
            hands.Must(NightHands.Mine.Heavy > 0.3f, $"it weighs nothing: {NightHands.Mine.Heavy:0.00}");
            return $"{name}{how} in {NightHands.Name(NightHands.Here)}, {NightHands.Mine.Heavy * 80f:0}% slower";
        });
    }

    static Task<bool> Take(NightHands hands, string name, Func<BagThing, bool> isRight) => hands.Step(name, async () =>
    {
        BagThing thing = NightHands.Nearest(isRight) ?? throw new NightHands.Trouble("there is none in any open room");
        string what = await hands.Take(thing.Id);
        hands.Shoot("took");
        return $"{what} in {NightHands.Name(NightHands.Here)}, has {string.Join(", ", NightHands.Mines.Select(t => t.What))}";
    });

    static async Task ComeHome(NightHands hands)
    {
        await hands.Step("home with it", async () =>
        {
            int had = NightHands.Mines.Count;
            float begun = Time.realtimeSinceStartup;
            await hands.Go(NightHands.Home);
            hands.Must(NightHands.Mines.Count == had, $"has {NightHands.Mines.Count} things left of {had}");
            hands.Shoot("home");
            return $"in {Time.realtimeSinceStartup - begun:0} s with {had} things, {NightHands.State.Left:0} s left";
        });
        if (NightHands.Here != NightHands.Home) House.Now.Bring(NightHands.Inside(NightHands.Home));
        await hands.Step("the door shut", async () =>
        {
            int number = NightHands.State.Number, had = NightHands.Mines.Count;
            string order = string.Join(" ", NightHands.State.Order);
            hands.Must(NightHands.State.Phase != NightPhase.Home, "the night was over before the door was shut");
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 4f);
            await hands.Wait(1f);
            hands.Must(NightHands.State.Number == number, $"night {NightHands.State.Number}");
            hands.Must(NightHands.Mines.Count == had, $"has {NightHands.Mines.Count} things left of {had}");
            hands.Must(NightSave.Has, "nothing was kept");
            return $"night {number} over, order {order} became {string.Join(" ", NightHands.State.Order)}";
        });
    }

    static async Task Trade(NightHands hands)
    {
        await hands.Step("sell", async () =>
        {
            string sold = "";
            hands.Must(NightHands.Mines.Count > 0, "he has nothing to sell");
            // What fills the arms has to go first.
            foreach (int id in NightHands.Mines.OrderByDescending(t => t.Slot).Select(t => t.Id).ToArray())
            {
                bool isFirst = sold == "";
                sold += await hands.Sell(id) + ", ";
                if (isFirst) hands.Shoot("sold");
            }
            return $"{sold}{NightHands.State.Money} coins";
        });
        await hands.Step("buy a torch", async () =>
        {
            int price = Goods.Of(Good.Torch).Coins;
            string how = "";
            if (NightHands.State.Money < price)
            {
                Night.Now.Earn(price);
                how = " with coins from the trial";
            }
            int before = NightHands.State.Money;
            string prompt = await hands.Click(Shop.Now.Wares.First(w => w.Good == Good.Torch));
            await hands.Until("the coins to go", () => NightHands.State.Money == before - price, 3f);
            await hands.Until("the torch to be in a slot", () => Bags.Now.Has(NightHands.Me, Good.Torch), 2f);
            await hands.Wait(0.3f);
            hands.Shoot("bought");
            return $"\"{prompt}\"{how}, {NightHands.State.Money} coins left; a game that stops now goes on with {NightSave.Kept.Money}";
        });
    }

    static async Task NextNight(NightHands hands)
    {
        await hands.Step("the next night", async () =>
        {
            int number = NightHands.State.Number;
            if (NightHands.State.Phase != NightPhase.Home) throw new NightHands.Trouble($"night {number} began already: {NightHands.State.Phase}");
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 3f);
            await hands.Go(NightRing.Hall);
            hands.Shoot("next night");
            int loot = Bags.Now.State.Things.Count(t => Goods.IsLoot(t.What) && t.At.Room != NightHands.Home);
            hands.Must(NightHands.State.Number == number + 1, $"night {NightHands.State.Number}");
            hands.Must(loot > 0, "there is no new loot");
            return $"night {NightHands.State.Number}, {NightHands.State.Left:0} s left, {loot} new pieces of loot";
        });
        await hands.Step("a room of the new order", async () =>
        {
            int room = NightHands.State.Order.First(r => House.Now.Way(NightHands.Here, r).Count > 0);
            await hands.Go(room);
            return $"{NightHands.Name(room)}, {await hands.LookAround("new order")}";
        });
    }

    // What the hunter does where it is decided, in the same order. With the hunter himself: Hunted.
    static async Task GetCaught(NightHands hands)
    {
        await hands.Step("caught, alone", async () =>
        {
            string where = NightHands.Name(NightHands.Here);
            Bags.Now.DropAll(NightHands.Me);
            await hands.Wait(1f);
            Night.Now.Tie(NightHands.Me);
            return await AfterCatch(hands, $"without the hunter, in {where}");
        });
        if (NightHands.Here != NightHands.Home) House.Now.Bring(NightHands.Inside(NightHands.Home));
    }

    static async Task<string> AfterCatch(NightHands hands, string how)
    {
        await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 3f);
        await hands.Wait(1.5f);
        hands.Shoot("caught");
        hands.Must(NightHands.Here == NightHands.Home, $"the night is over and he still stands in {NightHands.Name(NightHands.Here)}, not in his bedroom");
        hands.Must(NightHands.State.Tied == 0 && !NightHands.Mine.IsTied, "still tied after the night");
        hands.Must(NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f, "he cannot walk after the night");
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut), "the door of the bedroom is open");
        hands.Must(NightHands.Mines.Count == 0, "he still has what he carried");
        return $"{how}, night {NightHands.State.Number} over, {NightHands.State.Money} coins";
    }

    static async Task GoOn(NightHands hands)
    {
        int number = NightHands.State.Number, money = NightHands.State.Money, opened = NightHands.State.Opened;
        int[] tools = Tools();
        bool isInMenu = await hands.Step("to the menu", async () =>
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 60f);
            await hands.Wait(1f);
            hands.Shoot("menu");
            return "there";
        });
        if (!isInMenu) return;
        await hands.Step("continue", async () =>
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<Menu>();
            MenuPlank plank = menu.Planks.First(p => p.What == Choice.Continue);
            hands.Must(plank.gameObject.activeSelf, "there is no CONTINUE in the menu");
            // Private: what the menu does with the board that is clicked.
            (typeof(Menu).GetMethod("Use", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("Menu has no Use any more: change TryNightLoop.")).Invoke(menu, new object[] { plank });
            await hands.Until("the scene Night", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying, 60f);
            await hands.Wait(1f);
            Hunter.Now.enabled = false;
            hands.Shoot("continue");
            NightState state = NightHands.State;
            hands.Must(state.Phase == NightPhase.Home && NightHands.Here == NightHands.Home, $"{state.Phase} in {NightHands.Name(NightHands.Here)}");
            hands.Must(state.Number == number && state.Money == money && state.Opened == opened, $"night {state.Number}, {state.Money} coins, rooms {state.Opened} instead of night {number}, {money} coins, rooms {opened}");
            hands.Must(tools.SequenceEqual(Tools()), $"{Tools().Length} things of Gerald instead of {tools.Length}");
            return $"night {state.Number}, {state.Money} coins, {Tools().Length} things of Gerald";
        });
        await hands.Step("and the night after", async () =>
        {
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 3f);
            hands.Must(NightHands.State.Number == number + 1, $"night {NightHands.State.Number} after night {number}");
            return $"night {NightHands.State.Number}";
        });
    }

    static int[] Tools() => Bags.Now.State.Things.Where(t => !Goods.IsLoot(t.What)).Select(t => (int)t.What).OrderBy(t => t).ToArray();

    // ---- With the real hunter

    static bool HasMe => Hunter.Now.State.Mood == HunterMood.Drags && Hunter.Now.State.Prey == NightHands.Me;

    static async Task MeetHim(NightHands hands)
    {
        bool isReal = await hands.Step("he is there", async () =>
        {
            await hands.Until("the hunter to do something (a stand-in never does)", () => Hunter.Now.State.Mood != HunterMood.Away, 3f);
            return $"{Hunter.Now.State.Mood} in {NightHands.Name(Hunter.Now.State.At.Room)}";
        });
        if (!isReal) return;
        await hands.Step("something in the hands", async () =>
        {
            // Laid there by the trial, to see that it falls when he is taken.
            Bags.Now.Lay(Good.Doll, NightHands.Beside());
            await hands.Wait(0.5f);
            return await hands.Take(Bags.Now.State.Things.Last().Id);
        });
        bool isTaken = await hands.Step("taken", async () =>
        {
            const float Longest = 200f, Calm = 45f;
            string seen = "";
            HunterMood last = HunterMood.Away;
            float begun = Time.realtimeSinceStartup;
            float Since() => Time.realtimeSinceStartup - begun;
            while (!HasMe && Since() < Longest)
            {
                HunterState him = Hunter.Now.State;
                if (him.Mood != last) seen += $" {(last = him.Mood)} {Since():0} s,";
                try
                {
                    // In the first 45 s he takes nobody. Then up to him, from room to room.
                    if (Since() < Calm || NightHands.Here == him.At.Room && (NightHands.At.At - him.At.At).magnitude < 2f) await hands.Frame();
                    else if (NightHands.Here != him.At.Room) await hands.Go(him.At.Room);
                    else await hands.WalkTo(him.At, 1.5f);
                }
                catch (NightHands.Trouble e)
                {
                    if (!HasMe) seen += $" ({e.Message})";
                    await hands.Frame();
                }
            }
            if (!HasMe) throw new NightHands.Trouble($"not in {Longest} s:{seen}");
            return $"after {Since():0} s in {NightHands.Name(NightHands.Here)}:{seen}";
        });
        if (!isTaken) return;
        await hands.Step("the scare, the drag and the bed", async () =>
        {
            float begun = Time.realtimeSinceStartup;
            // Silence, scream, over you, black, and the floor that goes by.
            foreach (float moment in new[] { 0.5f, 1f, 1.4f, 1.9f, 4f, 6.5f })
            {
                while (Time.realtimeSinceStartup - begun < moment) await hands.Frame();
                hands.Shoot($"scare {moment * 10f:00}");
                hands.Must(HasMe, $"let go after {moment} s");
            }
            hands.Must(NightHands.Mines.Count == 0, "he still has what he carried");
            await hands.Until("the end of the night", () => NightHands.State.Phase == NightPhase.Home, 8f);
            float took = Time.realtimeSinceStartup - begun;
            return await AfterCatch(hands, $"dragged for {took:0.0} s");
        });
    }
}
