using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The treatment for two and the things that go on by themselves in the torture room, the kitchen and the cellar, in the scene Night. A friend who is only moved by this script sits or turns.
// bash AgentScripts/trial.sh Night TryRoomScares TryRoomScares.Run '["sits,turns,empty,demon,slippers,bell,orders,hand,rocker",300]' 320. Output: Temp/Shots/scares.txt and scares_*.png.
public static class TryRoomScares
{
    const string Log = "Temp/Shots/scares.txt", SaveKey = "Night kept by name", Backup = "Night kept before the scares";
    const int Friend = 2;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static NightHands hands;
    static RoomSpot? friend;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static ShockChair Shock => ShockChair.Now;
    static Transform RoomOf(int room) => House.Now.Rooms[room].transform;
    static Vector3 In(int room, Transform thing) => RoomOf(room).InverseTransformPoint(thing.position);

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
        hands = new NightHands("Temp/Shots/scares_", seconds, Tell);
        friend = null;
        try
        {
            await hands.Step("begin", Begin);
            foreach (string one in what.Split(','))
            {
                await hands.Step(one, StepOf(one));
                friend = null;
                Playing.Remove(Friend);
            }
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            Application.logMessageReceived -= Hear;
            Playing.Remove(Friend);
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        foreach (string error in errors.Distinct().Take(6)) Tell("ERROR " + error);
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "SCARES OK" : $"SCARES NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static Func<Task<string>> StepOf(string one) => one switch
    {
        "sits" => Sits, "turns" => Turns, "empty" => Empty, "demon" => Demon, "slippers" => Slippers, "bell" => Bell, "orders" => Orders, "hand" => Hand, "rocker" => Rocker,
        _ => throw new ArgumentException($"There is no {one}."),
    };

    static async Task<string> Begin()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        int[] rooms = { NightRing.Torture, NightRing.Kitchen, NightRing.Cellar };
        for (uint seed = 1; !rooms.All(r => NightRing.IsThere(NightHands.State.Order, r)); seed++)
        {
            hands.Must(seed < 200, "no castle has all three rooms");
            NightHands.State.Order = House.Now.Deal(seed, NightHands.State.Opened);
        }
        await Wait(0.5f);
        return $"order {string.Join(" ", NightHands.State.Order)}";
    }

    // ---- The friend

    static List<int> Playing => (List<int>)typeof(Crew).GetField("playing", Hidden).GetValue(Crew.Now);

    // Said again every frame, as another computer would.
    static async Task Frame()
    {
        if (friend is RoomSpot at)
        {
            if (!Playing.Contains(Friend)) Playing.Add(Friend);
            Crew.Now.Hear(990 + Friend, Friend, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
        await hands.Frame();
    }

    static async Task Wait(float seconds)
    {
        for (float t = Time.time + seconds; Time.time < t;) await Frame();
    }

    static async Task Until(string what, Func<bool> isSo, float seconds)
    {
        for (float t = Time.time + seconds; !isSo(); await Frame())
            if (Time.time > t) throw new NightHands.Trouble($"waited {seconds} s for {what}");
    }

    static void As(ShockWhat what) => typeof(ShockChair).GetMethod("Judge", Hidden).Invoke(Shock, new object[] { new ShockAsk { What = what }, Friend });

    static MonoBehaviour TouchOf(string name) => UnityEngine.Object.FindObjectsByType<Handle>(FindObjectsInactive.Include).First(h => h.name == name);

    static async Task Stand(int room, Vector3 at, Vector3 looksAt)
    {
        House.Now.Bring(NightHands.FreeAt(room, at));
        await Wait(0.4f);
        NightHands.LookAt(RoomOf(room).TransformPoint(looksAt));
        await Frame();
    }

    static async Task Shoot(string name)
    {
        hands.Shoot(name);
        await Frame();
    }

    static void IsLoose(string when) => hands.Must(!Mine.IsTied && Mine.Seated == 0f && Mine.EyeAt == null && Mine.HasControl, $"he is stuck {when}");

    // ---- The torture room

    static async Task<string> SitDown()
    {
        await Until("it to be cool", () => !Shock.State.IsCooling, 6f);
        await Stand(NightRing.Torture, In(NightRing.Torture, Shock.UpAt), In(NightRing.Torture, Shock.Chair) + Vector3.up);
        string said = await hands.Click(TouchOf("Touch the seat"));
        await Until("to sit", () => Shock.State.Sits == Me && Mine.IsTied, 1f);
        await Wait(0.7f);
        return said;
    }

    static async Task<string> Sits()
    {
        string said = await SitDown();
        await Shoot("sits");
        float begun = Time.time;
        await hands.Down(Do.Use);
        await Until("to get up", () => !Mine.IsTied, 0.5f);
        float took = Time.time - begun;
        await hands.Up();
        await Wait(0.3f);
        IsLoose("after getting up");
        hands.Must(Shock.State.Sits < 0, "the chair is still taken");

        await SitDown();
        friend = new RoomSpot(NightRing.Torture, In(NightRing.Torture, Shock.StandAt), Shock.StandAt.eulerAngles.y - RoomOf(NightRing.Torture).eulerAngles.y);
        await Wait(0.3f);
        As(ShockWhat.Grab);
        await Until("half of it", () => Shock.State.Much > 0.6f, 5f);
        await Shoot("sits at 60");
        await Until("to be thrown out", () => !Mine.IsTied, 3f);
        await Shoot("thrown out");
        await Wait(1.8f);
        IsLoose("after he was thrown out");
        return $"\"{said}\", up again in {took:0.00} s, thrown {Shock.State.Thrown}, now {(Mine.transform.position - Shock.Chair.position).magnitude:0.0} m from the chair";
    }

    static async Task<string> Turns()
    {
        await Until("it to be cool", () => !Shock.State.IsCooling, 6f);
        friend = new RoomSpot(NightRing.Torture, In(NightRing.Torture, Shock.UpAt), 0f);
        await Wait(0.4f);
        As(ShockWhat.Sit);
        await Stand(NightRing.Torture, In(NightRing.Torture, Shock.StandAt), In(NightRing.Torture, Shock.Wheel));
        await Shoot("the friend sits");
        string said = await hands.Says(TouchOf("Touch the wheel"));
        int thrown = Shock.State.Thrown;
        await hands.Down(Do.Use);
        await Until("to turn", () => Shock.State.Works == Me, 1f);
        NightHands.LookAt(Shock.Chair.position + Vector3.up);
        await Until("a little", () => Shock.State.Much > 0.25f, 3f);
        await Shoot("turns at 25");
        await Until("a lot", () => Shock.State.Much > 0.8f, 5f);
        await Shoot("turns at 80");
        await Until("him to fly", () => Shock.State.Thrown > thrown, 3f);
        await hands.Up();
        await Wait(0.3f);
        hands.Must(Shock.State.Sits < 0 && Shock.State.Works < 0, "somebody still has it");
        return $"\"{said}\"";
    }

    static async Task<string> Empty()
    {
        await Until("it to be cool", () => !Shock.State.IsCooling, 6f);
        await Stand(NightRing.Torture, In(NightRing.Torture, Shock.StandAt), In(NightRing.Torture, Shock.Wheel));
        await hands.Says(TouchOf("Touch the wheel"));
        int empty = Shock.State.Empty;
        await hands.Down(Do.Use);
        await Until("the scream", () => Shock.State.Empty > empty, 7f);
        await hands.Up();
        await Shoot("nobody sat in it");
        await Wait(3f);
        NightHands.LookAt(Shock.Cage.position + Vector3.down * 3.5f);
        await Wait(0.3f);
        await Shoot("who claps");
        return "look whether he in the cage looks at you";
    }

    // Everything that takes him out without his own key.
    static async Task<string> Demon()
    {
        await SitDown();
        // Within one frame, so that the night itself does not see it.
        NightHands.State.Phase = NightPhase.Demon;
        typeof(ShockChair).GetMethod("Decide", Hidden).Invoke(Shock, new object[] { 0f });
        typeof(ShockChair).GetMethod("LateUpdate", Hidden).Invoke(Shock, null);
        bool isLoose = !Mine.IsTied;
        NightHands.State.Phase = NightPhase.Out;
        hands.Must(isLoose, "he still sits when the night goes on");
        await Wait(0.3f);
        IsLoose("after another phase");

        await SitDown();
        HunterMood mood = Hunter.Now.State.Mood;
        RoomSpot where = Hunter.Now.State.At;
        (Hunter.Now.State.Mood, Hunter.Now.State.At) = (HunterMood.Wanders, NightHands.Inside(NightRing.Torture));
        await Until("to be loose when he comes in", () => !Mine.IsTied, 0.5f);
        (Hunter.Now.State.Mood, Hunter.Now.State.At) = (mood, where);
        await Wait(0.3f);
        IsLoose("after the demon");

        await SitDown();
        House.Now.Bring(NightHands.Inside(NightRing.Kitchen));
        await Wait(0.5f);
        await Until("to be loose in another room", () => !Mine.IsTied, 1f);
        IsLoose("after he was brought away");
        return "loose every time";
    }

    static async Task<string> Slippers()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<WaitingSlippers>();
        await Stand(NightRing.Torture, In(NightRing.Torture, game.Drum) + Vector3.right * 1.2f, In(NightRing.Torture, game.Drum));
        await hands.Click(TouchOf("Touch the numbers"));
        await Shoot("take a number");
        Vector3 home = game.State.At;
        await Stand(NightRing.Torture, new Vector3(0f, 0f, 0.8f), new Vector3(8f, 1.6f, 0.8f));
        await Until("them to come", () => game.State.Arrived > 0, 25f);
        int steps = game.State.Steps;
        NightHands.LookAt(game.Slippers.position);
        await Wait(0.3f);
        await Shoot("behind him");
        Vector3 at = game.State.At;
        await Wait(3f);
        hands.Must(game.State.At == at, "they move while somebody looks");
        NightHands.LookAt(Mine.Eye.position + RoomOf(NightRing.Torture).right * 5f);
        await Until("them to go home", () => game.State.At == home, 15f);
        return $"{steps} steps";
    }

    // ---- The kitchen

    static async Task<string> Bell()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<ServiceBell>();
        await Stand(NightRing.Kitchen, In(NightRing.Kitchen, game.Bell) + new Vector3(0.3f, 0f, -1.1f), In(NightRing.Kitchen, game.Bell));
        string said = await hands.Click(TouchOf("Touch the bell"));
        NightHands.LookAt(game.Out.position);
        float rang = Time.time;
        foreach (float t in new[] { 1.8f, 2.4f, 3.1f, 3.8f })
        {
            await Until("the next moment", () => Time.time > rang + t, 3f);
            await Shoot($"service at {t:0.0}");
        }
        await Wait(5.2f);
        hands.Must(game.Dish.gameObject.activeSelf && !game.Hand.gameObject.activeSelf, "there is no dish, or the hand is still there");
        await Shoot("served");
        return $"\"{said}\"";
    }

    static async Task<string> Orders()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<OrderSlips>();
        friend = new RoomSpot(NightRing.Kitchen, new Vector3(0f, 0f, 0f), 0f);
        await Stand(NightRing.Kitchen, new Vector3(2.5f, 0f, 2.9f), In(NightRing.Kitchen, game.Slips[1]));
        await Wait(1.2f);
        await Shoot("orders");
        hands.Must(game.Slips.Count(s => s.gameObject.activeSelf) == 2, "there is not one slip for each");
        return string.Join(" / ", game.Words.SelectMany(w => w.GetComponentsInChildren<Written>()).Select(w => w.Words));
    }

    // ---- The cellar

    static async Task<string> Hand()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<NicheHand>();
        Transform room = RoomOf(NightRing.Cellar);
        Vector3 niche = In(NightRing.Cellar, game.Hand);
        await Stand(NightRing.Cellar, niche + Vector3.back * 1.1f, niche + Vector3.up * 1.2f);
        await Shoot("the hand");
        string said = await hands.Click(TouchOf("Touch the hand"));
        await Wait(1f);
        hands.Must(game.Hand.localPosition.z < -0.3f, "the hand is still there");
        await Shoot("the hand is gone");
        await Wait(8f);
        hands.Must(game.Hand.localPosition.z < -0.3f, "it came back while somebody looked");
        NightHands.LookAt(room.TransformPoint(niche + Vector3.back * 6f));
        await Until("it to come back", () => game.Hand.localPosition == Vector3.zero, 2f);
        return $"\"{said}\"";
    }

    static async Task<string> Rocker()
    {
        var game = UnityEngine.Object.FindAnyObjectByType<RockingChair>();
        Vector3 chair = In(NightRing.Cellar, game.Chair), away = new Vector3(2f, 0f, 0.6f);
        await Stand(NightRing.Cellar, away, away + (away - chair) + Vector3.up * 1.6f);
        await Until("it to rock", () => game.State.Rocks, 2f);
        await Wait(10f);
        float turned = Mathf.Abs(Mathf.DeltaAngle(game.State.Turn, Mathf.Atan2(NightHands.At.At.x - chair.x, NightHands.At.At.z - chair.z) * Mathf.Rad2Deg));
        NightHands.LookAt(game.Chair.position);
        await Wait(0.4f);
        hands.Must(!game.State.Rocks, "it rocks while somebody looks");
        await Shoot("it looks at you");
        hands.Must(turned < 5f, $"it is {turned:0} degrees off");
        return "it stood still";
    }
}
