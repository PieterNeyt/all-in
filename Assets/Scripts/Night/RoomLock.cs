using UnityEngine;

// What hangs on one door of the castle, seen from one side. What lies behind that door is another room every night, so it looks every frame what belongs here.
public class RoomLock : MonoBehaviour, IUsable
{
    public int Room, Port;
    // In the order of Locks.All. A lock that never comes here is not there.
    public GameObject[] Hangs = new GameObject[3];
    // The signs of the seal while they glow, and what shakes when the crowbar is in it.
    public Transform Signs, Plank;
    // Where the burner goes, from the lower left along the seam.
    public Transform[] Seam;
    public Sparks Sparks;
    public Light Glow;

    int shown = -2, body = -1;
    Vector3 plankAt;
    float untilCrack;

    void Awake()
    {
        if (Plank != null) plankAt = Plank.localPosition;
    }

    LockWork Work => shown < 0 ? null : Locks.Now.State.Works[shown];
    bool IsBusy => Work != null && Work.Body >= 0 && Work.Room == Room && Work.Port == Port;

    public bool IsHeld => shown >= 0 && !Locks.All[shown].IsClick;

    public string Prompt
    {
        get
        {
            if (shown < 0) return "";
            Locks.Kind kind = Locks.All[shown];
            if (IsBusy && (kind.IsClick || Work.Body != Crew.Now.Me)) return "";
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
        House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : IsBusy ? "It is giving way" : Why(Locks.All[now]);
        int by = IsBusy ? Work.Body : -1;
        if (by >= 0 && body < 0 && isPlaced) Begin(by);
        body = by;
        if (Signs != null) Signs.gameObject.SetActive(by >= 0 && shown == 0);
        Glow.enabled = by >= 0 && isPlaced && shown < 2;
        if (by >= 0 && isPlaced) Show(Work.Done / Locks.All[shown].Seconds);
        else if (Plank != null) Plank.localPosition = plankAt;
    }

    void Begin(int by)
    {
        untilCrack = 0.4f;
        if (shown != 0) return;
        // Everybody reads with his own voice. Nobody knows what it says.
        var who = (Speaker)by;
        Lines.Entry entry = Lines.All[Lines.ByGroup("gerald.read").Find(i => Lines.All[i].Who == who)];
        Voice.Of(who).Say(entry, 0, 1f);
        if (House.Now.Here == Room) NightWords.Now.Read(entry, 0);
    }

    void Show(float done)
    {
        float delta = Time.deltaTime;
        if (shown == 0)
        {
            // They light up one more time with every word.
            float bright = done * (0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 8f, 1f));
            Signs.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(Time.time * 31f) * done);
            (Glow.intensity, Glow.color) = (4f * bright, new Color(0.9f, 0.16f, 0.07f));
            Mixer.Here.Keep("Seal hums", transform, 0.7f * done, 0.8f + 0.5f * done);
        }
        else if (shown == 1)
        {
            float along = Mathf.Clamp01(done) * (Seam.Length - 1);
            int from = Mathf.Min((int)along, Seam.Length - 2);
            Sparks.transform.position = Vector3.Lerp(Seam[from].position, Seam[from + 1].position, along - from);
            Sparks.Fly(delta);
            Glow.transform.position = Sparks.transform.position + transform.forward * 0.15f;
            (Glow.intensity, Glow.color) = (Random.Range(3f, 9f), new Color(0.75f, 0.86f, 1f));
            Mixer.Here.Keep("Weld hiss", Sparks.transform, 0.8f, Random.Range(0.96f, 1.04f));
        }
        else
        {
            Plank.localPosition = plankAt + Vector3.forward * 0.05f * done + Random.insideUnitSphere * 0.006f * done;
            if ((untilCrack -= delta) > 0f) return;
            untilCrack = Random.Range(0.6f, 1.1f);
            Mixer.Here.Play("Planks crack", transform.position + Vector3.up * 1.4f, 0.5f + 0.4f * done);
        }
    }

    void GiveWay(int which) => Mixer.Here.Play(which == 0 ? "Seal opens" : which == 1 ? "Iron falls" : "Planks fall", transform.position + Vector3.up, 1f);
}
