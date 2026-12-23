using UnityEngine;

public enum Choice { Continue, Play, Friend, HowTo, Settings, Quit }

// One board of the signpost with one choice painted on it.
public class MenuPlank : MonoBehaviour
{
    public Choice What;
    public bool IsLocked;
    // Where the crow sits.
    public Transform Peg;

    float forward, shake;

    public bool IsShown => What != Choice.Continue || Chapters.Now > 0;

    // Rattles on its nails: not this one.
    public void Refuse() => shake = 1f;

    public void Hang(Vector3 place, bool isChosen, float delta)
    {
        forward = Mathf.Lerp(forward, isChosen ? 1f : 0f, 1f - Mathf.Exp(-14f * delta));
        shake = Mathf.MoveTowards(shake, 0f, delta * 2.2f);
        transform.localPosition = place + new Vector3(Mathf.Sin(shake * 40f) * shake * 0.03f, 0f, forward * -0.14f);
        transform.localRotation = Quaternion.Euler(forward * 5f, 0f, Mathf.Sin(shake * 33f) * shake * 2.5f);
    }
}
