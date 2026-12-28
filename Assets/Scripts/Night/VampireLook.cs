using UnityEngine;

// What is seen and heard of one guest of the crypt on this computer: asleep he is part of his bed, awake he has a whole body. Everything follows from his state.
public class VampireLook : MonoBehaviour
{
    // The body of whoever is awake, hidden.
    public Transform Rig;
    public MeshFilter Skirt;
    // Only there while he sleeps, and only when he does not.
    public GameObject[] Asleep;
    public GameObject Cast;
    public CoffinLid Lid;
    // Whoever pokes him, null when he has nothing to say, and what one bumps into as long as he lies there.
    public Collider Poke, Lies;
    public GameObject Drop;

    const float Follows = 14f, Blends = 0.2f, Jumps = 2f, ShirtFrom = 1.3f, CastFrom = 1.35f, SprayLasts = 1.4f, Attached = 0.52f, TurnsTo = 260f, SniffEvery = 1.5f;
    const float ScratchEvery = 1.8f, Bangs = 2.6f;

    readonly VampirePose now = new VampirePose(), wanted = new VampirePose(), before = new VampirePose();
    readonly VampireFeet feet = new VampireFeet();
    VampireRig rig;
    VampireShirt shirt;
    Renderer[] legs;
    Renderer skirt;
    VampireBed bed;
    Transform room;
    VampireMood shown, was;
    int turns = -1;
    float since, blend = 1f, speed, sprayed = SprayLasts, turn;
    bool hasBitten;
    Vector3 at;
    BlowBlood spray;

    // Where his head is, in the world, for as long as he is awake.
    public Vector3 Head => rig.Head.position;
    public bool IsAwake => Rig.gameObject.activeSelf;
    // From 0, asleep on his pillow, to 1.
    public float Sits { get; private set; }

    public void Begin(VampireBed bed, Transform room)
    {
        (this.bed, this.room) = (bed, room);
        Rig.gameObject.SetActive(true);
        rig = new VampireRig(Rig);
        shirt = new VampireShirt(rig, Skirt);
        skirt = Skirt.GetComponent<Renderer>();
        legs = System.Array.ConvertAll(new[] { rig.UpperLegs[0], rig.UpperLegs[1], rig.LowerLegs[0], rig.LowerLegs[1], rig.Feet[0], rig.Feet[1] }, l => l.GetComponent<Renderer>());
        Rig.gameObject.SetActive(false);
        Cast.SetActive(false);
    }

    void OnDestroy() => shirt?.Forget();

    void Play(string name, Vector3 place, float loud, float pitch = 1f) => Mixer.Here.Play(name, room.TransformPoint(place), loud).pitch = pitch * Random.Range(0.95f, 1.05f);

    // Prey: the body he is after, or null. IsSeen: the crypt stands somewhere.
    public void Show(Vampire one, Player prey, bool isMine, bool isSeen, float delta)
    {
        since += delta;
        if (turns != one.Turns)
        {
            // Whoever comes in later sees him as he is, and hears nothing of what was.
            bool isNew = turns >= 0 && one.Since < 1f;
            turns = one.Turns;
            (was, shown, since, hasBitten) = (shown, one.Mood, one.Since, one.Since >= VampireRules.BiteHits);
            before.Between(now, now, 1f);
            blend = IsAwake && isNew ? 0f : 1f;
            if (isNew && isSeen) Hear(one);
        }
        // Everybody counts for himself, and only listens to the host when that is far off.
        else if (Mathf.Abs(since - one.Since) > 0.4f) since = one.Since;

        Lid.Show(shown == VampireMood.Shut, since, isSeen);
        bool lies = shown == VampireMood.Shut || shown == VampireMood.Sleeps && since >= VampireRules.LiesBack;
        if (IsAwake == lies)
        {
            Rig.gameObject.SetActive(!lies);
            foreach (GameObject part in Asleep) part.SetActive(lies);
            Cast.SetActive(!lies);
            (at, turn) = (one.At, one.Turn);
            feet.Place(at, turn);
        }
        if (Poke != null && Poke.enabled != lies) Poke.enabled = lies;
        bool isIn = lies || shown is VampireMood.Sleeps or VampireMood.Sniffs;
        if (Lies.enabled != isIn) Lies.enabled = isIn;
        Sits = lies ? 0f : 1f;
        if (lies) return;

        Vector3 last = at;
        if ((at - one.At).magnitude > Jumps || shown is VampireMood.Wakes or VampireMood.LiesDown) (at, turn) = (one.At, one.Turn);
        else (at, turn) = (Vector3.Lerp(at, one.At, 1f - Mathf.Exp(-Follows * delta)), Mathf.LerpAngle(turn, one.Turn, 1f - Mathf.Exp(-Follows * delta)));
        Vector3 eyes = prey != null ? room.InverseTransformPoint(prey.Eye.position) : at + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 1.5f, 3f);
        if (shown == VampireMood.Bites && prey != null) HangOn(prey, isMine, delta);
        Vector3 moved = Vector3.ProjectOnPlane(at - last, Vector3.up);
        if (delta > 0f) speed = Mathf.Lerp(speed, moved.magnitude / delta, 1f - Mathf.Exp(-10f * delta));
        if (!isSeen) return;

        if (one.IsOut)
        {
            feet.Step(at, turn, moved, shown is VampireMood.Returns or VampireMood.Cowers ? VampirePoses.SlowStride : VampirePoses.Stride, delta);
            if (feet.Landed >= 0) Play("Vampire steps", feet.At[feet.Landed], shown == VampireMood.Hunts ? 0.7f : 0.3f);
        }
        Pose(one, eyes, prey);
        blend = Mathf.Min(1f, blend + delta / Blends);
        now.Between(before, wanted, Mathf.SmoothStep(0f, 1f, blend));
        rig.Put(now);
        // Under the blanket there is nothing to see of him.
        bool hasLegs = one.IsOut || shown is VampireMood.Wakes && Out > ShirtFrom || shown is VampireMood.LiesDown && Out > ShirtFrom;
        if (skirt.enabled != hasLegs)
        {
            skirt.enabled = hasLegs;
            foreach (Renderer leg in legs) leg.enabled = hasLegs;
        }
        if (hasLegs) shirt.Show(delta);
        // Over his legs as long as he sits, and thrown to the foot when he goes.
        float thrown = one.IsOut ? 1f : hasLegs ? Mathf.SmoothStep(0f, 1f, (Out - CastFrom) / 0.3f) : 0f;
        Cast.transform.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.62f, thrown), Mathf.Lerp(1f, 0.6f, thrown));
        rig.Tail.localRotation = Quaternion.Slerp(rig.Tail.localRotation, Quaternion.Inverse(rig.Head.rotation) * room.rotation * Quaternion.Euler(-12f * speed, turn, 0f), 1f - Mathf.Exp(-5f * delta));
        Bleed(prey, delta);
    }

    // How far he is out of his bed, in seconds of VampirePoses.Climb.
    float Out => shown == VampireMood.Wakes ? was == VampireMood.Sniffs ? Mathf.Max(VampireRules.SitsUp, since) : since
        : shown == VampireMood.LiesDown ? VampireRules.ClimbsFor * (1f - Mathf.SmoothStep(0f, 1f, since / VampireRules.GoesInFor))
        : shown == VampireMood.Sleeps ? VampireRules.SitsUp * (1f - Mathf.SmoothStep(0f, 1f, since / VampireRules.LiesBack)) : 0f;

    void Pose(Vampire one, Vector3 eyes, Player prey)
    {
        switch (shown)
        {
            case VampireMood.Sleeps: case VampireMood.Wakes: case VampireMood.LiesDown: VampirePoses.Climb(wanted, bed, Out, eyes); break;
            case VampireMood.Sniffs:
                VampirePoses.Sniff(wanted, bed, since, eyes);
                if (since % SniffEvery < Time.deltaTime && since > 0.6f && since < VampireRules.SniffsFor - 0.5f) Play("Vampire sniffs", wanted.Hips + Vector3.up * 0.7f, 0.8f);
                break;
            case VampireMood.Hunts: VampirePoses.Hunt(wanted, feet, at, turn, since, speed, eyes); break;
            case VampireMood.Cowers: VampirePoses.Cower(wanted, feet, at, turn, since, eyes); break;
            case VampireMood.Bites: VampirePoses.Bite(wanted, feet, at, turn, since, eyes + Neck()); break;
            case VampireMood.Returns: VampirePoses.Go(wanted, feet, at, turn, since, speed, one.IsFull); break;
            case VampireMood.Seeks:
                if (one.Since < 0f) VampirePoses.Hunt(wanted, feet, at, turn, since, speed, at + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 1.3f, 5f));
                else
                {
                    VampirePoses.Seek(wanted, feet, at, turn, one.Since, eyes);
                    if (one.Since % SniffEvery < Time.deltaTime) Play("Vampire sniffs", at + Vector3.up * 1.5f, 0.9f);
                    if ((one.Since + 0.4f) % ScratchEvery < Time.deltaTime) Play("Vampire scratches", at + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 1.3f, 0.5f), 0.7f);
                }
                break;
        }
    }

    // From the eyes of whom he bites to the side of the throat, seen from him.
    Vector3 Neck() => Quaternion.Euler(0f, turn, 0f) * new Vector3(0.075f, -0.17f, -0.05f);

    // He holds on, also when the other one still slides on. Whoever is bitten looks into it, unless he asked not to be scared.
    void HangOn(Player prey, bool isMine, float delta)
    {
        Vector3 other = room.InverseTransformPoint(prey.transform.position), way = Vector3.ProjectOnPlane(other - at, Vector3.up);
        float lets = Mathf.SmoothStep(0f, 1f, (since - 1.1f) / 0.4f);
        if (way.magnitude > 0.05f)
        {
            Vector3 to = other - way.normalized * (Attached + 0.4f * lets);
            at = Vector3.Lerp(at, new Vector3(to.x, at.y, to.z), 1f - Mathf.Exp(-16f * delta));
            turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }
        if (isMine && since < 0.6f && Settings.JumpScares.IsOn && !Settings.CalmCamera.IsOn)
        {
            Vector3 face = prey.Eye.InverseTransformPoint(rig.Head.TransformPoint(0f, 0.12f, 0f));
            float aside = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, most = TurnsTo * delta;
            prey.Look(new Vector2(Mathf.Clamp(aside, -most, most), 0f));
        }
        if (hasBitten || since < VampireRules.BiteHits) return;
        hasBitten = true;
        sprayed = 0f;
        Play("Vampire bites", at + Vector3.up * 1.4f, isMine && !Settings.JumpScares.IsOn ? 0.5f : 1f);
        if (!isMine) return;
        prey.Stagger(0.9f);
        prey.Nudge(room.TransformDirection(Quaternion.Euler(0f, turn, 0f) * Vector3.forward) * 1.6f);
    }

    void Bleed(Player prey, float delta)
    {
        if (sprayed >= SprayLasts || prey == null) return;
        if (sprayed == 0f)
        {
            if (!Settings.Gore.IsOn) { sprayed = SprayLasts; return; }
            spray = new BlowBlood(Drop, room, 18, bed.At.x);
        }
        sprayed += delta;
        Vector3 neck = room.TransformPoint(now.Mouth);
        spray.Show(sprayed, neck, room.TransformDirection(Quaternion.Euler(0f, turn + 110f, 0f) * Vector3.forward), room.position.y);
    }

    void Hear(Vampire one)
    {
        Vector3 pillow = bed.At + bed.Way * new Vector3(0f, 1.1f, 0.6f), face = one.At + Vector3.up * 1.5f;
        float mine = Settings.JumpScares.IsOn ? 1f : 0.55f;
        switch (one.Mood)
        {
            case VampireMood.Sniffs: Play("Vampire sits up", pillow, 0.8f); break;
            case VampireMood.Wakes: Play("Vampire wakes", pillow, mine); break;
            case VampireMood.Hunts: Play("Vampire hisses", face, mine); break;
            case VampireMood.Cowers: Play("Vampire burns", face, 0.9f); break;
            case VampireMood.LiesDown: Play("Vampire sits up", pillow, 0.5f, 0.85f); break;
        }
    }
}
