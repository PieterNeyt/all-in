using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The camera of Pip: lies on the floor and flashes by itself, or is in somebody's hands. The flash is the only light there is.
[DefaultExecutionOrder(28)]
public class PipCamera : MonoBehaviour
{
    const float Peak = 0.07f, Lasts = 2.1f, Fades = 1.9f, Raised = 4f, Nearest = 6.5f, Aimed = 24f;
    static float Bright = 160f, Charge = 2.6f;

    public EscapeGame Game;
    public PhotoStudio Studio;
    public Light Flash;
    public Collider Solid;
    // The middle of the painting.
    public Transform Pip;

    Vector3 place;
    Quaternion turn;
    float since = 99f, raised, up;
    int flashes, photo, holder = -1;
    bool isKnown;

    void Awake()
    {
        (place, turn) = (transform.position, transform.rotation);
        Flash.enabled = false;
    }

    void Start()
    {
        Tune.Slider("Escape/Flash/How bright", () => Bright, v => Bright = v, 10f, 800f);
        Tune.Slider("Escape/Flash/Again after (s)", () => Charge, v => Charge = v, 2f, 10f);
    }

    // Whether what is in front of the lens is him.
    bool IsAtPip(Transform eye)
    {
        Vector3 to = Pip.position - eye.position;
        return to.magnitude < Nearest && Vector3.Angle(eye.forward, to) < Aimed && Vector3.Dot(Pip.forward, to) < 0f;
    }

    // Pressed with nothing else in reach.
    public void Press(Transform eye)
    {
        if (since < Charge) return;
        Game.Wish(IsAtPip(eye) ? EscapeWish.Shoot : EscapeWish.Flash);
    }

    public void Browse()
    {
        float wheel = Mouse.current.scroll.ReadValue().y;
        Keyboard keys = Keyboard.current;
        int way = wheel < 0f || keys.digit2Key.wasPressedThisFrame ? 1 : wheel > 0f || keys.digit1Key.wasPressedThisFrame ? -1 : 0;
        if (way == 0) return;
        raised = Raised;
        Game.Wish(EscapeWish.Browse, way);
    }

    // After the bodies have moved.
    void LateUpdate()
    {
        EscapeState now = Game.State;
        if (!isKnown) (isKnown, flashes, photo) = (true, now.Flashes, now.Photo);
        if (now.Holder != holder && now.Holder >= 0) Mixer.Here.Play("Key picked up", transform.position, 0.5f);
        if (now.Holder >= 0) Studio.Show(now.Photo);
        if (now.Photo != photo) raised = Raised;
        (holder, photo) = (now.Holder, now.Photo);
        Solid.enabled = holder < 0;
        raised -= Time.deltaTime;
        if (holder < 0) transform.SetPositionAndRotation(place, turn);
        else Hold(NetStage.Now.Bodies[holder], NetStage.Now.Chain.Bodies[holder].Gait.Walker, now.Seats[holder] >= 0);
        Shine(now.Flashes);
    }

    // Low on the right; before the eyes when there is a picture to see.
    void Hold(Player who, Walker walker, bool isSitting)
    {
        up = Mathf.MoveTowards(up, raised > 0f ? 1f : 0f, Time.deltaTime * 4f);
        float t = Mathf.SmoothStep(0f, 1f, up);
        Transform eye = who.Eye;
        Vector3 at = Vector3.Lerp(new Vector3(0.17f, -0.22f, 0.42f), new Vector3(0f, -0.045f, 0.17f), t);
        transform.SetPositionAndRotation(eye.TransformPoint(at), eye.rotation * Quaternion.Euler(Mathf.Lerp(-8f, 0f, t), 0f, 0f));
        if (isSitting) return;
        walker.Hand(1, transform.TransformPoint(new Vector3(0.085f, 0.02f, -0.01f)), 0.8f);
        if (up > 0.5f) walker.Hand(0, transform.TransformPoint(new Vector3(-0.085f, 0.02f, -0.01f)), 0.8f);
    }

    void Shine(int count)
    {
        if (count != flashes)
        {
            (flashes, since) = (count, 0f);
            Mixer.Here.Play("Camera flash", transform.position, 0.7f);
        }
        since += Time.deltaTime;
        Flash.enabled = since < Lasts;
        // Blinding for a moment; what stays is what the eyes keep of it.
        Flash.intensity = Bright * (since < Peak ? 1f : 0.42f * Mathf.Pow(1f - Mathf.Clamp01((since - Peak) / Fades), 1.6f));
    }
}
