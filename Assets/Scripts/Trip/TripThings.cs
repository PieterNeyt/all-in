using UnityEngine;

// Everything of the trip that is made once and drawn many times. In Resources/Trip/Things. By number of the Speaker: Driver, Nerd, Tourist, Bro.
public class TripThings : ScriptableObject
{
    // The whole person in one mesh, feet at the origin, looks along +z: running with an arm that points up (about 300 triangles), and stiff as a doll (about 1,500).
    public Mesh[] Tiny, Dolls;
    // Only the head, neck at the origin, looks along +z, about 1,500 triangles. Blend shape "Open" opens the mouth, "Melt" lets eyes and mouth run down.
    public Mesh[] Heads;
    public Material Clay;

    static TripThings now;
    public static TripThings Now => now != null ? now : now = Resources.Load<TripThings>("Trip/Things");
}
