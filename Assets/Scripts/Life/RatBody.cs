using UnityEngine;

// The body of a rat. The chest goes where Rat says; the rest is pulled along behind it, feet stay where they are put down, and the tail comes last.
public class RatBody : MonoBehaviour
{
    public const int Tail = 6, Feet = 4;
    const int Chest = 0, Waist = 1, Rump = 2, Head = 3, Nose = 4, FirstTail = 5, FirstLeg = FirstTail + Tail;
    // In metres, standing at rest with the nose to z: chest, waist, rump, head, nose, tail, and of every leg its top and its foot (left before, right before, left behind, right behind).
    public static readonly Vector3[] Rest =
    {
        new Vector3(0f, 0.044f, 0f), new Vector3(0f, 0.05f, -0.05f), new Vector3(0f, 0.045f, -0.095f), new Vector3(0f, 0.052f, 0.043f), new Vector3(0f, 0.041f, 0.092f),
        new Vector3(0f, 0.034f, -0.13f), new Vector3(0f, 0.02f, -0.162f), new Vector3(0f, 0.011f, -0.196f), new Vector3(0f, 0.008f, -0.232f), new Vector3(0f, 0.007f, -0.268f), new Vector3(0f, 0.006f, -0.304f),
        new Vector3(-0.02f, 0.034f, 0.012f), new Vector3(-0.021f, 0f, 0.02f), new Vector3(0.02f, 0.034f, 0.012f), new Vector3(0.021f, 0f, 0.02f),
        new Vector3(-0.026f, 0.04f, -0.095f), new Vector3(-0.03f, 0f, -0.082f), new Vector3(0.026f, 0.04f, -0.095f), new Vector3(0.03f, 0f, -0.082f),
    };
    const float TailLong = 0.036f, SpineBend = 48f, TailBend = 42f, Lies = 0.006f;
    // Where in a step each foot comes down, at a walk and at a gallop.
    static readonly float[] Walks = { 0.25f, 0.75f, 0f, 0.5f }, Gallops = { 0.5f, 0.6f, 0f, 0.08f };

    public SkinnedMeshRenderer Skin;
    public MeshRenderer Crumb;
    // As in Rest.
    public Transform[] Bones;

    readonly Vector3[] spine = new Vector3[3], tail = new Vector3[Tail], feet = new Vector3[Feet], lifted = new Vector3[Feet], places = new Vector3[Rest.Length];
    readonly Quaternion[] turns = new Quaternion[Rest.Length];
    readonly bool[] isDown = new bool[Feet];
    static readonly Quaternion chestBack = Quaternion.Inverse(Quaternion.LookRotation(Rest[Chest] - Rest[Waist])), waistBack = Quaternion.Inverse(Quaternion.LookRotation(Rest[Chest] - Rest[Rump])), rumpBack = Quaternion.Inverse(Quaternion.LookRotation(Rest[Waist] - Rest[Rump]));
    static readonly Quaternion[] tailBack = new Quaternion[Tail];
    float step, up, hunch, yawBefore, headYaw, headPitch, seed, sniffs, size;
    uint number;

    static RatBody()
    {
        for (int i = 0; i < Tail; i++) tailBack[i] = Quaternion.Inverse(Quaternion.LookRotation(TailRest(i - 1) - TailRest(i)));
    }

    static Vector3 TailRest(int i) => i < 0 ? Rest[Rump] : Rest[FirstTail + i];

    // Stretched out behind the chest, as if it came from there.
    public void Take(Rat rat, int room, float size, Transform inside)
    {
        this.size = size;
        (step, up, hunch, yawBefore, headYaw, headPitch, seed) = (0f, 0f, 0f, rat.Yaw, 0f, 0f, Random.Range(0f, 50f));
        Quaternion ahead = Quaternion.Euler(0f, rat.Yaw, 0f);
        Vector3 at = rat.At / size;
        for (int i = 0; i < 3; i++) spine[i] = at + ahead * Flat(Rest[i]);
        for (int i = 0; i < Tail; i++) tail[i] = at + ahead * Flat(Rest[FirstTail + i]);
        for (int i = 0; i < Feet; i++) (feet[i], isDown[i]) = (at + ahead * Rest[FirstLeg + i * 2 + 1], true);
        number = (uint)(room + 1);
        Skin.SetShaderUserValue(number);
        Crumb.SetShaderUserValue(number);
        transform.localScale = Vector3.one * size;
        gameObject.SetActive(true);
        Show(rat, 0f, inside, null);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // A shoe in the way: it goes over it.
    float Over(Vector3 place, Vector3? shoe)
    {
        if (shoe == null) return 0f;
        float far = Flat(place - shoe.Value / size).magnitude * size;
        return far > 0.2f ? 0f : 0.085f / size * Mathf.SmoothStep(0f, 1f, (0.2f - far) / 0.12f);
    }

    public void Show(Rat rat, float delta, Transform inside, Vector3? shoe)
    {
        Vector3 at = rat.At / size;
        float speed = rat.Speed / size, turned = Mathf.DeltaAngle(yawBefore, rat.Yaw), now = Time.time + seed;
        yawBefore = rat.Yaw;
        Quaternion yaw = Quaternion.Euler(0f, rat.Yaw, 0f);
        Vector3 ahead = yaw * Vector3.forward, side = yaw * Vector3.right;

        // How it holds itself.
        bool isStill = speed < 0.06f;
        up = Mathf.MoveTowards(up, isStill && rat.Does == RatDoes.Sits ? 1f : 0f, delta * (rat.IsScared ? 9f : 3.5f));
        hunch = Mathf.MoveTowards(hunch, isStill && rat.Does == RatDoes.Gnaws ? 1f : 0f, delta * (rat.IsScared ? 9f : 4f));
        float high = Mathf.SmoothStep(0f, 1f, up), bent = Mathf.SmoothStep(0f, 1f, hunch);

        // The step goes with the ground that is covered, so no foot slides.
        float gallop = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1.6f, speed)), stride = Mathf.Lerp(0.12f, 0.36f, Mathf.InverseLerp(0.2f, 2.4f, speed));
        step += (speed * delta + Mathf.Abs(turned) * 0.0006f) / stride;
        float wave = step * 2f * Mathf.PI, reach = 1f + 0.2f * gallop * Mathf.Sin(wave);

        // Chest, waist and rump: each is pulled by the one before it, and the back only bends so far.
        spine[0] = at;
        spine[1] = Pull(spine[1], spine[0], -ahead, 0.05f * reach, SpineBend);
        spine[2] = Pull(spine[2], spine[1], Flat(spine[1] - spine[0]).normalized, 0.045f * reach, SpineBend);
        Vector3 back = Flat(spine[2] - spine[1]).normalized, before = back, joint = spine[2];
        for (int i = 0; i < Tail; i++)
        {
            tail[i] = Pull(tail[i], joint, before, TailLong, i == 0 ? 25f : TailBend);
            before = Flat(tail[i] - joint).normalized;
            joint = tail[i];
        }

        float bob = Mathf.Lerp(0.002f * Mathf.Sin(wave * 2f), 0f, gallop), breath = 0.0012f * Mathf.Sin(now * 9f), swing = 0.004f * (1f - gallop) * Mathf.Clamp01(speed * 3f) * Mathf.Sin(wave);
        Vector3 chest = spine[0] + Vector3.up * (Rest[Chest].y + bob + gallop * (0.008f + 0.013f * Mathf.Sin(wave + 0.6f)) + Over(spine[0], shoe));
        Vector3 waist = spine[1] + side * swing + Vector3.up * (Rest[Waist].y + breath + gallop * (0.01f - 0.012f * Mathf.Sin(wave)) + Over(spine[1], shoe));
        Vector3 rump = spine[2] - side * swing + Vector3.up * (Rest[Rump].y - bob + gallop * (0.008f + 0.014f * Mathf.Sin(wave + 3.4f)) + Over(spine[2], shoe));
        // On its hind legs, the forepaws before the breast.
        Vector3 seat = rump - Vector3.up * (0.008f * high);
        waist = Vector3.Lerp(waist, seat + ahead * 0.016f + Vector3.up * 0.044f, high);
        chest = Vector3.Lerp(chest, seat + ahead * 0.026f + Vector3.up * (0.09f + 0.003f * Mathf.Sin(now * 2.1f)), high);
        rump = Vector3.Lerp(rump, seat, high);
        // Hunched over what it holds.
        waist += Vector3.up * (0.014f * bent) + ahead * (0.012f * bent);
        chest += Vector3.up * (0.014f * bent) - ahead * (0.014f * bent);
        rump += ahead * (0.012f * bent) - Vector3.up * (0.006f * bent);

        places[Chest] = chest;
        places[Waist] = waist;
        places[Rump] = rump;
        turns[Chest] = Look(chest - waist, ahead) * chestBack;
        turns[Waist] = Look(chest - rump, ahead) * waistBack;
        turns[Rump] = Look(waist - rump, ahead) * rumpBack;

        // The head looks where it goes, or at you; in between it jumps from one thing to another.
        float wantedYaw = Mathf.Clamp(turned * 2f, -25f, 25f), wantedPitch = gallop * 4f, quick = 14f;
        if (isStill && rat.Sees is Vector3 seen)
        {
            Vector3 to = seen / size - at;
            (wantedYaw, wantedPitch) = (Mathf.Clamp(Mathf.DeltaAngle(rat.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -65f, 65f), -14f);
        }
        else if (isStill && bent < 0.5f)
        {
            float beat = Mathf.Floor(now * 1.7f);
            (wantedYaw, wantedPitch, quick) = ((Mathf.PerlinNoise(beat * 7.3f, seed) - 0.5f) * 110f, (Mathf.PerlinNoise(seed, beat * 3.1f) - 0.6f) * 45f, 20f);
        }
        if (bent > 0.5f) (wantedYaw, wantedPitch) = (8f * Mathf.Sin(now * 0.9f), 34f + 4f * Mathf.Sin(now * 31f));
        float soon = 1f - Mathf.Exp(-quick * delta);
        headYaw = Mathf.Lerp(headYaw, wantedYaw, soon);
        headPitch = Mathf.Lerp(headPitch, wantedPitch, soon);
        // Sniffs come in bursts.
        sniffs = Mathf.Clamp01(Mathf.Sin(now * 1.3f) * 3f) * (1f - gallop) * (1f - bent);
        float quiver = sniffs * Mathf.Sin(now * 52f);
        Quaternion head = yaw * Quaternion.Euler(headPitch + quiver * 1.5f, headYaw, 0f);
        places[Head] = chest + turns[Chest] * (Rest[Head] - Rest[Chest]) + Vector3.up * (0.004f * high);
        turns[Head] = head;
        places[Nose] = places[Head] + head * (Rest[Nose] - Rest[Head]);
        turns[Nose] = head * Quaternion.Euler(quiver * 13f, sniffs * 6f * Mathf.Sin(now * 37f), 0f);

        // The tail: off the floor in a gallop, down behind it otherwise.
        joint = rump;
        for (int i = 0; i < Tail; i++)
        {
            float part = (i + 1f) / Tail, sway = Mathf.Sin(wave - i * 0.8f) * 0.006f * part * Mathf.Clamp01(speed) + Mathf.Sin(now * 1.1f - i * 0.7f) * 0.004f * part;
            Vector3 place = tail[i] + side * sway;
            float low = Mathf.Lerp(Rest[FirstTail + i].y, 0.03f + 0.012f * Mathf.Sin(wave * 0.5f - i * 0.6f) - 0.012f * part, gallop);
            place.y += Mathf.Max(low, Lies) + Over(tail[i], shoe) - (i == 0 ? 0.01f * high : 0f);
            places[FirstTail + i] = place;
            turns[FirstTail + i] = Look(joint - place, ahead) * tailBack[i];
            joint = place;
        }

        for (int i = 0; i < Feet; i++) Leg(i, rat, yaw, ahead, speed, delta, stride, gallop, high, bent, shoe, head);

        Matrix4x4 room = inside.localToWorldMatrix * Matrix4x4.Scale(Vector3.one * size);
        Quaternion turn = inside.rotation;
        transform.SetPositionAndRotation(room.MultiplyPoint3x4(at), turn * yaw);
        for (int i = 0; i < Bones.Length; i++) Bones[i].SetPositionAndRotation(room.MultiplyPoint3x4(places[i]), turn * turns[i]);
        if (Crumb.enabled != rat.HasCrumb) Crumb.enabled = rat.HasCrumb;
    }

    void Leg(int i, Rat rat, Quaternion yaw, Vector3 ahead, float speed, float delta, float stride, float gallop, float high, float bent, Vector3? shoe, Quaternion head)
    {
        bool isFront = i < 2;
        int leg = FirstLeg + i * 2, on = isFront ? Chest : Rump;
        Vector3 top = places[on] + turns[on] * (Rest[leg] - Rest[on]);
        // Where the foot belongs, below its place on the back.
        Quaternion along = isFront ? yaw : Quaternion.LookRotation(Flat(spine[1] - spine[2]));
        Vector3 home = spine[isFront ? 0 : 2] + along * Flat(Rest[leg + 1] - Rest[on]);
        float duty = Mathf.Lerp(0.6f, 0.32f, gallop), at = Mathf.Repeat(step + Mathf.Lerp(Walks[i], Gallops[i], gallop), 1f), half = stride * duty / 2f;
        float lift = 0f;
        if (speed < 0.06f)
        {
            // It stands: a foot that was left behind comes along.
            Vector3 left = home - feet[i];
            if (left.magnitude > 0.012f) isDown[i] = false;
            if (!isDown[i])
            {
                feet[i] = Vector3.MoveTowards(feet[i], home, 0.45f * delta);
                lift = Mathf.Min(0.006f, left.magnitude * 0.5f);
                isDown[i] = left.magnitude < 0.003f;
            }
            lifted[i] = feet[i];
        }
        else if (at < duty)
        {
            if (!isDown[i]) feet[i] = home + ahead * Mathf.Max(half - at * stride, -half);
            isDown[i] = true;
            lifted[i] = feet[i];
        }
        else
        {
            isDown[i] = false;
            float part = (at - duty) / (1f - duty);
            feet[i] = Vector3.Lerp(lifted[i], home + ahead * half, Mathf.SmoothStep(0f, 1f, part));
            lift = Mathf.Sin(part * Mathf.PI) * Mathf.Lerp(0.009f, 0.022f, gallop);
        }
        Vector3 foot = feet[i] + Vector3.up * (lift + Over(feet[i], shoe));
        Quaternion flat = along * Quaternion.Euler(isDown[i] ? 0f : 35f * lift / 0.02f, 0f, 0f);
        float paws = isFront ? Mathf.Max(high, bent) : 0f;
        if (paws > 0f)
        {
            float rub = bent * 0.003f * Mathf.Sin((Time.time + seed) * 23f + i);
            Vector3 held = bent > high ? places[Head] + head * new Vector3(i == 0 ? -0.009f : 0.009f, -0.027f + rub, 0.036f) : places[Chest] + turns[Chest] * new Vector3(i == 0 ? -0.012f : 0.012f, -0.036f, 0.014f);
            foot = Vector3.Lerp(foot, held, paws);
            flat = Quaternion.Slerp(flat, head * Quaternion.Euler(40f, i == 0 ? 25f : -25f, 0f), paws);
        }
        places[leg] = top;
        turns[leg] = Quaternion.FromToRotation(yaw * (Rest[leg + 1] - Rest[leg]), foot - top) * yaw;
        places[leg + 1] = foot;
        turns[leg + 1] = flat;
    }

    static Quaternion Look(Vector3 way, Vector3 ahead) => Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > 0.7f ? (way.y > 0f ? -ahead : ahead) : Vector3.up);

    // This one stays where it is until the one before it takes it along; never bent further than so many degrees from where that one points.
    static Vector3 Pull(Vector3 place, Vector3 by, Vector3 straight, float length, float most)
    {
        Vector3 way = place - by;
        way.y = 0f;
        if (way.sqrMagnitude < 1e-8f) way = straight;
        way.Normalize();
        float angle = Vector3.SignedAngle(straight, way, Vector3.up);
        if (Mathf.Abs(angle) > most) way = Quaternion.Euler(0f, Mathf.Sign(angle) * most, 0f) * straight;
        Vector3 to = by + way * length;
        // The floor is the same for all of it.
        to.y = Mathf.MoveTowards(place.y, by.y, length * 0.25f);
        return to;
    }

    public void LetGo() => gameObject.SetActive(false);
}
