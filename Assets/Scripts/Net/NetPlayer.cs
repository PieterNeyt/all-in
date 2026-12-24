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

// A person behind a computer: who they are and whether they are ready, and in the castle where their body is.
public class NetPlayer : NetworkBehaviour
{
    public static readonly List<NetPlayer> Everybody = new List<NetPlayer>();


    readonly NetworkVariable<Speaker> who = new NetworkVariable<Speaker>(Speaker.Nerd);
    readonly NetworkVariable<bool> isReady = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    // The scene this computer has loaded and not entered, and the one it entered last. See Passage.
    readonly NetworkVariable<FixedString32Bytes> has = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<FixedString32Bytes> stands = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<Moved> stoodAt = new NetworkVariable<Moved>(new Moved { Scene = -1 });
    readonly NetworkVariable<bool> isIn = new NetworkVariable<bool>();

    public static NetPlayer Mine => Everybody.Find(p => p.IsLocalPlayer);
    public static NetPlayer Of(Speaker who) => Everybody.Find(p => p.Who == who);

    public Speaker Who => who.Value;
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

    // Where the computer left this body, for somebody who comes in later.
    public Moved StoodAt => stoodAt.Value;

    public bool IsReady
    {
        get => isReady.Value;
        set => isReady.Value = value;
    }

    public override void OnNetworkSpawn()
    {
        Everybody.Add(this);
        DontDestroyOnLoad(gameObject);
        if (IsServer)
        {
            who.Value = Session.Now.Enter(OwnerClientId);
            if (NetStage.Now != null) stoodAt.Value = new Moved { Scene = NetStage.Now.Scene, Body = Array.Find(NetStage.Now.Bodies, b => b.Who == Who).State };
        }
        if (IsOwner) NetworkManager.NetworkTickSystem.Tick += Send;
    }

    public override void OnNetworkDespawn()
    {
        Everybody.Remove(this);

        if (IsOwner) NetworkManager.NetworkTickSystem.Tick -= Send;
    }

    // Before the game. Taking the other one swaps you, as long as they are not ready.
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void ChooseRpc(Speaker wanted)
    {
        if (!Session.IsPlaying) Take(wanted);
    }

    // Only on the host.
    public void Take(Speaker wanted)
    {
        if (!Session.Now.Choose(OwnerClientId, wanted, id => Everybody.Exists(p => p.OwnerClientId == id && p.IsReady))) return;
        foreach (NetPlayer player in Everybody) player.who.Value = Session.Now.BodyOf(player.OwnerClientId);
    }

    void Send()
    {
        if (Crew.Now != null)
        {
            if (Crew.Now.IsIn) MovedRpc(Crew.Now.Tell());
            return;
        }
        NetStage stage = NetStage.Now;
        if (stage == null || !stage.IsReady) return;
        MovedRpc(new Moved { At = Time.unscaledTime, Scene = stage.Scene, Body = stage.Me.State });
    }

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    void MovedRpc(Moved moved)
    {
        if (Crew.Now != null) Crew.Now.Hear(OwnerClientId, (int)Who, moved);
        else if (NetStage.Now != null) NetStage.Now.Hear(Who, moved);
    }

    [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Owner)]
    public void PointRpc(Vector3 place, int scene)
    {
        if (NetStage.Now != null && NetStage.Now.Scene == scene) Pointing.Hear(place);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Everybody.Clear();
}
