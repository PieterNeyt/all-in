using UnityEngine;

// Gets a body out of a place where nobody can be: in a thing, or shut in between things. To the nearest free floor in sight of where it last stood free.
public class WayOut
{
    const float Every = 0.2f, InsideFor = 0.6f, ShutFor = 3f, Moves = 0.25f, Spare = 0.06f, Step = 0.32f, Jump = 0.6f, Around = 0.35f, Farthest = 3f, SightHigh = 1.5f;
    static readonly Collider[] found = new Collider[32];
    static readonly RaycastHit[] hits = new RaycastHit[32];

    readonly CharacterController body;
    readonly Physique physique;
    Vector3 free, stood;
    bool hasFree;
    float untilLook, inside, shut;

    public WayOut(CharacterController body, Physique physique) => (this.body, this.physique) = (body, physique);

    // Somebody put the body elsewhere.
    public void Forget() => (hasFree, inside, shut) = (false, 0f, 0f);

    // True when it has to be put somewhere else.
    public bool Look(bool wantsToWalk, float tall, float delta, out Vector3 place, out bool isLow)
    {
        (place, isLow) = (Vector3.zero, false);
        untilLook -= delta;
        if (untilLook > 0f) return false;
        untilLook = Every;
        Vector3 feet = body.transform.position;
        bool isFree = Fits(feet, tall);
        inside = isFree ? 0f : inside + Every;
        if (!wantsToWalk || (feet - stood).magnitude > Moves) (stood, shut) = (feet, 0f);
        else shut += Every;
        bool isShutIn = shut > ShutFor && IsShutIn(feet);
        if (isFree && !isShutIn)
        {
            if (body.isGrounded) (free, hasFree) = (feet, true);
            return false;
        }
        if (inside < InsideFor && !isShutIn) return false;
        (inside, shut) = (0f, 0f);
        Vector3 from = hasFree ? free : feet;
        float least = isShutIn ? 0.9f : 0.3f;
        if (Find(from, feet, physique.Tall, least, out place)) return true;
        isLow = true;
        return Find(from, feet, physique.Low, least, out place);
    }

    bool Find(Vector3 from, Vector3 feet, float tall, float least, out Vector3 place)
    {
        // First the floor, then what one can stand on.
        foreach (float high in new[] { 0.5f, 1.4f })
            for (float far = least; far <= Farthest; far += 0.3f)
                for (int i = 0; i < 16; i++)
                {
                    Vector3 over = feet + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far + Vector3.up * high;
                    if (!Physics.Raycast(over, Vector3.down, out RaycastHit floor, high + 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.7f || !Counts(floor.collider)) continue;
                    place = floor.point + Vector3.up * 0.03f;
                    if (Fits(place, tall) && Sees(from, place)) return true;
                }
        place = Vector3.zero;
        return false;
    }

    // Over the furniture, but not through a wall or a shut door.
    static bool Sees(Vector3 from, Vector3 to)
    {
        from.y = to.y = Mathf.Max(from.y, to.y) + SightHigh;
        Vector3 way = to - from;
        int count = Physics.RaycastNonAlloc(from, way.normalized, hits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(hits[i].collider is CharacterController)) return false;
        return true;
    }

    // Somebody can walk away, and what is loose can be kicked away.
    bool Counts(Collider thing) => !(thing is CharacterController) && (thing.attachedRigidbody == null || thing.attachedRigidbody.isKinematic) && !Physics.GetIgnoreCollision(thing, body);

    // A little thinner than the body, and without the feet: stairs are no wall.
    void Shape(Vector3 feet, float tall, out Vector3 low, out Vector3 high, out float round)
    {
        round = physique.Radius - Spare;
        float lift = Mathf.Min(Step, tall - 2f * round - Spare);
        (low, high) = (feet + Vector3.up * (lift + round), feet + Vector3.up * (tall - Spare - round));
        if (high.y < low.y) high = low;
    }

    bool Fits(Vector3 feet, float tall)
    {
        Shape(feet, tall, out Vector3 low, out Vector3 high, out float round);
        int count = Physics.OverlapCapsuleNonAlloc(low, high, round, found, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (Counts(found[i])) return false;
        return true;
    }

    // No way out in any direction, not crouched and not with a jump either.
    bool IsShutIn(Vector3 feet)
    {
        foreach (float up in new[] { 0f, Jump })
        {
            Shape(feet + Vector3.up * up, physique.Low, out Vector3 low, out Vector3 high, out float round);
            for (int i = 0; i < 12; i++)
            {
                int count = Physics.CapsuleCastNonAlloc(low, high, round, Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward, hits, Around, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool isOpen = true;
                for (int k = 0; k < count; k++) isOpen &= !Counts(hits[k].collider);
                if (isOpen) return false;
            }
        }
        return true;
    }
}
