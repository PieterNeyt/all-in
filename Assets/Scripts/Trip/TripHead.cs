using UnityEngine;

// The head of a friend as the trip draws it: talks, looks and blinks. Neck at the origin, looks along +z.
public class TripHead : MonoBehaviour
{
    const float Furthest = 38f;

    public Speaker Who;
    public SkinnedMeshRenderer Skin;
    public Transform[] Eyes, Lids;
    public Quaternion[] EyeRest, LidRest;

    // From 0 to 1. A little below 0 the eyes are wider open than they should be.
    public void Open(float open) => Skin.SetBlendShapeWeight(0, 100f * open);

    // Further than a mouth goes, with the brows up. Not on a melted head.
    public void Scream(float far)
    {
        Skin.SetBlendShapeWeight(1, 100f * far);
        Skin.SetBlendShapeWeight(2, 100f * far);
    }

    public void Blink(float shut)
    {
        for (int i = 0; i < Lids.Length; i++) Lids[i].localRotation = Quaternion.SlerpUnclamped(LidRest[i], Quaternion.Euler(78f, 0f, 0f), shut);
    }

    // Only the eyes, as far as eyes go.
    public void LookAt(Vector3 place)
    {
        for (int i = 0; i < Eyes.Length; i++)
        {
            Transform socket = Eyes[i].parent;
            Vector3 way = socket.InverseTransformPoint(place);
            Eyes[i].localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(way), Furthest) * EyeRest[i];
        }
    }
}
