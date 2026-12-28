using UnityEngine;

// A body as it stands in a room, and as it stands in the world of this computer.
public static class RoomBody
{
    public static BodyState InRoom(BodyState world, out int room)
    {
        RoomSpot spot = House.Now.SpotOf(world.Place, world.Turn);
        room = spot.Room;
        return Turned(world, spot.At, spot.Turn - world.Turn);
    }

    public static BodyState InWorld(BodyState inside, int room)
    {
        Transform stands = House.Now.Rooms[room].transform;
        return InWorld(inside, new Pose(stands.position, stands.rotation));
    }

    // Of a room that would stand like that.
    public static BodyState InWorld(BodyState inside, Pose room) => Turned(inside, room.position + room.rotation * inside.Place, room.rotation.eulerAngles.y);

    static BodyState Turned(BodyState state, Vector3 place, float turn)
    {
        Quaternion around = Quaternion.Euler(0f, turn, 0f);
        (state.Place, state.Turn, state.Speed, state.Wish) = (place, state.Turn + turn, around * state.Speed, around * state.Wish);
        return state;
    }
}
