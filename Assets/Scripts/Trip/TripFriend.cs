using System;
using UnityEngine;

// Somebody else as the trip sees them. Root is the prefab of People with the parts of Walker, Voice says how loud they talk now (0 to 1).
public class TripFriend
{
    public Speaker Who;
    public Transform Root, Body, Head;
    public Func<float> Voice;
}
