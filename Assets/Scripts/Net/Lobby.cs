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

    static readonly Vector2 Size = new Vector2(680f, 620f), Line = new Vector2(420f, 44f), Narrow = new Vector2(370f, 44f);
    const float Edge = 16f, Wide = 372f;

    Action closed, start;
    LobbyStage stage;
    RectTransform sheet;
    readonly List<Selectable> lines = new List<Selectable>();
    string typed = "";
    Page page;
    int shown;
    NetWorld world;
    // Over the lobby, which stays connected.
    SettingsPage settings;

    // Start opens the doors on every computer and ends with Session.Go, which only does something for the host.
    public static Lobby Open(LobbyStage stage, Action closed, Action start)
    {
        var lobby = Paper.Screen("Lobby", 20).gameObject.AddComponent<Lobby>();
        (lobby.stage, lobby.closed, lobby.start) = (stage, closed, start);
        lobby.Write(Page.Gate);
        return lobby;
    }

    // One step back: the settings first.
    public void Back()
    {
        if (settings != null) settings.Back();
        else Close();
    }

    void ShowSettings()
    {
        gameObject.SetActive(false);
        settings = SettingsPage.Open(() =>
        {
            settings = null;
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
        int now = Look();
        Page next = Now();
        if (now == shown && next == page) return;
        shown = now;
        Write(next);
    }

    void Begin()
    {
        PlayerPrefs.Save();
        if (settings != null) Destroy(settings.gameObject);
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
        look.Add(Talk.Now == null ? "" : Talk.Now.Problem);
        foreach (NetPlayer player in NetPlayer.Everybody)
        {
            look.Add(player.OwnerClientId);
            look.Add(player.Who);
            look.Add(player.Wish);
            look.Add(player.Called);
            look.Add(player.Colour);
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
        Button("MAKE A LOBBY", 160f, () => Session.Open().Host(false));
        if (Session.HasCloud) Button("MAKE A LOBBY WITH A CODE", 112f, () => Session.Open().Host(true));
        else Say("You get an address to give to your friends.\nNot in the same house? Then everybody first turns on Tailscale.", 17, 110f, Paper.Faded);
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
        LobbyNames.Add(transform, stage);
        WriteMine(mine, count);
        if (mine.IsServer && count < Crew.Most) WriteAddress(Session.Now, count);
        if (count > 1) WriteVoices(count);
        LinkLines();
    }

    // Who you are, and the way in.
    void WriteMine(NetPlayer mine, int count)
    {
        bool isHost = mine.IsServer, hasTwo = isHost && NightSave.Has;
        float high = hasTwo ? 270f : 224f;
        // Left of the middle, or it would lie on the voices on a screen that is less wide.
        sheet = Strip(new Vector2(0.5f, 0f), new Vector2(-20f, Edge + high / 2f), new Vector2(400f, high));
        float top = high / 2f - 36f;
        var turner = Paper.Line<LobbyTurner>(sheet, new Vector2(0f, top), Narrow);
        turner.Fill(Plan.Names[(int)mine.Who], mine.TurnRpc);
        Say(SkillRules.About(mine.Who), 15, top - 34f, Paper.Ink);
        Say(Asked(mine, count), 16, top - 62f, mine.Wish >= 0 || Asker(mine) != null ? Paper.Red : Paper.Faded);

        var colour = Paper.Line<LobbyTurner>(sheet, new Vector2(0f, top - 102f), new Vector2(370f, 38f));
        colour.Fill(NameColour.Names[mine.Colour], mine.TurnColour, "Colour of your name:");

        // The night of the host is the one that counts.
        float next = top - 146f;
        if (hasTwo) next = Way(mine, "CONTINUE", next, true);
        if (isHost) Way(mine, hasTwo ? "NEW NIGHT" : count == 1 ? "GO IN ALONE" : "START", next, false);
        else Say($"Waiting for {NetPlayer.Everybody.Find(p => p.IsOwnedByServer).Called} to start...", 20, next, Paper.Ink);
        // The host has the way in marked, and turns with left and right all the same.
        if (isHost) lines.Add(turner);
        else lines.Insert(0, turner);
        lines.Insert(lines.IndexOf(turner) + 1, colour);

        RectTransform corner = Strip(Vector2.zero, new Vector2(Edge + 88f, Edge + 47f), new Vector2(176f, 94f));
        lines.Add(Turning(mine, Paper.Line<LobbyButton>(corner, new Vector2(0f, 20f), new Vector2(160f, 38f)), "SETTINGS", ShowSettings));
        lines.Add(Turning(mine, Paper.Line<LobbyButton>(corner, new Vector2(0f, -20f), new Vector2(160f, 38f)), "LEAVE", Close));
    }

    float Way(NetPlayer mine, string words, float high, bool isGoingOn)
    {
        lines.Add(Turning(mine, Paper.Line<LobbyButton>(sheet, new Vector2(0f, high), Narrow), words, () =>
        {
            NightSave.Choose(isGoingOn);
            NetWorld.Now.StartRpc();
        }));
        return high - 46f;
    }

    static LobbyButton Turning(NetPlayer mine, LobbyButton button, string words, Action use)
    {
        Paper.Write(button.transform, words, 26, Vector2.zero, button.image.rectTransform.sizeDelta, TextAnchor.MiddleCenter, Paper.Ink);
        (button.Used, button.Turned) = (use, mine.TurnRpc);
        return button;
    }

    static NetPlayer Asker(NetPlayer mine) => NetPlayer.Everybody.Find(p => p != mine && p.Wish == (int)mine.Who);

    static string Asked(NetPlayer mine, int count)
    {
        NetPlayer asker = Asker(mine);
        if (asker != null) return $"{asker.Called} wants to swap with you. Any arrow is a yes.";
        if (mine.Wish >= 0) return $"You ask {NetPlayer.Of((Speaker)mine.Wish).Called} to swap for {Plan.Names[mine.Wish]}.";
        return count < Crew.Most ? "Left and right: who you are tonight." : "All four are taken. Left and right: ask somebody to swap.";
    }

    void WriteAddress(Session session, int count)
    {
        bool hasBoth = session.Near != "" && session.Far != "", isAlone = count == 1;
        float high = 96f + (hasBoth ? 72f : 14f) + (isAlone ? 60f : 0f);
        RectTransform card = Strip(new Vector2(0f, 1f), new Vector2(Edge + Wide / 2f, -Edge - high / 2f), new Vector2(Wide, high));
        float at = high / 2f - 28f;
        Head(card, isAlone ? "Nobody else is here yet. Your friends type:" : $"{count} of {Crew.Most} are here. The others type:", at);
        if (session.Invitation == "") Small(card, "No network. Connect this computer, then LEAVE and make a lobby again.", 18, at - 46f, Paper.Red);
        else if (!hasBoth) Small(card, session.Invitation, 34, at - 44f, Paper.Red);
        else
        {
            Address(card, session.Near, "on the same Wi-Fi", at - 40f);
            Address(card, session.Far, "from another house, with Tailscale", at - 92f);
        }
        if (isAlone) Small(card, "Windows may ask about the network: choose Allow, or nobody can come in. It can be behind the game: Alt+Tab.", 15, -high / 2f + 36f, Paper.Ink);
    }

    static void Address(Transform card, string address, string where, float high)
    {
        Small(card, address, 27, high, Paper.Red);
        Small(card, where, 15, high - 23f, Paper.Faded);
    }

    void WriteVoices(int count)
    {
        bool isWrong = Talk.Now.Problem != "";
        float high = 92f + (count - 1) * (VoiceSlider.High + 4f);
        RectTransform card = Strip(new Vector2(1f, 0f), new Vector2(-Edge - Wide / 2f, Edge + high / 2f), new Vector2(Wide, high));
        float at = high / 2f - 28f;
        Head(card, "How loud you hear them:", at);
        at -= 34f;
        foreach (NetPlayer player in NetPlayer.Everybody)
        {
            if (player == NetPlayer.Mine) continue;
            lines.Add(VoiceSlider.Add(card, new Vector2(0f, at), Wide - 12f, player));
            at -= VoiceSlider.High + 4f;
        }
        Small(card, isWrong ? Talk.Now.Problem : Talk.Hint, 15, -high / 2f + 26f, isWrong ? Paper.Red : Paper.Faded);
    }

    // Up and down go past every line, and left and right are for who you are and how loud.
    void LinkLines()
    {
        for (int i = 0; i < lines.Count; i++) lines[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lines[(i + lines.Count - 1) % lines.Count], selectOnDown = lines[(i + 1) % lines.Count] };
    }

    // ---- Paper

    // Without a title, and it stays at its corner whatever the shape of the screen.
    RectTransform Strip(Vector2 corner, Vector2 place, Vector2 size)
    {
        RectTransform Layer(string name, Transform parent, Vector2 at, Vector2 large, Color color) => Paper.Block(name, parent, at, large, color).rectTransform;
        RectTransform root = Layer("Strip", transform, place, size, Color.clear);
        root.anchorMin = root.anchorMax = corner;
        root.anchoredPosition = place;
        Layer("Shadow", root, new Vector2(5f, -6f), size, new Color(0f, 0f, 0f, 0.45f));
        Layer("Card", root, Vector2.zero, size, Paper.Sheet);
        Layer("Line", root, Vector2.zero, size - Vector2.one * 12f, Paper.Edge);
        Layer("Inside", root, Vector2.zero, size - Vector2.one * 14f, Paper.Sheet);
        return root;
    }

    static void Head(Transform card, string words, float high) => Small(card, words, 19, high, Paper.Ink);

    static void Small(Transform card, string words, int size, float high, Color color) => Paper.Write(card, words, size, new Vector2(0f, high), new Vector2(Wide - 30f, 60f), TextAnchor.MiddleCenter, color);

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
        return field;
    }
}
