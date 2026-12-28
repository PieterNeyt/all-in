using UnityEngine;

// Whoever sits in the treatment chair: his body in it on every computer, and on his own also his eyes and his way out of it.
public class ShockSitter
{
    // Of the chair: where the leather of the seat and of its back is, and how far that leans.
    const float SeatHigh = 0.575f, BackHigh = 0.55f, BackAhead = -0.26f, Leather = 0.07f, Leans = 28f;
    // Seconds to sit down, and how far he can look from there.
    const float SitsIn = 0.4f, Aside = 80f, Up = 60f, Down = 50f;
    // From here on the legs shoot out.
    const float Kicks = 0.35f;

    readonly Stance was = new Stance(), sits = new Stance(), now = new Stance();
    readonly Player player;
    readonly Walker walker;
    readonly Face face;
    readonly int body;
    readonly Vector3 eyeWas;

    public float Since { get; private set; }
    public bool IsMine => player == Crew.Now.Mine;
    public Vector3 Mouth => walker.Head.position;
    public float Pitch => player.Physique.Pitch;

    float Leg => walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public ShockSitter(int body)
    {
        (this.body, player) = (body, Crew.Now.Bodies[body]);
        (walker, face) = (player.GetComponentInChildren<Walker>(true), player.GetComponentInChildren<Face>(true));
        was.Read(walker);
        eyeWas = player.Eye.position;
        if (IsMine) player.IsTied = true;
    }

    public void Ride(Transform chair, float much, float delta)
    {
        Since += delta;
        float lifted = Mathf.SmoothStep(0f, 1f, Since / SitsIn), time = Time.time;
        Sit(chair);
        if (IsMine) Look(chair, lifted, much, time);
        if (!player.gameObject.activeSelf) return;
        Shake(chair, much, time);
        now.Mix(was, sits, lifted);
        now.Put(walker);
        now.Ease(walker);
        Seen.Face(walker, face, player.Eye.rotation);
        walker.Head.rotation *= Quaternion.Euler(12f * much * Mathf.Sin(time * 43f), 16f * much * Mathf.Sin(time * 37f), 0f);
    }

    // On his behind against the leather, hands on the arms of the chair, feet where they belong. Short legs do not get there.
    void Sit(Transform chair)
    {
        Quaternion turn = chair.rotation;
        float back = Girth.Back(walker), high = SeatHigh + back * 0.9f, sin = Mathf.Sin(Leans * Mathf.Deg2Rad), cos = Mathf.Cos(Leans * Mathf.Deg2Rad);
        sits.Hips = chair.TransformPoint(V(0f, high, BackAhead + (Leather + back - sin * (high - BackHigh)) / cos));
        sits.Turn = turn * Quaternion.Euler(-Leans, 0f, 0f);
        sits.Head = turn * Quaternion.Euler(-8f, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 hip = sits.Hip(walker, i);
            sits.Ankles[i] = hip + Vector3.ClampMagnitude(chair.TransformPoint(V(side * 0.12f, 0.4f, 0.64f)) - hip, Leg * 0.97f);
            sits.Knees[i] = turn * V(side * 0.2f, 1f, 0.3f);
            sits.Feet[i] = turn * Quaternion.Euler(-34f, side * 8f, 0f);
            sits.Hands[i] = turn * ChoreHands.Flat(i, V(0f, -0.1f, 1f), Vector3.up);
            sits.Elbows[i] = turn * V(side * 0.8f, -0.2f, -0.7f);
            sits.Hold(walker, i, chair.TransformPoint(V(side * 0.34f, 0.79f, 0.13f)), false);
        }
    }

    // The hands stay in the irons and everything else goes everywhere. Only for who looks at him; his own eyes have it easier.
    void Shake(Transform chair, float much, float time)
    {
        float buck = Mathf.Abs(Mathf.Sin(time * 27f)), kick = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Kicks, 0.7f, much));
        sits.Hips += sits.Turn * V(0.4f * Mathf.Sin(time * 39f), 0.3f, 1f) * (0.05f * much * buck);
        sits.Turn *= Quaternion.Euler(-7f * much * buck, 5f * much * Mathf.Sin(time * 33f), 6f * much * Mathf.Sin(time * 29f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 hip = sits.Hip(walker, i), straight = hip + chair.rotation * V(side * (0.18f + 0.06f * Mathf.Sin(time * 21f + i)), 0.12f + 0.14f * Mathf.Sin(time * 25f + i * 2.4f), 1f).normalized * (Leg * 0.96f);
            sits.Ankles[i] = hip + Vector3.ClampMagnitude(Vector3.Lerp(sits.Ankles[i], straight, kick) - hip, Leg * 0.97f);
            sits.Feet[i] *= Quaternion.Euler(30f * kick * Mathf.Sin(time * 31f + i), 0f, 0f);
        }
    }

    void Look(Transform chair, float lifted, float much, float time)
    {
        float ahead = chair.eulerAngles.y, aside = Mathf.Clamp(Mathf.DeltaAngle(ahead, player.transform.eulerAngles.y), -Aside, Aside), floor = chair.position.y;
        Vector3 eye = Vector3.Lerp(eyeWas, Freeing.Eye(sits, walker), lifted);
        player.Seated = Mathf.Max(0.1f, eye.y - floor);
        player.EyeAt = eye;
        player.Place(new Vector3(eye.x, floor, eye.z), ahead + aside, Mathf.Clamp(player.State.Up, -Down, Up));
        if (Settings.CalmCamera.IsOn) return;
        player.Eye.rotation *= Quaternion.Euler(1.6f * much * Mathf.Sin(time * 31f), 1.2f * much * Mathf.Sin(time * 37f), 2.4f * much * Mathf.Sin(time * 23f));
    }

    // Lands is null when somebody else has him now, or the night went on without him.
    public void GetOut(RoomSpot? lands)
    {
        // Whoever is in the cart of the maid has his eyes there already.
        if (!IsMine || Maid.Now.Has(body)) return;
        player.EyeAt = null;
        if (!Hunter.Now.Drags(body) && !LastBlow.Now.Has(body) && !Night.Now.IsTied(body)) player.Seated = 0f;
        if (!Night.Now.IsTied(body)) player.IsTied = false;
        if (lands is RoomSpot at) House.Now.Bring(at);
    }
}
