using UnityEngine;

// Whoever plays here is dead, or safe in the mouth in the woods: no body, no hands, a voice that only the dead and the friend he watches hear (on the last day everybody), and he looks around a friend until the others bring him back.
// His Player stands where that friend stands, so the castle, the sounds and the fear of the friend are his too. The rest of being dead is in Crew.
// After House, that puts the rooms in place, and before the Mixer and whoever looks at the view.
[DefaultExecutionOrder(22)]
public class Spectate : MonoBehaviour
{
    // From the eyes of the friend, in metres; and how fast the view goes back there after a wall.
    static readonly Vector3 Shoulder = new Vector3(0.45f, 0.15f, -1.6f);
    const float Round = 0.16f, Backs = 1.5f, Step = 0.1f, Steepest = 75f;
    const float NameAt = -196f, FirstAt = -234f, SecondAt = -264f, KeysAt = -294f, OverSpeech = 110f;

    static readonly RaycastHit[] hits = new RaycastHit[32];

    public static Spectate Now { get; private set; }

    public bool IsOn { get; private set; }
    public int Body { get; private set; } = -1;

    readonly bool[] isTold = new bool[Crew.Most], isMet = new bool[Crew.Most];
    GameObject page;
    KeyLine who, first, second, keys;
    // The view, in degrees: his own, whatever the friend looks at.
    float far, turn, up;
    bool isNew;
    // From the blow until he lives again.
    bool wasKilled;

    static Player Mine => Crew.Now.Mine;
    static int Me => Crew.Now.Me;

    void Awake()
    {
        Now = this;
        page = Paper.Screen("Dead", Hud.Order).gameObject;
        page.transform.SetParent(transform, false);
        who = new KeyLine("Who", page.transform, Vector2.zero, 24);
        first = new KeyLine("Where", page.transform, Vector2.zero, 17);
        second = new KeyLine("How", page.transform, Vector2.zero, 17);
        keys = new KeyLine("Keys", page.transform, Vector2.zero, 15);
        page.SetActive(false);
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    // On the computer of somebody who lives: this dead friend watches him, and is heard by him.
    public static bool IsWithMe(int body) => Crew.Now.IsGone(body) && !Woods.IsSafe(body) && !Now.IsOn && NetPlayer.Of((Speaker)body) is NetPlayer dead && (LastDay.Now.IsOn || dead.GetComponent<TalkNet>().Watches == Me);

    // Null while nobody knows yet where it fell.
    static BagThing BodyOf(int body) => Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(body));

    static string RoomOf(int room) => House.Now.Rooms[room].Name.ToLowerInvariant();

    // Where his body is, for the screen.
    public static string Where(int body)
    {
        BagThing thing = BodyOf(body);
        if (LordHunt.IsOn) return "That was once too often. Gerald killed you.";
        if (thing == null) return "";
        string name = NetPlayer.NameOf(body);
        if (thing.IsCarried) return $"{(thing.Body == Me ? "You carry" : NetPlayer.NameOf(thing.Body) + " carries")} {(body == Me ? "your body" : "the body of " + name)}.";
        string whose = body == Me ? "Your body" : "The body of " + name;
        if (Ritual.Now.Has(thing)) return $"{whose} lies on the circle.";
        return $"{whose} lies in the {RoomOf(thing.At.Room)}.{(body == Me ? " Nobody has it yet." : "")}";
    }

    // What has to happen to it now.
    public static string How(int body)
    {
        BagThing thing = BodyOf(body);
        if (LordHunt.IsOn) return "Your friends can still blow up the door. If nobody is left, the chase begins again.";
        if (thing == null) return "";
        if (LastDay.Now.IsUnderway) return "Nobody wakes the dead today. When all of you are dead, it begins again.";
        return !thing.IsCarried && Ritual.Now.Has(thing) ? "Now a Soul wick below the kettle, what the witch book says in it, and the brew over the body." : "It has to go to the witch room below the stairs of the hall. Gerald sells a Soul wick.";
    }

    void Update()
    {
        bool isGone = Crew.Now.IsGone(Me);
        wasKilled |= isGone && !Woods.IsThrough(Me) || LastBlow.Now.Has(Me);
        if (isGone) Watch();
        else if (IsOn && !wasKilled) ComeOut();
        else if (IsOn && Night.Now.State.Phase != NightPhase.Home) StandUp();
        // Alone he can be awake again before he has watched anybody.
        else if (wasKilled && Night.Now.State.Phase == NightPhase.Home && !LastBlow.Now.Has(Me)) WakeUp();
        TellOfOthers();
    }

    void Watch()
    {
        if (!IsOn)
        {
            (IsOn, Body) = (true, -1);
            Trips.Now.Wake();
            page.SetActive(true);
        }
        (Mine.HasControl, Mine.Seated, Mine.IsTied, Mine.EyeAt) = (false, 0f, false, null);
        int next = Choose();
        if (next != Body)
        {
            (Body, far, isNew) = (next, Shoulder.magnitude, true);
            NightEyes.Now.Blink();
        }
        if (Body >= 0) Follow(Crew.Now.Bodies[Body]);
    }

    // He keeps whom he watches until that one is gone as well, so that he sees how.
    int Choose()
    {
        if (RitualScene.Now.Body == Me && RitualScene.Now.By >= 0 && MayWatch(RitualScene.Now.By)) return RitualScene.Now.By;
        if (Body < 0 || !MayWatch(Body))
        {
            int loose = Next(1, true);
            return loose >= 0 ? loose : Next(1, false);
        }
        // The left shoulder button is often the one to talk with.
        if (Cursor.lockState != CursorLockMode.Locked || IsPushed && Keys.Down(Do.Talk)) return Body;
        int way = Press.Side != 0 ? Press.Side : Keys.Down(Do.Use) ? 1 : Keys.Down(Do.Focus) ? -1 : 0;
        return way == 0 ? Body : Next(way, false);
    }

    static bool IsPushed => Talk.Chosen == Talk.How.Push;

    // Out of the mouth in the woods he sees who is still in there, and not the castle.
    static bool MayWatch(int body) => body != Me && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body) && (!Woods.IsThrough(Me) || Woods.Holds(body));

    // The next one from here, and in the end himself again; -1 when there is nobody.
    int Next(int way, bool isLoose)
    {
        int from = Body < 0 ? Me : Body;
        for (int i = 1; i <= Crew.Most; i++)
        {
            int body = (from + way * i + Crew.Most * 2) % Crew.Most;
            if (MayWatch(body) && (!isLoose || Night.Now.IsLoose(body))) return body;
        }
        return -1;
    }

    // Only the place: House finds out by itself in which room that is.
    void Follow(Player friend)
    {
        if (friend.gameObject.activeSelf) Mine.Place(friend.transform.position, friend.transform.eulerAngles.y, 0f);
        else House.Now.Bring(Crew.Now.At(Body));
    }

    void LateUpdate()
    {
        if (!IsOn) return;
        page.SetActive(!RitualScene.Now.HasView);
        // The pause, the scare and the film each give it back when they are done.
        Mine.HasControl = false;
        Write();
        if (Body >= 0 && !Hunter.Now.IsFilmed) Look(Crew.Now.Bodies[Body]);
    }

    void Look(Player friend)
    {
        // From behind him, and from there the mouse turns it.
        if (isNew) (turn, up, isNew) = (friend.transform.eulerAngles.y, 0f, false);
        Vector2 moved = Cursor.lockState == CursorLockMode.Locked ? Player.Turning : Vector2.zero;
        (turn, up) = (turn + moved.x, Mathf.Clamp(up + moved.y, -Steepest, Steepest));
        Vector3 eye = friend.Eye.position;
        Quaternion looks = Quaternion.Euler(-up, turn, 0f);
        Vector3 way = looks * Shoulder.normalized;
        far = Mathf.Min(Free(friend.transform, eye, way), far + Backs * Time.deltaTime);
        Crew.Now.View.transform.SetPositionAndRotation(eye + way * far, looks);
    }

    // Before the first wall, and never back through a doorway: only from inside a room are the doorways cut right.
    static float Free(Transform friend, Vector3 eye, Vector3 way)
    {
        float free = Shoulder.magnitude;
        int count = Physics.SphereCastNonAlloc(eye, Round, way, hits, free, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (hits[i].collider is not CharacterController && !hits[i].transform.IsChildOf(friend)) free = Mathf.Min(free, hits[i].distance);
        while (free > 0f && (House.Now.RoomAt(eye + way * free) != House.Now.Here || Ducts.Now.IsInWall(eye, eye + way * free))) free -= Step;
        return Mathf.Max(0f, free);
    }

    void Write()
    {
        float over = Reading.IsSpeech ? OverSpeech : 0f;
        (who.Place, first.Place, second.Place, keys.Place) = (new Vector2(0f, NameAt + over), new Vector2(0f, FirstAt + over), new Vector2(0f, SecondAt + over), new Vector2(0f, KeysAt + over));
        who.Show(Body < 0 ? "" : "You watch " + NetPlayer.FullNameOf(Body) + (Night.Now.IsTied(Body) ? ", tied up" : ""));
        first.Show(Woods.IsSafe(Me) ? Woods.Now.TellSafe() : Woods.IsCaught(Me) ? "He has you." : Where(Me));
        second.Show(How(Me));
        bool hasOther = Body >= 0 && Next(1, false) != Body;
        keys.Show((hasOther ? HowToChange() : "") + WhoHears());
    }

    static string HowToChange()
    {
        bool isLeftToTalk = Keys.IsPad && IsPushed && Keys.Cap(Do.Talk) == Press.SideCap(-1);
        return $"{(isLeftToTalk ? "" : Prompts.Last)}{Prompts.Next} {(Keys.IsPad ? "" : "or click: ")}another friend   ";
    }

    string WhoHears()
    {
        if (Talk.Chosen == Talk.How.Off) return "";
        string talk = IsPushed ? Prompts.Key(Do.Talk) + " talk: " : "";
        if (Woods.IsSafe(Me)) return talk + "they hear you out of his mouth.";
        return talk + (LastDay.Now.IsOn ? "everybody hears you as a ghost, Gerald does not." : Body < 0 ? "only the dead hear you." : $"{NetPlayer.NameOf(Body)} hears you as a ghost, the demon does not.");
    }

    void TurnOff()
    {
        (IsOn, Body, wasKilled) = (false, -1, false);
        page.SetActive(false);
        Crew.Now.View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    // On the platform, wherever that is by now.
    void StandUp()
    {
        TurnOff();
        Transform circle = Ritual.Now.Circle, room = House.Now.Rooms[NightRing.Ritual].transform;
        House.Now.Bring(new RoomSpot(NightRing.Ritual, room.InverseTransformPoint(circle.position), circle.eulerAngles.y - room.eulerAngles.y));
        Mine.HasControl = true;
        // The film of the circle ends in his own eyes already.
        if (!RitualScene.Now.HasView) NightEyes.Now.Blink();
    }

    // All of the others are in the mouth or too late: Woods has put the body where it goes on.
    void ComeOut()
    {
        TurnOff();
        Mine.HasControl = true;
        NightEyes.Now.Blink();
    }

    // Nobody was left: in his own bed.
    void WakeUp()
    {
        TurnOff();
        Crew.Now.WakeMe();
    }

    void TellOfOthers()
    {
        Meet();
        for (int body = 0; body < Crew.Most; body++)
        {
            bool isDead = Crew.Now.IsPlaying(body) && Crew.Now.IsGone(body);
            // The word of where it lies can come later.
            if (isDead == isTold[body] || isDead && BodyOf(body) == null) continue;
            isTold[body] = isDead;
            if (body == Me || !Crew.Now.IsPlaying(body)) continue;
            if (isDead && LordHunt.IsOn) NetNotice.Show($"Gerald killed {NetPlayer.NameOf(body)}. Bring the bomb to the front door.");
            else if (isDead) NetNotice.Show($"{NetPlayer.NameOf(body)} is dead. {Where(body)} It has to go to the witch room below the stairs.");
            else if (Night.Now.State.Phase != NightPhase.Home && !LastDay.Now.IsWayBack) NetNotice.Show($"{NetPlayer.NameOf(body)} is alive again, in the witch room.");
        }
    }

    // Once for everybody who died, and never over the word of where he lies.
    void Meet()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            isMet[body] &= Crew.Now.IsGone(body);
            if (isMet[body] || !isTold[body] || NetNotice.IsShown || Talk.Chosen == Talk.How.Off || !IsWithMe(body)) continue;
            isMet[body] = true;
            NetNotice.Show($"{NetPlayer.NameOf(body)} is with you as a ghost. {(LastDay.Now.IsOn ? "Everybody" : "Only you")} can hear it.");
        }
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
