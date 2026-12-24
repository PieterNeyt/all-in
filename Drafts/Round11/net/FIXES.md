# net: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round11/net/FIXES.md`

## Assets/Scripts/Net/Session.cs

OLD
```
// Two computers in one castle. Host and Join are all the menu needs; whoever plays alone never makes one of these.
```
NEW
```
// Up to four computers in one castle. Host and Join are all the menu needs; whoever plays alone never makes one of these.
```

OLD
```
    const string Full = "There are already two of you in there.", Different = "Your friend has another version of the game.";
```
NEW
```
    const string Full = "There are already four of you in there.", Different = "Your friend has another version of the game.";
```

OLD
```
    // Seconds that something is on its way to the other computer.
    public float Travel => Wire.GetCurrentRtt(Manager.IsServer ? Manager.ConnectedClientsIds.FirstOrDefault(id => id != Manager.LocalClientId) : NetworkManager.ServerClientId) / 2000f;
```
NEW
```
    // Seconds that something is on its way to the furthest other computer.
    public float Travel => (Manager.IsServer ? Manager.ConnectedClientsIds.Where(id => id != Manager.LocalClientId).Select(Wire.GetCurrentRtt).DefaultIfEmpty().Max() : Wire.GetCurrentRtt(NetworkManager.ServerClientId)) / 2000f;
```

OLD
```
        public string Person;
```
NEW
```
        // Of the computer, and of the service when it came with a code.
        public string Person, Online;
```

OLD
```
    readonly Queue<Knock> knocking = new Queue<Knock>();
    Knock guest;
```
NEW
```
    readonly Queue<Knock> knocking = new Queue<Knock>();
    readonly Dictionary<ulong, Knock> guests = new Dictionary<ulong, Knock>();
    Roster roster;
```

OLD
```
        Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version + "\n" + Person());
```
NEW
```
        ShowCard("");
```

OLD
```
    // A number of its own for every computer, so that the host knows who comes back.
```
NEW
```
    void ShowCard(string online) => Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version + "\n" + Person() + "\n" + online);

    // The night is going on already: no choosing any more, and a body waits for whoever leaves.
    public static bool IsPlaying => Crew.Now != null || NetStage.Now != null;

    // Only for the host.
    public Speaker Enter(ulong id) => (Speaker)roster.Enter(id, id == Manager.LocalClientId ? Person() : guests[id].Person);
    public Speaker BodyOf(ulong id) => (Speaker)roster.BodyOf(id);
    public bool Choose(ulong id, Speaker wanted, Predicate<ulong> isReady) => roster.Choose(id, (int)wanted, isReady);

    // A number of its own for every computer, so that the host knows who comes back.
```

OLD
```
        else if (Manager.IsServer && NetStage.Now != null) NetNotice.Show("You have company.");
```
NEW
```
        else if (Manager.IsServer && IsPlaying) NetNotice.Show($"{Plan.Names[(int)BodyOf(id)]} is here.");
```

OLD
```
        if (card.Length != 2 || card[0] != Application.version) response.Reason = Different;
```
NEW
```
        if (card.Length != 3 || card[0] != Application.version) response.Reason = Different;
```

OLD
```
            knocking.Enqueue(new Knock { Id = request.ClientNetworkId, Person = card[1], Answer = response });
```
NEW
```
            knocking.Enqueue(new Knock { Id = request.ClientNetworkId, Person = card[1], Online = card[2], Answer = response });
```

OLD
```
        if (NetPlayer.Everybody.Count > 1)
        {
            if (knock.Person != guest.Person)
            {
                knock.Answer.Reason = Full;
                return;
            }
            // Their game stopped, and the network has not noticed yet.
            ulong before = guest.Id;
            guest = knock;
            Manager.DisconnectClient(before);
        }
        guest = knock;
```
NEW
```
        // Let in, and gone before they were there.
        foreach (ulong lost in guests.Keys.Where(id => !Manager.ConnectedClients.ContainsKey(id) && !Manager.PendingClients.ContainsKey(id)).ToArray()) guests.Remove(lost);
        Knock before = guests.Values.FirstOrDefault(g => g.Person == knock.Person);
        if (before.Answer != null)
        {
            // Their game stopped, and the network has not noticed yet.
            guests.Remove(before.Id);
            roster.Leave(before.Id, true);
            Manager.DisconnectClient(before.Id);
        }
        // The host is one of them.
        if (guests.Count >= Crew.Most - 1)
        {
            knock.Answer.Reason = Full;
            return;
        }
        guests.Add(knock.Id, knock);
```

OLD
```
        (IsBusy, isLeaving, Problem, Invitation) = (true, false, "", "");
        return true;
```
NEW
```
        (IsBusy, isLeaving, Problem, Invitation) = (true, false, "", "");
        roster = new Roster(Crew.Most);
        guests.Clear();
        ShowCard("");
        return true;
```

OLD
```
        online = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = 2, IsPrivate = true }.WithRelayNetwork(), stop.Token);
```
NEW
```
        online = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = Crew.Most, IsPrivate = true }.WithRelayNetwork(), stop.Token);
```

OLD
```
        online = await MultiplayerService.Instance.JoinSessionByCodeAsync(wanted.ToUpperInvariant(), new JoinSessionOptions(), stop.Token);
```
NEW
```
        // The host hears it at the gate, to make room when this computer stops.
        ShowCard(AuthenticationService.Instance.PlayerId);
        online = await MultiplayerService.Instance.JoinSessionByCodeAsync(wanted.ToUpperInvariant(), new JoinSessionOptions(), stop.Token);
```

OLD
```
        if (isLeaving || Manager.ShutdownInProgress || !Manager.IsServer || id == Manager.LocalClientId || id != guest.Id) return;
        if (NetStage.Now != null) NetNotice.Show($"Your friend has left. They can knock again: {Invitation}");
        if (online == null) return;
        IHostSession session = online.AsHost();
        foreach (IReadOnlyPlayer player in online.Players)
        {
            if (player.Id == online.CurrentPlayer.Id) continue;
            try
            {
                await session.RemovePlayerAsync(player.Id);
            }
            catch (SessionException) { }
            return;
        }
```
NEW
```
        if (isLeaving || Manager.ShutdownInProgress || !Manager.IsServer || id == Manager.LocalClientId) return;
        int body = roster.BodyOf(id);
        roster.Leave(id, IsPlaying);
        // Refused, or back already on another line.
        if (!guests.Remove(id, out Knock gone)) return;
        if (IsPlaying && body >= 0) NetNotice.Show($"{Plan.Names[body]} has left. They can knock again: {Invitation}");
        if (online == null || gone.Online == "") return;
        try
        {
            await online.AsHost().RemovePlayerAsync(gone.Online);
        }
        // They left the service themselves.
        catch (SessionException) { }
```

## Assets/Scripts/Net/NetPlayer.cs

OLD
```
// A body at one moment. At is the clock of the sender in seconds.
```
NEW
```
// A body at one moment. At is the clock of the sender in seconds. With a Crew the body stands in that Room, otherwise in the world.
```

OLD
```
    public int Scene;
    public BodyState Body;
```
NEW
```
    public int Scene, Room;
    public BodyState Body;
```

OLD
```
    // The body of whoever left the castle. Only for the host.
    static Speaker? gone;
```
NEW
```

```

OLD
```
    readonly NetworkVariable<Moved> stoodAt = new NetworkVariable<Moved>(new Moved { Scene = -1 });
```
NEW
```
    readonly NetworkVariable<Moved> stoodAt = new NetworkVariable<Moved>(new Moved { Scene = -1 });
    readonly NetworkVariable<bool> isIn = new NetworkVariable<bool>();
```

OLD
```
    public Speaker Who => who.Value;
```
NEW
```
    public Speaker Who => who.Value;
    // Plays along in the night. Whoever comes later first waits for the door to be shut.
    public bool IsIn => isIn.Value;
    // Only on the host.
    public void LetIn() => isIn.Value = true;
```

OLD
```
            NetPlayer other = Everybody.Find(p => p != this);
            if (other == null) gone = null;
            // Whoever comes back gets the same body, also when the host went into it in the meantime.
            else if (other.Who == gone) other.who.Value = gone == Speaker.Nerd ? Speaker.Driver : Speaker.Nerd;
            who.Value = other != null && other.Who == Speaker.Nerd ? Speaker.Driver : Speaker.Nerd;
```
NEW
```
            who.Value = Session.Now.Enter(OwnerClientId);
```

OLD
```
        if (IsServer && !IsOwner && NetStage.Now != null) gone = Who;
```
NEW
```

```

OLD
```
        NetPlayer other = Of(wanted);
        if (NetStage.Now != null || IsReady || other == this || wanted != Speaker.Nerd && wanted != Speaker.Driver) return;
        if (other != null)
        {
            if (other.IsReady) return;
            other.who.Value = Who;
        }
        who.Value = wanted;
    }

    // The host alone in the castle went into the other body.
    public void Take(Speaker other) => who.Value = other;
```
NEW
```
        if (!Session.IsPlaying) Take(wanted);
    }

    // Only on the host.
    public void Take(Speaker wanted)
    {
        if (!Session.Now.Choose(OwnerClientId, wanted, id => Everybody.Exists(p => p.OwnerClientId == id && p.IsReady))) return;
        foreach (NetPlayer player in Everybody) player.who.Value = Session.Now.BodyOf(player.OwnerClientId);
    }
```

OLD
```
    void Send()
    {
```
NEW
```
    void Send()
    {
        if (Crew.Now != null)
        {
            if (Crew.Now.IsIn) MovedRpc(Crew.Now.Tell());
            return;
        }
```

OLD
```
        if (NetStage.Now != null) NetStage.Now.Hear(Who, moved);
```
NEW
```
        if (Crew.Now != null) Crew.Now.Hear(OwnerClientId, (int)Who, moved);
        else if (NetStage.Now != null) NetStage.Now.Hear(Who, moved);
```

OLD
```
    static void Clear()
    {
        Everybody.Clear();
        gone = null;
    }
```
NEW
```
    static void Clear() => Everybody.Clear();
```

## Assets/Scripts/Post.cs

OLD
```
    // Only where it is decided. The body is the one of whoever asks: 0 or 1.
```
NEW
```
    // Only where it is decided. The body is the one of whoever asks: its number in Crew, in the old scenes its place in the stage.
```

OLD
```
    protected static bool IsAlone => Stage.Partner.enabled;
    protected static int Me => Array.IndexOf(Stage.Bodies, Stage.Me);
```
NEW
```
    protected static bool IsAlone => Stage != null && Stage.Partner.enabled;
    protected static int Me => Crew.Now != null ? Crew.Now.Me : Array.IndexOf(Stage.Bodies, Stage.Me);
```

OLD
```
        if (hintLeft > 0f && Stage.Me.HasControl) Stage.Me.Tell(hint);
```
NEW
```
        if (hintLeft <= 0f) return;
        Player mine = Crew.Now != null ? Crew.Now.Mine : Stage.Me;
        if (mine.HasControl) mine.Tell(hint);
```

OLD
```
            else Judge(JsonUtility.FromJson<Envelope>(words).Ask, 1 - Me);
            return;
```
NEW
```
            else if (IsHere(from, out int body)) Judge(JsonUtility.FromJson<Envelope>(words).Ask, body);
            return;
```

OLD
```
    void Hear(ulong from, FastBufferReader reader)
```
NEW
```
    // False for whoever has just left, or waits for the next night.
    static bool IsHere(ulong from, out int body)
    {
        NetPlayer sender = NetPlayer.Everybody.Find(p => p.OwnerClientId == from);
        body = sender == null ? -1 : Crew.Now == null ? Array.FindIndex(Stage.Bodies, b => b.Who == sender.Who) : sender.IsIn ? (int)sender.Who : -1;
        return body >= 0;
    }

    void Hear(ulong from, FastBufferReader reader)
```

## Assets/Scripts/TalkNet.cs

OLD
```
        bool isInCastle = body != null && Mixer.Here != null;
```
NEW
```
        // In a room that does not stand here nobody is heard.
        source.mute = Crew.Now != null && body == null;
        bool isInCastle = body != null && Mixer.Here != null;
```

## Assets/Scripts/Physique.cs

OLD
```
// The two bodies that are played: your size is your hitbox, your eyes and what you can do. All numbers are only here.
```
NEW
```
// The four bodies that are played: your size is your hitbox, your eyes and what you can do. All numbers are only here.
```

OLD
```
        Big = new Physique(1.4f, 1.6f, 0.8f, 0.34f, 0.31f, 95f, true);
```
NEW
```
        Big = new Physique(1.4f, 1.6f, 0.8f, 0.34f, 0.31f, 95f, true),
        Small = new Physique(1.25f, 1.45f, 0.95f, 0.22f, 0.17f, 48f, false),
        Broad = new Physique(1.57f, 1.75f, 1.05f, 0.32f, 0.2f, 85f, false);
```

OLD
```
        Speaker.Driver => Big,
```
NEW
```
        Speaker.Driver => Big,
        Speaker.Tourist => Small,
        Speaker.Bro => Broad,
```

## Assets/Scripts/Player.cs

OLD
```
        Physique.AddTo("The big one", Physique.Big);
```
NEW
```
        Physique.AddTo("The big one", Physique.Big);
        Physique.AddTo("The tiny tourist", Physique.Small);
        Physique.AddTo("The gym bro", Physique.Broad);
```

## Assets/Scripts/Hud.cs

OLD
```
    NetStage stage;
    Carrying carrying;
```
NEW
```
    NetStage stage;
    static Player Me => Crew.Now != null ? Crew.Now.Mine : NetStage.Now != null ? NetStage.Now.Me : null;
    Carrying carrying;
```

OLD
```
        To("Run", Do.Run, () => stage.Me.Speed.magnitude > 1f),
```
NEW
```
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
```

OLD
```
        To("hold: Show your friend the paper", Do.Note, () => PrivateNotes.Now.CanShow),
        To("Tug the chain", Do.Tug, () => stage.Me.Chain != null),
```
NEW
```
        To("hold: Show your friend the paper", Do.Note, () => PrivateNotes.Now != null && PrivateNotes.Now.CanShow),
        To("Tug the chain", Do.Tug, () => Me.Chain != null),
```

OLD
```
        To("hold: See what you can touch", Do.Focus, () => stage.Me.Told != ""),
        To("Point at it", Do.Point, () => !stage.Partner.enabled),
        To("Be the other one", Do.Body, () => stage.Partner.enabled),
```
NEW
```
        To("hold: See what you can touch", Do.Focus, () => stage != null && Me.Told != ""),
        To("Point at it", Do.Point, () => stage != null && !stage.Partner.enabled),
        To("Be the other one", Do.Body, () => stage != null && stage.Partner.enabled),
```

OLD
```
        if (page.activeSelf != (stage != null)) page.SetActive(stage != null);
        if (stage == null) return;
        Player me = stage.Me;
```
NEW
```
        Player me = Me;
        if (page.activeSelf != (me != null)) page.SetActive(me != null);
        if (me == null) return;
```

OLD
```
            Vector3 seen = stage.View.WorldToViewportPoint(me.Spot.Value);
```
NEW
```
            Vector3 seen = (Crew.Now != null ? Crew.Now.View : stage.View).WorldToViewportPoint(me.Spot.Value);
```

## Assets/Scripts/Menu.cs

OLD
```
    void Meet() => lobby = Lobby.Open(() => (lobby, closedAt) = (null, Time.frameCount), () => StartCoroutine(Play(Chapters.Next)));
```
NEW
```
    void Meet() => lobby = Lobby.Open(() => (lobby, closedAt) = (null, Time.frameCount), () => StartCoroutine(Play(NightSave.Scene)));
```

## Assets/Scripts/Net/Lobby.cs

OLD
```
    // Whoever goes back to the menu also leaves the other one.
```
NEW
```
    // Whoever goes back to the menu also leaves the others.
```

OLD
```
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
        else if (friend == null) Doors("GO IN ALREADY");
        else if (friend.IsReady) Doors("START");
        else Say("Waiting until your friend is ready.", 20, -75f, Paper.Ink);
        if (mine.IsServer && friend == null) Say("Your friend can still come in later. Until then the computer plays the other one.", 17, -115f, Paper.Faded);
        if (friend != null) Say(Talk.Now.Problem == "" ? Talk.Hint : Talk.Now.Problem, 17, -165f, Talk.Now.Problem == "" ? Paper.Faded : Paper.Red);
```
NEW
```
        NetPlayer mine = NetPlayer.Mine;
        int count = NetPlayer.Everybody.Count;
        if (mine.IsServer)
        {
            Say(count < Crew.Most ? $"{count} of {Crew.Most} are here. Your friends type this:" : "All four of you are here.", 20, 208f, Paper.Ink);
            Say(Session.Now.Invitation, 36, 172f, Paper.Red);
        }
        else Say($"Your friend opened the gate. {count} of {Crew.Most} are here.", 24, 180f, Paper.Ink);
        for (int i = 0; i < Crew.Most; i++) Person((Speaker)i, 122f - i * 46f);
        Say("Choose who you are. Taking a friend's place swaps you.", 17, -52f, Paper.Faded);

        if (!mine.IsServer) Button(mine.IsReady ? "NOT READY AFTER ALL" : "READY", Low, () => mine.IsReady = !mine.IsReady);
        else if (count == 1) Doors("GO IN ALONE");
        else if (NetPlayer.Everybody.TrueForAll(p => p == mine || p.IsReady)) Doors("START");
        else Say("Waiting until everybody is ready.", 20, Low, Paper.Ink);
        if (mine.IsServer && count < Crew.Most) Say("Friends can still come later. They join you between two nights.", 17, -132f, Paper.Faded);
        if (count > 1) Say(Talk.Now.Problem == "" ? Talk.Hint : Talk.Now.Problem, 17, -170f, Talk.Now.Problem == "" ? Paper.Faded : Paper.Red);
```

OLD
```
            Say("Your friend is already inside. You are being shown in...", 24, 40f, Paper.Ink);
```
NEW
```
            Say("Your friends are already inside. You are being shown in...", 24, 40f, Paper.Ink);
```

OLD
```
    static readonly Vector2 Size = new Vector2(680f, 560f), Line = new Vector2(420f, 44f);
```
NEW
```
    static readonly Vector2 Size = new Vector2(680f, 620f), Line = new Vector2(420f, 44f);
    // Where the button is that goes on.
    const float Low = -94f;
```

OLD
```
        if (Chapters.Now == 0)
        {
            Button(words, -75f, () => Leave(false));
            return;
        }
        lines.Add(Paper.Button(sheet, "CONTINUE", new Vector2(-107f, -75f), new Vector2(205f, Line.y), () => Leave(true)));
        lines.Add(Paper.Button(sheet, "NEW NIGHT", new Vector2(107f, -75f), new Vector2(205f, Line.y), () => Leave(false)));
```
NEW
```
        if (!NightSave.Has)
        {
            Button(words, Low, () => Leave(false));
            return;
        }
        lines.Add(Paper.Button(sheet, "CONTINUE", new Vector2(-107f, Low), new Vector2(205f, Line.y), () => Leave(true)));
        lines.Add(Paper.Button(sheet, "NEW NIGHT", new Vector2(107f, Low), new Vector2(205f, Line.y), () => Leave(false)));
```

OLD
```
        if (isGoingOn) Chapters.Continue();
        else Chapters.Choose(0);
        NetWorld.Now.StartRpc();
```
NEW
```
        NightSave.Choose(isGoingOn);
        NetWorld.Now.StartRpc();
```

OLD
```
        string taken = player == null ? "nobody yet" : player == NetPlayer.Mine ? "you" : player.IsReady ? "your friend, ready" : "your friend";
```
NEW
```
        string taken = player == null ? "nobody yet" : player == NetPlayer.Mine ? "you" : player.IsReady ? "a friend, ready" : "a friend";
```
