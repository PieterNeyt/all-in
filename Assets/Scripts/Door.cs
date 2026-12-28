using System;
using System.Collections.Generic;
using UnityEngine;

// A door between two rooms, with one or two leaves. Origin on the floor in the middle, the way through is along z.
public class Door : MonoBehaviour, IUsable
{
    // Everything another computer has to know.
    [Serializable]
    public struct State
    {
        public bool IsOpen, IsLocked;
        // Opened from the back, so the leaves go to the front (+z).
        public bool IsToFront;
    }

    public const float SlamTime = 0.2f, ThrowTime = 0.45f;
    const float Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
    // Between a body and a leaf that opens and one that shuts, and degrees per second when it was held back.
    const float Close = -0.02f, Free = 0.08f, Returns = 200f, HunterWide = 0.4f;
    // Whoever walks against a leaf slides along it to the middle. Stuck for so long within so little, he goes past it: nobody stays behind in a doorway.
    const float Guides = 1.4f, Patience = 0.45f, Little = 0.3f, Fastest = 8f;
    static readonly Collider[] found = new Collider[64];

    // Each with its hinge as origin; a solid box sits on the leaf.
    public Transform[] Leaves;
    // The second half of every leaf, hung on its back; empty for leaves in one piece.
    public Transform[] Folds = new Transform[0];
    public float Widest = 84f;
    // Seconds from shut to wide open.
    public float SwingTime = 2.4f;
    // The arch is in the way on one side: these leaves only go to the back (-z).
    public bool IsOneWay;
    // Wide and high.
    public Vector2 Opening = new Vector2(1.9f, 2.9f);
    // Seconds without anybody near before it falls shut; 0 for never.
    public float ShutsAfter = 6f;
    public State Now;
    public AudioSource Voice;
    public AudioClip[] Creaks;
    public AudioClip Thud, Rattle;
    // Off on a computer that only follows the host: there Use asks, and Show brings the answer.
    public bool Decides = true;
    // What it says to whoever pulls at it while it is locked.
    public string Answer = "Locked.";

    public event Action<Door> Changed;
    public event Action<Door, Player> Asked;
    public event Action<Door> AskedMore;

    readonly HashSet<CharacterController> passing = new HashSet<CharacterController>();
    Quaternion[] rests;
    // For every leaf in degrees: where it is, and where it would be if nobody stood in the way.
    float[] turned, wanted;
    LeafRules[] rules;
    // Whoever plays here: where the leaves left him, how long he is stuck and where, and the leaf he slides along.
    Vector3? left;
    Vector3 stood;
    float pressed;
    int guide = -1;
    Collider[] solids;
    float swung, ajar, alone, untilLook, tried = float.NegativeInfinity;
    bool isSlammed, isThrown;

    // Also not a crack: nothing can be seen through it.
    public bool IsShut => !Now.IsOpen && swung <= 0f && ajar <= 0f && Array.TrueForAll(turned, t => t <= 0f);
    // Where the hunter walks in this room.
    [NonSerialized] public Vector3? Hunter;
    // From 0 for shut to 1 for wide open.
    public float Swung => swung;

    public string Prompt => Now.IsLocked && Time.time - tried < 2.5f ? Prompts.No(Answer) : Now.IsOpen ? "Close" + Chained + Also : Waits != "" ? Prompts.No(Waits) : Opens + Also;
    // Why nobody fits through while it is open.
    [NonSerialized] public string Chained = "";
    // What opening it does.
    [NonSerialized] public string Opens = "Open";
    // What whoever holds something for it can do with it when the key stays down, see DoorThings.
    public string More { get; set; } = "";
    string Also => More == "" ? "" : $"      {Prompts.Key(Do.Use)} hold: {More}";
    // Why it does not open yet, although it is not locked.
    [NonSerialized] public string Waits = "";

    void Awake()
    {
        rests = Array.ConvertAll(Leaves, l => l.localRotation);
        (turned, wanted) = (new float[Leaves.Length], new float[Leaves.Length]);
        rules = Array.ConvertAll(Leaves, l => new LeafRules { Length = Reach(l) });
        for (int i = 0; i < Folds.Length; i++) rules[i] = new LeafRules { Length = Mathf.Abs(Folds[i].localPosition.x) + Reach(Folds[i]), Folds = true };
        solids = GetComponentsInChildren<Collider>();
        solids = Array.FindAll(solids, s => Array.Exists(Leaves, l => s.transform.IsChildOf(l)));
        swung = Now.IsOpen ? 1f : 0f;
        Pose();
    }

    static float Reach(Transform leaf)
    {
        var box = leaf.GetComponentInChildren<BoxCollider>();
        return Mathf.Abs(box.center.x) + box.size.x / 2f;
    }

    public void Use(Player player)
    {
        if (Now.IsLocked && !Now.IsOpen) Try();
        else if (!Decides) Asked?.Invoke(this, player);
        else if (Now.IsOpen) Shut();
        else Open(player.transform.position);
    }

    public void UseMore(Player player) => AskedMore?.Invoke(this);

    // The leaves swing away from whoever opens. A locked door only rattles.
    public bool Open(Vector3 from)
    {
        if (Now.IsOpen) return true;
        if (Now.IsLocked)
        {
            Try();
            return false;
        }
        Change(new State { IsOpen = true, IsToFront = !IsOneWay && (swung > 0f ? Now.IsToFront : transform.InverseTransformPoint(from).z < 0f) });
        return true;
    }

    // Not while somebody stands in it.
    public bool Shut()
    {
        if (!Now.IsOpen) return true;
        if (IsSomebodyIn()) return false;
        State next = Now;
        next.IsOpen = false;
        Change(next);
        return true;
    }

    // Thrown shut. Whoever does it brings the sound.
    public bool Slam()
    {
        if (!Now.IsOpen || IsSomebodyIn()) return false;
        Hurry();
        return Shut();
    }

    // Only how fast it goes, for a computer that gets told that it shuts.
    public void Hurry() => isSlammed = true;

    // The hunter opened it, and he does not wait for the hinges.
    public void Throw() => isThrown = Now.IsOpen;

    // An open door can be locked as well: then it stays shut as soon as it is shut.
    public void Lock(bool isLocked)
    {
        State next = Now;
        next.IsLocked = isLocked;
        Change(next);
    }

    // Somebody pulls at a locked door.
    public void Try()
    {
        if (Time.time - tried < 1f) return;
        tried = Time.time;
        Say(Rattle);
    }

    void Change(State next)
    {
        Show(next);
        Changed?.Invoke(this);
    }

    // The state as the host sent it. At once for somebody who joins later.
    public void Show(State next, bool atOnce = false)
    {
        bool isMoving = next.IsOpen != Now.IsOpen;
        Now = next;
        isSlammed &= !next.IsOpen;
        isThrown &= next.IsOpen;
        (alone, untilLook) = (0f, 0f);
        if (atOnce)
        {
            swung = next.IsOpen ? 1f : 0f;
            Pose();
        }
        else if (isMoving && !isSlammed) Say(Creaks[UnityEngine.Random.Range(0, Creaks.Length)]);
    }

    void Update()
    {
        if (IsShut && passing.Count == 0)
        {
            if (Time.time - tried < Trying + 0.1f) Pose();
            return;
        }
        LetPass();
        if (Decides && !Now.IsOpen && swung > 0f && IsSomebodyIn())
        {
            State back = Now;
            back.IsOpen = true;
            Change(back);
        }
        if (Decides && Now.IsOpen && ShutsAfter > 0f)
        {
            alone = passing.Count == 0 ? alone + Time.deltaTime : 0f;
            if (alone > ShutsAfter) Shut();
        }
        // An old hinge sticks and slips.
        float pace = 0.35f + 1.3f * Mathf.PerlinNoise(Time.time * 3f, transform.position.x);
        swung = Mathf.MoveTowards(swung, Now.IsOpen ? 1f : 0f, isSlammed ? Time.deltaTime / SlamTime : isThrown ? Time.deltaTime / ThrowTime : Time.deltaTime / SwingTime * pace);
        bool wasShut = IsShut;
        for (int i = 0; i < Leaves.Length; i++) Turn(i);
        LetWalk();
        if (!IsShut) return;
        if (!wasShut && !isSlammed) Say(Thud);
        isSlammed = false;
        foreach (CharacterController person in passing) Touch(person, true);
        passing.Clear();
        left = null;
    }

    // What moves would catch people, so near a door Unity leaves them alone and Clear keeps them out of the leaves.
    void LetPass()
    {
        untilLook -= Time.deltaTime;
        if (untilLook > 0f) return;
        untilLook = LookEvery;
        passing.RemoveWhere(p => p == null);
        var gone = new List<CharacterController>(passing);
        int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, Near, found);
        for (int i = 0; i < count; i++)
            if (found[i] is CharacterController person)
            {
                gone.Remove(person);
                passing.Add(person);
                Touch(person, false);
            }
        foreach (CharacterController person in gone)
        {
            Touch(person, true);
            passing.Remove(person);
        }
    }

    void Touch(CharacterController person, bool isSolid)
    {
        if (person == null) return;
        foreach (Collider solid in solids) Physics.IgnoreCollision(solid, person, !isSolid);
    }

    // On the threshold, or where the leaves come past.
    public bool IsSomebodyIn()
    {
        Vector3 middle = transform.TransformPoint(0f, Opening.y / 2f, (Now.IsToFront ? 0.5f : -0.5f) * (Deep - 0.35f));
        int count = Physics.OverlapBoxNonAlloc(middle, new Vector3(Opening.x / 2f, Opening.y / 2f, (Deep + 0.35f) / 2f), found, transform.rotation);
        for (int i = 0; i < count; i++)
            if (found[i] is CharacterController) return true;
        return false;
    }

    // A crack, in degrees, without being open for anybody.
    public void Ease(float degrees)
    {
        if (degrees > 0f == ajar <= 0f) Say(degrees > 0f ? Creaks[UnityEngine.Random.Range(0, Creaks.Length)] : Thud);
        ajar = degrees;
        for (int i = 0; i < Leaves.Length; i++) Hang(i);
    }

    // At once where it belongs.
    void Pose()
    {
        for (int i = 0; i < Leaves.Length; i++)
        {
            turned[i] = wanted[i] = Open(i);
            Hang(i);
        }
    }

    // The second leaf comes a moment later.
    float Open(int leaf) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swung * 1.15f - leaf * 0.15f)) * Widest;

    void Turn(int leaf)
    {
        float open = Open(leaf), next = Mathf.MoveTowards(turned[leaf], open, Mathf.Abs(open - wanted[leaf]) + Returns * Time.deltaTime);
        wanted[leaf] = open;
        foreach (CharacterController person in passing)
            if (person != null && person.enabled && !(pressed > Patience && IsMine(person, out _))) next = Clear(leaf, next, person.transform.position, person.radius + (Now.IsOpen ? Close : Free));
        if (Hunter is Vector3 him && swung >= 1f) next = Clear(leaf, next, him, HunterWide);
        if (next == turned[leaf]) return;
        turned[leaf] = next;
        Hang(leaf);
    }

    void Hang(int leaf)
    {
        float shaking = Mathf.Clamp01(1f - (Time.time - tried) / Trying), open = Mathf.Max(turned[leaf], ajar) + Mathf.Sin(Time.time * 70f) * 0.7f * shaking;
        Leaves[leaf].localRotation = rests[leaf] * Quaternion.Euler(0f, SideOf(leaf) * (Now.IsToFront ? open : -open), 0f);
        // The pins are on the back, so to the front it stays in one piece.
        if (Folds.Length > 0) Folds[leaf].localRotation = Quaternion.Euler(0f, Now.IsToFront ? 0f : SideOf(leaf) * (turned[leaf] + rules[leaf].Fold(turned[leaf])), 0f);
    }

    float SideOf(int leaf) => Mathf.Sign(transform.InverseTransformPoint(Leaves[leaf].position).x);

    // As LeafRules sees it.
    Vector2 Beside(int leaf, Vector3 place)
    {
        Vector3 to = transform.InverseTransformPoint(place) - transform.InverseTransformPoint(Leaves[leaf].position);
        return new Vector2(-SideOf(leaf) * to.x, Now.IsToFront ? to.z : -to.z);
    }

    // A leaf waits for whoever stands in its way. Wide open it falls back before somebody who walks against it.
    float Clear(int leaf, float next, Vector3 place, float room)
    {
        Vector2 at = Beside(leaf, place);
        if (at.magnitude > rules[leaf].Length + 1f) return next;
        if (Now.IsOpen && swung >= 1f)
        {
            float back = rules[leaf].GiveWay(at, turned[leaf], room);
            if (back < turned[leaf]) return Mathf.Min(next, back);
        }
        return rules[leaf].Wait(at, turned[leaf], next, room);
    }

    static bool IsMine(CharacterController person, out Player player) => person.TryGetComponent(out player) && player.Walks;

    // Only whoever plays here: his own steps do not go through a leaf. Somebody who stands still is never moved.
    void LetWalk()
    {
        Player mine = null;
        CharacterController body = null;
        foreach (CharacterController person in passing)
            if (person != null && person.enabled && IsMine(person, out mine))
            {
                body = person;
                break;
            }
        if (body == null)
        {
            (left, pressed, guide) = (null, 0f, -1);
            return;
        }
        Vector3 own = body.transform.position - (left ?? body.transform.position);
        own.y = 0f;
        float far = Mathf.Min(own.magnitude, Fastest * Time.deltaTime);
        bool isTight = false, isPast = pressed > Patience;
        for (int i = 0; i < Leaves.Length; i++)
        {
            Vector2 at = Beside(i, body.transform.position);
            if (rules[i].Gap(at, turned[i], body.radius + Free) >= 0f) continue;
            isTight = true;
            if (isPast || far < 0.001f) continue;
            Vector2 step = Vector2.ClampMagnitude(rules[i].Step(at, turned[i], body.radius + (Now.IsOpen && turned[i] > 0f ? Close : Free)), 1.5f * far);
            Vector3 way = transform.InverseTransformDirection(own);
            float ahead = Now.IsToFront ? way.z : -way.z;
            if (Now.IsOpen && at.x > 0f && ahead * at.y < 0f && Mathf.Abs(ahead) > 0.3f * own.magnitude)
            {
                if (guide < 0 || turned[guide] > 30f) guide = i;
                if (guide == i) step.x += Guides * Time.deltaTime;
            }
            if (step != Vector2.zero) mine.StepAside(transform.TransformDirection(-SideOf(i) * step.x, 0f, Now.IsToFront ? step.y : -step.y));
        }
        left = body.transform.position;
        if (!isTight) guide = -1;
        if (!Now.IsOpen || !isTight || far < 0.001f || !isPast && (left.Value - stood).magnitude > Little) (pressed, stood) = (0f, left.Value);
        else pressed += Time.deltaTime;
    }

    // What of a leaf comes furthest into the room, for whoever has to walk around it.
    public Vector3 EndOf(int leaf) => Leaves[leaf].TransformPoint(-SideOf(leaf) * rules[leaf].Length * (Folds.Length > 0 ? 0.5f : 1f), 0f, 0f);

    void Say(AudioClip clip)
    {
        Voice.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
        Voice.PlayOneShot(clip);
    }
}
