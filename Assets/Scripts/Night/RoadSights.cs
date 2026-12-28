using System;
using UnityEngine;

public enum SightOf : byte { Nobody, Demon, Maid }

[Serializable]
public class RoadSight
{
    public SightOf Who;
    public RoomSpot At;
    // By place on the road, one more than the last room that had one.
    public int Tried;
}

// On the road they do not hunt yet. In every other room somebody stands at the way out, still, and looks at the door you come in by; when you come nearer a lamp fails for a moment and nobody is there.
// The deciding computer says who stands where; every computer draws it. After the hunter, who leaves his body alone on this day.
[DefaultExecutionOrder(44)]
public class RoadSights : MonoBehaviour
{
    // In metres: how far before the way out, how near somebody may come, and how far he has to be when it comes there. In seconds: how long it stays at most.
    const float BeforeDoor = 1.1f, Nearest = 5.5f, Furthest = 7f, Longest = 40f;
    const float Dips = 0.5f;

    public static RoadSights Now { get; private set; }

    public MaidLook Maid;

    SightOf shown;
    float stood;
    // Seconds that the lamps still have to come back after somebody went.
    public float Dip { get; private set; }

    void Awake() => Now = this;

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Update()
    {
        if (Session.Decides && LastDay.Now.Is(EndStage.Road)) Decide();
        Dip = Mathf.MoveTowards(Dip, 0f, Time.deltaTime / Dips);
    }

    void Decide()
    {
        LastDayState state = LastDay.Now.State;
        RoadSight sight = state.Sight;
        if (sight.Who != SightOf.Nobody)
        {
            stood += Time.deltaTime;
            if (stood > Longest || Nears(sight.At) < Nearest) LastDay.Now.See(new RoadSight { Tried = sight.Tried });
            return;
        }
        for (int place = Mathf.Max(3, sight.Tried); place < LastDay.Now.Road.Count - 1; place++)
        {
            if (!IsSomebodyIn(LastDay.Now.Road[place - 1])) continue;
            // Every other room, before anybody opens its door.
            bool isTurn = place % 2 == 1;
            int port = LastDay.Now.PortTo(place);
            RoomSpot door = House.Now.PortOf(LastDay.Now.Road[place], port);
            var at = new RoomSpot(door.Room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * BeforeDoor, door.Turn + 180f);
            stood = 0f;
            LastDay.Now.See(isTurn && Nears(at) > Furthest ? new RoadSight { Who = place % 4 == 3 ? SightOf.Demon : SightOf.Maid, At = at, Tried = place + 1 } : new RoadSight { Tried = place + 1 });
            return;
        }
    }

    static bool IsSomebodyIn(int room)
    {
        foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body) && Crew.Now.At(body).Room == room) return true;
        return false;
    }

    // How far the nearest one in that room is.
    static float Nears(RoomSpot spot)
    {
        float least = float.PositiveInfinity;
        foreach (int body in Crew.Now.Playing)
        {
            RoomSpot at = Crew.Now.At(body);
            if (!Night.Now.IsDead(body) && at.Room == spot.Room) least = Mathf.Min(least, Vector3.Distance(at.At, spot.At));
        }
        return least;
    }

    void LateUpdate()
    {
        if (!LastDay.Now.IsUnderway || LastDay.Now.State.Stage >= EndStage.Flight)
        {
            if (shown != SightOf.Nobody) Hide();
            return;
        }
        RoadSight sight = LastDay.Now.State.Sight;
        bool isPlaced = sight.Who != SightOf.Nobody && House.Now.IsPlaced(sight.At.Room);
        SightOf now = isPlaced ? sight.Who : SightOf.Nobody;
        if (now != shown)
        {
            if (sight.Who == SightOf.Nobody) Dip = 1f;
            Hide();
            shown = now;
            Demon.gameObject.SetActive(now == SightOf.Demon);
            Maid.gameObject.SetActive(now == SightOf.Maid);
            if (now == SightOf.Maid)
            {
                House.Mark(Maid, sight.At.Room);
                House.MarkLamp(Maid.Lamp, sight.At.Room);
            }
        }
        if (now == SightOf.Nobody) return;
        Vector3 at = House.Now.World(sight.At), eyes = Crew.Now.View.transform.position;
        Transform room = House.Now.Rooms[sight.At.Room].transform;
        float turn = room.eulerAngles.y + sight.At.Turn;
        if (now == SightOf.Demon)
        {
            LastDay.Now.Him = sight.At;
            Demon.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
            Demon.Become(1f);
            Demon.Room = room;
            Demon.Move(Vector3.zero, eyes, HunterMood.Waits);
        }
        else
        {
            Maid.Sees = eyes;
            Maid.Show(MaidPose.Stare, at, turn, 0f);
        }
    }

    static DemonLook Demon => Hunter.Now.Look;

    void Hide()
    {
        shown = SightOf.Nobody;
        LastDay.Now.Him = null;
        Demon.gameObject.SetActive(false);
        Maid.gameObject.SetActive(false);
    }
}
