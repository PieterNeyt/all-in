using UnityEngine;

// The mask on its stick turns to where he is, or to the doorway he is behind. When he is far it hangs its head.
// After Bags, which puts the stick in the hand.
[DefaultExecutionOrder(29)]
public class MaskLook : MonoBehaviour
{
    // Metres, seconds and degrees.
    const float Knows = 25f, LooksEvery = 0.25f, Turns = 130f, CreaksEvery = 55f, Hangs = 50f, HeadHigh = 1.7f;

    public Transform Face;

    Quaternion now;
    Vector3 at;
    float untilLook, turned;
    bool knows;

    void OnEnable() => (now, untilLook, turned) = (Face.rotation, 0f, 0f);

    void LateUpdate()
    {
        if ((untilLook -= Time.deltaTime) <= 0f) Look();
        Quaternion to = knows ? Quaternion.LookRotation(at - Face.position) : Face.parent.rotation * Quaternion.Euler(Hangs, 0f, 0f), before = now;
        now = Quaternion.RotateTowards(now, to, Turns * Time.deltaTime);
        Face.rotation = now;
        turned += Quaternion.Angle(before, now);
        if (turned < CreaksEvery) return;
        turned = 0f;
        Mixer.Here.Play("Mask creaks", Face.position, 0.3f);
    }

    void Look()
    {
        untilLook = LooksEvery;
        HunterState he = Hunter.Now.State;
        knows = he.Mood != HunterMood.Away && House.Now.Hear(he.At, out at, out float length, out _) && length < Knows;
        if (he.At.Room == House.Now.Here) at += Vector3.up * HeadHigh;
    }
}
