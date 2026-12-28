using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

// Editor: makes the three prefabs of the network once.
public static class NetSetup
{
    const string Folder = "Assets/Net", Resources = "Assets/Resources";

    [MenuItem("Hotel/Network prefabs")]
    public static void MakePrefabs()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Net");
        if (!AssetDatabase.IsValidFolder(Resources)) AssetDatabase.CreateFolder("Assets", "Resources");
        GameObject person = Save(new GameObject("Person", typeof(NetworkObject), typeof(NetPlayer), typeof(TalkNet)), Folder);
        GameObject world = Save(new GameObject("World", typeof(NetworkObject), typeof(NetWorld)), Folder);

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
}
