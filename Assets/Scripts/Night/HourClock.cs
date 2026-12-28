using UnityEngine;

// The time of the night, always there, small at the top right. After midnight it counts the seconds until one o'clock beside it, and ticks.
public class HourClock : MonoBehaviour
{
    // From the corner, below the number of FrameCounter.
    static readonly Vector2 Place = new Vector2(-46f, -36f), Size = new Vector2(80f, 30f);
    // From here on it is written in red.
    const int Late = 4 * 60;
    static readonly Vector2 CountPlace = new Vector2(-118f, -36f), CountSize = new Vector2(70f, 44f);
    // The last seconds beat, and the number grows with every one of them.
    const int Last = 10;
    const float Ticks = 0.3f, TicksLast = 0.8f, High = 2.1f, Beats = 0.8f, Swells = 0.45f;

    NameInk time, count;
    Transform counter;
    int shown = -1, left;
    float since;

    // One o'clock comes: he is whole, and the front door is still shut. Not for whoever is in the woods.
    public static bool IsLate => Night.Now.State.Phase == NightPhase.Demon && Night.Now.State.Late > 0f && !Woods.Holds(Crew.Now.Me) && !Night.Now.State.IsDue && !Night.Now.IsTurning && !GreatDoor.IsBlown && GreatDoor.Now.State.Left < 0f;
    // It stands still while he kills somebody.
    public static int Seconds => Mathf.CeilToInt(Night.Now.State.Late);

    void Start()
    {
        Transform page = Paper.Screen("Time", Hud.Order).transform;
        page.SetParent(transform, false);
        time = Corner(page, 20, Place, Size, Bare.White);
        count = Corner(page, 32, CountPlace, CountSize, Bare.Red);
        counter = count.transform;
        counter.gameObject.SetActive(false);
    }

    static NameInk Corner(Transform page, int size, Vector2 place, Vector2 room, int colour)
    {
        NameInk made = Bare.Write(page, "", size, place, room, TextAnchor.MiddleCenter, colour);
        RectTransform at = made.Words.rectTransform;
        (at.anchorMin, at.anchorMax, at.anchoredPosition) = (Vector2.one, Vector2.one, place);
        return made;
    }

    void LateUpdate()
    {
        Count();
        int now = Night.Now.State.Phase == NightPhase.Demon ? HourRules.MinutesLate(Night.Now.State.Late) : HourRules.Minutes(Night.Now.State.Left);
        if (now == shown) return;
        shown = now;
        time.Words.text = HourRules.Words(now);
        time.Paint(now >= Late ? Bare.Red : Bare.White);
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
            count.Words.text = "" + now;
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
