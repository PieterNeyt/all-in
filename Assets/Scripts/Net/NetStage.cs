using System;
using UnityEngine;

// Ties the things in a scene to the other computer, and gives everybody their body. A place in a list means the same thing on
// both, so both need the same scene. Also right without a network: then it only follows who you are.
[DefaultExecutionOrder(-30)]
public class NetStage : MonoBehaviour
{
    const string ChainName = "chain", DoorName = "door ", HurtName = "hurt ", BloodName = "blood ";

    public static NetStage Now { get; private set; }

    public Player[] Bodies; // 2
    public Camera View;
    public Partner Partner;
    public Chain Chain;
    public Door[] Doors;
    public Hurt[] Hurts; // the same order as Bodies
    public Bleeding[] Blood;
    public NetFriend[] Friends;
    public NpcCast Cast;
    // Empty when the scene has none.
    public Teller Story;

    NetWorld world;
    RemoteBody far;
    int me;
    bool isGiven, isAlone, isPlaced;

    public Player Me => Bodies[me];
    public Player Other => Bodies[1 - me];
    public int Scene => gameObject.scene.buildIndex;
    // This computer knows where its body stands.
    public bool IsReady => isGiven && (isPlaced || Session.Decides);

    void Awake()
    {
        (Now, me) = (this, Partner.Me);
        if (Session.Decides) return;
        // Nothing here may think for itself, not even in the first frame.
        Partner.enabled = Cast.enabled = false;
        foreach (Door door in Doors) door.Decides = false;
        foreach (Hurt hurt in Hurts) hurt.Decides = false;
        foreach (Bleeding blood in Blood) blood.Decides = false;
        foreach (NetFriend friend in Friends) friend.Brain.enabled = false;
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
        if (world != null) world.Changed -= Take;
    }

    void Update()
    {
        // The host can still be in the scene before this one.
        if (world == null && NetWorld.Now != null && (Session.Decides || NetWorld.Now.Scene == Scene)) Begin();
        if (world != null) Share();
        else if (Partner.enabled) me = Partner.Me;
    }

    void Begin()
    {
        world = NetWorld.Now;
        Physics.IgnoreCollision(Bodies[0].GetComponent<CharacterController>(), Bodies[1].GetComponent<CharacterController>());
        Chain.Tugged += who =>
        {
            if (world == null) return;
            if (Session.Decides) world.TugRpc(who.Who);
            else if (who == Me) world.AskTugRpc();
        };
        if (Session.Decides) Publish();
        else
        {
            for (int i = 0; i < Doors.Length; i++)
            {
                int which = i;
                Doors[i].Asked += (door, player) => world.DoorRpc(which, !door.Now.IsOpen, player.transform.position);
            }
            for (int i = 0; i < Hurts.Length; i++)
            {
                int which = i;
                Hurts[i].Asked += _ => world.StrapRpc(which);
            }
            for (int i = 0; i < Blood.Length; i++)
            {
                int which = i;
                Blood[i].Asked += _ => world.TapRpc(which);
            }
            world.Changed += Take;
            world.Tell((name, value) => Take(name, value, true));
        }
    }

    void Publish()
    {
        world.Forget(Scene);
        for (int i = 0; i < Doors.Length; i++)
        {
            string name = DoorName + i;
            world.Set(name, Pack(Doors[i].Now));
            Doors[i].Changed += door => { if (world != null) world.Set(name, Pack(door.Now)); };
        }
        for (int i = 0; i < Hurts.Length; i++)
        {
            string name = HurtName + i;
            world.Set(name, Hurts[i].State.Pack());
            Hurts[i].Changed += hurt => { if (world != null) world.Set(name, hurt.State.Pack()); };
        }
        for (int i = 0; i < Blood.Length; i++)
        {
            string name = BloodName + i;
            world.Set(name, Blood[i].Now);
            Blood[i].Changed += blood => { if (world != null) world.Set(name, blood.Now); };
        }
        world.Set(ChainName, Chain.IsOn ? 1 : 0);
        Chain.Changed += isOn => { if (world != null) world.Set(ChainName, isOn ? 1 : 0); };
    }

    static int Pack(Door.State state) => (state.IsOpen ? 1 : 0) | (state.IsLocked ? 2 : 0) | (state.IsToFront ? 4 : 0);

    static Door.State Unpack(int value) => new Door.State { IsOpen = (value & 1) != 0, IsLocked = (value & 2) != 0, IsToFront = (value & 4) != 0 };

    void Take(string name, int value)
    {
        if (world.Scene == Scene) Take(name, value, false);
    }

    void Take(string name, int value, bool atOnce)
    {
        if (name.StartsWith(DoorName)) Doors[int.Parse(name.Substring(DoorName.Length))].Show(Unpack(value), atOnce);
        else if (name.StartsWith(HurtName)) Hurts[int.Parse(name.Substring(HurtName.Length))].Show(HurtState.Unpack(value), atOnce);
        else if (name.StartsWith(BloodName)) Blood[int.Parse(name.Substring(BloodName.Length))].Show(value, atOnce);
        else if (name == ChainName && value == 1) Chain.Attach();
        else if (name == ChainName) Chain.Release();
        else if (name == ScareNet.FactName && Scares.Here != null) Scares.Here.Hear(value);
    }

    void Share()
    {
        NetPlayer mine = NetPlayer.Mine;
        if (mine == null) return;
        // Tab puts the host into the other body as long as nobody else is there.
        if (isGiven && isAlone)
        {
            me = Partner.Me;
            if (mine.Who != Me.Who && NetPlayer.Everybody.Count == 1) mine.Take(Me.Who);
        }
        int wanted = Array.FindIndex(Bodies, b => b.Who == mine.Who);
        bool alone = Session.Decides && NetPlayer.Everybody.Count == 1;
        if (!isGiven || wanted != me || alone != isAlone) Give(wanted, alone);
        // The beginning of a scene gives the keyboard to the first body, whoever that is here.
        if (Other.HasControl) (Me.HasControl, Other.HasControl) = (true, false);
        if (Story == null) return;
        if (Session.Decides) world.Told = Story.State;
        else if (world.Scene == Scene) Story.State = world.Told;
    }

    // The other body goes to the friend, or to the computer when there is none.
    void Give(int mine, bool alone)
    {
        bool hasControl = Array.Exists(Bodies, b => b.HasControl);
        (me, isAlone, isGiven) = (mine, alone, true);
        Player other = Other;
        (Me.HasControl, other.HasControl) = (hasControl, false);
        View.transform.SetParent(Me.Eye, false);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        // Stands still where it was: tugs from when it was far away are not carried out now.
        other.Place(other.transform.position, other.transform.eulerAngles.y, other.State.Up);
        if (far != null) Destroy(far);
        far = alone ? null : other.gameObject.AddComponent<RemoteBody>();
        if (far != null) far.Player = other;
        (Partner.Me, Partner.enabled) = (me, alone);
    }

    // After Arrive and Stage, which put everybody at the start.
    void LateUpdate()
    {
        if (isPlaced || !isGiven || Session.Decides) return;
        isPlaced = true;
        Moved start = NetPlayer.Mine.StoodAt;
        if (start.Scene == Scene) Me.Place(start.Body.Place, start.Body.Turn, start.Body.Up);
    }

    public void Hear(Speaker who, Moved moved)
    {
        if (far != null && far.Player.Who == who && moved.Scene == Scene) far.Receive(moved.At, moved.Body, Session.Now.Travel);
    }
}
