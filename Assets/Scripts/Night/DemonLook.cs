using System;
using UnityEngine;

// Owner: demon. How he looks: from the host to the demon, on the prefab Assets/Models/The Demon.prefab. Knows nothing of rooms or rules.
// After everybody has moved, also the player whose view he takes.
[DefaultExecutionOrder(45)]
public class DemonLook : MonoBehaviour
{
    // Unpacked at the start, because nothing may stutter when he screams.
    public static readonly string[] Sounds = { "Demon screams", "Demon breath", "Demon step", "Demon step wood", "Demon step stone", "Demon step carpet", "Demon step tiles", "Demon step water", "Demon step blood", "Demon horns", "Demon growls", "Host step", "Body dragged", "Heartbeat", "Breathing close", "Whispers behind", "Host hums" };
    const float Gapes = 0.7f, Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;
    // The lamp: close to his face in the scare, then faint and wide over the floor. In seconds: how slowly your eyes open again.
    const float ScareRange = 2.2f;
    // Up to how many metres he is as loud as right beside you, and what cracks in the scare when somebody wants fewer. In degrees: how far an eye goes in the scare.
    const float Carries = 5f, CuesOfFewer = 0.5f, EyeGoes = 38f;
    // How bloody he is at the start of a night and at its end, and how much more after everybody he gets. How many of his steps leave a drop.
    const float BloodBegins = 0.06f, BloodOfOne = 0.15f, Drips = 0.3f;
    public const float BloodEnds = 0.8f;
    // Light Layers: the lamps of the castle, his own two lamps, and no lamp at all.
    public const uint Lamps = 1, Own = 2, Unlit = 4;

    public Walker Walker;
    public DemonPart[] Parts;
    public DemonJoint[] Joints;
    public Transform Chest, Neck, Hat;
    public Transform[] Eyes;
    public Light Lamp;
    // Only lights him, beside and above whoever looks, so that he is a figure in any dark.
    public Light Sheen;
    // Which of the parts is his mouth, where the slime hangs, and what is only there in the scare.
    public int Mouth;
    public DemonPart Flesh;
    public DemonSlime Slime;
    public DemonSplash Splash;
    // A black ball that closes round whoever he has, so that only he is left.
    public MeshRenderer Shade;
    public DemonDrops Drops;
    public DemonTurn.Things Turn;

    static readonly int Dimmed = Shader.PropertyToID("_Dimmed");
    MeshRenderer[] skins;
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
    // Dragged: metres from lamp to lamp, and how many he went.
    HunterMood mood, moodBefore;
    DemonAct act;
    float danger = -1f, wanted, open, hatGone = -1f, untilDart, untilGrowl, jerk, untilJerk, criesAt, criesUntil;
    // How much every joint goes with his left side.
    float[] shares;
    int caught;

    // A foot or a hand of him came down, where he can be heard himself.
    public event Action Stepped;
    public bool IsScaring => scare != null;
    // Whoever plays here is the one he drags. Set by the hunter, every frame.
    // The room he is in. Set by the hunter, every frame.
    [NonSerialized] public Transform Room;
    // How far his smile has grown too wide, from 0 to 1. Set by NightStare.
    [NonSerialized] public float Grins;
    float Blood => Settings.Gore.IsOn ? Mathf.Lerp(BloodBegins, BloodEnds, danger) + BloodOfOne * caught : 0f;
    // Where he has the ankle of whoever he drags.

    void Awake()
    {
        gait = new DemonGait(Walker, GetHashCode());
        gait.Lands += Land;
        (hatAt, hatTurn) = (Hat.localPosition, Hat.localRotation);
        shares = Array.ConvertAll(Joints, joint => DemonHalf.Share(joint.Joint.name));
        Flesh.Show(1f, 1f);
        skins = Array.FindAll(GetComponentsInChildren<MeshRenderer>(true), skin => (skin.renderingLayerMask & Own) != 0);
        Splash.Prepare();
    }

    void Start() => Mixer.Here.Prepare(Sounds);

    // After the film of NightTurn: the next frame he is at once as the night says.
    public void Forget()
    {
        danger = -1f;
        gait.Forget();
    }

    // The next night.
    public void Wash()
    {
        caught = 0;
        Drops.Clean();
    }

    // 0 is the host as everybody knows him, 1 the whole demon. Goes smoothly.
    public void Become(float danger)
    {
        wanted = Mathf.Clamp01(danger);
        // The first time he simply is there.
        if (this.danger < 0f) Change(wanted, false);
    }

    // Only his face: what is heard is up to HourScream. In seconds from now.
    public void Cry(float after, float lasts) => (criesAt, criesUntil) = (Time.time + after, Time.time + after + lasts);

    // Every frame, by the hunter: metres per second in the world, and where his eyes go.
    public void Move(Vector3 speed, Vector3 lookAt, HunterMood mood, DemonAct act = default)
    {
        this.act = act;
        if (mood == HunterMood.Drags && this.mood != HunterMood.Drags) caught++;
        (this.speed, this.lookAt, this.mood) = (speed, lookAt, mood);
    }

    // The scare, only on the computer of whoever is taken: 2 seconds that end in black, then done.
    public void Scare(Camera view, Action done) => Scare(view, done, ScareAct.Next(wanted));

    public void Scare(Camera view, Action done, ScareAct act)
    {
        if (scare != null) throw new InvalidOperationException("He already has somebody.");
        (this.view, this.done) = (view, done);
        (viewBefore, clearBefore, backBefore, seenBefore) = (view.transform.localRotation, view.clearFlags, view.backgroundColor, view.cullingMask);
        bool isFewer = !Settings.JumpScares.IsOn;
        scare = new DemonScare(act, Walker, view, danger, Settings.CalmCamera.IsOn, isFewer, Settings.FewFlashes.IsOn);
        Splash.Filter.gameObject.SetActive(act.Spits && !isFewer);
        Alone(true);
        // Whoever wants fewer hears no scream.
        bool isGrowl = isFewer && act.Spits;
        Mixer.Here.Frighten(isGrowl ? "Demon growls" : act.Sound, act.Main, null, isGrowl ? 1f : act.Loud);
    }

    // In the scare no lamp of the castle shines on him, and nothing is behind him.
    void Alone(bool isAlone)
    {
        foreach (MeshRenderer skin in skins) skin.renderingLayerMask = isAlone ? Own : Own | Lamps;
        Sheen.enabled = !isAlone;
        Shade.gameObject.SetActive(isAlone);
    }

    void LateUpdate()
    {
        // Nobody has said yet how he is.
        if (danger < 0f) return;
        float delta = Time.deltaTime;
        // One frame later than done: by then everybody lies where he belongs.
        if (scare != null && scare.IsOver) Finish();
        if (scare != null)
        {
            Frighten(delta);
            return;
        }
        if (danger != wanted) Change(Mathf.MoveTowards(danger, wanted, Changes * delta), true);
        if ((transform.position - last).sqrMagnitude > 4f) gait.Forget();
        last = transform.position;
        // His mouth hangs open while he hunts, and moves with his breath.
        float wild = Mathf.InverseLerp(0.45f, 1f, danger), gapes = mood == HunterMood.Drags && Vector3.Dot(lookAt - transform.position, transform.forward) < 0f ? 0.7f : mood == HunterMood.Hunts ? 0.5f : mood == HunterMood.Waits ? 0f : 0.2f;
        bool isCrying = Time.time >= criesAt && Time.time < criesUntil;
        open = Mathf.Lerp(open, isCrying ? 0.95f + 0.05f * Mathf.Sin(Time.time * 41f) : wild * (gapes + 0.09f * Mathf.Sin(gait.Breath * 2f * Mathf.PI)), 1f - Mathf.Exp((isCrying ? -16f : -7f) * delta));
        Shape(Mathf.Clamp01(open + Jerk(delta, wild)));
        gait.Show(delta, danger, speed, lookAt, mood, act);
        Slime.Show(delta, Parts[Mouth], danger);
        Breathe();
        Stare(delta);
        Growl(delta);
        Sound();
        DropHat(delta);
        Shine();
    }

    void Shine()
    {
        Vector3 way = Vector3.ProjectOnPlane(Crew.Now.View.transform.position - transform.position, Vector3.up).normalized;
        Sheen.transform.position = transform.position + way * 1.3f + Vector3.Cross(Vector3.up, way) * 0.9f + Vector3.up * 2.4f;
        // His clothes get darker and he gets larger.
        Sheen.intensity = Mathf.Lerp(3f, 5f, danger);
    }

    // Also when he is gone in the middle of it, the picture and the player have to come back.
    void OnDisable()
    {
        if (scare == null || view == null) return;
        if (!scare.IsOver) done();
        GiveBack();
    }

    void Change(float now, bool isSeen)
    {
        // The first horn comes beside the hat, and with the second one it has to go.
        if (isSeen && danger < HourRules.Half && now >= HourRules.Half) Mixer.Here.Play("Demon horns", Neck.position, 1f).minDistance = Carries;
        if (danger < Breaks && now >= Breaks)
        {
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
        float blood = Blood, right = DemonHalf.Right(danger), left = DemonHalf.Left(danger);
        foreach (DemonPart part in Parts)
        {
            (part.Blood, part.Grins) = (blood, Grins);
            part.Show(right, left, mouth);
        }
        for (int i = 0; i < Joints.Length; i++) Joints[i].Show(right, left, shares[i]);
        // What is behind his teeth, only while there is something to see of it.
        bool isWide = mouth > Gapes || scare != null;
        if (Flesh.Filter.gameObject.activeSelf != isWide) Flesh.Filter.gameObject.SetActive(isWide);
        if (isWide) Flesh.Show(right, left, mouth);
        Chest.localRotation = DemonGait.ChestLies;
        Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
    }

    // Something pulls at his jaw.
    float Jerk(float delta, float wild)
    {
        jerk = Mathf.Lerp(jerk, 0f, 1f - Mathf.Exp(-11f * delta));
        untilJerk -= delta;
        if (untilJerk > 0f || mood == HunterMood.Waits) return jerk;
        (jerk, untilJerk) = (UnityEngine.Random.Range(0.06f, 0.2f) * wild, UnityEngine.Random.value < 0.4f ? 0.13f : UnityEngine.Random.Range(0.6f, 3f));
        return jerk;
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
        if (untilDart <= 0f) (dart, untilDart) = (UnityEngine.Random.insideUnitSphere * Mathf.Lerp(2f, 5f, danger), UnityEngine.Random.Range(0.3f, 1.6f) * Mathf.Lerp(1f, 0.4f, danger));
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
            AudioSource growl = Mixer.Here.Play("Demon growls", Walker.Head.position, Mathf.Lerp(0.7f, 1f, danger));
            (growl.pitch, growl.minDistance) = (Mathf.Lerp(1.15f, 0.9f, danger), Carries);
            untilGrowl = 4f;
        }
        moodBefore = mood;
    }

    void Sound()
    {
        // Close by you hear him, also when he stands still.
        float near = Mathf.Clamp01((BreathFar - Vector3.Distance(Crew.Now.View.transform.position, Walker.Head.position)) / 2f);
        if (near > 0f && mood != HunterMood.Away) Mixer.Here.Keep("Demon breath", Walker.Head, near * Mathf.Lerp(0.35f, 0.7f, danger) * Settings.BodyLoudness, Mathf.Lerp(1.12f, 0.88f, danger) * (mood == HunterMood.Hunts ? 1.25f : 1f));
    }

    public static string StepOn(Floor floor) => "Demon step " + floor.ToString().ToLowerInvariant();

    // First a man on one heel, later something that weighs as much as a horse.
    void Land(Vector3 at)
    {
        Stepped?.Invoke();
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(1f, 0.4f, danger) * Settings.BodyLoudness).minDistance = Carries;
        if (danger >= DemonPart.Stages[1] && Settings.Gore.IsOn && UnityEngine.Random.value < Drips) Drops.Leave(at, Room);
        if (danger <= 0.2f) return;
        AudioSource step = Mixer.Here.Play(StepOn(Mixer.Here.FloorAt(at)), at, Mathf.Lerp(0.45f, 1f, (danger - 0.2f) / 0.8f) * Settings.BodyLoudness);
        (step.pitch, step.minDistance) = (Mathf.Lerp(1.2f, 0.85f, danger) * UnityEngine.Random.Range(0.93f, 1.07f), Carries);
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
        scare.KeepOut(Parts, turn, delta);
        while (scare.Hear(out string cue, out float loud)) Mixer.Here.Play(cue, Walker.Head.position, Settings.JumpScares.IsOn ? loud : loud * CuesOfFewer).minDistance = Carries;
        Slime.Show(delta, Parts[Mouth], danger);
        if (Splash.Filter.gameObject.activeSelf) Splash.Show(scare.SinceMain, view.transform.position, turn);
        Shade.transform.position = view.transform.position;
        Shade.transform.localScale = Vector3.one * scare.Seen;
        // After the clock, that sets it every frame.
        Shader.SetGlobalFloat(Dimmed, scare.Dark);
        for (int i = 0; i < Eyes.Length; i++)
        {
            // Askew along with his head, and never out of its socket.
            Quaternion head = Walker.Head.rotation;
            Eyes[i].rotation = Quaternion.RotateTowards(head, Quaternion.LookRotation(view.transform.position - Eyes[i].position, head * Vector3.up), EyeGoes) * scare.Dart(i);
            Eyes[i].localScale = Vector3.one * scare.Bulge;
        }
        (Lamp.enabled, Lamp.range, Lamp.intensity, Lamp.transform.position) = (true, ScareRange, scare.Light, scare.LampAt);
        view.transform.rotation = turn;
        NightEyes.Now.Hold(scare.Shut);
        // Whoever hears it may put you elsewhere while the eyes are still shut.
        if (scare.IsOver) done();
    }

    void Finish()
    {
        GiveBack();
        Change(wanted, false);
        gait.Forget();
    }

    void GiveBack()
    {
        view.transform.localRotation = viewBefore;
        foreach (Transform eye in Eyes) eye.localScale = Vector3.one;
        Splash.Filter.gameObject.SetActive(false);
        Alone(false);
        Shader.SetGlobalFloat(Dimmed, 0f);
        (view.clearFlags, view.backgroundColor, view.cullingMask, Lamp.enabled) = (clearBefore, backBefore, seenBefore, false);
        (scare, open) = (null, 0f);
    }
}
