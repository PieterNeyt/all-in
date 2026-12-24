using UnityEngine;

// A place where the host is seen from far. Everything in the room itself, as in its plan.
public readonly struct HostSpot
{
    public readonly string Room;
    public readonly Gesture Pose;
    public readonly Vector3 At;
    public readonly float Turn;
    // Whoever comes closer than this does not find him.
    public readonly float Near;
    // Where he goes when somebody looks at him, seen from himself. Zero: he only goes in the dark.
    public readonly Vector3 Slip;
    // Nobody can miss him there. The others are far, half hidden or behind them.
    public readonly bool IsClear;

    public HostSpot(string room, Gesture pose, float x, float y, float z, float turn, float near, Vector3 slip = default, bool isClear = false) =>
        (Room, Pose, At, Turn, Near, Slip, IsClear) = (room, pose, new Vector3(x, y, z), turn, near, slip, isClear);
}

// All of them, checked against what stands in the rooms: Drafts/Round10/watch/Check/spots.mjs. The place in this list is the bit in CastleState.Watched, 64 at most.
public static class HostSpots
{
    static readonly Vector3 Left = new Vector3(-0.75f, 0f, 0f), Right = new Vector3(0.75f, 0f, 0f), Down = new Vector3(0f, -0.6f, 0f), Back = new Vector3(0f, 0f, -0.8f);

    public static readonly HostSpot[] All =
    {
        new HostSpot("Bedroom", Gesture.Sit, -3.55f, 0f, 3f, 78f, 2.6f, isClear: true),
        new HostSpot("Bedroom", Gesture.Hands, -3.6f, 0f, -3.55f, 0f, 2.4f, Down),
        new HostSpot("Bedroom", Gesture.Lie, 0.5f, 0f, 1.75f, 180f, 2f, Back),
        new HostSpot("Arched corridor", Gesture.SitOwn, 0f, 0f, 8.3f, 180f, 6f, isClear: true),
        new HostSpot("Arched corridor", Gesture.Back, 0.5f, 0f, -8.6f, 180f, 6f),
        new HostSpot("Arched corridor", Gesture.PeepRight, 1.58f, 0f, 5.35f, 180f, 5f, Left),
        new HostSpot("Library", Gesture.Back, 0.6f, 4.7f, 7.45f, 0f, 5f),
        new HostSpot("Library", Gesture.Folded, 7.2f, 4.7f, -1f, -90f, 5f),
        new HostSpot("Library", Gesture.Lean, -6.77f, 4.7f, 0.5f, 90f, 5f),
        new HostSpot("Library", Gesture.Sit, -3.3f, 0f, -1.93f, 110f, 3.5f, isClear: true),
        new HostSpot("Library", Gesture.PeepLeft, 3.05f, 0f, -7.1f, -23f, 4f, Right),
        new HostSpot("Shrinking corridor", Gesture.SitOwn, 0f, 0f, 4.3f, 180f, 6f, isClear: true),
        new HostSpot("Shrinking corridor", Gesture.Back, 0.9f, 0f, -7.6f, 180f, 5f),
        new HostSpot("BathHouse", Gesture.Soak, 2.6f, -2.5f, -0.6f, -90f, 3.2f, Down),
        new HostSpot("BathHouse", Gesture.Hands, 1.75f, 0.95f, 4.52f, 180f, 3f, Down),
        new HostSpot("BathHouse", Gesture.Back, 6.6f, 0f, 4.6f, 45f, 4f),
        new HostSpot("Clock room", Gesture.Back, -0.4f, 3f, 6.4f, 0f, 5f),
        new HostSpot("Clock room", Gesture.Back, -5.3f, 0f, -3.45f, -123f, 4f),
        new HostSpot("Clock room", Gesture.Folded, -4.2f, 0f, -5f, 40f, 4f, isClear: true),
        new HostSpot("Portrait gallery", Gesture.Sit, 0f, 0f, 3.8f, 90f, 5f, isClear: true),
        new HostSpot("Portrait gallery", Gesture.Folded, 3.1f, 0f, 9.4f, -120f, 6f),
        new HostSpot("Portrait gallery", Gesture.Folded, -3.1f, 0f, -5.6f, 90f, 5f),
        new HostSpot("Portrait gallery", Gesture.PeepRight, -2.6f, 0f, 10.1f, 170f, 6f, Left),
        new HostSpot("Entrance corridor", Gesture.SitOwn, -0.9f, 0f, 4.4f, 180f, 4.5f, isClear: true),
        new HostSpot("Entrance corridor", Gesture.Folded, 2.1f, 0f, 3.9f, -90f, 4.5f),
        new HostSpot("Entrance corridor", Gesture.Back, 1.6f, 0f, -4.7f, 180f, 4.5f),
        new HostSpot("Hall", Gesture.Lean, -10.83f, 5.4f, 14f, 90f, 6f),
        new HostSpot("Hall", Gesture.Folded, 11.6f, 5.4f, 16.5f, -115f, 6f),
        new HostSpot("Hall", Gesture.Sit, 12.65f, 5.4f, 7.75f, -90f, 6f),
        new HostSpot("Hall", Gesture.Back, 1.6f, 2.84f, 17.5f, 0f, 7f, isClear: true),
        new HostSpot("Hall", Gesture.Sit, 9.3f, 0f, 5.6f, -90f, 5f, isClear: true),
        new HostSpot("Hall", Gesture.PeepRight, -3.6f, 0f, 22.75f, 180f, 6f, Left),
        new HostSpot("Hall", Gesture.Folded, 0f, 5.4f, 23.2f, 180f, 7f),
    };
}
