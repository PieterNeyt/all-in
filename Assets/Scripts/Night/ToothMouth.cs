using System;
using UnityEngine;

// One mouth that has grown over a door. Bones: those of ToothShape, then the skin behind the teeth in two halves, then the tongue. It has no eyes, but it knows where you are.
public class ToothMouth : MonoBehaviour
{
    public const int Skins = 2, Tongues = 10;
    // From where it smells somebody, and how far its tongue gets.
    const float Smells = 3.4f, Reaches = 0.62f, Snap = 0.12f;

    static readonly float[] gapes = { 0f, 0f, 0.1f, 0.07f, 0.3f, 0f, 0.5f, 0f, 0.8f, 0.2f, 1.75f, 0.18f, 1.98f, 0f, 2.1f, 0f, 2.32f, 0.2f, 2.52f, 0f, 2.68f, 0f, 2.9f, 0.23f, 3.1f, 0f, 3.26f, 0f, 3.5f, 0.27f, 3.7f, 0f, 3.86f, 0f, 4.04f, 0.15f, 4.2f, 0f, 4.8f, 0f, 5.1f, 0.06f, 5.7f, 0.5f, 6.2f, 0.62f };
    static readonly float[] slides = { 2.1f, 0f, 2.32f, 0.07f, 2.52f, 0.05f, 2.68f, -0.05f, 2.9f, -0.09f, 3.1f, -0.06f, 3.26f, 0.06f, 3.5f, 0.1f, 3.7f, 0.07f, 3.86f, -0.05f, 4.04f, -0.06f, 4.25f, 0f };
    // A little too far, and back.
    static readonly float[] tears = { 5.55f, 0f, 5.75f, 0.1f, 6.42f, 1.05f, 6.85f, 0.965f, 7.4f, 1f };
    static readonly float[] curls = { 0f, 0f, 0.1f, 16f, 0.4f, 0f, 0.8f, 7f, 1.7f, 9f, 2f, 0f, 2.5f, 10f, 3.1f, 12f, 3.7f, 15f, 4.25f, 2f, 4.8f, 0f, 5.7f, 20f };
    // When its teeth meet, and when they grind.
    static readonly float[] bites = { 2.52f, 3.1f, 3.7f, 4.2f };

    public Transform[] Bones;
    public SkinnedMeshRenderer Skin;
    public GameObject Gold;
    public DemonSlime Slime;
    // For every end of a thread: its bone, and where on it.
    public int[] Ends;
    public Vector3[] Tips;
    // Beside the opening, once it is open.
    public GameObject Solid;

    Func<int, Vector3> threads;
    Vector3 tip, tipSpeed;
    float near, watched, before = -1f, passed, drips = 2f;

    public Vector3 HoleAt => Bones[ToothShape.Hole].TransformPoint(0f, 0.3f, 0.1f);
    public Transform HoleBone => Bones[ToothShape.Hole];

    void Awake() => threads = i => Slime.Filter.transform.InverseTransformPoint(Bones[Ends[i]].TransformPoint(Tips[i]));

    // Fed is that of LocksState. Passing: how far the door behind it stands open while it is locked, which only he can do. Smelled: who stands closest, seen from here.
    public void Show(float delta, bool isOpen, float fed, float passing, bool isWorkedOn, Vector3? smelled)
    {
        // The tooth stays in.
        bool isFed = isOpen || fed >= 0f;
        if (Gold.activeSelf != isFed) Gold.SetActive(isFed);
        bool isChewing = fed >= 0f, isDone = isOpen && !isChewing;
        if (Solid.activeSelf != isDone) Solid.SetActive(isDone);
        near = Mathf.MoveTowards(near, smelled.HasValue && !isWorkedOn && !isChewing ? 1f : 0f, delta * 1.4f);
        // It loses interest now and then, and then comes back to it.
        watched = Mathf.Clamp01(1.5f * Mathf.PerlinNoise(Time.time * 0.23f, transform.position.x) - 0.12f) * near;
        float time = Time.time, breath = Mathf.Sin(time * 1.5f);
        var now = new ToothShape.Stance { Breath = breath, Wave = -1f, Gape = 0.016f + 0.012f * breath + 0.19f * Mathf.SmoothStep(0f, 1f, watched * 1.6f), Curl = 3f * breath + 6f * near };
        if (isWorkedOn) (now.Gape, now.Shiver, now.Curl) = (0.012f, 0.0035f, 9f);
        if (isDone) now.Torn = 1f;
        if (isChewing) Chews(ref now, fed, delta);
        else if (!isOpen) Lets(ref now, passing);
        for (int i = 0; i < ToothShape.Count; i++)
        {
            ToothShape.Place(i, now, out Vector3 at, out Quaternion turn, out float size);
            Bones[i].SetLocalPositionAndRotation(at, turn);
            Bones[i].localScale = Vector3.one * size;
        }
        Stretch(now);
        Lick(now, isChewing ? fed : -1f, isDone, smelled, delta);
        Slime.Show(delta, threads, 1f);
        Sound(delta, isDone, isChewing);
        before = isChewing ? fed : -1f;
    }

    bool Is(float fed, float moment) => before < moment && fed >= moment && fed - moment < 0.5f;

    void Chews(ref ToothShape.Stance now, float fed, float delta)
    {
        (now.Gape, now.Slide, now.Torn, now.Curl) = (LockAct.Track(gapes, fed), LockAct.Track(slides, fed), LockAct.Track(tears, fed), LockAct.Track(curls, fed));
        // Teeth over teeth.
        float grinds = 0f;
        foreach (float bite in bites) grinds += Mathf.Exp(-Mathf.Pow((fed - bite - 0.06f) / 0.09f, 2f));
        now.Slide += 0.012f * grinds * Mathf.Sin(fed * 60f);
        now.Lift = 0.02f * grinds;
        now.Shiver = 0.006f * Mathf.Exp(-fed * 9f) + 0.004f * grinds + 0.005f * Mathf.Clamp01((fed - 5f) / 0.7f) * Mathf.Clamp01((6.4f - fed) / 0.4f) + 0.003f * Mathf.Clamp01((fed - 1.75f) / 0.1f) * Mathf.Clamp01((2.1f - fed) / 0.1f);
        now.Wave = fed > ToothTimes.Swallows && fed < ToothTimes.Yawns + 0.2f ? Mathf.Lerp(1.15f, -0.15f, (fed - ToothTimes.Swallows) / (ToothTimes.Yawns + 0.2f - ToothTimes.Swallows)) : -1f;
        now.Breath *= 0.3f;

        Vector3 middle = transform.TransformPoint(0f, ToothShape.Bite, 0.2f);
        if (Is(fed, 0.02f)) Mixer.Here.Play("Mouth takes tooth", HoleAt, 0.9f);
        if (Is(fed, ToothTimes.Tastes)) Mixer.Here.Play("Mouth tastes", middle, 0.8f);
        for (int i = 0; i < bites.Length; i++)
        {
            if (!Is(fed, bites[i] - 0.06f)) continue;
            Mixer.Here.Play("Mouth grinds", middle, 0.75f + 0.08f * i);
            LockActs.Now.Splinter(transform, 5 + 2 * i);
        }
        if (Is(fed, ToothTimes.Swallows)) Mixer.Here.Play("Mouth swallows", middle, 0.9f);
        if (Is(fed, ToothTimes.Yawns)) Mixer.Here.Play("Mouth yawns", middle, 1f);
        if (Is(fed, ToothTimes.Tears))
        {
            Mixer.Here.Play("Mouth tears", middle, 1f);
            LockActs.Now.Splinter(transform, 24);
        }
        if (Is(fed, 7.2f)) Mixer.Here.Play("Mouth sighs", middle, 0.8f);
    }

    // He puts his fingers between the teeth and it gives way, and snaps shut behind him.
    void Lets(ref ToothShape.Stance now, float passing)
    {
        float was = passed;
        passed = passing;
        if (passing <= 0f && was <= 0f) return;
        now.Torn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(passing * 1.5f));
        now.Gape = Mathf.Max(now.Gape, 0.5f * Mathf.Clamp01(passing * 5f));
        now.Curl = 20f * Mathf.Clamp01(passing * 5f);
        if (was <= 0f) Mixer.Here.Play("Mouth tears", transform.TransformPoint(0f, ToothShape.Bite, 0.2f), 0.7f);
        if (was > Snap && passing <= Snap) Mixer.Here.Play("Mouth snaps", transform.TransformPoint(0f, ToothShape.Bite, 0.2f), 1f);
    }

    // The dark skin behind the teeth tears from the middle and shrinks into the corners.
    void Stretch(in ToothShape.Stance now)
    {
        float torn = Mathf.Clamp01(now.Torn * 1.15f), tall = 1f + 0.5f * now.Gape + 1.1f * Mathf.Sin(Mathf.PI * 0.6f * torn);
        for (int i = 0; i < Skins; i++)
        {
            Transform half = Bones[ToothShape.Count + i];
            float side = i == 0 ? -1f : 1f;
            half.localPosition = new Vector3(side * Mathf.Lerp(ToothShape.CornerX, 1.5f, torn), ToothShape.Bite, -0.035f);
            half.localScale = new Vector3(Mathf.Lerp(1f, 0.02f, Mathf.Pow(torn, 0.8f)), Mathf.Lerp(tall, 0.6f, torn * torn), 1f);
        }
    }

    // ---- The tongue

    void Lick(in ToothShape.Stance now, float fed, bool isDone, Vector3? smelled, float delta)
    {
        float time = Time.time, torn = Mathf.Clamp01(now.Torn);
        Vector3 hole = transform.InverseTransformPoint(HoleAt), wants = new Vector3(0.3f * Mathf.Sin(time * 0.7f), ToothShape.Bite, 0.02f);
        float quick = 9f;
        if (fed >= 0f && fed < ToothTimes.Chews)
        {
            // Around the new tooth, twice, slowly down along it and gone.
            float t = Mathf.InverseLerp(ToothTimes.Tastes + 0.1f, 1.72f, fed), turn = t * 11f;
            if (t > 0f && t < 1f) (wants, quick) = (hole + new Vector3(0.13f * Mathf.Sin(turn), 0.12f * Mathf.Cos(turn) - 0.12f * t, 0.13f), 16f);
        }
        else if (fed > ToothTimes.Yawns && fed < ToothTimes.Tears + 0.35f) wants = new Vector3(0.1f, ToothShape.Bite + 0.05f + 0.02f * Mathf.Sin(time * 23f), 0.42f);
        else if (fed < 0f && !isDone && torn <= 0f && watched > 0.1f && smelled.HasValue)
        {
            // Along the teeth to wherever he stands, never as far as his face.
            Vector3 to = smelled.Value, way = to - new Vector3(Mathf.Clamp(to.x * 0.7f, -0.8f, 0.8f), ToothShape.Bite, 0.1f);
            wants = to - way + Vector3.ClampMagnitude(way, Mathf.Min(Reaches * watched + 0.12f, way.magnitude - 0.25f));
            wants += new Vector3(0.05f * Mathf.Sin(time * 3.1f), 0.06f * Mathf.Sin(time * 4.3f), 0f) * watched;
        }
        // Torn open it hangs out beside the opening, down to the floor.
        Vector3 lies = new Vector3(1.5f + 0.05f * Mathf.Sin(time * 0.6f), 0.07f + 0.05f * Mathf.Max(0f, Mathf.Sin(time * 0.43f)), 0.66f + 0.05f * Mathf.Sin(time * 0.9f));
        if (smelled.HasValue && isDone) lies += new Vector3(Mathf.Clamp(smelled.Value.x - 1.4f, 0f, 0.25f), 0.12f + 0.06f * Mathf.Sin(time * 2.6f), Mathf.Clamp(smelled.Value.z - 0.66f, -0.1f, 0.25f)) * near;
        wants = Vector3.Lerp(wants, lies, torn);
        // As good as heavy: it swings on a little.
        float step = Mathf.Min(delta, 0.03f);
        tipSpeed += ((wants - tip) * (quick * quick) - tipSpeed * (quick * 1.3f)) * step;
        tip += tipSpeed * step;
        if ((tip - wants).sqrMagnitude > 4f) (tip, tipSpeed) = (wants, Vector3.zero);

        Vector3 from = Vector3.Lerp(new Vector3(tip.x * 0.35f, ToothShape.Bite - 0.04f, -0.06f), new Vector3(1.47f, 0.98f, 0.03f), torn);
        Vector3 past = Vector3.Lerp(new Vector3(tip.x * 0.75f, ToothShape.Bite + 0.005f, Mathf.Min(0.17f, tip.z)), new Vector3(1.47f, 0.74f, 0.42f), torn), end = tip;
        Vector3 bend = past + (past - from) * 0.35f + Vector3.down * (0.06f * Mathf.Clamp01(tip.z * 3f));
        Vector3 last = from - (past - from) * 0.1f;
        for (int i = 0; i < Tongues; i++)
        {
            float t = i / (Tongues - 1f), u = 1f - t;
            Vector3 at = u * u * u * from + 3f * u * u * t * past + 3f * u * t * t * bend + t * t * t * end, along = at - last;
            at += transform.InverseTransformDirection(transform.right) * (0.012f * Mathf.Sin(time * 5f - i * 0.8f) * t);
            Bones[ToothShape.Count + Skins + i].SetLocalPositionAndRotation(at, Quaternion.LookRotation(along.sqrMagnitude > 1e-8f ? along : Vector3.forward, Vector3.Lerp(Vector3.up, Vector3.forward, torn * 0.5f * u)));
            last = at;
        }
    }

    // ---- What one hears of it when nothing happens

    void Sound(float delta, bool isDone, bool isChewing)
    {
        if (isChewing) return;
        Mixer.Here.Keep("Mouth breathes", transform, isDone ? 0.22f : 0.3f + 0.2f * near, isDone ? 0.85f : 1f);
        if ((drips -= delta) > 0f) return;
        drips = UnityEngine.Random.Range(1.6f, 6f);
        Mixer.Here.Play("Mouth drips", transform.TransformPoint(0f, 0.1f, 0.3f), 0.35f);
    }
}
