using UnityEngine;

// Whoever left the table of the upside room walks over its floor, above you, and wants to be where you are. While you look up nobody moves. UpsideGuest says when.
public class UpsideSteps : MonoBehaviour
{
    const float Step = 0.62f, Aside = 0.11f, Slow = 0.75f, Fast = 0.42f, Far = 3f, Looks = 0.4f, Waits = 1.2f, Loud = 0.5f, Off = 0.015f;

    // Used again one after the other, so the oldest goes first.
    public Transform[] Prints;
    // Half as wide and as long as the room, and as high as it is.
    public Vector3 Size;
    // Nobody walks through the table.
    public Rect Table;
    public Vector3 Begins;

    Vector3 at;
    int count;
    float next;

    public void Walk(bool isOn)
    {
        foreach (Transform print in Prints) print.gameObject.SetActive(false);
        (enabled, at, count, next) = (isOn, Begins, 0, Time.time + Waits);
    }

    void Update()
    {
        Transform view = Crew.Now.View.transform;
        Vector3 me = transform.InverseTransformPoint(view.position), way = new Vector3(me.x - at.x, 0f, me.z - at.z);
        if (Mathf.Abs(me.x) > Size.x || Mathf.Abs(me.z) > Size.z) return;
        if (view.forward.y > Looks) next = Mathf.Max(next, Time.time + Waits);
        if (Time.time < next || way.magnitude < Step) return;
        next = Time.time + Mathf.Lerp(Slow, Fast, way.magnitude / Far);
        way.Normalize();
        at += way * Step;
        count++;
        if (Table.Contains(new Vector2(at.x, at.z))) return;
        Transform print = Prints[count % Prints.Length];
        print.localPosition = new Vector3(at.x, Size.y - Off, at.z) + new Vector3(way.z, 0f, -way.x) * (count % 2 == 0 ? Aside : -Aside);
        print.localRotation = Quaternion.LookRotation(way);
        print.gameObject.SetActive(true);
        Mixer.Here.Play("Step above", print.position, Loud);
    }
}
