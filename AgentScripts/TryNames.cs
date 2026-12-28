using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// The names of chapter 14: trial.sh Menu TryNames TryNames.Lobby "[]" 200, and trial.sh Night TryNames TryNames.Castle "[]" 200. Pictures: Temp/Shots/names_*.png
public static class TryNames
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly string[] keys = { "Name", "Name colour", "Name style", "Name title" };
    static readonly List<string> said = new List<string>();

    static object Get(object from, string name) => from.GetType().GetField(name, Hidden).GetValue(from);
    static object Call(object on, string name, params object[] with) => on.GetType().GetMethod(name, Hidden).Invoke(on, with);
    static void Put(object to, string name, object value) => to.GetType().GetProperty(name, Hidden).SetValue(to, value);

    static async Task Shoot(string name)
    {
        for (int i = 0; i < 3; i++) await Task.Yield();
        ScreenCapture.CaptureScreenshot($"Temp/Shots/names_{name}.png");
        for (int i = 0; i < 4; i++) await Task.Yield();
    }

    static async Task Shape(uint wide, uint high)
    {
        PlayModeWindow.SetCustomRenderingResolution(wide, high, $"{wide}x{high}");
        for (int i = 0; i < 10; i++) await Task.Yield();
    }

    static async Task Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) await Task.Yield();
    }

    static NameLook Look(int colour, int style, int title) => new NameLook { Colour = (byte)colour, Style = (byte)style, Title = (byte)title };

    static async Task<string> Keep(Func<Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        Application.runInBackground = true;
        var kept = keys.Select(k => k == "Name" ? (object)PlayerPrefs.GetString(k, "") : PlayerPrefs.GetInt(k, 0)).ToArray();
        int flashes = Settings.FewFlashes.Value;
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        try { await play(); }
        catch (Exception e) { said.Add("STOPPED " + e); }
        finally
        {
            PlayerPrefs.SetString("Name", (string)kept[0]);
            for (int i = 1; i < keys.Length; i++) PlayerPrefs.SetInt(keys[i], (int)kept[i]);
            Settings.FewFlashes.Value = flashes;
            PlayerPrefs.Save();
            AudioListener.volume = loud;
        }
        return "\n" + string.Join("\n", said);
    }

    // ---- Every style, large, as in the lobby, as above a head and as far away

    static async Task Styles()
    {
        await Shape(1920, 1080);
        Canvas page = Paper.Screen("Styles", 500);
        Paper.Block("Dark", page.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color32(34, 27, 33, 255));
        string[] styles = NameLook.Choices(NamePart.Style);
        for (int i = 0; i < styles.Length; i++)
        {
            float high = 310f - i * 100f;
            Paper.Write(page.transform, styles[i], 16, new Vector2(-570f, high), new Vector2(120f, 30f), TextAnchor.MiddleLeft, Paper.Edge);
            NameInk.Write(page.transform, 44, new Vector2(-330f, high + 10f), new Vector2(360f, 60f), TextAnchor.MiddleCenter).Show("Pieterjan", Look(0, i, 1 + i));
            NameInk.Write(page.transform, 22, new Vector2(-40f, high + 6f), new Vector2(200f, 32f), TextAnchor.MiddleCenter).Show("Gravedigger", Look(3, i, 8 + i));
            NameInk.Write(page.transform, 18, new Vector2(160f, high + 6f), new Vector2(200f, 26f), TextAnchor.MiddleCenter).Show("Big Joe", Look(5, i, 0));
            NameInk far = NameInk.Write(page.transform, 18, new Vector2(320f, high), new Vector2(200f, 26f), TextAnchor.MiddleCenter);
            far.Show("Gravedigger", Look(4, i, 0));
            far.transform.localScale = Vector3.one * 0.72f;
            far.Words.canvasRenderer.SetAlpha(0.5f);
            NameInk.Write(page.transform, 22, new Vector2(500f, high + 6f), new Vector2(200f, 32f), TextAnchor.MiddleCenter).Show("Kasteelspook", Look(NameColour.Rainbow, i, 20 - i));
        }
        await Shoot("styles");
        // What moves: eight moments, half a second apart.
        for (int i = 0; i < 8; i++)
        {
            await Shoot($"moment_{i}");
            await Wait(0.45f);
        }
        Settings.FewFlashes.Value = 1;
        await Wait(0.2f);
        for (int i = 0; i < 3; i++)
        {
            await Shoot($"calm_{i}");
            await Wait(0.45f);
        }
        Settings.FewFlashes.Value = 0;
        said.Add($"styles: {page.GetComponentsInChildren<NameInk>().Select(n => n.Words.materialForRendering).Distinct().Count()} material");
        Object.Destroy(page.gameObject);

        page = Paper.Screen("Colours", 500);
        Paper.Block("Dark", page.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color32(34, 27, 33, 255));
        for (int i = 0; i < NameColour.Names.Length; i++) NameInk.Write(page.transform, 30, new Vector2(-400f + i % 3 * 400f, 280f - i / 3 * 105f), new Vector2(380f, 42f), TextAnchor.MiddleCenter).Show(NameColour.Names[i] + " name", Look(i, 0, i + 1));
        await Shoot("colours");
        Object.Destroy(page.gameObject);
    }

    // ---- The wire: what whoever comes later gets, and a change

    static void Wire()
    {
        NameLook sent = Look(17, 6, 20);
        var from = new NetworkVariable<NameLook>(sent);
        var to = new NetworkVariable<NameLook>();
        using (var writer = new FastBufferWriter(256, Allocator.Temp))
        {
            from.WriteField(writer);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            to.ReadField(reader);
            said.Add($"wire, comes later: {writer.Length} bytes, {(to.Value.Equals(sent) ? "the same" : "WRONG")}");
        }
        var other = new NetworkVariable<NameLook>(Look(1, 2, 3));
        using (var writer = new FastBufferWriter(256, Allocator.Temp))
        {
            other.WriteDelta(writer);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            to.ReadDelta(reader, false);
            said.Add($"wire, a change: {writer.Length} bytes, {(to.Value.Equals(other.Value) ? "the same" : "WRONG")}");
        }
        PlayerPrefs.SetInt("Name colour", 7);
        said.Add($"kept colour 7 is {NameColour.Names[NameLook.Mine.Colour]}, {NameLook.Choices(NamePart.Title).Length - 1} titles, {NameColour.Names.Length} colours");
        PlayerPrefs.SetInt("Name title", 0);
        NameLook.Turn(NamePart.Title, -1);
        said.Add($"one to the left of None: {NameLook.Mine.TitleWords}; and back: '{NameLook.Turn(NamePart.Title, 1).TitleWords}'");
    }

    // ---- Four of them before the front door

    public static Task<string> Lobby() => Keep(async () =>
    {
        await Wait(2f);
        await Styles();
        Wire();
        PlayerPrefs.SetString("Name", "Pieterjan");
        PlayerPrefs.SetInt("Name colour", 0);
        PlayerPrefs.SetInt("Name style", 4);
        PlayerPrefs.SetInt("Name title", 1);
        Call(Object.FindAnyObjectByType<Menu>(), "Meet");
        // Never the port of the players.
        Session session = Session.Open();
        Call(session, "Begin");
        (string near, string far) = ("192.168.0.12", "100.88.12.34");
        Put(session, "Near", near);
        Put(session, "Far", far);
        Put(session, "Invitation", near + " or " + far);
        session.Wire.SetConnectionData("127.0.0.1", 7831, "127.0.0.1");
        Put(session, "IsBusy", false);
        if (!session.Manager.StartHost()) throw new Exception("no host");
        while (NetPlayer.Mine == null) await Task.Yield();
        await Wait(4f);
        await Shoot("lobby_alone");
        var others = new[] { ("WWWWWWWWWWWWWW", Look(5, 2, 15), Speaker.Nerd), ("Gravedigger", Look(7, 1, 20), Speaker.Tourist), ("Joe", Look(9, 5, 0), Speaker.Bro) };
        NetPlayer.Mine.Take(Speaker.Driver);
        foreach ((string name, NameLook look, Speaker body) in others)
        {
            NetPlayer player = Object.Instantiate(session.Manager.NetworkConfig.PlayerPrefab).GetComponent<NetPlayer>();
            player.NetworkObject.Spawn();
            ((NetworkVariable<Speaker>)Get(player, "who")).Value = body;
            ((NetworkVariable<FixedString64Bytes>)Get(player, "called")).Value = name;
            ((NetworkVariable<NameLook>)Get(player, "look")).Value = look;
            ((NetworkVariable<FixedString64Bytes>)Get(player, "person")).Value = name;
        }
        await Wait(8f);
        foreach ((uint wide, uint high) in new[] { (1920u, 1080u), (1280u, 720u), (1024u, 768u), (1280u, 1024u), (2560u, 1080u), (1680u, 1050u) })
        {
            await Shape(wide, high);
            await Wait(0.5f);
            await Shoot($"lobby_{wide}x{high}");
        }
        await Shape(1920, 1080);
        await Steer();
        said.Add($"page: {Object.FindObjectsByType<NameInk>(FindObjectsSortMode.None).Length / 2} names, {Object.FindObjectsByType<NameInk>(FindObjectsSortMode.None).Sum(n => n.Words.text.Count(c => c != ' ')) * 4} triangles");
        Cost();
        session.Leave();
        await Wait(1f);
    });

    // As a pad and the keyboard do it: moves of the event system, nothing else.
    static async Task Steer()
    {
        EventSystem events = EventSystem.current;
        void Move(MoveDirection way)
        {
            var data = new AxisEventData(events) { moveDir = way, moveVector = way == MoveDirection.Right ? Vector2.right : way == MoveDirection.Left ? Vector2.left : way == MoveDirection.Down ? Vector2.down : Vector2.up };
            ExecuteEvents.Execute(events.currentSelectedGameObject, data, ExecuteEvents.moveHandler);
        }
        string Marked() => string.Join("|", events.currentSelectedGameObject.GetComponentsInChildren<Text>().Select(t => t.text));
        var way = new List<string> { Marked() };
        int lines = Object.FindObjectsByType<PaperLine>(FindObjectsSortMode.None).Length;
        for (int i = 0; i < lines; i++)
        {
            Move(MoveDirection.Down);
            await Task.Yield();
            way.Add(Marked());
            if (!way.Last().StartsWith("Colour") && !way.Last().StartsWith("Style") && !way.Last().StartsWith("Title")) continue;
            Move(MoveDirection.Right);
            for (int k = 0; k < 4; k++) await Task.Yield();
            way.Add("right: " + Marked());
        }
        said.Add("up and down: " + string.Join("  ->  ", way));
        said.Add($"mine is now {NetPlayer.Mine.Look.Colour}/{NetPlayer.Mine.Look.Style}/{NetPlayer.Mine.Look.Title}, kept {NameLook.Mine.Colour}/{NameLook.Mine.Style}/{NameLook.Mine.Title}");
        await Shoot("lobby_turned");
    }

    // Only for counting: what one name costs when it is made again, and how often that happens.
    static void Cost()
    {
        NameInk one = Object.FindObjectsByType<NameInk>(FindObjectsSortMode.None).First(n => n.Words.text == "Gravedigger");
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 200; i++)
        {
            one.Words.SetVerticesDirty();
            one.Words.Rebuild(CanvasUpdate.PreRender);
        }
        said.Add($"a name of 11 letters is made again in {watch.Elapsed.TotalMilliseconds / 200.0:0.000} ms (editor, others at work), only when it changes");
    }

    // ---- Above a head in the castle, and the last page

    static NetPlayer Fake(string name, NameLook look, Speaker body)
    {
        NetPlayer player = Object.Instantiate(Resources.Load<Session>("Net").Manager.NetworkConfig.PlayerPrefab).GetComponent<NetPlayer>();
        void Set<T>(string field, T value) => typeof(NetworkVariable<T>).GetField("m_InternalValue", Hidden).SetValue(Get(player, field), value);
        Set("who", body);
        Set("look", look);
        typeof(NetPlayer).GetField("typed", Hidden).SetValue(player, name);
        NetPlayer.Everybody.Add(player);
        return player;
    }

    public static Task<string> Castle() => Keep(async () =>
    {
        await Shape(1920, 1080);
        while (!(NightHands.IsPlaying && NightHands.Mine.HasControl)) await Task.Yield();
        Hunter.Now.enabled = false;
        var all = new[] { Fake("Gravedigger", Look(0, 4, 15), Speaker.Nerd), Fake("Pieterjan", Look(1, 1, 1), Speaker.Tourist), Fake("WWWWWWWWWWWWWW", Look(3, 2, 20), Speaker.Bro) };
        var playing = (List<int>)Get(Crew.Now, "playing");
        playing.AddRange(new[] { 1, 2, 3 });
        var far = (FarBody[])Get(Crew.Now, "far");
        Transform eye = Crew.Now.View.transform, me = Crew.Now.Mine.transform;
        // To the longest free way.
        float best = 0f, turn = 0f;
        for (int i = 0; i < 36; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward;
            float free = Physics.SphereCast(me.position + Vector3.up, 0.3f, way, out RaycastHit hit, 20f) ? hit.distance : 20f;
            if (free > best) (best, turn) = (free, i * 10f);
        }
        Crew.Now.Mine.Place(me.position, turn, 0f);
        said.Add($"room of {best:0.0} m");
        for (int round = 0; round < (int)(Styles7 / 3f) + 1; round++)
        {
            for (int i = 0; i < 3; i++) typeof(NetworkVariable<NameLook>).GetField("m_InternalValue", Hidden).SetValue(Get(all[i], "look"), Look((round * 3 + i) * 5 % 18, (round * 3 + i) % 7, 1 + (round * 7 + i * 3) % 20));
            float until = Time.unscaledTime + 1.5f;
            // Shown again, so that it reads the new look.
            foreach (NameInk tag in Object.FindObjectsByType<NameInk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) tag.gameObject.SetActive(false);
            while (Time.unscaledTime < until)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 place = me.position + Quaternion.Euler(0f, turn + (i - 1) * 24f, 0f) * Vector3.forward * Mathf.Min(best - 0.4f, 2.2f + i * 0.9f);
                    BodyState state = Crew.Now.Bodies[i + 1].State;
                    (state.Place, state.Turn) = (place, turn + 180f);
                    state = RoomBody.InRoom(state, out int room);
                    far[i + 1].Hear(9, new Moved { At = Time.unscaledTime, Room = room, Body = state }, Time.unscaledTime);
                }
                await Task.Yield();
            }
            await Shoot($"castle_{round}");
        }
        playing.RemoveAll(b => b != Crew.Now.Me);
        await Wait(0.5f);
        var card = EndPage.Open(new GreatDoorState { There = 15, Out = 11, Caught = new[] { 0, 1, 4, 12 }, Coins = 1240 });
        await Wait(4.5f);
        await Shoot("end");
        Object.Destroy(card.gameObject);
        foreach (NetPlayer player in all) NetPlayer.Everybody.Remove(player);
    });

    const float Styles7 = 7f;
}
