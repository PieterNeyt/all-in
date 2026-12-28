using UnityEngine;

// What is heard of him from the rooms that do not stand on this computer: his steps and the doors he opens, out of the doorway that leads there. And his hand on a shut door, wherever that is.
// In the rooms around you DemonLook and the doors make those sounds themselves. After Hunter and DemonLook.
[DefaultExecutionOrder(46)]
public class HunterHeard : MonoBehaviour
{
    // Metres after which a step and a door are half as loud, and how many of them a shut door counts for.
    const float StepHalves = 10f, StepDoor = 6f, DoorHalves = 25f, DoorDoor = 4f;
    // Softer than this nobody hears it. Metres for a step; from where on somebody was put elsewhere; and how near the door is that he opens.
    const float Least = 0.12f, Stride = 0.8f, Jump = 2.5f, AtDoor = 2.5f, HandHigh = 1.1f;
    // Seconds between two steps at least: on his way to the front door he goes faster than that.
    const float Quickest = 0.13f;
    // Up to how many metres from the doorway it is as loud as in it.
    const float Carries = 6f;

    // Standing still he growls softly now and then, so that nobody walks into him: every so many seconds, how loud, and after how many metres half as loud.
    const float GrowlsEvery = 4f, Growl = 0.45f, GrowlHalves = 8f;
    float untilGrowl = GrowlsEvery;
    RoomSpot stood;

    // A step in a room that does not stand here.
    public event System.Action Stepped;

    RoomSpot before;
    float gone, sinceStep;
    bool wasAtDoor;

    static HunterState Him => Hunter.Now.State;

    void Start() => House.Now.DoorMoved += Moved;

    void OnDestroy()
    {
        if (House.Now != null) House.Now.DoorMoved -= Moved;
    }

    void LateUpdate()
    {
        bool isAtDoor = Him.Mood != HunterMood.Away && Him.IsAtDoor;
        if (isAtDoor && !wasAtDoor) Hand();
        wasAtDoor = isAtDoor;
        Growls();
        if (Him.Mood == HunterMood.Away || House.Now.IsPlaced(Him.At.Room))
        {
            (before, gone) = (Him.At, 0f);
            return;
        }
        sinceStep += Time.deltaTime;
        float moved = before.Room == Him.At.Room ? Vector3.Distance(before.At, Him.At.At) : 0f;
        before = Him.At;
        if (moved < Jump) gone += moved;
        if (gone < Stride || sinceStep < Quickest) return;
        (gone, sinceStep) = (0f, 0f);
        Stepped?.Invoke();
        Say(Night.Now.Danger < 0.75f ? "Host step" : DemonLook.StepOn(Mixer.Here.FloorIn(Him.At)), StepHalves, StepDoor, Settings.BodyLoudness);
    }

    void Growls()
    {
        bool isStill = Him.Mood is HunterMood.Listens or HunterMood.Wanders && stood.Room == Him.At.Room && (stood.At - Him.At.At).sqrMagnitude < 1e-6f;
        stood = Him.At;
        untilGrowl = isStill ? untilGrowl - Time.deltaTime : GrowlsEvery / 2f;
        if (untilGrowl > 0f) return;
        untilGrowl = GrowlsEvery;
        if (House.Now.IsPlaced(Him.At.Room)) Mixer.Here.Play("Demon growls", House.Now.World(Him.At) + Vector3.up * HandHigh, Growl);
        else Say("Demon growls", GrowlHalves, StepDoor);
    }

    // The leaves of a room that stands here are heard already.
    void Moved(int room, int port, bool isOpen)
    {
        if (!isOpen || Him.Mood == HunterMood.Away || room != Him.At.Room || House.Now.IsPlaced(room) || Vector3.Distance(Him.At.At, House.Now.PortOf(room, port).At) > AtDoor) return;
        Say("Creak", DoorHalves, DoorDoor);
    }

    void Hand()
    {
        if (!House.Now.IsPlaced(Him.At.Room)) Say("Door handle", DoorHalves, DoorDoor);
        else Mixer.Here.Play("Door handle", House.Now.World(Him.At) + Vector3.up * HandHigh);
    }

    static void Say(string sound, float halves, float door, float loudness = 1f)
    {
        if (!House.Now.Hear(Him.At, out Vector3 from, out float length, out int shut)) return;
        float loud = loudness * halves / (halves + length + shut * door);
        if (loud < Least) return;
        AudioSource heard = Mixer.Here.Play(sound, from, loud);
        (heard.pitch, heard.minDistance) = (Random.Range(0.93f, 1.07f), Carries);
    }
}
