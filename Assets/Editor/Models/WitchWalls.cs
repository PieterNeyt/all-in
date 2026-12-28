using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static RitualRoom;

// What stands before and hangs from the walls and the vault of the witch room, every wall its own. Called by RitualRoom.
public static class WitchWalls
{
    // How high the lowest bone of the crown hangs above the floor: over whoever is lifted there.
    const float CrownAt = 5f;

    // The lone robe steps away from the wall when nobody looks. Beside it stays room to walk in from the stair.
    static readonly float[] RobesAt = { -2.45f, 1.4f, 1.97f, 2.54f };
    const float LoneAt = -1.62f;
    static readonly (float wall, float along, float away)[] ChimesAt = { (60f, 0.6f, 1.5f), (120f, 1.1f, 2f), (240f, -1.2f, 1.6f), (300f, 1.5f, 1.9f), (0f, 1.2f, 1.7f) };

    public static IEnumerable<RoomPlan.Piece> Pieces()
    {
        for (int i = 0; i < RobesAt.Length; i++) yield return RitualThings.Robe(i % 3, On(0f, RobesAt[i], 0f), 180f);
        yield return RitualThings.LoneRobe(On(0f, LoneAt, RobeAt), 180f);
        yield return RitualThings.EmptyHook(On(0f, LoneAt, 0f), 180f);
        yield return RitualThings.Cluster(On(0f, -2.05f, 0.34f), 40f);
        yield return RitualThings.Cluster(On(0f, 1.68f, 0.62f), 115f);

        yield return WitchJars.Shelves(On(60f, 0f, 0f), 240f);
        yield return WitchWax.Candles(On(180f, 0f, 0f), 0f);
        yield return WitchHerbs.Bench(On(240f, 0f, 0f), 60f);
        yield return RitualThings.Basin(On(240f, -WitchHerbs.SackX, WitchHerbs.SackZ), 60f);
        yield return WitchBook.Lectern(On(120f, 0f, 0f), 300f);
        yield return RitualThings.Cluster(On(120f, 1.05f, 0.75f), 200f);
        yield return WitchHearth.Hood(On(300f, 0f, 0f), 120f);

        foreach ((float wall, float along, float away) in ChimesAt)
        {
            Vector3 at = On(wall, along, away);
            yield return RitualThings.Chimes(at + Vector3.up * Under(at), wall);
        }
        Vector3 smoke = On(180f, 0.9f, 2.2f);
        yield return RitualThings.Censer(smoke + Vector3.up * Under(smoke), 0f);
        yield return WitchVault.Bones(Middle + Vector3.up * CrownAt);
        yield return WitchVault.Chains(Middle);
    }

    // Those of RitualThings are made by the list of the room.
    public static GameObject[] All() => new[] { WitchJars.Build(), WitchWax.Build(), WitchHerbs.Build(), WitchBook.Build(), WitchHearth.Build(), WitchVault.Crown(), WitchVault.ChainModel() };
}
