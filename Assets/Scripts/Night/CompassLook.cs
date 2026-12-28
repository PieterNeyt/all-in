using UnityEngine;

// The compass of Gerald: where its needle points and how it moves. In a hand, on the floor and on his plank.
// After Bags, which puts it in the hand.
[DefaultExecutionOrder(28)]
public class CompassLook : MonoBehaviour
{
    enum Way { Lost, Door, Locked, Above, Below, Here, Home, Done }

    // Of the needle: how hard it pulls, how soon it comes to rest, and how much of a turn of the case it takes along.
    const float Pulls = 26f, Rests = 3.2f, Drags = 0.35f, Turns = 38f;
    // Metres: past the door, so that it does not turn around before one is through; and so near that there is nothing left to point at.
    const float Past = 0.9f, OnIt = 0.7f, Nearly = 4f, Higher = 1.5f;
    const float Reads = 6f;

    public Transform Needle;

    LootThing thing;
    // Of the needle and of the case in the world, in degrees.
    float needle, speed, heading, told;
    Way way = Way.Lost;
    Good part;

    void Start() => thing = GetComponent<LootThing>();

    // Whoever takes it out sees it find its way.
    void OnEnable()
    {
        heading = Heading();
        (needle, speed, told) = (heading + 150f, 0f, 0f);
    }

    float Heading()
    {
        // Upright its front points up, and then its back says where it looks.
        Vector3 ahead = Vector3.ProjectOnPlane(transform.forward - transform.up, Vector3.up);
        return Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        float delta = Mathf.Min(Time.deltaTime, 0.05f), now = Time.time, before = heading;
        if (delta <= 0f) return;
        heading = Heading();
        needle += Mathf.DeltaAngle(before, heading) * Drags;
        BagThing own = thing == null ? null : Find(thing.Id);
        float shakes = 1.5f, wanted = heading + 25f * Mathf.Sin(now * 0.4f);
        Way next = Way.Lost;
        if (own != null) next = Look(own, out wanted, out shakes);
        if (next == Way.Done || next == Way.Here && shakes < 0f)
        {
            // Around and around, and now and then it thinks it over.
            float idle = next == Way.Done ? Turns * (0.4f + Mathf.PerlinNoise(now * 0.3f, 5f)) : Turns * 9f;
            speed = Mathf.MoveTowards(speed, idle, 240f * delta);
        }
        else speed += (Mathf.DeltaAngle(needle, wanted) * Pulls - speed * Rests) * delta;
        needle = Mathf.Repeat(needle + speed * delta, 360f);
        float trembles = (Mathf.PerlinNoise(now * 9f, 3f) - 0.5f) * 2f * Mathf.Abs(shakes);
        Needle.localRotation = Quaternion.Euler(0f, needle - heading + trembles, 0f);
        if (own != null) Say(own, next, delta);
    }

    static BagThing Find(int id)
    {
        foreach (BagThing one in Bags.Now.State.Things) if (one.Id == id) return one;
        return null;
    }

    // Where the part is now, also in the arms of a friend. False as long as it lies nowhere.
    static bool PlaceOf(Good part, int holder, out RoomSpot at, out bool isOnHim)
    {
        (at, isOnHim) = (default, false);
        foreach (BagThing one in Bags.Now.State.Things)
        {
            if (one.What != part) continue;
            (at, isOnHim) = (one.IsCarried ? Crew.Now.At(one.Body) : one.At, one.IsCarried && one.Body == holder);
            if (BehindRun.Now.IsWild(one)) at = BehindRun.Now.State.At;
            return true;
        }
        return false;
    }

    // Those in a room that is not in the castle tonight, a bit for each.
    static int Away()
    {
        int away = 0;
        foreach (BagThing one in Bags.Now.State.Things) if (Goods.IsPart(one.What) && !one.IsCarried && !NightRing.IsThere(Night.Now.State.Order, one.At.Room)) away |= 1 << one.What - Good.Brain;
        return away;
    }

    Way Look(BagThing own, out float wanted, out float shakes)
    {
        (wanted, shakes) = (needle, 2f);
        if (LastDay.Now.IsUnderway) return Leads(Along(), own, false, out wanted, out shakes);
        if (Shop.Now.State.Parts == (1 << GeraldGrowth.All) - 1) return Way.Done;
        part = CompassRules.Target(Night.Now.State.Seed, Shop.Now.State.Parts | Away());
        if (part == Good.None) return Way.Lost;
        if (!PlaceOf(part, own.Body, out RoomSpot goal, out bool isOnHim)) return Way.Lost;
        // The bro can have it in his bag: then the way is to Gerald.
        if (isOnHim) goal = new RoomSpot(Night.Now.Bedroom, Shop.Now.Room.transform.InverseTransformPoint(Shop.Now.Tin.position));
        return Leads(goal, own, isOnHim, out wanted, out shakes);
    }

    // The last day: to the mirrored bedroom, and with the bomb back to the front door.
    static RoomSpot Along() => LastDay.Now.IsWayBack ? House.Now.SpotOf(GreatDoor.Now.transform.position) : MirrorRoom.Now.CageAt;

    Way Leads(RoomSpot goal, BagThing own, bool isOnHim, out float wanted, out float shakes)
    {
        (wanted, shakes) = (needle, 2f);
        RoomSpot at = own.IsCarried ? Crew.Now.At(own.Body) : own.At;
        NightState night = Night.Now.State;
        int port = CompassRules.Door(night.Order, night.Opened, at.Room, goal.Room);
        if (port < 0)
        {
            if (at.Room != goal.Room) return Way.Lost;
            float far = Point(House.Now.World(goal), out wanted);
            shakes = Mathf.Lerp(9f, 2.5f, far / Nearly);
            if (isOnHim || goal.Room == Night.Now.Bedroom) return Way.Home;
            if (far < OnIt) shakes = -shakes;
            return Way.Here;
        }
        RoomSpot door = House.Now.PortOf(at.Room, port);
        Point(House.Now.World(new RoomSpot(at.Room, door.At + Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * Past)), out wanted);
        if (NightRing.IsLocked(night.Order, night.Opened, at.Room, port)) return Way.Locked;
        float higher = door.At.y - at.At.y;
        return higher > Higher ? Way.Above : higher < -Higher ? Way.Below : Way.Door;
    }

    float Point(Vector3 to, out float turn)
    {
        Vector3 way = Vector3.ProjectOnPlane(to - transform.position, Vector3.up);
        turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        return way.magnitude;
    }

    string Aim => LastDay.Now.IsWayBack ? "The front door" : LastDay.Now.IsUnderway ? "The soul" : part == Good.Brain ? "His brain" : part == Good.Leg ? "His leg" : part == Good.GeraldHeart ? "His heart" : "His behind";

    // For a moment, whenever it says something else than before.
    void Say(BagThing own, Way next, float delta)
    {
        if (next != way) (way, told) = (next, 0f);
        Player me = Crew.Now.Mine;
        if (own.Body != Crew.Now.Me || !me.HasControl || me.About != "" || way == Way.Lost || (told += delta) > Reads) return;
        me.Tell(way == Way.Done ? "He has all of himself. It has nothing left to find" : Aim + (
            way == Way.Door ? ". Take the door it points at" :
            way == Way.Locked ? ". Through the door it points at, but that is locked" :
            way == Way.Above ? ". Take the door it points at, one floor up" :
            way == Way.Below ? ". Take the door it points at, one floor down" :
            way == Way.Home ? ". Bring it to Gerald" : ". It is in this room"));
    }
}
