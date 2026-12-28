using UnityEngine;
using UnityEngine.UI;

// The time of the night, always there, small at the top. After midnight it counts the seconds until one o'clock beside it, and ticks.
public class HourClock : MonoBehaviour
{
    // Between the edge of the screen and the strip of NetNotice.
    static readonly Vector2 Place = new Vector2(0f, 345f), Size = new Vector2(74f, 26f);
    // From here on it is written in red.
    const int Late = 4 * 60;
    static readonly Vector2 CountPlace = new Vector2(74f, 342f), CountSize = new Vector2(60f, 32f);
    // The last seconds beat, and the number grows with every one of them.
    const int Last = 10;
    const float Ticks = 0.3f, TicksLast = 0.8f, High = 2.1f, Beats = 0.8f, Swells = 0.45f;

    Text time, count;
    RectTransform counter;
    int shown = -1, left;
    float since;

    // One o'clock comes: he is whole, and the front door is still shut.
    public static bool IsLate => Night.Now.State.Phase == NightPhase.Demon && !Night.Now.State.IsDue && !Night.Now.IsTurning && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;
    // It stands still while he kills somebody.
    public static int Seconds => Mathf.CeilToInt(Night.Now.State.Late);

    void Start()
    {
        Transform page = Paper.Screen("Time", Hud.Order).transform;
        page.SetParent(transform, false);
        Paper.Block("Rim", page, Place, Size, Paper.Edge);
        Paper.Block("Inside", page, Place, Size - Vector2.one * 4f, Paper.Sheet);
        time = Paper.Write(page, "", 18, Place, Size, TextAnchor.MiddleCenter, Paper.Ink);
        counter = Paper.Block("Count", page, CountPlace, CountSize, Paper.Red).rectTransform;
        Paper.Block("Inside", counter, Vector2.zero, CountSize - Vector2.one * 4f, Paper.Sheet);
        count = Paper.Write(counter, "", 26, Vector2.zero, CountSize, TextAnchor.MiddleCenter, Paper.Red);
        counter.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        Count();
        int now = Night.Now.State.Phase == NightPhase.Demon ? HourRules.MinutesLate(Night.Now.State.Late) : HourRules.Minutes(Night.Now.State.Left);
        if (now == shown) return;
        shown = now;
        time.text = HourRules.Words(now);
        time.color = now >= Late ? Paper.Red : Paper.Ink;
    }

    void Count()
    {
        bool isLate = IsLate;
        if (counter.gameObject.activeSelf != isLate)
        {
            counter.gameObject.SetActive(isLate);
            left = int.MaxValue;
        }
        if (!isLate) return;
        since += Time.deltaTime;
        int now = Seconds;
        // What the host says can put it back a little; that is no new second.
        if (now < left)
        {
            (left, since) = (now, 0f);
            count.text = "" + now;
            Tick(now <= Last);
        }
        counter.localScale = Vector3.one * (1f + (now <= Last && !Settings.CalmCamera.IsOn ? Swells * Mathf.Clamp01(1f - since * 2f) : 0f));
    }

    static void Tick(bool isLast)
    {
        Vector3 ear = Crew.Now.View.transform.position;
        Mixer.Here.Play("Wood knock", ear, isLast ? TicksLast : Ticks).pitch = High;
        if (isLast) Mixer.Here.Play("Heartbeat", ear, Beats);
    }
}
