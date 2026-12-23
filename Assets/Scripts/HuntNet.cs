using Unity.Netcode;

public struct HuntCopy : INetworkSerializeByMemcpy
{
    public HuntState Now;
}

public struct HuntAsk : INetworkSerializeByMemcpy
{
    public HuntWish Wish;
}

// The hunt over the network: the host sends how everything is, the guest only what he wants. Sits next to NetWorld.
// The bodies themselves already travel with NetPlayer.
public class HuntNet : NetworkBehaviour
{
    public static HuntNet Now { get; private set; }

    readonly NetworkVariable<HuntCopy> state = new NetworkVariable<HuntCopy>();
    HuntWish sent;

    // Only on the host: what the guest wants.
    public HuntWish Guest { get; private set; }

    public HuntState State
    {
        get => state.Value.Now;
        set => state.Value = new HuntCopy { Now = value };
    }

    public override void OnNetworkSpawn() => Now = this;

    public override void OnNetworkDespawn() => Now = null;

    // Called every frame, sent only when something changed.
    public void Ask(HuntWish wish)
    {
        if (wish.Equals(sent)) return;
        sent = wish;
        AskRpc(new HuntAsk { Wish = wish });
    }

    [Rpc(SendTo.Server)]
    void AskRpc(HuntAsk ask) => Guest = ask.Wish;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
