using UnityEngine;

// In the order of the names of the steps. What lies on top wins: a puddle over a carpet over tiles.
public enum Floor { Wood, Stone, Carpet, Tiles, Water, Blood, Ash, Flesh, Bone }

// How a foot comes down: the first word of the name of the sound.
public enum Tread { Step, Run, Creep }

// On a collider that is walked on, or on a trigger that lies over the floor: a carpet, a bath, a puddle.
public class Ground : MonoBehaviour
{
    public Floor Floor;
}
