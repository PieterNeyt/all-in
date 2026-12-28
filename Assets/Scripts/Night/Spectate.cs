using UnityEngine;

// Whoever plays here is dead: no body, no hands, no voice for the living, and he looks around a friend until the others bring him back.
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

    readonly bool[] isTold = new bool[Crew.Most];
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

    // Null while nobody knows yet where it fell.
    static BagThing BodyOf(int body) => Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(body));

    static string RoomOf(int room) => House.Now.Rooms[room].Name.ToLowerInvariant();

    // Where his body is, for the screen.
    public static string Where(int body)
    {
        BagThing thing = BodyOf(body);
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
        if (thing == null) return "";
        return !thing.IsCarried && Ritual.Now.Has(thing) ? "Now a Soul wick in the kettle, and the brew over the body." : "It has to go to the witch room below the stairs of the hall. Gerald sells a Soul wick.";
    }

    void Update()
    {
        bool isDead = Crew.Now.IsGone(Me);
        wasKilled |= isDead || LastBlow.Now.Has(Me);
        if (isDead) Watch();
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
        if (Cursor.lockState != CursorLockMode.Locked) return Body;
        int way = Keys.Down(Do.Use) ? 1 : Keys.Down(Do.Focus) ? -1 : 0;
        return way == 0 ? Body : Next(way, false);
    }

    static bool MayWatch(int body) => body != Me && Crew.Now.IsPlaying(body) && !Crew.Now.IsGone(body);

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
        while (free > 0f && House.Now.RoomAt(eye + way * free) != House.Now.Here) free -= Step;
        return Mathf.Max(0f, free);
    }

    void Write()
    {
        float over = Reading.IsSpeech ? OverSpeech : 0f;
        (who.Place, first.Place, second.Place, keys.Place) = (new Vector2(0f, NameAt + over), new Vector2(0f, FirstAt + over), new Vector2(0f, SecondAt + over), new Vector2(0f, KeysAt + over));
        who.Show(Body < 0 ? "" : "You watch " + NetPlayer.NameOf(Body) + (Night.Now.IsTied(Body) ? ", tied up" : ""));
        first.Show(Where(Me));
        second.Show(How(Me));
        bool hasOther = Body >= 0 && Next(1, false) != Body;
        string other = !hasOther ? "" : Keys.IsPad ? $"{Prompts.Key(Do.Use)} {Prompts.Key(Do.Focus)} Another friend. " : "Left or right click: another friend. ";
        keys.Show(other + "Only the dead hear you.");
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
        for (int body = 0; body < Crew.Most; body++)
        {
            bool isDead = Crew.Now.IsPlaying(body) && Crew.Now.IsGone(body);
            // The word of where it lies can come later.
            if (isDead == isTold[body] || isDead && BodyOf(body) == null) continue;
            isTold[body] = isDead;
            if (body == Me || !Crew.Now.IsPlaying(body)) continue;
            if (isDead) NetNotice.Show($"{NetPlayer.NameOf(body)} is dead. {Where(body)} It has to go to the witch room below the stairs.");
            else if (Night.Now.State.Phase != NightPhase.Home) NetNotice.Show($"{NetPlayer.NameOf(body)} is alive again, in the witch room.");
        }
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
