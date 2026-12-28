using UnityEngine;

// One player as the stone bride has to fear him.
public struct BrideEye
{
    // Plays, lives and is not on a trip. Whoever hangs on a hook turns on his chain: he counts for everything around him.
    public bool Sees, IsHung;
    public RoomSpot At;
    // Above his feet, and degrees up.
    public float High, Up;
}

// Whether somebody has the stone bride in view, in places of the rooms. The host asks it for everybody, every computer for its own player. Too much counts as seen rather than too little.
public class BrideSight
{
    // Of the camera of the game: half its height, its shape and how much more than the picture counts.
    const float HalfView = 34f, Wide = 16f / 9f, Margin = 1.12f;
    // Doors between him and her.
    const int Doors = 2;
    // Aside, up and ahead of the middle of her feet.
    static readonly Vector3[] body = { new Vector3(0f, 1.6f, 0f), new Vector3(0f, 1.15f, 0f), new Vector3(0f, 0.7f, 0f), new Vector3(0f, 0.15f, 0f), new Vector3(0.36f, 1.25f, 0f), new Vector3(-0.36f, 1.25f, 0f), new Vector3(0.36f, 0.2f, 0f), new Vector3(-0.36f, 0.2f, 0f), new Vector3(0f, 1.35f, 0.5f) };

    readonly IHunterWorld world;
    readonly Vector3[] points = new Vector3[body.Length];
    // Of every room his eye goes through: which one, where his eye would be if it were one with his, and the doors between.
    readonly int[] rooms = new int[Doors + 1], outOf = new int[Doors + 1], into = new int[Doors + 1];
    readonly Vector3[] eyes = new Vector3[Doors + 1];
    int hers;

    public BrideSight(IHunterWorld world) => this.world = world;

    public bool IsSeen(RoomSpot her, BrideEye eye)
    {
        if (!eye.Sees || world.Ground(eye.At.Room) == null) return false;
        hers = her.Room;
        for (int i = 0; i < body.Length; i++) points[i] = her.At + Quaternion.Euler(0f, her.Turn, 0f) * body[i];
        Vector3 from = eye.At.At + Vector3.up * eye.High;
        (rooms[0], eyes[0], into[0]) = (eye.At.Room, from, -1);
        if (eye.IsHung) return eye.At.Room == hers && SeesPoint(0, null);
        return Looks(0, Quaternion.Euler(-eye.Up, eye.At.Turn, 0f) * Vector3.forward);
    }

    bool SeesPoint(int deep, Vector3? ahead)
    {
        foreach (Vector3 p in points) if ((ahead is not Vector3 way || IsInView(eyes[deep], way, p)) && IsFree(deep, p)) return true;
        return false;
    }

    // Back through every door to where he really stands.
    bool IsFree(int deep, Vector3 p)
    {
        for (; ; deep--)
        {
            if (!world.IsClear(rooms[deep], eyes[deep], p)) return false;
            if (deep == 0) return true;
            p = HunterRules.Through(world.Ground(rooms[deep - 1]), outOf[deep], world.Ground(rooms[deep]), into[deep], p);
        }
    }

    // Goes with his eye through every open door, as if the rooms were one.
    bool Looks(int deep, Vector3 ahead)
    {
        int room = rooms[deep];
        if (room == hers && SeesPoint(deep, ahead)) return true;
        if (deep == Doors) return false;
        NpcGround here = world.Ground(room);
        for (int port = 0; port < here.Ports.Length; port++)
        {
            if (port == into[deep] || !world.IsDoorOpen(room, port)) continue;
            int behind = world.Behind(room, port, out int own);
            if (behind == NightRing.Stone) continue;
            NpcGround there = world.Ground(behind);
            Vector3 eyeThere = HunterRules.Through(there, own, here, port, eyes[deep]), aheadThere = HunterRules.Through(there, own, here, port, eyes[deep] + ahead) - eyeThere;
            (rooms[deep + 1], eyes[deep + 1], outOf[deep + 1], into[deep + 1]) = (behind, eyeThere, port, own);
            if (Looks(deep + 1, aheadThere)) return true;
        }
        return false;
    }

    static bool IsInView(Vector3 eye, Vector3 ahead, Vector3 point)
    {
        Vector3 to = Quaternion.Inverse(Quaternion.LookRotation(ahead)) * (point - eye);
        float half = Mathf.Tan(HalfView * Mathf.Deg2Rad) * Margin * to.z;
        return to.z > 0f && Mathf.Abs(to.y) < half && Mathf.Abs(to.x) < half * Wide;
    }
}
