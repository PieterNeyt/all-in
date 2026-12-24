using UnityEngine;

// The bell on the desk. Somebody hears it.
public class Bell : MonoBehaviour, IUsable
{
    const float Down = 0.007f;
    // Metres that he hears it from: further than a shout, so in most of the hall.
    const float Heard = 20f;
    // How loud it is out of a doorway, for whoever is too far from the hall to have it standing there.
    const float Elsewhere = 0.5f;

    public Transform Button;
    public AudioSource Sound;

    Vector3 rest;
    float pressed;

    public string Prompt => "Ring";

    void Awake() => rest = Button.localPosition;

    void Start()
    {
        if (Night.Now != null) Night.Now.Rang += RingInNight;
    }

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Rang -= RingInNight;
    }

    public void Use(Player player)
    {
        StoryLinks.Did(Act.RangBell);
        if (Night.Now == null)
        {
            Ring();
            return;
        }
        Night.Now.RingBell();
        Hunter.Now.Noise(House.Now.SpotOf(player.transform.position), Heard);
    }

    void Ring()
    {
        pressed = 1f;
        Sound.PlayOneShot(Sound.clip);
    }

    void RingInNight()
    {
        if (House.Now.IsPlaced(NightRing.Hall)) Ring();
        else if (House.Now.Hear(new RoomSpot(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)), out Vector3 from, out _, out _))
            Mixer.Here.Play("Bell", from, Elsewhere).minDistance = 4f;
    }

    void Update()
    {
        pressed = Mathf.MoveTowards(pressed, 0f, Time.deltaTime * 6f);
        Button.localPosition = rest + Vector3.down * (Down * pressed);
    }
}
