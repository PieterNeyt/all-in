using UnityEngine;

// On the camera of the player. Says how blurred each half is and what seems to stand there; BlurredEye draws it.
[RequireComponent(typeof(Camera))]
public class LostEye : MonoBehaviour
{
    const float Fading = 2.5f;
    const float WaitLeast = 180f, WaitMost = 420f, TryAgain = 6f, StayLeast = 3f, StayMost = 6f;
    const float Tall = 1.95f, DistanceLeast = 5f, DistanceMost = 8f, TooNear = 3f;
    // Parts of the width of the screen, from the blurred side.
    const float StandLeast = 0.1f, StandMost = 0.22f, SeenAt = 0.32f;

    // Left and right, 0 is sharp.
    public Vector2 Blur { get; private set; }
    // On the screen: the feet, the height of the crown, and how clearly it is there.
    public Vector4 Figure { get; private set; }

    Losses losses;
    Camera view;
    Vector3 place;
    float wait, stay, shown;
    bool isLeft;

    void Awake()
    {
        losses = GetComponentInParent<Losses>();
        view = GetComponent<Camera>();
        wait = Random.Range(WaitLeast, WaitMost);
    }

    void LateUpdate()
    {
        float step = Time.deltaTime / Fading;
        Blur = new Vector2(Mathf.MoveTowards(Blur.x, losses.Has(Part.EyeLeft) ? 0f : 1f, step), Mathf.MoveTowards(Blur.y, losses.Has(Part.EyeRight) ? 0f : 1f, step));
        if (stay > 0f || shown > 0f) Haunt();
        else if (Blur.x == 1f || Blur.y == 1f) Wait();
    }

    void Wait()
    {
        wait -= Time.deltaTime;
        if (wait > 0f) return;
        isLeft = Blur.x == 1f && (Blur.y < 1f || Random.value < 0.5f);
        bool isThere = FindPlace();
        wait = isThere ? Random.Range(WaitLeast, WaitMost) : TryAgain;
        if (isThere) stay = Random.Range(StayLeast, StayMost);
    }

    // Somewhere on the floor in the blurred half, with nothing in between.
    bool FindPlace()
    {
        float side = Random.Range(StandLeast, StandMost), distance = Random.Range(DistanceLeast, DistanceMost);
        Vector3 eye = transform.position, ahead = view.ViewportPointToRay(new Vector3(isLeft ? side : 1f - side, 0.5f)).direction;
        ahead = Vector3.ProjectOnPlane(ahead, Vector3.up).normalized;
        if (Physics.SphereCast(eye, 0.3f, ahead, out _, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        if (!Physics.Raycast(eye + ahead * distance, Vector3.down, out RaycastHit floor, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        place = floor.point;
        return true;
    }

    // It stays where it stands in the room, so turning towards it brings it to the sharp half, and there it is not.
    void Haunt()
    {
        stay -= Time.deltaTime;
        Vector3 feet = view.WorldToViewportPoint(place), crown = view.WorldToViewportPoint(place + Vector3.up * Tall);
        float side = isLeft ? feet.x : 1f - feet.x;
        if (feet.z < TooNear || side > SeenAt || side < -0.1f) stay = 0f;
        shown = feet.z < 0.5f ? 0f : Mathf.MoveTowards(shown, stay > 0f ? 1f : 0f, Time.deltaTime / (stay > 0f ? 1.2f : 0.15f));
        Figure = new Vector4(feet.x, feet.y, crown.y, shown);
    }
}
