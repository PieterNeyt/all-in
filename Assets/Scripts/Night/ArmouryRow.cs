using UnityEngine;

// The armoury: look away from the row, look back, and one more suit stands there. On a plinth that he saw empty, and its solid is always there, so it is never in anybody's way. Everybody counts his own.
public class ArmouryRow : MonoBehaviour
{
    const float SeenWithin = 32f, SeenFrom = 14f, UnseenFrom = 80f, First = 5f, Rests = 9f, Loud = 0.45f, NeckTurns = 62f;

    public Room Room;
    // One for every empty plinth.
    public Transform[] Suits, Heads;

    bool[] wasSeen;
    float untilNext = First;

    void Awake()
    {
        wasSeen = new bool[Suits.Length];
        Clear();
    }

    void Clear()
    {
        foreach (Transform suit in Suits) suit.gameObject.SetActive(false);
        System.Array.Clear(wasSeen, 0, wasSeen.Length);
        untilNext = First;
    }

    void Update()
    {
        if (!Room.IsShown)
        {
            if (untilNext != First) Clear();
            return;
        }
        if (Crew.Now.At(Crew.Now.Me).Room != NightRooms.NumberOf(Room.Name)) return;
        untilNext -= Time.deltaTime;
        Transform view = Crew.Now.View.transform;
        for (int i = 0; i < Suits.Length; i++)
        {
            Vector3 middle = Suits[i].position + Vector3.up;
            if (!ChoreKit.IsUnseen(middle, SeenWithin) && (middle - view.position).magnitude < SeenFrom) wasSeen[i] = true;
        }
        // Not while he works at something: one thing at a time.
        if (untilNext > 0f || Crew.Now.Mine.EyeAt != null) return;
        // Now nearer to him, now nearer to a door.
        Vector3 to = Random.value < 0.5f ? view.position : NearestDoor(view.position);
        int next = -1;
        for (int i = 0; i < Suits.Length; i++)
        {
            if (!wasSeen[i] || Suits[i].gameObject.activeSelf || !ChoreKit.IsUnseen(Suits[i].position + Vector3.up, UnseenFrom)) continue;
            if (next < 0 || (Suits[i].position - to).sqrMagnitude < (Suits[next].position - to).sqrMagnitude) next = i;
        }
        if (next < 0) return;
        untilNext = Rests;
        Suits[next].gameObject.SetActive(true);
        // The visor is where he was when it came to stand there, and it stays that way.
        Vector3 way = Suits[next].InverseTransformPoint(view.position);
        Heads[next].localRotation = Quaternion.Euler(0f, Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -NeckTurns, NeckTurns), 0f);
        Mixer.Here.Play("Suit settles", Suits[next].position + Vector3.up, Loud);
    }

    Vector3 NearestDoor(Vector3 from)
    {
        Vector3 nearest = Room.Ports[0].At.position;
        foreach (Room.Port port in Room.Ports) if ((port.At.position - from).sqrMagnitude < (nearest - from).sqrMagnitude) nearest = port.At.position;
        return nearest;
    }
}
