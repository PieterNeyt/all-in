using UnityEngine;

// Something big against the chest: it lags behind when you turn, rocks with the steps and stops at door posts before you do.
public class Embrace
{
    // The middle of the handle of the suitcase above its underside, for the model and for the hand.
    public const float HandleHigh = 0.36f;

    const float Lags = 0.16f, FurthestLag = 10f, Gives = 0.12f, PushesBack = 3f, BumpAgain = 0.7f, Hard = 0.7f, Steps = 0.8f, Lowers = 0.15f, Nearer = 0.16f, NearerLow = 0.3f;
    static readonly RaycastHit[] hits = new RaycastHit[32];

    float yaw, yawSpeed, stride, pressed, untilBump;

    public void Begin(Player who) => (yaw, yawSpeed, stride, pressed) = (who.transform.eulerAngles.y, 0f, 0f, 0f);

    public void Hold(Player who, Walker walker, LootThing thing, Good what, bool isMine, float delta)
    {
        float view = who.transform.eulerAngles.y, speed = new Vector2(who.Speed.x, who.Speed.z).magnitude;
        yaw = Mathf.SmoothDampAngle(yaw, view, ref yawSpeed, Lags, 900f, delta);
        yaw = view - Mathf.Clamp(Mathf.DeltaAngle(yaw, view), -FurthestLag, FurthestLag);
        stride += speed * delta;

        Vector3 size = thing.Bounds.size, feet = who.transform.position;
        float eye = who.Eye.position.y - feet.y, low = Grips.Low(what, eye);
        float far = Grips.Far(who.Physique.Radius, thing.Bounds), rocks = Mathf.Clamp01(speed), swing = Mathf.Sin(stride * Mathf.PI / 0.8f);
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        if (isMine) Press(who, heading, size, low, far, speed, delta);
        // Others do not look out of his eyes: lower and against the belly, so that they see his face and his hands get there.
        else (eye, pressed) = (eye - Lowers, Mathf.Lerp(Nearer, NearerLow, who.Crouched));
        Grips.Before(walker, thing.transform, what, thing.Bounds, feet, eye, who.Physique.Radius, heading, isMine ? swing * rocks : walker.Rocks, isMine ? Mathf.Min(pressed, Gives) : pressed);
        if (Goods.IsPart(what)) thing.GetComponent<PartLook>().Jerk();
        Grips.Clasp(walker, thing.transform, what);
    }

    // A door makes way by itself.
    static bool IsOpenLeaf(Collider solid)
    {
        Door door = solid.GetComponentInParent<Door>();
        return door != null && door.Now.IsOpen;
    }

    void Press(Player who, Quaternion heading, Vector3 size, float low, float far, float speed, float delta)
    {
        // What is lower than this ahead can be the next steps up.
        float bottom = Mathf.Max(Steps, low + size.y * 0.08f), top = low + size.y * 0.92f;
        Vector3 ahead = heading * Vector3.forward, middle = who.transform.position + Vector3.up * (bottom + top) / 2f;
        float needs = far + size.z / 2f, room = needs;
        int count = Physics.BoxCastNonAlloc(middle, new Vector3(size.x * 0.45f, (top - bottom) / 2f, 0.02f), ahead, hits, heading, needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        // What is beside the body already does not count, and people give way.
        for (int i = 0; i < count; i++) if (hits[i].distance > 0f && !(hits[i].collider is CharacterController) && !IsOpenLeaf(hits[i].collider)) room = Mathf.Min(room, hits[i].distance);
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
