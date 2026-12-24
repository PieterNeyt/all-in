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
        Vector3 ahead = House.Now.World(new RoomSpot(room, Vector3.forward)) - House.Now.World(new RoomSpot(room, Vector3.zero));
        return Turned(inside, House.Now.World(new RoomSpot(room, inside.Place)), Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
    }

    static BodyState Turned(BodyState state, Vector3 place, float turn)
    {
        Quaternion around = Quaternion.Euler(0f, turn, 0f);
        (state.Place, state.Turn, state.Speed, state.Wish) = (place, state.Turn + turn, around * state.Speed, around * state.Wish);
        return state;
    }
}
