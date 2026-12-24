using UnityEngine;

// The hands of the golden clock. They look along z, so that forward is the wrong way round.
public class BackwardHands : MonoBehaviour
{
    // In degrees a second.
    const float Fast = 5f;

    public Transform Hours, Minutes;

    void Update()
    {
        float turn = Time.time * Fast;
        Minutes.localRotation = Quaternion.Euler(0f, 0f, -turn);
        Hours.localRotation = Quaternion.Euler(0f, 0f, 47f - turn / 12f);
    }
}
