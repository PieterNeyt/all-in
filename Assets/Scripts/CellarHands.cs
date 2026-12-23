using UnityEngine;

// The arms of both players when they do something here: hold the lamp, or pull at a chain that is not there any more. After Gait, which has put them down.
[DefaultExecutionOrder(28)]
public class CellarHands : MonoBehaviour
{
    const float PullSeconds = 0.8f;

    public CellarGame Game;
    // In the order of the bodies.
    public OwnBody[] Own;
    // The iron shade of the lamp.
    public Transform Shade;

    readonly int[] pulls = new int[2];
    readonly float[] pulling = { PullSeconds, PullSeconds };

    void LateUpdate()
    {
        CellarState now = Game.State;
        for (int i = 0; i < 2; i++)
        {
            Walker walker = Own[i].Gait.Walker;
            if (now.Pulls[i] > pulls[i]) pulling[i] = 0f;
            pulls[i] = now.Pulls[i];
            if (now.LampBy == i) walker.Hand(1, Shade.position, 0.6f);
            if (pulling[i] >= PullSeconds) continue;
            pulling[i] += Time.deltaTime;
            float t = Mathf.Clamp01(pulling[i] / PullSeconds), reach = Mathf.Sin(Mathf.Min(1f, t * 2.2f) * Mathf.PI * 0.5f), back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.6f - 1.1f)), away = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4f - 3f));
            Transform at = walker.transform;
            Vector3 waist = walker.Body.position + at.right * 0.16f + Vector3.up * 0.16f + at.forward * (0.18f + 0.34f * reach - 0.3f * back);
            walker.Hand(1, Vector3.Lerp(walker.Arms[1].End.position, waist, Mathf.Min(reach, 1f - away)));
        }
    }
}
