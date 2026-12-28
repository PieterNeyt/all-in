using UnityEngine;

// What the guests who died here left behind, see Good.Proof: every kind with its model, its size, what moves in it, and its place with the porter. BagThing.Extra says which one it is.
public readonly struct LuggageKind
{
    // The prefab, as one says it, and what the porter remembers of whoever it belongs to.
    public readonly string Model, Name, Owner, Sound;
    // Across, high and deep, as it stands.
    public readonly Vector3 Size;
    // Too tall to be handled over a desk as it stands.
    public readonly bool Lies;
    // Seconds that it is heard.
    public readonly float Lasts, Loud;
    // On his trolley, in its own space, and the second one of its kind against the wall behind his desk, in the space of the desk.
    public readonly Vector3 Place, Second;
    // On the trolley.
    public readonly float Turn;
    // Half its width where two hands take it at its sides, a bit above its middle.
    public readonly float Held;

    public LuggageKind(string model, string name, string owner, Vector3 size, bool lies, string sound, float lasts, float loud, Vector3 place, Vector3 second, float held, float turn = 0f) =>
        (Model, Name, Owner, Size, Lies, Sound, Lasts, Loud, Place, Second, Held, Turn) = (model, name, owner, size, lies, sound, lasts, loud, place, second, held, turn);
}

public static class LuggageKinds
{
    // Of the trolley: its deck, its two shelves, and the beam with its hook.
    public const float Deck = 0.24f, Low = 0.68f, High = 1.12f, Beam = 2.09f, HookX = 0.2f;
    // Every kind twice.
    public const int Most = 14;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static readonly LuggageKind[] All =
    {
        new LuggageKind("Luggage cello case", "cello case", "Room 9. She still practises", V(0.44f, 1.15f, 0.26f), true, "Luggage strings", 4f, 0.6f, V(0.56f, Deck, 0f), V(-1.07f, 0f, -4.33f), 0.17f),
        new LuggageKind("Luggage hat box", "hat box", "Room 14. He never took it off", V(0.48f, 0.34f, 0.46f), false, "Luggage hums", 5f, 0.45f, V(-0.42f, High, 0.02f), V(-0.58f, 0f, -4.22f), 0.225f),
        new LuggageKind("Luggage doctor's bag", "doctor's bag", "Room 3. He could not cure himself", V(0.48f, 0.34f, 0.3f), false, "Luggage breathes", 4.5f, 0.5f, V(-0.52f, Low, 0.02f), V(0.72f, 0f, -3.75f), 0.24f),
        new LuggageKind("Luggage birdcage", "covered birdcage", "Room 21. It only sings when it is dark", V(0.44f, 0.67f, 0.44f), false, "Luggage flutters", 2.5f, 0.55f, V(HookX, Beam - 0.73f, 0f), V(-0.5f, 0f, -3.65f), 0.205f),
        new LuggageKind("Luggage cabin trunk", "cabin trunk", "Room 17. She packed for six weeks", V(0.74f, 0.39f, 0.41f), false, "Luggage knocks", 3f, 0.8f, V(-0.4f, Deck, 0f), V(0.52f, 0f, -4.22f), 0.345f),
        new LuggageKind("Luggage child's case", "small suitcase, tied with rope", "Room 6. We do not open this one", V(0.55f, 0.35f, 0.2f), false, "Luggage music box", 5f, 0.45f, V(-0.13f, Low, 0.02f), V(0.08f, 0f, -3.88f), 0.255f, 90f),
        new LuggageKind("Luggage long box", "long box with air holes", "No room. He came in this", V(0.32f, 1.06f, 0.29f), true, "Luggage scratches", 3.5f, 0.6f, V(0.18f, Deck, 0f), V(-0.13f, 0f, -4.35f), 0.155f),
    };
}
