# Rejoin and a save per room
Check: `node AgentScripts/fixes.js Drafts/Round7/rejoin/FIXES.md`. Goes together with the new file Assets/Scripts/Net/NetNotice.cs.

## Assets/Scripts/Net/Session.cs
OLD
```
using System;
using System.Linq;
using System.Net;
```
NEW
```
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
```
OLD
```
    const string Full = "There are already two of you in there.", Different = "Your friend has another version of the game.";
```
NEW
```
    const string Full = "There are already two of you in there.", Different = "Your friend has another version of the game.";
    const string HostGone = "Your friend's castle is gone, or the way to it is.\nKnock again when it is open.";
    const string PersonKey = "Person", KnockedKey = "Knocked at";
```
OLD
```
    ISession online;
    CancellationTokenSource stop;
```
NEW
```
    // Where this computer got in last, to knock there again.
    public static string KnockedLast => PlayerPrefs.GetString(KnockedKey, "");

    struct Knock
    {
        public ulong Id;
        public string Person;
        public NetworkManager.ConnectionApprovalResponse Answer;
    }

    // Only for the host.
    readonly Queue<Knock> knocking = new Queue<Knock>();
    Knock guest;

    ISession online;
    CancellationTokenSource stop;
```
OLD
```
        Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version);
```
NEW
```
        Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version + "\n" + Person());
```
OLD
```
        Manager.OnClientConnectedCallback += id => IsOn |= id == Manager.LocalClientId;
```
NEW
```
        Manager.OnClientConnectedCallback += Arrived;
```
OLD
```
    void Update()
    {
        if (!isGoingHome) return;
```
NEW
```
    // A number of its own for every computer, so that the host knows who comes back.
    static string Person()
    {
        if (!PlayerPrefs.HasKey(PersonKey)) PlayerPrefs.SetString(PersonKey, Guid.NewGuid().ToString("N"));
        return PlayerPrefs.GetString(PersonKey);
    }

    void Arrived(ulong id)
    {
        if (id == Manager.LocalClientId)
        {
            IsOn = true;
            if (!Manager.IsServer) PlayerPrefs.SetString(KnockedKey, wanted);
        }
        else if (Manager.IsServer && NetStage.Now != null) NetNotice.Show("Your friend is here.");
    }

    void Update()
    {
        // Between two scenes nobody can be told where we are.
        if (knocking.Count > 0 && !Passage.IsShut) Answer(knocking.Dequeue());
        if (!isGoingHome) return;
```
OLD
```
        bool isMe = request.ClientNetworkId == NetworkManager.ServerClientId;
        if (!isMe) response.Reason = Encoding.UTF8.GetString(request.Payload) != Application.version ? Different : NetPlayer.Everybody.Count > 1 ? Full : "";
        response.Approved = response.CreatePlayerObject = string.IsNullOrEmpty(response.Reason);
    }
```
NEW
```
        if (request.ClientNetworkId == NetworkManager.ServerClientId)
        {
            response.Approved = response.CreatePlayerObject = true;
            return;
        }
        string[] card = Encoding.UTF8.GetString(request.Payload).Split('\n');
        if (card.Length != 2 || card[0] != Application.version) response.Reason = Different;
        else
        {
            response.Pending = true;
            knocking.Enqueue(new Knock { Id = request.ClientNetworkId, Person = card[1], Answer = response });
        }
    }

    void Answer(Knock knock)
    {
        knock.Answer.Pending = false;
        // Gone again while they waited.
        if (!Manager.PendingClients.ContainsKey(knock.Id)) return;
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
        knock.Answer.Approved = knock.Answer.CreatePlayerObject = true;
    }

    // Read by the player.
    public void Forget() => Problem = "";
```
OLD
```
        if (isLeaving || !Manager.IsServer || id == Manager.LocalClientId || online == null) return;
```
NEW
```
        if (isLeaving || Manager.ShutdownInProgress || !Manager.IsServer || id == Manager.LocalClientId || id != guest.Id) return;
        if (NetStage.Now != null) NetNotice.Show($"Your friend is gone. The computer helps you until they knock again at {Invitation}");
        if (online == null) return;
```
OLD
```
        if (!isLeaving && !wasHost) Problem = reason == Full || reason == Different ? reason : IsOn ? "The other computer is gone." : $"Nobody opens at {wanted}.";
        (IsOn, IsBusy, isGoingHome) = (false, false, true);
```
NEW
```
        // In the last part the host can be done first.
        bool isOver = Chapters.IndexOf(SceneManager.GetActiveScene().name) == Chapters.All.Length - 1;
        if (!isLeaving && !wasHost && !isOver) Problem = reason == Full || reason == Different ? reason : IsOn ? HostGone : $"Nobody opens at {wanted}.";
        (IsOn, IsBusy, isGoingHome) = (false, false, true);
        knocking.Clear();
```

## Assets/Scripts/Net/NetPlayer.cs
OLD
```
    public static readonly List<NetPlayer> Everybody = new List<NetPlayer>();
```
NEW
```
    public static readonly List<NetPlayer> Everybody = new List<NetPlayer>();
    // The body of whoever left the castle. Only for the host.
    static Speaker? gone;
```
OLD
```
            who.Value = Everybody.Exists(p => p != this && p.Who == Speaker.Nerd) ? Speaker.Driver : Speaker.Nerd;
```
NEW
```
            NetPlayer other = Everybody.Find(p => p != this);
            if (other == null) gone = null;
            // Whoever comes back gets the same body, also when the host went into it in the meantime.
            else if (other.Who == gone) other.who.Value = gone == Speaker.Nerd ? Speaker.Driver : Speaker.Nerd;
            who.Value = other != null && other.Who == Speaker.Nerd ? Speaker.Driver : Speaker.Nerd;
```
OLD
```
        Everybody.Remove(this);
```
NEW
```
        Everybody.Remove(this);
        if (IsServer && !IsOwner && NetStage.Now != null) gone = Who;
```
OLD
```
    static void Clear() => Everybody.Clear();
```
NEW
```
    static void Clear()
    {
        Everybody.Clear();
        gone = null;
    }
```

## Assets/Scripts/Net/Lobby.cs
OLD
```
    void OnDestroy()
    {
        if (world != null) world.Started -= Begin;
```
NEW
```
    void Awake() => typed = Session.KnockedLast;

    void OnDestroy()
    {
        if (world != null) world.Started -= Begin;
```
OLD
```
        if (session != null && (session.IsBusy || session.IsOn)) session.Leave();
```
NEW
```
        if (session != null && (session.IsBusy || session.IsOn)) session.Leave();
        if (session != null) session.Forget();
```
OLD
```
    static bool IsBusy => Session.Now != null && (Session.Now.IsBusy || Session.Now.IsOn);
```
NEW
```
    static bool IsBusy => Session.Now != null && (Session.Now.IsBusy || Session.Now.IsOn);

    // The friend is past the gate already, and this computer is on its way there.
    static bool IsUnderWay => NetWorld.Now != null && NetWorld.Now.Scene >= 0;
```
OLD
```
        string look = "c" + Session.Now.Invitation + (Talk.Now == null ? "" : Talk.Now.Problem);
```
NEW
```
        string look = "c" + Session.Now.Invitation + (Talk.Now == null ? "" : Talk.Now.Problem) + IsUnderWay;
```
OLD
```
        NetPlayer mine = NetPlayer.Mine, friend = NetPlayer.Everybody.Find(p => p != mine);
```
NEW
```
        if (IsUnderWay)
        {
            Say("Your friend is already inside. You are being shown in...", 24, 40f, Paper.Ink);
            Button("LEAVE", -225f, Close);
            return;
        }
        NetPlayer mine = NetPlayer.Mine, friend = NetPlayer.Everybody.Find(p => p != mine);
```
OLD
```
            Button(words, -75f, () => Leave(0));
```
NEW
```
            Button(words, -75f, () => Leave(false));
```
OLD
```
() => Leave(Chapters.Now)));
```
NEW
```
() => Leave(true)));
```
OLD
```
new Vector2(205f, Line.y), () => Leave(0)));
```
NEW
```
new Vector2(205f, Line.y), () => Leave(false)));
```
OLD
```
    static void Leave(int part)
    {
        Chapters.Choose(part);
```
NEW
```
    static void Leave(bool isGoingOn)
    {
        if (isGoingOn) Chapters.Continue();
        else Chapters.Choose(0);
```

## Assets/Scripts/Menu.cs
OLD
```
        if (!BrightnessPage.WasSeen) Show(BrightnessPage.Open);
```
NEW
```
        if (!BrightnessPage.WasSeen) Show(BrightnessPage.Open);
        // Thrown out: at the gate it says why, and one button knocks again.
        else if (Session.Now != null && Session.Now.Problem != "") Meet();
```
OLD
```
            case Choice.Friend: lobby = Lobby.Open(() => (lobby, closedAt) = (null, Time.frameCount), () => StartCoroutine(Play(Chapters.Next))); break;
            case Choice.Continue: Go(Chapters.Now); break;
```
NEW
```
            case Choice.Friend: Meet(); break;
            case Choice.Continue:
                Chapters.Continue();
                StartCoroutine(Play(Chapters.Next));
                break;
```
OLD
```
    void Show(Func<Action, Sheet> open) => sheet =
```
NEW
```
    void Meet() => lobby = Lobby.Open(() => (lobby, closedAt) = (null, Time.frameCount), () => StartCoroutine(Play(Chapters.Next)));

    void Show(Func<Action, Sheet> open) => sheet =
```

## Assets/Scripts/Chapters.cs
OLD
```
CarriedKey = "Carried into ";
```
NEW
```
CarriedKey = "Carried into ", KeptKey = "Kept";
```
OLD
```
    static string before;
```
NEW
```
    static string before;
    static bool isGoingOn;
```
OLD
```
        Next = All[part].scene;
        Unpack(PlayerPrefs.GetString(CarriedKey + Next, ""));
    }
```
NEW
```
        (Next, isGoingOn) = (All[part].scene, false);
        Unpack(PlayerPrefs.GetString(CarriedKey + Next, ""));
    }

    // The part of this night, and in it as far as it was kept.
    public static void Continue()
    {
        Choose(Now);
        isGoingOn = true;
    }

    // What a part wants to have back after Continue. Only the part of this night has something.
    public static void Keep(string words)
    {
        PlayerPrefs.SetString(KeptKey, words);
        PlayerPrefs.Save();
    }

    // For the Awake of that part. Nothing: it begins at its beginning.
    public static string Kept => isGoingOn ? PlayerPrefs.GetString(KeptKey, "") : "";
```
OLD
```
        before = "";
```
NEW
```
        (before, isGoingOn) = ("", false);
```
OLD
```
        PlayerPrefs.SetInt(NowKey, part);
```
NEW
```
        if (!isGoingOn) PlayerPrefs.DeleteKey(KeptKey);
        isGoingOn = false;
        PlayerPrefs.SetInt(NowKey, part);
```

## Assets/Scripts/Post.cs
OLD
```
    protected static bool Decides => Session.Decides;
```
NEW
```
    protected static bool Decides => Session.Decides;
    // State is the truth here, and not what it was before the host was heard.
    protected bool KnowsAll => Decides || hasHeard;
```

## Assets/Scripts/RoomPuzzle.cs
OLD
```
    bool IsDone { get; }
```
NEW
```
    bool IsDone { get; }
    // How it is now, in words, for when the night is continued. Put back before its Start.
    string Kept { get; set; }
```

## Assets/Scripts/RoomGame.cs
OLD
```
    bool hasHostSpoken, isJudge;
```
NEW
```
    bool hasHostSpoken, isJudge, isCaughtUp;
```
OLD
```
    public abstract bool IsDone { get; }
    public abstract string PromptOf(int handle);
```
NEW
```
    // Shows at once and without a sound what was done before anybody here saw it.
    protected static bool IsCatchingUp { get; private set; }

    public abstract bool IsDone { get; }
    public string Kept
    {
        get => JsonUtility.ToJson(State);
        set => State = JsonUtility.FromJson<TState>(value);
    }
    public abstract string PromptOf(int handle);
```
OLD
```
        if (isJudge) Decide(delta);
        Show(delta);
```
NEW
```
        if (isJudge) Decide(delta);
        if (!isCaughtUp && KnowsAll) CatchUp();
        Show(delta);
```
OLD
```
    // Before the legs find out where they stand.
```
NEW
```
    void CatchUp()
    {
        const float Long = 60f;
        isCaughtUp = true;
        if (!IsDone) return;
        IsCatchingUp = true;
        Show(Long);
        IsCatchingUp = false;
    }

    // Before the legs find out where they stand.
```
OLD
```
        AudioSource source = Mixer.Here.Play(name, place, loudness);
```
NEW
```
        AudioSource source = Mixer.Here.Play(name, place, IsCatchingUp ? 0f : loudness);
```

## Assets/Scripts/CastleRules.cs
OLD
```
    public bool HasCalled, FeltTug, IsOver, WereLate;
```
NEW
```
    public bool HasCalled, FeltTug, IsOver, WereLate;
    // How often the friends have talked through the walls.
    public int Talks;
```

## Assets/Scripts/Moving.cs
OLD
```
using System;
using System.Collections;
using UnityEngine;
```
NEW
```
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
```
OLD
```
// The castle that moves, on both computers.
```
NEW
```
// What is there again after Continue: the evening, and the games that are done.
[Serializable]
public class MovingSave
{
    [Serializable]
    public struct Game
    {
        // The place of the game among those in its room.
        public int Room, Place;
        public string State;
    }

    public MovingState Evening;
    public List<Game> Games = new List<Game>();
}

// The castle that moves, on both computers.
```
OLD
```
UntilTwelfth = 10f * LastStrokes + Silence;
```
NEW
```
UntilTwelfth = 10f * LastStrokes + Silence;
    // In hours. Nobody comes back a moment before midnight.
    const float LeastLeft = 0.6f;
```
OLD
```
    int hour, struck, sent;
    bool isOver;
```
NEW
```
    int hour, struck, sent, kept;
    bool isOver, isJudge, isContinued;
```
OLD
```
        rules = new CastleRules(State);
        locked = new bool[Doors.Length];
```
NEW
```
        // A guest whose host is gone keeps nothing.
        isJudge = Decides;
        puzzles = Array.ConvertAll(Rooms, r => r == null ? new IRoomPuzzle[0] : r.GetComponentsInChildren<IRoomPuzzle>(true));
        if (isJudge && Chapters.Kept != "") Continue(JsonUtility.FromJson<MovingSave>(Chapters.Kept));
        rules = new CastleRules(State);
        locked = new bool[Doors.Length];
```
OLD
```
        (mirrorSize, mirrorMiddle) = (Mirror.size, Mirror.center);
        puzzles = Array.ConvertAll(Rooms, r => r == null ? new IRoomPuzzle[0] : r.GetComponentsInChildren<IRoomPuzzle>(true));
    }
```
NEW
```
        (mirrorSize, mirrorMiddle) = (Mirror.size, Mirror.center);
    }

    // Before the games themselves start.
    void Continue(MovingSave save)
    {
        isContinued = true;
        State = save.Evening;
        // The evening begins again in the room where it was left, and that room stands where the first one always does.
        (State.IsBegun, State.At, State.Turn, State.LampsOut, State.Mouth) = (false, Vector3.zero, 0f, 0, Mouth.Near);
        State.Clock = Mathf.Min(State.Clock, Ring.Midnight - LeastLeft);
        foreach (MovingSave.Game game in save.Games) puzzles[game.Room][game.Place].Kept = game.State;
    }

    // Every time when all doors are shut and something is different.
    void Keep()
    {
        int now = HashCode.Combine(State.Room, State.Hour, State.Struck, State.Solved, State.Rugs, State.Talks);
        if (now == kept || State.Port >= 0 || State.IsOver || State.Struck >= Ring.Midnight) return;
        kept = now;
        var save = new MovingSave { Evening = State };
        for (int room = 0; room < puzzles.Length; room++)
            for (int i = 0; i < puzzles[room].Length; i++)
                if (puzzles[room][i].IsDone) save.Games.Add(new MovingSave.Game { Room = room, Place = i, State = puzzles[room][i].Kept });
        Chapters.Keep(JsonUtility.ToJson(save));
    }
```
OLD
```
            if (Rooms[i] != null) Tune.Button($"Castle/Go to/{Rooms[i].Name}", () => GoTo(room), this);
        }
        Show();
    }
```
NEW
```
            if (Rooms[i] != null) Tune.Button($"Castle/Go to/{Rooms[i].Name}", () => GoTo(room), this);
        }
        Show();
        // In the first room everybody stands beside the bed already.
        if (isContinued && State.Room != 1) Put(State.Room);
    }
```
OLD
```
        Show();
        Transform port = PortOf(room,
```
NEW
```
        Show();
        Put(room);
    }

    // Both of them, with the door behind them.
    void Put(int room)
    {
        Transform port = PortOf(room,
```
OLD
```
        if (Decides && State.IsBegun) Decide();
```
NEW
```
        if (isJudge && State.IsBegun) Decide();
```
OLD
```
        if (port < 0 && State.Port >= 0) Opened?.Invoke(State.Nook);
```
NEW
```
        if (port < 0 && State.Port >= 0) Opened?.Invoke(State.Nook);
        Keep();
```
