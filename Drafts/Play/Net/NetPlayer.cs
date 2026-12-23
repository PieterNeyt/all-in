using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// A body at one moment. At is the clock of the sender in seconds.
public struct Moved : INetworkSerializeByMemcpy
{
    public float At;
    public int Scene;
    public BodyState Body;
}

// A person behind a computer: who they are and whether they are ready, and in the castle where their body is.
public class NetPlayer : NetworkBehaviour
{
    public static readonly List<NetPlayer> Everybody = new List<NetPlayer>();

    readonly NetworkVariable<Speaker> who = new NetworkVariable<Speaker>(Speaker.Nerd);
    readonly NetworkVariable<bool> isReady = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<Moved> stoodAt = new NetworkVariable<Moved>(new Moved { Scene = -1 });

    public static NetPlayer Mine => Everybody.Find(p => p.IsLocalPlayer);
    public static NetPlayer Of(Speaker who) => Everybody.Find(p => p.Who == who);

    public Speaker Who => who.Value;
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
        if (IsServer)
        {
            who.Value = Everybody.Exists(p => p != this && p.Who == Speaker.Nerd) ? Speaker.Driver : Speaker.Nerd;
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

    void Send()
    {
        NetStage stage = NetStage.Now;
        if (stage == null || !stage.IsReady) return;
        MovedRpc(new Moved { At = Time.unscaledTime, Scene = stage.Scene, Body = stage.Me.State });
    }

    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    void MovedRpc(Moved moved)
    {
        if (NetStage.Now != null) NetStage.Now.Hear(Who, moved);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Everybody.Clear();
}
