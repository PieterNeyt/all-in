using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Puts life into the friend models. The model itself hangs below the object that walks.
public static class FriendSetup
{
    const int IgnoreRaycast = 2;

    // Afterwards the caller gives it a Leader, the Sights and the Clock.
    public static OwnBody AddOwnBody(Player player, string prefabPath, Speaker who)
    {
        var root = new GameObject("Own body");
        root.transform.SetParent(player.transform, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        var own = root.AddComponent<OwnBody>();
        (own.Player, own.Gait) = (player, AddGait(root, model, who, 7));
        foreach (Renderer part in own.Gait.Walker.Head.GetComponentsInChildren<Renderer>())
        {
            // What was too small for a shadow would only now get one.
            if (part.shadowCastingMode == ShadowCastingMode.Off) part.enabled = false;
            else part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        return own;
    }

    public static Gait AddGait(GameObject root, GameObject model, Speaker who, int seed)
    {
        model.transform.SetParent(root.transform, false);
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var walker = model.AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        var gait = root.AddComponent<Gait>();
        (gait.Walker, gait.Seed) = (walker, seed);
        return gait;
    }
}
