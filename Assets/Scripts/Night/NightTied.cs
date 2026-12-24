using UnityEngine;

// Whoever he caught lies tied to the big bed: looks around and talks, and that is all. On every computer from Night.Now.State alone; each computer only moves its own body.
// After Crew has placed the others, before the bodies follow.
[DefaultExecutionOrder(-25)]
public class NightTied : MonoBehaviour
{
    // How high the eyes are above the pillow; and how far the neck goes, in degrees.
    public const float EyesHigh = 0.3f;
    const float Aside = 60f, Up = 30f, Rests = 12f;

    // In the bedroom, by number of the body: where the head lies, looking at the feet; and beside the bed, where somebody stands up.
    public Transform[] Heads, Beside;
    // The ropes over each place, that a friend can untie.
    public TiedRope[] Ropes;

    readonly bool[] isTied = new bool[Crew.Most];

    void Update()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            bool isNow = Night.Now.IsTied(i);
            if (isNow != isTied[i])
            {
                isTied[i] = isNow;
                Crew.Now.Bodies[i].Seated = isNow ? EyesHigh : 0f;
                Crew.Now.Bodies[i].IsTied = isNow;
                Ropes[i].gameObject.SetActive(isNow);
                Mixer.Here.Play(isNow ? "Chain tightens" : "Cloth slides", Heads[i].position, 0.7f);
                if (i == Crew.Now.Me) Bring(isNow ? Heads[i] : Beside[i], isNow ? Rests : 0f);
                else if (isNow) NetNotice.Show($"{Plan.Names[i]} lies tied to the bed in your room. Somebody has to untie them.");
            }
        }
        if (isTied[Crew.Now.Me]) Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
        // The last one who is caught ends the night before anybody sees him tied.
        else if (Night.Now.State.Phase == NightPhase.Home && House.Now.Here != Night.Now.Bedroom)
        {
            Crew.Now.Mine.Seated = 0f;
            Bring(Beside[Crew.Now.Me], 0f);
        }
    }

    static void Bring(Transform spot, float up)
    {
        NightEyes.Now.Blink();
        House.Now.Bring(new RoomSpot(Night.Now.Bedroom, House.Now.Rooms[Night.Now.Bedroom].transform.InverseTransformPoint(spot.position)));
        Crew.Now.Mine.Place(spot.position, spot.eulerAngles.y, up);
    }

    // The head stays on the pillow, and the neck only goes so far.
    static void Hold(Player player, Transform head)
    {
        float aside = Mathf.DeltaAngle(head.eulerAngles.y, player.transform.eulerAngles.y), up = player.State.Up;
        player.Place(head.position, head.eulerAngles.y + Mathf.Clamp(aside, -Aside, Aside), Mathf.Clamp(up, Rests - Up, Rests + Up));
    }
}
