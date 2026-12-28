using UnityEngine;

// How much reason whoever plays here has to be afraid. The music follows it, and is silent for a while when he is nowhere near.
// Every computer finds it out by itself. After Hunter, so that he stands where he is seen.
[DefaultExecutionOrder(46)]
public class Tension : MonoBehaviour
{
    // In metres: from where he is felt, and where it is no worse until he is after you. Friends of whoever he hunts get no more than that either.
    const float Far = 14f, Close = 3f, Near = 0.5f;
    // Of the music of the chase, for a friend right beside it.
    const float ForFriends = 0.4f;
    // The scream has its silence by then, so nobody hears the music fall.
    const float Forgets = 0.2f;
    // So tense the music is at once when he looks at you; in his two seconds it grows to all there is.
    const float Starts = 0.5f;
    // Seconds with and without music, at the start of the night and at the end.
    const float SoundsEarly = 20f, SoundsLate = 40f, QuietEarly = 45f, QuietLate = 12f;

    // Whoever is dead is afraid along with the friend he watches; -1 when there is none.
    static int Whose => Spectate.Now.IsOn ? Spectate.Now.Body : Crew.Now.Me;

    float held, left = SoundsEarly;
    bool isQuiet, wasChased;
    int whose = -1;
    ChaseMusic music;

    void Start()
    {
        music = new GameObject("Chase music").AddComponent<ChaseMusic>();
        new GameObject("Heart and breath").AddComponent<HeartAndBreath>().Music = music;
    }

    void LateUpdate()
    {
        if (LordHunt.IsOn)
        {
            LordHunt.Now.Frighten(Whose, out float size, out float close);
            if (LastDay.Now.IsUnderway)
            {
                music.Cut();
                LastDayMusic.Now.Near = close;
            }
            else music.Follow(size, close, 1f);
            (Mixer.Here.Danger, Mixer.Here.IsQuiet) = (size, false);
            return;
        }
        held = Whose >= 0 && Hunter.Now.Drags(Whose) ? held + Time.deltaTime : 0f;
        if (held > Forgets) Mixer.Here.Fear = 0f;
        bool isChased = Whose >= 0 && Hunter.Now.State.Chased == Whose;
        if (isChased && !wasChased) Mixer.Here.Fear = Mathf.Max(Mixer.Here.Fear, Starts);
        wasChased = isChased;
        HunterState him = Hunter.Now.State;
        bool isHunt = him.Mood == HunterMood.Hunts;
        // Whoever shook him off hears him look for him, and no drums any more.
        float afraid = Afraid(), danger = !isChased ? afraid : isHunt ? 1f : Near;
        Mixer.Here.Danger = danger;
        if (him.Mood == HunterMood.Drags || Whose >= 0 && Hunter.Now.Drags(Whose)) music.Cut();
        else
        {
            if (whose != Whose || Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon)) music.End();
            music.Follow(!isHunt || him.IsLooking ? 0f : isChased ? 1f : ForFriends * afraid / Near, Closeness(him), Night.Now.Looks);
        }
        whose = Whose;
        left -= Time.deltaTime;
        if (left <= 0f)
        {
            isQuiet = !isQuiet;
            float late = Night.Now.Danger;
            left = Random.Range(0.7f, 1.3f) * (isQuiet ? Mathf.Lerp(QuietEarly, QuietLate, late) : Mathf.Lerp(SoundsEarly, SoundsLate, late));
        }
        Mixer.Here.IsQuiet = isQuiet && danger == 0f;
    }

    static float Afraid()
    {
        Crew crew = Crew.Now;
        HunterState him = Hunter.Now.State;
        int who = Whose;
        if (!crew.IsIn || who < 0 || Night.Now.State.Phase is not (NightPhase.Out or NightPhase.Demon)) return 0f;
        if (him.Mood == HunterMood.Away || Hunter.Now.Drags(who) || Night.Now.IsTied(who) || crew.At(who).Room == Night.Now.Bedroom) return 0f;
        return Near * Closeness(him);
    }

    static float Closeness(HunterState him) => him.Mood == HunterMood.Away || !House.Now.IsPlaced(him.At.Room) ? 0f : Mathf.InverseLerp(Far, Close, Vector3.Distance(House.Now.World(him.At), Crew.Now.Mine.transform.position));
}
