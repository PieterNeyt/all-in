using UnityEngine;

// Somebody tall under a sheet, who stands where nobody was. Only on this computer: it comes when nobody looks and is gone when you have really seen it.
public class ChoreShape : MonoBehaviour
{
    // In degrees from the middle of the view.
    const float Beside = 62f, Seen = 24f;
    const float SeenFor = 0.45f, Nearest = 3.2f;

    public Room Room;

    float seen;

    public bool IsThere => gameObject.activeSelf;

    float Off(Vector3 place) => Vector3.Angle(Crew.Now.View.transform.forward, place - Crew.Now.View.transform.position);

    // Its feet, in the room. Not when you would see it come, unless it is dark.
    public void Come(Vector3 at, bool isDark = false)
    {
        Vector3 place = Room.transform.TransformPoint(at), eye = Crew.Now.View.transform.position;
        if (!Settings.JumpScares.IsOn || IsThere || (place - eye).magnitude < Nearest || !isDark && Off(place + Vector3.up * 1.4f) < Beside) return;
        Vector3 way = eye - place;
        way.y = 0f;
        transform.SetPositionAndRotation(place, Quaternion.LookRotation(way));
        gameObject.SetActive(true);
        seen = 0f;
    }

    public void Go() => gameObject.SetActive(false);

    void Update()
    {
        Vector3 chest = transform.position + Vector3.up * 1.4f, eye = Crew.Now.View.transform.position;
        if ((chest - eye).magnitude < Nearest * 0.7f || !Room.IsShown) Go();
        if (Off(chest) > Seen) return;
        seen += Time.deltaTime;
        if (seen < SeenFor) return;
        Mixer.Here.Play("Chore shape goes", chest, 0.7f);
        Go();
    }
}
