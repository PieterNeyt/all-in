using System.Linq;
using UnityEngine;

// A friend in the scene to try the trip: walks about, stands still, looks at you and talks.
public class TripWanderer : MonoBehaviour
{
    const float Pace = 1.1f, Round = 0.3f, Tall = 1.6f, Furthest = 3.5f, TurnsPerSecond = 200f;

    public Gait Gait;
    public Voice Voice;
    public Transform Viewer;

    int[] lines;
    Vector3 goal;
    float waits, silent;

    // From 0 to 1, as the voice of a real friend.
    public float Loudness => Voice.Source.isPlaying ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.time * 7f) * Mathf.Sin(Time.time * 3.1f)) : 0f;

    void Start()
    {
        lines = Enumerable.Range(0, Lines.All.Length).Where(i => Lines.All[i].Who == Voice.Who).ToArray();
        (goal, silent) = (transform.position, Random.Range(0.5f, 3f));
        Gait.HasLook = true;
    }

    void Update()
    {
        Gait.LookAt = Viewer.position;
        Vector3 way = goal - transform.position;
        if (way.magnitude > 0.05f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), TurnsPerSecond * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, goal, Pace * Time.deltaTime);
        }
        else if ((waits -= Time.deltaTime) <= 0f) Choose();
        if (Voice.Source.isPlaying || (silent -= Time.deltaTime) > 0f) return;
        silent = Random.Range(1f, 4f);
        Voice.Say(Lines.All[lines[Random.Range(0, lines.Length)]], 0, 1f);
    }

    // Only where nothing stands in between.
    void Choose()
    {
        Vector3 way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward, low = transform.position + Vector3.up * (Round + 0.15f);
        float far = Random.Range(1f, Furthest);
        if (Physics.CapsuleCast(low, low + Vector3.up * (Tall - 2f * Round), Round, way, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
        (goal, waits) = (transform.position + way * far, Random.Range(1.5f, 5f));
    }
}
