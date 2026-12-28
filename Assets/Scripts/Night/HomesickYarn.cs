using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class YarnRoll
{
    public int Id;
    public RoomSpot From;
    // Seconds that it rolls already.
    public float Gone;
}

[Serializable]
public class YarnState
{
    public List<YarnRoll> Rolls = new List<YarnRoll>();
    public int Last;
}

[Serializable]
public struct YarnAsk
{
    public int None;
}

// A ball of red wool that rolls home by itself, through every door on the way, and leaves its thread. It waits for nobody. Every computer finds the same way.
[DefaultExecutionOrder(28)]
public class HomesickYarn : Post<YarnState, YarnAsk>
{
    public const float Speed = 2.7f, Carries = 8f;
    const float Apart = 0.3f, Before = 0.5f, IntoBedroom = 1.4f, NoiseEvery = 2f, Radius = 0.045f, Thin = 0.004f, Wavers = 0.07f;
    static readonly Color Wool = new Color(0.36f, 0.012f, 0.02f);

    public static HomesickYarn Now { get; private set; }

    // A prefab.
    public GameObject Ball;

    class Thread
    {
        public int First;
        public RopeMesh Mesh;
        public Transform On;
    }

    class Shown
    {
        public List<RoomSpot> Way;
        public readonly List<Thread> Threads = new List<Thread>();
        public Transform Ball;
        public int Room = -1, Laid = -1;
    }

    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    float untilNoise;

    protected override string Line => "yarn";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (Shown one in shown.Values) Forget(one);
        if (Now == this) Now = null;
    }

    static bool HasWay(int body)
    {
        int room = Crew.Now.At(body).Room;
        return room != Night.Now.Bedroom && House.Now.Way(room, Night.Now.Bedroom).Count > 0;
    }

    protected override void Judge(YarnAsk ask, int body)
    {
        if (!Tools.CanUse(body) || Bags.Now.Held(body) != Good.Yarn || !HasWay(body)) return;
        Bags.Now.Spend(body);
        State.Rolls.Add(new YarnRoll { Id = ++State.Last, From = OneUse.Before(body, Before) });
        Changed();
    }

    static List<RoomSpot> WayOf(RoomSpot from)
    {
        int home = Night.Now.Bedroom, behind = home, own = 0;
        foreach ((int room, int port) in House.Now.Way(from.Room, home)) behind = House.Now.Behind(room, port, out own);
        List<RoomSpot> way = RouteLine.Between(from, new RoomSpot(home, RouteLine.Inside(House.Now.PortOf(behind, own), IntoBedroom)), Apart);
        for (int i = 0; i < way.Count; i++) way[i] = new RoomSpot(way[i].Room, way[i].At + Quaternion.Euler(0f, way[i].Turn, 0f) * Vector3.right * (Mathf.Sin(i * 0.9f) * Wavers), way[i].Turn);
        return way;
    }

    protected override void Update()
    {
        base.Update();
        foreach (YarnRoll roll in State.Rolls) roll.Gone += Time.deltaTime;
        Show();
        if (Decides) Decide();
        bool isLost = Bags.Now.Held(Me) == Good.Yarn && !HasWay(Me);
        if (OneUse.IsPressed(Good.Yarn, isLost ? "It is home already" : "Let it go, and follow it home") && !isLost) Ask(default);
    }

    void Decide()
    {
        if (State.Rolls.Count == 0) return;
        if (Night.Now.State.Phase == NightPhase.Home)
        {
            State.Rolls.Clear();
            Changed();
            return;
        }
        if ((untilNoise -= Time.deltaTime) > 0f) return;
        untilNoise = NoiseEvery;
        foreach (YarnRoll roll in State.Rolls)
        {
            List<RoomSpot> way = shown[roll.Id].Way;
            int at = (int)(roll.Gone * Speed / Apart);
            if (at < way.Count) Hunter.Now.Noise(way[at], Carries);
        }
    }

    // ---- What is seen of it

    void Show()
    {
        foreach (YarnRoll roll in State.Rolls)
        {
            if (!shown.TryGetValue(roll.Id, out Shown one)) shown.Add(roll.Id, one = Make(roll));
            Roll(roll, one);
        }
        if (shown.Count == State.Rolls.Count) return;
        foreach (int id in shown.Keys.Where(k => !State.Rolls.Exists(r => r.Id == k)).ToArray())
        {
            Forget(shown[id]);
            shown.Remove(id);
        }
    }

    static void Forget(Shown one)
    {
        foreach (Thread thread in one.Threads)
        {
            Destroy(thread.Mesh.Mesh);
            if (thread.On != null) Destroy(thread.On.gameObject);
        }
        if (one.Ball != null) Destroy(one.Ball.gameObject);
    }

    Shown Make(YarnRoll roll)
    {
        var one = new Shown { Way = WayOf(roll.From), Ball = Instantiate(Ball).transform };
        for (int first = 0; first < one.Way.Count;)
        {
            int count = 1;
            while (first + count < one.Way.Count && one.Way[first + count].Room == one.Way[first].Room) count++;
            if (count > 1) one.Threads.Add(NewThread(one.Way, first, count));
            first += count;
        }
        // It stands on its origin, and rolls around its middle.
        one.Ball.GetChild(0).localPosition = Vector3.zero;
        if (roll.Gone * Speed < 1f) FarSound.Play("Yarn jumps", roll.From, 0.5f);
        return one;
    }

    Thread NewThread(List<RoomSpot> way, int first, int count)
    {
        var bounds = new Bounds(way[first].At, Vector3.zero);
        for (int i = 0; i < count; i++) bounds.Encapsulate(way[first + i].At);
        bounds.Expand(0.2f);
        var mesh = new RopeMesh(new[] { (count, 3, Wool) }, bounds);
        for (int i = 0; i < count; i++) mesh.Cords[0].Wide[i] = Thin;
        var on = new GameObject("Thread");
        on.AddComponent<MeshFilter>().sharedMesh = mesh.Mesh;
        var seen = on.AddComponent<MeshRenderer>();
        (seen.sharedMaterial, seen.shadowCastingMode) = (Ball.GetComponentInChildren<MeshRenderer>().sharedMaterial, UnityEngine.Rendering.ShadowCastingMode.Off);
        OneUse.Put(on.transform, way[first].Room);
        return new Thread { First = first, Mesh = mesh, On = on.transform };
    }

    void Roll(YarnRoll roll, Shown one)
    {
        int last = one.Way.Count - 1;
        if (one.Laid == last) return;
        float gone = Mathf.Min(roll.Gone * Speed / Apart, last);
        int at = Mathf.Min((int)gone, last), next = Mathf.Min(at + 1, last);
        RoomSpot here = one.Way[at];
        if (one.Room != here.Room)
        {
            one.Room = here.Room;
            OneUse.Put(one.Ball, here.Room);
        }
        Vector3 place = one.Way[next].Room == here.Room ? Vector3.Lerp(here.At, one.Way[next].At, gone - at) : here.At;
        // It jumps out of the hand.
        float jump = Mathf.Clamp01(1f - roll.Gone * 1.6f);
        one.Ball.localPosition = place + Vector3.up * (Radius + 0.9f * jump * jump);
        one.Ball.localRotation = Quaternion.Euler(0f, here.Turn, 0f) * Quaternion.Euler(roll.Gone * Speed / Radius * Mathf.Rad2Deg, 0f, 0f);
        Mixer.Here.Keep("Yarn rolls", one.Ball, 0.7f);
        foreach (Thread thread in one.Threads)
        {
            Vector3[] path = thread.Mesh.Cords[0].Path;
            if (thread.First > at || thread.First + path.Length <= one.Laid) continue;
            for (int i = 0; i < path.Length; i++) path[i] = (thread.First + i <= at ? one.Way[thread.First + i].At : place) + Vector3.up * Thin;
            thread.Mesh.Show();
        }
        one.Laid = at;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
