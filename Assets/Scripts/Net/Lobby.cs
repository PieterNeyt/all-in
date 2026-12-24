using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The sheet at the gate: who opens, who knocks, and who is who. The menu shows it with Open and shuts it with Close, like the settings.
public class Lobby : MonoBehaviour
{
    static readonly Vector2 Size = new Vector2(680f, 620f), Line = new Vector2(420f, 44f);
    // Where the button is that goes on.
    const float Low = -94f;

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

    // Whoever goes back to the menu also leaves the others.
    public void Close()
    {
        Session session = Session.Now;
        if (session != null && (session.IsBusy || session.IsOn)) session.Leave();
        if (session != null) session.Forget();
        Destroy(gameObject);
        closed();
    }

    void Awake() => typed = Session.KnockedLast;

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

    // The friend is past the gate already, and this computer is on its way there.
    static bool IsUnderWay => NetWorld.Now != null && NetWorld.Now.Scene >= 0;

    // Everything the sheet depends on. The first letter is the kind of sheet.
    static string Look()
    {
        if (!IsInside) return (IsBusy ? "b" : "a") + (Session.Now == null ? "" : Session.Now.Problem);
        string look = "c" + Session.Now.Invitation + (Talk.Now == null ? "" : Talk.Now.Problem) + IsUnderWay;
        foreach (NetPlayer player in NetPlayer.Everybody) look += $"/{player.OwnerClientId} {player.Who} {player.IsReady}";
        return look;
    }

    void Write()
    {
        foreach (Transform old in transform) Destroy(old.gameObject);
        lines.Clear();
        sheet = Paper.Card(transform, Size, "BRING YOUR FRIENDS");
        if (IsInside) WriteGuests();
        else if (IsBusy) WriteWaiting();
        else WriteGate();
    }

    void WriteGate()
    {

        Button("OPEN FOR THIS NETWORK", 150f, () => Session.Open().Host(false));
        if (Session.HasCloud) Button("OPEN WITH A CODE", 100f, () => Session.Open().Host(true));
        else Say("You get an address to give to your friends.\nNot in the same house? Then everybody first turns on Tailscale.", 17, 98f, Paper.Faded);
        Say(Session.HasCloud ? "Or knock at the gate of your friend, with a code or an address:" : "Or knock at the gate of your friend, with the address they see:", 20, 34f, Paper.Ink);
        lines.Add(Field(-10f));
        Button("KNOCK", -65f, Knock);
        Button("BACK", -225f, Close);
        if (Session.Now != null) Paper.Write(sheet, Session.Now.Problem, 17, new Vector2(0f, -145f), new Vector2(Size.x - 60f, 110f), TextAnchor.MiddleCenter, Paper.Red);
    }

    void Knock() => Session.Open().Join(typed);

    void WriteWaiting()
    {
        Say("Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        Say("This can take 20 seconds.", 17, 5f, Paper.Faded);
        Button("NEVER MIND", -60f, Session.Now.Leave);
    }

    void WriteGuests()
    {
        if (IsUnderWay)
        {
            Say("Your friends are already inside. You are being shown in...", 24, 40f, Paper.Ink);
            Button("LEAVE", -225f, Close);
            return;
        }
        NetPlayer mine = NetPlayer.Mine;
        int count = NetPlayer.Everybody.Count;
        if (mine.IsServer)
        {
            Say(count < Crew.Most ? $"{count} of {Crew.Most} are here. Your friends type this:" : "All four of you are here.", 20, 208f, Paper.Ink);
            WriteAddress(Session.Now);
        }
        else Say($"Your friend opened the gate. {count} of {Crew.Most} are here.", 24, 180f, Paper.Ink);
        for (int i = 0; i < Crew.Most; i++) Person((Speaker)i, 122f - i * 46f);
        Say(mine.IsReady ? "You are ready, so you stay who you are." : "Choose who you are. Taking a friend's place swaps you, until they are ready.", 17, -52f, Paper.Faded);

        if (!mine.IsServer) Button(mine.IsReady ? "NOT READY AFTER ALL" : "READY", Low, () => mine.IsReady = !mine.IsReady);
        else if (count == 1) Doors("GO IN ALONE");
        else if (NetPlayer.Everybody.TrueForAll(p => p == mine || p.IsReady)) Doors("START");
        else Say("Waiting until everybody is ready.", 20, Low, Paper.Ink);
        if (mine.IsServer && count < Crew.Most) Say("Friends can still come later. They join you between two nights.", 17, -132f, Paper.Faded);
        if (count > 1) Say(Talk.Now.Problem == "" ? Talk.Hint : Talk.Now.Problem, 17, -170f, Talk.Now.Problem == "" ? Paper.Faded : Paper.Red);
        else Say("Windows may ask about the network: choose Allow, or nobody can come in.\nThe question can be behind the game: Alt+Tab.", 17, -174f, Paper.Ink);
        Button("LEAVE", -225f, Close);
    }

    void WriteAddress(Session session)
    {
        if (session.Invitation == "") Say("No network. Connect this computer, then LEAVE and open again.", 20, 172f, Paper.Red);
        else if (session.Near == "" || session.Far == "") Say(session.Invitation, 36, 172f, Paper.Red);
        else
        {
            Say($"{session.Near}  on the same Wi-Fi", 24, 184f, Paper.Red);
            Say($"{session.Far}  from another house, with Tailscale", 24, 156f, Paper.Red);
        }
    }

    // The night of the host is the one that counts.
    void Doors(string words)
    {
        if (!NightSave.Has)
        {
            Button(words, Low, () => Leave(false));
            return;
        }
        lines.Add(Paper.Button(sheet, "CONTINUE", new Vector2(-107f, Low), new Vector2(205f, Line.y), () => Leave(true)));
        lines.Add(Paper.Button(sheet, "NEW NIGHT", new Vector2(107f, Low), new Vector2(205f, Line.y), () => Leave(false)));
    }

    // Through the gate, together.
    static void Leave(bool isGoingOn)
    {
        NightSave.Choose(isGoingOn);
        NetWorld.Now.StartRpc();
    }

    void Person(Speaker who, float high)
    {
        NetPlayer player = NetPlayer.Of(who);
        string taken = player == null ? "nobody yet" : player == NetPlayer.Mine ? "you" : player.IsReady ? "a friend, ready" : "a friend";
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
