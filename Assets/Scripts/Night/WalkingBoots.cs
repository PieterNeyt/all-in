using UnityEngine;

// The boot corridor: you saw where they stood, you walk on, you look back, and a pair stands in the middle and looks at you. Everybody sees his own.
public class WalkingBoots : MonoBehaviour
{
    const float SeenFrom = 6f, Steps = 1.3f, Closest = 1.4f, Rests = 9f, Quiet = 0.25f;

    public Room Room;
    public Transform[] Pairs;

    Vector3[] places;
    Quaternion[] turns;
    bool[] isSeen;
    float movedAt;

    void Awake()
    {
        places = System.Array.ConvertAll(Pairs, p => p.localPosition);
        turns = System.Array.ConvertAll(Pairs, p => p.localRotation);
        isSeen = new bool[Pairs.Length];
    }

    void Update()
    {
        if (!Room.IsShown)
        {
            for (int i = 0; i < Pairs.Length; i++) if (isSeen[i]) (Pairs[i].localPosition, Pairs[i].localRotation, isSeen[i]) = (places[i], turns[i], false);
            return;
        }
        Transform view = Crew.Now.View.transform;
        for (int i = 0; i < Pairs.Length; i++)
        {
            Vector3 way = Vector3.ProjectOnPlane(Pairs[i].position - view.position, Vector3.up);
            float ahead = Vector3.Dot(way.normalized, Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized);
            if (ahead > 0.7f && way.magnitude < SeenFrom) isSeen[i] = true;
            // Only behind you, and never so near that you would trip over them.
            if (!isSeen[i] || ahead > -0.4f || way.magnitude < Closest + Steps || Time.time - movedAt < Rests) continue;
            movedAt = Time.time;
            Vector3 to = Pairs[i].position - way.normalized * Steps;
            Pairs[i].SetPositionAndRotation(new Vector3(to.x, Pairs[i].position.y, to.z), Quaternion.LookRotation(-way));
            Mixer.Here.Play("Shoe pat", Pairs[i].position, Quiet);
            return;
        }
    }
}
