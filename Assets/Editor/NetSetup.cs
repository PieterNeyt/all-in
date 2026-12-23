using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

// Editor: makes the three prefabs of the network once, and ties a scene to it.
public static class NetSetup
{
    const string Folder = "Assets/Net", Resources = "Assets/Resources";

    [MenuItem("Hotel/Network prefabs")]
    public static void MakePrefabs()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Net");
        if (!AssetDatabase.IsValidFolder(Resources)) AssetDatabase.CreateFolder("Assets", "Resources");
        GameObject person = Save(new GameObject("Person", typeof(NetworkObject), typeof(NetPlayer), typeof(TalkNet)), Folder);
        GameObject world = Save(new GameObject("World", typeof(NetworkObject), typeof(NetWorld), typeof(HuntNet)), Folder);

        var net = new GameObject("Net", typeof(NetworkManager), typeof(UnityTransport), typeof(Session));
        var manager = net.GetComponent<NetworkManager>();
        var wire = net.GetComponent<UnityTransport>();
        (wire.ConnectTimeoutMS, wire.MaxConnectAttempts, wire.DisconnectTimeoutMS) = (1000, 10, 15000);
        manager.NetworkConfig = new NetworkConfig { NetworkTransport = wire, PlayerPrefab = person, TickRate = 20, ConnectionApproval = true, EnableSceneManagement = true };
        var session = net.GetComponent<Session>();
        (session.Manager, session.Wire, session.World) = (manager, wire, world);
        Save(net, Resources);
    }

    static GameObject Save(GameObject made, string folder)
    {
        string path = $"{folder}/{made.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(made, path);
        Object.DestroyImmediate(made);
        // The number by which both computers know a prefab is only made from the saved file.
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // After PlaySetup.AddPartner, with the doors in an order that never changes. Friends: the bodies that carry a Gait and their brain.
    public static NetStage AddStage(Partner partner, Door[] doors, (Gait gait, Behaviour brain)[] friends, Story story)
    {
        var stage = new GameObject("Net stage").AddComponent<NetStage>();
        (stage.Bodies, stage.View, stage.Partner, stage.Chain, stage.Doors, stage.Story) = (partner.Bodies, partner.View, partner, partner.Chain, doors, story);
        stage.Friends = new NetFriend[friends.Length];
        for (int i = 0; i < friends.Length; i++)
        {
            stage.Friends[i] = friends[i].brain.gameObject.AddComponent<NetFriend>();
            (stage.Friends[i].Gait, stage.Friends[i].Brain) = (friends[i].gait, friends[i].brain);
        }
        return stage;
    }
}
