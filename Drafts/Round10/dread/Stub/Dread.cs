using UnityEngine;

// STUB for headcount, stalk and stayed: the same names as the real one, and does nothing. Compile against it, do not deliver it.
public class Dread : MonoBehaviour
{
    public static void Say(Fear what, Vector3 place, float loudness = 1f) { }
    public static void Say(Fear what, Transform on, float loudness = 1f) { }
    public static void Keep(Fear what, Transform on, float loudness = 1f) { }
    public static bool Fright(Vector3 place, float silence = 2.5f) => false;
    public static void Level(float level) { }
    public static void Hush(float seconds) { }
    public static void Watched(Vector3 by, float amount = 1f) { }
    public static void Napkin(float amount) { }
    public static void Copies(Transform walker, float behind = 2.5f) { }
    public static Fear Limb(Vector3 place) => Fear.OnWood;
    public static bool OwnWords(Vector3 place, Speaker whose) => false;
    public static void Remember(Lines.Entry entry, int variant) { }
}
