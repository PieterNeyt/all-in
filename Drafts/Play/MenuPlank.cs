using UnityEngine;

public enum Choice { Play, Friend, Chapters, Settings, Quit, Chapter, Back }

// One board of the signpost with one choice painted on it. Page 0 is the first page, page 1 the chapters.
public class MenuPlank : MonoBehaviour
{
    public Choice What;
    public int Page, Chapter;
    public bool IsLocked;
    // Where the crow sits.
    public Transform Peg;

    float forward, shake;

    public bool IsShown => What == Choice.Chapters ? Chapters.Reached > 0 : What != Choice.Chapter || Chapter <= Chapters.Reached;

    // Rattles on its nails: not this one.
    public void Refuse() => shake = 1f;

    // Open: 1 hangs straight, 0 is turned on its edge.
    public void Hang(Vector3 place, bool isChosen, float open, float delta)
    {
        forward = Mathf.Lerp(forward, isChosen ? 1f : 0f, 1f - Mathf.Exp(-14f * delta));
        shake = Mathf.MoveTowards(shake, 0f, delta * 2.2f);
        transform.localPosition = place + new Vector3(Mathf.Sin(shake * 40f) * shake * 0.03f, 0f, forward * -0.14f);
        transform.localRotation = Quaternion.Euler((1f - open) * 88f + forward * 5f, 0f, Mathf.Sin(shake * 33f) * shake * 2.5f);
    }
}
