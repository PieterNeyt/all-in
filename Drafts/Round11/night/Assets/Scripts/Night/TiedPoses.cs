using UnityEngine;

// Everybody who is tied lies on their back. After Gait and Voice, that let them stand.
[DefaultExecutionOrder(32)]
public class TiedPoses : MonoBehaviour
{
    public NightTied Tied;
    // By number of the body.
    public Walker[] Walkers;

    // From the eyes to the middle of the body, and the feet lie lower than the head on its pillow: in degrees.
    const float Behind = 0.12f, Slope = 3f;

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!Night.Now.IsTied(i) || !Crew.Now.Bodies[i].gameObject.activeSelf) continue;
            Quaternion lies = Tied.Heads[i].rotation * Quaternion.Euler(Slope - 90f, 0f, 0f);
            Vector3 neck = Tied.Heads[i].position + Vector3.up * (NightTied.EyesHigh - Behind);
            Walkers[i].transform.SetPositionAndRotation(neck - lies * Vector3.up * Crew.Now.Bodies[i].EyeHeight, lies);
        }
    }
}
