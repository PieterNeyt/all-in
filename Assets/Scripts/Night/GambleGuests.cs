using UnityEngine;

// The two at the small table in the gambling room. They look at you, but only while you do not look at them. Every computer by itself.
public class GambleGuests : MonoBehaviour
{
    // In degrees, and degrees a second.
    const float Aside = 105f, High = 25f, Turns = 70f, Noticed = 12f;
    // Metres; and seconds between two sounds.
    const float Heard = 6f, Quiet = 20f;

    public Room Room;
    public Transform[] Heads;

    Quaternion[] own;
    float untilCreak = Quiet;

    void Awake() => own = System.Array.ConvertAll(Heads, head => head.localRotation);

    void Update()
    {
        if (!Room.IsShown) return;
        bool isHere = House.Now.Here == NightRooms.NumberOf(Room.Name);
        untilCreak -= Time.deltaTime;
        Vector3 eye = Crew.Now.View.transform.position;
        for (int i = 0; i < Heads.Length; i++)
        {
            Transform head = Heads[i];
            if (isHere && !ChoreKit.IsUnseen(head.position)) continue;
            Quaternion wanted = own[i];
            if (isHere)
            {
                Vector3 to = head.parent.InverseTransformPoint(eye) - head.localPosition;
                wanted = Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -High, High), Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Aside, Aside), 9f);
            }
            float off = Quaternion.Angle(head.localRotation, wanted);
            head.localRotation = Quaternion.RotateTowards(head.localRotation, wanted, Turns * Time.deltaTime);
            if (!isHere || untilCreak > 0f || off < Noticed || Vector3.Distance(eye, head.position) > Heard) continue;
            untilCreak = Quiet;
            Mixer.Here.Play("Gamble guest turns", head.position, 0.45f);
        }
    }
}
