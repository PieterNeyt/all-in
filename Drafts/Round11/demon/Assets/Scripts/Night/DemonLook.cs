using System;
using UnityEngine;

// Owner: demon. How he looks: from the host to the demon, on the prefab Assets/Models/The Demon.prefab. Knows nothing of rooms or rules.
// After everybody has moved, also the player whose view he takes.
[DefaultExecutionOrder(45)]
public class DemonLook : MonoBehaviour
{
    // Unpacked at the start, because nothing may stutter when he screams.
    public static readonly string[] Sounds = { "Demon screams", "Demon breath", "Demon step", "Demon horns", "Demon growls", "Host step" };
    const float Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;

    public Walker Walker;
    public DemonPart[] Parts;
    public DemonJoint[] Joints;
    public Transform Chest, Neck, Hat;
    public Transform[] Eyes;
    public Light Lamp;

    DemonGait gait;
    DemonScare scare;
    Action done;
    Camera view;
    Quaternion viewBefore;
    CameraClearFlags clearBefore;
    Color backBefore;
    int seenBefore;
    Vector3 speed, lookAt, hatAt, dart, last;
    Quaternion hatTurn;
    HunterMood mood, moodBefore;
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl;

    public bool IsScaring => scare != null;
    // The hand that drags whoever he has.
    public Transform Hand => Walker.Arms[1].End;

    void Awake()
    {
        gait = new DemonGait(Walker, GetHashCode());
        gait.Lands += Land;
        (hatAt, hatTurn) = (Hat.localPosition, Hat.localRotation);
    }

    void Start() => Mixer.Here.Prepare(Sounds);

    // 0 is the host as everybody knows him, 1 the whole demon. Goes smoothly.
    public void Become(float danger)
    {
        wanted = Mathf.Clamp01(danger);
        // The first time he simply is there.
        if (this.danger < 0f) Change(wanted, false);
    }

    // Every frame, by the hunter: metres per second in the world, and where his eyes go.
    public void Move(Vector3 speed, Vector3 lookAt, HunterMood mood) => (this.speed, this.lookAt, this.mood) = (speed, lookAt, mood);

    // The scare, only on the computer of whoever is taken: 2 seconds that end in black, then done.
    public void Scare(Camera view, Action done)
    {
        if (scare != null) throw new InvalidOperationException("He already has somebody.");
        (this.view, this.done) = (view, done);
        (viewBefore, clearBefore, backBefore, seenBefore) = (view.transform.localRotation, view.clearFlags, view.backgroundColor, view.cullingMask);
        bool isFewer = !Settings.JumpScares.IsOn;
        scare = new DemonScare(Walker, view.transform, danger, Settings.CalmCamera.IsOn, isFewer);
        Mixer.Here.Frighten(isFewer ? "Demon growls" : "Demon screams", DemonScare.Silence);
    }

    void LateUpdate()
    {
        // Nobody has said yet how he is.
        if (danger < 0f) return;
        float delta = Time.deltaTime;
        if (scare != null)
        {
            Frighten(delta);
            return;
        }
        if (danger != wanted) Change(Mathf.MoveTowards(danger, wanted, Changes * delta), true);
        if ((transform.position - last).sqrMagnitude > 4f) gait.Forget();
        last = transform.position;
        // His mouth hangs open while he hunts, and moves with his breath.
        float wild = Mathf.InverseLerp(0.45f, 1f, danger), gapes = mood == HunterMood.Hunts ? 0.5f : mood == HunterMood.Waits ? 0f : 0.2f;
        open = Mathf.Lerp(open, wild * (gapes + 0.09f * Mathf.Sin(gait.Breath * 2f * Mathf.PI)), 1f - Mathf.Exp(-7f * delta));
        Shape(open);
        gait.Show(delta, danger, speed, lookAt, mood);
        Breathe();
        Stare(delta);
        Growl(delta);
        Sound();
        DropHat(delta);
    }

    void Change(float now, bool isSeen)
    {
        // The horns come through, and the hat has to go.
        if (danger < Breaks && now >= Breaks)
        {
            if (isSeen) Mixer.Here.Play("Demon horns", Neck.position, 1f);
            hatGone = 0f;
            Hat.gameObject.SetActive(isSeen);
        }
        else if (now < Breaks && hatGone >= 0f)
        {
            hatGone = -1f;
            Hat.gameObject.SetActive(true);
            Hat.SetLocalPositionAndRotation(hatAt, hatTurn);
        }
        danger = now;
    }

    void Shape(float mouth)
    {
        foreach (DemonPart part in Parts) part.Show(danger, mouth);
        foreach (DemonJoint joint in Joints) joint.Show(danger);
        Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
    }

    void Breathe()
    {
        float air = Mathf.Sin(gait.Breath * 2f * Mathf.PI), much = Mathf.Lerp(0.008f, 0.035f, danger);
        Chest.localScale = new Vector3(1f + air * much * 0.6f, 1f + air * much * 0.3f, 1f + air * much);
    }

    // The eyes are there before the head, and never quite still.
    void Stare(float delta)
    {
        untilDart -= delta;
        if (untilDart <= 0f) (dart, untilDart) = (UnityEngine.Random.insideUnitSphere * Mathf.Lerp(2f, 5f, danger), UnityEngine.Random.Range(0.3f, 1.6f));
        foreach (Transform eye in Eyes)
        {
            Vector3 way = Quaternion.Inverse(Walker.Head.rotation) * (lookAt - eye.position);
            eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(way), 24f) * Quaternion.Euler(dart);
        }
    }

    // The moment he sees you.
    void Growl(float delta)
    {
        untilGrowl -= delta;
        if (mood == HunterMood.Hunts && moodBefore != HunterMood.Hunts && untilGrowl <= 0f)
        {
            Mixer.Here.Play("Demon growls", Walker.Head.position, Mathf.Lerp(0.55f, 1f, danger)).pitch = Mathf.Lerp(1.15f, 0.9f, danger);
            untilGrowl = 4f;
        }
        moodBefore = mood;
    }

    void Sound()
    {
        // Close by you hear him, also when he stands still.
        float near = Mathf.Clamp01((BreathFar - Vector3.Distance(Crew.Now.View.transform.position, Walker.Head.position)) / 2f);
        if (near > 0f && mood != HunterMood.Away) Mixer.Here.Keep("Demon breath", Walker.Head, near * Mathf.Lerp(0.35f, 1f, danger), Mathf.Lerp(1.12f, 0.88f, danger) * (mood == HunterMood.Hunts ? 1.25f : 1f));
    }

    // First a man on one heel, later something that weighs as much as a horse.
    void Land(Vector3 at)
    {
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(0.8f, 0.3f, danger));
        if (danger > 0.2f) Mixer.Here.Play("Demon step", at, Mathf.Lerp(0f, 1f, (danger - 0.1f) / 0.9f)).pitch = Mathf.Lerp(1.2f, 0.85f, danger) * UnityEngine.Random.Range(0.93f, 1.07f);
    }

    void DropHat(float delta)
    {
        if (hatGone < 0f || !Hat.gameObject.activeSelf) return;
        hatGone += delta;
        Hat.localPosition = hatAt + new Vector3(0.35f, 0.5f - 1.4f * hatGone, -0.5f) * hatGone;
        Hat.localRotation = hatTurn * Quaternion.Euler(-260f * hatGone, 40f * hatGone, -190f * hatGone);
        if (hatGone > HatFalls) Hat.gameObject.SetActive(false);
    }

    void Frighten(float delta)
    {
        Change(scare.Danger, false);
        Shape(scare.Open);
        Quaternion turn = scare.Show(delta);
        foreach (Transform eye in Eyes) eye.rotation = Quaternion.LookRotation(view.transform.position - eye.position);
        (Lamp.enabled, Lamp.intensity, Lamp.transform.position) = (true, scare.Light, scare.LampAt);
        view.transform.rotation = turn;
        if (scare.IsBlack) (view.cullingMask, view.clearFlags, view.backgroundColor) = (0, CameraClearFlags.SolidColor, Color.black);
        if (scare.IsOver) Finish();
    }

    void Finish()
    {
        // Whoever hears it may put you elsewhere while it is still black.
        done();
        view.transform.localRotation = viewBefore;
        (view.clearFlags, view.backgroundColor, view.cullingMask, Lamp.enabled) = (clearBefore, backBefore, seenBefore, false);
        (scare, open) = (null, 0f);
        Change(wanted, false);
        gait.Forget();
    }
}
