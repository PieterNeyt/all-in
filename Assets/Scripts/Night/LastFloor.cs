using UnityEngine;

// The last floor that somebody stood on, and whether he fell through it.
public class LastFloor
{
    // Metres below it, and for how many seconds, without a floor under his feet.
    const float Below = 1.2f, For = 3f;

    float since;

    public RoomSpot Spot { get; private set; }
    public bool HasFallen { get; private set; }

    // True once, when he has fallen. Before that he has to have stood somewhere.
    public bool Follow(RoomSpot at, bool canFall, float delta)
    {
        if (!canFall)
        {
            // Dead he stays where he fell, until he stands somewhere again.
            since = 0f;
            return false;
        }
        if (House.Now.Ground(at.Room).Stands(at.At, 0f, out Vector3 floor) && Mathf.Abs(floor.y - at.At.y) < Below)
        {
            (Spot, HasFallen, since) = (new RoomSpot(at.Room, floor, at.Turn), false, 0f);
            return false;
        }
        bool isBelow = Spot.Room == at.Room ? at.At.y < Spot.At.y - Below : House.Now.IsPlaced(at.Room) && House.Now.IsPlaced(Spot.Room) && House.Now.World(at).y < House.Now.World(Spot).y - Below;
        since = isBelow ? since + delta : 0f;
        if (HasFallen || since < For) return false;
        HasFallen = true;
        return true;
    }
}
