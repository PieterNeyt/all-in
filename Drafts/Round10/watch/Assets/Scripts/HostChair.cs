using UnityEngine;

// The chair that the host brings himself. It is only there while he sits on it.
public class HostChair : MonoBehaviour
{
    public Teller Story;
    public GameObject Chair;

    void Update()
    {
        StoryState state = Story.State;
        bool isSitting = state.IsHostHere && state.Gesture == Gesture.SitOwn;
        if (Chair.activeSelf != isSitting) Chair.SetActive(isSitting);
        if (isSitting) Chair.transform.SetPositionAndRotation(state.HostAt, Quaternion.Euler(0f, state.HostTurn, 0f));
    }
}
