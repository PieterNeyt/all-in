using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Somebody walks through the castle and puts out the lights. After a minute he has found a window.
public class MenuWindows : MonoBehaviour
{
    const int MostDark = 4;
    const float HostAfter = 60f, HostStays = 45f;

    // Dark glass that hides a lit window.
    public Renderer[] Covers;
    public Renderer HostCover, Host;

    void Awake()
    {
        foreach (Renderer cover in Covers) cover.enabled = false;
        // Whoever drove home took him along.
        HostCover.enabled = Endings.Last == Ending.Home;
        Host.enabled = false;
    }

    IEnumerator Start()
    {
        if (Endings.Last != Ending.Home) StartCoroutine(Visit());
        var dark = new Queue<Renderer>();
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(5f, 12f));
            Renderer next = Covers[Random.Range(0, Covers.Length)];
            if (dark.Contains(next)) continue;
            yield return PutOut(next);
            dark.Enqueue(next);
            if (dark.Count > MostDark) dark.Dequeue().enabled = false;
        }
    }

    IEnumerator Visit()
    {
        while (true)
        {
            yield return new WaitForSeconds(HostAfter);
            yield return PutOut(HostCover);
            yield return new WaitForSeconds(4f);
            // The light goes on again, and now somebody stands in it.
            Host.enabled = true;
            HostCover.enabled = false;
            yield return new WaitForSeconds(HostStays);
            HostCover.enabled = true;
            Host.enabled = false;
            yield return new WaitForSeconds(6f);
            HostCover.enabled = false;
        }
    }

    // A flame that struggles for a moment.
    static IEnumerator PutOut(Renderer cover)
    {
        foreach (float wait in new[] { 0.07f, 0.16f, 0.05f, 0.3f })
        {
            cover.enabled = !cover.enabled;
            yield return new WaitForSeconds(wait);
        }
        cover.enabled = true;
    }

    // Everything out, floor by floor. Nobody lives here.
    public IEnumerator AllOut()
    {
        StopAllCoroutines();
        Host.enabled = false;
        for (int i = 0; i < Covers.Length; i++)
        {
            Covers[i].enabled = true;
            if (i % 3 == 0) yield return new WaitForSeconds(0.04f);
        }
        HostCover.enabled = true;
        yield return new WaitForSeconds(0.35f);
    }
}
