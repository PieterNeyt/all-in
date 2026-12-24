using System;
using UnityEngine;

// What the host can see of the two in this scene. Only on the computer that decides.
public class NoteWatch
{
    const float AtFriend = 16f, AtHost = 14f, Face = 1.6f, SeatedFace = 1.4f, TooClose = 0.4f, NearSmall = 5f, Glimpse = 0.2f, Polite = 1.5f;

    readonly NetStage stage;
    readonly Moving castle;
    readonly DinnerTable table;
    readonly SmallRooms small;
    readonly NoteCounter[] counters = { new NoteCounter(), new NoteCounter() };
    readonly NoteBody[] now = new NoteBody[2];
    readonly NoteMoment[] moments = new NoteMoment[2];
    readonly int[] tugs = new int[2], seats = { DinnerState.Standing, DinnerState.Standing }, bites = new int[2];
    readonly float[] looked = new float[2];
    float bearing;
    int storyTugs, room = -1, port = -1;
    bool hasFirst;

    public NoteWatch(NetStage stage, Moving castle, DinnerTable table, SmallRooms small)
    {
        (this.stage, this.castle, this.table, this.small, storyTugs) = (stage, castle, table, small, stage.Story.State.Tugs);
        // Goes with the scene.
        stage.Chain.Tugged += Feel;
    }

    public NoteMoment Of(int body) => moments[body];

    void Feel(Player who)
    {
        // The castle pulled, and nobody of the two.
        if (stage.Story.State.Tugs != storyTugs) storyTugs = stage.Story.State.Tugs;
        else tugs[Array.IndexOf(stage.Bodies, who)]++;
    }

    public void Look(float delta)
    {
        for (int i = 0; i < 2; i++) SeeBody(i, delta);
        int moves = castle != null ? SeeDoors() : 0;
        bool isNearSmall = small != null && SeeSmall();
        if (table != null) for (int i = 0; i < 2; i++) SeePlate(i);
        Vector3 between = stage.Bodies[0].transform.position - stage.Bodies[1].transform.position;
        between.y = 0f;
        float apart = between.magnitude, angle = Mathf.Atan2(between.x, between.z) * Mathf.Rad2Deg, circled = apart < TooClose ? 0f : Mathf.DeltaAngle(bearing, angle);
        bearing = angle;
        for (int i = 0; i < 2; i++)
        {
            Vector3 to = i == 0 ? -between : between;
            moments[i] = new NoteMoment
            {
                Me = now[i], Friend = now[1 - i], Apart = apart, Circled = circled, Moves = moves, Room = room, IsNearSmall = isNearSmall,
                HavePlates = DinnerRules.MealAt(seats[0]) >= 0 && DinnerRules.MealAt(seats[1]) >= 0,
                BehindFriend = Vector3.Angle(stage.Bodies[1 - i].transform.forward, to), AwayFromFriend = Vector3.Angle(stage.Bodies[i].transform.forward, to),
            };
        }
    }

    void SeeBody(int i, float delta)
    {
        Player me = stage.Bodies[i];
        now[i] = new NoteBody { Speed = me.Speed.magnitude, Up = me.State.Up, IsLow = me.Crouched > 0.6f, IsAtFriend = IsLooking(me, stage.Bodies[1 - i].Eye.position, AtFriend), Tugs = tugs[i] };
        tugs[i] = 0;
        counters[i].Go(ref now[i], me.transform.eulerAngles.y, me.InAir, delta);
        SeeHost(i, me, delta);
    }

    void SeeHost(int i, Player me, float delta)
    {
        StoryState story = stage.Story.State;
        // At the table nothing stands between.
        now[i].IsAtHost = story.IsHostHere && IsLooking(me, story.HostAt + Vector3.up * (table != null ? SeatedFace : Face), AtHost) && (table != null || Sight.Sees(me.Eye, story.HostAt));
        if (now[i].IsAtHost)
        {
            looked[i] += delta;
            return;
        }
        // He goes away himself as well, and that is not impolite.
        if (story.IsHostHere && looked[i] > Glimpse && looked[i] < Polite) now[i].LeftHost = 1;
        looked[i] = 0f;
    }

    static bool IsLooking(Player who, Vector3 at, float within) => Vector3.Angle(who.Eye.forward, at - who.Eye.position) < within;

    // Gives whether they are in another room.
    int SeeDoors()
    {
        CastleState state = castle.State;
        bool hasMoved = room >= 0 && state.Room != room;
        if (state.Port >= 0 && port < 0) now[Nearest(castle.PortOf(state.Room, state.Port).position)].Opened = 1;
        if (state.Port != port || hasMoved) hasFirst = false;
        (room, port) = (state.Room, state.Port);
        if (port >= 0 && !hasFirst)
        {
            Transform way = castle.PortOf(room, port);
            bool isFirst = IsBeyond(way, 0), isSecond = IsBeyond(way, 1);
            hasFirst = isFirst || isSecond;
            if (isFirst != isSecond) now[isFirst ? 0 : 1].Firsts = 1;
        }
        return hasMoved ? 1 : 0;
    }

    // Gives whether there is one close by.
    bool SeeSmall()
    {
        bool isNear = false;
        foreach (SmallDoor door in small.Doors)
        {
            if (!door.Way.gameObject.activeInHierarchy) continue;
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = door.Of(stage.Bodies[i].transform.position);
                now[i].IsInSmall |= door.IsInside(at);
                isNear |= at.z < 0f && at.magnitude < NearSmall;
            }
        }
        return isNear;
    }

    bool IsBeyond(Transform way, int body) => way.InverseTransformPoint(stage.Bodies[body].transform.position).z > 0f;

    int Nearest(Vector3 place) => (stage.Bodies[0].transform.position - place).sqrMagnitude < (stage.Bodies[1].transform.position - place).sqrMagnitude ? 0 : 1;

    void SeePlate(int i)
    {
        int seat = table.State.Seats[i], meal = DinnerRules.MealAt(seat), eaten = meal < 0 ? 0 : table.State.Bites[meal];
        if (seats[i] >= 0 && seat == DinnerState.Standing) now[i].Stood = 1;
        if (seat == seats[i]) now[i].Bites = eaten - bites[i];
        (seats[i], bites[i]) = (seat, eaten);
    }
}
