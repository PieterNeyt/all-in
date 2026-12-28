using UnityEngine;

// Where everything stands in the woods behind the Glutton. In metres, the mouth is at the origin and the way goes along z.
public static class WoodsMap
{
    public const float PathWide = 3.2f, Half = 45f, Long = 140f;
    public static readonly Vector3 Mouth = Vector3.zero;
    // Off his lips and his teeth: here the way begins, and nobody gets back in.
    public const float BeforeMouth = 2.4f;
    // The same tree and the same piece of path three times, so nobody has to be moved: it only looks as if they walk in a ring.
    public static readonly float[] Rings = { 10f, 26f, 42f };
    public const float RingLong = 16f;
    // The wall of trunks with a hole for everybody, from here to there.
    public const float HolesFrom = 60f, HolesTo = 67f, HolesApart = 1.5f;
    // Where the world is torn off, with hell behind it. Everything further left than RimX is gone. The gate is a head that bites the rim, its mouth to the clearing; the hoods stand around Altar.
    public static readonly Vector3 Rim = new Vector3(-9f, 0f, 92f), Gate = new Vector3(-20f, 0f, 91f), Altar = new Vector3(-13.5f, 0f, 91f), Trunk = new Vector3(6f, 0f, 124f);
    public const float RimClearing = 13f, RimX = -21.5f, GateHalf = 1.9f, TrunkHigh = 11f, TrunkClearing = 14f;
    // On the way back the mouth hangs here, at the end of the islands.
    public static readonly Vector3 WayOut = new Vector3(-33f, 0f, 29f);
    // The middle of the path behind the wall, up to right before the sawn face of the trunk.
    public static readonly Vector3[] Path = { new Vector3(0f, 0f, 67f), new Vector3(1f, 0f, 76f), new Vector3(2f, 0f, 86f), new Vector3(7f, 0f, 97f), new Vector3(3f, 0f, 107f), new Vector3(5f, 0f, 116f) };
    // The throat lies before the mouth: from z = -ThroatLong up to 0, straight, and everybody crawls through it side by side.
    public const float ThroatLong = 22f, ThroatHalf = 0.9f, ThroatHigh = 1.3f;
    // Whoever stands this near to WayOut is in the mouth.
    public const float InMouth = 4f;
    // From the trunk to the path: that side is sawn, and there he is.
    public static readonly Vector3 Face = (new Vector3(5f, 0f, 116f) - Trunk).normalized;
    // Where the heart sits in his chest, and where the hands hold the root with this number, 0 to 3.
    public static readonly Vector3 Heart = Trunk + Face * 2.4f + new Vector3(0f, 1.45f, 0f);
    static readonly float[] rootTurns = { -12f, 12f, -36f, 36f };
    public static Vector3 Root(int number) => Trunk + Quaternion.Euler(0f, rootTurns[number], 0f) * Face * 4.6f + new Vector3(0f, 1.05f, 0f);
    // The middle of the hole in the wall for who comes at this place, 0 to count - 1.
    public static float HoleX(int place, int count) => (place - (count - 1) / 2f) * HolesApart;
    // Far off: the foot of the cliff with the damned, how far it goes, and the one who sits behind it.
    public const float CliffX = -72f, CliffFrom = -10f, CliffTo = 150f, Sea = -11f;
    public static readonly Vector3 Giant = new Vector3(-175f, -30f, -25f);
}
