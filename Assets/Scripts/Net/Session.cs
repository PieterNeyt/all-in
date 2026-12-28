using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

// Up to four computers in one castle. Host and Join are all the menu needs; whoever plays alone never makes one of these.
public class Session : MonoBehaviour
{
    public const string Menu = "Menu";
#if ALLIN_TOUR
    // Somebody can have his own castle open while the test runs.
    const ushort Port = 7787;
#else
    const ushort Port = 7777;
#endif
    const string Full = "There are already four of you in there.", Different = "Your friend has another version of the game.";
    const string HostGone = "Your friend's castle is gone, or the way to it is.\nKnock again when it is open.";
    const string PersonKey = "Person", KnockedKey = "Knocked at";
    const string NoCloud = "That is not an address. Type the numbers your friend sees, such as 192.168.0.12.";

    public NetworkManager Manager;
    public UnityTransport Wire;
    // Made by the host, and then by itself on the other computer.
    public GameObject World;

    public static Session Now { get; private set; }
    // The host, and also somebody who plays alone. Not a guest who lost the host, as long as he is in that scene.
    public static bool Decides => IsTogether ? Now.Manager.IsServer : Now == null || SceneManager.GetActiveScene() != Now.lost;
    public static bool IsTogether => Now != null && Now.Manager.IsListening;
    // Codes only work when the project is linked to Unity Cloud.
    public static bool HasCloud => !string.IsNullOrEmpty(Application.cloudProjectId);

    // Seconds that something is on its way to the furthest other computer.
    public float Travel => (Manager.IsServer ? Manager.ConnectedClientsIds.Where(id => id != Manager.LocalClientId).Select(Wire.GetCurrentRtt).DefaultIfEmpty().Max() : Wire.GetCurrentRtt(NetworkManager.ServerClientId)) / 2000f;

    public bool IsBusy { get; private set; }
    public bool IsOn { get; private set; }
    // What went wrong last, for the player to read.
    public string Problem { get; private set; } = "";
    // What the friend has to type: a code or an address.
    public string Invitation { get; private set; } = "";
    // The address on this network, and the one of Tailscale. Empty when there is none. A code has neither.
    public string Near { get; private set; } = "";
    public string Far { get; private set; } = "";

    // Where this computer got in last, to knock there again.
    public static string KnockedLast => PlayerPrefs.GetString(KnockedKey, "");

    struct Knock
    {
        public ulong Id;
        // Of the computer, and of the service when it came with a code.
        public string Person, Online, Name;
        public NetworkManager.ConnectionApprovalResponse Answer;
    }

    // Only for the host.
    readonly Queue<Knock> knocking = new Queue<Knock>();
    readonly Dictionary<ulong, Knock> guests = new Dictionary<ulong, Knock>();
    Roster roster;

    ISession online;
    CancellationTokenSource stop;
    string wanted;
    bool isLeaving, isGoingHome;
    // Where this computer was a guest when the line went.
    Scene lost;

    public static Session Open()
    {
        if (Now == null) Now = Instantiate(Resources.Load<Session>("Net"));
        return Now;
    }

    // Takes everybody along to a scene. A guest does nothing and is taken along.
    public static void Go(string scene)
    {
        if (Decides) Passage.Go(scene);
    }

    // Some time before Go, when it is sure: both computers load the scene while everybody plays.
    public static void Prepare(string scene)
    {
        if (Decides) Passage.Prepare(scene);
    }

    // The same as Go, behind a movement of your own. Call it on both computers, from what both know.
    public static void Take(string scene, Cover cover)
    {
        Passage.Behind(cover);
        Go(scene);
    }

    // Out of the castle, also when nobody else is there.
    public static void Home()
    {
        if (IsTogether) Now.Leave();
        else Passage.Go(Menu);
    }

    void Awake()
    {
        // That one lets the guest load only when the host is there. Passage does it on both at once.
        Manager.NetworkConfig.EnableSceneManagement = false;
        if (!Manager.NetworkConfig.Prefabs.Contains(World)) Manager.AddNetworkPrefab(World);
        ShowCard("");
        Manager.ConnectionApprovalCallback = Judge;
        Manager.OnServerStarted += () => Instantiate(World).GetComponent<NetworkObject>().Spawn();
        Manager.OnClientStarted += () => Passage.Watch();
        Manager.OnClientConnectedCallback += Arrived;
        Manager.OnClientDisconnectCallback += MakeRoom;
        Manager.OnClientStopped += Stopped;
    }

    void ShowCard(string online) => Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version + "\n" + Person() + "\n" + online + "\n" + NetPlayer.MyName);

    // The night is going on already: no choosing any more, and a body waits for whoever leaves.
    public static bool IsPlaying => Crew.Now != null || NetStage.Now != null;

    // Only for the host.
    public Speaker Enter(ulong id) => (Speaker)roster.Enter(id, CardOf(id));
    string CardOf(ulong id) => id == Manager.LocalClientId ? Person() : guests[id].Person;
    // The same for a computer every time. Everybody may know it: nobody gets in with it.
    public string MarkOf(ulong id) => Hash128.Compute(CardOf(id)).ToString();
    public Speaker BodyOf(ulong id) => (Speaker)roster.BodyOf(id);
    public static string PersonOf(int body) => IsTogether ? Now.roster.PersonOf(body) : Person();
    public int WishOf(ulong id) => roster.WishOf(id);
    public void Turn(ulong id, int way) => roster.Turn(id, way);

    // A number of its own for every computer, so that the host knows who comes back.
    static string Person()
    {
        if (!PlayerPrefs.HasKey(PersonKey)) PlayerPrefs.SetString(PersonKey, Guid.NewGuid().ToString("N"));
        return PlayerPrefs.GetString(PersonKey);
    }

    // From his card: his NetPlayer does not know it yet when he comes, and is gone already when he leaves.
    static string NameOf(Knock guest, int body) => guest.Name != "" ? guest.Name : Plan.Names[body];

    void Arrived(ulong id)
    {
        if (id == Manager.LocalClientId)
        {
            IsOn = true;
            if (!Manager.IsServer) PlayerPrefs.SetString(KnockedKey, wanted);
        }
        else if (Manager.IsServer && IsPlaying) NetNotice.Show($"{NameOf(guests[id], (int)BodyOf(id))} is here.");
    }

    void Update()
    {
        // Between two scenes nobody can be told where we are.
        if (knocking.Count > 0 && !Passage.IsShut) Answer(knocking.Dequeue());
        if (!isGoingHome) return;
        isGoingHome = false;
        // Also when it was just on its way out of the menu.
        if (SceneManager.GetActiveScene().name != Menu || Passage.IsUnderWay) Passage.Go(Menu);
    }

    void Judge(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        if (request.ClientNetworkId == NetworkManager.ServerClientId)
        {
            response.Approved = response.CreatePlayerObject = true;
            return;
        }
        string[] card = Encoding.UTF8.GetString(request.Payload).Split('\n');
        if (card.Length != 4 || card[0] != Application.version) response.Reason = Different;
        else
        {
            response.Pending = true;
            knocking.Enqueue(new Knock { Id = request.ClientNetworkId, Person = card[1], Online = card[2], Name = card[3], Answer = response });
        }
    }

    void Answer(Knock knock)
    {
        knock.Answer.Pending = false;
        // Gone again while they waited.
        if (!Manager.PendingClients.ContainsKey(knock.Id)) return;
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
        knock.Answer.Approved = knock.Answer.CreatePlayerObject = true;
    }

    // Read by the player.
    public void Forget() => Problem = "";

    // On this network or this computer, or over the internet with a code.
    public void Host(bool withCode)
    {
        if (!Begin()) return;
        if (withCode && !HasCloud) Fail(NoCloud);
        else if (withCode) Online(HostOnline());
        else
        {
            (Near, Far) = (OnThisNetwork(), OnTailscale());
            Invitation = string.Join(" or ", new[] { Near, Far }.Where(a => a != ""));
            Wire.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
            IsBusy = false;
            if (!Manager.StartHost()) Problem = $"Something else on this computer uses port {Port}. Is the game open twice? Close one.";
        }
    }

    // With dots it is an address, otherwise a code.
    public void Join(string where)
    {
        if (!Begin()) return;
        wanted = where.Trim();
        if (wanted == "") Fail("Type the code or the address of your friend first.");
        else if (!wanted.Contains(".") && !HasCloud) Fail(NoCloud);
        else if (!wanted.Contains(".")) Online(JoinOnline());
        // Windows takes 192.168.1 for an address too.
        else if (wanted.Split('.').Length != 4 || !IPAddress.TryParse(wanted, out _)) Fail($"{wanted} is not an address. It looks like 192.168.0.12.");
        else
        {
            Wire.SetConnectionData(wanted, Port);
            if (!Manager.StartClient()) Fail("The network of this computer does not work.");
        }
    }

    // Also stops an attempt that is still going on.
    public void Leave()
    {
        isLeaving = true;
        stop?.Cancel();
        if (online != null) LeaveOnline();
        else Manager.Shutdown();
    }

    bool Begin()
    {
        if (IsBusy || Manager.IsListening || Manager.ShutdownInProgress) return false;
        (IsBusy, isLeaving, Problem, Invitation, Near, Far) = (true, false, "", "", "", "");
        roster = new Roster(Crew.Most);
        guests.Clear();
        ShowCard("");
        return true;
    }

    void Fail(string why) => (IsBusy, Problem) = (false, why);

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

    // The service starts and stops the NetworkManager by itself.
    async Task HostOnline()
    {
        await SignIn();
        online = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = Crew.Most, IsPrivate = true }.WithRelayNetwork(), stop.Token);
        Invitation = online.Code;
    }

    async Task JoinOnline()
    {
        await SignIn();
        // The host hears it at the gate, to make room when this computer stops.
        ShowCard(AuthenticationService.Instance.PlayerId);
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

    // Somebody whose computer stopped still counts for the service, and could not come back.
    async void MakeRoom(ulong id)
    {
        if (isLeaving || Manager.ShutdownInProgress || !Manager.IsServer || id == Manager.LocalClientId) return;
        int body = roster.BodyOf(id);
        roster.Leave(id, IsPlaying);
        if (!IsPlaying) NetPlayer.TellWho();
        // Refused, or back already on another line.
        if (!guests.Remove(id, out Knock gone)) return;
        if (IsPlaying && body >= 0) NetNotice.Show($"{NameOf(gone, body)} has left. They can join again: {Invitation}");
        if (online == null || gone.Online == "") return;
        try
        {
            await online.AsHost().RemovePlayerAsync(gone.Online);
        }
        // They left the service themselves.
        catch (SessionException) { }
    }

    // For the host as well. What the other one said is only there when it refused us.
    void Stopped(bool wasHost)
    {
        if (!wasHost && SceneManager.GetActiveScene().name != Menu) lost = SceneManager.GetActiveScene();
        string reason = Manager.DisconnectReason;
        // In the last part the host can be done first.
        bool isOver = Chapters.IndexOf(SceneManager.GetActiveScene().name) == Chapters.All.Length - 1;
        if (!isLeaving && !wasHost && !isOver) Problem = reason == Full ? reason : reason == Different ? $"{reason}\nYou have {Application.version}. Everybody needs the newest one." : IsOn ? HostGone : NotIn();
        (IsOn, IsBusy, isGoingHome) = (false, false, true);
        knocking.Clear();
        if (online != null) LeaveOnline();
    }

    // Why this computer did not get in, and what to do.
    string NotIn()
    {
        // Another build can be so different that it hangs up without a word.
        if (Manager.DisconnectEvent == NetworkTransport.DisconnectEvents.ClosedByRemote) return $"Your friend's game hung up at once. Do you both have version {Application.version}?";
        string nobody = $"Nobody opens at {wanted}. Your friend first chooses MAKE A LOBBY, and Allow when Windows asks.\n";
        if (!IsTailscale(wanted)) return nobody + "This address only works on the same Wi-Fi. From another house, use Tailscale.";
        return nobody + (OnTailscale() == "" ? "This is an address of Tailscale, and Tailscale is not on here. On the same Wi-Fi, use the other address." : "Is Tailscale on at your friend's too, and did they share their computer with you?");
    }

    // Tailscale gives everybody an address from 100.64 up to 100.127.
    static bool IsTailscale(string address)
    {
        string[] parts = address.Split('.');
        return parts[0] == "100" && int.Parse(parts[1]) is >= 64 and < 128;
    }

    static string OnTailscale()
    {
        string own = Towards("100.100.100.100");
        return IsTailscale(own) ? own : "";
    }

    // Only a real adapter with a router behind it: not one of a VPN or of a virtual computer.
    static string OnThisNetwork()
    {
        string[] own = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
            .Select(n => n.GetIPProperties()).Where(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .SelectMany(p => p.UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString()).ToArray();
        string used = Towards("8.8.8.8");
        return own.Contains(used) ? used : own.FirstOrDefault() ?? "";
    }

    // Which of our own addresses the way there starts from. Nothing is sent.
    static string Towards(string there)
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect(there, 9);
            return ((IPEndPoint)socket.LocalEndPoint).Address.ToString();
        }
        catch (SocketException)
        {
            return "127.0.0.1";
        }
    }
}
