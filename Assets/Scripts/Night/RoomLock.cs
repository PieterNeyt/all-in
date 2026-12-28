using UnityEngine;

// What hangs on one door of the castle, seen from one side. What lies behind that door is another room every night, so it looks every frame what belongs here.
public class RoomLock : MonoBehaviour, IUsable
{
    public int Room, Port;
    // In the order of Locks.All. A lock that never comes here is not there.
    public GameObject[] Hangs = new GameObject[Locks.All.Length];
    // The signs of the seal while they glow.
    public Transform Signs;
    public Light Glow;

    int shown = -2, body = -1;
    readonly LockFall[] falls = new LockFall[Locks.All.Length];

    void Awake()
    {
        for (int i = 1; i < Locks.Mouth; i++) if (Hangs[i] != null) falls[i] = new LockFall(Hangs[i].transform);
    }

    // Of the lock that hangs here now, when it is one that comes down in pieces.
    public LockFall Fall => shown < 0 ? null : falls[shown];

    public bool IsThere => shown >= 0;
    bool IsChewing => shown == Locks.Mouth && Locks.Now.State.Fed >= 0f;
    LockWork Work => shown < 0 ? null : Locks.Now.State.Works[shown];
    bool IsBusy => Work != null && Work.Body >= 0 && Work.Room == Room && Work.Port == Port;

    public bool IsHeld => shown >= 0 && !Locks.All[shown].IsClick;

    public string Prompt
    {
        get
        {
            if (shown < 0) return "";
            Locks.Kind kind = Locks.All[shown];
            if (IsChewing || IsBusy && (kind.IsClick || Work.Body != Crew.Now.Me)) return "";
            return Bags.Now.Held(Crew.Now.Me) == kind.Tool ? kind.Does : Prompts.No(Why(kind));
        }
    }

    // Also for the door behind it.
    static string Why(Locks.Kind kind) => Bags.Now.Held(Crew.Now.Me) != kind.Tool && Bags.Now.Has(Crew.Now.Me, kind.Tool) ? $"Take the {Goods.Of(kind.Tool).Name.ToLowerInvariant()} in your hand" : kind.Is;

    public void Use(Player player) => Locks.Now.Work(Room, Port);

    void Update()
    {
        bool isPlaced = House.Now.IsPlaced(Room);
        int now = Locks.KindOn(Room, Port);
        if (now != shown)
        {
            if (shown >= 0 && now < 0 && isPlaced && Night.Now.IsOpened(Locks.All[shown].Room)) GiveWay(shown);
            shown = now;
            for (int i = 0; i < Hangs.Length; i++) if (Hangs[i] != null) Hangs[i].SetActive(i == now);
        }
        // The door behind it says the same, and gives way to whoever has the tool.
        House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : IsChewing ? "It is chewing" : IsBusy ? "It is giving way" : Why(Locks.All[now]);
        int by = IsBusy ? Work.Body : -1;
        if (by >= 0 && body < 0 && isPlaced) Begin(by);
        body = by;
        if (Signs != null) Signs.gameObject.SetActive(by >= 0 && shown == 0);
        // LockActs lights it for the burner.
        Glow.enabled = by >= 0 && isPlaced && shown == 0;
        if (Glow.enabled) Read(Work.Done / Locks.All[shown].Seconds);
        else if (by >= 0 && isPlaced) LockActs.Now.Of(shown).Work(this, Work);
        foreach (LockFall fall in falls) fall?.Step(Time.deltaTime);
    }

    void Begin(int by)
    {
        if (shown != 0) return;
        // Everybody reads with his own voice. Nobody knows what it says.
        var who = (Speaker)by;
        Lines.Entry entry = Lines.All[Lines.ByGroup("gerald.read").Find(i => Lines.All[i].Who == who)];
        Voice.Of(who).Say(entry, 0, 1f);
        if (House.Now.Here == Room) NightWords.Now.Read(entry, 0);
    }

    // They light up one more time with every word.
    void Read(float done)
    {
        float bright = done * (0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 8f, 1f));
        Signs.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(Time.time * 31f) * done);
        (Glow.intensity, Glow.color) = (4f * bright, new Color(0.9f, 0.16f, 0.07f));
        Mixer.Here.Keep("Seal hums", transform, 0.7f * done, 0.8f + 0.5f * done);
    }

    void GiveWay(int which)
    {
        // ToothMouths does that.
        if (which == Locks.Mouth) return;
        Mixer.Here.Play(which == 0 ? "Seal opens" : which == 1 ? "Iron falls" : "Planks fall", transform.position + Vector3.up, 1f);
        if (which == 0) return;
        falls[which].Begin(transform);
        LockActs.Now.Break(this, which);
        if (which == 2) Mixer.Here.Play("Planks crack", transform.position + Vector3.up * 1.5f, 1f);
    }
}
