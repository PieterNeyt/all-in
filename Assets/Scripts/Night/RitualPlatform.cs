using UnityEngine;

// The round floor in the witch room. It goes up while somebody comes back and down again after that, with whoever stands on it.
public class RitualPlatform : MonoBehaviour
{
    // In metres and seconds. Wide is how far from the middle something still lies on it.
    public const float High = 0.6f;
    const float Sinks = 3f, Wide = 1.55f;

    // How far it is up now, in metres.
    public float Lift { get; private set; }

    Vector3 rest;

    void Awake() => rest = transform.localPosition;

    void Update()
    {
        RitualState now = Ritual.Now.State;
        float to = now.Plays ? Mathf.Max(Lift, High * FilmTrack.Rise(now.Since, RitualSceneBeats.Lifts, RitualSceneBeats.Up - RitualSceneBeats.Lifts)) : Mathf.MoveTowards(Lift, 0f, High / Sinks * Time.deltaTime), step = to - Lift;
        if (step == 0f) return;
        if (step < 0f && Lift == High) Mixer.Here.Play("Ritual lift", transform.position, 0.6f).pitch = 0.6f;
        Player mine = Crew.Now.Mine;
        bool isOn = House.Now.Here == NightRing.Ritual && Carries(mine);
        Lift = to;
        transform.localPosition = rest + Vector3.up * Lift;
        // Both in the same step, so that he is never in it and never above it.
        if (isOn) mine.transform.position += Vector3.up * step;
        Physics.SyncTransforms();
    }

    bool Carries(Player who)
    {
        float round = who.Physique.Radius * 0.9f;
        return Physics.SphereCast(who.transform.position + Vector3.up * (round + 0.2f), round, Vector3.down, out RaycastHit hit, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(transform);
    }

    static bool IsOnIt(RoomSpot at)
    {
        if (at.Room != NightRing.Ritual) return false;
        Vector3 off = at.At - Ritual.Now.Middle.At;
        return off.y > -0.1f && new Vector2(off.x, off.z).magnitude < Wide;
    }

    // What lies on it goes along, and is always written down as it lies when it is down.
    public float LiftAt(RoomSpot at) => Lift > 0f && IsOnIt(at) ? Lift : 0f;
    public RoomSpot Lowered(RoomSpot at)
    {
        if (Lift > 0f && IsOnIt(at)) at.At.y = Mathf.Max(at.At.y - Lift, Ritual.Now.Middle.At.y);
        return at;
    }
}
