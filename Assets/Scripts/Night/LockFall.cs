using UnityEngine;

// What a lock was made of comes down when it gives way: first the two halves that were burnt or broken apart, then the rest. Worked out from the time alone, so it is the same on every computer.
public class LockFall
{
    const float Falls = 9.81f, Lies = 3f, Sinks = 0.6f, Deep = 0.12f, Next = 0.05f, Ahead = 0.3f, Thick = 0.02f;
    // Of the two halves: how fast they jump up and to their side.
    const float Up = 1.3f, Aside = 0.7f;

    readonly Transform[] pieces;
    readonly Vector3[] homes, from;
    readonly Quaternion[] rests, turns;
    readonly Transform home;
    float since = float.PositiveInfinity;

    public LockFall(Transform home)
    {
        this.home = home;
        int count = home.childCount;
        (pieces, homes, from, rests, turns) = (new Transform[count], new Vector3[count], new Vector3[count], new Quaternion[count], new Quaternion[count]);
        for (int i = 0; i < count; i++)
        {
            pieces[i] = home.GetChild(i);
            (homes[i], rests[i]) = (pieces[i].localPosition, pieces[i].localRotation);
        }
    }

    // How one of the two halves is turned on top of how it hangs.
    public void Bend(int half, Quaternion turn) => pieces[half].localRotation = rests[half] * turn;
    public Transform Half(int half) => pieces[half];

    // Out of the lock, which is gone at once.
    public void Begin(Transform door)
    {
        since = 0f;
        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i].SetParent(door, true);
            (from[i], turns[i]) = (pieces[i].localPosition, pieces[i].localRotation);
        }
    }

    public void Step(float delta)
    {
        if (float.IsPositiveInfinity(since)) return;
        since += delta;
        if (since > Lies + Sinks)
        {
            since = float.PositiveInfinity;
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].SetParent(home, false);
                pieces[i].SetLocalPositionAndRotation(homes[i], rests[i]);
            }
            return;
        }
        for (int i = 0; i < pieces.Length; i++) Put(i);
    }

    void Put(int i)
    {
        bool isHalf = i < 2;
        float floor = Thick * (i + 1), up = isHalf ? Up : 0f, lands = (up + Mathf.Sqrt(up * up + 2f * Falls * (from[i].y - floor))) / Falls;
        float gone = Mathf.Max(0f, since - (isHalf ? 0f : Next * i)), t = Mathf.Min(gone, lands), after = gone - lands;
        Vector3 at = from[i] + new Vector3(isHalf ? (i == 0 ? -Aside : Aside) * t : 0f, up * t - Falls / 2f * t * t, Ahead * t);
        if (after > 0f) at.y += 0.04f * Mathf.Abs(Mathf.Sin(after * 11f)) * Mathf.Exp(-after * 6f);
        at.y -= Deep * Mathf.SmoothStep(0f, 1f, (since - Lies) / Sinks);
        // The top goes over to whoever stands before it, and it ends flat.
        pieces[i].SetLocalPositionAndRotation(at, Quaternion.Slerp(turns[i], Quaternion.Euler(90f, 0f, 0f) * turns[i], Mathf.Pow(t / lands, 1.5f)));
    }
}
