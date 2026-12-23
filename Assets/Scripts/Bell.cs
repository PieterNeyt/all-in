using UnityEngine;

// The bell on the desk. Somebody hears it.
public class Bell : MonoBehaviour, IUsable
{
    const float Down = 0.007f;

    public Transform Button;
    public AudioSource Sound;

    Vector3 rest;
    float pressed;

    public string Prompt => "Ring";

    void Awake() => rest = Button.localPosition;

    public void Use(Player player)
    {
        pressed = 1f;
        Sound.PlayOneShot(Sound.clip);
        StoryLinks.Did(Act.RangBell);
    }

    void Update()
    {
        pressed = Mathf.MoveTowards(pressed, 0f, Time.deltaTime * 6f);
        Button.localPosition = rest + Vector3.down * (Down * pressed);
    }
}
