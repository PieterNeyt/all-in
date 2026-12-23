using System;
using System.Collections.Generic;
using UnityEngine;

// One place where blood comes. The state is one number, so the network can send it: how far it has come, in percent.
public class Bleeding : MonoBehaviour, IUsable
{
    // Tap: 0 is shut, 1 runs clear, and from there it turns red by itself.
    public enum Kind { Pool, Weep, Drip, Tap }

    const float HalfView = 70f, Highest = 0.25f, Told = 5f;
    static readonly int Grown = Shader.PropertyToID("_Grown"), Dry = Shader.PropertyToID("_Dry"), Bloody = Shader.PropertyToID("_Bloody");
    static readonly List<Bleeding> all = new List<Bleeding>();

    public Kind What;
    public Renderer[] Films;
    // From nothing to all of it, and from then until it is brown.
    public float Seconds = 45f, DrySeconds = 300f;
    // It starts when the scene does.
    public bool IsOnAtStart;
    // Drip: the loose drop, what it lands in, and how long between two.
    public Transform Drop;
    public Bleeding Below;
    public float Between = 2.6f;
    public AudioSource Voice;
    public AudioClip Splash;
    // Off on a computer that only follows the host.
    public bool Decides = true;

    public event Action<Bleeding> Changed;
    public event Action<Bleeding> Asked;

    public int Now { get; private set; }
    public bool IsRunning { get; private set; }

    MaterialPropertyBlock block;
    List<Player> players;
    float wanted, shown, told, dry, untilDrop, fall, falling, deep;
    Vector3 dropRest;

    public string Prompt => What != Kind.Tap ? "" : Now == 0 ? "Open the tap" : "Close the tap";

    void Awake()
    {
        block = new MaterialPropertyBlock();
        if (What == Kind.Drip) dropRest = Drop.localPosition;
        Paint();
    }

    void Start()
    {
        players = new List<Player>(FindObjectsByType<Player>());
        if (IsOnAtStart && Decides) Begin();
        Tune.Button($"Blood/{name}: begin", Begin, this);
        Tune.Button($"Blood/{name}: away", () => Show(0, true), this);
    }

    void OnEnable() => all.Add(this);

    void OnDisable() => all.Remove(this);

    // Only on the computer that decides.
    public void Begin()
    {
        if (What == Kind.Tap) Tell(1);
        IsRunning = true;
    }

    public void Use(Player player)
    {
        if (What != Kind.Tap) return;
        if (!Decides) Asked?.Invoke(this);
        else if (Now == 0) Begin();
        else Stop();
    }

    public void Stop()
    {
        IsRunning = false;
        if (What == Kind.Tap) Tell(0);
    }

    // How it is on the computer that decides. At once: for somebody who has just come in.
    public void Show(int percent, bool atOnce)
    {
        (Now, wanted) = (percent, percent);
        if (percent == 0) dry = 0f;
        if (atOnce) shown = percent;
        Paint();
    }

    void Tell(int percent)
    {
        (Now, wanted, told) = (percent, percent, percent);
        Changed?.Invoke(this);
    }

    void Update()
    {
        float step = 100f / Seconds * Time.deltaTime;
        // Nobody ever sees the wall do it.
        bool mayMove = What != Kind.Weep || !IsSeen();
        if (Decides && IsRunning && mayMove && wanted < 100f)
        {
            wanted = Mathf.Min(100f, wanted + step);
            if (wanted - told >= Told || wanted >= 100f) Tell(Mathf.RoundToInt(wanted));
        }
        float before = shown;
        if (mayMove) shown = What == Kind.Tap && wanted == 0f ? 0f : Mathf.MoveTowards(shown, wanted, Mathf.Max(step * 1.5f, Mathf.Abs(wanted - shown) * Time.deltaTime));
        bool isDrying = shown >= 100f && dry < 1f && What != Kind.Tap;
        if (isDrying) dry = Mathf.Min(1f, dry + Time.deltaTime / DrySeconds);
        if (shown != before || isDrying) Paint();
        if (What == Kind.Drip) Fall(Time.deltaTime);
    }

    void Paint()
    {
        bool isTap = What == Kind.Tap;
        block.SetFloat(Grown, isTap ? (shown > 0f ? 1f : 0f) : shown / 100f);
        block.SetFloat(Dry, dry);
        block.SetFloat(Bloody, isTap ? shown / 100f : 1f);
        foreach (Renderer film in Films)
        {
            film.SetPropertyBlock(block);
            film.enabled = shown > 0f;
        }
        if (What == Kind.Drip) Drop.gameObject.SetActive(shown > 0f);
    }

    bool IsSeen()
    {
        Bounds area = Films[0].bounds;
        // A little in front of the wall, or the wall itself is in the way.
        Vector3 off = transform.forward * 0.12f, aside = transform.right * 0.5f, up = Vector3.up * area.extents.y * 0.9f;
        return players.Exists(p => Sees(p.Eye, area.center + off) || Sees(p.Eye, area.center + off + up + aside) || Sees(p.Eye, area.center + off + up - aside) || Sees(p.Eye, area.center + off - up + aside) || Sees(p.Eye, area.center + off - up - aside));
    }

    static bool Sees(Transform eye, Vector3 point) => Vector3.Angle(eye.forward, point - eye.position) < HalfView
        && (!Physics.Linecast(eye.position, point, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // It swells, lets go, and lands. Every computer lets its own drops fall.
    void Fall(float delta)
    {
        if (shown <= 0f) return;
        if (untilDrop > 0f)
        {
            untilDrop -= delta;
            Drop.localScale = Vector3.one * Mathf.SmoothStep(1f, 0f, untilDrop / Between);
            if (untilDrop > 0f) return;
            (fall, falling) = (0f, 0f);
            deep = Physics.Raycast(Drop.position, Vector3.down, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 12f;
        }
        falling += 9.81f * delta;
        fall += falling * delta;
        Drop.position = Drop.parent.TransformPoint(dropRest) + Vector3.down * fall;
        if (fall < deep) return;
        if (Voice != null && Splash != null)
        {
            Voice.transform.position = Drop.position;
            Voice.pitch = UnityEngine.Random.Range(0.85f, 1.2f);
            Voice.PlayOneShot(Splash);
        }
        if (Below != null && Below.Decides) Below.IsRunning = true;
        Drop.localPosition = dropRest;
        Drop.localScale = Vector3.zero;
        untilDrop = Between * UnityEngine.Random.Range(0.7f, 1.4f);
    }

    // Whoever stands here gets it on the soles.
    public static bool IsWet(Vector3 place)
    {
        foreach (Bleeding one in all)
            if (one.What == Kind.Pool && one.shown > 0f && one.dry < 0.4f && one.Holds(place)) return true;
        return false;
    }

    // Roughly the shape: an ellipse per quarter, from the first drop to the end of the mesh.
    bool Holds(Vector3 place)
    {
        Vector3 at = Films[0].transform.InverseTransformPoint(place);
        if (Mathf.Abs(at.y) > Highest) return false;
        Bounds area = Films[0].localBounds;
        float wide = at.x > 0f ? area.max.x : -area.min.x, far = at.z > 0f ? area.max.z : -area.min.z;
        return wide > 0f && far > 0f && new Vector2(at.x / wide, at.z / far).magnitude < shown / 100f * 0.8f;
    }
}
