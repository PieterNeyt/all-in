using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The sheet at the gate: who opens, who knocks, and who is who. The menu shows it with Open and shuts it with Close, like the settings.
public class Lobby : MonoBehaviour
{
    static readonly Vector2 Size = new Vector2(680f, 560f), Line = new Vector2(420f, 44f);

    Action closed, start;
    RectTransform sheet;
    readonly List<Selectable> lines = new List<Selectable>();
    string typed = "", shown = "";
    NetWorld world;

    // Start opens the gate on both computers and ends with Session.Go, which only does something for the host.
    public static Lobby Open(Action closed, Action start)
    {
        var lobby = Paper.Screen("Lobby", 20).gameObject.AddComponent<Lobby>();
        (lobby.closed, lobby.start) = (closed, start);
        return lobby;
    }

    // Whoever goes back to the menu also leaves the other one.
    public void Close()
    {
        Session session = Session.Now;
        if (session != null && (session.IsBusy || session.IsOn)) session.Leave();
        Destroy(gameObject);
        closed();
    }

    void OnDestroy()
    {
        if (world != null) world.Started -= Begin;
    }

    void Update()
    {
        if (world == null && NetWorld.Now != null)
        {
            world = NetWorld.Now;
            world.Started += Begin;
        }
        string now = Look();
        if (now == shown) return;
        // The same line stays marked when only a word on the sheet changes.
        int marked = now[0] == (shown + " ")[0] ? lines.FindIndex(l => l.gameObject == EventSystem.current.currentSelectedGameObject) : 0;
        shown = now;
        Write();
        lines[Mathf.Clamp(marked, 0, lines.Count - 1)].Select();
    }

    void Begin()
    {
        Destroy(gameObject);
        start();
    }

    static bool IsInside => Session.Now != null && Session.Now.IsOn && NetPlayer.Mine != null;

    static bool IsBusy => Session.Now != null && (Session.Now.IsBusy || Session.Now.IsOn);

    // Everything the sheet depends on. The first letter is the kind of sheet.
    static string Look()
    {
        if (!IsInside) return (IsBusy ? "b" : "a") + (Session.Now == null ? "" : Session.Now.Problem);
        string look = "c" + Session.Now.Invitation;
        foreach (NetPlayer player in NetPlayer.Everybody) look += $"/{player.OwnerClientId} {player.Who} {player.IsReady}";
        return look;
    }

    void Write()
    {
        foreach (Transform old in transform) Destroy(old.gameObject);
        lines.Clear();
        sheet = Paper.Card(transform, Size, "BRING A FRIEND");
        if (IsInside) WriteGuests();
        else if (IsBusy) WriteWaiting();
        else WriteGate();
    }

    void WriteGate()
    {
        Button("OPEN FOR THIS NETWORK", 150f, () => Session.Open().Host(false));
        if (Session.HasCloud) Button("OPEN WITH A CODE", 100f, () => Session.Open().Host(true));
        else Say("Opening with a code needs Unity Cloud, and this game is not linked to it yet.\nOn the same network an address is enough.", 17, 98f, Paper.Faded);
        Say("Or knock at the gate of your friend, with a code or an address:", 20, 34f, Paper.Ink);
        lines.Add(Field(-10f));
        Button("KNOCK", -65f, Knock);
        Button("BACK", -225f, Close);
        if (Session.Now != null) Say(Session.Now.Problem, 20, -140f, Paper.Red);
    }

    void Knock() => Session.Open().Join(typed);

    void WriteWaiting()
    {
        Say("Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        Button("NEVER MIND", -60f, Session.Now.Leave);
    }

    void WriteGuests()
    {
        NetPlayer mine = NetPlayer.Mine, friend = NetPlayer.Everybody.Find(p => p != mine);
        if (mine.IsServer)
        {
            Say(friend == null ? "Your friend types this:" : "You are both here.", 20, 175f, Paper.Ink);
            Say(Session.Now.Invitation, 36, 135f, Paper.Red);
        }
        else Say("Your friend opened the gate.", 24, 155f, Paper.Ink);
        Person(Speaker.Nerd, 75f);
        Person(Speaker.Driver, 25f);
        Say("Choose who you are. Taking your friend's place swaps you.", 17, -18f, Paper.Faded);

        if (!mine.IsServer) Button(mine.IsReady ? "NOT READY AFTER ALL" : "READY", -75f, () => mine.IsReady = !mine.IsReady);
        else if (friend == null) Button("GO IN ALREADY", -75f, NetWorld.Now.StartRpc);
        else if (friend.IsReady) Button("START", -75f, NetWorld.Now.StartRpc);
        else Say("Waiting until your friend is ready.", 20, -75f, Paper.Ink);
        if (mine.IsServer && friend == null) Say("Your friend can still come in later. Until then the computer plays the other one.", 17, -115f, Paper.Faded);
        // The place for the voice: microphone on or off, and who is talking.
        Say("You do not hear each other in the game yet. Call each other.", 17, -165f, Paper.Faded);
        Button("LEAVE", -225f, Close);
    }

    void Person(Speaker who, float high)
    {
        NetPlayer player = NetPlayer.Of(who);
        string taken = player == null ? "nobody yet" : player == NetPlayer.Mine ? "you" : player.IsReady ? "your friend, ready" : "your friend";
        Button($"{Plan.Names[(int)who]}:  {taken}", high, () => NetPlayer.Mine.ChooseRpc(who));
    }

    void Button(string words, float high, Action use) => lines.Add(Paper.Button(sheet, words, new Vector2(0f, high), Line, use));

    void Say(string words, int size, float high, Color color) => Paper.Write(sheet, words, size, new Vector2(0f, high), new Vector2(Size.x - 60f, 60f), TextAnchor.MiddleCenter, color);

    InputField Field(float high)
    {
        Image box = Paper.Block("Field", sheet, new Vector2(0f, high), new Vector2(320f, 42f), Paper.Edge);
        box.raycastTarget = true;
        Paper.Block("Inside", box.transform, Vector2.zero, new Vector2(316f, 38f), Color.white);
        var field = box.gameObject.AddComponent<InputField>();
        field.textComponent = Paper.Write(box.transform, "", 24, Vector2.zero, new Vector2(300f, 36f), TextAnchor.MiddleCenter, Paper.Ink);
        field.textComponent.supportRichText = false;
        (field.characterLimit, field.text) = (21, typed);
        field.onValueChanged.AddListener(words => typed = words);
        field.onSubmit.AddListener(_ => Knock());
        return field;
    }
}
