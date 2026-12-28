using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Two games, only for what breaks them: errors in the log and things that cannot be done. Nothing about balance or looks. AgentScripts/break.sh runs them.
// Run goes from NEW GAME to CONTINUE, from the scene Menu. Death is about dying and coming back, from the scene Night.
public static class TryBreak
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    // ---- What others are still changing: only here

    // A part of himself goes to him with a question of its own.
    static bool IsPart(Good good) => Goods.IsPart(good);
    static MethodInfo GivesPart => typeof(Shop).GetMethod("GivePart");
    static void HandOver(BagThing thing)
    {
        if (IsPart(thing.What) && GivesPart != null) GivesPart.Invoke(Shop.Now, new object[] { thing.Id });
        else Shop.Now.Sell(thing.Id);
    }
    static int Photos(int body) => Skills.Now.State.Flashes[body];
    static int Honks => Skills.Now.State.Honks;
    static bool IsInSack(Good good) => Bags.Now.InSack == good;
    const Do Ability = Do.Skill;
    // From the grip to the hook: the scare, the minion and the ride. And the longest last blow.
    const float ToTheHook = 25f, BlowWithin = 12f, FilmWithin = 15f;
    const int Friend = (int)Speaker.Nerd;

    // ---- One step

    // The same Backup as the other trials: whichever comes next gives the game of the player back.
    const string Log = "Temp/Shots/break.txt", Backup = "Night kept before the trial", Pictures = "Temp/Shots/break_", TimeIsUp = "the time of the whole trial is over";
    const float Forever = 1e6f;

    static readonly HashSet<string> told = new HashSet<string>();
    static float begun, end;
    static int steps, wrongs;
    static bool hasFriend;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static HunterState Him => Hunter.Now.State;
    static int Home => NightHands.Home;
    static bool IsInCastle => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying;
    static float Now => Time.realtimeSinceStartup;

    static void Tell(string line) => File.AppendAllText(Log, $"{Now - begun,5:0} s  {line}\n");

    // Every step has hands of its own, so that its own time can run out and the next one still begins.
    static async Task Step(string name, float seconds, Func<NightHands, Task<string>> what)
    {
        steps++;
        float left = Mathf.Min(seconds, end - Now);
        if (left < 1f)
        {
            wrongs++;
            Tell($"NOT OK  {name}: no time left for it");
            return;
        }
        if (IsInCastle && State.Phase == NightPhase.Out) State.Left = Night.Length;
        var hands = new NightHands($"{Pictures}{steps:00}_", left, line => Tell(line.Replace("WRONG ", "NOT OK  ").Replace("OK    ", "OK      ").Replace(TimeIsUp, $"not done in {left:0} s")));
        try { await hands.Step(name, () => what(hands)); }
        catch (TimeoutException) { }
        if (hands.Wrongs > 0)
        {
            wrongs++;
            hands.Shoot("wrong");
        }
        hands.LetGo();
    }

    // So that what comes next can still be tried.
    static async Task Need(string what, Func<bool> isSo, Action make, float seconds)
    {
        if (isSo()) return;
        Tell($"        set right by the trial: {what}");
        try { make(); }
        catch (Exception e) { Tell($"        that did not work: {e.Message}"); }
        for (float t = Mathf.Min(Now + seconds, end); !isSo() && Now < t;) await Task.Yield();
    }

    static async Task Pass(Func<bool> isSo, float seconds)
    {
        for (float t = Now + seconds; !isSo() && Now < t;) await Task.Yield();
    }

    // Every different error once, with where it came from; the hands only tell its first line.
    static void Listen(string words, string stack, LogType type)
    {
        if (type is LogType.Log or LogType.Warning || !told.Add(words + stack)) return;
        Tell($"ERROR   {words.Split('\n')[0]}\n" + string.Join("\n", stack.Split('\n').Where(l => l != "").Take(6).Select(l => "            " + l)));
    }

    public static Task<string> Run(float seconds) => Play(seconds, Everything);
    public static Task<string> Death(float seconds) => Play(seconds, DyingAndBack);

    static async Task<string> Play(float seconds, Func<Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        (begun, end, steps, wrongs, hasFriend) = (Now, Now + seconds, 0, 0, false);
        told.Clear();
        KeepSave();
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        Application.runInBackground = true;
        Application.logMessageReceived += Listen;
        try { await play(); }
        catch (Exception e)
        {
            wrongs++;
            Tell("NOT OK  STOPPED, the rest was not tried: " + e);
        }
        finally
        {
            hasFriend = false;
            Application.logMessageReceived -= Listen;
            AudioListener.volume = loud;
            GiveSaveBack();
        }
        Tell(wrongs == 0 && told.Count == 0 ? $"BREAK OK: {steps} steps, no errors" : $"BREAK NOT OK: {wrongs} of {steps} steps, {told.Count} different errors");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Everything()
    {
        await Step("new game, to waking up", 80f, NewGame);
        await Need("the castle", () => IsInCastle && Mine.HasControl, () => Load(false), 50f);
        if (!IsInCastle) throw new Exception("the castle did not come");
        await Step("find the key", 30f, FindKey);
        await Need("the key", () => State.HasKey, () => State.HasKey = true, 1f);
        await Step("open the door, and the stare", 25f, OpenDoor);
        await Need("the night", () => State.Phase == NightPhase.Out, () => House.Now.Open(Home, Night.Now.DoorOut, true), 15f);
        await Need("the control", () => Mine.HasControl, () => Mine.HasControl = true, 1f);

        await Step("ability of the Driver: the car honks", 12f, Honk);
        await Step("ability of the Tourist: the photo", 12f, Photo);
        await Step("ability of the Bro: something heavy in the bag", 12f, Stow);
        await Step("ability of the Nerd: a fourth slot", 12f, FourSlots);
        Become(Speaker.Driver);

        await Step("midnight", 30f, Midnight);
        await Step("back home after midnight, and the door shut", 30f, ComeHome);
        await BeHome();
        await Step("every kind of loot: take, put down, sell", 110f, EveryLoot);

        await Step("the next night", 15f, NextNight);
        await Need("another night", () => State.Phase == NightPhase.Out, () => House.Now.Open(Home, Night.Now.DoorOut, true), 5f);
        await Step("caught", 40f, Caught);
        await Step("to a hook", ToTheHook + 3f, ToHook);
        await Need("tied", () => Night.Now.IsTied(Me), () => Night.Now.Tie(Me), 3f);
        await Step("a friend gets him down", 14f, GetDown);
        await Need("loose", () => !Night.Now.IsTied(Me), () => Night.Now.Untie(Me), 5f);
        await Step("home with the door shut, and kept", 20f, EndNight);
        await BeHome();

        await Step("to the menu and CONTINUE", 75f, GoOn);
        await Need("the castle", () => IsInCastle && Mine.HasControl, () => Load(true), 50f);
        if (!IsInCastle) throw new Exception("the castle did not come back");
        await Step("the night after CONTINUE", 15f, NextNight);
        await Step("nothing more in the log", 3f, Quiet);
    }

    static async Task<string> Quiet(NightHands hands)
    {
        await hands.Wait(1f);
        return "";
    }

    static async Task DyingAndBack()
    {
        await Pass(() => IsInCastle && Mine.HasControl, 40f);
        if (!IsInCastle) throw new Exception("the castle did not come");
        State.HasKey = true;
        await Step("open the door, and the stare", 25f, OpenDoor);
        await Need("the night", () => State.Phase == NightPhase.Out, () => House.Now.Open(Home, Night.Now.DoorOut, true), 15f);
        await Step("a friend is caught for the last time", BlowWithin + 6f, FriendDies);
        await Need("the friend dead", () => Night.Now.IsDead(Friend), () => Night.Now.Die(Friend, Crew.Now.At(Friend)), 2f);
        await Step("home without him, and the door shut", 30f, ComeHome);
        await Need("at home with the door shut", () => State.Phase == NightPhase.Home, () =>
        {
            State.WentOut = true;
            House.Now.Bring(NightHands.Inside(Home));
            House.Now.Open(Home, Night.Now.DoorOut, false);
        }, 5f);
        await Step("a Soul wick for all they have", 6f, BuyWick);
        await Need("a Soul wick", () => Bags.Now.Has(Me, Good.SoulWick), () => Bags.Now.Give(Me, Good.SoulWick), 1f);
        await Step("the next night", 15f, NextNight);
        await Need("another night", () => State.Phase == NightPhase.Out, () => House.Now.Open(Home, Night.Now.DoorOut, true), 5f);
        await Step("his body down to the circle", 40f, CarryBody);
        await Step("the brew", 40f, Brew);
        await Need("the brew", () => Bags.Now.Has(Me, Good.Brew), () => Bags.Now.Give(Me, Good.Brew), 1f);
        await Step("the ritual", 40f, ReviveFriend);
        await Need("the friend alive", () => !Night.Now.IsDead(Friend), () =>
        {
            if (BodyOf(Friend) is BagThing body) Bags.Now.Remove(body);
            Night.Now.Revive(Friend);
        }, 2f);
        await Step("over the platform once more, and up to the hall", 30f, LeaveCellar);
        await Step("one o'clock, and he is outside", 35f, OneOClock);
        if (!Night.Now.IsDead(Me)) await BeHome();

        await Step("to the menu and CONTINUE, dead", 75f, GoOn);
        await Need("the castle", () => IsInCastle && Mine.HasControl, () => Load(true), 50f);
        if (!IsInCastle) throw new Exception("the castle did not come back");
        await Step("alone he is alive again", 5f, AliveAgain);
        await Step("the night after CONTINUE", 15f, NextNight);
        await Step("alone on a hook", 45f, HangsAlone);
        await BeHome();
        await Step("one more night", 15f, NextNight);
        await Step("nobody is left", BlowWithin + 12f, NobodyLeft);
        await BeHome();
        await Step("nothing more in the log", 3f, Quiet);
    }

    static void Load(bool goOn)
    {
        NightSave.Choose(goOn);
        SceneManager.LoadScene(NightSave.Scene);
    }

    static async Task BeHome()
    {
        hasFriend = false;
        await Need("at home with the door shut", () => State.Phase == NightPhase.Home, () =>
        {
            if (Night.Now.IsTied(Me)) Night.Now.Untie(Me);
            State.WentOut = true;
            House.Now.Bring(NightHands.Inside(Home));
            House.Now.Open(Home, Night.Now.DoorOut, false);
        }, 5f);
        await Need("the control", () => Mine.HasControl, () => Mine.HasControl = true, 1f);
    }

    // ---- The game that the player kept himself stays his

    static string SaveKey => (string)(typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("NightSave has no Key any more: change TryBreak.")).GetRawConstantValue();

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

    // ---- The menu

    static async Task Click(NightHands hands, Choice what)
    {
        Menu menu = null;
        await hands.Until("the menu", () => (menu = Object.FindAnyObjectByType<Menu>()) != null && !Passage.IsUnderWay, 40f);
        await hands.Wait(1f);
        MenuPlank plank = menu.Planks.First(p => p.What == what);
        if (!plank.gameObject.activeSelf) throw new NightHands.Trouble($"there is no {what} in the menu");
        // Private: what the menu does with the board that is clicked.
        (typeof(Menu).GetMethod("Use", Hidden) ?? throw new Exception("Menu has no Use any more: change TryBreak.")).Invoke(menu, new object[] { plank });
    }

    static async Task<string> NewGame(NightHands hands)
    {
        await Click(hands, Choice.Play);
        Intro intro = null;
        await hands.Until("the film", () => (intro = Object.FindAnyObjectByType<Intro>()) != null && intro.Film.isPlaying && intro.Film.frame > 10, 30f);
        intro.Skip();
        await hands.Until("the castle", () => IsInCastle, 45f);
        await hands.Until("the player to get up", () => Mine.HasControl, 15f);
        await hands.Wait(0.5f);
        hands.Must(State.Phase == NightPhase.Locked && !State.HasKey && State.Number == 1 && State.Money == 0, $"not a new game: {State.Phase}, night {State.Number}, {State.Money} coins");
        hands.Must(NightHands.Here == Home, $"he begins in {NightHands.Name(NightHands.Here)}");
        return "film skipped, awake";
    }

    static async Task<string> GoOn(NightHands hands)
    {
        (int number, int money, int things) = (State.Number, State.Money, Kept());
        Session.Home();
        await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu, 40f);
        await Click(hands, Choice.Continue);
        await hands.Until("the castle", () => IsInCastle, 45f);
        await hands.Until("the player to get up", () => Mine.HasControl, 15f);
        await hands.Wait(1f);
        hands.Must(State.Phase == NightPhase.Home && NightHands.Here == Home, $"{State.Phase} in {NightHands.Name(NightHands.Here)}");
        hands.Must(State.Number == number && State.Money == money, $"night {State.Number} with {State.Money} coins instead of night {number} with {money}");
        hands.Must(Kept() == things, $"{Kept()} things at home instead of {things}");
        return $"night {number}, {money} coins, {things} things at home";
    }

    static int Kept() => Bags.Now.State.Things.Count(t => (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Home);

    // ---- The first night

    static async Task<string> FindKey(NightHands hands)
    {
        var key = Object.FindAnyObjectByType<NightKey>();
        KeySpot spot = key.Spots.First(s => s.Number == State.KeyPlace);
        await hands.Click(spot);
        await hands.Until("the place to open", () => NightRules.Has(State.Searched, spot.Number), 2f);
        await hands.Wait(0.8f);
        await hands.Click(key);
        await hands.Until("the key", () => State.HasKey, 2f);
        return $"in place {spot.Number}, {spot.name}";
    }

    static async Task<string> OpenDoor(NightHands hands)
    {
        await hands.ClickDoor(Home, Night.Now.DoorOut);
        await hands.Until("the stare", () => State.Phase == NightPhase.Stare, 4f);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 13f);
        await hands.Until("the control", () => Mine.HasControl, 2f);
        await hands.Until("the hunter to be there", () => Him.Mood != HunterMood.Away, 5f);
        Hunter.Now.Daze(Forever);
        return $"in {NightHands.Name(NightHands.Here)}, he is in {NightHands.Name(Him.At.Room)}";
    }

    // ---- Somebody else on this computer

    static List<int> Playing => (List<int>)(typeof(Crew).GetField("playing", Hidden) ?? throw new Exception("Crew has no playing any more: change TryBreak.")).GetValue(Crew.Now);

    // What Crew.Awake does for whoever plays alone, in the place where the one before him stands. The others are drawn away by Crew itself.
    static void Become(Speaker who)
    {
        int before = Me, now = (int)who;
        if (before == now) return;
        Bags.Now.DropAll(before);
        Player old = Mine;
        Vector3 place = old.transform.position;
        float turn = old.transform.eulerAngles.y;
        old.HasControl = false;
        old.gameObject.SetActive(false);
        typeof(Crew).GetProperty("Me").GetSetMethod(true).Invoke(Crew.Now, new object[] { now });
        Playing.Remove(before);
        Playing.Add(now);
        Mine.gameObject.SetActive(true);
        Mine.Place(place, turn, 0f);
        Crew.Now.View.transform.SetParent(Mine.Eye, false);
        Crew.Now.View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Mine.HasControl = true;
    }

    static RoomSpot friendAt;

    // Somebody else, or the night is over as soon as the only one is tied. He stands at friendAt, or below his hook.
    static async void KeepFriend(RoomSpot place)
    {
        // He has no NetPlayer, so no name.
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        (hasFriend, friendAt) = (true, place);
        Playing.Add(Friend);
        while (hasFriend && Crew.Now != null)
        {
            RoomSpot at = Night.Now.IsTied(Friend) ? NightTied.Now.SpotOf(Friend) : friendAt;
            Crew.Now.Hear(990 + Friend, Friend, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
            await Task.Yield();
        }
        if (Crew.Now != null) Playing.Remove(Friend);
    }

    // ---- What each of the four can

    static async Task<string> Honk(NightHands hands)
    {
        Become(Speaker.Driver);
        Hunter.Now.Daze(0f);
        await hands.Frame();
        int before = Honks;
        await hands.Push(Ability);
        await hands.Wait(0.5f);
        HunterMood mood = Him.Mood;
        Hunter.Now.Daze(Forever);
        hands.Must(Honks == before + 1, $"it did not honk; he {mood} in {NightHands.Name(Him.At.Room)}");
        hands.Must(Skills.Now.Left(Me) == SkillRules.Most(Me) - 1, $"{Skills.Now.Left(Me)} left");
        return $"he {mood}";
    }

    static async Task<string> Photo(NightHands hands)
    {
        Become(Speaker.Tourist);
        await hands.Wait(1f);
        int before = Photos(Me);
        Him.Dazed = 1f;
        Him.At = InSight(4f);
        NightHands.LookAt(House.Now.World(Him.At) + Vector3.up * 1.7f);
        await hands.Frame();
        await hands.Push(Ability);
        await hands.Wait(0.2f);
        float dazed = Him.Dazed;
        Hunter.Now.Daze(Forever);
        hands.Must(Photos(Me) == before + 1, "no photo was taken");
        hands.Must(dazed > 0f && dazed <= SkillRules.FlashDazes, $"he was not blinded: {dazed:0.0} s");
        return $"blind for {dazed:0.0} s, {Skills.Now.Left(Me)} photos left";
    }

    // Free floor about so far away, with nothing before his head.
    static RoomSpot InSight(float far)
    {
        RoomSpot me = NightHands.At;
        for (; far >= 1.5f; far -= 0.5f)
            for (int i = 0; i < 16; i++)
            {
                Vector3 place = me.At + Quaternion.Euler(0f, me.Turn + i * 22.5f, 0f) * Vector3.forward * far;
                if (!House.Now.Ground(me.Room).Stands(place, 0.5f, out Vector3 floor)) continue;
                var spot = new RoomSpot(me.Room, floor, me.Turn + i * 22.5f + 180f);
                Vector3 way = House.Now.World(spot) + Vector3.up * 1.7f - Mine.Eye.position;
                if (!Bags.Hits(Mine.Eye.position, way.normalized, way.magnitude, out _)) return spot;
            }
        throw new NightHands.Trouble($"no free floor in sight in {NightHands.Name(me.Room)}");
    }

    static async Task<string> Stow(NightHands hands)
    {
        Become(Speaker.Bro);
        await hands.Wait(1f);
        BagThing bust = await Lay(hands, Good.Bust);
        await TakeIt(hands, bust);
        await hands.Push(Ability);
        await hands.Until("it to be in the bag", () => IsInSack(Good.Bust) && !Bags.Now.IsLaden(Me), 1.5f);
        await hands.Wait(1f);
        await hands.Push(Ability);
        await hands.Until("it to be in his arms again", () => IsInSack(Good.None) && Bags.Now.IsLaden(Me), 1.5f);
        Bags.Now.Remove(bust);
        return "in and out";
    }

    static async Task<string> FourSlots(NightHands hands)
    {
        Become(Speaker.Nerd);
        await hands.Wait(0.5f);
        foreach (Good good in new[] { Good.Cutlery, Good.Receiver, Good.PocketWatch, Good.RoomKeys }) await TakeIt(hands, await Lay(hands, good));
        hands.Must(NightHands.Mines.Count == 4, $"he has {NightHands.Mines.Count} things");
        await hands.Push(Do.Slot4);
        await hands.Until("the fourth slot in his hand", () => Bags.Now.State.Chosen[Me] == 3 && Bags.Now.Held(Me) != Good.None, 1.5f);
        foreach (BagThing thing in NightHands.Mines) Bags.Now.Remove(thing);
        await hands.Push(Do.Slot1);
        return "four things in four slots";
    }

    // ---- Midnight, and home

    // Not with the clock of the hands: that one stands still during the film, however long it takes.
    static async Task<string> Midnight(NightHands hands)
    {
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        State.Left = 1.5f;
        await Pass(() => Night.Now.IsTurning, 5f);
        hands.Must(Night.Now.IsTurning, $"no film: {State.Phase}, {State.Left:0.0} s left, he {Him.Mood}");
        float from = Now;
        await Pass(() => !Night.Now.IsTurning, FilmWithin);
        float took = Now - from;
        if (Night.Now.IsTurning)
        {
            hands.Must(false, $"the film did not end in {FilmWithin} s");
            Night.Now.EndTurning();
        }
        await hands.Until("the control", () => Mine.HasControl, 3f);
        hands.Must(State.Phase == NightPhase.Demon, $"it is {State.Phase} after midnight");
        await hands.Wait(1f);
        return $"film of {took:0.0} s, he is the demon";
    }

    static async Task<string> ComeHome(NightHands hands)
    {
        // For the walk: that he hunts is for the step "caught".
        if (Him.Mood != HunterMood.Away) Hunter.Now.Daze(Forever);
        int number = State.Number;
        await hands.Go(Home);
        if (House.Now.IsDoorOpen(Home, Night.Now.DoorOut)) await hands.ClickDoor(Home, Night.Now.DoorOut);
        await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 4f);
        await hands.Wait(1f);
        hands.Must(State.Number == number, $"night {State.Number}");
        hands.Must(NightSave.Has, "nothing was kept");
        return $"night {number} over";
    }

    // ---- Loot

    static async Task<BagThing> Lay(NightHands hands, Good good)
    {
        Bags.Now.Lay(good, NightHands.Beside());
        BagThing thing = Bags.Now.State.Things.Last();
        await hands.Until($"the {Goods.Of(good).Name} to be seen", () => Bags.Now.ThingOf(thing.Id) != null, 1f);
        return thing;
    }

    // The question that the click asks. What bites falls once and is taken again.
    static async Task TakeIt(NightHands hands, BagThing thing)
    {
        string name = Goods.Of(thing.What).Name;
        for (int i = 0; i < 2 && !thing.IsCarried; i++)
        {
            Bags.Now.Take(Bags.Now.ThingOf(thing.Id));
            await hands.Until($"the {name} to be in his hands", () => thing.Body == Me, 1.5f);
            await hands.Wait(i == 0 && Goods.IsRare(thing.What) ? 1.4f : 0.2f);
        }
        if (!thing.IsCarried) throw new NightHands.Trouble($"the {name} does not stay in his hands");
    }

    static async Task<string> EveryLoot(NightHands hands)
    {
        if (!Shop.Now.IsHere) State.IsGeraldAway = false;
        Bags.Now.DropAll(Me);
        House.Now.Bring(NightHands.Inside(Home));
        await hands.Wait(0.5f);
        // The first of every size is really clicked, and sold in the shop itself.
        var clicked = new HashSet<Size>();
        int right = 0, all = 0;
        foreach (Good good in Enum.GetValues(typeof(Good)).Cast<Good>().Where(g => Goods.IsLoot(g) || IsPart(g)))
        {
            all++;
            try
            {
                if (good == Good.Coffin) await OneEnd(hands);
                else await OneThing(hands, good, clicked.Add(Goods.Of(good).Size));
                right++;
            }
            catch (Exception e) when (e is not TimeoutException)
            {
                hands.Must(false, $"{good}: {e.Message}");
                // Not in the way of the next one.
                foreach (BagThing left in Bags.Now.State.Things.Where(t => t.What == good).ToArray()) Bags.Now.Remove(left);
                await hands.Frame();
            }
        }
        return $"{right} of {all} kinds, {State.Money} coins";
    }

    static async Task OneThing(NightHands hands, Good good, bool isClicked)
    {
        BagThing thing = await Lay(hands, good);
        if (isClicked) await hands.Take(thing.Id);
        else await TakeIt(hands, thing);
        if (!Bags.Now.IsLaden(Me) && Bags.Now.State.Chosen[Me] != thing.Slot) await hands.Push(Do.Slot1 + thing.Slot);
        await hands.Push(Do.Put);
        await hands.Until("it to be put down", () => !thing.IsCarried, 1.5f);
        await hands.Wait(0.2f);
        await TakeIt(hands, thing);
        if (isClicked && Goods.IsLoot(good))
        {
            await hands.Sell(thing.Id);
            // Away from the window, where there is floor for the next one.
            House.Now.Bring(NightHands.Inside(Home));
            await hands.Frame();
            return;
        }
        await HandedOver(hands, thing);
    }

    // Alone there is nobody for the other end: he waits at his, and sells it from the floor.
    static async Task OneEnd(NightHands hands)
    {
        BagThing coffin = await Lay(hands, Good.Coffin);
        Bags.Now.Take(Bags.Now.ThingOf(coffin.Id));
        await hands.Until("him to wait at one end", () => coffin.Other == Me && !coffin.IsCarried, 1.5f);
        await hands.Wait(0.3f);
        await HandedOver(hands, coffin);
    }

    static async Task HandedOver(NightHands hands, BagThing thing)
    {
        int before = State.Money, coins = IsPart(thing.What) ? 0 : BagRules.WorthOf(thing);
        HandOver(thing);
        await hands.Until("Gerald to take it", () => NightHands.Thing(thing.Id) == null, 2f);
        if (State.Money != before + coins) throw new NightHands.Trouble($"{State.Money - before} coins and not {coins}");
    }

    // ---- The next night, caught, on a hook and loose

    static int caughtIn;

    static async Task<string> NextNight(NightHands hands)
    {
        int number = State.Number;
        await hands.ClickDoor(Home, Night.Now.DoorOut);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 4f);
        await hands.Go(NightRing.Hall);
        hands.Must(State.Number == number + 1, $"night {State.Number} after night {number}");
        hands.Must(Bags.Now.State.Things.Any(t => Goods.IsLoot(t.What) && t.At.Room != Home), "there is no new loot");
        return $"night {State.Number}";
    }

    static async Task<string> Caught(NightHands hands)
    {
        await hands.Until("the hunter to be there", () => Him.Mood != HunterMood.Away, 5f);
        // Both far from the bedroom: he keeps away from that door.
        int[] far = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && r != Home && r != NightRing.Ritual).OrderByDescending(r => House.Now.Way(Home, r).Count).ToArray();
        KeepFriend(NightHands.Inside(far[0]));
        caughtIn = far[1];
        House.Now.Bring(NightHands.Inside(caughtIn));
        await hands.Wait(0.5f);
        Him.At = InSight(6f);
        // He only stands there, and says himself that he is.
        float calls = 0f;
        await hands.Until("him to take the player", () =>
        {
            if (Now > calls && Him.Mood is not (HunterMood.Hunts or HunterMood.Drags))
            {
                calls = Now + 2f;
                Hunter.Now.Call(NightHands.At, Night.Now.Danger);
            }
            return Hunter.Now.HoldsMe || Night.Now.IsTied(Me);
        }, 35f);
        return $"in {NightHands.Name(caughtIn)}; a friend stands in {NightHands.Name(far[0])}";
    }

    static async Task<string> ToHook(NightHands hands)
    {
        if (!Hunter.Now.HoldsMe && !Night.Now.IsTied(Me)) throw new NightHands.Trouble("nobody took him");
        float from = Now;
        await hands.Until("the player to hang", () => Night.Now.IsTied(Me) || State.Phase == NightPhase.Home, ToTheHook);
        if (!Night.Now.IsTied(Me)) throw new NightHands.Trouble("the night was over, with a friend still outside");
        float took = Now - from;
        // Only the one who hangs is for what comes now.
        if (Him.Mood != HunterMood.Away) Hunter.Now.Daze(Forever);
        await hands.Wait(1f);
        int room = NightTied.Now.HookOf(Me).Room;
        hands.Must(NightHands.Here == room, $"his hook is in {NightHands.Name(room)} and he in {NightHands.Name(NightHands.Here)}");
        hands.Must(room != caughtIn && room != Home && room != NightRing.Hall && room != NightRing.Ritual, $"caught in {NightHands.Name(caughtIn)}, he hangs in {NightHands.Name(room)}");
        hands.Must(NightHands.Mines.Count == 0, "he still has what he carried");
        hands.Must(State.Lives[Me] == NightRules.Lives - 1, $"{State.Lives[Me]} lives left");
        hands.Shoot("hangs");
        return $"after {took:0.0} s, in {NightHands.Name(room)}";
    }

    // What the friend asks on his own computer. That somebody here does it is for TryRopes.
    static async Task<string> GetDown(NightHands hands)
    {
        if (!Night.Now.IsTied(Me)) throw new NightHands.Trouble("he does not hang");
        RoomSpot below = NightTied.Now.SpotOf(Me);
        friendAt = new RoomSpot(below.Room, below.At + Quaternion.Euler(0f, below.Turn, 0f) * Vector3.forward * 0.9f, below.Turn + 180f);
        await hands.Wait(1f);
        hands.Must(Night.Now.IsTied(Me), "he came loose alone");
        MethodInfo judge = typeof(Knots).GetMethod("Judge", Hidden, null, new[] { typeof(KnotAsk), typeof(int) }, null) ?? throw new Exception("Knots has no Judge any more: change TryBreak.");
        judge.Invoke(Object.FindAnyObjectByType<Knots>(), new object[] { new KnotAsk { What = (int)KnotWhat.Help, Body = Me }, Friend });
        float from = Now;
        await hands.Until("the rope to come off", () => !Night.Now.IsTied(Me), 5f);
        float took = Now - from;
        await hands.Until("him to stand on his feet", () => Mine.HasControl && Mine.Seated == 0f && !Mine.IsTied, 6f);
        await hands.WalkTo(NightHands.Inside(NightHands.Here), 0.4f);
        House.Now.Bring(NightHands.Inside(Home));
        return $"after {took:0.0} s, and he walks";
    }

    static async Task<string> EndNight(NightHands hands)
    {
        // To see that it is still there after CONTINUE.
        await Lay(hands, Good.Teapot);
        int number = State.Number;
        if (House.Now.IsDoorOpen(Home, Night.Now.DoorOut)) await hands.ClickDoor(Home, Night.Now.DoorOut);
        hasFriend = false;
        await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 5f);
        await hands.Wait(1f);
        hands.Must(NightSave.Has && NightSave.Kept.Number == number && NightSave.Kept.Money == State.Money, "it was not kept");
        hands.Must(Mine.HasControl, "he cannot walk after the night");
        return $"night {number} kept with {State.Money} coins";
    }

    // ---- Dying, and back

    static void Grab(int body)
    {
        Hunter.Now.Daze(0f);
        Him.At = Beside(Crew.Now.At(body));
        object rules = (typeof(Hunter).GetField("rules", Hidden) ?? throw new Exception("Hunter has no rules any more: change TryBreak.")).GetValue(Hunter.Now);
        (typeof(HunterRules).GetMethod("Grab", Hidden) ?? throw new Exception("HunterRules has no Grab any more: change TryBreak.")).Invoke(rules, new object[] { body });
    }

    static RoomSpot Beside(RoomSpot him)
    {
        for (int i = 0; i < 16; i++)
            if (House.Now.Ground(him.Room).Stands(him.At + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, 0.35f, out Vector3 floor)) return new RoomSpot(him.Room, floor, i * 22.5f + 180f);
        throw new NightHands.Trouble($"no floor for the demon beside {him.At:0.0} in {NightHands.Name(him.Room)}");
    }

    static BagThing BodyOf(int body) => Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(body));

    static async Task Killed(NightHands hands, int body)
    {
        State.Lives[body] = 1;
        Grab(body);
        await hands.Until("the last blow", () => LastBlow.Now.Has(body), 2f);
        await hands.Until("the blow to be over", () => !LastBlow.Now.Has(body) && Him.Mood != HunterMood.Drags, BlowWithin);
        if (Him.Mood != HunterMood.Away) Hunter.Now.Daze(Forever);
    }

    static async Task<string> FriendDies(NightHands hands)
    {
        KeepFriend(InSight(4f));
        await hands.Wait(1f);
        RoomSpot stood = Crew.Now.At(Friend);
        await Killed(hands, Friend);
        await hands.Wait(0.5f);
        hands.Must(Night.Now.IsDead(Friend) && State.Phase == NightPhase.Out, $"dead {State.Dead}, {State.Phase}");
        hands.Must(!Night.Now.IsTied(Friend) && !Crew.Now.Bodies[Friend].gameObject.activeSelf, "he still stands or hangs there");
        hands.Must(Mine.HasControl && !Night.Now.IsDead(Me), "the other one cannot go on");
        if (BodyOf(Friend) is not BagThing body) throw new NightHands.Trouble("no body lies there");
        hands.Must(body.At.Room == stood.Room && (body.At.At - stood.At).magnitude < 3f, $"his body lies in {NightHands.Name(body.At.Room)} at {body.At.At:0.0}, he died at {stood.At:0.0}");
        hands.Shoot("body");
        return $"his body lies in {NightHands.Name(body.At.Room)}";
    }

    static async Task<string> BuyWick(NightHands hands)
    {
        hands.Must(Night.Now.IsDead(Friend) && NightSave.Kept.Dead == 1 << Friend, $"dead {State.Dead}, kept {NightSave.Kept.Dead}");
        if (!Shop.Now.IsHere) State.IsGeraldAway = false;
        State.Money = 7;
        await hands.Wait(0.5f);
        Shop.Now.Buy(Good.SoulWick);
        await hands.Until("the Soul wick", () => Bags.Now.Has(Me, Good.SoulWick), 2f);
        hands.Must(State.Money == 0, $"{State.Money} coins left of 7");
        return "for 7 coins";
    }

    static async Task Hold(NightHands hands, Good good)
    {
        BagThing thing = NightHands.Mines.Find(t => t.What == good) ?? throw new NightHands.Trouble($"he has no {good}");
        if (Bags.Now.State.Chosen[Me] != thing.Slot) await hands.Push(Do.Slot1 + thing.Slot);
        await hands.Until($"the {good} in his hand", () => Bags.Now.Held(Me) == good, 1.5f);
    }

    static async Task<string> CarryBody(NightHands hands)
    {
        await hands.Until("the hunter to be there", () => Him.Mood != HunterMood.Away, 5f);
        Hunter.Now.Daze(Forever);
        BagThing body = BodyOf(Friend) ?? throw new NightHands.Trouble("his body is gone");
        await hands.Take(body.Id);
        await Hold(hands, body.What);
        await hands.Go(NightRing.Ritual);
        hands.Shoot("witch room");
        string said = await hands.Click(Ritual.Now.Look);
        await hands.Until("the body on the circle", () => Ritual.Now.Laid() == body, 1.5f);
        return $"\"{said}\"";
    }

    static async Task<string> Brew(NightHands hands)
    {
        if (NightHands.Here != NightRing.Ritual) House.Now.Bring(NightHands.Inside(NightRing.Ritual));
        await Hold(hands, Good.SoulWick);
        for (int i = 1; i <= Ritual.Things; i++)
        {
            await hands.Click(Kettle.Now);
            await hands.Until($"thing {i} in the kettle", () => Ritual.Now.State.Thrown == i, 1.5f);
        }
        hands.Must(!Bags.Now.Has(Me, Good.SoulWick), "he still has the Soul wick");
        string said = await hands.Says(Kettle.Now);
        float from = Now;
        try
        {
            await hands.Down(Do.Use);
            await hands.Until("the brew", () => Ritual.Now.State.HasBrew, 18f);
        }
        finally { await hands.Up(); }
        float took = Now - from;
        await hands.Click(Kettle.Now);
        await hands.Until("the brew in his bag", () => Bags.Now.Has(Me, Good.Brew), 1.5f);
        return $"\"{said}\", {took:0.0} s alone";
    }

    static async Task<string> ReviveFriend(NightHands hands)
    {
        RitualPlatform platform = Ritual.Now.Platform;
        RoomSpot middle = Ritual.Now.Middle;
        if (Ritual.Now.Laid() == null) throw new NightHands.Trouble("nobody lies on the circle");
        await Hold(hands, Good.Brew);
        // Up on the platform himself: it has to take him along.
        await hands.WalkTo(NightHands.FreeAt(NightRing.Ritual, middle.At + Vector3.right * 1.1f), 0.3f);
        await hands.Click(Ritual.Now.Look);
        await hands.Until("the ritual", () => Ritual.Now.State.Plays, 1.5f);
        friendAt = middle;
        float High() => Mine.transform.position.y - platform.transform.position.y;
        Vector3 off = Mine.transform.position - Ritual.Now.Circle.position;
        bool isOnIt = new Vector2(off.x, off.z).magnitude < 1.4f;
        float before = High();
        await hands.Until("the platform to rise", () => platform.Lift >= RitualPlatform.High, 8f);
        await hands.Frame();
        hands.Must(!isOnIt || Mathf.Abs(High() - before) < 0.15f, $"the platform went up, and he stands {High() - before:0.00} m higher on it than before");
        await hands.Wait(1f);
        hands.Shoot("ritual");
        await hands.Until("him to live", () => !Night.Now.IsDead(Friend), RitualScene.Lasts);
        await hands.Until("the platform to be down again", () => !Ritual.Now.IsPlaying && Mine.HasControl, 8f);
        hands.Must(State.Lives[Friend] == NightRules.Lives, $"{State.Lives[Friend]} lives");
        hands.Must(BodyOf(Friend) == null && !Bags.Now.Has(Me, Good.Brew) && !Ritual.Now.State.HasBrew, "his body or the brew is still there");
        hands.Must(Crew.Now.Bodies[Friend].gameObject.activeSelf, "he lives and nobody sees him");
        hands.Shoot("alive");
        return isOnIt ? "he stood on the platform" : "he stood beside the platform";
    }

    static async Task<string> LeaveCellar(NightHands hands)
    {
        friendAt = NightHands.Inside(Home);
        await hands.WalkTo(NightHands.Inside(NightRing.Ritual), 0.4f);
        await hands.WalkTo(NightHands.FreeAt(NightRing.Ritual, Ritual.Now.Middle.At), 0.4f);
        float high = NightHands.At.At.y - Ritual.Now.Middle.At.y;
        hands.Must(Mathf.Abs(high) < 0.2f, $"in the middle he stands {high:0.00} m off the platform");
        await hands.WalkTo(NightHands.Inside(NightRing.Ritual), 0.4f);
        await hands.Go(NightRing.Hall);
        return "down and up the platform, through the low door";
    }

    // The friend is at home and lives. The film was seen before: only the scream.
    static async Task<string> OneOClock(NightHands hands)
    {
        friendAt = NightHands.Inside(Home);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        (State.HasTurned, State.Left) = (true, 0.3f);
        await hands.Until("midnight", () => State.Phase == NightPhase.Demon && !State.IsDue, 5f);
        if (Him.Mood != HunterMood.Away) Hunter.Now.Daze(Forever);
        hands.Must(State.Late > Night.LateFor - 3f, $"{State.Late:0} s to one o'clock");
        int number = State.Number;
        State.Late = 2f;
        await hands.Until("one o'clock to kill him", () => LastBlow.Now.Has(Me), 5f);
        hands.Shoot("one o'clock");
        await hands.Until("him to be dead", () => Night.Now.IsDead(Me), BlowWithin);
        await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 4f);
        await hands.Wait(1f);
        hands.Must(!Night.Now.IsDead(Friend) && State.Number == number, $"dead {State.Dead}, night {State.Number}");
        hands.Must(Spectate.Now.IsOn && Spectate.Now.Body == Friend, $"he watches {Spectate.Now.Body}");
        hands.Must(BodyOf(Me)?.At.Room == NightRing.Hall, "his body does not lie in the hall");
        hands.Must(NightSave.Has && NightSave.Kept.Number == number && NightSave.Kept.Dead == 1 << Me, "that he is dead was not kept");
        hands.Shoot("watches");
        return $"night {number} over, he watches his friend at home";
    }

    // Without the friend no night could ever begin.
    static async Task<string> AliveAgain(NightHands hands)
    {
        await hands.Wait(0.5f);
        hands.Must(State.Dead == 0 && BodyOf(Me) == null && !Spectate.Now.IsOn, $"dead {State.Dead}, watches {Spectate.Now.IsOn}");
        await hands.WalkTo(NightHands.FreeAt(Home, NightHands.Inside(Home).At), 0.4f);
        return "and he walks";
    }

    static void MustBeAwake(NightHands hands)
    {
        hands.Must(State.Phase == NightPhase.Home && NightHands.Here == Home, $"{State.Phase}, he is in {NightHands.Name(NightHands.Here)}");
        hands.Must(Mine.HasControl && Mine.Seated == 0f && !Mine.IsTied, "he cannot walk after the night");
        hands.Must(State.Tied == 0 && State.Dead == 0 && State.Lives.All(l => l == NightRules.Lives), $"tied {State.Tied}, dead {State.Dead}, lives {string.Join(" ", State.Lives)}");
    }

    static async Task<string> HangsAlone(NightHands hands)
    {
        Night.Now.Earn(51);
        int money = State.Money;
        Night.Now.Tie(Me);
        await hands.Wait(4f);
        hands.Must(State.Phase == NightPhase.Out && Night.Now.IsTied(Me), $"{State.Phase}: the night has to go on");
        float took = await hands.PullLoose();
        await hands.Until("him to stand on his feet", () => Mine.HasControl && !Mine.IsTied, 6f);
        hands.Must(State.Money == money, $"{State.Money} coins and not {money}");
        return $"loose after {took:0.0} s, still {money} coins";
    }

    static async Task<string> NobodyLeft(NightHands hands)
    {
        await hands.Until("the hunter to be there", () => Him.Mood != HunterMood.Away, 5f);
        int money = State.Money;
        await Killed(hands, Me);
        await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 4f);
        await hands.Until("him to get up in his bed", () => Mine.HasControl, 8f);
        MustBeAwake(hands);
        hands.Must(State.Money == money / 2 && State.Lost == money - money / 2, $"{money} coins became {State.Money}, lost {State.Lost}");
        hands.Must(BodyOf(Me) == null, "his body still lies there");
        return $"{money} coins became {State.Money}";
    }
}
