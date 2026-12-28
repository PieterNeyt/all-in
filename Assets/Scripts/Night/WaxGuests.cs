using UnityEngine;

// The guests of wax turn their heads along with whoever is in the wedding hall, but only those he does not see. Every computer by itself, so nothing is sent. The cake breathes here too.
public class WaxGuests : MonoBehaviour
{
    // In degrees, and degrees a second.
    const float Aside = 100f, High = 20f, Turns = 55f, Creaks = 25f;
    const float Least = 12f, Most = 30f, BreathHeard = 4f;
    // The one who looks at the door instead of at the altar, before anybody comes in.
    const int Waits = 3;

    public Room Room;
    public Transform[] Heads;
    public Transform Cake;

    Quaternion[] own;
    bool wasHere;
    float untilCreak = Least;

    void Awake()
    {
        own = System.Array.ConvertAll(Heads, head => head.localRotation);
        Forget();
    }

    void Forget()
    {
        for (int i = 0; i < Heads.Length; i++) Heads[i].localRotation = own[i];
        Heads[Waits].localRotation = own[Waits] * Quaternion.Euler(0f, 165f, 0f);
    }

    void Update()
    {
        bool isHere = Room.IsShown && Crew.Now.At(Crew.Now.Me).Room == NightRooms.NumberOf(Room.Name);
        if (wasHere && !isHere) Forget();
        wasHere = isHere;
        if (!isHere) return;
        Breathe();
        untilCreak -= Time.deltaTime;
        Vector3 eye = Crew.Now.View.transform.position;
        for (int i = 0; i < Heads.Length; i++)
        {
            Transform head = Heads[i];
            if (!ChoreKit.IsUnseen(head.position)) continue;
            Vector3 to = head.parent.InverseTransformPoint(eye) - head.localPosition;
            float turn = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Aside, Aside), down = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -High, High);
            Quaternion before = head.localRotation;
            head.localRotation = Quaternion.RotateTowards(before, Quaternion.Euler(down, turn, own[i].eulerAngles.z), Turns * Time.deltaTime);
            if (untilCreak > 0f || Quaternion.Angle(before, head.localRotation) < Creaks * Time.deltaTime) continue;
            untilCreak = Random.Range(Least, Most);
            Mixer.Here.Play("Wax creaks", head.position, 0.5f);
        }
    }

    void Breathe()
    {
        float full = CutCake.Breath(Time.time);
        Cake.localScale = new Vector3(1f + 0.012f * full, 1f + 0.035f * full, 1f + 0.012f * full);
        bool begins = CutCake.IsSwelling(Time.time) && !CutCake.IsSwelling(Time.time - Time.deltaTime);
        if (begins && Vector3.Distance(Cake.position, Crew.Now.View.transform.position) < BreathHeard) Mixer.Here.Play("Cake breathes", Cake.position, 0.45f);
    }
}
