using UnityEngine;

// In the order of the names of the steps. What lies on top wins: a puddle over a carpet over tiles.
public enum Floor { Wood, Stone, Carpet, Tiles, Water, Blood }

// On a collider that is walked on, or on a trigger that lies over the floor: a carpet, a bath, a puddle.
public class Ground : MonoBehaviour
{
    public Floor Floor;
}
