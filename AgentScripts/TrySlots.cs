using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// Fills his slots with tools and loot through the hands of the player, chooses, puts down and takes again. trial.sh Night TrySlots TrySlots.Run '[150]' 180. Output Temp/Shots/slots.txt and slots_*.png
public static class TrySlots
{
    const string Log = "Temp/Shots/slots.txt";

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        var hands = new NightHands("Temp/Shots/slots_", seconds, Tell);
        try { await Play(hands); }
        catch (TimeoutException) { Tell("STOPPED"); }
        finally { hands.LetGo(); }
        Tell(hands.Wrongs == 0 ? "SLOTS OK" : $"SLOTS NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<int> TakeOne(NightHands hands, Good what)
    {
        Bags.Now.Lay(what, NightHands.Beside());
        int id = Bags.Now.State.Last;
        await hands.Wait(0.5f);
        await hands.Take(id);
        await hands.Wait(0.3f);
        return id;
    }

    static async Task Play(NightHands hands)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
        Good[] tools = { Good.Horn, Good.Torch }, loot = { Good.PocketWatch, Good.Dentures, Good.EyeJar };
        await hands.Step("two tools, three times loot", async () =>
        {
            for (int i = 0; i < tools.Length; i++)
            {
                int id = await TakeOne(hands, tools[i]);
                hands.Must(NightHands.Thing(id).Body == NightHands.Me && NightHands.Thing(id).Slot < BagRules.Tools, $"{tools[i]} is in slot {NightHands.Thing(id).Slot}");
            }
            for (int i = 0; i < loot.Length; i++)
            {
                int id = await TakeOne(hands, loot[i]);
                hands.Must(NightHands.Thing(id).Body == NightHands.Me && NightHands.Thing(id).Slot >= BagRules.Tools, $"{loot[i]} is in slot {NightHands.Thing(id).Slot}");
            }
            hands.Shoot("full");
            return string.Join(", ", NightHands.Mines.Select(t => $"{t.What} {t.Slot}"));
        });
        await hands.Step("no room for a fourth", async () =>
        {
            Bags.Now.Lay(Good.PocketWatch, NightHands.Beside());
            int id = Bags.Now.State.Last;
            await hands.Wait(0.5f);
            LootThing lies = UnityEngine.Object.FindObjectsByType<LootThing>().First(t => t.Id == id);
            string said = await hands.Says(lies);
            hands.Must(Prompts.IsRefusal(said), $"it says {said}");
            hands.Shoot("refused");
            await hands.Frame();
            return Prompts.Words(said);
        });
        await hands.Step("every slot in the hand", async () =>
        {
            Do[] keys = { Do.Slot1, Do.Slot2, Do.Slot3, Do.Slot4, Do.Slot5 };
            for (int i = 0; i < BagRules.Usual; i++)
            {
                await hands.Push(keys[i]);
                await hands.Wait(0.4f);
                hands.Must(Bags.Now.State.Chosen[NightHands.Me] == i, $"slot {i} is not chosen");
                hands.Shoot($"slot {i + 1}");
                await hands.Frame();
            }
            return "";
        });
        await hands.Step("put down, and a tool goes in the slot of loot", async () =>
        {
            int before = NightHands.Mines.Count;
            await hands.Push(Do.Put);
            await hands.Until("it to lie", () => NightHands.Mines.Count == before - 1, 2f);
            int id = await TakeOne(hands, Good.Horn);
            hands.Must(NightHands.Thing(id).Body == NightHands.Me && NightHands.Thing(id).Slot >= BagRules.Tools, "a third tool does not fit where loot goes");
            return "";
        });
    }
}
