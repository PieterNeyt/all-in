#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only in the test build: three or four copies on one computer play two nights, see AgentScripts/night-four.sh. Number 0 is the host.
// Only what is different with more than two: walking, doors and selling are for NightTour. So everybody is put where he has to be.
// All of them do the same steps and wait for each other after every one; what a guest sees is compared with what the host sees.
public static class NightFour
{
    const float Longest = 285f, Patience = 100f, Answers = 110f, Apart = 0.6f;

    static string folder;
    static int number, count, swaps;
    static NightHands hands;
    // The body of every number.
    static int[] bodies;

    static bool IsHost => number == 0;
    static int Caught => bodies[1];
    static int Leaver => bodies[2];
    static NightState Now => NightHands.State;
    static int Home => NightHands.Home;
    static bool IsAway(int who) => !Crew.Now.IsPlaying(bodies[who]);

    // -four number count folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void Begin()
    {
        string[] words = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(words, "-four");
        if (at < 0) return;
        (number, count, folder) = (int.Parse(words[at + 1]), int.Parse(words[at + 2]), words[at + 3]);
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        Settings.Volume.Value = 0;
        // Four of them on one laptop.
        AutoQuality.IsHeld = true;
        Settings.SetLevel(0);
        (QualitySettings.vSyncCount, Application.targetFrameRate) = (0, 30);
        Screen.MoveMainWindowTo(Screen.mainWindowDisplayInfo, new Vector2Int(number % 2 * 660, number / 2 * 400));
        // One computer is one person to the host: without this every guest pushes out the one before.
        BeSomebody();
        hands = new NightHands(Path.Combine(folder, $"nightfour_{number}_"), Longest, Say);
        NightTour.Lend(IsHost ? "host" : "guest", hands);
        bool isDone = false;
        try
        {
            await Play();
            isDone = true;
        }
        catch (Exception e)
        {
            Say($"STOPPED {e.GetType().Name} {e.Message}");
            File.WriteAllText(Stopped(number), e.Message);
        }
        hands.LetGo();
        bool isRight = isDone && hands.Wrongs == 0;
        Say(isRight ? "EXE OK" : $"EXE NOT OK, {hands.Wrongs} wrong");
        Application.Quit(isRight ? 0 : 1);
    }

    // All of them share the settings of this computer, so again before every knock.
    static void BeSomebody() => PlayerPrefs.SetString("Person", $"four {number}");

    static void Say(string words)
    {
        Debug.Log($"NIGHT {words}{(words.StartsWith("OK ") || words.StartsWith("WRONG") ? $"  [{Time.realtimeSinceStartup:0} s, {1f / Time.smoothDeltaTime:0} fps]" : "")}");
        if (words.StartsWith("WRONG") || words.StartsWith("STOPPED")) Debug.Log("NIGHT STATE " + NightTour.Where());
    }

    static async Task Play()
    {
        await All("on the network", Connect, true);
        await All("everybody presses an arrow at once", Choose, true);
        await All("in the bedroom, each in a place of his own", Arrive, true);
        await Same("at the start");
        await All("the last one finds the key", FindKey, true);
        await All("side by side before him", Stare, true);
        await All("everybody hears everybody", Hear);
        await All("all of them take the same thing", Race);
        await All("each takes a thing of his own", TakeOwn);
        await All("each in another room", Spread);
        await Same("in different rooms, all with loot");
        await All("he takes one of them, the others see it", Catch, true);
        await Same("with one tied");
        await All("one leaves", Leave, true);
        await Same("without the one who left", 2);
        await All("he comes back and waits", ComeBack, true);
        await Same("with one who waits");
        await All("untied, home, and the door shut", End, true);
        await Same("between two nights");
        await All("the next night, with everybody", Next, true);
        await Same("in the next night");
        await All("all of them caught", AllCaught);
        await Same("at the end");
        await hands.Step("goodbye", async () =>
        {
            if (IsHost) await hands.Until("the guests to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            return "";
        });
    }

    // ---- Together

    static string FileOf(int whose) => Path.Combine(folder, $"nightfour_{whose}_{swaps:00}.txt");
    static string Stopped(int whose) => Path.Combine(folder, $"nightfour_{whose}_stopped.txt");

    // What everybody says, by number. Goes on when all of them are here.
    static async Task<string[]> Meet(string mine)
    {
        swaps++;
        // Whole at once, never half written.
        File.WriteAllText(FileOf(number) + ".part", mine);
        File.Move(FileOf(number) + ".part", FileOf(number));
        var said = new string[count];
        for (int who = 0; who < count; who++)
        {
            for (float t = NightHands.Clock + Answers; !File.Exists(FileOf(who)); await hands.Frame())
            {
                if (File.Exists(Stopped(who))) throw new Exception($"number {who} stopped, see there");
                if (NightHands.Clock > t) throw new TimeoutException($"number {who} does not answer any more");
            }
            said[who] = File.ReadAllText(FileOf(who));
        }
        return said;
    }

    // Needed: without it the rest says nothing.
    static async Task All(string name, Func<Task<string>> what, bool isNeeded = false)
    {
        bool isRight = await hands.Step(name, what);
        if (!isRight) hands.Shoot("wrong " + name.Replace(",", ""));
        string[] said = await Meet(isRight ? "right" : "wrong");
        if (isNeeded && Array.Exists(said, s => s != "right")) throw new Exception($"cannot go on after \"{name}\"");
    }

    // Something can just have been on its way, so they look twice.
    static Task Same(string when, int without = -1) => hands.Step($"the same {when}", async () =>
    {
        var different = new List<string>();
        for (int look = 0; look < 2; look++)
        {
            await Meet("");
            await hands.Wait(1.5f);
            string hosts = (await Meet(number == without ? "" : NightTour.Seen()))[0];
            different = number == without ? different : NightTour.Differences(hosts);
            if (!Array.Exists(await Meet($"{different.Count}"), n => n != "0")) break;
        }
        foreach (string one in different) hands.Must(false, one);
        return number == without ? "is not there" : $"{Now.Phase}, night {Now.Number}, {Bags.Now.State.Things.Count} things, tied {Now.Tied}, dead {Now.Dead}, playing {string.Join(" ", Crew.Now.Playing)}";
    });

    static void MustBeApart(float least)
    {
        IReadOnlyList<int> all = Crew.Now.Playing;
        for (int i = 0; i < all.Count; i++)
            for (int k = i + 1; k < all.Count; k++)
            {
                RoomSpot a = Crew.Now.At(all[i]), b = Crew.Now.At(all[k]);
                hands.Must(a.Room != b.Room || (a.At - b.At).magnitude > least, $"{(Speaker)all[i]} and {(Speaker)all[k]} stand {(a.At - b.At).magnitude:0.0} m apart");
            }
    }

    static void MustSeeOthers()
    {
        foreach (int body in Crew.Now.Playing)
        {
            if (body == NightHands.Me) continue;
            Player who = Crew.Now.Bodies[body];
            if (!who.gameObject.activeInHierarchy) hands.Must(false, $"{(Speaker)body} is not shown");
            else hands.Must((who.transform.position - House.Now.World(Crew.Now.At(body))).magnitude < 0.5f, $"{(Speaker)body} is shown elsewhere than he is");
        }
    }

    // ---- Before the night

    static async Task<string> Connect()
    {
        // So many copies can stand still for longer than a computer that has only one.
        Session.Open().Wire.DisconnectTimeoutMS = 60000;
        await NightTour.Knock();
        // night-four.sh starts the next one when it reads this.
        Say("on the network");
        await hands.Until("everybody", () => NetPlayer.Everybody.Count == count, Patience);
        await hands.Wait(1f);
        return $"{count} of them";
    }

    static string WhoIsWho() => string.Join(" ", NetPlayer.Everybody.OrderBy(p => p.OwnerClientId).Select(p => $"{p.OwnerClientId}:{p.Who}"));

    static async Task<string> Choose()
    {
        await Meet("");
        NetPlayer.Mine.TurnRpc(1);
        await hands.Wait(1.5f);
        string mine = WhoIsWho(), hosts = (await Meet(mine))[0];
        hands.Must(NetPlayer.Everybody.Select(p => p.Who).Distinct().Count() == count, $"two have the same body: {mine}");
        hands.Must(mine == hosts, $"{mine} here, {hosts} at the host");
        if (IsHost)
        {
            NightSave.Choose(false);
            NetWorld.Now.StartRpc();
        }
        return mine;
    }

    static async Task<string> Arrive()
    {
        if (IsHost)
        {
            Intro film = null;
            await hands.Until("the opening film", () => (film = UnityEngine.Object.FindAnyObjectByType<Intro>()) != null && !Passage.IsShut, Patience);
            film.Skip();
        }
        await hands.Until("everybody to be in", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == count, Patience);
        await hands.Wait(1.5f);
        // He only comes when he is asked, see Catch.
        Hunter.Now.enabled = false;
        bodies = Array.ConvertAll(await Meet(NightHands.Me.ToString()), int.Parse);
        hands.Must(bodies.Distinct().Count() == count, $"bodies {string.Join(" ", bodies)}");
        hands.Must(NightHands.Here == Home, $"begins in {NightHands.Name(NightHands.Here)}");
        MustBeApart(Apart);
        MustSeeOthers();
        hands.Shoot("begin");
        return $"{(Speaker)NightHands.Me}, {Bags.Now.State.Things.Count} things, the longest frame of the change took {Passage.Last.longest:0.0} s";
    }

    // ---- The first night

    static async Task<string> FindKey()
    {
        if (number == count - 1)
        {
            Night.Now.Look(Now.KeyPlace);
            await hands.Until("the right place to be open", () => NightRules.Has(Now.Searched, Now.KeyPlace), 5f);
            Night.Now.TakeKey();
        }
        await hands.Until("the key", () => Now.HasKey, 10f);
        return "";
    }

    static void SetDoor(bool isOpen)
    {
        if (IsHost) House.Now.Open(Home, Night.Now.DoorOut, isOpen);
    }

    static async Task<string> Stare()
    {
        await Meet("");
        SetDoor(true);
        await hands.Until("the stare", () => Now.Phase == NightPhase.Stare, 10f);
        await hands.Wait(1.5f);
        hands.Shoot("stare");
        hands.Must(NightHands.Here == NightRing.Hall, $"stands in {NightHands.Name(NightHands.Here)} during the stare");
        MustBeApart(Apart);
        MustSeeOthers();
        await hands.Until("the clock to run", () => Now.Phase == NightPhase.Out, 10f);
        // As in the game: he begins while everybody is still in the hall. Spread over all rooms they leave him no place.
        if (IsHost)
        {
            Hunter.Now.enabled = true;
            await hands.Until("the hunter to begin", () => Hunter.Now.State.Mood != HunterMood.Away, 3f);
            Hunter.Now.enabled = false;
        }
        await hands.Wait(0.5f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the stare");
        return "";
    }

    // All of them at once, a tone in place of a microphone. For the ears of the hunter and for the mouths; how it sounds is for people.
    static async Task<string> Hear()
    {
        var talk = NetPlayer.Mine.GetComponent<TalkNet>();
        var wave = new float[TalkCodec.Frame];
        for (int i = 0; i < wave.Length; i++) wave[i] = 0.2f * Mathf.Sin(i * Mathf.PI / 20f);
        var packet = new byte[TalkCodec.Size];
        TalkCodec.State state = default;
        var loudest = new float[Crew.Most];
        ushort sent = 0;
        await Meet("");
        float begun = NightHands.Clock;
        for (float since = 0f; since < 4f; since = NightHands.Clock - begun)
        {
            for (; sent < since * 50f; sent++)
            {
                TalkCodec.Write(wave, sent, false, ref state, packet);
                talk.Send(packet, TalkCodec.Decibels(wave, wave.Length));
            }
            foreach (int body in bodies) loudest[body] = Mathf.Max(loudest[body], Talk.Loudness((Speaker)body));
            await hands.Frame();
        }
        foreach (int body in bodies) hands.Must(loudest[body] > 0.1f, $"nothing heard of {(Speaker)body}");
        return string.Join(", ", bodies.Select(b => $"{(Speaker)b} {loudest[b]:0.0}"));
    }

    static async Task Take(int id)
    {
        int room = NightHands.Thing(id).At.Room;
        if (NightHands.Here != room) House.Now.Bring(NightHands.Inside(room));
        await hands.Wait(0.5f);
        LootThing seen = UnityEngine.Object.FindObjectsByType<LootThing>().FirstOrDefault(t => t.Id == id) ?? throw new NightHands.Trouble($"thing {id} is nowhere to be seen");
        await Meet("");
        Bags.Now.Take(seen);
        await hands.Wait(1.5f);
    }

    static List<BagThing> Loot() => Bags.Now.State.Things.Where(t => !t.IsCarried && Goods.IsLoot(t.What) && Goods.Of(t.What).Size != Size.Large && !LifeRules.WillBite(t) && t.At.Room != Home && !NightHands.IsShutIn(t)).OrderBy(t => t.Id).ToList();

    static async Task<string> Race()
    {
        int id = int.Parse((await Meet($"{Loot()[0].Id}"))[0]);
        await Take(id);
        int who = NightHands.Thing(id).Body;
        hands.Must(who >= 0, "nobody has it");
        hands.Must(NightHands.Mines.Count == (who == NightHands.Me ? 1 : 0), $"has {NightHands.Mines.Count} things himself");
        string[] all = await Meet($"{who}");
        hands.Must(all.Distinct().Count() == 1, $"it is with {string.Join(" and ", all)}");
        await hands.Wait(0.5f);
        hands.Shoot("one has it");
        return $"{(Speaker)who} was first";
    }

    static async Task<string> TakeOwn()
    {
        int id = int.Parse((await Meet($"{Loot()[number].Id}"))[number]);
        await Take(id);
        hands.Must(NightHands.Thing(id).Body == NightHands.Me, $"thing {id} is with {NightHands.Thing(id).Body}");
        foreach (int body in bodies) hands.Must(Bags.Now.State.Things.Exists(t => t.Body == body), $"{(Speaker)body} has nothing");
        return "";
    }

    static async Task<string> Spread()
    {
        int[] rooms = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && r != Home && (r == NightRing.Hall || House.Now.Way(NightRing.Hall, r).Count > 0)).ToArray();
        House.Now.Bring(NightHands.Inside(rooms[number % rooms.Length]));
        await Meet("");
        await hands.Wait(1.5f);
        for (int who = 0; who < count; who++)
        {
            int room = Crew.Now.At(bodies[who]).Room;
            hands.Must(room == rooms[who % rooms.Length], $"{(Speaker)bodies[who]} is in {NightHands.Name(room)} and not in {NightHands.Name(rooms[who % rooms.Length])}");
        }
        return $"{NightHands.Name(NightHands.Here)}, {rooms.Length} rooms are open";
    }

    // As NightTour does it: he is put beside him, and from there on everything is the game.
    static async Task<string> Catch()
    {
        Hunter.Now.enabled = true;
        await Meet("");
        if (IsHost)
        {
            Hunter.Now.State.At = NightTour.Beside(Crew.Now.At(Caught));
            NightTour.Grab(Caught);
        }
        await hands.Until("him with the first guest", () => Hunter.Now.State.Mood == HunterMood.Drags && Hunter.Now.State.Prey == Caught, 10f);
        await hands.Until("the ropes", () => Night.Now.IsTied(Caught), 40f);
        // In the first test with two the host saw him arrive only after more than 1.5 s.
        float tied = NightHands.Clock;
        int hook = NightTied.Now.HookOf(Caught).Room;
        await hands.Until("him in the room of his hook", () => Crew.Now.At(Caught).Room == hook, 6f);
        float late = NightHands.Clock - tied;
        await hands.Wait(1f);
        hands.Shoot("tied");
        hands.Must(!Bags.Now.State.Things.Exists(t => t.Body == Caught), "what he had did not fall");
        hands.Must(Now.Tied == 1 << Caught, $"tied {Now.Tied}");
        hands.Must(NightHands.Mine.IsTied == (number == 1), number == 1 ? "he is not tied" : "he is tied as well");
        if (IsHost) NightTour.Rules.GoAway();
        await hands.Until("him going away", () => Hunter.Now.State.Mood == HunterMood.Away, 10f);
        await hands.Wait(0.5f);
        Hunter.Now.enabled = false;
        hands.Must(hook != Home && hook != NightRing.Hall && hook != NightRing.Ritual, $"he hangs in {NightHands.Name(hook)}");
        return $"{(Speaker)Caught} in {NightHands.Name(hook)}, seen there {late:0.0} s after the ropes, {Now.Left:0} s left";
    }

    static async Task<string> Leave()
    {
        int[] his = Bags.Now.State.Things.Where(t => t.Body == Leaver).Select(t => t.Id).ToArray();
        await Meet("");
        if (number == 2)
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
            hands.Must(Session.Now.Problem == "", $"the menu says \"{Session.Now.Problem}\"");
            return $"left with {his.Length} things";
        }
        await hands.Until("him leaving", () => Crew.Now.Playing.Count == count - 1 && NetPlayer.Everybody.Count == count - 1, 40f);
        await hands.Wait(1f);
        hands.Must(his.Length > 0 && his.All(id => !NightHands.Thing(id).IsCarried), $"of his {his.Length} things not all fell");
        hands.Must(!Crew.Now.Bodies[Leaver].gameObject.activeSelf, "his body is still there");
        hands.Must(Now.Phase == NightPhase.Out && Now.Tied == 1 << Caught, $"{Now.Phase}, tied {Now.Tied}");
        return $"{(Speaker)Leaver}";
    }

    static async Task<string> ComeBack()
    {
        if (number == 2)
        {
            BeSomebody();
            await NightTour.Knock();
            await hands.Until("the castle", () => SceneManager.GetActiveScene().name == NightSave.Scene && Crew.Now != null && !Passage.IsShut, 60f);
            Hunter.Now.enabled = false;
            await hands.Until("the night of the host", () => Now.Phase == NightPhase.Out && Bags.Now.State.Things.Count > 0, 10f);
        }
        await hands.Until("him in the castle", () => NetPlayer.Everybody.Count == count && NetPlayer.Everybody.TrueForAll(p => p.Stands == NightSave.Scene), 60f);
        await hands.Wait(1f);
        hands.Must(NetPlayer.Of((Speaker)Leaver) != null, $"he does not have {(Speaker)Leaver} again: {WhoIsWho()}");
        hands.Must(Crew.Now.Playing.Count == count - 1 && IsAway(2), $"playing {string.Join(" ", Crew.Now.Playing)}");
        hands.Must(Crew.Now.IsIn == (number != 2), "the wrong one waits");
        return "";
    }

    static async Task<string> End()
    {
        // With three the last guest is the one who waits, and the host does not listen to him.
        if (number == (count == Crew.Most ? 3 : 0)) Night.Now.AskUntie(Caught);
        await hands.Until("the ropes coming off", () => Now.Tied == 0, 10f);
        await hands.Wait(0.5f);
        if (number != 2) House.Now.Bring(NightHands.Inside(Home));
        await Meet("");
        await hands.Wait(0.5f);
        SetDoor(false);
        await hands.Until("the end of the night", () => Now.Phase == NightPhase.Home, 25f);
        await hands.Until("everybody to play", () => NightHands.IsPlaying && Crew.Now.Playing.Count == count, 10f);
        await hands.Wait(1f);
        hands.Must(NightHands.Mine.HasControl && NightHands.Here == Home, $"in {NightHands.Name(NightHands.Here)}, control {NightHands.Mine.HasControl}");
        MustSeeOthers();
        hands.Shoot("home");
        return $"night {Now.Number} over";
    }

    // ---- The next one

    static async Task<string> Next()
    {
        await Meet("");
        SetDoor(true);
        await hands.Until("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
        hands.Must(Now.Number == 2, $"night {Now.Number}");
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(1f);
        hands.Must(Loot().Count > 0, "there is no new loot");
        hands.Must(Crew.Now.Playing.Count == count, $"{Crew.Now.Playing.Count} play");
        return $"{Loot().Count} pieces in sight";
    }

    static async Task<string> AllCaught()
    {
        await Meet("");
        // Night.Tie is what the hunter calls when nobody came to help. The host is the last.
        for (int who = count - 1; who >= 0; who--)
        {
            if (IsHost) Night.Now.Tie(bodies[who]);
            if (who > 0) await hands.Until($"number {who} to be tied", () => Night.Now.IsTied(bodies[who]), 5f);
            await hands.Wait(1f);
            if (who == 1) hands.Shoot("all but one tied");
        }
        await hands.Until("the last one to be tied", () => Night.Now.IsTied(bodies[0]), 5f);
        await hands.Wait(3f);
        hands.Must(Now.Phase == NightPhase.Out, $"{Now.Phase} with everybody tied: the night has to go on");
        await hands.PullLoose();
        await hands.Until("everybody to be loose", () => Now.Tied == 0, 20f);
        await hands.Until("him to stand on his feet", () => NightHands.Mine.HasControl && !NightHands.Mine.IsTied, 6f);
        House.Now.Bring(NightHands.Inside(Home));
        if (IsHost) House.Now.Open(Home, Night.Now.DoorOut, false);
        await hands.Until("the night to be over", () => Now.Phase == NightPhase.Home, 8f);
        await hands.Wait(1.5f);
        hands.Must(NightHands.Here == Home, $"the night is over and he stands in {NightHands.Name(NightHands.Here)}");
        hands.Must(Now.Tied == 0 && !NightHands.Mine.IsTied && NightHands.Mine.HasControl, "he cannot walk after the night");
        MustBeApart(0.3f);
        return $"night {Now.Number} over";
    }
}
#endif
