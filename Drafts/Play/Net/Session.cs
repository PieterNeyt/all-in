using System;
using System.Net;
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

// Two computers in one castle. Host and Join are all the menu needs; whoever plays alone never makes one of these.
public class Session : MonoBehaviour
{
    public const string Menu = "Menu";
    const ushort Port = 7777;
    const string Full = "There are already two of you in there.", Different = "Your friend has another version of the game.";
    const string NoCloud = "Codes do not work yet: this game is not linked to Unity Cloud. An address does.";

    public NetworkManager Manager;
    public UnityTransport Wire;
    // Made by the host, and then by itself on the other computer.
    public GameObject World;

    public static Session Now { get; private set; }
    // The host, and also somebody who plays alone.
    public static bool Decides => !IsTogether || Now.Manager.IsServer;
    public static bool IsTogether => Now != null && Now.Manager.IsListening;
    // Codes only work when the project is linked to Unity Cloud.
    public static bool HasCloud => !string.IsNullOrEmpty(Application.cloudProjectId);

    public bool IsBusy { get; private set; }
    public bool IsOn { get; private set; }
    // What went wrong last, for the player to read.
    public string Problem { get; private set; } = "";
    // What the friend has to type: a code or an address.
    public string Invitation { get; private set; } = "";

    ISession online;
    CancellationTokenSource stop;
    string wanted;
    bool isLeaving, isGoingHome;

    public static Session Open()
    {
        if (Now == null) Now = Instantiate(Resources.Load<Session>("Net"));
        return Now;
    }

    // Takes everybody along to a scene. A guest does nothing and is taken along.
    public static void Go(string scene)
    {
        if (!IsTogether) SceneManager.LoadScene(scene);
        else if (Decides)
        {
            SceneEventProgressStatus status = Now.Manager.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started) throw new InvalidOperationException($"Cannot go to {scene}: {status}");
        }
    }

    // Out of the castle, also when nobody else is there.
    public static void Home()
    {
        if (IsTogether) Now.Leave();
        else SceneManager.LoadScene(Menu);
    }

    void Awake()
    {
        if (!Manager.NetworkConfig.Prefabs.Contains(World)) Manager.AddNetworkPrefab(World);
        Manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(Application.version);
        Manager.ConnectionApprovalCallback = Judge;
        Manager.OnServerStarted += () => Instantiate(World).GetComponent<NetworkObject>().Spawn();
        Manager.OnClientConnectedCallback += id => IsOn |= id == Manager.LocalClientId;
        Manager.OnClientDisconnectCallback += MakeRoom;
        Manager.OnClientStopped += Stopped;
    }

    void Update()
    {
        if (!isGoingHome) return;
        isGoingHome = false;
        if (SceneManager.GetActiveScene().name != Menu) SceneManager.LoadScene(Menu);
    }

    void Judge(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        bool isMe = request.ClientNetworkId == NetworkManager.ServerClientId;
        if (!isMe) response.Reason = Encoding.UTF8.GetString(request.Payload) != Application.version ? Different : NetPlayer.Everybody.Count > 1 ? Full : "";
        response.Approved = response.CreatePlayerObject = string.IsNullOrEmpty(response.Reason);
    }

    // On this network or this computer, or over the internet with a code.
    public void Host(bool withCode)
    {
        if (!Begin()) return;
        if (withCode && !HasCloud) Fail(NoCloud);
        else if (withCode) Online(HostOnline());
        else
        {
            Invitation = Address();
            Wire.SetConnectionData("127.0.0.1", Port, "0.0.0.0");
            IsBusy = false;
            if (!Manager.StartHost()) Problem = $"Port {Port} is taken. Is the game already hosting on this computer?";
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
        else if (!IPAddress.TryParse(wanted, out _)) Fail($"{wanted} is not an address. It looks like 192.168.0.12.");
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
        (IsBusy, isLeaving, Problem, Invitation) = (true, false, "", "");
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
        online = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { MaxPlayers = 2, IsPrivate = true }.WithRelayNetwork(), stop.Token);
        // Voice (Vivox) joins here and in JoinOnline, with online.Id as the name of the channel.
        Invitation = online.Code;
    }

    async Task JoinOnline()
    {
        await SignIn();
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
        if (isLeaving || !Manager.IsServer || id == Manager.LocalClientId || online == null) return;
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
    }

    // For the host as well. What the other one said is only there when it refused us.
    void Stopped(bool wasHost)
    {
        string reason = Manager.DisconnectReason;
        if (!isLeaving && !wasHost) Problem = reason == Full || reason == Different ? reason : IsOn ? "The other computer is gone." : $"Nobody opens at {wanted}.";
        (IsOn, IsBusy, isGoingHome) = (false, false, true);
        if (online != null) LeaveOnline();
    }

    // Of the connection that goes outside, not of a virtual one. Nothing is sent.
    static string Address()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("8.8.8.8", 9);
            return ((IPEndPoint)socket.LocalEndPoint).Address.ToString();
        }
        catch (SocketException)
        {
            return "127.0.0.1";
        }
    }
}
