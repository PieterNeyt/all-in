using UnityEngine;

// Editor: the events of the nights in the scene that NightSetup makes. After NightBegin.
public static class EventSetup
{
    public static void Add(House house)
    {
        var events = new GameObject("Events of the night");
        events.AddComponent<NightEvents>();
        events.AddComponent<NightThunder>();

        // Just inside the door, beside the middle: not under the feet of whoever opens it.
        var note = new GameObject("Note under the door").AddComponent<NightNote>();
        note.transform.SetParent(house.Rooms[NightRing.Bedroom].At(NightRing.PortName(NightRing.Bedroom, NightRing.ToHall)), false);
        note.transform.SetLocalPositionAndRotation(new Vector3(0.35f, 0.012f, -0.75f), Quaternion.Euler(0f, 168f, 0f));
        Transform paper = CastleSetup.Put("Secret note", note.transform);
        // Its light side looks along -z: here that is up. Somewhat bigger, to be found.
        paper.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
        paper.localScale = Vector3.one * 1.7f;
        note.Model = paper.gameObject;
        var box = paper.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (Vector3.zero, new Vector3(0.2f, 0.22f, 0.03f));
        paper.gameObject.SetActive(false);
    }
}
