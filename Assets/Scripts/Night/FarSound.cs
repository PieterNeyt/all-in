using UnityEngine;

// A sound at a place in the castle, also out of a room that does not stand here: then it comes out of the doorway that leads there.
public static class FarSound
{
    // Half as loud after this many metres, and a shut door counts as some more.
    const float Halves = 14f, ShutDoor = 5f;

    // Null when it cannot be heard at all.
    public static AudioSource Play(string name, RoomSpot at, float loud)
    {
        if (House.Now.IsPlaced(at.Room)) return Mixer.Here.Play(name, House.Now.World(at), loud);
        if (!House.Now.Hear(at, out Vector3 from, out float length, out int shut)) return null;
        return Mixer.Here.Play(name, from, loud * Mathf.Pow(0.5f, (length + shut * ShutDoor) / Halves));
    }
}
