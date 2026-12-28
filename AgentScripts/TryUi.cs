using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// What is new on the screen of the night: the task list, focus, the drawing above the bomb, the shop in three sheets, the logbook and what Gerald explains in the first night.
// bash AgentScripts/trial.sh Night TryUi TryUi.Run "[240]" 300. Output: Temp/Shots/ui.txt and ui_*.png. The kept night is put back.
public static class TryUi
{
    const string Log = "Temp/Shots/ui.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

    static NightHands hands;
    static Player Mine => NightHands.Mine;
    static ChoresState Tasks => Chores.Now.State;

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        string key = (string)typeof(NightSave).GetField("Key", Hidden).GetRawConstantValue(), kept = PlayerPrefs.GetString(key, "");
        Application.runInBackground = true;
        hands = new NightHands("Temp/Shots/ui_", seconds, Tell);
        try { await Play(); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            if (kept == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, kept);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "UI OK" : $"UI NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task See(string name)
    {
        hands.Shoot(name);
        await hands.Frame();
        await hands.Frame();
    }

    static T Of<T>(object of, string field) => (T)of.GetType().GetField(field, Hidden).GetValue(of);

    static float Seen => Of<CanvasGroup>(UnityEngine.Object.FindAnyObjectByType<TaskList>(), "page").alpha;
    static string Shown => string.Join(" / ", UnityEngine.Object.FindAnyObjectByType<TaskList>().GetComponentsInChildren<UnityEngine.UI.Text>().Select(t => t.text));

    static async Task Focus(string name)
    {
        await hands.Down(Do.Focus);
        await hands.Wait(0.9f);
        await See(name);
        hands.Must(Seen > 0.9f, $"the list is seen for {Seen:0.00} in focus");
        await hands.Up();
    }

    static async Task Play()
    {
        for (float t = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying;)
        {
            if (Time.realtimeSinceStartup > t) throw new TimeoutException("the game does not begin");
            await Task.Yield();
        }
        Hunter.Now.enabled = false;
        await hands.Until("the player to get up", () => Mine.HasControl, 40f);
        await hands.Step("Gerald explains the task", async () =>
        {
            await hands.Until("what he says first", () => Logbook.Now.All.Exists(l => l.Text.StartsWith("Look at the board")), 45f);
            await See("gerald first");
            await hands.Until("what he adds", () => Logbook.Now.All.Exists(l => l.Text.StartsWith("And be back")), 15f);
            return string.Join(" | ", Logbook.Now.All.Select(l => $"{l.Name}: {l.Text}"));
        });
        await hands.Step("drawing", Drawing);
        await hands.Step("the night begins", async () =>
        {
            NightHands.State.HasKey = true;
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
            await hands.Wait(1.5f);
            await See("night begins");
            hands.Must(Seen > 0.9f, $"the list is seen for {Seen:0.00} at the begin");
            string all = Shown;
            await hands.Until("the list to go", () => Seen == 0f, 9f);
            await See("nothing on the screen");
            return all;
        });
        await hands.Step("four tasks, a part that lies somewhere", async () =>
        {
            Tasks.Tonight = UnityEngine.Object.FindObjectsByType<Chore>(FindObjectsInactive.Include).Take(4).Select(c => new ChoreDeal { Task = c.Task, Room = c.Room, IsTogether = c.IsTogether }).ToList();
            Tasks.Tonight[1].Done = 1f;
            Tasks.Tonight[2].Done = 0.4f;
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            await hands.Wait(0.5f);
            Bags.Now.Lay(Good.BombPart, NightHands.Beside());
            await hands.Wait(1f);
            await See("something changed");
            string change = Shown;
            await Focus("focus in the hall");
            hands.Must(Shown.Contains("Bomb part:"), "the list does not say where the part lies");
            return $"{change} || in focus: {Shown}";
        });
        await hands.Step("focus in the room of a task", async () =>
        {
            foreach (ChoreDeal deal in Tasks.Tonight.Where(d => !d.IsDone).Take(2).ToArray())
            {
                Chore chore = Chores.Now.ChoreOf(deal.Task);
                House.Now.Bring(NightHands.Inside(deal.Room));
                await hands.Wait(1f);
                NightHands.LookAt(chore.transform.position + Vector3.up);
                await hands.Frame();
                await See("task " + NightHands.Name(deal.Room));
                await Focus("focus task " + NightHands.Name(deal.Room));
            }
            return "";
        });
        await hands.Step("loot in focus, plain and rare", async () =>
        {
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            await hands.Wait(0.4f);
            RoomSpot me = NightHands.At;
            Vector3 On(float side) => me.At + Quaternion.Euler(0f, me.Turn, 0f) * new Vector3(side, 0f, 1.9f);
            foreach ((Good good, float side) in new[] { (Good.Teapot, -0.9f), (Good.EyeJar, 0f), (Good.Doll, 0.9f) }) Bags.Now.Lay(good, new RoomSpot(me.Room, On(side)));
            await hands.Wait(0.8f);
            NightHands.LookAt(House.Now.Rooms[me.Room].transform.TransformPoint(On(0f)));
            await hands.Wait(0.3f);
            await See("loot");
            await Focus("focus loot");
            return "";
        });
        await hands.Step("stuck", async () =>
        {
            await hands.Until("the list to go", () => Seen == 0f, 9f);
            typeof(TaskList).GetField("still", Hidden).SetValue(UnityEngine.Object.FindAnyObjectByType<TaskList>(), 59f);
            await hands.Until("the list to come back", () => Seen > 0.9f, 4f);
            await See("stuck");
            return "";
        });
        await hands.Step("logbook", LogBook);
        await hands.Step("shop", Shopping);
    }

    static async Task<string> Drawing()
    {
        var drawing = UnityEngine.Object.FindAnyObjectByType<WallDrawing>();
        NightState night = NightHands.State;
        (int number, int parts) = (night.Number, Tasks.Parts);
        async Task From(string name, Vector3 at)
        {
            House.Now.Bring(new RoomSpot(NightHands.Home, at, 0f));
            await hands.Wait(0.8f);
            NightHands.LookAt(drawing.transform.position);
            await hands.Frame();
            await See(name);
        }
        await From("drawing near", new Vector3(1.6f, 0f, -2f));
        await From("drawing from the bed", new Vector3(0.6f, 0f, 1.4f));
        (night.Number, Tasks.Parts) = (8, Chores.Needed / 2);
        await From("drawing after seven nights", new Vector3(1.6f, 0f, -2f));
        (night.Number, Tasks.Parts) = (number, parts);
        await hands.Wait(0.6f);
        return "";
    }

    static async Task<string> LogBook()
    {
        House.Now.Bring(NightHands.Inside(NightHands.Home));
        await hands.Wait(0.4f);
        string[] lines = Lines.All.Where(l => l.trigger is "gerald.hint" or "gerald.idle").Select(l => l.id).Take(22).ToArray();
        foreach (string id in lines) NightWords.Now.Read(Lines.All[Lines.ById(id)], 0);
        await hands.Push(Do.Log);
        await hands.Until("the logbook", () => LogPage.IsOpen, 2f);
        await hands.Wait(0.5f);
        await See("logbook");
        LogPage page = UnityEngine.Object.FindAnyObjectByType<LogPage>();
        typeof(LogPage).GetField("at", Hidden).SetValue(page, 1e6f);
        await hands.Wait(0.3f);
        await See("logbook at the top");
        page.Back();
        await hands.Until("the logbook to shut", () => !LogPage.IsOpen && Mine.HasControl, 2f);
        return $"{Logbook.Now.All.Count} lines, {Logbook.Now.All.Count(l => l.IsPinned)} with a pin";
    }

    static async Task<string> Shopping()
    {
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
        Transform shop = Shop.Now.transform;
        House.Now.Bring(House.Now.SpotOf(shop.TransformPoint(-0.35f, 0f, 1.5f), shop.eulerAngles.y + 180f));
        Night.Now.Earn(75);
        foreach (Good good in new[] { Good.Teapot, Good.Doll, Good.Doll, Good.EyeJar, Good.Cutlery }) Bags.Now.Lay(good, NightHands.Beside());
        await hands.Wait(1.2f);
        ShopPage.Open();
        await hands.Wait(0.5f);
        ShopPage page = UnityEngine.Object.FindAnyObjectByType<ShopPage>();
        for (int i = 0; i < TradeRules.Pages.Length; i++)
        {
            typeof(ShopPage).GetMethod("Turn", Hidden).Invoke(page, new object[] { i });
            await hands.Wait(0.4f);
            await See("shop " + TradeRules.Pages[i].ToLower());
        }
        typeof(ShopPage).GetMethod("Turn", Hidden).Invoke(page, new object[] { 0 });
        page.Back();
        await hands.Until("the shop to shut", () => !ShopPage.IsOpen && Mine.HasControl, 2f);
        return string.Join(", ", Shop.Now.Wares.GroupBy(w => TradeRules.PageOf(w.Good)).OrderBy(g => g.Key).Select(g => $"{TradeRules.Pages[g.Key]} {g.Count()}"));
    }
}
