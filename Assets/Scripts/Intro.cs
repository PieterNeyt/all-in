using System.Collections;
using System.Linq;
using UnityEngine;

// The drive to the castle with whoever plays in the van, while the castle loads behind it. The first time whole; whoever saw it before can skip it, together with the others.
public class Intro : MonoBehaviour
{
    public const string Scene = "Start";
    // Just before the doors are shut. And how fast the sound goes with them.
    const float LastPicture = Plan.DoorsShut - 0.35f, FadeTime = 0.45f;

    public Opening Film;

    bool isSkipped;

    // Whoever plays alone is the big one, see Crew.
    static int[] Playing => Session.IsTogether ? NetPlayer.Everybody.Select(p => (int)p.Who).ToArray() : new[] { (int)Speaker.Driver };

    void Awake()
    {
        Film.Take(Playing);
        Film.Last = LastPicture;
    }

    IEnumerator Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yield return Passage.Through;
        Film.Play();
        SkipVote.Now.Begin(SkipVote.Drive);
        Session.Prepare(NightSave.Scene);
        while (!isSkipped && !SkipVote.Now.IsSkipped && Film.At < LastPicture) yield return null;
        SkipVote.Now.End();
        // The van drives on until the castle is there.
        Session.Go(NightSave.Scene);
        while (!Passage.IsShut) yield return null;
        for (float t = 0f; ; t += Time.unscaledDeltaTime / FadeTime)
        {
            Film.Loudness = 1f - t;
            yield return null;
        }
    }

    // For a trial: does not ask anybody.
    public void Skip() => isSkipped = true;
}
