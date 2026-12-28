using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// WITH FRIENDS: first a sheet at the gate, to make a lobby or to join one. Inside everybody stands before the front door (LobbyStage), and this
// writes around them. The menu shows it with Open and shuts it with Close, like the settings.
public class Lobby : MonoBehaviour
{
    enum Page { Gate, Waiting, Late, Inside }

    static readonly Vector2 Size = new Vector2(680f, 620f), Line = new Vector2(420f, 44f), Main = new Vector2(236f, 74f);
    const float CopiedFor = 1.6f;
    static readonly Color Going = new Color32(128, 28, 38, 255), Set = new Color32(44, 84, 50, 255), Rim = new Color32(214, 176, 128, 255);

    Action closed, start;
    LobbyStage stage;
    RectTransform sheet;
    readonly List<Selectable> lines = new List<Selectable>();
    string typed = "";
    Page page;
    int shown;
    NetWorld world;
    // Over the lobby, which stays connected.
    Sheet cover;
    NameInk address;
    float copied;

    // Start opens the doors on every computer and ends with Session.Go, which only does something for the host.
    public static Lobby Open(LobbyStage stage, Action closed, Action start)
    {
        var lobby = Paper.Screen("Lobby", 20).gameObject.AddComponent<Lobby>();
        (lobby.stage, lobby.closed, lobby.start) = (stage, closed, start);
        lobby.Write(Page.Gate);
        return lobby;
    }

    // One step back: the sheet on top first.
    public void Back()
    {
        if (cover != null) cover.Back();
        else Close();
    }

    void Cover(Func<Action, Sheet> open)
    {
        gameObject.SetActive(false);
        cover = open(() =>
        {
            cover = null;
            gameObject.SetActive(true);
            Write(Now());
        });
    }

    // Whoever goes back to the menu also leaves the others.
    public void Close()
    {
        Session session = Session.Now;
        if (session != null && (session.IsBusy || session.IsOn)) session.Leave();
        if (session != null) session.Forget();
        PlayerPrefs.Save();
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
        if (copied > 0f && (copied -= Time.unscaledDeltaTime) <= 0f && address != null) ShowAddress();
        int now = Look();
        Page next = Now();
        if (now == shown && next == page) return;
        shown = now;
        Write(next);
    }

    void Begin()
    {
        PlayerPrefs.Save();
        if (cover != null) Destroy(cover.gameObject);
        Destroy(gameObject);
        start();
    }

    static bool IsOn => Session.Now != null && Session.Now.IsOn && NetPlayer.Mine != null;

    static bool IsBusy => Session.Now != null && (Session.Now.IsBusy || Session.Now.IsOn);

    // The friends are past the gate already, and this computer is on its way there.
    static bool IsUnderWay => NetWorld.Now != null && NetWorld.Now.Scene >= 0;

    // With the others before the front door.
    public static bool IsInside => IsOn && !IsUnderWay;

    // The words come together with the picture they belong to.
    Page Now() => IsInside ? stage.IsOpen ? Page.Inside : Page.Waiting : IsOn ? Page.Late : IsBusy ? Page.Waiting : Page.Gate;

    // Everything the page depends on.
    static int Look()
    {
        if (Session.Now == null) return 0;
        var look = new HashCode();
        look.Add(Session.Now.Problem);
        look.Add(Session.Now.Invitation);
        foreach (NetPlayer player in NetPlayer.Everybody)
        {
            look.Add(player.OwnerClientId);
            look.Add(player.Who);
            look.Add(player.Wish);
            look.Add(player.Called);
            look.Add(player.IsReady);
        }
        return look.ToHashCode();
    }

    void Write(Page next)
    {
        // The same line stays marked when only a word on the page changes.
        int marked = next == page ? lines.FindIndex(l => l.gameObject == EventSystem.current.currentSelectedGameObject) : 0;
        page = next;
        foreach (Transform old in transform) Destroy(old.gameObject);
        lines.Clear();
        if (page == Page.Inside) WriteInside();
        else
        {
            sheet = Paper.Card(transform, Size, "WITH FRIENDS");
            if (page == Page.Gate) WriteGate();
            else WriteWaiting();
        }
        lines[Mathf.Clamp(marked, 0, lines.Count - 1)].Select();
    }

    // ---- At the gate

    void WriteGate()
    {
        // The night of the host is the one that counts, so he chooses it before the others come.
        if (NightSave.Has)
        {
            Button("CONTINUE YOUR NIGHT", 190f, () => Host(true));
            Button("NEW NIGHT", 146f, () => Host(false));
        }
        else Button("MAKE A LOBBY", 166f, () => Host(false));
        Say(Session.HasCloud ? "You get a code to give to your friends." : "You get an address to give to your friends.\nNot in the same house? Then everybody first turns on Tailscale.", 17, 100f, Paper.Faded);
        Say(Session.HasCloud ? "Or join a friend, with a code or an address:" : "Or join a friend, with the address they see:", 20, 48f, Paper.Ink);
        InputField where = Field(sheet, new Vector2(0f, 6f), 21, typed, words => typed = words);
        where.onSubmit.AddListener(_ => Join());
        lines.Add(where);
        Button("JOIN", -46f, Join);
        Paper.Write(sheet, "Your name:", 20, new Vector2(-160f, -108f), new Vector2(120f, 40f), TextAnchor.MiddleRight, Paper.Ink);
        lines.Add(Field(sheet, new Vector2(76f, -108f), NetPlayer.LongestName, NetPlayer.MyName, words => NetPlayer.MyName = words));
        Button("BACK", -258f, Close);
        if (Session.Now != null) Paper.Write(sheet, Session.Now.Problem, 17, new Vector2(0f, -186f), new Vector2(Size.x - 60f, 96f), TextAnchor.MiddleCenter, Paper.Red);
    }

    static void Host(bool isGoingOn)
    {
        NightSave.Choose(isGoingOn);
        Session.Open().Host(Session.HasCloud);
    }

    void Join() => Session.Open().Join(typed);

    void WriteWaiting()
    {
        bool isLate = page == Page.Late;
        Say(isLate ? "Your friends are already inside. You are being shown in..." : "Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        if (!isLate) Say("This can take 20 seconds.", 17, 5f, Paper.Faded);
        Button(isLate ? "LEAVE" : "NEVER MIND", -60f, isLate ? Close : (Action)Session.Now.Leave);
    }

    // ---- Before the front door

    void WriteInside()
    {
        NetPlayer mine = NetPlayer.Mine;
        int count = NetPlayer.Everybody.Count;
        WriteMain(mine);
        WriteAddress(mine);
        LobbyButton[] arrows = { At(mine, Middle, Vector2.zero, new Vector2(56f, 70f), () => mine.TurnRpc(-1)), At(mine, Middle, Vector2.zero, new Vector2(56f, 70f), () => mine.TurnRpc(1)) };
        for (int i = 0; i < 2; i++) Sign.Add(arrows[i].transform, i == 0 ? SignKind.Left : SignKind.Right, Vector2.zero, 32f, Bare.Light);
        var invites = new LobbyButton[Crew.Most - count];
        for (int i = 0; i < invites.Length; i++)
        {
            invites[i] = At(mine, Middle, Vector2.zero, new Vector2(120f, 110f), () => Cover(InvitePage.Open));
            Sign.Add(invites[i].transform, SignKind.Plus, new Vector2(0f, 18f), 44f, Bare.Light);
            Bare.Write(invites[i].transform, "Invite", 19, new Vector2(0f, -36f), new Vector2(110f, 28f), TextAnchor.MiddleCenter, Bare.White);
        }
        LobbyNames.Add(transform, stage, arrows, invites);
        // Not left below: the candles on the steps are as light as the words.
        Bare.Write(At(mine, new Vector2(0f, 1f), new Vector2(76f, -39f), new Vector2(120f, 44f), Close).transform, "LEAVE", 23, Vector2.zero, new Vector2(110f, 34f), TextAnchor.MiddleCenter, Bare.White);
        Sign.Add(At(mine, Vector2.one, new Vector2(-41f, -39f), new Vector2(54f, 54f), () => Cover(LobbyPage.Open)).transform, SignKind.Gear, Vector2.zero, 38f, Bare.Light);
        Bare.Write(transform, Asked(mine), 21, new Vector2(0f, -268f), new Vector2(560f, 34f), TextAnchor.MiddleCenter, Bare.Gold);
        LinkLines();
    }

    static readonly Vector2 Middle = Vector2.one / 2f;

    // It stays at its corner whatever the shape of the screen.
    LobbyButton At(NetPlayer mine, Vector2 corner, Vector2 place, Vector2 size, Action use)
    {
        LobbyButton button = Bare.Button<LobbyButton>(transform, place, size, use);
        var room = (RectTransform)button.transform;
        room.anchorMin = room.anchorMax = corner;
        room.anchoredPosition = place;
        button.Turned = mine.TurnRpc;
        lines.Add(button);
        return button;
    }

    // The one large button: the host begins, whoever else there is, and the others say that they are ready.
    void WriteMain(NetPlayer mine)
    {
        bool isSet = !mine.IsServer && mine.IsReady;
        LobbyButton button = At(mine, new Vector2(1f, 0f), new Vector2(-142f, 59f), Main, mine.IsServer ? NetWorld.Now.StartRpc : mine.TurnReady);
        Transform root = button.transform;
        Paper.Block("Shadow", root, new Vector2(4f, -5f), Main, new Color(0f, 0f, 0f, 0.45f));
        Paper.Block("Panel", root, Vector2.zero, Main, isSet ? Set : Going);
        Paper.Block("Rim", root, Vector2.zero, Main - Vector2.one * 12f, Rim);
        Paper.Block("Inside", root, Vector2.zero, Main - Vector2.one * 14f, isSet ? Set : Going);
        NameInk words = Bare.Write(root, mine.IsServer ? "START" : "READY", 40, new Vector2(isSet ? -18f : 0f, 0f), new Vector2(200f, 60f), TextAnchor.MiddleCenter, Bare.White);
        words.Words.font = Fonts.Title;
        if (isSet) Sign.Add(root, SignKind.Tick, new Vector2(80f, 0f), 30f, Bare.Light);
    }

    static NetPlayer Asker(NetPlayer mine) => NetPlayer.Everybody.Find(p => p != mine && p.Wish == (int)mine.Who);

    static string Asked(NetPlayer mine)
    {
        NetPlayer asker = Asker(mine);
        if (asker != null) return $"{asker.Called} wants to swap with you. Any arrow is a yes.";
        return mine.Wish >= 0 ? $"You ask {NetPlayer.Of((Speaker)mine.Wish).Called} to swap." : "";
    }

    // One that works for everybody. The other one is behind Invite.
    static string Address => !NetPlayer.Mine.IsServer ? Session.KnockedLast : Session.Now.Far != "" ? Session.Now.Far : Session.Now.Invitation;

    void WriteAddress(NetPlayer mine)
    {
        address = null;
        if (Address == "")
        {
            NameInk none = Bare.Write(transform, "No network. Connect this computer and make a lobby again.", 21, Vector2.zero, new Vector2(640f, 32f), TextAnchor.MiddleCenter, Bare.Red);
            Pin(none.Words.rectTransform, new Vector2(0f, -39f));
            return;
        }
        LobbyButton button = At(mine, new Vector2(0.5f, 1f), new Vector2(0f, -39f), new Vector2(340f, 44f), () =>
        {
            GUIUtility.systemCopyBuffer = Address;
            copied = CopiedFor;
            ShowAddress();
        });
        address = Bare.Write(button.transform, Address, 24, new Vector2(-18f, 0f), new Vector2(280f, 36f), TextAnchor.MiddleCenter, Bare.White);
        Sign.Add(button.transform, SignKind.Copy, new Vector2(4f + Bare.Wide(address) / 2f, 0f), 24f, Bare.Light);
        ShowAddress();
    }

    static void Pin(RectTransform words, Vector2 place)
    {
        words.anchorMin = words.anchorMax = new Vector2(0.5f, 1f);
        words.anchoredPosition = place;
    }

    void ShowAddress() => address.Words.text = copied > 0f ? "Copied" : Address;

    // Up and down go past every line, and left and right are for who you are and how loud.
    void LinkLines()
    {
        for (int i = 0; i < lines.Count; i++) lines[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lines[(i + lines.Count - 1) % lines.Count], selectOnDown = lines[(i + 1) % lines.Count] };
    }

    // ---- Paper

    void Button(string words, float high, Action use) => lines.Add(Paper.Button(sheet, words, new Vector2(0f, high), Line, use));

    void Say(string words, int size, float high, Color color) => Paper.Write(sheet, words, size, new Vector2(0f, high), new Vector2(sheet.sizeDelta.x - 40f, 60f), TextAnchor.MiddleCenter, color);

    static InputField Field(Transform sheet, Vector2 place, int most, string words, UnityEngine.Events.UnityAction<string> changed)
    {
        Image box = Paper.Block("Field", sheet, place, new Vector2(320f, 42f), Paper.Edge);
        box.raycastTarget = true;
        Paper.Block("Inside", box.transform, Vector2.zero, new Vector2(316f, 38f), Color.white);
        var field = box.gameObject.AddComponent<InputField>();
        field.textComponent = Paper.Write(box.transform, "", 24, Vector2.zero, new Vector2(300f, 36f), TextAnchor.MiddleCenter, Paper.Ink);
        field.textComponent.supportRichText = false;
        Font font = field.textComponent.font;
        field.onValidateInput = (_, _, letter) => font.HasCharacter(letter) ? letter : '\0';
        (field.characterLimit, field.text) = (most, words);
        field.onValueChanged.AddListener(changed);
        FieldMark.Add(field, box);
        return field;
    }
}
