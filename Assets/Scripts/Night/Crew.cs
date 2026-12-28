using System.Collections.Generic;
using UnityEngine;

// The one to four people who play. A body has the number of its Speaker: Driver 0, Nerd 1, Tourist 2, Bro 3.
// Every computer sends its own body as a place in a room; here it becomes a place in the world again, or nobody is shown.
// Before everybody who follows a body.
[DefaultExecutionOrder(-30)]
public class Crew : MonoBehaviour
{
    public const int Most = 4;
    public static Crew Now { get; private set; }

    // By number. The body of whoever does not play is switched off.
    public Player[] Bodies;
    public Camera View;
    // What focus lays over things, see LootGlow.
    public Shader Glow;
    // In the bedroom, one for every body: feet and the way it looks.
    public Transform[] Starts;

    readonly List<int> playing = new List<int>(), before = new List<int>();
    readonly FarBody[] far = { new FarBody(), new FarBody(), new FarBody(), new FarBody() };
    readonly LastFloor[] floors = { new LastFloor(), new LastFloor(), new LastFloor(), new LastFloor() };
    readonly CharacterController[] solids = new CharacterController[Most];
    // What others see of whoever plays here.
    GameObject figure;
    bool isAlone, isPlaced;

    public int Me { get; private set; }
    public Player Mine => Bodies[Me];
    // The numbers of those who play now. Not in it: whoever came during the night and waits in the bedroom.
    public IReadOnlyList<int> Playing => playing;
    public bool IsPlaying(int body) => playing.Contains(body);
    // Dead, and the blow is over, or swallowed in the woods: nobody sees, hears or touches him. At then says where the friend is that he watches, see Spectate.
    public bool IsGone(int body) => Night.Now.IsDead(body) && !LastBlow.Now.Has(body) || Woods.IsThrough(body);
    // This computer plays along, and does not wait any more.
    public bool IsIn { get; private set; }

    // Where a body is, also when its room does not stand on this computer. Of whoever left: where he was last.
    // Whoever crawls through a secret duct is in no room: then he is before its nearest mouth.
    // And whoever fell out of the castle is where he had a floor below him.
    public RoomSpot At(int body) => floors[body].HasFallen ? floors[body].Spot : Ducts.Now.Before(Stands(body));

    // The same, and in a duct where he really is: outside the walls of the room that he belongs to.
    public RoomSpot Stands(int body)
    {
        if (body == Me) return House.Now.SpotOf(Mine.transform.position, Mine.transform.eulerAngles.y);
        // Let in and not heard yet.
        if (!far[body].IsKnown) return House.Now.SpotOf(Starts[body].position, Starts[body].eulerAngles.y);
        Moved last = far[body].Last;
        return new RoomSpot(last.Room, last.Body.Place, last.Body.Turn);
    }

    // Place, Turn, Speed and Wish are those in the room of At, for everybody.
    public BodyState StateOf(int body) => body == Me ? RoomBody.InRoom(Mine.State, out _) : far[body].Last.Body;

    // From 0 to 1, also of whoever is far away: the voice. For the ears of the hunter and of Gerald, and they do not hear the dead.
    public float Loudness(int body) => IsGone(body) ? 0f : Talk.Loudness((Speaker)body);

    void Awake()
    {
        Now = this;
        gameObject.AddComponent<NightEyes>();
        gameObject.AddComponent<LootGlow>();
        gameObject.AddComponent<NameTags>();
        gameObject.AddComponent<QuestGlow>();
        gameObject.AddComponent<TaskList>();
        gameObject.AddComponent<Logbook>();
        gameObject.AddComponent<Emotes>();
        isAlone = !Session.IsTogether;
        Me = isAlone ? (int)Speaker.Driver : (int)NetPlayer.Mine.Who;
        if (isAlone) playing.Add(Me);
        for (int i = 0; i < Most; i++)
        {
            Bodies[i].HasControl = false;
            solids[i] = Bodies[i].GetComponent<CharacterController>();
            Bodies[i].gameObject.SetActive(i == Me);
        }
        figure = Mine.GetComponentInChildren<OwnBody>(true).gameObject;
        View.transform.SetParent(Mine.Eye, false);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    void Start()
    {
        // So that whoever knocks now knows that the night is going on.
        if (Session.IsTogether && Session.Decides) NetWorld.Now.Forget(gameObject.scene.buildIndex);
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Update()
    {
        // The rooms are placed by now.
        if (!isPlaced) GoToStart();
        // The line can be gone while the scene still stands for a moment.
        if (!isAlone && Session.IsTogether) Count();
        if (isPlaced && !Passage.IsShut) CatchWhoFell();
        if (Session.Decides && !Passage.IsShut) RaiseWhoIsStuck();
        if (!IsIn && IsPlaying(Me) && !Passage.IsShut) ComeIn();
        if (!IsIn && !Passage.IsShut) Mine.Tell("The others are out there. You join them when their night is over.");
        ShowMine();
        ShowOthers();
    }

    void GoToStart()
    {
        isPlaced = true;
        Mine.Place(Starts[Me].position, Starts[Me].eulerAngles.y, 0f);
    }

    void ComeIn()
    {
        IsIn = true;
        GoToStart();
        NightEyes.Now.WakeUp();
    }

    // In his own bed, wherever he was: nobody was left last night.
    public void WakeMe()
    {
        Transform bedroom = House.Now.Rooms[Night.Now.Bedroom].transform;
        House.Now.Bring(new RoomSpot(Night.Now.Bedroom, bedroom.InverseTransformPoint(Starts[Me].position), Starts[Me].eulerAngles.y - bedroom.eulerAngles.y));
        NightEyes.Now.WakeUp();
    }

    // Under the castle nobody can reach him and the others would wait for ever: he dies. In the bedroom he only wakes up.
    void CatchWhoFell()
    {
        NightPhase phase = Night.Now.State.Phase;
        foreach (int body in playing)
        {
            bool canFall = Night.Now.IsLoose(body) && !Night.Now.IsTurning && phase != NightPhase.Stare && House.Now.Film < 0 && !GreatDoor.IsEnd && !Woods.Holds(body) && !Trips.Now.IsTripping(body)
                && !LastBlow.Now.Has(body) && !Minions.Now.Has(body) && !Ducts.Now.Holds(body) && !Hunter.Now.IsHidden(body) && LastDay.Now.State.Stage is not (EndStage.Flight or EndStage.Turning or EndStage.Slaughter);
            RoomSpot at = Stands(body);
            bool isOnPorch = at.Room == NightRing.Hall && GreatDoor.Now.HasOnPorch(House.Now.World(at));
            if (!floors[body].Follow(at, canFall && !isOnPorch, Time.deltaTime)) continue;
            if (phase is NightPhase.Out or NightPhase.Demon)
            {
                if (Session.Decides) Night.Now.Die(body, floors[body].Spot);
            }
            else if (body == Me) WakeMe();
        }
    }

    // Whoever takes over the body of somebody who died begins alive. And with the door shut and nobody alive, no night could ever begin.
    void RaiseWhoIsStuck()
    {
        bool isNobodyUp = Night.Now.State.Phase == NightPhase.Home && !playing.Exists(body => !Night.Now.IsDead(body));
        for (int i = 0; i < Most; i++)
        {
            if (!Night.Now.IsDead(i) || IsPlaying(i) && !isNobodyUp) continue;
            BagThing dead = Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(i));
            if (dead != null) Bags.Now.Remove(dead);
            Night.Now.Revive(i);
        }
    }

    void Count()
    {
        if (Session.Decides && Night.Now.State.Phase is NightPhase.Locked or NightPhase.Home)
            foreach (NetPlayer player in NetPlayer.Everybody)
                if (!player.IsIn && player.Stands == gameObject.scene.name) player.LetIn();
        before.Clear();
        before.AddRange(playing);
        playing.Clear();
        for (int i = 0; i < Most; i++)
        {
            NetPlayer player = NetPlayer.Of((Speaker)i);
            if (player != null && player.IsIn) playing.Add(i);
        }
        foreach (int gone in before)
        {
            if (!Session.Decides || playing.Contains(gone)) continue;
            Bags.Now.DropAll(gone);
            Night.Now.Untie(gone);
        }
        // Where he was in another night says nothing now.
        foreach (int came in playing)
            if (!before.Contains(came)) far[came].Forget();
    }

    void ShowMine()
    {
        bool isHere = !IsGone(Me);
        if (figure.activeSelf == isHere) return;
        figure.SetActive(isHere);
        solids[Me].enabled = isHere;
    }

    void ShowOthers()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < Most; i++)
        {
            if (i == Me) continue;
            GameObject body = Bodies[i].gameObject;
            BodyState state = default;
            bool isSeen = IsPlaying(i) && !IsGone(i) && far[i].Look(now, out state);
            if (body.activeSelf != isSeen) body.SetActive(isSeen);
            if (!isSeen) continue;
            if (Time.deltaTime > 0f) Bodies[i].Show(state, Time.deltaTime);
            // Every time again, because Unity forgets it as soon as one of the two was off.
            if (solids[Me].enabled && solids[i].enabled) Physics.IgnoreCollision(solids[Me], solids[i]);
        }
    }

    // For the line: the body of this computer at this moment.
    public Moved Tell()
    {
        BodyState state = RoomBody.InRoom(Mine.State, out int room);
        HunterState him = Hunter.Now.State;
        return new Moved { At = Time.unscaledTime, Scene = gameObject.scene.buildIndex, Room = room, Body = state, Him = him.Mood == HunterMood.Away ? new RoomSpot(-1, Vector3.zero) : him.At };
    }

    public void Hear(ulong from, int body, Moved moved)
    {
        if (body == Me || moved.Scene != gameObject.scene.buildIndex) return;
        far[body].Hear(from, moved, Time.unscaledTime);
        if (from == Unity.Netcode.NetworkManager.ServerClientId) Hunter.Now.Hear(moved);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
