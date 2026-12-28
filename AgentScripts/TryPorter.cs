using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The porter in the scene Night: he comes, tells, goes, comes back for luggage, takes it in all his ways, stacks it and gives every kind of gift.
// bash AgentScripts/trial.sh Night TryPorter TryPorter.Run '[260]' 290. Output: Temp/Shots/porter.txt and porter_*.png.
public static class TryPorter
{
    const string Log = "Temp/Shots/porter.txt", SaveKey = "Night kept by name", Backup = "Night kept before the porter";

    static NightHands hands;
    static NightPorter He => NightPorter.Now;
    static ChoresState Tasks => Chores.Now.State;

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        var errors = new List<string>();
        void Hear(string words, string where, LogType kind) { if (kind != LogType.Log && kind != LogType.Warning) errors.Add(words + "  " + where.Split('\n')[0]); }
        Application.logMessageReceived += Hear;
        hands = new NightHands("Temp/Shots/porter_", seconds, Tell);
        try
        {
            await hands.Step("begin", Begin);
            await hands.Step("he comes and tells", Comes);
            await hands.Step("he goes", Goes);
            await hands.Step("away without a proof", Away);
            int locked = Locks.All.First(k => !Night.Now.IsOpened(k.Room)).Room;
            foreach ((ChoreGift gift, int with) in new[] { (ChoreGift.Part, 0), (ChoreGift.Coins, ChoreRules.Coins), (ChoreGift.Thing, (int)Good.Horn), (ChoreGift.Door, locked), (ChoreGift.Calm, 0) })
                await hands.Step($"a proof for {gift}", () => Pays(gift, with));
            await hands.Step("two in one visit", Two);
            await hands.Step("the pile is complete", Complete);
            await hands.Step("the pile is kept", Kept);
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
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "PORTER OK" : $"PORTER NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Begin()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        await hands.Wait(0.5f);
        NightHands.LookAt(UnityEngine.Object.FindAnyObjectByType<TaskBoard>().transform.position);
        hands.Must(!He.State.HasTold && !He.State.IsHere, "he told already");
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        await hands.Wait(3f);
        hands.Shoot("the night begins");
        return $"{ChoreWords.Porter}; {ChoreWords.InOrder.Count()} tasks seen";
    }

    // Before the desk, in its own space.
    static void Stand(float x, float z)
    {
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        House.Now.Bring(new RoomSpot(NightRing.Hall, hall.InverseTransformPoint(He.transform.TransformPoint(new Vector3(x, 0f, z))), He.transform.eulerAngles.y - hall.eulerAngles.y + 180f));
    }

    static void See(float high = 1.6f) => NightHands.LookAt(He.transform.TransformPoint(new Vector3(0f, high, -0.6f)));

    static async Task Watch(string name, float seconds, float high = 1.6f)
    {
        for (float until = Time.time + seconds; Time.time < until;)
        {
            See(high);
            await hands.Frame();
        }
        hands.Shoot(name);
        await hands.Frame();
    }

    static async Task<string> Comes()
    {
        Stand(0.3f, 2.6f);
        await hands.Until("him to come", () => He.State.IsHere, 12f);
        await Watch("comes 0,8", 0.8f, 0.9f);
        await Watch("comes 1,5", 0.7f, 1.2f);
        await Watch("comes 2,4", 0.9f, 1.4f);
        await Watch("comes 3,3", 1.4f, 1.8f);
        hands.Must(!He.State.HasTold && !ChoreWords.InOrder.Any(), "he told without being asked");
        string words = await hands.Click(He.Touch.GetComponent<Handle>());
        await hands.Until("him to tell", () => He.State.HasTold, 1f);
        await Watch("he points", 1.6f, 1.8f);
        TaskBoard board = UnityEngine.Object.FindObjectsByType<TaskBoard>().First(b => b.Room == House.Now.Rooms[NightRing.Hall]);
        Vector3 before = House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(board.transform.TransformPoint(new Vector3(0f, 0f, -3.2f)));
        House.Now.Bring(new RoomSpot(NightRing.Hall, before, 0f));
        for (float until = Time.time + 1.5f; Time.time < until;)
        {
            NightHands.LookAt(board.transform.TransformPoint(new Vector3(0f, 1.7f, -0.8f)));
            await hands.Frame();
        }
        hands.Shoot("the board in the hall");
        hands.Must(board.Notes[0].gameObject.activeSelf, "nothing on the board");
        await hands.Frame();
        Stand(0.3f, 2.6f);
        return $"\"{words}\", {ChoreWords.InOrder.Count()} tasks seen";
    }

    static async Task<string> Goes()
    {
        await hands.Until("him to go", () => !He.State.IsHere, 6f);
        await Watch("goes 0,7", 0.7f, 1.8f);
        await Watch("goes 1,6", 0.9f, 1.2f);
        await Watch("goes 2,3", 0.7f, 0.9f);
        await hands.Wait(1.6f);
        hands.Must(!He.Figure.gameObject.activeSelf && !He.Portal.gameObject.activeSelf, "he is still there");
        return "gone";
    }

    static async Task<string> Away()
    {
        await hands.Wait(5f);
        hands.Must(!He.State.IsHere, "he came for nothing");
        return "stays away";
    }

    static void Finish(ChoreGift gift, int with)
    {
        ChoreDeal deal = Tasks.Tonight[0];
        (deal.Gift, deal.With) = (gift, with);
        typeof(Chores).GetMethod("Finish", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Chores.Now, new object[] { deal });
    }

    // The case is picked up as if it stood at the feet.
    static void Pocket() => hands.Must(Bags.Now.PickUp(NightHands.Me, Bags.Now.State.Things[Bags.Now.State.Things.Count - 1]), "no arms for the luggage");

    static async Task<string> Pays(ChoreGift gift, int with)
    {
        int money = NightHands.State.Money, horns = Bags.Now.State.Things.Count(t => t.What == Good.Horn);
        await hands.Until("him to be away", () => !He.State.IsHere && !He.Figure.gameObject.activeSelf, 14f);
        Finish(gift, with);
        hands.Must(Tasks.Loose.Count == 1 && Bags.Now.State.Things.Exists(t => t.What == Good.Proof), "no proof");
        Pocket();
        Stand(0.3f, 1.5f);
        await hands.Until("him to come back", () => He.State.IsHere, 3f);
        await Watch("back", 4.2f, 1.5f);
        string words = await hands.Click(He.Touch.GetComponent<Handle>());
        hands.Must(words.Contains(LuggageKinds.All[He.State.Case].Name), $"\"{words}\" is not about the {LuggageKinds.All[He.State.Case].Name}");
        int way = He.State.Paid;
        await Watch($"looks at it for {gift}", PorterMoves.LooksUntil(way) - 0.4f, 1.6f);
        await Watch($"lets it down for {gift}", 1.9f, 1.4f);
        hands.Must(Standing == Tasks.Luggage.Count - 1, "it stands with the others already");
        await Watch($"gives {gift}", PorterMoves.GivenAt(way) - PorterMoves.LooksUntil(way) - 1.1f, 1.2f);
        hands.Must(Standing == Tasks.Luggage.Count, $"{Standing} on the trolley and not {Tasks.Luggage.Count}");
        hands.Must(!Bags.Now.State.Things.Exists(t => t.What == Good.Proof), "he did not take it");
        bool isRight = gift switch
        {
            ChoreGift.Part => Tasks.Loose.Count == 1 && NightHands.Thing(Tasks.Loose[0].Thing)?.What == Good.BombPart,
            ChoreGift.Coins => NightHands.State.Money == money + with,
            ChoreGift.Thing => Bags.Now.State.Things.Count(t => t.What == Good.Horn) == horns + 1,
            ChoreGift.Door => Night.Now.IsOpened(with),
            _ => NightHands.State.IsCalm,
        };
        hands.Must(isRight, "not what was promised");
        if (gift == ChoreGift.Part)
        {
            await hands.Take(Tasks.Loose[0].Thing);
            await hands.Wait(0.6f);
            hands.Must(Bags.Now.Held(NightHands.Me) == Good.BombPart, "the part cannot be taken from the desk");
            Bags.Now.State.Things.RemoveAll(t => t.What == Good.BombPart);
            Tasks.Loose.Clear();
        }
        return $"\"{words}\", {ChoreWords.Got(gift, with)}";
    }

    static async Task<string> Two()
    {
        await hands.Until("him to be away", () => !He.State.IsHere && !He.Figure.gameObject.activeSelf, 14f);
        Finish(ChoreGift.Part, 0);
        Pocket();
        Stand(0.3f, 1.5f);
        await hands.Until("him to come back", () => He.State.IsHere, 3f);
        // With the back to him he leans over.
        await Watch("turned", 3.8f);
        NightHands.Mine.Place(NightHands.Mine.transform.position, He.transform.eulerAngles.y, 0f);
        await hands.Wait(2.2f);
        await Watch("he came nearer", 0.1f, 1.7f);
        for (int i = 0; i < 2; i++)
        {
            if (i == 1)
            {
                Finish(ChoreGift.Part, 0);
                Pocket();
            }
            await Watch("wants", 0.8f, 1.4f);
            await hands.Click(He.Touch.GetComponent<Handle>());
            await Watch("paid", PorterMoves.RestedAt(He.State.Paid) + 0.3f, 1.1f);
        }
        hands.Must(Bags.Now.State.Things.Count(t => t.What == Good.BombPart) == 2, "not two parts");
        await hands.Until("him to go", () => !He.State.IsHere, 8f);
        return "two parts";
    }

    static int Standing => LuggagePile.Now.Cases.Count(c => c.activeSelf);

    static async Task<string> Complete()
    {
        int needs = ChoreRules.LuggageFor(Crew.Now.Playing.Count), money = NightHands.State.Money;
        hands.Must(Tasks.HasSprung && Tasks.Luggage.Count >= needs, $"{Tasks.Luggage.Count} of {needs} and sprung {Tasks.HasSprung}");
        await See("the pile");
        // Once more, and with everything that fits.
        Tasks.HasSprung = false;
        Tasks.Luggage.Clear();
        for (int i = 0; i < LuggageKinds.Most; i++) Tasks.Luggage.Add(i % LuggageKinds.All.Length);
        await hands.Until("all of it to open", () => Tasks.HasSprung, 3f);
        await hands.Wait(1f);
        await See("the pile is open");
        await hands.Wait(6f);
        await See("the pile is shut");
        hands.Must(Standing == LuggageKinds.Most, $"{Standing} stand there");
        hands.Must(NightHands.State.Money > money, "no reward");
        return $"{needs} needed, {NightHands.State.Money - money} coins";

        static async Task See(string name)
        {
            Stand(1.9f, 2.6f);
            for (int i = 0; i < 6; i++)
            {
                NightHands.LookAt(LuggagePile.Now.Cases[6].transform.position + Vector3.up * 0.6f);
                await hands.Frame();
            }
            hands.Shoot(name);
            await hands.Frame();
        }
    }

    static async Task<string> Kept()
    {
        string words = Chores.Now.Keep();
        Tasks.Luggage.Clear();
        await hands.Wait(0.2f);
        hands.Must(Standing == 0, "an empty pile still shows something");
        Chores.Now.GiveBack(words);
        await hands.Wait(0.2f);
        hands.Must(Standing == LuggageKinds.Most && Tasks.HasSprung, $"{Standing} came back");
        return $"{Standing} cases";
    }
}
