using UnityEditor;
using UnityEngine;

// Editor: puts the hunter in the scene of the nights. Called by NightSetup, after the bodies, the bags and the demon.
public static class HunterSetup
{
    public static void Add(House house, Crew crew)
    {
        var hunter = new GameObject("The hunter").AddComponent<Hunter>();
        hunter.Look = house.Him;
        var minions = hunter.gameObject.AddComponent<Minions>();
        (minions.Minion, minions.Portal) = (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Minion.prefab"), AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Minion portal.prefab"));
        hunter.gameObject.AddComponent<LordHunt>();
        hunter.gameObject.AddComponent<LordFallen>();
        hunter.gameObject.AddComponent<Tension>();
        hunter.gameObject.AddComponent<HunterHeard>();
        hunter.gameObject.AddComponent<Dread>();
    }
}
