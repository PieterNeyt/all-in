using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The time of the night, seen and heard and never on the screen: the great clock on the landing, its strokes everywhere, and the lamps that go out in the last minute.
// Not those of the bedroom. After everybody has moved, because the clock looks at you.
[DefaultExecutionOrder(40)]
public class NightClock : MonoBehaviour
{
    static readonly int Dimmed = Shader.PropertyToID("_Dimmed");
    // How loud a stroke is outside the hall, and how fast a lamp dies.
    const float Elsewhere = 0.3f, High = 5f, Dying = 0.6f;

    public Midnight Clock;

    // Of every room but the hall, that the clock does itself, and the bedroom.
    (Light lamp, float full, int place, int count)[] lamps;
    float over;
    int struck;

    void Start()
    {
        Clock.IsRunning = false;
        Clock.Viewers = new List<Camera> { Crew.Now.View };
        lamps = House.Now.Rooms.Where((room, i) => room != null && i != Ring.Hall && i != Night.Now.Bedroom)
            .SelectMany(room => room.Lamps.Select((lamp, i) => (lamp, lamp.intensity, i, room.Lamps.Length))).ToArray();
    }

    void LateUpdate()
    {
        float left = Night.Now.State.Left, before = over;
        over = left > 0f ? 0f : over + Time.deltaTime;
        int now = DialRules.Struck(left);
        if (now > struck) Strike();
        // What the host says can put the clock back a little; that is no new stroke.
        struck = left == Night.Length ? 0 : Mathf.Max(struck, now);
        Clock.Show(DialRules.Lamps(left, over));
        Clock.ShowHands(left > 0f ? DialRules.Dial(left) : over);
        if (House.Now.Here == Night.Now.Bedroom) Shader.SetGlobalFloat(Dimmed, 0f);
        bool IsNow(float moment) => before <= moment - DialRules.Strokes * Midnight.Stroke && over > moment - DialRules.Strokes * Midnight.Stroke;
        if (IsNow(Midnight.TurnStart)) Clock.Voice.PlayOneShot(Clock.Gears);
        if (IsNow(Midnight.LaughStart)) Clock.Voice.PlayOneShot(Clock.Laugh);
        foreach ((Light lamp, float full, int place, int count) in lamps)
        {
            float wanted = place < DialRules.Out(left, count) ? 0f : full;
            if (lamp.intensity != wanted) lamp.intensity = Mathf.MoveTowards(lamp.intensity, wanted, full * Time.deltaTime / Dying);
        }
    }

    void Strike()
    {
        if (House.Now.Here == Ring.Hall) Clock.Voice.PlayOneShot(Clock.Strike);
        else Mixer.Here.Play("Clock strike", Crew.Now.View.transform.position + Vector3.up * High, Elsewhere);
    }
}
