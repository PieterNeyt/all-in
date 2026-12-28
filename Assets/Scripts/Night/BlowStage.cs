using UnityEngine;

// Where somebody is killed: he stands in the middle and looks along z. Everything of a blow is said in these places, so it never matters where the room itself stands.
public class BlowStage
{
    public Vector3 Origin { get; private set; }
    public Quaternion Turn { get; private set; }

    public void Put(RoomSpot at) => (Origin, Turn) = (House.Now.World(at), House.Now.Rooms[at.Room].transform.rotation * Quaternion.Euler(0f, at.Turn, 0f));

    public Vector3 At(float x, float y, float z) => Origin + Turn * new Vector3(x, y, z);
    public Vector3 At(Vector3 place) => Origin + Turn * place;
    public Vector3 Way(float x, float y, float z) => Turn * new Vector3(x, y, z);
    public Quaternion Bent(float x, float y, float z) => Turn * Quaternion.Euler(x, y, z);
    public Vector3 In(Vector3 world) => Quaternion.Inverse(Turn) * (world - Origin);

    public Vector3 Mirrored(Vector3 world)
    {
        Vector3 at = In(world);
        return At(-at.x, at.y, at.z);
    }
}

// What the camera of whoever dies sees, in the world. Own is out of his own eyes, and then only At counts.
public struct BlowShot
{
    // Another number is a cut.
    public int Cut;
    public bool IsOwn;
    public Vector3 Eye, At;
    // In degrees; a view of 0 is that of the settings.
    public float View, Tilt;
}
