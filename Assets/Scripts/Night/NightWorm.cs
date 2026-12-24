using System.Linq;
using UnityEngine;

// The end of the stare, by NightStare: he goes through the gap between the planks. After DemonLook, because it poses him last.
[DefaultExecutionOrder(46)]
public class NightWorm : MonoBehaviour
{
    // Seventeen metres away, and still to be heard.
    const float Loud = 1.6f;

    public NightStare Stare;

    DemonWorm worm;
    int next;

    void Start()
    {
        worm = new DemonWorm(Stare.Him);
        Mixer.Here.Prepare(DemonWorm.Sounds.Select(s => s.name).Distinct().ToArray());
    }

    void LateUpdate()
    {
        if (!Stare.IsWorming)
        {
            if (next > 0) worm.Leave();
            next = 0;
            return;
        }
        float t = Stare.Since - StareRules.Stops;
        worm.Show(Stare.Planks, t, Crew.Now.View.transform.position);
        for (; next < DemonWorm.Sounds.Length && t >= DemonWorm.Sounds[next].at; next++) Mixer.Here.Play(DemonWorm.Sounds[next].name, Stare.Planks.position + Vector3.up, DemonWorm.Sounds[next].loud * Loud);
    }
}
