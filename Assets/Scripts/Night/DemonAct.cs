using UnityEngine;

public enum DemonDoes : byte { Nothing, Looks, Collar, Dusts, HandsBack, HoldsArm, Sniffs, Listens, Handle, Ear, Under, Gap, Opens, Trails, Doorway, Reaches, Misses, Peeks }

// What he does at this moment beside standing and walking. HunterActs chooses it, DemonPoses shows it.
public struct DemonAct
{
    public DemonDoes Does;
    public float Since;
    // What his hand goes to, in the world, and the way out of the wall or the door it is on.
    public Vector3 At, Out;
    // 0 is his left one.
    public int Hand;
    // From 0 to 1, for what comes and goes with a distance.
    public float Much;
}
