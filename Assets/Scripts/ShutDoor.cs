using UnityEngine;

// A door that will not open, whatever you try.
public class ShutDoor : MonoBehaviour, IUsable
{
    public string Answer;
    public AudioSource Sound;

    float tried = float.NegativeInfinity;

    public string Prompt => Time.time - tried < 2.5f ? Prompts.No(Answer) : "Open";

    public void Use(Player player)
    {
        if (Time.time - tried < 1f) return;
        tried = Time.time;
        Sound.pitch = Random.Range(0.9f, 1.1f);
        Sound.Play();
        StoryLinks.Did(Act.TriedDoor);
    }
}
