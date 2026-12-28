using UnityEngine;
using UnityEngine.Rendering;

// The body of a player, your own or somebody else's. From inside the head is only a shadow, and the neck stays behind the eye.
[DefaultExecutionOrder(-10)]
public class OwnBody : MonoBehaviour
{
    // The view may turn this far before the feet follow.
    const float Loose = 50f, Furthest = 80f, LooseHolding = 20f, LooseLaden = 12f, Further = 10f;
    const float Behind = 0.16f, BehindLow = 0.3f, Inside = 0.4f;

    public Player Player;
    public Gait Gait;
    public Camera View; // of whoever plays on this computer

    Vector3 last, going;
    float turn, turnSpeed;
    bool isPlaced, isTurning, isInside;
    Renderer[] head;

    void Start()
    {
        // What CheapShadows added is only ever a shadow.
        head = System.Array.FindAll(Gait.Walker.Head.GetComponentsInChildren<Renderer>(true), r => r.name != "Shadow");
        isInside = true;
        gameObject.AddComponent<Footfalls>().Begin(this);
    }

    void LateUpdate() => Follow(Time.deltaTime);

    public void Follow(float delta)
    {
        if (delta <= 0f) return;
        Vector3 place = Player.transform.position;
        float view = Player.transform.eulerAngles.y, wanted = view, soft = 0.14f;
        if (!isPlaced || (place - last).sqrMagnitude > 1f) (isPlaced, last, turn, going) = (true, place, view, Vector3.zero);
        Vector3 moved = (place - last) / delta;
        going = Vector3.Lerp(going, new Vector3(moved.x, 0f, moved.z), 1f - Mathf.Exp(-12f * delta));
        last = place;
        // What he carries goes along with the view, so the body does too.
        bool isHolding = Gait.IsHolding || Gait.CaseHigh > 0f;
        float loose = Gait.Load > 0f || Gait.Walker.IsAtWork ? LooseLaden : isHolding ? LooseHolding : Loose, furthest = loose < Loose ? loose + Further : Furthest;

        if (going.magnitude > 0.4f)
        {
            // Sideways the hips turn along, so that the legs do not cross.
            float across = Mathf.DeltaAngle(view, Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(across) > 100f) across -= Mathf.Sign(across) * 180f;
            wanted += Mathf.Clamp(across, -loose, loose);
            isTurning = false;
        }
        else
        {
            isTurning = Mathf.Abs(Mathf.DeltaAngle(turn, view)) > (isTurning ? 6f : loose);
            if (!isTurning) wanted = turn;
            soft = 0.2f;
        }
        turn = Mathf.SmoothDampAngle(turn, wanted, ref turnSpeed, soft, 900f, delta);
        turn = view - Mathf.Clamp(Mathf.DeltaAngle(turn, view), -furthest, furthest);
        transform.SetPositionAndRotation(place - Player.transform.forward * Mathf.Lerp(Behind, BehindLow, Player.Crouched), Quaternion.Euler(0f, turn, 0f));
        Gait.Crouch = Player.Crouched;
        Gait.InAir = Player.InAir;

        bool isIn = (View.transform.position - Player.Eye.position).magnitude < Inside;
        if (isIn != isInside) ShowHead(!isIn);
        isInside = isIn;
        // Others see where you look.
        (Gait.HasLook, Gait.IsOwn) = (!isIn, isIn);
        Gait.LookAt = Player.Eye.position + Player.Eye.forward * 5f;
    }

    // A camera that looks at you sees your head, also while you look out of it.
    public void Pose(bool isTaken) => ShowHead(isTaken || !isInside);

    void ShowHead(bool isSeen)
    {
        // What was too small for a shadow would only now get one.
        foreach (Renderer part in head)
        {
            if (part.shadowCastingMode == ShadowCastingMode.Off) part.enabled = isSeen;
            else part.shadowCastingMode = isSeen ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }
    }
}
