using UnityEngine;

// The mirror corridor: sometimes somebody walks along in a mirror, half a step before you, for as long as it takes to look. It is no reflection: nobody else sees her.
public class MirrorShade : MonoBehaviour
{
    const float Least = 14f, Most = 35f, Lasts = 1.4f, Near = 1.6f, Walking = 0.6f, Before = 0.55f, Steps = 0.03f, Pace = 9f;

    public Room Room;
    public Transform Shade;
    // Where the middles of the mirrors are, along z.
    public float[] Mirrors;

    Vector3 home;
    float next, left, way, last;

    void Awake() => home = Shade.localPosition;

    void Update()
    {
        float along = transform.InverseTransformPoint(Crew.Now.View.transform.position).z, speed = (along - last) / Mathf.Max(Time.deltaTime, 1e-4f);
        last = along;
        left -= Time.deltaTime;
        if (!Room.IsShown) left = 0f;
        if (left <= 0f)
        {
            Shade.gameObject.SetActive(false);
            if (!Room.IsShown || Time.time < next || Mathf.Abs(speed) < Walking || Mixer.Here.RoomAt(Crew.Now.Mine.transform.position) != Room || !System.Array.Exists(Mirrors, m => Mathf.Abs(m - along - Near * Mathf.Sign(speed)) < 0.3f)) return;
            (left, way, next) = (Lasts, Mathf.Sign(speed), Time.time + Lasts + Random.Range(Least, Most));
            Shade.gameObject.SetActive(true);
            Mixer.Here.Play("Breath", Shade.position + Vector3.up * 1.5f, 0.25f);
        }
        Shade.localPosition = new Vector3(home.x, home.y + Steps * Mathf.Abs(Mathf.Sin(Time.time * Pace)), along + way * Before);
    }
}
