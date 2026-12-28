using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

// The lobby for 1, 2 and 4, as host and as guest: trial.sh Menu TryUiLobby TryUiLobby.Run "[]" 200. Pictures: Temp/Shots/ui_lobby_*.png
public static class TryUiLobby
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly string Kept = (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
    static readonly string[] words = { "Name", "Knocked at", Kept }, numbers = { "Name colour", "Name style", "Name title" };
    static readonly List<string> said = new List<string>();

    static object Call(object on, string name) => on.GetType().GetMethod(name, Hidden).Invoke(on, null);
    static void Put(object to, string name, object value) => to.GetType().GetProperty(name, Hidden).SetValue(to, value);
    // Who sits where, as this computer would know it if it were the one of a guest.
    static void Know(NetPlayer player, string what, bool isSo) => typeof(NetworkBehaviour).GetProperty(what, Hidden).GetSetMethod(true).Invoke(player, new object[] { isSo });
    static NetworkVariable<T> Of<T>(NetPlayer player, string name) => (NetworkVariable<T>)typeof(NetPlayer).GetField(name, Hidden).GetValue(player);

    static async Task Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) await Task.Yield();
    }

    static async Task Shoot(string name)
    {
        await Wait(0.2f);
        ScreenCapture.CaptureScreenshot($"Temp/Shots/ui_lobby_{name}.png");
        for (int i = 0; i < 4; i++) await Task.Yield();
    }

    static async Task Shape(uint wide, uint high)
    {
        PlayModeWindow.SetCustomRenderingResolution(wide, high, $"{wide}x{high}");
        await Wait(0.4f);
    }

    static BareButton Find(string word) => Object.FindObjectsByType<BareButton>().First(b => b.GetComponentsInChildren<NameInk>().Any(n => n.Words.text == word) || b.GetComponentsInChildren<Sign>().Any(s => s.name == "Sign " + word));

    static NetPlayer Come(string name, Speaker body, NameLook look, bool isReady)
    {
        NetPlayer player = Object.Instantiate(Session.Now.Manager.NetworkConfig.PlayerPrefab).GetComponent<NetPlayer>();
        player.NetworkObject.Spawn();
        Of<Speaker>(player, "who").Value = body;
        Of<FixedString64Bytes>(player, "called").Value = name;
        Of<FixedString64Bytes>(player, "person").Value = name;
        Of<NameLook>(player, "look").Value = look;
        Of<bool>(player, "ready").Value = isReady;
        Know(player, "IsOwnedByServer", false);
        return player;
    }

    static void Sit(NetPlayer from, NetPlayer to, Menu menu)
    {
        Know(from, "IsLocalPlayer", false);
        Know(to, "IsLocalPlayer", true);
        Know(to, "IsServer", from.IsOwnedByServer ? false : true);
        menu.Stage.Show(false);
        menu.Stage.Show(true);
    }

    public static async Task<string> Run()
    {
        System.IO.Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        Application.runInBackground = true;
        string[] keptWords = words.Select(k => PlayerPrefs.GetString(k, "")).ToArray();
        int[] keptNumbers = numbers.Select(k => PlayerPrefs.GetInt(k, 0)).ToArray();
        float loud = AudioListener.volume;
        string copied = GUIUtility.systemCopyBuffer;
        AudioListener.volume = 0f;
        try { await Play(); }
        catch (Exception e) { said.Add("STOPPED " + e); }
        finally
        {
            for (int i = 0; i < words.Length; i++)
                if (keptWords[i] == "") PlayerPrefs.DeleteKey(words[i]);
                else PlayerPrefs.SetString(words[i], keptWords[i]);
            for (int i = 0; i < numbers.Length; i++) PlayerPrefs.SetInt(numbers[i], keptNumbers[i]);
            PlayerPrefs.Save();
            AudioListener.volume = loud;
            GUIUtility.systemCopyBuffer = copied;
        }
        return "\n" + string.Join("\n", said);
    }

    static async Task Play()
    {
        await Shape(1920, 1080);
        await Wait(2f);
        var menu = Object.FindAnyObjectByType<Menu>();
        PlayerPrefs.SetString("Name", "Pieter");
        foreach (string number in numbers) PlayerPrefs.SetInt(number, 0);
        PlayerPrefs.DeleteKey(Kept);
        Call(menu, "Meet");
        await Shoot("gate");
        Object.FindAnyObjectByType<Lobby>().Close();
        PlayerPrefs.SetString(Kept, "{}");
        await Wait(0.3f);
        Call(menu, "Meet");
        await Shoot("gate_kept");
        Session session = Session.Open();
        Call(session, "Begin");
        (string near, string far) = ("192.168.0.12", "100.88.12.34");
        Put(session, "Near", near);
        Put(session, "Far", far);
        Put(session, "Invitation", near + " or " + far);
        // Never the port of the players.
        session.Wire.SetConnectionData("127.0.0.1", 7833, "127.0.0.1");
        Put(session, "IsBusy", false);
        if (!session.Manager.StartHost()) throw new Exception("no host");
        while (NetPlayer.Mine == null) await Task.Yield();
        NetPlayer host = NetPlayer.Mine;
        host.Take(Speaker.Driver);
        await Wait(4f);
        await Shoot("host_1");
        foreach (string word in new[] { "LEAVE", "Gear", "Copy", "Plus", "Left", "START" })
        {
            Find(word).Select();
            await Shoot("on_" + word);
        }
        Find("Copy").Used();
        said.Add($"copied {GUIUtility.systemCopyBuffer}");
        await Shoot("copied");
        Find("Plus").Used();
        await Shoot("invite");
        Object.FindAnyObjectByType<Lobby>(FindObjectsInactive.Include).Back();
        await Wait(0.2f);
        NetPlayer guest = Come("Jonas", Speaker.Nerd, default, true);
        await Wait(6f);
        await Shoot("host_2");
        NetPlayer third = Come("Lotte", Speaker.Tourist, new NameLook { Colour = 5, Style = 2, Title = 3 }, false);
        NetPlayer last = Come("WWWWWWWWWWWWWW", Speaker.Bro, new NameLook { Colour = 8, Title = 8 }, true);
        await Wait(8f);
        await Shoot("host_4");
        foreach ((uint wide, uint high) in new[] { (1280u, 720u), (1024u, 768u), (2560u, 1080u) })
        {
            await Shape(wide, high);
            await Shoot($"host_4_{wide}x{high}");
        }
        await Shape(1920, 1080);
        Find("Gear").Used();
        await Shoot("page_4");
        Object.FindAnyObjectByType<Lobby>(FindObjectsInactive.Include).Back();
        await Wait(0.2f);
        Of<int>(third, "wish").Value = (int)host.Who;
        await Shoot("asked");
        Of<int>(third, "wish").Value = -1;

        PlayerPrefs.SetString("Knocked at", far);
        Sit(host, third, menu);
        await Wait(1f);
        await Shoot("guest_4");
        Find("READY").Used();
        await Wait(0.3f);
        said.Add($"ready after the button: {third.IsReady}");
        await Shoot("guest_4_ready");
        last.NetworkObject.Despawn();
        guest.NetworkObject.Despawn();
        await Wait(1f);
        await Shoot("guest_2");
        Sit(third, host, menu);
        Know(host, "IsServer", true);
        bool isStarted = false;
        NetWorld.Now.Started += () => isStarted = true;
        third.TurnReady();
        await Wait(0.3f);
        Find("START").Used();
        await Wait(1f);
        said.Add($"started while one is not ready: {isStarted}");
        await Shoot("start");
        session.Leave();
        await Wait(1f);
    }
}
