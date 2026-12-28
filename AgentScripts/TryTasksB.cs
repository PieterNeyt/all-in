using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Does tasks 13 to 24 in the scene Night: the crypt, the drug room, the dining hall, the throne room, the witch room and the two corridors. With the keyboard and the mouse that the game reads itself; as somebody who is not in a hurry. "2" behind a name: with a friend.
// bash AgentScripts/trial.sh Night TryTasksB TryTasksB.Run '["coffin,tooth,tooth2,taps,smell,smell2,table,soup,soup2,crown,duet,doll,spirit,spirit2,candles,push,push2,cases",900]' 920. Output: Temp/Shots/tasksb.txt and tasksb_*.png.
public static partial class TryTasksB
{
    const string Log = "Temp/Shots/tasksb.txt", Backup = "Night kept before the trial";
    const int Dining = 12, Arched = 2, Shrinking = 4, Crypt = 10, Drug = 11, Witch = 13, Throne = 14, Friend = 2;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly int[] All = { 20, 21, 22, 23, 24, 25, 28, 29, 26, 27, 4, 9 };

    static NightHands hands;
    static Vector2 mouse;
    static readonly HashSet<Do> keys = new HashSet<Do>();
    static RoomSpot? friend;
    static Action also;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static HunterRules Rules => (HunterRules)typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);

    static T Of<T>(object from, string name)
    {
        for (Type type = from.GetType(); type != null; type = type.BaseType)
        {
            if (type.GetField(name, Hidden | BindingFlags.Public) is FieldInfo field) return (T)field.GetValue(from);
            if (type.GetProperty(name, Hidden | BindingFlags.Public) is PropertyInfo property) return (T)property.GetValue(from);
        }
        throw new Exception($"{from.GetType()} has no {name}");
    }

    static int MineOf(object chore) => (int)chore.GetType().BaseType.GetProperty("Mine", Hidden).GetValue(chore);

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        (friend, also) = (null, null);
        keys.Clear();
        hands = new NightHands("Temp/Shots/tasksb_", seconds, Tell);
        InputSystem.onAfterUpdate += Give;
        try { await Everything(what.Split(',')); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            InputSystem.onAfterUpdate -= Give;
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "CHORES OK" : $"CHORES NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    // ---- The keyboard and the mouse, every frame

    static void Give()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        MethodInfo keyOf = typeof(NightHands).GetMethod("KeyOf", BindingFlags.Static | BindingFlags.NonPublic);
        InputState.Change(Keyboard.current, new KeyboardState(keys.Select(k => (Key)keyOf.Invoke(null, new object[] { k })).ToArray()), InputUpdateType.Dynamic);
        Vector2 per = Settings.Mouse * (float)typeof(Player).GetField("Sensitivity", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        InputState.Change(Mouse.current, new MouseState { delta = new Vector2(mouse.x / per.x, mouse.y / per.y) }, InputUpdateType.Dynamic);
    }

    static async Task Frame()
    {
        if (friend is RoomSpot at)
        {
            var playing = Of<List<int>>(Crew.Now, "playing");
            if (!playing.Contains(Friend)) playing.Add(Friend);
            Crew.Now.Hear(990 + Friend, Friend, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
        also?.Invoke();
        NightHands.State.Left = Mathf.Max(NightHands.State.Left, 200f);
        await hands.Frame();
    }

    static async Task Wait(float seconds)
    {
        for (float t = Time.time + seconds; Time.time < t;) await Frame();
    }

    static async Task Until(string what, Func<bool> isSo, float most)
    {
        for (float t = Time.time + most; !isSo(); await Frame()) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
    }

    static void Gone()
    {
        (friend, also) = (null, null);
        Of<List<int>>(Crew.Now, "playing").Remove(Friend);
    }

    // ---- The night

    static async Task Everything(string[] what)
    {
        await hands.Step("begin", async () =>
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
            await hands.Wait(0.5f);
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            await hands.Wait(0.3f);
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 12f);
            await hands.Until("the hunter to be there", () => Hunter.Now.State.Mood != HunterMood.Away, 2f);
            typeof(HunterRules).GetField("calm", Hidden).SetValue(Rules, 1e6f);
            Hunter.Now.Daze(1e6f);
            // She puts whoever is busy in her cart.
            Maid.Now.enabled = false;
            Maid.Now.State.Mood = MaidMood.Away;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            return $"night {NightHands.State.Number}";
        });
        foreach (string one in what)
        {
            ChoreDealer.Tonight(All);
            foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
            await Wait(0.3f);
            switch (one)
            {
                case "table": await hands.Step("table", Table); break;
                case "soup": await hands.Step("soup alone", () => Soup(false)); break;
                case "soup2": await hands.Step("soup with a friend", () => Soup(true)); break;
                case "candles": await hands.Step("candles", Candles); break;
                case "coffin": await hands.Step("coffin", Coffin); break;
                case "tooth": await hands.Step("tooth alone, with the cork", () => Tooth(false)); break;
                case "tooth2": await hands.Step("tooth with a friend at his mouth", () => Tooth(true)); break;
                case "taps": await hands.Step("taps", Taps); break;
                case "smell": await hands.Step("bottles alone", () => Smell(false)); break;
                case "smell2": await hands.Step("bottles with a friend at the card", () => Smell(true)); break;
                case "crown": await hands.Step("crown", Crown); break;
                case "duet": await hands.Step("duet", Duet); break;
                case "doll": await hands.Step("doll", Doll); break;
                case "spirit": await hands.Step("spirit alone", () => Spirit(false)); break;
                case "spirit2": await hands.Step("spirit with a friend", () => Spirit(true)); break;
                case "push": await hands.Step("walls alone", () => Push(false)); break;
                case "push2": await hands.Step("walls with a friend", () => Push(true)); break;
                case "cases": await hands.Step("caught, dealt again, not of tonight", Cases); break;
                default: await Deep(one); break;
            }
            mouse = Vector2.zero;
            keys.Clear();
            Gone();
        }
    }

    static T Chore<T>(int room) where T : Component => House.Now.Rooms[room].GetComponentInChildren<T>(true);
    static Handle HandleOf(Component owner, int number) => House.Now.Rooms[owner.GetComponent<Chore>().Room].GetComponentsInChildren<Handle>(true).First(h => h.Owner == owner && h.Number == number);

    // Goes there, looks at it and keeps the key down.
    static async Task Grab(Component owner, int number)
    {
        string said = await hands.Says(HandleOf(owner, number));
        if (Prompts.IsRefusal(said)) throw new NightHands.Trouble($"it says \"{Prompts.Words(said)}\"");
        keys.Add(Do.Use);
        await Frame();
        await Frame();
    }

    static async Task Release()
    {
        mouse = Vector2.zero;
        keys.Clear();
        await Wait(0.15f);
    }

    // A letter of the friend.
    static void As(object chore, HeldWish what, int which, float to = 0f, Vector2 by = default) => chore.GetType().GetMethod("Judge", Hidden).Invoke(chore, new object[] { new HeldAsk { What = what, Which = which, To = to, By = by }, Friend });

    static Vector3 StandOf(object chore, int handle) => (Vector3)chore.GetType().GetMethod("Stand", Hidden).Invoke(chore, new object[] { handle });

    static async Task Enter(int room, string name)
    {
        House.Now.Bring(NightHands.Inside(room));
        await Wait(1.2f);
        hands.Shoot(name + " begin");
        await Wait(0.2f);
    }

    static async Task End(int task, string name)
    {
        await Until("the task to be done", () => Chores.Now.IsDone(task), 4f);
        await Release();
        await Wait(1.2f);
        hands.Shoot(name + " done");
        await Wait(0.3f);
    }

    static void Limit(float begun, float most, int task)
    {
        if (Time.time - begun > most) throw new NightHands.Trouble($"after {most} s at {Chores.Now.Progress(task):0.00}");
    }

    // ---- The dining hall

    static async Task<string> Table()
    {
        var chore = Chore<LayTable>(Dining);
        await Enter(Dining, "table");
        House.Now.Bring(new RoomSpot(Dining, new Vector3(6.4f, 0f, 1.4f), 90f));
        await Wait(0.5f);
        float begun = Time.time;
        int served = 0, broken = 0;
        while (!chore.IsDone)
        {
            await hands.Click(HandleOf(chore, 0));
            await Until("to carry a plate", () => (chore.State.Carries >> Me & 1) != 0, 1f);
            await Wait(0.3f);
            if (served < 2) hands.Shoot($"table carried {served}");
            Vector3 here = NightHands.At.At;
            int next = served == 1 && broken == 0 ? chore.State.Order[2] : chore.State.Order.First(i => (chore.State.Laid >> i & 1) == 0);
            string said = await hands.Says(HandleOf(chore, next + 1));
            if ((chore.State.Carries >> Me & 1) == 0)
            {
                broken++;
                continue;
            }
            if (served == 1) hands.Shoot("table before a guest");
            await hands.Click(HandleOf(chore, next + 1));
            if (next != chore.State.Order[served])
            {
                await Until("the plate to be thrown", () => chore.State.Broken > broken, 1f);
                broken = chore.State.Broken;
                hands.Shoot("table too early");
                continue;
            }
            await Until("the guest to be served", () => (chore.State.Laid >> next & 1) != 0, 1f);
            await Wait(0.3f);
            if (served == 0) hands.Shoot("table served");
            served++;
            Limit(begun, 150f, 24);
        }
        float took = Time.time - begun;
        House.Now.Bring(new RoomSpot(Dining, new Vector3(4.2f, 0f, -7.5f), -20f));
        await End(24, "table");
        return $"{served} served in {took:0} s, {broken} fell";
    }

    static async Task<string> Soup(bool isTwo)
    {
        var chore = Chore<SoupKettle>(Dining);
        await Enter(Dining, "soup");
        if (isTwo)
        {
            also = () =>
            {
                if (!chore.IsOpen) return;
                Vector3 at = StandOf(chore, 1);
                friend = new RoomSpot(Dining, at, chore.Pot.localEulerAngles.y);
                if (chore.Holder(1) < 0) As(chore, HeldWish.Grab, 1);
                bool isWalking = chore.Holder(0) >= 0;
                if ((chore.State.Pulls >> 1 & 1) != 0 != isWalking) As(chore, HeldWish.Move, 1, isWalking ? 1f : 0f);
            };
            friend = new RoomSpot(Dining, StandOf(chore, 1), 180f);
        }
        House.Now.Bring(new RoomSpot(Dining, new Vector3(-5f, 0f, 3.5f), 0f));
        await Wait(0.5f);
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have it", () => MineOf(chore) == 0, 1f);
        int shot = 0;
        while (!chore.IsDone)
        {
            keys.Add(Do.Forward);
            Transform pot = chore.Pot;
            NightHands.LookAt(pot.position + pot.forward * 1.6f + Vector3.up * 0.4f);
            if (chore.State.Much > shot * 0.24f + 0.05f) hands.Shoot($"soup {(isTwo ? "two" : "alone")} {shot++}");
            // Lets go once, halfway.
            if (!isTwo && shot == 3 && chore.State.Much > 0.5f && chore.State.Much < 0.51f)
            {
                await Release();
                await Wait(0.6f);
                await Grab(chore, 0);
                await Until("to have it again", () => MineOf(chore) == 0, 1f);
            }
            Limit(begun, 130f, 25);
            await Frame();
        }
        float took = Time.time - begun;
        await End(25, "soup");
        return $"{took:0} s, fell {chore.State.Falls} times";
    }

    // ---- The arched corridor

    static async Task<string> Candles()
    {
        var chore = Chore<WindCandles>(Arched);
        await Enter(Arched, "candles");
        float begun = Time.time;
        int lit = 0, shields = 0;
        bool Has(int bits, int i) => (bits >> i & 1) != 0;
        bool isDark = false;
        void Watch()
        {
            float since = Of<float>(chore, "since");
            if (since > 2f && since < 2.6f && !isDark) hands.Shoot($"candles dark {chore.State.Gusts}");
            isDark = since > 2f && since < 2.6f;
        }
        also = Watch;
        while (!chore.IsDone)
        {
            Limit(begun, 150f, 4);
            // First one gust, to see that it still blows; then the hatch.
            if (chore.State.Gusts > 0 && chore.State.Open >= 0)
            {
                int hatch = chore.State.Open;
                await Grab(chore, 4 + hatch);
                await Wait(0.4f);
                hands.Shoot($"candles hatch {hatch}");
                await Until("the hatch to be shut", () => chore.State.Open != hatch, 3f);
                await Release();
                continue;
            }
            Vector3 here = NightHands.At.At;
            int[] young = Enumerable.Range(0, 4).Where(i => Has(chore.State.Lit, i) && !Has(chore.State.Steady, i)).ToArray();
            // Hears the whistle: back to the one he can still reach.
            if (Of<float>(chore, "since") < 1.7f && young.Length > 0 && young.OrderBy(i => (StandOf(chore, i) - here).magnitude).First() is int near && (StandOf(chore, near) - here).magnitude < 3f)
            {
                await Grab(chore, near);
                shields++;
                await Wait(0.4f);
                hands.Shoot($"candles shield {shields}");
                for (float t = Time.time + 3f; Time.time < t && !Has(chore.State.Steady, near);) await Frame();
                await Release();
                continue;
            }
            int[] dark = Enumerable.Range(0, 4).Where(i => !Has(chore.State.Lit, i)).ToArray();
            if (dark.Length == 0)
            {
                await Frame();
                continue;
            }
            int next = dark.OrderBy(i => (StandOf(chore, i) - here).magnitude).First();
            await Grab(chore, next);
            if (lit == 0)
            {
                await Wait(0.45f);
                hands.Shoot("candles lighting");
            }
            await Until("it to burn", () => Has(chore.State.Lit, next), 2.5f);
            await Release();
            lit++;
        }
        float took = Time.time - begun;
        also = null;
        House.Now.Bring(NightHands.Inside(Arched));
        await End(4, "candles");
        return $"lit {lit}, shielded {shields}, {chore.State.Gusts} winds, {took:0} s";
    }

    // ---- The crypt

    static async Task<string> Coffin()
    {
        var chore = Chore<LyingCoffin>(Crypt);
        await Enter(Crypt, "coffin");
        hands.Must(Prompts.IsRefusal(chore.PromptOf(0)), "the coffin can be nailed without a nail");
        for (int i = 0; i < chore.Lying.Length; i++)
        {
            if ((chore.State.Lie >> i & 1) == 0) continue;
            Vector3 lies = House.Now.Rooms[Crypt].transform.InverseTransformPoint(chore.Lying[i].position);
            hands.Must(!Physics.CheckSphere(chore.Lying[i].position + Vector3.up * 0.45f, 0.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"candle {i} stands in something");
            House.Now.Bring(new RoomSpot(Crypt, new Vector3(lies.x * 0.85f, 0f, lies.z + (lies.z > 0f ? -0.8f : 0.8f)), lies.z > 0f ? 0f : 180f));
            await Wait(0.3f);
            await hands.Click(HandleOf(chore, i + 1));
            hands.Shoot($"coffin candle {i}");
            await Until("to have the nail", () => (chore.State.Taken >> i & 1) != 0, 1f);
        }
        float begun = Time.time, before = 0f, swing = 0f;
        bool isBack = false;
        int nail = -1;
        while (!chore.IsDone)
        {
            Limit(begun, 120f, 20);
            int next = Of<int>(chore, "Next");
            if (next != nail)
            {
                await Release();
                Transform spot = chore.Spots[next];
                Vector3 at = House.Now.Rooms[Crypt].transform.InverseTransformPoint(spot.position - spot.forward * 0.6f);
                House.Now.Bring(new RoomSpot(Crypt, new Vector3(at.x, 0f, at.z), 0f));
                await Wait(0.4f);
                await Grab(chore, 0);
                await Until("to have the hammer", () => chore.State.Nailer == Me, 1f);
                hands.Shoot($"coffin nail {nail = next}");
            }
            (before, swing) = (swing, Of<float>(chore, "swing"));
            if (swing > 55f) isBack = true;
            if (swing <= 0f) isBack = false;
            bool isShut = Of<bool>(chore, "IsShut");
            mouse = new Vector2(0f, !isShut ? 0f : isBack ? -120f * Time.deltaTime : 60f * Time.deltaTime);
            if (!isShut && before != swing) hands.Shoot("coffin lid up");
            await Frame();
        }
        float took = Time.time - begun;
        await End(20, "coffin");
        await Wait(2f);
        return $"{took:0} s, {chore.State.Blows} blows, {chore.State.Heaves} heaves";
    }

    static async Task<string> Tooth(bool isTwo)
    {
        var chore = Chore<ToothPull>(Crypt);
        await Enter(Crypt, "tooth");
        float begun = Time.time;
        if (isTwo)
        {
            also = () =>
            {
                if (!chore.IsOpen) return;
                friend = new RoomSpot(Crypt, StandOf(chore, ToothPull.Mouth), 0f);
                if (chore.Holder(ToothPull.Mouth) < 0) As(chore, HeldWish.Grab, ToothPull.Mouth);
                else if (chore.State.Open < 1f) As(chore, HeldWish.Move, ToothPull.Mouth, 1f);
            };
            await Until("his mouth to be open", () => chore.State.Open >= 1f, 4f);
        }
        else
        {
            await hands.Click(HandleOf(chore, ToothPull.Mouth));
            await Until("the cork", () => chore.State.IsCorked, 1f);
        }
        await Grab(chore, ToothPull.Pliers);
        await Until("to have the pliers", () => MineOf(chore) == ToothPull.Pliers, 1f);
        await Wait(0.6f);
        hands.Shoot("tooth pliers");
        bool hasBitten = false;
        while (!chore.IsDone)
        {
            Limit(begun, 60f, 21);
            // The friend lets go once: nothing may be lost.
            if (isTwo && !hasBitten && chore.State.Much > 0.35f)
            {
                hasBitten = true;
                float much = chore.State.Much;
                mouse = Vector2.zero;
                As(chore, HeldWish.Drop, ToothPull.Mouth);
                await Wait(0.2f);
                hands.Shoot("tooth bitten");
                hands.Must(chore.State.Bites == 1 && chore.State.Much == much, $"{chore.State.Bites} bites, and {much:0.00} became {chore.State.Much:0.00}");
                await Until("his mouth to be open again", () => chore.State.Open >= 1f, 2f);
            }
            bool isLoose = Of<bool>(chore, "IsLoose");
            int side = Of<int>(chore, "side");
            mouse = isLoose ? new Vector2(0f, 60f * Time.deltaTime) : new Vector2((side > 0 ? -70f : 70f) * Time.deltaTime, 0f);
            await Frame();
        }
        float took = Time.time - begun;
        await Wait(0.9f);
        hands.Shoot("tooth thanks");
        await End(21, "tooth");
        return $"{took:0} s";
    }

    // ---- The drug room

    static async Task<string> Taps()
    {
        var chore = Chore<BrewTaps>(Drug);
        await Enter(Drug, "taps");
        float begun = Time.time;
        for (int half = 0; half < BrewTaps.Bottles * 2; half++)
        {
            await Release();
            await Wait(0.4f);
            await Grab(chore, chore.RightTap);
            await Until("to be at the tap", () => chore.State.User == Me, 1f);
            bool isShot = false;
            while (!chore.IsDone && chore.State.User == Me)
            {
                Limit(begun, 120f, 22);
                float foam = Of<float>(chore, "foam"), turn = Of<float>(chore, "turn"), goal = foam > 0.4f ? 0.45f : 0.75f;
                mouse = new Vector2(Mathf.Clamp((goal - turn) * 80f, -90f * Time.deltaTime, 90f * Time.deltaTime), 0f);
                if (!isShot && Chores.Now.Progress(22) * BrewTaps.Bottles * 2 - half > 0.8f)
                {
                    isShot = true;
                    hands.Shoot($"taps half {half}");
                }
                await Frame();
            }
        }
        float took = Time.time - begun;
        await End(22, "taps");
        return $"{took:0} s, {chore.State.Spills} over, {chore.State.Wrongs} wrong";
    }

    static async Task<string> Smell(bool isTwo)
    {
        var chore = Chore<SmellChore>(Drug);
        await Enter(Drug, "smell");
        if (isTwo) friend = new RoomSpot(Drug, House.Now.Rooms[Drug].transform.InverseTransformPoint(chore.Cards[0].transform.position + Vector3.forward * 0.8f), 180f);
        await Wait(0.3f);
        hands.Must(chore.NearCard.activeSelf != isTwo, "the card beside the bottles is only for whoever is alone");
        float begun = Time.time;
        for (int bottle = 0; bottle < SmellChore.Bottles; bottle++)
        {
            await hands.Click(HandleOf(chore, bottle));
            await Until("to have the bottle", () => chore.State.Body == Me, 1f);
            await Wait(2f);
            hands.Shoot($"smell vision {bottle}");
            // Once in the wrong hole.
            if (bottle == 1)
            {
                int wrong = Enumerable.Range(0, SmellChore.Signs).First(i => chore.State.Holes[i] < 0 && i != chore.RightHole);
                await hands.Click(HandleOf(chore, SmellChore.Bottles + wrong));
                await Until("it to come back", () => chore.State.Wrongs == 1, 1f);
                await Wait(0.8f);
                hands.Shoot("smell wrong");
                hands.Must(Mathf.Abs(chore.State.Much - 0.25f) < 0.01f, $"a mistake cost something: {chore.State.Much:0.00}");
                await hands.Click(HandleOf(chore, bottle));
                await Until("to have the bottle again", () => chore.State.Body == Me, 1f);
            }
            await hands.Click(HandleOf(chore, SmellChore.Bottles + chore.RightHole));
            await Until("it to stand there", () => chore.State.Body < 0, 1f);
        }
        float took = Time.time - begun;
        await End(23, "smell");
        return $"{took:0} s";
    }

    // ---- The throne room

    static async Task<string> Crown()
    {
        var chore = Chore<CrownChore>(Throne);
        await Enter(Throne, "crown");
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have it", () => chore.State.Holder == Me, 1f);
        bool isShot = false;
        while (!chore.IsDone)
        {
            Limit(begun, 90f, 28);
            mouse = new Vector2(Mathf.Sin(Time.time * 9f) * 150f * Time.deltaTime, 0f);
            if (!isShot && chore.Behind.gameObject.activeSelf)
            {
                isShot = true;
                await Wait(0.4f);
                hands.Shoot("crown somebody in the shine");
            }
            await Frame();
        }
        float took = Time.time - begun;
        await End(28, "crown");
        hands.Must(isShot, "nobody was seen in the shine");
        return $"{took:0} s";
    }

    static async Task<string> Duet()
    {
        var chore = Chore<DuetChore>(Throne);
        await Enter(Throne, "duet");
        float begun = Time.time;
        while (!chore.IsDone)
        {
            Limit(begun, 90f, 29);
            if (chore.State.IsCalling || chore.State.Round >= DuetChore.Rounds)
            {
                await Frame();
                continue;
            }
            int note = chore.State.Tune[chore.State.Step], step = chore.State.Step, round = chore.State.Round;
            await Grab(chore, note / 2);
            await Wait(note % 2 == 1 ? 0.95f : 0.2f);
            await Release();
            await Until("the note to count", () => chore.State.Step != step || chore.State.Round != round || chore.State.Wrongs > 0, 1.5f);
        }
        float took = Time.time - begun;
        await End(29, "duet");
        return $"{took:0} s, {chore.State.Wrongs} wrong";
    }

    // ---- The witch room

    static async Task<string> Doll()
    {
        var chore = Chore<DollChore>(Witch);
        await Enter(Witch, "doll");
        float moved = await Pricked(chore);
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have the needle", () => MineOf(chore) == 0, 1f);
        await Wait(0.6f);
        hands.Shoot("doll needle");
        bool hasPricked = false;
        while (!chore.IsDone)
        {
            Limit(begun, 90f, 26);
            int step = Of<int>(chore, "Step");
            // Once beside the line.
            if (step == 4 && !hasPricked)
            {
                for (float t = Time.time + 2f; Time.time < t && chore.State.Pricks == 1; await Frame()) mouse = new Vector2(0f, 60f * Time.deltaTime);
                hasPricked = true;
                mouse = Vector2.zero;
                hands.Shoot("doll pricked");
                hands.Must(chore.State.Pricks == 2 && Mathf.Abs(chore.State.Much - 0.4f) < 0.01f, $"{chore.State.Pricks} pricks at {chore.State.Much:0.00}");
                await Wait(1f);
            }
            Vector2 off = DollChore.Hole(Mathf.Min(step + 1, DollChore.Stitches)) - Of<Vector2>(chore, "needle");
            mouse = Vector2.ClampMagnitude(off / 0.0032f, 26f * Time.deltaTime);
            await Frame();
        }
        float took = Time.time - begun;
        await Wait(1.5f);
        await End(26, "doll");
        return $"{took:0} s, {chore.State.Pricks} pricks, it is body {chore.State.Whose}; a prick moved him {moved:0.00} m";
    }

    // The friend sews, so it is this player who feels it.
    static async Task<float> Pricked(DollChore chore)
    {
        friend = new RoomSpot(Witch, StandOf(chore, 0), 0f);
        await Wait(0.3f);
        As(chore, HeldWish.Grab, 0);
        await Until("the doll to be this player", () => chore.State.Whose == Me, 1f);
        RoomSpot before = NightHands.At;
        As(chore, HeldWish.Move, 0);
        await Wait(1f);
        RoomSpot after = NightHands.At;
        float moved = (after.At - before.At).magnitude;
        hands.Must(after.Room == before.Room && moved > 0.3f && moved < 0.8f && Mathf.Abs(after.At.y - before.At.y) < 0.2f, $"the prick moved him {moved:0.00} m");
        Gone();
        await Until("the needle to be free", () => chore.Holder(0) < 0, 1f);
        return moved;
    }

    static async Task<string> Spirit(bool isTwo)
    {
        var chore = Chore<SpiritBoard>(Witch);
        await Enter(Witch, "spirit");
        if (isTwo)
        {
            float untilTell = 0f;
            also = () =>
            {
                if (!chore.IsOpen) return;
                friend = new RoomSpot(Witch, StandOf(chore, 1), 0f);
                if (chore.Holder(1) < 0) As(chore, HeldWish.Grab, 1);
                if ((untilTell -= Time.deltaTime) > 0f) return;
                untilTell = 0.08f;
                As(chore, HeldWish.Move, 1, 0f, Vector2.ClampMagnitude(chore.Goal - chore.State.Glass, 0.012f));
            };
            friend = new RoomSpot(Witch, StandOf(chore, 1), 0f);
            await Wait(0.3f);
        }
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have it", () => MineOf(chore) == 0, 1f);
        await Wait(0.6f);
        hands.Shoot("spirit begins");
        while (!chore.IsDone)
        {
            Limit(begun, 90f, 27);
            mouse = Vector2.ClampMagnitude((chore.Goal - chore.State.Glass) / 0.006f, 30f * Time.deltaTime);
            await Frame();
        }
        float took = Time.time - begun;
        await Release();
        for (int i = 0; i < 3; i++)
        {
            await Wait(1.8f);
            hands.Shoot($"spirit answers {i}");
        }
        await End(27, "spirit");
        return $"{took:0} s, over the edge {chore.State.Falls} times";
    }

    // ---- The shrinking corridor

    static async Task<string> Push(bool isTwo)
    {
        var chore = Chore<PushWalls>(Shrinking);
        await Enter(Shrinking, "push");
        if (isTwo)
        {
            also = () =>
            {
                if (!chore.IsOpen) return;
                friend = new RoomSpot(Shrinking, StandOf(chore, 1), -90f);
                if (chore.Holder(1) < 0) As(chore, HeldWish.Grab, 1);
                bool isNow = chore.State.Far[1] <= chore.State.Far[0] + 0.05f;
                if ((chore.State.Pushes >> 1 & 1) != 0 != isNow) As(chore, HeldWish.Move, 1, isNow ? 1f : 0f);
            };
            friend = new RoomSpot(Shrinking, StandOf(chore, 1), -90f);
        }
        float begun = Time.time;
        int side = 0, shot = 0;
        while (!chore.IsDone)
        {
            Limit(begun, 90f, 9);
            float[] far = chore.State.Far;
            if (!isTwo && (far[side] >= 1f || far[side] - far[1 - side] > 0.4f))
            {
                await Release();
                side = 1 - side;
            }
            if (MineOf(chore) != side)
            {
                if (far[side] >= 1f)
                {
                    await Frame();
                    continue;
                }
                keys.Clear();
                await Grab(chore, side);
                await Until("to lean on it", () => MineOf(chore) == side, 1f);
            }
            NightHands.LookAt(Mine.Eye.position + House.Now.Rooms[Shrinking].transform.right * (side == 0 ? 3f : -3f));
            if (isTwo && far[0] > far[1] + 0.08f) keys.Remove(Do.Back);
            else keys.Add(Do.Back);
            if (shot < 3 && chore.State.Much > 0.1f + 0.42f * shot) hands.Shoot($"push {(isTwo ? "two" : "alone")} {shot++}");
            await Frame();
        }
        float took = Time.time - begun;
        also = null;
        await End(9, "push");
        return $"{took:0} s, shoved {chore.State.Shoves} times";
    }

    // ---- What can go wrong

    static async Task<string> Cases()
    {
        var chore = Chore<PushWalls>(Shrinking);
        CastleWith(Shrinking);
        House.Now.Bring(NightHands.Inside(Shrinking));
        await Wait(0.8f);
        await Grab(chore, 0);
        await Until("to have it", () => chore.State.Hold[0] == Me, 1f);
        friend = new RoomSpot(Shrinking, StandOf(chore, 0) + Vector3.back * 0.5f, 0f);
        await Wait(0.3f);
        As(chore, HeldWish.Grab, 0);
        hands.Must(chore.State.Hold[0] == Me, "the friend takes it away");
        Night.Now.Tie(Me);
        await Until("to lose it when caught", () => chore.State.Hold[0] < 0, 2f);
        keys.Clear();
        await Wait(0.3f);
        As(chore, HeldWish.Grab, 0);
        hands.Must(chore.State.Hold[0] == Friend, "the friend cannot go on");
        friend = new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 3f), 0f);
        await Wait(0.5f);
        hands.Must(chore.State.Hold[0] < 0, "he is gone and still has it");
        // Half done and dealt again, as for whoever comes the next night.
        Chores.Now.DealOf(9).Done = 0.55f;
        chore.State.Night = -1;
        await Wait(0.4f);
        hands.Must(Mathf.Abs(chore.State.Far[0] - 0.55f) < 0.01f, $"the walls stand at {chore.State.Far[0]:0.00}, not at 0.55");
        ChoreDealer.Tonight(24);
        await Wait(0.4f);
        hands.Must(!chore.IsOpen, "it can be done on a night that is not its own");
        return "";
    }
}
