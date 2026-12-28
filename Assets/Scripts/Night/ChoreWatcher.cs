using UnityEngine;

// Something that stands nearer every time that the work in this room is further. It only moves when nobody at this computer sees it.
public class ChoreWatcher : MonoBehaviour
{
    const float Seen = 62f, Least = 1.4f;

    // The tasks of this room, and the places from far to near; the last one is only for whoever comes to the end.
    public int[] Tasks;
    public Transform[] Places;

    int at;

    void Update()
    {
        if (!House.Now.IsPlaced(Tasks[0] / 2)) return;
        float most = 0f;
        foreach (int task in Tasks) if (Chores.Now.IsTonight(task)) most = Mathf.Max(most, Chores.Now.Progress(task));
        int wanted = Mathf.Min((int)(most * Places.Length), Places.Length - 1);
        if (wanted == at || !IsUnseen(transform.position) || !IsUnseen(Places[wanted].position)) return;
        at = wanted;
        transform.SetPositionAndRotation(Places[at].position, Places[at].rotation);
    }

    // Behind him, and not where he stands.
    bool IsUnseen(Vector3 place)
    {
        Transform eye = Crew.Now.View.transform;
        Vector3 to = place + Vector3.up - eye.position;
        return Vector3.Angle(eye.forward, to) > Seen && new Vector2(to.x, to.z).magnitude > Least;
    }
}
