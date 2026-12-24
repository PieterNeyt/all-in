# Fixes of playing with a code
On Drafts/Round11/Merged of 24-12 (the part `join` is in it). Put this part in after all of Drafts/Round11/parts.txt. No prefab and no scene changes. Without a linked project nothing looks different: the button with a code stays away.

## 1. The way with a code, from the button to the end
`Assets/Scripts/Net/Session.cs`

OLD
```
    const string Full = "There are already four of you in there.", Different
```
NEW
```
    const string Full = CodeWords.Full, Different
```

OLD
```
    const string PersonKey = "Person", KnockedKey = "Knocked at";
```
NEW
```
    const string Offline = "The internet was gone too long, so the castle closed. Open it again for a new code.";
    const string PersonKey = "Person", KnockedKey = "Knocked at";
    // Seconds for the whole way with a code. The host answers a knock within 10.
    const float Patience = 40f;
```

OLD
```
    public bool IsBusy { get; private set; }
```
NEW
```
    // Unity does not allow voice chat over its Relay: docs.unity.com/en-us/mps-sdk/networking/fair-usage.
    public bool HasVoice => Wire.Protocol != UnityTransport.ProtocolType.RelayUnityTransport;
    // The service cannot always stop halfway.
    public bool IsTurningBack => IsBusy && isLeaving;

    public bool IsBusy { get; private set; }
```

OLD
```
    ISession online;
    CancellationTokenSource stop;
    string wanted;
    bool isLeaving, isGoingHome;
```
NEW
```
    ISession online;
    Task signingIn, handingIn = Task.CompletedTask;
    CancellationTokenSource stop;
    string wanted;
    float until;
    bool isLeaving, isGoingHome, isTrying;
```

OLD
```
        if (knocking.Count > 0 && !Passage.IsShut) Answer(knocking.Dequeue());
```
NEW
```
        if (knocking.Count > 0 && !Passage.IsShut) Answer(knocking.Dequeue());
        if (isTrying && Time.unscaledTime > until) stop.Cancel();
```

OLD
```
        else if (withCode) Online(HostOnline());
```
NEW
```
        else if (withCode) Online(true, HostOnline);
```

OLD
```
        else if (!wanted.Contains(".")) Online(JoinOnline());
```
NEW
```
        else if (!wanted.Contains(".")) Online(false, JoinOnline);
```

OLD
```
        if (online != null) LeaveOnline();
        else Manager.Shutdown();
    }
```
NEW
```
        if (online != null) LeaveOnline();
        Manager.Shutdown();
    }
```

OLD
```
    async void Online(Task attempt)
    {
        try
        {
            await attempt;
            IsBusy = false;
        }
        catch (OperationCanceledException)
        {
            Fail("");
        }
        catch (SessionException e)
        {
            Fail(e.Error == SessionError.SessionNotFound || e.Error == SessionError.InvalidParameter ? "No castle has that code." : "That did not work: " + e.Message);
        }
        catch (Exception e) when (e is RequestFailedException || e is ServicesInitializationException)
        {
            Fail("No answer from the internet: " + e.Message);
        }
    }

    async Task SignIn()
    {
        stop = new CancellationTokenSource();
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        stop.Token.ThrowIfCancellationRequested();
    }
```
NEW
```
    async void Online(bool isHost, Func<Task> attempt)
    {
        (stop, until, isTrying) = (new CancellationTokenSource(), Time.unscaledTime + Patience, true);
        string why = "";
        try
        {
            await SignIn();
            await attempt();
        }
        catch (OperationCanceledException)
        {
            why = CodeWords.TooLong(isHost);
        }
        catch (SessionException e)
        {
            why = CodeWords.Of(isHost, e.Error, e.Message);
        }
        catch (RequestFailedException e)
        {
            why = CodeWords.OfSignIn(isHost, e.ErrorCode, e.Message);
        }
        catch (ServicesInitializationException e)
        {
            why = CodeWords.OfSignIn(isHost, CommonErrorCodes.Unknown, e.Message);
        }
        isTrying = false;
        // A try that stopped halfway can leave the line open.
        if (why != "") Manager.Shutdown();
        // What the host said to a guest is the better reason.
        Fail(isLeaving ? "" : Problem != "" ? Problem : why);
    }

    async Task SignIn()
    {
        // Whoever knocks at the same castle again has to be out of it first.
        await Await(handingIn);
        if (signingIn == null || signingIn.IsCompleted && !(signingIn.IsCompletedSuccessfully && AuthenticationService.Instance.IsAuthorized)) signingIn = Register();
        await Await(signingIn);
        await signingIn;
    }

    // No account and no name: the service remembers this computer.
    static async Task Register()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsAuthorized) await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // Until it is done or the player does not want to wait any longer.
    async Task Await(Task what)
    {
        var stopped = new TaskCompletionSource<bool>();
        using (stop.Token.Register(() => stopped.TrySetResult(true))) await Task.WhenAny(what, stopped.Task);
        stop.Token.ThrowIfCancellationRequested();
    }
```

OLD
```
        await SignIn();
        online = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = Crew.Most, IsPrivate = true }.WithRelayNetwork(), stop.Token);
        Invitation = online.Code;
    }
```
NEW
```
        Keep(await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = Crew.Most, IsPrivate = true }.WithRelayNetwork(), stop.Token));
    }
```

OLD
```
        await SignIn();
        // The host hears it
```
NEW
```
        wanted = CodeWords.Clean(wanted);
        // The host hears it
```

OLD
```
        online = await MultiplayerService.Instance.JoinSessionByCodeAsync(wanted.ToUpperInvariant(), new JoinSessionOptions(), stop.Token);
        Invitation = online.Code;
    }

    async void LeaveOnline()
    {
        ISession left = online;
        online = null;
        try
        {
            if (left.IsHost) await left.AsHost().DeleteAsync();
            else await left.LeaveAsync();
        }
        // The other one was gone first, or the internet is.
        catch (SessionException)
        {
            Manager.Shutdown();
        }
    }
```
NEW
```
        Keep(await MultiplayerService.Instance.JoinSessionByCodeAsync(wanted, new JoinSessionOptions(), stop.Token));
    }

    // The last steps of the service do not stop for anybody, so the line can be gone again.
    void Keep(ISession made)
    {
        online = made;
        Invitation = online.Code;
        if (Manager.IsListening && !stop.IsCancellationRequested) return;
        LeaveOnline();
        stop.Token.ThrowIfCancellationRequested();
        throw new SessionException("the line fell away", SessionError.NetworkSetupFailed, null);
    }

    void LeaveOnline()
    {
        handingIn = HandIn(online);
        online = null;
        Manager.Shutdown();
    }

    static async Task HandIn(ISession left)
    {
        try
        {
            if (left.IsHost) await left.AsHost().DeleteAsync();
            else await left.LeaveAsync();
        }
        // The other one was gone first, or the internet is.
        catch (SessionException) { }
    }
```

OLD
```
        if (!isLeaving && !wasHost && !isOver) Problem =
```
NEW
```
        if (!isLeaving && wasHost && online != null) Problem = Offline;
        if (!isLeaving && !wasHost && !isOver) Problem =
```

OLD
```
        (IsOn, IsBusy, isGoingHome) = (false, false, true);
```
NEW
```
        (IsOn, IsBusy, isGoingHome) = (false, isTrying, true);
```

OLD
```
        string nobody = $"Nobody opens at {wanted}.
```
NEW
```
        if (!HasVoice) return "The code is right, but the castle does not answer. Your friend may be on the way to another room: knock again.";
        string nobody = $"Nobody opens at {wanted}.
```

## 2. The sheet at the gate
`Assets/Scripts/Net/Lobby.cs`

OLD
```
        if (!IsInside) return (IsBusy ? "b" : "a") + (Session.Now == null ? "" : Session.Now.Problem);
        string look = "c" + Session.Now.Invitation
```
NEW
```
        if (!IsInside) return (IsBusy ? "b" : "a") + (Session.Now == null ? "" : Session.Now.Problem + Session.Now.IsTurningBack);
        string look = "c" + Session.Now.Invitation + Session.Now.IsBusy
```

OLD
```
        Say("Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        Say("This can take 20 seconds.", 17, 5f, Paper.Faded);
        Button("NEVER MIND", -60f, Session.Now.Leave);
```
NEW
```
        Say(Session.Now.IsTurningBack ? "Turning back..." : "Somebody is walking to the gate...", 24, 40f, Paper.Ink);
        Say("This can take half a minute.", 17, 5f, Paper.Faded);
        Button("NEVER MIND", -60f, Session.Now.Leave);
```

OLD
```
        else Say("Windows may ask about the network: choose Allow, or nobody can come in.\nThe question can be behind the game: Alt+Tab.", 17, -174f, Paper.Ink);
```
NEW
```
        else if (Session.Now.HasVoice) Say("Windows may ask about the network: choose Allow, or nobody can come in.\nThe question can be behind the game: Alt+Tab.", 17, -174f, Paper.Ink);
        else Say("Send your friends the code. It works as long as your castle is open.\n" + Talk.NoVoice, 17, -174f, Paper.Ink);
```

OLD
```
        if (session.Invitation == "") Say("No network.
```
NEW
```
        if (session.IsBusy) Say("Your code is on its way...", 24, 172f, Paper.Faded);
        else if (session.Invitation == "") Say("No network.
```

## 3. No voices over the Relay, but the demon still hears you
`Assets/Scripts/Talk.cs`

OLD
```
    // What to do to be heard, for the lobby.
    public static string Hint => Chosen
```
NEW
```
    public const string NoVoice = "With a code there is no voice chat in the game: call each other, such as on Discord.";
    // What to do to be heard, for the lobby.
    public static string Hint => !Session.Now.HasVoice ? NoVoice : Chosen
```

OLD
```
        TalkCodec.Write(piece, which, !Settings.HostHears.IsOn, ref state, packet);
        Wire.Send(packet, decibels);
```
NEW
```
        if (!Session.Now.HasVoice)
        {
            Wire.SendLoudness(decibels);
            return;
        }
        TalkCodec.Write(piece, which, !Settings.HostHears.IsOn, ref state, packet);
        Wire.Send(packet, decibels);
```

OLD
```
        IsSending = Chosen == How.Open ? isLoud : sinceKey < LetGo;
```
NEW
```
        // Without voice chat there is no key to hold; The host hears you is the setting that counts then.
        IsSending = Chosen == How.Open || !Session.Now.HasVoice ? isLoud : sinceKey < LetGo;
```

`Assets/Scripts/Hud.cs`

OLD
```
Talk.Now.IsListening && Talk.Chosen == Talk.How.Push),
```
NEW
```
Talk.Now.IsListening && Session.Now.HasVoice && Talk.Chosen == Talk.How.Push),
```

`Assets/Scripts/TalkNet.cs`

OLD
```
    readonly float[] piece = new float[TalkCodec.Frame];
    TalkVoice voice;
```
NEW
```
    const float Often = 0.05f;

    readonly float[] piece = new float[TalkCodec.Frame];
    TalkVoice voice;
    float toldAt;
```

OLD
```
    void Hear(float decibels) =>
```
NEW
```
    // Over a line that may not carry voices: only how loud, for whoever listens in the dark.
    public void SendLoudness(float decibels)
    {
        if (!Settings.HostHears.IsOn) return;
        Hear(decibels);
        if (Time.unscaledTime - toldAt < Often) return;
        toldAt = Time.unscaledTime;
        LoudRpc(Loudness);
    }

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    void LoudRpc(float loudness) => Loudness = Mathf.Max(Loudness, loudness);

    void Hear(float decibels) =>
```

## What there was and what was missing
Packages: Netcode 3.2.1, Multiplayer Services 2.5.1 (Relay, Lobby and signing in) and Transport are in already. Nothing to add. `cloudProjectId` is empty, so there was no button with a code.
The start could sign in, create, join and leave. Wrong or missing:
- A refusal (full, other version) was written over by "That did not work".
- NEVER MIND did nothing while signing in, and there was no time limit.
- A castle that was made after NEVER MIND stayed with the service.
- The host read "No network" until the code was there, and nothing at all when the internet fell away.
- Leaving a castle with a code could stop the next game, opened with an address right after it.
- Voices went over the Relay.

## CHOICES
- **No voices over the Relay.** Asked for, not done: Unity's page Fair usage calls voice chat unfair use, with slowing down or ending the service as the consequence. The size was no problem: 165 bytes a packet, of the 1400 that fit. A number for how loud somebody is goes 20 times a second, so the demon still hears everybody. The setting "The host hears you" turns that off. With a code there is no key to hold for it.
- Voices with a code need a decision: Vivox (free to 5,000 people at once, a package more, our echoes and distances to be made again) or Steam.
- No falling back by itself to an address: the sheet says it, and the button is on the same sheet.
- The whole attempt gets 40 s. The Relay drops a computer that stands still for 10 s; with an address that is 15 s. Loading may not stand still that long.

## Later: which service
| | Unity Relay | Steam | Epic Online Services |
|---|---|---|---|
| Costs | 50 CCU and 3 GiB per CCU free, then $0.16 per CCU and $0.09 per GiB | $100 once per game, back after $1,000 of sales; no price given for the network | free by Epic's own words |
| Friends need | the code | Steam, and the game in their library | not checked: whether it works without an Epic account |
| Own voice chat | forbidden | Steam's page on voice advises its own network for it | has a voice service of its own; our own voice over it not checked |
| Work for us | this part, and linking | another transport, lobby and invitations | the same, and a developer account |
| When | now | best for a release: invitations, and our own voices stay | only for playing across shops |

Sources (24-12-2026): unity.com/products/gaming-services/pricing, support.unity.com articles 4410136449812 and 6821475035412, docs.unity.com (mps-sdk/networking/fair-usage, relay/relay-servers, mps-sdk/rate-limits, services/pricing-and-billing, projects/configure-project-for-unity-cloud), partner.steamgames.com (gettingstarted/appfee, features/voice), epicgames.com news on free voice. The names of the buttons in Project Settings were found in the installed 6000.7.1f1.

## NOT proven
- Nothing was played over the Relay: that needs the linked project and two computers. Two games on one computer count as one player for the service.
- The words of the service for full, a bad code and already inside come from the package and from expectation, not from an answer that was seen. When they differ, the player reads the service's own words.
- The question about children and the Launch button were not seen in this version; the pages of Unity do not agree about them.
- The data is reckoned from the size of the packets, without the JSON of `Post`. Look at Service Usage after the first evening.
- To test by hand: wrong code, fifth player, other version, NEVER MIND at every moment, host leaves, host's internet out for 20 s, guest's game killed and back, then a game with an address right after one with a code.
