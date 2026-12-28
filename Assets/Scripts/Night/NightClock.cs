using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The time of the night in the castle itself: the great clock on the landing, its strokes everywhere, and the lamps that go out in the last minute.
// Not those of the bedroom. After everybody has moved, because the clock looks at you.
[DefaultExecutionOrder(40)]
public class NightClock : MonoBehaviour
{
    static readonly int Dimmed = Shader.PropertyToID("_Dimmed");
    // How loud a stroke is outside the hall, and how fast a lamp dies.
    const float Elsewhere = 0.9f, High = 5f, Dying = 0.6f;
    // How much of what the hall loses the other rooms lose: the way to the door stays visible.
    const float Milder = 0.38f;
    // The moment of Midnight at which its last lamp has just gone out.
    const float AllOut = (DialRules.Strokes - 1) * Midnight.Stroke + 0.6f;

    public Midnight Clock;

    // Of every room but the hall, that the clock does itself, and the bedroom.
    (Light lamp, float full, int place, int count)[] lamps;
    (RoomLight light, float share)[] bounced;
    float over;
    // More than the host ever puts it right: he gave them time.
    const float Jump = 2f;
    int struck;
    float last;
    float nextStroke;

    void Start()
    {
        Clock.IsRunning = false;
        Clock.Viewers = new List<Camera> { Crew.Now.View };
        lamps = House.Now.Rooms.Where((room, i) => room != null && i != Ring.Hall && i != Night.Now.Bedroom)
            .SelectMany(room => room.Lamps.Select((lamp, i) => (lamp, lamp.intensity, i, room.Lamps.Length))).ToArray();
        bounced = House.Now.Rooms.Select((room, i) => (room, share: i == Ring.Hall ? 1f : Milder, i)).Where(r => r.room != null && r.i != Night.Now.Bedroom)
            .Select(r => (r.room.GetComponent<RoomLight>(), r.share)).ToArray();
    }

    void LateUpdate()
    {
        float left = Night.Now.State.Left, before = over;
        over = left > 0f ? 0f : Night.Now.IsTurning ? over : over + Time.deltaTime;
        int now = DialRules.Struck(left);
        if (now > struck) Strike();
        // What the host says can put the clock back a little; that is no new stroke.
        struck = left == Night.Length ? 0 : left > last + Jump ? now : Mathf.Max(struck, now);
        last = left;
        bool isDark = Night.Now.IsNow(NightEvent.Dark) || LastDay.Now.IsUnderway;
        Clock.Show(isDark ? Mathf.Max(AllOut, DialRules.Lamps(left, over)) : DialRules.Lamps(left, over));
        Clock.ShowHands(left > 0f ? DialRules.Dial(left) : over);
        // Midnight dims everything alike; here every room has its own part.
        Shader.SetGlobalFloat(Dimmed, 0f);
        float dimmed = Midnight.DimmedAt(DialRules.Lamps(left, over));
        // On a dark night no more than the ring loses in the last minute, also in the hall: the way stays visible.
        float least = isDark ? Milder * Midnight.DimmedAt(AllOut) : 0f;
        foreach ((RoomLight light, float share) in bounced) light.Power = 1f - Mathf.Max(least, share * dimmed);
        bool IsNow(float moment) => before <= moment - DialRules.Strokes * Midnight.Stroke && over > moment - DialRules.Strokes * Midnight.Stroke;
        if (IsNow(Midnight.TurnStart)) Clock.Voice.PlayOneShot(Clock.Gears);
        if (IsNow(Midnight.LaughStart)) Clock.Voice.PlayOneShot(Clock.Laugh);
        foreach ((Light lamp, float full, int place, int count) in lamps)
        {
            float wanted = isDark || place < DialRules.Out(left, count) ? 0f : full;
            if (lamp.intensity != wanted) lamp.intensity = Mathf.MoveTowards(lamp.intensity, wanted, full * Time.deltaTime / Dying);
        }
    }

    void Strike()
    {
        if (Time.time < nextStroke) return;
        nextStroke = Time.time + 0.4f;
        if (House.Now.Here == Ring.Hall) Clock.Voice.PlayOneShot(Clock.Strike);
        else Mixer.Here.Play("Clock strike", Crew.Now.View.transform.position + Vector3.up * High, Elsewhere);
    }
}
