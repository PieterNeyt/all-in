using UnityEngine;

// The mouth hangs before every door to its room, and that is another door every night. After House, which has put the rooms where they are.
[DefaultExecutionOrder(27)]
public class ToothMouths : MonoBehaviour
{
    const float Smells = 3.2f, SmellsBeside = 2.2f;
    // The doors of the hall lie deeper in the wall.
    const float HallOut = 0.14f;

    // One for every door of the room behind it.
    public ToothMouth[] Mouths;

    RoomLock[] locks;
    int[] rooms;

    public static ToothMouths Now { get; private set; }

    void Awake()
    {
        Now = this;
        rooms = new int[Mouths.Length];
        foreach (ToothMouth mouth in Mouths) mouth.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Start() => locks = FindObjectsByType<RoomLock>(FindObjectsInactive.Include);

    // Null where none hangs.
    public ToothMouth On(RoomLock hung) => System.Array.Find(Mouths, m => m.transform.parent == hung.transform);

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        for (int i = 0; i < Mouths.Length; i++) Hang(i, delta);
    }

    void Hang(int i, float delta)
    {
        ToothMouth mouth = Mouths[i];
        int room = House.Now.Behind(Locks.MouthRoom, i, out int port);
        RoomLock hung = System.Array.Find(locks, l => l.Room == room && l.Port == port);
        // Stone, or a door without locks: that of the bedroom while the castle is dealt again.
        if (hung == null)
        {
            mouth.gameObject.SetActive(false);
            return;
        }
        if (mouth.transform.parent != hung.transform || rooms[i] != room)
        {
            mouth.transform.SetParent(hung.transform, false);
            mouth.transform.localPosition = Vector3.forward * (room == NightRing.Hall ? HallOut : 0f);
            House.Mark(mouth, rooms[i] = room);
        }
        // Also unseen it hangs there: whoever feeds it needs it.
        bool isShown = House.Now.Rooms[room].IsShown;
        if (mouth.gameObject.activeSelf != isShown) mouth.gameObject.SetActive(isShown);
        if (!isShown) return;
        LocksState state = Locks.Now.State;
        LockWork work = state.Works[Locks.Mouth];
        Vector3? smelled = null;
        float least = Smells;
        foreach (int body in Crew.Now.Playing)
        {
            if (!Night.Now.IsLoose(body) || Crew.Now.At(body).Room != room) continue;
            Player who = Crew.Now.Bodies[body];
            Vector3 at = mouth.transform.InverseTransformPoint(who.transform.position + Vector3.up * (who.EyeHeight - 0.25f));
            float far = new Vector2(at.x, at.z).magnitude;
            if (at.z < 0.2f || Mathf.Abs(at.x) > SmellsBeside || far > least) continue;
            (least, smelled) = (far, at);
        }
        mouth.Show(delta, Night.Now.IsOpened(Locks.MouthRoom), state.Fed, House.Now.DoorOf(room, port).Swung, work.Body >= 0 && work.Room == room && work.Port == port, smelled);
    }
}
