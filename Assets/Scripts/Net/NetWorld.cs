using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// Names of scenes: which one everybody loads while they play, which one everybody goes to, and in which one the eyes may open. See Passage.
public struct Trip : INetworkSerializeByMemcpy
{
    public FixedString32Bytes Coming, Going, Opened;
}

// What the host knows and the guest gets, also when the guest comes in later.
public class NetWorld : NetworkBehaviour
{
    public static NetWorld Now { get; private set; }

    readonly NetworkVariable<int> scene = new NetworkVariable<int>(-1);
    readonly NetworkVariable<Trip> trip = new NetworkVariable<Trip>();

    // The gate opens, on both computers.
    public event Action Started;

    public int Scene => scene.Value;
    // Kept as words, because Passage asks every frame.
    public string Coming { get; private set; } = "";
    public string Going { get; private set; } = "";
    public string Opened { get; private set; } = "";

    public override void OnNetworkSpawn()
    {
        Now = this;
        DontDestroyOnLoad(gameObject);
        trip.OnValueChanged += Travel;
        Travel(default, trip.Value);
    }

    public override void OnNetworkDespawn()
    {
        Now = null;
        trip.OnValueChanged -= Travel;
    }

    void Travel(Trip _, Trip now) => (Coming, Going, Opened) = (now.Coming.ToString(), now.Going.ToString(), now.Opened.ToString());

    public void Prepare(string next)
    {
        Trip now = trip.Value;
        now.Coming = next;
        trip.Value = now;
    }

    public void GoTo(string next)
    {
        Trip now = trip.Value;
        now.Coming = now.Going = next;
        trip.Value = now;
    }

    public void Open(string next)
    {
        Trip now = trip.Value;
        now.Opened = next;
        trip.Value = now;
    }

    // Another scene starts, or none.
    public void Forget(int next) => scene.Value = next;

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    public void StartRpc() => Started?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
