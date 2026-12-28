using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The whole end alone, castle after castle, each a new game by AGAIN on the last sheet; the last one goes back to the menu.
//   bash AgentScripts/trial.sh Night TryEnd "TryEnd.Run" "[1, 20, 1500]" 1510     told in Temp/Shots/end_solo.txt, pictures end_*
//   bash AgentScripts/trial.sh Night TryEnd "TryEnd.Look" "[3, 280]" 290          what is seen from the porch, pictures porch_*
public static class TryEnd
{
    const string Backup = "Night kept before the trial";
    static NightHands hands;
    static GreatDoor Door => GreatDoor.Now;
    static Vector3 AtDoor => House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(Door.transform.position);
    static Vector3 Mine => Door.transform.InverseTransformPoint(NightHands.Mine.transform.position);

    public static Task<string> Run(int from, int to, float seconds) => Safe("end", seconds, async () =>
    {
        for (int seed = from; seed <= to; seed++)
        {
            int now = seed;
            await hands.Step($"castle {seed}", () => One(now, now == to));
            if (seed < to && Door.State.IsOver) continue;
            if (seed == to) break;
            // Stuck: a new game all the same, so that the next castle is tried.
            hands.Shoot($"stuck {seed}");
            NightSave.Choose(false);
            Session.Go(NightSave.Scene);
            await hands.Until("the cover", () => Passage.IsShut, 10f);
        }
    });

    static async Task<string> Safe(string name, float seconds, Func<Task> what)
    {
        Directory.CreateDirectory("Temp/Shots");
        string log = $"Temp/Shots/{name}_solo.txt", key = (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
        File.WriteAllText(log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(key, ""));
        PlayerPrefs.Save();
        hands = new NightHands($"Temp/Shots/{name}_", seconds, line => File.AppendAllText(log, line + "\n"));
        try { await what(); }
        catch (Exception e) { File.AppendAllText(log, $"STOPPED {e.GetType().Name}: {e.Message}\n"); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        return $"{hands.Wrongs} wrong";
    }

    static async Task Begin(int seed)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
        await hands.Wait(1f);
        hands.Must(!Door.State.IsOpen && !Door.State.IsOver && NightHands.State.Number <= 1, $"not a new game: open {Door.State.IsOpen}, night {NightHands.State.Number}");
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        NightHands.State.Order = House.Now.Deal((uint)seed * 7919u, NightHands.State.Opened);
        await hands.Wait(0.3f);
    }

    static async Task Out()
    {
        Night.Now.Look(NightHands.State.KeyPlace);
        Night.Now.TakeKey();
        await hands.Until("the key", () => NightHands.State.HasKey, 2f);
        await hands.Wait(0.3f);
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 30f);
        await hands.Wait(0.3f);
    }

    static RoomSpot In(float aside, float far) => NightHands.FreeAt(NightRing.Hall, AtDoor + new Vector3(aside, 0f, far));

    static async Task Light()
    {
        House.Now.Bring(In(0f, 1.8f));
        await hands.Wait(0.4f);
        int slot = NightHands.Mines.Find(t => t.What == Good.Dynamite).Slot;
        if (Bags.Now.State.Chosen[NightHands.Me] != slot) await hands.Push(Do.Slot1 + slot);
        await hands.Until("the dynamite in his hand", () => Bags.Now.Held(NightHands.Me) == Good.Dynamite, 2f);
        await hands.Says(Door);
        await hands.Push(Do.Use);
        await hands.Until("the fuse", () => Door.State.Left >= 0f, 1.5f);
    }

    static async Task<string> One(int seed, bool isLast)
    {
        await Begin(seed);
        string how = "";
        if (seed % 5 == 1)
        {
            Shop.Now.State.Parts = 0;
            Night.Now.Earn(100);
            if (Shop.Now.IsHere)
            {
                Shop.Now.Buy(Good.Dynamite);
                await hands.Wait(0.5f);
                hands.Must(!Bags.Now.Has(NightHands.Me, Good.Dynamite), "sold without his parts");
                Shop.Now.State.Parts = (1 << GeraldGrowth.All) - 1;
                await hands.Wait(2.2f);
                Shop.Now.Buy(Good.Dynamite);
                await hands.Until("the dynamite that he bought", () => Bags.Now.Has(NightHands.Me, Good.Dynamite), 2f);
                how = $"bought, {NightHands.State.Money} coins left";
            }
        }
        if (!Bags.Now.Has(NightHands.Me, Good.Dynamite)) (how, _) = ("given", Bags.Now.Give(NightHands.Me, Good.Dynamite));
        await Out();
        bool isHunted = seed % 4 == 3;
        Hunter.Now.enabled = isHunted;
        if (isHunted) Hunter.Now.Daze(9f);
        await Light();

        int port = seed % 3 == 1 ? NightRing.FrontLeft : seed % 3 == 2 ? NightRing.FrontRight : -1;
        int beside = port < 0 || isHunted ? NightRing.Stone : House.Now.Behind(NightRing.Hall, port, out _);
        if (beside != NightRing.Stone)
        {
            await hands.Through(NightRing.Hall, port);
            how += $", from {NightHands.Name(beside)}";
        }
        else await hands.WalkTo(In(0f, 6f), 0.5f);
        await hands.Until("the bang", () => Door.State.IsOpen, 7f);
        float bang = Time.time;
        await hands.Wait(isHunted ? 0.4f : 1.2f);
        if (seed % 4 == 2)
        {
            Good large = seed % 8 == 2 ? Good.GoldChair : Good.GoldClock;
            hands.Must(Bags.Now.Give(NightHands.Me, large), "nothing large in his arms");
            how += $", with {large}";
            await hands.Wait(0.4f);
        }
        if (beside != NightRing.Stone)
        {
            House.Now.Behind(NightRing.Hall, port, out int own);
            await hands.Through(beside, own);
        }
        hands.Must(!Door.State.IsOver, "it was over before he was out");
        float aside = (seed % 3 - 1) * 1.2f;
        bool isIn = await hands.Straight(House.Now.World(new RoomSpot(NightRing.Hall, AtDoor + new Vector3(aside, 0f, 1.5f))), 0.4f);
        if (seed == 1 || seed == 2) hands.Shoot($"door {seed}");
        bool isOut = false;
        // The control goes the moment that he is out.
        try { isOut = await hands.Straight(Door.transform.TransformPoint(aside, 0f, -2.2f), 0.3f); }
        catch (NightHands.Trouble) when (Door.State.IsOver) { isOut = true; }
        await hands.Wait(0.2f);
        string stood = $"in {NightHands.Name(NightHands.Here)} at {Mine:0.0} of the door, {Time.time - bang:0.0} s after the bang";
        if (!Door.State.IsOver) throw new NightHands.Trouble($"NOT OUT: {stood}, before the door {isIn}, on the porch {isOut}, control {NightHands.Mine.HasControl}, he {Hunter.Now.State.Mood} after {Hunter.Now.State.Prey}, {how}, order {string.Join(" ", NightHands.State.Order)}");
        hands.Must(Door.State.There == 1 && Door.State.Out == 1, $"there {Door.State.There}, out {Door.State.Out}");
        await hands.Wait(1.5f);
        if (seed <= 3) hands.Shoot($"last picture {seed}");
        await hands.Until("the sheet", () => Button("AGAIN") != null, 6f);
        await hands.Wait(0.5f);
        hands.Shoot($"sheet {seed}");
        string sheet = string.Join(" / ", UnityEngine.Object.FindAnyObjectByType<EndPage>().GetComponentsInChildren<Text>().Select(t => t.text));
        hands.Must(sheet.Contains("YOU GOT OUT"), "the sheet does not say that he got out");
        hands.Must(!NightSave.Has, "the finished game is still kept");
        hands.Must(Cursor.visible, "no cursor on the sheet");
        await hands.Wait(0.3f);
        Button(isLast ? "MAIN MENU" : "AGAIN").Used();
        if (isLast)
        {
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 40f);
            await hands.Wait(1f);
            hands.Shoot("menu");
        }
        else await hands.Until("the cover", () => Passage.IsShut, 10f);
        return $"out {stood}, {how}; {sheet}";
    }

    static PaperButton Button(string words) => UnityEngine.Object.FindObjectsByType<PaperButton>().FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == words);

    // From everywhere on the porch, with the doors beside it shut and open. The end itself is held back.
    public static Task<string> Look(int castles, float seconds) => Safe("porch", seconds, async () =>
    {
        await Begin(1);
        await Out();
        Hunter.Now.enabled = false;
        House.Now.Bring(In(0f, 5f));
        await hands.Wait(0.3f);
        Door.State.IsOpen = true;
        await hands.Wait(4f);
        Door.enabled = false;
        for (int castle = 1; castle <= castles; castle++)
            foreach (bool isOpen in new[] { false, true })
            {
                int now = castle;
                await hands.Step($"castle {castle}, doors {(isOpen ? "open" : "shut")}", async () =>
                {
                    NightHands.State.Order = House.Now.Deal((uint)now * 7919u, NightHands.State.Opened);
                    House.Now.Bring(In(0f, 3f));
                    foreach (int port in new[] { NightRing.FrontLeft, NightRing.FrontRight })
                        if (House.Now.Behind(NightRing.Hall, port, out _) != NightRing.Stone) House.Now.Open(NightRing.Hall, port, isOpen);
                    await hands.Wait(1.2f);
                    Door.PorchSolid.SetActive(true);
                    string beside = string.Join(", ", new[] { NightRing.FrontLeft, NightRing.FrontRight }.Select(p => $"{NightRing.PortName(0, p)} {(House.Now.Behind(0, p, out _) is int r && r >= 0 ? NightHands.Name(r) : "stone")} {Door.transform.InverseTransformPoint(House.Now.World(House.Now.PortOf(0, p))):0.0}"));
                    foreach ((float x, float z) in new[] { (0f, -2.4f), (-1.7f, -0.9f), (1.7f, -0.9f), (-1.7f, -3.2f), (1.7f, -3.2f) })
                    {
                        await hands.Straight(Door.transform.TransformPoint(x * 0.5f, 0f, 0.8f), 0.3f);
                        await hands.Straight(Door.transform.TransformPoint(x * 0.5f, 0f, -1.6f), 0.3f);
                        bool isThere = await hands.Straight(Door.transform.TransformPoint(x, 0f, z), 0.35f);
                        hands.Must(isThere && NightHands.Here == NightRing.Hall, $"at {x} {z}: stopped at {Mine:0.0} in {NightHands.Name(NightHands.Here)}");
                        string[] others = Physics.OverlapBox(Door.transform.TransformPoint(0f, 1.6f, -1.9f), new Vector3(2.9f, 1.6f, 1.9f)).Select(c => c.GetComponentInParent<Room>()).Where(r => r != null && r != House.Now.Rooms[NightRing.Hall]).Select(r => r.Name).Distinct().ToArray();
                        hands.Must(others.Length == 0, $"on the porch stand solids of {string.Join(", ", others)}");
                        foreach (float turn in x == 0f ? new[] { 0f, 60f, -60f, 180f } : new[] { 0f, x < 0f ? 35f : -35f, x < 0f ? -80f : 80f })
                        {
                            NightHands.LookAt(NightHands.Mine.Eye.position + Door.transform.rotation * Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 5f);
                            await hands.Wait(0.12f);
                            hands.Shoot($"c{now} {(isOpen ? "open" : "shut")} x{x * 10f:0} z{z * 10f:0} t{turn:0}");
                            await hands.Wait(0.1f);
                        }
                    }
                    return beside + $", shown {string.Join(" ", House.Now.Rooms.Where(r => r != null && r.IsShown).Select(r => r.Name))}";
                });
            }
        Door.enabled = true;
    });
}
