using System.Linq;
using UnityEngine;
using static Stonework;
using static DrugParts;
using static WitchParts;

// What hangs in the dark above the platform: a crown of bones, and the chains that pull it up.
public static class WitchVault
{
    public const string ChainsName = "Witch platform chains";
    const string CrownName = "Witch bone crown";
    // Up: how far the crown is above its lowest bone. ChainAt and ChainLow: the rings of WitchCircle. Beyond: more than the platform rises.
    const float Wide = 1.25f, Up = 0.55f, ChainAt = 1.788f, ChainLow = 0.27f, Beyond = 0.7f;
    // The other three rings of the platform only have what is left of theirs.
    static readonly float[] ChainWays = { 90f, 210f, 330f };

    // At: where the lowest bone hangs.
    public static RoomPlan.Piece Bones(Vector3 at) => Piece(CrownName, at, 0f, new RoomPlan.Box[0]);
    // The origin is on the floor in the middle of the platform. RitualSetup hangs them on the platform, so that they go up with it.
    public static RoomPlan.Piece Chains(Vector3 at) => Piece(ChainsName, at, 0f, new RoomPlan.Box[0]);

    static Vector3 On(float degrees, float far, float high) => Quaternion.Euler(0f, degrees, 0f) * V(0f, high, far);

    // Six sides like the room, tied at the corners, with everything that rattles below it.
    public static GameObject Crown()
    {
        Seed(89);
        var model = new Model(CrownName);
        var s = new Sculpt();
        for (int i = 0; i < 6; i++)
        {
            float turn = i * 60f;
            Vector3 a = On(turn, Wide, Up), b = On(turn + 60f, Wide, Up), outward = On(turn + 30f, 1f, 0f), more = V(0f, 0.07f, 0f);
            RitualThings.Knuckle(s, OldBone.Times(R(0.7f, 1f)), Vector3.LerpUnclamped(a, b, -0.05f), Vector3.LerpUnclamped(a, b, 1.03f), 0.034f);
            RitualThings.Knuckle(s, OldBone.Times(R(0.7f, 1f)), Vector3.Lerp(a, b, 0.03f) + more, Vector3.Lerp(a, b, 0.95f) + more, 0.028f);
            // From corner to corner, past the middle: light has to come through there.
            Bit(s, OldBone.Times(0.8f), On(turn, Wide * 0.96f, Up + 0.02f), On(turn + 120f, Wide * 0.96f, Up + 0.04f), 0.02f, 6);
            for (int k = 0; k < 4; k++) Ironwork.Hoop(s, Twine, a + V(0f, 0.015f * (k - 1), 0f), Quaternion.Euler(20f * (k - 1.5f), turn, 0f) * Vector3.right, 0.062f, 0.009f, 10, 4);
            // Ribs that stand up like the points of a crown.
            foreach (float part in new[] { 0.2f, 0.5f, 0.8f })
            {
                Vector3 foot = Vector3.Lerp(a, b, part);
                Lean.Cord(s, OldBone.Times(R(0.7f, 1f)), Ironwork.Curve(5, t => foot + outward * (0.16f * Mathf.Sin(t * 2.4f)) + Vector3.up * (0.46f * t)), t => Mathf.Lerp(0.017f, 0.004f, t), 5);
            }
            // Ends inside the vault.
            Lean.Cord(s, Twine.Times(0.7f), 0.011f, 5, a, On(turn, Wide * 0.7f, 1.35f));
            for (int k = 0; k < 4; k++)
            {
                Vector3 knot = Vector3.Lerp(a, b, (k + 0.5f) / 4f);
                float along = R(0.12f, 0.3f), length = R(0.1f, 0.24f);
                Lean.Cord(s, Twine, 0.0035f, 3, knot, knot + Vector3.down * along);
                Bit(s, OldBone.Times(R(0.6f, 1.1f)), knot + Vector3.down * (along - 0.01f), knot + V(R(-0.02f, 0.02f), -along - length, R(-0.02f, 0.02f)), 0.013f, 5);
            }
        }
        model.Part("Crown", null, Vector3.zero, s);
        return model.Save();
    }

    // Straight up into the vault, and as much further as the platform rises.
    public static GameObject ChainModel()
    {
        var model = new Model(ChainsName);
        const float link = 0.105f, thick = 0.017f, step = link * 1.45f;
        float high = RitualRoom.Under(RitualRoom.Middle + On(ChainWays[0], ChainAt, 0f)) + Beyond;
        int count = Mathf.CeilToInt((high - ChainLow) / step);
        var s = new Sculpt();
        for (int i = 0; i < count; i++) Ironwork.Ring(s, Iron.Times(0.8f + 0.5f * Own(V(i, 0f, 0f), 381)), V(0f, (i + 0.5f) * step, 0f), i % 2 == 0 ? Vector3.right : Vector3.forward, Vector3.up, link, link * 0.58f, thick, 8, 4);
        Transform first = model.Part("Chain", null, On(ChainWays[0], ChainAt, ChainLow), s);
        foreach (float way in ChainWays.Skip(1)) model.Copy(first, On(way, ChainAt, ChainLow));
        return model.Save();
    }
}
