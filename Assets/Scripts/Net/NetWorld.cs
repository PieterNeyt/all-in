using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// One thing in the castle that is the same for everybody, such as "door 3".
public struct Fact : INetworkSerializeByMemcpy, IEquatable<Fact>
{
    public FixedString32Bytes Name;
    public int Value;

    public bool Equals(Fact other) => Name == other.Name && Value == other.Value;
}

// Names of scenes: which one everybody loads while they play, which one everybody goes to, and in which one the eyes may open. See Passage.
public struct Trip : INetworkSerializeByMemcpy
{
    public FixedString32Bytes Coming, Going, Opened;
}

public struct StoryCopy : INetworkSerializeByMemcpy
{
    public StoryState Now;
}

// A friend of the computer at one moment.
public struct FriendMoved : INetworkSerializeByMemcpy
{
    public float At;
    public int Scene;
    public Vector3 Place, LookAt;
    public float Turn, Crouch;
    public bool HasLook, InAir;
    public Gait.Posture Arms;
    public NpcAct Act;
    public float Seat;
}

// What the host knows and the guest gets, also when the guest comes in later. NetStage ties it to the things in the scene.
public class NetWorld : NetworkBehaviour
{
    public static NetWorld Now { get; private set; }

    // The scene all the rest is about. First, so that the guest reads it before the rest.
    readonly NetworkVariable<int> scene = new NetworkVariable<int>(-1);
    readonly NetworkVariable<StoryCopy> story = new NetworkVariable<StoryCopy>();
    // What the part before this one left behind.
    readonly NetworkVariable<FixedString512Bytes> carried = new NetworkVariable<FixedString512Bytes>();
    NetworkList<Fact> facts;
    readonly NetworkVariable<Trip> trip = new NetworkVariable<Trip>();

    // Only on the computer of the guest.
    public event Action<string, int> Changed;
    // The gate opens, on both computers.
    public event Action Started;

    public int Scene => scene.Value;
    // Kept as words, because Passage asks every frame.
    public string Coming { get; private set; } = "";
    public string Going { get; private set; } = "";
    public string Opened { get; private set; } = "";

    public StoryState Told
    {
        get => story.Value.Now;
        set => story.Value = new StoryCopy { Now = value };
    }

    void Awake() => facts = new NetworkList<Fact>();

    public override void OnNetworkSpawn()
    {
        Now = this;
        DontDestroyOnLoad(gameObject);
        trip.OnValueChanged += Travel;
        Travel(default, trip.Value);
        if (IsServer)
        {
            NetworkManager.NetworkTickSystem.Tick += Send;
            StoryLinks.Chatted += Chat;
        }
        else
        {
            facts.OnListChanged += Hear;
            carried.OnValueChanged += Unpack;
            Chapters.Unpack(carried.Value.ToString());
            StoryLinks.Done += ActRpc;
        }
    }

    public override void OnNetworkDespawn()
    {
        Now = null;
        trip.OnValueChanged -= Travel;
        if (IsServer)
        {
            NetworkManager.NetworkTickSystem.Tick -= Send;
            StoryLinks.Chatted -= Chat;
        }
        else
        {
            facts.OnListChanged -= Hear;
            carried.OnValueChanged -= Unpack;
            StoryLinks.Done -= ActRpc;
        }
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

    // The host says how something is, not what happened to it. All of it is forgotten when another scene starts.
    public void Set(string name, int value)
    {
        if (!IsServer) throw new InvalidOperationException($"Only the host decides about {name}.");
        var fact = new Fact { Name = name, Value = value };
        for (int i = 0; i < facts.Count; i++)
            if (facts[i].Name == fact.Name)
            {
                facts[i] = fact;
                return;
            }
        facts.Add(fact);
    }

    public void Forget(int next)
    {
        scene.Value = next;
        facts.Clear();
    }

    public void Carry(string words) => carried.Value = words;

    static void Unpack(FixedString512Bytes _, FixedString512Bytes words) => Chapters.Unpack(words.ToString());

    // Everything at once, for a scene that has just started.
    public void Tell(Action<string, int> each)
    {
        foreach (Fact fact in facts) each(fact.Name.ToString(), fact.Value);
    }

    void Hear(NetworkListEvent<Fact> change)
    {
        if (change.Type == NetworkListEvent<Fact>.EventType.Add || change.Type == NetworkListEvent<Fact>.EventType.Value) Changed?.Invoke(change.Value.Name.ToString(), change.Value.Value);
    }

    void Send()
    {
        NetStage stage = NetStage.Now;
        if (stage == null) return;
        for (int i = 0; i < stage.Friends.Length; i++)
        {
            FriendMoved moved = stage.Friends[i].State;
            (moved.At, moved.Scene) = (Time.unscaledTime, stage.Scene);
            FriendRpc(i, moved);
        }
    }

    [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
    void FriendRpc(int friend, FriendMoved moved)
    {
        if (NetStage.Now != null && NetStage.Now.Scene == moved.Scene) NetStage.Now.Friends[friend].Receive(moved);
    }

    [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
    public void StartRpc() => Started?.Invoke();

    // The guest wants a door open or shut. Not "the other way", because both can reach for it at once.
    [Rpc(SendTo.Server)]
    public void DoorRpc(int door, bool isOpen, Vector3 from)
    {
        if (NetStage.Now == null) return;
        if (isOpen) NetStage.Now.Doors[door].Open(from);
        else NetStage.Now.Doors[door].Shut();
    }

    // The guest undoes a strap of the friend.
    [Rpc(SendTo.Server)]
    public void StrapRpc(int who)
    {
        if (NetStage.Now != null) NetStage.Now.Hurts[who].Loosen();
    }

    [Rpc(SendTo.Server)]
    public void TapRpc(int which)
    {
        if (NetStage.Now != null) NetStage.Now.Blood[which].Use(NetStage.Now.Other);
    }

    // The guest pulled and saw it at once; the host decides whether it was allowed.
    [Rpc(SendTo.Server)]
    public void AskTugRpc()
    {
        if (NetStage.Now != null) NetStage.Now.Chain.Tug(NetStage.Now.Other);
    }

    // The computer that plays the body that is pulled moves it.
    [Rpc(SendTo.NotServer)]
    public void TugRpc(Speaker who)
    {
        if (NetStage.Now != null && NetStage.Now.Me.Who != who) NetStage.Now.Chain.Tug(NetStage.Now.Other);
    }

    [Rpc(SendTo.Server)]
    void ActRpc(Act act) => StoryLinks.Did(act);

    [Rpc(SendTo.NotServer)]
    public void ScareRpc(ScareCall call)
    {
        if (Scares.Here != null && NetStage.Now.Scene == call.Scene) Scares.Here.Show.Play(call);
    }

    [Rpc(SendTo.Server)]
    public void KnockRpc(int times)
    {
        if (Scares.Here != null) Scares.Here.Knocked(NetStage.Now.Other, times);
    }

    // The gentler of the two choices counts for both.
    [Rpc(SendTo.Server)]
    public void FewerScaresRpc(bool isFewer)
    {
        if (Scares.Here != null) Scares.Here.AskFewer(isFewer);
    }

    void Chat(Lines.Entry entry, int variant) => ChatRpc(Array.IndexOf(Lines.All, entry), variant);

    [Rpc(SendTo.NotServer)]
    void ChatRpc(int line, int variant)
    {
        Lines.Entry entry = Lines.All[line];
        Voice voice = Voice.Of(entry.Who);
        // Still on the way to the castle.
        if (voice == null) return;
        voice.Say(entry, variant, 1f);
        StoryLinks.Chat(entry, variant);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
