using UnityEngine;

// On a bed sheet above the bomb, drawn by the guests themselves: the four of them, the bomb, the door, the sun. The bomb is filled in as far as it is built,
// and for every night that is over there is one scratch more. It is read from -z.
public class WallDrawing : MonoBehaviour
{
    // Metres; the origin is the middle of the sheet.
    public const float Wide = 1.1f, High = 0.84f;
    const float Often = 0.5f, Round = 0.095f, Shake = 0.003f;
    const int Rings = 7, OfOneHand = 5, MostScratches = 30;
    static readonly Pen
        Coal = new Pen { Color = new Color(0.016f, 0.012f, 0.012f), Wide = 0.9f },
        Red = new Pen { Color = new Color(0.26f, 0.014f, 0.012f), Wide = 0.9f },
        Sun = new Pen { Color = new Color(0.62f, 0.3f, 0.02f), Wide = 0.9f };

    public Room Bedroom;
    public MeshFilter Written;

    Mesh ink;
    int shown = -1;
    float untilLook;

    static Vector2 V(float x, float y) => new Vector2(x, y);

    void OnDestroy() => Destroy(ink);

    void LateUpdate()
    {
        untilLook -= Time.deltaTime;
        if (!Bedroom.IsShown || untilLook > 0f) return;
        untilLook = Often;
        NightState now = Night.Now.State;
        int nights = now.Phase == NightPhase.Home ? now.Number : now.Number - 1, filled = Mathf.Min(Rings, Mathf.CeilToInt(Rings * Chores.Now.State.Parts / (float)Chores.Needed));
        if (shown == nights * 100 + filled) return;
        shown = nights * 100 + filled;
        Written.sharedMesh = ink = Draw(nights, filled).ToMesh(ink);
    }

    static Ink Draw(int nights, int filled)
    {
        var ink = new Ink(41);
        for (int i = 0; i < Crew.Most; i++) Somebody(ink, V(-0.5f + i * 0.08f, 0.1f), i switch { 0 => 1f, 1 => 1.12f, 2 => 0.78f, _ => 1.05f });
        Arrow(ink, -0.14f);
        Bomb(ink, V(0.03f, 0.08f), filled);
        Arrow(ink, 0.156f);
        Door(ink, V(0.285f, 0.09f));
        Shine(ink, V(0.435f, 0.3f));
        Scratches(ink, nights);
        return ink;
    }

    static Vector2[] Circle(Vector2 middle, float far)
    {
        var round = new Vector2[13];
        for (int i = 0; i < round.Length; i++) round[i] = middle + V(Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f)) * far;
        return round;
    }

    // With hands that reach those of the next one.
    static void Somebody(Ink ink, Vector2 at, float tall)
    {
        const float thick = 0.011f;
        Vector2 On(float x, float y) => at + V(x, -0.15f + (y + 0.15f) * tall);
        ink.Curve(Coal, Circle(On(0f, 0.125f), 0.029f), thick, Shake);
        ink.Line(Coal, On(0f, 0.092f), On(0.002f, -0.03f), thick, Shake);
        ink.Line(Coal, On(0f, 0.06f), at + V(-0.043f, 0f), thick, Shake);
        ink.Line(Coal, On(0f, 0.06f), at + V(0.043f, 0.004f), thick, Shake);
        ink.Line(Coal, On(0.002f, -0.03f), On(-0.026f, -0.15f), thick, Shake);
        ink.Line(Coal, On(0.002f, -0.03f), On(0.028f, -0.148f), thick, Shake);
    }

    static void Arrow(Ink ink, float x)
    {
        ink.Line(Red, V(x - 0.028f, 0.08f), V(x + 0.028f, 0.083f), 0.012f, Shake);
        ink.Line(Red, V(x + 0.028f, 0.083f), V(x + 0.008f, 0.108f), 0.012f, Shake);
        ink.Line(Red, V(x + 0.028f, 0.083f), V(x + 0.008f, 0.058f), 0.012f, Shake);
    }

    // Filled in from the middle outwards.
    static void Bomb(Ink ink, Vector2 at, int filled)
    {
        ink.Curve(Coal, Circle(at, Round), 0.013f, Shake);
        for (int i = 0; i < filled; i++) ink.Curve(Coal, Circle(at, Round * (i + 0.5f) / Rings), Round / Rings * 1.25f, 0.001f);
        ink.Curve(Coal, new[] { at + V(0.05f, 0.081f), at + V(0.07f, 0.135f), at + V(0.05f, 0.18f) }, 0.012f, Shake);
        for (int i = 0; i < 5; i++) ink.Line(Red, at + V(0.05f, 0.18f) + Way(i * 72f) * 0.012f, at + V(0.05f, 0.18f) + Way(i * 72f) * 0.036f, 0.008f, 0.001f);
    }

    static Vector2 Way(float degrees) => V(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

    // In pieces already.
    static void Door(Ink ink, Vector2 at)
    {
        ink.Curve(Coal, new[] { at + V(-0.075f, -0.15f), at + V(-0.075f, 0.06f), at + V(-0.055f, 0.13f), at + V(0f, 0.175f), at + V(0.055f, 0.13f), at + V(0.075f, 0.06f), at + V(0.075f, -0.15f) }, 0.013f, Shake);
        ink.Line(Coal, at + V(-0.095f, -0.15f), at + V(0.095f, -0.152f), 0.013f, Shake);
        ink.Curve(Red, new[] { at + V(-0.012f, 0.17f), at + V(0.02f, 0.09f), at + V(0.02f, 0.09f), at + V(-0.022f, 0.04f), at + V(-0.022f, 0.04f), at + V(0.024f, -0.04f), at + V(0.024f, -0.04f), at + V(-0.008f, -0.15f) }, 0.012f, 0.001f);
    }

    static void Shine(Ink ink, Vector2 at)
    {
        for (float far = 0.05f; far > 0f; far -= 0.014f) ink.Curve(Sun, Circle(at, far), 0.017f, 0.001f);
        for (int i = 0; i < 9; i++) ink.Line(Sun, at + Way(i * 40f) * 0.066f, at + Way(i * 40f) * (i % 2 == 0 ? 0.105f : 0.09f), 0.011f, Shake);
    }

    // Four and one across them.
    static void Scratches(Ink ink, int nights)
    {
        for (int i = 0; i < Mathf.Min(nights, MostScratches); i++)
        {
            float from = -0.5f + i / OfOneHand * 0.17f, low = -0.33f, high = -0.2f;
            int which = i % OfOneHand;
            if (which < OfOneHand - 1) ink.Line(Red, V(from + which * 0.03f, high), V(from + which * 0.03f + 0.005f, low), 0.011f, Shake);
            else ink.Line(Red, V(from - 0.012f, low + 0.03f), V(from + 0.113f, high - 0.025f), 0.011f, Shake);
        }
    }
}
