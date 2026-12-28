using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Every page of the night on a small and on a wide screen, and which words do not fit in their room.
// bash AgentScripts/trial.sh Night TryUiLook TryUiLook.Run "[\"shop log pause names list end\"]" 400. Output: Temp/Shots/uilook.txt and uilook_*.png. The kept night is put back.
public static class TryUiLook
{
    const string Log = "Temp/Shots/uilook.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly (uint wide, uint high)[] shapes = { (1280, 720), (3440, 1440) };

    static NightHands hands;
    static readonly List<NetPlayer> friends = new List<NetPlayer>();

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    public static async Task<string> Run(string what)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        string key = (string)typeof(NightSave).GetField("Key", Hidden).GetRawConstantValue(), kept = PlayerPrefs.GetString(key, "");
        Application.runInBackground = true;
        float loud = AudioListener.volume;
        hands = new NightHands("Temp/Shots/uilook_", 360f, Tell);
        try { await Play(what.Split(' ')); }
        catch (TimeoutException e) { Tell("STOPPED: " + e.Message); }
        finally
        {
            hands.LetGo();
            foreach (NetPlayer friend in friends.Where(f => f != null))
            {
                NetPlayer.Everybody.Remove(friend);
                Object.Destroy(friend.gameObject);
            }
            friends.Clear();
            if (kept == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, kept);
            PlayerPrefs.Save();
            AudioListener.volume = loud;
        }
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Shape(uint wide, uint high)
    {
        PlayModeWindow.SetCustomRenderingResolution(wide, high, $"{wide}x{high}");
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) await Task.Yield();
    }

    // Real seconds: under the pause the time stands still.
    static async Task Rest(float seconds)
    {
        for (float t = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < t;) await Task.Yield();
    }

    static async Task See(string name)
    {
        foreach ((uint wide, uint high) in shapes)
        {
            await Shape(wide, high);
            Measure($"{name} {wide}x{high}");
            hands.Shoot($"{name} {wide}");
            await Rest(0.3f);
        }
    }

    // Words that are cut off, that run out of their room, or that got very small.
    static void Measure(string name)
    {
        foreach (Text text in Object.FindObjectsByType<Text>())
        {
            if (!text.enabled || text.text == "" || text.canvasRenderer.GetAlpha() == 0f || text.canvas == null) continue;
            Vector2 room = text.rectTransform.rect.size;
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            string said = text.text.Length > 50 ? text.text.Substring(0, 50) : text.text;
            string words = $"  {name}: '{said.Replace('\n', '/')}'";
            if (text.resizeTextForBestFit)
            {
                int size = Mathf.RoundToInt(text.cachedTextGenerator.fontSizeUsedForBestFit / text.pixelsPerUnit);
                bool isCut = text.cachedTextGenerator.characterCountVisible < text.text.Length;
                if (isCut || size < text.resizeTextMaxSize) Tell($"{words} written at {size} of {text.resizeTextMaxSize}, {text.cachedTextGenerator.lineCount} lines{(isCut ? ", CUT OFF" : "")}");
            }
            else if (text.preferredHeight > room.y + 6f || text.horizontalOverflow == HorizontalWrapMode.Overflow && text.preferredWidth > room.x + 1f) Tell($"{words} asks {text.preferredWidth:0}x{text.preferredHeight:0} in {room.x:0}x{room.y:0}");
        }
    }

    static async Task Play(string[] what)
    {
        for (float t = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying;)
        {
            if (Time.realtimeSinceStartup > t) throw new TimeoutException("the game does not begin");
            await Task.Yield();
        }
        AudioListener.volume = 0f;
        Hunter.Now.enabled = false;
        await hands.Until("the player to get up", () => NightHands.Mine.HasControl, 40f);
        foreach (string one in what)
            await hands.Step(one, one switch
            {
                "shop" => Shopping,
                "log" => Logs,
                "pause" => Pauses,
                "names" => Names,
                "list" => List,
                "end" => Ends,
                _ => throw new ArgumentException(one),
            });
    }

    static object Do(object on, string name, params object[] with) => on.GetType().GetMethod(name, Hidden).Invoke(on, with);

    static async Task<string> Shopping()
    {
        Transform shop = Shop.Now.transform;
        House.Now.Bring(House.Now.SpotOf(shop.TransformPoint(-0.35f, 0f, 1.5f), shop.eulerAngles.y + 180f));
        foreach (Good good in new[] { Good.Teapot, Good.Doll, Good.Doll, Good.EyeJar, Good.Cutlery }) Bags.Now.Lay(good, NightHands.Beside());
        Night.Now.Earn(500);
        await hands.Wait(1f);
        ShopPage.Open();
        await hands.Wait(0.5f);
        ShopPage page = Object.FindAnyObjectByType<ShopPage>();
        for (int i = 0; i < TradeRules.Pages.Length; i++)
        {
            Do(page, "Turn", i);
            await Rest(0.3f);
            await See("shop " + TradeRules.Pages[i].ToLower());
        }
        Do(page, "Turn", 0);
        page.Back();
        await hands.Until("the shop to shut", () => !ShopPage.IsOpen, 2f);
        return string.Join(", ", Shop.Now.Wares.Select(w => w.Good));
    }

    static async Task<string> Logs()
    {
        foreach (Lines.Entry entry in Lines.All.Where(l => l.trigger is "gerald.firsttask" or "gerald.firstback" or "gerald.hint" or "gerald.idle").Take(24)) NightWords.Now.Read(entry, 0);
        NightWords.Now.Read(new Line { Who = Speaker.Bro, Text = "A line of a friend with a long name." }, "WWWWWWWWWWWWWW", "#d9a066");
        await hands.Push(global::Do.Log);
        await hands.Until("the logbook", () => LogPage.IsOpen, 2f);
        await See("logbook");
        LogPage page = Object.FindAnyObjectByType<LogPage>();
        typeof(LogPage).GetField("at", Hidden).SetValue(page, 1e6f);
        await Rest(0.2f);
        await See("logbook top");
        await hands.Until("the logbook to hold", () => LogPage.IsOpen, 1f);
        page.Back();
        await hands.Until("the logbook to shut", () => !LogPage.IsOpen && NightHands.Mine.HasControl, 2f);
        return $"{Logbook.Now.All.Count} lines";
    }

    static async Task<string> Pauses()
    {
        var pause = Object.FindAnyObjectByType<Pause>();
        Do(pause, "Open");
        await Rest(0.4f);
        await See("pause");
        SettingsPage page = SettingsPage.Open(() => { });
        for (int i = 0; i < 5; i++)
        {
            Do(page, "Turn", i);
            await Rest(0.2f);
            await See("settings " + i);
        }
        Do(page, "Turn", 0);
        page.Back();
        HowPage how = HowPage.Open(() => { });
        for (int i = 0; i < HowPages.All.Length; i++)
        {
            await Rest(0.2f);
            Measure($"how {i}");
            hands.Shoot($"how {i}");
            await Rest(0.2f);
            Do(how, "Leaf", 1);
        }
        how.Back();
        Do(pause, "Continue");
        await hands.Wait(0.3f);
        return "";
    }

    // Three friends in the hall, without a network: only what the screen asks of them.
    static async Task<string> Names()
    {
        string[] called = { "WWWWWWWWWWWWWW", "Lotte", "Maximiliaan VI" };
        NameLook[] looks = { new NameLook { Colour = 8, Title = 8 }, new NameLook { Colour = 5, Style = 2, Title = 3 }, default };
        RoomSpot me = NightHands.Inside(NightRing.Hall);
        House.Now.Bring(me);
        await hands.Wait(0.5f);
        me = NightHands.At;
        var playing = (List<int>)typeof(Crew).GetField("playing", Hidden).GetValue(Crew.Now);
        for (int i = 0; i < 3; i++)
        {
            NetPlayer friend = new GameObject("Person", typeof(NetworkObject), typeof(NetPlayer), typeof(TalkNet)).GetComponent<NetPlayer>();
            Set(friend, "who", (Speaker)(i + 1));
            Set(friend, "called", (FixedString64Bytes)called[i]);
            Set(friend, "look", looks[i]);
            typeof(NetPlayer).GetField("typed", Hidden).SetValue(friend, called[i]);
            NetPlayer.Everybody.Add(friend);
            friends.Add(friend);
            playing.Add(i + 1);
        }
        async Task Stand(float seconds, float far)
        {
            for (float t = Time.time + seconds; Time.time < t;)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = me.At + Quaternion.Euler(0f, me.Turn, 0f) * new Vector3((i - 1) * 1.1f, 0f, far + i * 0.4f);
                    Crew.Now.Hear((ulong)(991 + i), i + 1, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = me.Room, Body = new BodyState { Place = at, Turn = me.Turn + 180f }, Him = new RoomSpot(-1, Vector3.zero) });
                }
                await hands.Frame();
            }
        }
        foreach (float far in new[] { 2.6f, 6f })
            foreach ((uint wide, uint high) in shapes)
            {
                await Shape(wide, high);
                await Stand(1.2f, far);
                Measure($"names {far:0} {wide}");
                hands.Shoot($"names {far:0} {wide}");
                await Stand(0.3f, far);
            }
        var pause = Object.FindAnyObjectByType<Pause>();
        Do(pause, "Open");
        await Rest(0.4f);
        await See("pause with friends");
        Do(pause, "Continue");
        playing.RemoveAll(b => b != Crew.Now.Me);
        return "";
    }

    static void Set<T>(NetPlayer on, string name, T value)
    {
        object variable = typeof(NetPlayer).GetField(name, Hidden).GetValue(on);
        variable.GetType().GetField("m_InternalValue", Hidden).SetValue(variable, value);
    }

    // The longest words that a night can have.
    static async Task<string> List()
    {
        NightHands.State.Phase = NightPhase.Out;
        NightHands.State.Left = 300f;
        Chore[] all = Object.FindObjectsByType<Chore>(FindObjectsInactive.Include).OrderByDescending(c => c.Words.Length + ChoreWords.NameOf(c.Room).Length).ToArray();
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        foreach (Good good in new[] { Good.Torch, Good.Goggles, Good.LonelyHeart }) Bags.Now.Give(NightHands.Me, good);
        Bags.Now.Lay(Good.BombPart, NightHands.Beside());
        await hands.Wait(1f);
        await See("night title");
        await hands.Wait(6f);
        Chores.Now.State.Players = 1;
        Chores.Now.State.Tonight = all.Take(4).Select(c => new ChoreDeal { Task = c.Task, Room = c.Room, IsTogether = c.IsTogether }).ToList();
        Chores.Now.State.Tonight[1].Done = 1f;
        Chores.Now.State.Tonight[2].Done = 0.4f;
        await hands.Wait(1f);
        await See("list by itself");
        await hands.Down(global::Do.Focus);
        await hands.Wait(1f);
        await See("list in focus");
        await hands.Up();
        NightWords.Now.Read(Lines.All.Where(l => l.trigger == "gerald.idle" || l.trigger == "gerald.firsttask").OrderByDescending(l => l.text.Length).First(), 0);
        await hands.Wait(0.8f);
        await See("somebody speaks");
        return string.Join(" | ", all.Take(4).Select(c => $"{c.Words}, {ChoreWords.NameOf(c.Room)}"));
    }

    static async Task<string> Ends()
    {
        EndPage lost = EndPage.OpenLost();
        await Rest(2f);
        await See("lost");
        PaperButton other = lost.GetComponentsInChildren<PaperButton>().First(b => b.GetComponentInChildren<Text>().text == "NEW GAME");
        other.Used();
        await Rest(0.2f);
        await See("lost sure");
        Object.Destroy(lost.gameObject);
        await Rest(0.2f);
        EndPage won = EndPage.Open(new GreatDoorState { There = 15, Out = 11, Caught = new[] { 0, 1, 2, 12 }, Coins = 1234 });
        await Rest(4f);
        await See("got out");
        Object.Destroy(won.gameObject);
        await Shape(1920, 1080);
        return "";
    }
}
