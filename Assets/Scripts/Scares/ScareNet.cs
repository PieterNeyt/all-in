using Unity.Netcode;
using UnityEngine;

// One scare, as the host worked it out. Everybody shows it at that same place; the small ones only on the computer of the victim.
public struct ScareCall : INetworkSerializeByMemcpy
{
    public int Scene;
    public Scare What;
    // As in ScareRules.Order.
    public int Victim;
    public Vector3 Place;
    public float Turn;
    // Which door, portrait or tag, which side of the gallery, or how many knocks.
    public int Which;
    // It goes away again.
    public bool IsOver;
}

// How tense it is travels as one fact of NetWorld, so that whoever comes in later has it too.
public static class ScareNet
{
    public const string FactName = "scares";
    const int Steps = 40;

    public static int Pack(float tension, bool isSilent) => Mathf.RoundToInt(tension * Steps) * 2 + (isSilent ? 1 : 0);

    public static (float tension, bool isSilent) Unpack(int value) => (value / 2 / (float)Steps, value % 2 == 1);

    public static void Send(ScareCall call)
    {
        if (NetWorld.Now != null) NetWorld.Now.ScareRpc(call);
    }
}
