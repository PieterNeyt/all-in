using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tries the hiding places, the tools of Gerald, the three locks and the front door in the scene Night, alone. AgentScripts/night-tools.sh runs it.
// Between two things he is put where he has to be; that all of it can be walked is for TryNightLoop.
public static class TryNightTools
{
    // The same Backup as TryNightLoop: whichever comes next gives the game of the player back.
    const string Log = "Temp/Shots/night_tools.txt", Backup = "Night kept before the trial";
    const int Gallery = 9;
    const float Forever = 1e6f;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static HunterState Him => Hunter.Now.State;

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        KeepSave();
        var hands = new NightHands("Temp/Shots/night_tools_", seconds, Tell);
        try { await Everything(hands); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            GiveSaveBack();
        }
        Tell(hands.Wrongs == 0 ? "NIGHT OK" : $"NIGHT NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Everything(NightHands hands)
    {
        // Night 1: the locks without a tool, and hiding.
        await Begin(hands);
        foreach (Locks.Kind kind in Locks.All) await Refused(hands, kind);
        await Hiding(hands);
        await ComeHome(hands);

        await TooPoor(hands);
        await Buy(hands, Good.Torch);
        await TryTorch(hands);
        await Buy(hands, Good.Goggles);
        await TryGoggles(hands);
        foreach (Good good in new[] { Good.Torch, Good.Goggles }) await PutDown(hands, good);
        foreach (Good good in new[] { Good.Horn, Good.Broom, Good.Spell }) await Buy(hands, good);

        await GoOut(hands);
        await TryHorn(hands);
        await TryBroom(hands);
        await Open(hands, Locks.All[0]);
        await ComeHome(hands);
        // He only sells the dynamite when he is whole.
        Shop.Now.State.Parts = 15;
        foreach (Good good in new[] { Good.Welder, Good.Crowbar, Good.Dynamite }) await Buy(hands, good);

        await GoOut(hands);
        await StillOpen(hands, Locks.All[0]);
        await Open(hands, Locks.All[1]);
        await Open(hands, Locks.All[2]);
        await ComeHome(hands);
        if (!await GoOn(hands)) return;

        await TakeDynamite(hands);
        await GoOut(hands);
        foreach (Locks.Kind kind in Locks.All) await StillOpen(hands, kind);
        await FrontDoor(hands);
    }

    // ---- The game that the player kept himself stays his

    static string SaveKey => (string)(typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("NightSave has no Key any more: change TryNightTools.")).GetRawConstantValue();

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

    // ---- The hunter on a string. His mind is private, and only this trial reaches into it.

    static HunterRules Rules => (HunterRules)(typeof(Hunter).GetField("rules", Hidden) ?? throw new Exception("Hunter has no rules any more: change TryNightTools.")).GetValue(Hunter.Now);
    static FieldInfo Rule(string name) => typeof(HunterRules).GetField(name, Hidden) ?? throw new Exception($"HunterRules has no {name} any more: change TryNightTools.");
    static void Set(string name, object value) => Rule(name).SetValue(Rules, value);
    static void Call(string name, params object[] with) => (typeof(HunterRules).GetMethod(name, Hidden) ?? throw new Exception($"HunterRules has no {name} any more: change TryNightTools.")).Invoke(Rules, with);

    // He lies still, and it stays early in the night.
    static async Task Park(NightHands hands)
    {
        await hands.Until("the hunter to be there", () => Him.Mood != HunterMood.Away, 2f);
        State.Left = Night.Length;
        Set("calm", Forever);
        Hunter.Now.Daze(Forever);
    }

    // On his feet at that place, looking the way it says. He neither sees nor hears.
    static void PutHim(RoomSpot at)
    {
        Call("Wander");
        Him.At = at;
        (string, object)[] still = { ("turnsTo", at.Turn), ("across", -1f), ("pause", 5f), ("untilGlance", 9f), ("calm", Forever) };
        foreach ((string name, object value) in still) Set(name, value);
        Hunter.Now.Daze(0f);
    }

    // Free floor about so far from that place, with nothing in between, turned to it. Straight ahead first.
    static RoomSpot InSight(RoomSpot of, float far)
    {
        var way = new List<Vector3>();
        NpcGround ground = House.Now.Ground(of.Room);
        for (float more = 0f; more < 1.6f; more += 0.4f)
            for (int i = 0; i < 16; i++)
            {
                float turn = of.Turn + (i % 2 == 0 ? i : -i - 1) * 11.25f;
                Vector3 place = of.At + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * (far + more);
                if (!ground.Stands(place, 0.35f, out Vector3 floor) || Mathf.Abs(floor.y - of.At.y) > 0.3f || !ground.Route(floor, of.At, way)) continue;
                Vector3 from = House.Now.World(new RoomSpot(of.Room, floor)) + Vector3.up * 2f, to = House.Now.World(of) + Vector3.up * 1.3f - from;
                if (Physics.RaycastAll(from, to, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(hit => !(hit.collider is CharacterController))) continue;
                return new RoomSpot(of.Room, floor, Mathf.Atan2(of.At.x - floor.x, of.At.z - floor.z) * Mathf.Rad2Deg);
            }
        throw new NightHands.Trouble($"no free floor in sight {far} m from {of.At:0.0} in {NightHands.Name(of.Room)}");
    }

    // ---- Nights

    static async Task Begin(NightHands hands)
    {
        await hands.Step("begin, with the key at once", async () =>
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
            await hands.Wait(0.5f);
            hands.Must(State.Phase == NightPhase.Locked && State.Money == 0, $"not a new game: {State.Phase}, {State.Money} coins");
            Night.Now.Look(State.KeyPlace);
            Night.Now.TakeKey();
            await hands.Until("the key", () => State.HasKey, 2f);
            // House tells the doors about it at the end of the frame.
            await hands.Wait(0.3f);
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the stare", () => State.Phase == NightPhase.Stare, 3f);
            await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 12f);
            await Park(hands);
            return $"night {State.Number}, order {string.Join(" ", State.Order)}";
        });
        if (State.Phase == NightPhase.Out) return;
        await hands.Step("the door opened by the trial", async () =>
        {
            State.HasKey = true;
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 10f);
            await Park(hands);
            return "";
        });
    }

    static async Task GoOut(NightHands hands)
    {
        await hands.Step("the next night", async () =>
        {
            int number = State.Number;
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 3f);
            await Park(hands);
            hands.Must(State.Number == number + 1, $"night {State.Number} after night {number}");
            return $"night {State.Number}, order {string.Join(" ", State.Order)}, has {Has()}";
        });
        if (State.Phase == NightPhase.Out) return;
        await hands.Step("the door opened by the trial", async () =>
        {
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 3f);
            await Park(hands);
            return "";
        });
    }

    static async Task ComeHome(NightHands hands)
    {
        if (State.Phase == NightPhase.Home) return;
        await hands.Step("home, and the door shut", async () =>
        {
            await Park(hands);
            Rules.ComeOut(Me);
            await hands.Wait(0.2f);
            House.Now.Bring(NightHands.Inside(NightHands.Home));
            await hands.Wait(0.3f);
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 5f);
            await hands.Wait(1f);
            return $"night {State.Number} over, rooms {Opened()} open";
        });
        if (State.Phase == NightPhase.Home) return;
        // As when he is caught, alone: the shop has to open.
        Night.Now.Tie(Me);
        await hands.Wait(4f);
        if (NightHands.Here != NightHands.Home) House.Now.Bring(NightHands.Inside(NightHands.Home));
    }

    static string Has() => NightHands.Mines.Count == 0 ? "nothing" : string.Join(", ", NightHands.Mines.OrderBy(t => t.Slot).Select(t => t.What));
    static string Opened() => string.Join(" ", Enumerable.Range(1, NightRing.Most - 1).Where(Night.Now.IsOpened));

    // ---- 1. Hiding: the gallery has every kind

    static async Task Hiding(NightHands hands)
    {
        House.Now.Bring(NightHands.Inside(Gallery));
        await hands.Wait(0.5f);
        HidePlace[] places = House.Now.Rooms[Gallery].GetComponentsInChildren<HidePlace>(true);
        foreach (HidePlace place in places.Where(p => p.Kind == HideKind.Cupboard).Append(places.First(p => p.Kind == HideKind.Low))) await Hide(hands, place);
        HidePlace gap = places.First(p => p.Kind == HideKind.Gap);
        await hands.Step($"{gap.name} (Gap) refuses the big one", async () =>
        {
            string said = await hands.Says(gap);
            await hands.Push(Do.Use);
            await hands.Wait(0.3f);
            hands.Must(Prompts.IsRefusal(said), $"it says \"{said}\"");
            hands.Must(!Hunter.Now.IsHidden(Me), "he is in it all the same");
            hands.Shoot("gap refused");
            return $"\"{Prompts.Words(said)}\"";
        });
        Rules.ComeOut(Me);
        await hands.Wait(0.2f);
        await Hide(hands, gap);
        await SeenGoingIn(hands, places.First(p => p.Kind == HideKind.Cupboard));
    }

    static async Task Hide(NightHands hands, HidePlace place)
    {
        string name = $"{place.name} ({place.Kind})";
        await hands.Step($"into {name}", async () =>
        {
            await Park(hands);
            string how = "only the nerd fits: put in by the trial";
            if (place.Kind == HideKind.Gap) Hunter.Now.Hide(place);
            else how = "\"" + await hands.Click(place) + "\"";
            await hands.Until("him to be in it", () => Hunter.Now.IsHidden(Me), 1f);
            await hands.Wait(0.8f);
            hands.Shoot($"in {place.name}");
            float high = Mine.Eye.position.y - place.transform.position.y;
            hands.Must(Mine.Seated > 0f && Mine.HasControl, $"seated {Mine.Seated:0.00}, control {Mine.HasControl}");
            if (place.Kind == HideKind.Cupboard) hands.Must((Mine.Eye.position - place.Eye.position).magnitude < 0.2f, $"his eyes are {(Mine.Eye.position - place.Eye.position).magnitude:0.00} m from the hole");
            if (place.Kind == HideKind.Low) hands.Must(high < 0.5f, "he does not lie down");
            hands.Must(NightHands.Here == Gallery, $"the house thinks he is in {NightHands.Name(NightHands.Here)}");
            return $"{how}, eyes {high:0.00} m high";
        });
        if (!Hunter.Now.IsHidden(Me)) return;
        await hands.Step($"he comes to {name} and goes on", async () =>
        {
            RoomSpot front = NightHands.FreeAt(Gallery, House.Now.Rooms[Gallery].transform.InverseTransformPoint(place.transform.TransformPoint(Vector3.forward * 0.85f)));
            front.Turn = place.transform.eulerAngles.y - House.Now.Rooms[Gallery].transform.eulerAngles.y;
            object dice = Rule("chance").GetValue(Rules);
            try
            {
                PutHim(InSight(front, 3.5f));
                // As if he heard somebody whisper in there. One in so many times he looks; not this time.
                Call("HearHidden", Me);
                Set("chance", new Never());
                float begun = Time.realtimeSinceStartup;
                await hands.Until("him to stand before it", () => Him.Mood == HunterMood.Waits, 9f);
                float came = Time.realtimeSinceStartup - begun, off = (Him.At.At - front.At).magnitude;
                await hands.Wait(1.2f);
                hands.Shoot($"he is at {place.name}");
                hands.Must(off < 1f, $"he stands {off:0.0} m from it");
                await hands.Until("him to go on", () => Him.Mood != HunterMood.Waits || Him.IsOpening, 5f);
                hands.Must(!Him.IsOpening && Him.Mood == HunterMood.Searches && Hunter.Now.IsHidden(Me), $"{Him.Mood}, opening {Him.IsOpening}, hidden {Hunter.Now.IsHidden(Me)}, voice {Crew.Now.Loudness(Me):0.00}");
                return $"there after {came:0.0} s, went on after {Time.realtimeSinceStartup - begun - came:0.0} s";
            }
            finally
            {
                Set("chance", dice);
                Hunter.Now.Daze(Forever);
            }
        });
        await hands.Step($"out of {name}", async () =>
        {
            await hands.Push(Do.Use);
            await hands.Until("him to come out", () => !Hunter.Now.IsHidden(Me), 1f);
            await hands.Frame();
            RoomSpot at = NightHands.At;
            hands.Must(Mine.Seated == 0f && Mine.HasControl, $"seated {Mine.Seated:0.00}, control {Mine.HasControl}");
            hands.Must(House.Now.Ground(at.Room).Stands(at.At, 0.3f, out _), $"he stands in something at {at.At:0.00}");
            hands.Shoot($"out of {place.name}");
            await hands.WalkTo(NightHands.Beside(), 0.3f);
            return $"walked from {at.At:0.0} to {NightHands.At.At:0.0}";
        });
        // For the next one, also when the key did not do it.
        Rules.ComeOut(Me);
        await hands.Wait(0.2f);
    }

    static Task SeenGoingIn(NightHands hands, HidePlace place) => hands.Step($"he sees him go into {place.name}", async () =>
    {
        await Park(hands);
        string prompt = await hands.Says(place);
        PutHim(InSight(NightHands.At, 4f));
        Set("calm", 0f);
        await hands.Until("him to hunt", () => Him.Mood == HunterMood.Hunts, 6f);
        hands.Shoot("he hunts");
        hands.Must(prompt == "Hide", $"it says \"{Prompts.Words(prompt)}\"");
        place.Use(Mine);
        await hands.Until("him to be in it", () => Hunter.Now.IsHidden(Me), 1f);
        await hands.Until("the hunter to open it", () => Him.Mood == HunterMood.Waits && Him.IsOpening || Hunter.Now.HoldsMe, 12f);
        hands.Shoot("he opens");
        await hands.Until("the hunter to take him", () => Hunter.Now.HoldsMe, 2f);
        await hands.Wait(1.2f);
        hands.Shoot("he has him");
        hands.Must(!Hunter.Now.IsHidden(Me), "still hidden while he is held");
        await hands.Until("the night to be over", () => State.Phase == NightPhase.Home, 25f);
        await hands.Wait(1.5f);
        hands.Shoot("after it");
        hands.Must(NightHands.Here == NightHands.Home && Mine.HasControl && Mine.Seated == 0f, $"in {NightHands.Name(NightHands.Here)}, control {Mine.HasControl}, seated {Mine.Seated:0.00}");
        return "opened, taken, and home";
    });

    // Of a number of chances always the last one, so never the first.
    class Never : System.Random
    {
        public override int Next(int most) => most - 1;
    }

    // ---- 2. The tools

    static Ware WareOf(Good good) => Shop.Now.Wares.First(w => w.Good == good);

    static async Task TooPoor(NightHands hands)
    {
        await hands.Step("a torch without coins", async () =>
        {
            hands.Must(State.Money == 0, $"he has {State.Money} coins");
            Shop.Now.Buy(Good.Torch);
            // The shop does not hear a second click on the same thing within 0.7 s.
            await hands.Wait(1f);
            hands.Must(State.Money == 0 && !Bags.Now.Has(Me, Good.Torch), $"{State.Money} coins, has {Has()}");
            return "nothing bought";
        });
        // What all eight cost together.
        Night.Now.Earn(400);
    }

    static async Task Buy(NightHands hands, Good good)
    {
        await hands.Step($"buy: {good}", async () =>
        {
            int before = State.Money, price = Goods.Of(good).Coins;
            Shop.Now.Buy(good);
            await hands.Until("it to be in a slot", () => Bags.Now.Has(Me, good), 2f);
            hands.Must(State.Money == before - price, $"{before - State.Money} coins gone and not {price}");
            await hands.Wait(0.3f);
            hands.Shoot($"bought {good}");
            return $"{State.Money} coins left";
        });
        // So that what comes after it can still be tried.
        if (!Bags.Now.Has(Me, good)) Bags.Now.Give(Me, good);
    }

    // With the keys 1, 2 and 3.
    static async Task Hold(NightHands hands, Good good)
    {
        BagThing thing = NightHands.Mines.Find(t => t.What == good) ?? throw new NightHands.Trouble($"he has no {good}, but {Has()}");
        await Choose(hands, thing.Slot);
        hands.Must(Bags.Now.Held(Me) == good, $"{Bags.Now.Held(Me)} in his hand and not {good}");
    }

    static async Task Choose(NightHands hands, int slot)
    {
        if (Bags.Now.State.Chosen[Me] == slot) return;
        await hands.Push(Do.Slot1 + slot);
        await hands.Until($"slot {slot + 1} to be chosen", () => Bags.Now.State.Chosen[Me] == slot, 1f);
        await hands.Wait(0.5f);
    }

    // Eyes up, where there is nothing to touch: then the key is for what is in the hand.
    static async Task Use(NightHands hands)
    {
        Vector3 ahead = Mine.transform.forward;
        NightHands.LookAt(Mine.Eye.position + ahead + Vector3.up * 4f);
        for (int i = 0; i < 3; i++) await hands.Frame();
        await hands.Until($"nothing to touch, but there is \"{Mine.Line}\"", () => Mine.About == "" || Mine.About == "way", 1f);
        await hands.Push(Do.Use);
        NightHands.LookAt(Mine.Eye.position + ahead * 4f);
    }

    static Task TryTorch(NightHands hands) => hands.Step("the torch: light", async () =>
    {
        await Hold(hands, Good.Torch);
        await Use(hands);
        await hands.Wait(0.5f);
        hands.Shoot("torch on");
        Light light = Tools.Now.GetComponentsInChildren<Light>().FirstOrDefault(l => l.name == "Torch light" && l.enabled);
        hands.Must(Tools.Now.IsLit(Me) && light != null, $"lit {Tools.Now.IsLit(Me)}, a light {light != null}");
        await Use(hands);
        await hands.Wait(0.3f);
        hands.Must(!Tools.Now.IsLit(Me), "it does not go out");
        hands.Must(Bags.Now.Has(Me, Good.Torch), "it is used up");
        return "on, off, and still his";
    });

    static Task TryGoggles(NightHands hands) => hands.Step("the goggles: green, and empty after a while", async () =>
    {
        await Hold(hands, Good.Goggles);
        await Use(hands);
        await hands.Wait(0.8f);
        hands.Shoot("goggles on");
        var green = Tools.Now.GetComponentsInChildren<UnityEngine.Rendering.Volume>().First(v => v.name == "Goggles");
        BagThing pair = Bags.Now.State.Things.First(t => t.Body == Me && t.What == Good.Goggles);
        float used = pair.Used;
        hands.Must(Tools.Now.IsWearing(Me) && green.weight > 0.9f, $"wearing {Tools.Now.IsWearing(Me)}, green {green.weight:0.0}");
        hands.Must(used > 0.5f && used < 2f, $"{used:0.0} s of battery gone");
        pair.Used = Tools.Battery - 1.5f;
        await hands.Until("them to be empty", () => !Tools.Now.IsWearing(Me), 3f);
        await hands.Wait(0.5f);
        hands.Shoot("goggles empty");
        hands.Must(green.weight < 0.1f, $"still green: {green.weight:0.0}");
        await Use(hands);
        await hands.Wait(0.3f);
        hands.Must(Tools.Now.State.Worn == 0, "empty ones go on again, and will burn the next night");
        hands.Must(Bags.Now.Has(Me, Good.Goggles), "they are gone, and they should work again the next night");
        return $"the first {used:0.0} s and the last 1.5 s of {Tools.Battery} s tried";
    });

    static async Task PutDown(NightHands hands, Good good)
    {
        await hands.Step($"put down: {good}", async () =>
        {
            await Hold(hands, good);
            NightHands.LookAt(Mine.transform.position + Mine.transform.forward * 0.9f);
            await hands.Frame();
            await hands.Push(Do.Put);
            await hands.Until("it to be out of his hand", () => !Bags.Now.Has(Me, good), 1f);
            return $"it lies at {Bags.Now.State.Things.First(t => t.What == good).At.At:0.0}";
        });
        // The slot is needed.
        if (Bags.Now.Held(Me) == good) Bags.Now.Spend(Me);
    }

    static Task TryHorn(NightHands hands) => hands.Step("the horn: he runs, two blows", async () =>
    {
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        await Hold(hands, Good.Horn);
        PutHim(InSight(NightHands.At, 4f));
        RoomSpot before = Him.At;
        NightHands.LookAt(House.Now.World(before) + Vector3.up * 1.5f);
        await Use(hands);
        hands.Must(Him.Scared > Tools.Flees - 2f, $"he is scared for {Him.Scared:0.0} s");
        hands.Must(Bags.Now.Has(Me, Good.Horn), "gone after one blow");
        await hands.Wait(1f);
        hands.Shoot("horn");
        await hands.Wait(1.5f);
        bool isGone = Him.At.Room != before.Room || (Him.At.At - before.At).magnitude > 3f;
        hands.Must(isGone, $"he went only {(Him.At.At - before.At).magnitude:0.0} m");
        string where = $"after 2.5 s he is at {Him.At.At:0.0} in {NightHands.Name(Him.At.Room)}, he was at {before.At:0.0}";
        await Park(hands);
        await Use(hands);
        await hands.Wait(0.3f);
        hands.Must(!Bags.Now.Has(Me, Good.Horn), "not used up after two blows");
        return where + ", used up after two";
    });

    static Task TryBroom(NightHands hands) => hands.Step("the broom: he falls once, and it breaks", async () =>
    {
        await Park(hands);
        await Hold(hands, Good.Broom);
        // First with nobody near.
        Him.At = NightHands.Inside(Gallery);
        await Use(hands);
        await hands.Wait(1f);
        hands.Must(Tools.Now.State.Swings[Me] == 1 && Bags.Now.Has(Me, Good.Broom), $"a miss: {Tools.Now.State.Swings[Me]} swings, has {Has()}");
        PutHim(InSight(NightHands.At, 1.2f));
        NightHands.LookAt(House.Now.World(Him.At) + Vector3.up * 1.5f);
        await Use(hands);
        float dazed = Him.Dazed;
        hands.Must(dazed > 1f && dazed <= Tools.Dazes, $"he lies for {dazed:0.0} s");
        hands.Must(!Bags.Now.Has(Me, Good.Broom) && Tools.Now.State.Breaks[Me] == 1, $"it did not break, has {Has()}");
        await hands.Wait(0.6f);
        hands.Shoot("broom");
        await hands.Until("him to get up", () => Him.Dazed <= 0f, 3f);
        await Park(hands);
        return $"a miss keeps it, a hit lays him down for {dazed:0.0} s";
    });

    // ---- 3. The locks

    static int Which(Locks.Kind kind) => Array.FindIndex(Locks.All, k => k.Room == kind.Room);

    // A door from an open room to that one, as the castle lies tonight.
    static (int room, int port) DoorTo(int behind)
    {
        for (int room = 0; room < NightRing.Most; room++)
        {
            if (House.Now.Rooms[room] == null || room == behind || !NightRing.IsOpened(State.Opened, room)) continue;
            for (int port = 0; port < House.Ports(room); port++) if (House.Now.Behind(room, port, out _) == behind) return (room, port);
        }
        throw new NightHands.Trouble($"no open room lies next to {NightHands.Name(behind)}");
    }

    static async Task<(int room, int port, RoomLock hung)> StandBefore(NightHands hands, Locks.Kind kind)
    {
        (int room, int port) = DoorTo(kind.Room);
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.2f, door.Turn));
        await hands.Wait(0.5f);
        RoomLock hung = UnityEngine.Object.FindObjectsByType<RoomLock>().FirstOrDefault(l => l.Room == room && l.Port == port);
        return hung != null ? (room, port, hung) : throw new NightHands.Trouble($"nothing can hang on the door {NightRing.PortName(room, port)} of {NightHands.Name(room)}");
    }

    static Task Refused(NightHands hands, Locks.Kind kind) => hands.Step($"{NightHands.Name(kind.Room)} without the {kind.Tool}", async () =>
    {
        (int room, int port, RoomLock hung) = await StandBefore(hands, kind);
        string said = await hands.Says(hung);
        hands.Shoot($"locked {kind.Tool}");
        await hands.Push(Do.Use);
        await hands.Wait(0.5f);
        hands.Must(said == Prompts.No(kind.Is), $"it says \"{said}\"");
        hands.Must(!Night.Now.IsOpened(kind.Room) && !House.Now.IsDoorOpen(room, port) && Locks.Now.State.Works[Which(kind)].Body < 0, "it opens all the same");
        return $"from {NightHands.Name(room)}: \"{Prompts.Words(said)}\"";
    });

    static async Task Open(NightHands hands, Locks.Kind kind)
    {
        int room = 0, port = 0;
        await hands.Step($"{NightHands.Name(kind.Room)} with the {kind.Tool}", async () =>
        {
            RoomLock hung;
            (room, port, hung) = await StandBefore(hands, kind);
            BagThing tool = NightHands.Mines.Find(t => t.What == kind.Tool) ?? throw new NightHands.Trouble($"he has no {kind.Tool}, but {Has()}");
            await Choose(hands, (tool.Slot + 1) % BagRules.SlotsOf(Crew.Now.Me));
            string inBag = await hands.Says(hung);
            hands.Must(Prompts.IsRefusal(inBag) && inBag.Contains("in your hand"), $"with it in the bag it says \"{inBag}\"");
            await Hold(hands, kind.Tool);
            string said = await hands.Says(hung);
            hands.Must(said == kind.Does && hung.IsHeld != kind.IsClick, $"it says \"{said}\", held {hung.IsHeld}");
            float begun = Time.realtimeSinceStartup;
            try
            {
                await hands.Down(Do.Use);
                if (kind.IsClick) await hands.Up();
                await hands.Wait(kind.Seconds / 2f);
                hands.Shoot($"work {kind.Tool}");
                hands.Must(Locks.Now.State.Works[Which(kind)].Body == Me, "he is not at work halfway");
                await hands.Until("it to open", () => Night.Now.IsOpened(kind.Room), kind.Seconds);
            }
            finally { await hands.Up(); }
            float took = Time.realtimeSinceStartup - begun;
            hands.Must(Mathf.Abs(took - kind.Seconds) < 0.6f, $"it took {took:0.0} s and not {kind.Seconds}");
            hands.Must(!Bags.Now.Has(Me, kind.Tool), "the tool is not used up");
            await hands.Wait(0.5f);
            hands.Must(IsBare(hung), "it still hangs there");
            hands.Shoot($"opened {kind.Tool}");
            return $"\"{Prompts.Words(inBag)}\", then \"{said}\", {took:0.0} s";
        });
        if (!Night.Now.IsOpened(kind.Room))
        {
            Night.Now.Unlock(kind.Room);
            // As if it was used: three slots are not enough for what comes after it.
            await hands.Step($"the {kind.Tool} away", async () =>
            {
                await Hold(hands, kind.Tool);
                Bags.Now.Spend(Me);
                return "by the trial, because the lock did not open";
            });
            return;
        }
        await hands.Step($"into {NightHands.Name(kind.Room)}", async () =>
        {
            await hands.Until("the door to give way", () => !Prompts.IsRefusal(House.Now.DoorOf(room, port).Prompt), 4f);
            await hands.Through(room, port);
            hands.Shoot($"in {NightHands.Name(kind.Room)}");
            return $"from {NightHands.Name(room)}";
        });
    }

    static bool IsBare(RoomLock hung) => hung.Hangs.All(h => h == null || !h.activeSelf);

    static Task StillOpen(NightHands hands, Locks.Kind kind) => hands.Step($"{NightHands.Name(kind.Room)} is still open in night {State.Number}", async () =>
    {
        hands.Must(Night.Now.IsOpened(kind.Room), "locked again");
        (int room, int port, RoomLock hung) = await StandBefore(hands, kind);
        hands.Must(IsBare(hung), "a lock hangs on it");
        await hands.Through(room, port);
        hands.Shoot($"still open {NightHands.Name(kind.Room)}");
        return $"through the door from {NightHands.Name(room)}";
    });

    // ---- The menu and CONTINUE

    static async Task<bool> GoOn(NightHands hands)
    {
        int number = State.Number, money = State.Money, opened = State.Opened;
        await hands.Step("to the menu, and CONTINUE", async () =>
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 60f);
            await hands.Wait(1f);
            var menu = UnityEngine.Object.FindAnyObjectByType<Menu>();
            MenuPlank plank = menu.Planks.First(p => p.What == Choice.Continue);
            hands.Must(plank.gameObject.activeSelf, "there is no CONTINUE in the menu");
            (typeof(Menu).GetMethod("Use", Hidden) ?? throw new Exception("Menu has no Use any more: change TryNightTools.")).Invoke(menu, new object[] { plank });
            await hands.Until("the scene Night", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Mine.HasControl, 60f);
            await hands.Wait(1f);
            hands.Shoot("continue");
            hands.Must(State.Number == number && State.Money == money && State.Opened == opened, $"night {State.Number}, {State.Money} coins, bits {State.Opened}; it was night {number}, {money} coins, bits {opened}");
            foreach (Good good in new[] { Good.Dynamite, Good.Torch, Good.Goggles }) hands.Must(Bags.Now.State.Things.Exists(t => t.What == good), $"the {good} is gone");
            foreach (Locks.Kind kind in Locks.All) hands.Must(!WareOf(kind.Tool).gameObject.activeSelf, $"he still sells the {kind.Tool}");
            return $"night {State.Number}, {State.Money} coins, rooms {Opened()} open";
        });
        return NightHands.IsPlaying;
    }

    static async Task TakeDynamite(NightHands hands)
    {
        await hands.Step("the dynamite from the floor", async () => await hands.Take((Bags.Now.State.Things.Find(t => t.What == Good.Dynamite) ?? throw new NightHands.Trouble("there is none")).Id));
        if (!Bags.Now.Has(Me, Good.Dynamite)) Bags.Now.Give(Me, Good.Dynamite);
    }

    // ---- 4. The front door

    static async Task FrontDoor(NightHands hands)
    {
        var door = UnityEngine.Object.FindAnyObjectByType<GreatDoor>();
        Vector3 at = House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(door.transform.position);
        RoomSpot In(float far) => NightHands.FreeAt(NightRing.Hall, at + Vector3.forward * far);
        await hands.Step("the front door without dynamite", async () =>
        {
            House.Now.Bring(In(3f));
            await hands.Wait(0.5f);
            await Choose(hands, (NightHands.Mines.Find(t => t.What == Good.Dynamite).Slot + 1) % BagRules.SlotsOf(Crew.Now.Me));
            string said = await hands.Says(door);
            await hands.Push(Do.Use);
            await hands.Wait(0.3f);
            hands.Shoot("front door");
            hands.Must(Prompts.IsRefusal(said) && door.State.Left < 0f && !door.State.IsOpen, $"it says \"{said}\", fuse {door.State.Left:0.0}");
            return $"\"{Prompts.Words(said)}\"";
        });
        await hands.Step("the fuse and the bang", async () =>
        {
            await Hold(hands, Good.Dynamite);
            string said = await hands.Says(door);
            hands.Must(!Prompts.IsRefusal(said), $"with it in his hand it says \"{Prompts.Words(said)}\"");
            await hands.Push(Do.Use);
            await hands.Until("the fuse to burn", () => door.State.Left >= 0f, 1f);
            float begun = Time.realtimeSinceStartup;
            hands.Must(!Bags.Now.Has(Me, Good.Dynamite), "the dynamite is still in his hand");
            await hands.Wait(0.4f);
            hands.Shoot("fuse");
            await hands.WalkTo(In(7f), 0.4f);
            NightHands.LookAt(door.transform.position + Vector3.up * 1.6f);
            await hands.Until("the bang", () => door.State.IsOpen, 7f);
            float took = Time.realtimeSinceStartup - begun;
            await hands.Wait(0.15f);
            hands.Shoot("bang");
            hands.Must(!door.Solid.enabled, "the way is still shut");
            await hands.Wait(1.5f);
            hands.Shoot("open");
            hands.Must(Mine.HasControl, "he cannot walk after the bang");
            return $"\"{said}\", bang after {took:0.0} s";
        });
        if (!door.State.IsOpen) return;
        await hands.Step("out, the end, and the menu", async () =>
        {
            await hands.WalkTo(In(1.4f), 0.3f);
            // The porch is not on the map of the hall.
            await hands.Straight(door.transform.TransformPoint(0f, 0f, -2.2f), 0.3f);
            await hands.Until($"the end; he stands at {door.transform.InverseTransformPoint(Mine.transform.position):0.0} from the door in {NightHands.Name(NightHands.Here)}", () => door.State.IsOver, 2f);
            float begun = Time.realtimeSinceStartup;
            await hands.Wait(1f);
            hands.Shoot("the dark");
            await hands.Wait(3.5f);
            hands.Shoot("the end");
            // With the part finale there is a sheet that waits for somebody; without it the menu comes by itself.
            var home = UnityEngine.Object.FindObjectsByType<PaperButton>().FirstOrDefault(b => b.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "MAIN MENU");
            string how = home == null || !NightHands.IsPlaying ? "by itself" : "with MAIN MENU on the sheet";
            if (how != "by itself") home.Used();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 40f);
            float took = Time.realtimeSinceStartup - begun;
            await hands.Wait(1f);
            hands.Shoot("menu");
            return $"in the menu {took:0.0} s later, {how}";
        });
    }
}
