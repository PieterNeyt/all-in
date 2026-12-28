using UnityEngine;

// The corridor of the dungeon: its only torch goes out for ten seconds, for everybody at the same time. Then there are only ears.
// After NightClock, that gives every lamp and the bounced light their strength.
[DefaultExecutionOrder(45)]
public class TorchOut : MonoBehaviour
{
    // Seconds of the night: from one time to the next, and how long it is dark.
    const float Every = 55f, Out = 10f;
    // What is left of the light that came from the walls.
    const float Left = 0.12f;

    public Room Room;
    public Light Torch;

    bool isOut;

    void LateUpdate()
    {
        bool wasOut = isOut;
        isOut = Mathf.Repeat(Night.Now.State.Left, Every) < Out;
        if (!isOut)
        {
            if (wasOut && Room.IsShown) Mixer.Here.Play("Breath", Torch.transform.position, 0.5f);
            return;
        }
        if (!wasOut && Room.IsShown) Mixer.Here.Play("Breath", Torch.transform.position, 0.8f);
        Torch.intensity = 0f;
        Room.GetComponent<RoomLight>().Power *= Left;
    }
}
