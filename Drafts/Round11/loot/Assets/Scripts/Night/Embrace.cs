using UnityEngine;

// Something big against the chest: it lags behind when you turn, rocks with the steps and stops at door posts before you do.
public class Embrace
{
    // The middle of the handle of the suitcase above its underside, for the model and for the hand.
    public const float HandleHigh = 0.36f;

    const float Close = 0.1f, Lags = 0.16f, FurthestLag = 22f, Gives = 0.12f, PushesBack = 3f, BumpAgain = 0.7f, Hard = 0.7f;
    static readonly RaycastHit[] hits = new RaycastHit[32];

    float yaw, yawSpeed, stride, pressed, untilBump;

    public void Begin(Player who) => (yaw, yawSpeed, stride, pressed) = (who.transform.eulerAngles.y, 0f, 0f, 0f);

    public void Hold(Player who, Walker walker, LootThing thing, bool isMine, float delta)
    {
        float view = who.transform.eulerAngles.y, speed = new Vector2(who.Speed.x, who.Speed.z).magnitude;
        yaw = Mathf.SmoothDampAngle(yaw, view, ref yawSpeed, Lags, 900f, delta);
        yaw = view - Mathf.Clamp(Mathf.DeltaAngle(yaw, view), -FurthestLag, FurthestLag);
        stride += speed * delta;

        Vector3 size = thing.Bounds.size, feet = who.transform.position;
        float eye = who.Eye.position.y - feet.y, low = Low(eye, size.y);
        float far = who.Physique.Radius + Close + size.z / 2f, rocks = Mathf.Clamp01(speed), swing = Mathf.Sin(stride * Mathf.PI / 0.8f);
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        if (isMine) Press(who, heading, size, low, far, speed, delta);
        Vector3 place = feet + heading * new Vector3(swing * 0.02f * rocks, 0f, far - Mathf.Min(pressed, Gives)) + Vector3.up * (low + Mathf.Abs(swing) * 0.02f * rocks);
        Quaternion turn = heading * Quaternion.Euler(-5f, 0f, swing * 2.5f * rocks) * Quaternion.Euler(0f, 180f, 0f);
        thing.transform.SetPositionAndRotation(place - turn * new Vector3(thing.Bounds.center.x, 0f, thing.Bounds.center.z), turn);
        float grip = Mathf.Min(low + size.y * 0.45f, eye - 0.4f);
        for (int i = 0; i < 2; i++) walker.Hand(i, place + heading * new Vector3((i == 0 ? -1f : 1f) * (size.x / 2f + 0.02f), 0f, -size.z * 0.2f) + Vector3.up * (grip - low), 0.5f);
    }

    // How high its underside hangs. The top comes to just below the eyes: the floor and what is near are gone, the way itself is not. Never through the floor.
    static float Low(float eye, float high) => Mathf.Max(0.1f, Mathf.Min(eye - 0.06f, eye - 0.35f + high / 2f) - high);

    void Press(Player who, Quaternion heading, Vector3 size, float low, float far, float speed, float delta)
    {
        Vector3 ahead = heading * Vector3.forward, middle = who.transform.position + Vector3.up * (low + size.y / 2f);
        float needs = far + size.z / 2f, room = needs;
        int count = Physics.BoxCastNonAlloc(middle, new Vector3(size.x * 0.45f, size.y * 0.42f, 0.02f), ahead, hits, heading, needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        // What is beside the body already does not count, and people give way.
        for (int i = 0; i < count; i++) if (hits[i].distance > 0f && !(hits[i].collider is CharacterController)) room = Mathf.Min(room, hits[i].distance);
        float now = needs - room;
        untilBump -= delta;
        if (now > 0.03f && pressed <= 0.03f && speed > Hard && untilBump <= 0f)
        {
            untilBump = BumpAgain;
            Mixer.Here.Play("Wood knock", middle + ahead * room, 0.5f);
            who.Nudge(-ahead * Mathf.Min(speed, 1.2f));
        }
        pressed = now;
        if (now > Gives) who.GetComponent<CharacterController>().Move(-ahead * Mathf.Min(now - Gives, PushesBack * delta));
    }
}
