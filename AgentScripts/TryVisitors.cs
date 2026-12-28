using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Who knocks between two nights, in the scene Night: nobody and the wet shoes, the fortune teller who lets herself in, the photographer with his picture, every card in the night after it, a big head and the house chip.
// bash AgentScripts/trial.sh Night TryVisitors TryVisitors.Run '[400]' 430. Output: Temp/Shots/visitors.txt and visitors_*.png.
public static class TryVisitors
{
    const string Log = "Temp/Shots/visitors.txt", SaveKey = "Night kept by name", Backup = "Night kept before the visitors";

    static NightHands hands;
    static Visitors They => Visitors.Now;
    static VisitorState Now => Visitors.Now.State;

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
        hands = new NightHands("Temp/Shots/visitors_", seconds, Tell);
        try
        {
            await hands.Step("home after the second night", Home);
            await hands.Step("nobody", Nobody);
            await hands.Step("the wet shoes come closer", Shoes);
            await hands.Step("the fortune teller lets herself in", Teller);
            await hands.Step("the photographer", Photographer);
            await hands.Step("somebody stands in the door", InTheDoor);
            await hands.Step("the cards", Cards);
            await hands.Step("a big head", BigHead);
            await hands.Step("the house chip", Chip);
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
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "VISITORS OK" : $"VISITORS NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static bool IsHome => NightHands.State.Phase == NightPhase.Home;

    static void Stand(float x, float z, float turn = 180f) => House.Now.Bring(new RoomSpot(NightHands.Home, new Vector3(x, 0f, z), turn));

    static Vector3 InRoom(float x, float y, float z) => House.Now.Rooms[NightHands.Home].transform.TransformPoint(x, y, z);

    static async Task Watch(string name, float seconds, Vector3 at)
    {
        for (float until = Time.time + seconds; Time.time < until;)
        {
            NightHands.LookAt(at);
            await hands.Frame();
        }
        hands.Shoot(name);
        await hands.Frame();
    }

    static async Task ToNight()
    {
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
    }

    static async Task ToHome()
    {
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(1f);
        Stand(0.9f, 0.1f);
        await hands.Wait(0.3f);
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
        await hands.Until("the evening", () => IsHome, 8f);
        await hands.Wait(1f);
    }

    static async Task<string> Home()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        await ToNight();
        NightHands.State.Number = 2;
        await ToHome();
        They.enabled = true;
        await hands.Frame();
        await hands.Frame();
        var first = Enumerable.Range(1, 12).Select(night => VisitorRules.WhoComes(NightHands.State.GameSeed, night, VisitorKind.None, new VisitorBook(), true));
        return $"tonight {Now.Kind}, by itself {string.Join(" ", first)}";
    }

    static async Task Begin(VisitorKind kind)
    {
        Stand(0.9f, 0.1f);
        They.Send(kind);
        hands.Must(Visitors.IsKnocking, "nobody knocks");
        await hands.Wait(1f);
    }

    static async Task Ends(float seconds)
    {
        await hands.Until("the door to be shut again", () => Now.Step == VisitorStep.None, seconds);
        await hands.Wait(0.4f);
        hands.Must(IsHome, "the night began");
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut), "the door is still open");
    }

    static async Task<string> Nobody()
    {
        await Begin(VisitorKind.Nobody);
        await Watch("nobody knocks", 1f, InRoom(0.5f, 1.5f, -4.8f));
        string prompt = await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the door", () => Now.Step == VisitorStep.Enters, 2f);
        Stand(0.6f, -2.2f);
        await Watch("nobody there", 3f, InRoom(0.5f, 1.4f, -5f));
        hands.Must(IsHome, "the night began");
        await Ends(20f);
        hands.Must(Now.Shoes == 0, "no shoes");
        await Watch("shoes at the door", 0.6f, They.Shoes.position);
        return $"\"{prompt}\"";
    }

    static async Task<string> Shoes()
    {
        Stand(1.6f, -0.6f);
        Vector3 before = They.Shoes.position;
        await Watch("shoes seen", 1.5f, before);
        hands.Must(Now.Shoes == 0, "they move while somebody looks");
        for (int i = 1; i <= 3; i++)
        {
            await Watch("away from the shoes " + i, 4.2f, InRoom(5.5f, 1.4f, 0f));
            await hands.Until("a step", () => Now.Shoes == i, 2f);
            await Watch("shoes " + i, 0.8f, They.Shoes.position);
        }
        return $"{(They.Shoes.position - before).magnitude:0.0} m closer";
    }

    static async Task<string> Teller()
    {
        await Begin(VisitorKind.Teller);
        float began = Time.time;
        Stand(1.1f, -0.9f);
        await hands.Until("her patience to end", () => Now.Step == VisitorStep.Enters, 24f);
        hands.Must(Now.IsOffended, "she is not offended");
        await Watch("teller comes", 1.7f, InRoom(0.5f, 1.5f, -4f));
        await hands.Until("her to stand", () => Now.Step == VisitorStep.Stands, 5f);
        await Watch("teller points", 1.4f, InRoom(0.5f, 1.4f, -2.8f));
        await Watch("teller waits", 1.4f, InRoom(0.5f, 1.4f, -2.8f));
        hands.Must(Now.Chosen == NightHands.Me, "she points at somebody else");
        hands.Must(Array.TrueForAll(Now.Cards, card => card >= 0) && Now.Drew == 1 << NightHands.Me, "not three cards for the first player");
        int which = 1;
        string prompt = await hands.Click(They.CardSolids[which].GetComponent<Handle>());
        await hands.Until("the card", () => Now.Pick == which, 1f);
        await Watch("teller turns it", 0.8f, InRoom(0.5f, 1.35f, -2.5f));
        await Watch("teller shows it", 1.8f, InRoom(0.5f, 1.35f, -2.5f));
        await Watch("teller shows what he missed", 0.9f, InRoom(0.5f, 1.2f, -2.5f));
        VisitorCard held = (VisitorCard)Now.Held[NightHands.Me];
        string card = VisitorRules.NameOf(held);
        hands.Must((int)held == Now.Cards[which], "the wrong card is given");
        VisitorKept left = JsonUtility.FromJson<VisitorKept>(They.Keep());
        hands.Must(VisitorState.Has(left.Book.Of(Session.PersonOf(NightHands.Me)).Given, (int)held) && left.State.Evening == NightHands.State.Number - 1 && !VisitorRules.MayDraw(left.Book, Session.PersonOf(NightHands.Me), NightHands.State.Number), "whoever leaves now draws again");
        await hands.Until("her to go", () => Now.Step == VisitorStep.Leaves, 8f);
        await Watch("teller goes", 1.4f, InRoom(0.5f, 1.5f, -3.8f));
        await Ends(20f);
        hands.Must(Now.CardNight == NightHands.State.Number + 1 && Now.Held[NightHands.Me] == (int)held, "the card is not for the next night");
        hands.Must(Time.time - began < 65f, $"it took {Time.time - began:0} s");
        return $"\"{prompt}\", {card}, {Time.time - began:0} s";
    }

    static async Task<string> Photographer()
    {
        await Begin(VisitorKind.Photographer);
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        Stand(0.9f, -0.2f);
        await Watch("photographer comes", 1.6f, InRoom(0.5f, 1.4f, -4f));
        await hands.Until("him to stand", () => Now.Step == VisitorStep.Stands, 5f);
        await Watch("photographer poses", 5f, InRoom(0.5f, 1.4f, -2.8f));
        await Watch("photographer almost", 6.3f, InRoom(0.5f, 1.4f, -2.8f));
        for (int i = 0; i < 4; i++) await Watch("photographer flash " + i, 0.08f, InRoom(0.5f, 1.4f, -2.8f));
        await Ends(25f);
        hands.Must(They.Photo.Frame.gameObject.activeSelf, "no picture on the wall");
        Stand(-1.5f, -2.9f);
        await Watch("the picture", 1f, They.Photo.Frame.position);
        string file = Path.Combine(Application.persistentDataPath, $"picture {NightHands.State.GameSeed}.jpg");
        hands.Must(File.Exists(file), "the picture was not kept");
        File.Copy(file, "Temp/Shots/visitors_picture.jpg", true);
        VisitorState kept = JsonUtility.FromJson<VisitorKept>(They.Keep()).State;
        hands.Must(kept.Photos == 1 && kept.Last == VisitorKind.Photographer && kept.Evening == NightHands.State.Number, "not everything is kept");
        return "a picture";
    }

    // Then the night begins after a while, and nobody is locked in.
    static async Task<string> InTheDoor()
    {
        await Begin(VisitorKind.Nobody);
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the door", () => Now.Step == VisitorStep.Enters, 2f);
        Stand(0.5f, -4.4f, 0f);
        await hands.Until("the door to give up", () => Now.Step == VisitorStep.None, 20f);
        await hands.Until("the night", () => NightHands.State.Phase == NightPhase.Out, 3f);
        await Watch("the way is free", 0.6f, InRoom(0.5f, 1.4f, -8f));
        return $"night {NightHands.State.Number}";
    }

    static VisitorPage Page
    {
        get
        {
            string me = Session.PersonOf(NightHands.Me);
            if (They.Book.Of(me) == null) They.Book.Pages.Add(new VisitorPage { Person = me });
            return They.Book.Of(me);
        }
    }

    static void Give(VisitorCard card, int body, int night)
    {
        Array.Fill(Now.Held, -1);
        (Page.Card, Page.Night) = (body == NightHands.Me ? (int)card : -1, night);
        (Now.Held[body], Now.CardNight) = ((int)card, night);
    }

    static async Task<string> Cards()
    {
        await ToHome();
        Give(VisitorCard.Cat, NightHands.Me, NightHands.State.Number + 1);
        await ToNight();
        await hands.Wait(1f);
        hands.Must(NightHands.State.Lives[NightHands.Me] == NightRules.Lives + 1, $"{NightHands.State.Lives[NightHands.Me]} lives");
        hands.Shoot("the card of tonight");
        await hands.Frame();
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        foreach (VisitorCard card in new[] { VisitorCard.Feather, VisitorCard.Duck, VisitorCard.Fiddlers, VisitorCard.Candle, VisitorCard.Eyes })
        {
            Give(card, NightHands.Me, NightHands.State.Number);
            await hands.Wait(1f);
            hands.Must(Visitors.CardOf(NightHands.Me) == card && Visitors.Mine.StartsWith(VisitorRules.NameOf(card)), $"no {card}");
        }
        hands.Must(Visitors.Quacks(NightHands.Mine) == false, "he still quacks");
        hands.Shoot("the card beside the skill");
        await hands.Frame();
        await ToHome();
        hands.Must(Visitors.CardOf(NightHands.Me) == VisitorCard.None, "the card goes on after the night");
        return "all six";
    }

    // On somebody else: your own head only grows in a mirror.
    static async Task<string> BigHead()
    {
        int other = (NightHands.Me + 1) % Crew.Most;
        Transform head = Crew.Now.Bodies[other].GetComponentInChildren<OwnBody>(true).Gait.Walker.Head;
        Give(VisitorCard.Head, other, NightHands.State.Number + 1);
        await ToNight();
        await hands.Wait(2f);
        hands.Must(Mathf.Approximately(head.localScale.x, 2f), $"his head is {head.localScale.x:0.00}");
        Give(VisitorCard.Head, NightHands.Me, NightHands.State.Number);
        await hands.Wait(2f);
        hands.Must(head.localScale.x == 1f, "his head stays large");
        float seen = NightHands.Mine.GetComponentInChildren<OwnBody>(true).Gait.Walker.Head.localScale.x;
        hands.Must(Visitors.HeadOf(NightHands.Me) == 2f && seen <= 1f, $"your own head is {Visitors.HeadOf(NightHands.Me):0.00} in the mirror and {seen:0.00} before your own eyes");
        await ToHome();
        await hands.Wait(2f);
        hands.Must(Visitors.HeadOf(NightHands.Me) == 1f, "the head stays large after the night");
        return "2, and 1 again";
    }

    // How it is spent: TryGamble chip.
    static async Task<string> Chip()
    {
        (Page.HasChip, Page.Given, Page.Night) = (false, VisitorRules.All - (1 << (int)VisitorCard.Chip), 0);
        await Begin(VisitorKind.Teller);
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        Stand(1.1f, -0.9f);
        await hands.Until("her to stand", () => Now.Step == VisitorStep.Stands, 6f);
        await Watch("teller has one card left", 2f, InRoom(0.5f, 1.4f, -2.8f));
        await hands.Click(They.CardSolids[1].GetComponent<Handle>());
        await hands.Until("the card", () => Now.Pick == 1, 1f);
        await Watch("teller shows the chip", 2.4f, InRoom(0.5f, 1.35f, -2.5f));
        await Ends(25f);
        hands.Must(VisitorState.Has(Now.Full, NightHands.Me) && !VisitorRules.MayDraw(They.Book, Session.PersonOf(NightHands.Me), NightHands.State.Number + 1), "there are cards left");
        hands.Must(Visitors.HasChip(NightHands.Me) && JsonUtility.FromJson<VisitorKept>(They.Keep()).Book.Of(Session.PersonOf(NightHands.Me)).HasChip, "no chip");
        hands.Must(Visitors.Mine == "", "the chip is told at home");
        await ToNight();
        hands.Must(Visitors.Mine.StartsWith(VisitorRules.NameOf(VisitorCard.Chip)), $"\"{Visitors.Mine}\"");
        hands.Must(They.SpendChip(NightHands.Me) && !They.SpendChip(NightHands.Me), "it can be spent twice");
        return "one chip";
    }
}
