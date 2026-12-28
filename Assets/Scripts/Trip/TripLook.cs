using System;

// How far gone the whole picture is. All zero is sober. TripScreen hands it to the shaders.
[Serializable]
public struct TripLook
{
    // Metres that walls, floors and things breathe, and that everything drips down.
    public float Breath, Melt;
    // From 0 to 1: colours that flow over every surface, what was seen a moment ago stays, red and blue come apart, the edge of the picture turns.
    public float Color, Trails, Split, Swirl;
}
