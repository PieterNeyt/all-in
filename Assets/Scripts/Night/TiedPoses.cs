using System.Linq;
using UnityEngine;

// Everybody who is tied lies on their back. After Gait and Voice, that let them stand.
[DefaultExecutionOrder(32)]
public class TiedPoses : MonoBehaviour
{
    public NightTied Tied;
    // By number of the body.
    public Walker[] Walkers;

    const float Begins = 4f, Bends = 2.5f, LooksAt = 45f;

    readonly float[] wriggles = new float[Crew.Most];
    readonly Face[] faces = new Face[Crew.Most];
    // Of whoever unties somebody: how far he is down at it, and which knot.
    readonly float[] bends = new float[Crew.Most];
    readonly Transform[] knots = new Transform[Crew.Most];
    Transform[][] places;

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) faces[i] = Walkers[i].GetComponent<Face>();
        places = Tied.Ropes.Select(r => r.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Knot ")).ToArray()).ToArray();
    }

    void LateUpdate()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!Crew.Now.Bodies[i].gameObject.activeSelf)
            {
                bends[i] = 0f;
                continue;
            }
            if (!Night.Now.IsTied(i))
            {
                // Nobody sees his own body bend, his eyes stay where they are.
                if (i != Crew.Now.Me) Help(i);
                continue;
            }
            bends[i] = 0f;
            TiedBody.Lie(Walkers[i], Tied.Heads[i], Crew.Now.Bodies[i].EyeHeight);
            // Whoever is tied and still tries to walk.
            wriggles[i] = Mathf.MoveTowards(wriggles[i], Mathf.Clamp01(Crew.Now.StateOf(i).Wish.magnitude), Time.deltaTime * Begins);
            Seen.Wriggle(Walkers[i], wriggles[i], Time.time);
            Seen.Face(Walkers[i], faces[i], Crew.Now.Bodies[i].Eye.rotation);
        }
    }

    void Help(int body)
    {
        Player who = Crew.Now.Bodies[body];
        int friend = who.Works ? LooksAtRopes(who) : -1;
        if (friend >= 0 && bends[body] == 0f) knots[body] = Untying.Nearest(places[friend], Tied.Ropes[friend].transform.position, Enumerable.Range(0, Crew.Most).Where(i => i != friend && Night.Now.IsTied(i)).Select(i => Tied.Ropes[i].transform.position).ToArray(), who.transform.position);
        bends[body] = Mathf.MoveTowards(bends[body], friend >= 0 ? 1f : 0f, Time.deltaTime * Bends);
        if (bends[body] > 0f) Untying.Pose(Walkers[body], knots[body], bends[body], Time.time);
    }

    // Over the network comes only that he keeps the key down, and where he looks.
    int LooksAtRopes(Player who)
    {
        int found = -1;
        float least = LooksAt;
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!Night.Now.IsTied(i) || places[i].Length == 0) continue;
            Vector3 eye = who.Eye.position, middle = Tied.Ropes[i].transform.position;
            float off = Vector3.Angle(who.Eye.forward, middle - eye);
            if ((middle - eye).magnitude < Player.HandsReach && off < least) (found, least) = (i, off);
        }
        return found;
    }
}
