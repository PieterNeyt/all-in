using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct SlipAsk { public int Nothing; }

// The dirt, the wet patches with their signs, and whoever slips on them. Maid decides what she cleans; whoever slips finds that out on his own computer, or it would come too late.
// After Hunter and Minions, which take a body away from here.
[DefaultExecutionOrder(44)]
public class MaidFloor : Post<MaidFloorState, SlipAsk>
{
    // Seconds that water comes, and the last ones in which it dries up and the sign goes.
    const float Wipes = 2f, Dries = 6f, SignGoes = 0.5f;
    // More than this higher or lower is another floor.
    const float SameFloor = 0.35f, High = 0.004f, Stride = 0.62f;
    static readonly int Grown = Shader.PropertyToID("_Grown"), Dry = Shader.PropertyToID("_Dry"), Amount = Shader.PropertyToID("_Amount"), Bloody = Shader.PropertyToID("_Bloody"), Seed = Shader.PropertyToID("_Seed");

    public static MaidFloor Now { get; private set; }

    // A film as blood is and a skin of water, see Blood.shader and Puddle.shader; and what she puts beside them.
    public GameObject Dirt, Wet, Sign;

    class Shown
    {
        public MaidPatch Patch;
        public bool IsWet;
        public GameObject Dirt, Wet, Sign;
        // How much of the water is there, from 0 to 1.
        public float There;
    }

    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    readonly List<int> gone = new List<int>();
    readonly MaidFall[] falls = new MaidFall[Crew.Most];
    readonly int[] slipped = new int[Crew.Most];
    MaterialPropertyBlock look;
    // Metres that every body still goes before it splashes again.
    readonly float[] dry = new float[Crew.Most];
    float carefulUntil;

    protected override string Line => "maid floor";
    static Player Mine => Crew.Now.Mine;
    public bool IsFalling(int body) => falls[body].IsOn;

    void Awake() => Now = this;

    void Start()
    {
        look = new MaterialPropertyBlock();
        for (int i = 0; i < Crew.Most; i++) falls[i] = new MaidFall(Crew.Now.Bodies[i]);
        Mixer.Here.Prepare(MaidFall.Sounds);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // Only where it is decided.
    public void Tell() => Changed();

    protected override void Heard(MaidFloorState before)
    {
        if (before == null) State.Slips.CopyTo(slipped, 0);
    }

    protected override void Judge(SlipAsk ask, int body)
    {
        State.Slips[body]++;
        // What breaks when somebody is hit breaks here too. All the rest he keeps.
        Bags.Now.Fumble(body);
        Changed();
    }

    // She tipped him out: he lies there already.
    public void Tipped(int body)
    {
        falls[body].Begin(Vector3.zero, body == Me, true);
        if (body == Me) carefulUntil = Time.time + MaidNumbers.Slips + MaidNumbers.Careful;
    }

    protected override void Update()
    {
        base.Update();
        if (!Decides) foreach (MaidPatch patch in State.Wet) patch.Left -= Time.deltaTime;
        for (int i = 0; i < Crew.Most; i++)
        {
            if (slipped[i] == State.Slips[i]) continue;
            slipped[i] = State.Slips[i];
            if (i != Me && Crew.Now.Bodies[i].gameObject.activeSelf) falls[i].Begin(Crew.Now.Bodies[i].Speed, false, false);
        }
        for (int i = 0; i < Crew.Most; i++) Splash(i);
        if (IsSlipping()) Slip();
    }

    // At the first step in it, and then at every other.
    void Splash(int body)
    {
        Player who = Crew.Now.Bodies[body];
        if (!who.gameObject.activeSelf || !IsInWet(Crew.Now.At(body)))
        {
            dry[body] = 0f;
            return;
        }
        float pace = new Vector2(who.Speed.x, who.Speed.z).magnitude;
        dry[body] -= pace * Time.deltaTime;
        if (dry[body] > 0f || pace < 0.2f) return;
        dry[body] = Stride;
        Mixer.Here.Play("Step water", who.transform.position, Mathf.Lerp(0.3f, 0.75f, pace / 4f)).pitch = UnityEngine.Random.Range(1.15f, 1.35f);
    }

    bool IsInWet(RoomSpot at) => State.Wet.Exists(p => p.At.Room == at.Room && p.Left > Dries / 2f && Mathf.Abs(p.At.At.y - at.At.y) < SameFloor && new Vector2(p.At.At.x - at.At.x, p.At.At.z - at.At.z).magnitude < MaidNumbers.Wide);

    void Slip()
    {
        falls[Me].Begin(Mine.Speed, true, false);
        carefulUntil = Time.time + MaidNumbers.Slips + MaidNumbers.Careful;
        Ask(new SlipAsk());
    }

    // Walking low, slowly or over it with a jump he stays on his feet.
    bool IsSlipping()
    {
        if (!Mine.HasControl || !Mine.Walks || Mine.InAir || Mine.Crouched > 0.5f || Time.time < carefulUntil || Night.Now.IsTurning) return false;
        if (new Vector2(Mine.Speed.x, Mine.Speed.z).magnitude < MaidNumbers.Fastest) return false;
        return IsInWet(Crew.Now.At(Me));
    }

    void LateUpdate()
    {
        foreach (MaidPatch patch in State.Dirt) See(patch, false);
        foreach (MaidPatch patch in State.Wet) See(patch, true);
        gone.Clear();
        foreach ((int id, Shown one) in shown) if (!Draw(one)) gone.Add(id);
        foreach (int id in gone) Remove(id);
        for (int i = 0; i < Crew.Most; i++) falls[i].Step(Time.deltaTime, IsHeld(i));
    }

    // Somebody else has this body.
    static bool IsHeld(int body) => Hunter.Now.Drags(body) || LastBlow.Now.Has(body) || Maid.Now.Has(body) || !Night.Now.IsLoose(body) || Night.Now.State.Phase == NightPhase.Home;

    void See(MaidPatch patch, bool isWet)
    {
        if (!shown.TryGetValue(patch.Id, out Shown one)) shown[patch.Id] = one = new Shown();
        if (!isWet && one.Dirt == null) one.Dirt = Lay(Dirt, patch.At);
        if (isWet && one.Wet == null) (one.Wet = Lay(Wet, patch.At)).transform.localScale = Vector3.one * MaidNumbers.Wide;
        // The host sends new ones every time.
        one.Patch = patch;
        one.IsWet = isWet;
        if (patch.HasSign && one.Sign == null) one.Sign = Lay(Sign, patch.Sign);
    }

    // In its room, because rooms are put elsewhere.
    static GameObject Lay(GameObject model, RoomSpot at)
    {
        Room room = House.Now.Rooms[at.Room];
        GameObject made = Instantiate(model, room.transform);
        made.transform.SetLocalPositionAndRotation(at.At + Vector3.up * High, Quaternion.Euler(0f, at.Turn, 0f));
        House.Mark(made.transform, at.Room);
        foreach (Renderer part in made.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = !room.IsShown;
        return made;
    }

    // False when it is gone.
    bool Draw(Shown one)
    {
        if (!(one.IsWet ? State.Wet : State.Dirt).Exists(p => p.Id == one.Patch.Id)) return false;
        if (one.IsWet) one.There = Mathf.MoveTowards(one.There, 1f, Time.deltaTime / Wipes);
        if (one.Dirt != null) Fill(one.Dirt, 1f, 0.85f * (1f - one.There), one.Patch.Id);
        if (one.Wet != null) Fill(one.Wet, Mathf.Lerp(0.15f, 1f, one.There), Mathf.Clamp01(one.Patch.Left / Dries), one.Patch.Id);
        if (one.Sign != null) one.Sign.transform.localScale = Vector3.one * Mathf.Clamp01(one.Patch.Left / SignGoes);
        return true;
    }

    // The dirt is old and brown. No two of the wet ones are the same.
    void Fill(GameObject film, float grown, float amount, int which)
    {
        look.SetFloat(Grown, grown);
        look.SetFloat(Amount, amount);
        look.SetFloat(Dry, 1f);
        look.SetFloat(Bloody, 1f);
        look.SetFloat(Seed, which * 2.7f % 40f);
        film.GetComponentInChildren<MeshRenderer>().SetPropertyBlock(look);
    }

    void Remove(int id)
    {
        foreach (GameObject part in new[] { shown[id].Dirt, shown[id].Wet, shown[id].Sign }) if (part != null) Destroy(part);
        shown.Remove(id);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
