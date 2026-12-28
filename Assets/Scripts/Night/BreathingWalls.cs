using UnityEngine;

// The breathing corridor: the tapestries swell and sink, all out of one chest, and whoever stands still hears what it belongs to.
public class BreathingWalls : MonoBehaviour
{
    const float Breath = 5.5f, Sinks = 0.55f, Swells = 1.35f, Later = 0.25f, StillFor = 1.5f, Slow = 0.4f, Beat = 1.1f, Grows = 6f;

    public Room Room;
    public Transform[] Tapestries;

    Vector3 before;
    float still, beaten;

    void Update()
    {
        if (!Room.IsShown) return;
        for (int i = 0; i < Tapestries.Length; i++) Tapestries[i].localScale = new Vector3(1f, 1f, Mathf.Lerp(Sinks, Swells, 0.5f + 0.5f * Mathf.Sin((Time.time / Breath) * 2f * Mathf.PI - i * Later)));
        Vector3 me = Crew.Now.Mine.transform.position;
        bool isStill = Mixer.Here.RoomAt(me) == Room && (me - before).magnitude < Slow * Time.deltaTime;
        (before, still) = (me, isStill ? still + Time.deltaTime : 0f);
        // The last day has one heart, see HeartAndBreath.
        if (LastDay.Now.IsUnderway || still < StillFor || Time.time - beaten < Beat) return;
        beaten = Time.time;
        Mixer.Here.Play("Heartbeat", Crew.Now.View.transform.position + Vector3.down * 0.4f, Mathf.Lerp(0.2f, 0.8f, (still - StillFor) / Grows));
    }
}
