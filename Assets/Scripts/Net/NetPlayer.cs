using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// A body at one moment. At is the clock of the sender in seconds. With a Crew the body stands in that Room, otherwise in the world.
public struct Moved : INetworkSerializeByMemcpy
{
    public float At;
    public int Scene, Room;
    public BodyState Body;
    // Where the hunter is, from the host; Room is -1 when he is away.
    public RoomSpot Him;
}

// A person behind a computer: their name, who they are, and in the castle where their body is.
public class NetPlayer : NetworkBehaviour
{
    public static readonly List<NetPlayer> Everybody = new List<NetPlayer>();


    readonly NetworkVariable<Speaker> who = new NetworkVariable<Speaker>(Speaker.Nerd);
    // The body he would like to have of somebody else, or -1. See Roster.
    readonly NetworkVariable<int> wish = new NetworkVariable<int>(-1);
    readonly NetworkVariable<FixedString64Bytes> called = new NetworkVariable<FixedString64Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    // Of his name.
    readonly NetworkVariable<NameLook> look = new NetworkVariable<NameLook>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    // The scene this computer has loaded and not entered, and the one it entered last. See Passage.
    readonly NetworkVariable<FixedString32Bytes> has = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<FixedString32Bytes> stands = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<bool> isIn = new NetworkVariable<bool>();
    readonly NetworkVariable<FixedString64Bytes> person = new NetworkVariable<FixedString64Bytes>();
    readonly NetworkVariable<bool> ready = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public static NetPlayer Mine => Everybody.Find(p => p.IsLocalPlayer);
    public static NetPlayer Of(Speaker who) => Everybody.Find(p => p.Who == who);

    public Speaker Who => who.Value;
    public int Wish => wish.Value;

    // At most this long, so that it fits on the line whatever is typed.
    public const int LongestName = 14;
    const string NameKey = "Name";
    // Typed at the gate, kept on this computer.
    public static string MyName
    {
        get => PlayerPrefs.GetString(NameKey, "");
        set => PlayerPrefs.SetString(NameKey, value.Trim());
    }

    // The host decides when it begins, so he always is.
    public bool IsReady => IsOwnedByServer || ready.Value;
    // Only by whoever sits behind this computer.
    public void TurnReady() => ready.Value = !ready.Value;

    public NameLook Look => look.Value;

    // Only by whoever sits behind this computer.
    public void TurnLook(NamePart part, int way) => look.Value = NameLook.Turn(part, way);

    string typed = "";
    // What the others call him: the name he typed, otherwise that of his body.
    public string Called => typed != "" ? typed : Plan.Names[(int)Who];
    // Whoever has left, or plays alone, is called after his body.
    public static string NameOf(int body) => Of((Speaker)body)?.Called ?? Plan.Names[body];
    public static NameLook LookOf(int body) => Of((Speaker)body)?.Look ?? default;
    // With his title, where there is room for it.
    public static string FullNameOf(int body) => $"{NameOf(body)} {LookOf(body).TitleWords}".TrimEnd();
    void Hear(FixedString64Bytes _, FixedString64Bytes now) => typed = now.ToString();
    // Of the computer: the same in every game, whoever they play. See FriendVolumes.
    public string Person => person.Value.ToString();
    // Plays along in the night. Whoever comes later first waits for the door to be shut.
    public bool IsIn => isIn.Value;
    // Only on the host.
    public void LetIn() => isIn.Value = true;
    public string Has => has.Value.ToString();
    public string Stands => stands.Value.ToString();
    string toldHas = "";

    // Called every frame.
    public void TellHas(string scene)
    {
        if (scene == toldHas) return;
        has.Value = toldHas = scene;
    }

    public void TellStands(string scene) => stands.Value = scene;

    public static bool IsHostIn(string scene) => Everybody.Exists(p => p.IsOwnedByServer && p.Stands == scene);



    public override void OnNetworkSpawn()
    {
        Everybody.Add(this);
        DontDestroyOnLoad(gameObject);
        if (IsServer)
        {
            who.Value = Session.Now.Enter(OwnerClientId);
            person.Value = Session.Now.MarkOf(OwnerClientId);
        }
        called.OnValueChanged += Hear;
        Hear(default, called.Value);
        if (!IsOwner) return;
        called.Value = MyName;
        look.Value = NameLook.Mine;
        NetworkManager.NetworkTickSystem.Tick += Send;
    }

    public override void OnNetworkDespawn()
    {
        Everybody.Remove(this);

        if (IsOwner) NetworkManager.NetworkTickSystem.Tick -= Send;
    }

    // Before the game: the next body to the right, 1, or to the left, -1. The host finds which one, so that two at once never get the same.
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void TurnRpc(int way)
    {
        if (Session.IsPlaying) return;
        Session.Now.Turn(OwnerClientId, way < 0 ? -1 : 1);
        TellWho();
    }

    // Only on the host, and only while nobody else is there.
    public void Take(Speaker wanted)
    {
        while (Session.Now.BodyOf(OwnerClientId) != wanted) Session.Now.Turn(OwnerClientId, 1);
        TellWho();
    }

    // Only on the host.
    public static void TellWho()
    {
        foreach (NetPlayer player in Everybody)
        {
            Speaker body = Session.Now.BodyOf(player.OwnerClientId);
            // Just gone.
            if (body < 0) continue;
            (player.who.Value, player.wish.Value) = (body, Session.Now.WishOf(player.OwnerClientId));
        }
    }

    void Send()
    {
        if (Crew.Now != null && Crew.Now.IsIn) MovedRpc(Crew.Now.Tell());
    }

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    void MovedRpc(Moved moved)
    {
        if (Crew.Now != null) Crew.Now.Hear(OwnerClientId, (int)Who, moved);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Everybody.Clear();
}
