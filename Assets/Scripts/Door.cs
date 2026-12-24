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

    public const float SlamTime = 0.2f;
    const float Trying = 0.35f, Near = 2.5f, LookEvery = 0.1f, Deep = 1f;
    static readonly Collider[] found = new Collider[64];

    // Each with its hinge as origin; a solid box sits on the leaf.
    public Transform[] Leaves;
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

    readonly HashSet<CharacterController> passing = new HashSet<CharacterController>();
    Quaternion[] rests;
    Collider[] solids;
    float swung, alone, untilLook, tried = float.NegativeInfinity;
    bool isSlammed;

    // Also not a crack: nothing can be seen through it.
    public bool IsShut => !Now.IsOpen && swung <= 0f;
    // From 0 for shut to 1 for wide open.
    public float Swung => swung;

    public string Prompt => Time.time - tried < 2.5f ? Prompts.No(Answer) : Now.IsOpen ? "Close" + Chained : Waits != "" ? Prompts.No(Waits) : "Open";
    // Why nobody fits through while it is open.
    [NonSerialized] public string Chained = "";
    // Why it does not open yet, although it is not locked.
    [NonSerialized] public string Waits = "";

    void Awake()
    {
        rests = Array.ConvertAll(Leaves, l => l.localRotation);
        solids = GetComponentsInChildren<Collider>();
        solids = Array.FindAll(solids, s => Array.Exists(Leaves, l => s.transform.IsChildOf(l)));
        swung = Now.IsOpen ? 1f : 0f;
        Pose();
    }

    public void Use(Player player)
    {
        if (Now.IsLocked && !Now.IsOpen) Try();
        else if (!Decides) Asked?.Invoke(this, player);
        else if (Now.IsOpen) Shut();
        else Open(player.transform.position);
    }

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
        float before = swung;
        // An old hinge sticks and slips.
        float pace = 0.35f + 1.3f * Mathf.PerlinNoise(Time.time * 3f, transform.position.x);
        swung = Mathf.MoveTowards(swung, Now.IsOpen ? 1f : 0f, isSlammed ? Time.deltaTime / SlamTime : Time.deltaTime / SwingTime * pace);
        if (swung != before) Pose();
        if (!IsShut) return;
        if (before > 0f && !isSlammed) Say(Thud);
        isSlammed = false;
        foreach (CharacterController person in passing) Touch(person, true);
        passing.Clear();
    }

    // A leaf that moves would catch people, so whoever is near walks through it until it is shut.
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

    void Pose()
    {
        float shaking = Mathf.Clamp01(1f - (Time.time - tried) / Trying);
        for (int i = 0; i < Leaves.Length; i++)
        {
            // The second leaf comes a moment later.
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swung * 1.15f - i * 0.15f)) * Widest + Mathf.Sin(Time.time * 70f) * 0.7f * shaking;
            float side = Mathf.Sign(transform.InverseTransformPoint(Leaves[i].position).x);
            Leaves[i].localRotation = rests[i] * Quaternion.Euler(0f, side * (Now.IsToFront ? open : -open), 0f);
        }
    }

    void Say(AudioClip clip)
    {
        Voice.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
        Voice.PlayOneShot(clip);
    }
}
