using System;
using UnityEngine;

// A small door with a tiny room behind it. The room hangs on a room of the castle and moves along with it.
[Serializable]
public class SmallDoor
{
    public string Name, Prompt = "Open the small door";
    // On the floor in the middle of the doorway, where the leaf shuts. Its z goes into the tiny room.
    public Transform Way;
    // Thick: half of the leaf.
    public float Half, Thick, Turn, Time;
    // The space behind the leaf, in the measures of Way.
    public Bounds Inside;
    public Transform Leaf;
    public Collider Solid;
    // Off while the door is shut: what stands there and its lamp.
    public GameObject[] Contents = new GameObject[0];
    // Goes on until somebody steps in.
    public string Hum = "";

    [NonSerialized] public float Opened, Alone;
    [NonSerialized] public Quaternion Rest;

    public Vector3 Of(Vector3 place) => Way.InverseTransformPoint(place);

    public bool IsInside(Vector3 at) => at.z > 0f && Inside.Contains(new Vector3(at.x, Mathf.Max(at.y, 0.1f), at.z));

    // The leaf comes by here, or stands here when it is shut.
    public bool IsInTheWay(Vector3 at, float wide) => Mathf.Abs(at.x) < Half + wide && Mathf.Abs(at.z) < wide + Thick && at.y > -1f && at.y < 2f;
}
