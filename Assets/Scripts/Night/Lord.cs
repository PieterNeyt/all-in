using System;
using System.Collections.Generic;
using UnityEngine;

public enum LordPose { Stand, Walk, Run, Reach, Grab, Tear, Roar, Throw, CarryBomb, Tugged, Behead, Lift, Hurl, Pull, Listen, Climb, Block, Pinned, Pick }

// Gerald, whole again: the body of the lord. Where he is and what he does is up to whoever calls Show, every frame and on every computer; here is only how that looks.
// After everybody has moved.
[DefaultExecutionOrder(45), RequireComponent(typeof(LordChain))]
public class Lord : MonoBehaviour
{
    const float HipHigh = 1.62f, Leg = 1.49f, Arm = 1.5f, Deep = 0.72f, OpensHead = 50f, Beats = 0.95f;
    // Doors are 2.9 m high: from this far he stoops for one.
    const float DoorFar = 1.7f, DoorNear = 0.95f;

    static readonly int Pupil = Shader.PropertyToID("_Pupil");

    public static Lord Now { get; private set; }

    public LordBones Bones;
    public LordHeads Heads;
    // The palm of his right hand: z out of the palm, -y along the fingers. And the place before his belly where the bomb sits.
    public Transform GrabHand, BombSeat;
    public Light Sheen, Rim, Glow;
    public AudioSource Mouth;

    // What he looks at and what his hands go for in Reach, Grab, Throw and Tugged. Without it he looks and reaches straight ahead.
    public Vector3? Prey;
    // 1: his pupils are pins.
    [NonSerialized] public float Pinned = 0.35f;
    // Whoever films him also sets his lamps.
    [NonSerialized] public bool IsLit;
    // Of everything on him that moves by itself; slower in a film that is slowed down.
    [NonSerialized] public float Tempo = 1f;

    readonly LordFeet feet = new LordFeet();
    MaterialPropertyBlock own;
    LordStance now;
    LordPose pose;
    Quaternion head = Quaternion.identity;
    float since, clock, stoops, dip, dipSpeed, beat, shut, untilBlink = 2f;
    List<Plan.Syllable> syllables;
    float spoken;
    bool isShown;
    int marked = int.MinValue;

    // A foot comes down: where, and how hard from 0 to 1.
    public event Action<Vector3, float> Stepped;
    public LordStance Stance => now;
    public Vector3 Face => Bones.Head.TransformPoint(0f, 0.2f, 0.16f);
    public Vector3 HandAt(int i) => Bones.Arms[i].End.position;

    void Awake()
    {
        Now = this;
        own = new MaterialPropertyBlock();
        feet.Lands += (at, hard) =>
        {
            dipSpeed -= 0.95f * hard;
            Stepped?.Invoke(at, hard);
        };
    }

    void Start()
    {
        if (!isShown) Hide();
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        isShown = false;
    }

    public void Show(LordPose pose, Vector3 at, float turn, float speed)
    {
        float delta = Begin(at, turn, speed);
        since = pose == this.pose ? since + delta : 0f;
        this.pose = pose;
        LordStance wanted = LordPoses.Of(pose, since, feet.Wave, feet.Moves, feet.Running, clock);
        now = LordStance.Lerp(now, wanted, isFresh ? 1f : 1f - Mathf.Exp(-LordPoses.Quick(pose) * delta));
        Pose(delta, at, turn);
    }

    // For a film: exactly this.
    public void Show(in LordStance stance, Vector3 at, float turn, float speed)
    {
        float delta = Begin(at, turn, speed);
        now = stance;
        Pose(delta, at, turn);
    }

    // A line of Gerald, in the same voice and far deeper. With its subtitle.
    public void Speak(string id)
    {
        Lines.Entry entry = Lines.All[Lines.ById(id)];
        (syllables, spoken) = (Manner.Syllables(entry.Say(0)), 0f);
        (Mouth.clip, Mouth.pitch, Mouth.volume) = (Resources.Load<AudioClip>(entry.Clip(0)), Deep, Settings.Characters.Value / 10f);
        Mouth.Play();
        NightWords.Now.Read(entry, 0);
    }

    bool isFresh;

    float Begin(Vector3 at, float turn, float speed)
    {
        isFresh = !isShown;
        if (!isShown)
        {
            gameObject.SetActive(true);
            feet.Forget();
            (isShown, dip, dipSpeed, stoops, marked) = (true, 0f, 0f, 0f, int.MinValue);
        }
        float delta = Mathf.Min(Time.deltaTime, 0.05f) * Tempo;
        clock += delta;
        transform.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        feet.Move(delta, at, turn, speed);
        return delta;
    }

    void Pose(float delta, Vector3 at, float turn)
    {
        LordStance s = now;
        Stoop(ref s, delta, at, turn);
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        // Every step goes through all of him.
        for (float left = delta; left > 0f; left -= 0.01f)
        {
            float step = Mathf.Min(left, 0.01f);
            dipSpeed += (-dip * 190f - dipSpeed * 13f) * step;
            dip += dipSpeed * step;
        }
        Bones.Hips.SetPositionAndRotation(at + heading * new Vector3(0f, HipHigh - s.Sink + dip, s.Ahead - 0.16f * Mathf.Sin(s.Lean * Mathf.Deg2Rad)), heading * Quaternion.Euler(s.Lean, 0f, 0f) * Quaternion.Euler(0f, -s.Twist * 0.35f, s.Roll));
        Legs(s, at, turn, heading);
        Bones.Belly.localRotation = Quaternion.Euler(s.Belly - dip * 40f, s.Twist * 0.6f, -s.Roll * 0.7f);
        Bones.Chest.localRotation = Quaternion.Euler(s.Chest - dip * 70f, s.Twist * 0.75f, -s.Roll * 0.7f);
        Head(s, delta, heading);
        Hand(0, s.HandL, s.FingersL, s.PalmL, s.GripL, s.Spread, heading);
        Hand(1, s.HandR, s.FingersR, s.PalmR, s.GripR, s.Spread, heading);
        Open(s, delta);
        if (LordHunt.Now != null) Heads.Move(LordHunt.Now.State.Heads, LordHunt.Now.InHand, GrabHand.position, Bones, at.y, delta);
        Seat(heading);
        Shine();
        Mark(at);
    }

    // A door is lower than he is.
    void Stoop(ref LordStance s, float delta, Vector3 at, float turn)
    {
        float low = 0f;
        if (House.Now != null)
        {
            Vector3 ahead = at + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 0.3f;
            foreach (House.RoomDoor door in House.Now.Doors)
            {
                Vector3 away = door.Door.transform.position - ahead;
                if (Mathf.Abs(away.y) > 1.5f) continue;
                away.y = 0f;
                low = Mathf.Max(low, 1f - Mathf.InverseLerp(DoorNear, DoorFar, away.magnitude));
            }
        }
        stoops = Mathf.MoveTowards(stoops, low, 2.6f * delta);
        float much = Mathf.SmoothStep(0f, 1f, stoops);
        if (much <= 0f) return;
        s.Sink = Mathf.Lerp(s.Sink, Mathf.Max(s.Sink, 0.42f), much);
        s.Lean = Mathf.Lerp(s.Lean, Mathf.Max(s.Lean, 34f), much);
        s.Belly = Mathf.Lerp(s.Belly, Mathf.Max(s.Belly, 16f), much);
        s.Chest = Mathf.Lerp(s.Chest, Mathf.Max(s.Chest, 18f), much);
        s.Roll *= 1f - 0.6f * much;
    }

    void Legs(in LordStance s, Vector3 at, float turn, Quaternion heading)
    {
        var ankles = new Vector3[2];
        var lies = new Quaternion[2];
        float sink = 0f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = i == 0 ? s.FootL : s.FootR;
            Quaternion points = heading * Quaternion.LookRotation(new Vector3(0f, -0.45f, -1f), new Vector3(0f, -1f, 0.45f));
            (ankles[i], lies[i]) = (Vector3.Lerp(feet.Ankle(i, at, turn, out Quaternion stands), Bones.Legs[i].Upper.position + heading * new Vector3(foot.x * (i == 0 ? -1f : 1f), foot.y, foot.z), s.Air), Quaternion.Slerp(stands, points, s.Air));
            Vector3 hip = Bones.Legs[i].Upper.position, flat = Vector3.ProjectOnPlane(ankles[i] - hip, Vector3.up);
            float most = Leg - 0.012f;
            sink = Mathf.Max(sink, hip.y - ankles[i].y - Mathf.Sqrt(Mathf.Max(0.04f, most * most - flat.sqrMagnitude)));
        }
        Bones.Hips.position -= Vector3.up * (sink * (1f - s.Air));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 bend = heading * Vector3.Lerp(new Vector3(side * 0.28f, 0f, 1f), new Vector3(side * 0.28f, -1f, 0.2f), s.Air);
            Walker.Limb leg = Bones.Legs[i];
            leg.Reach(ankles[i], bend, bend);
            leg.End.rotation = lies[i];
        }
    }

    // First the eyes, then the head, and the neck goes half of the way.
    void Head(in LordStance s, float delta, Quaternion heading)
    {
        Vector3 ahead = heading * Vector3.forward, eyes = Bones.Head.TransformPoint(0f, 0.26f, 0.1f), looks = Prey is Vector3 prey ? Vector3.Slerp(ahead, (prey - eyes).normalized, s.Looks) : ahead;
        looks = Vector3.RotateTowards(ahead, looks, 78f * Mathf.Deg2Rad, 0f);
        Quaternion wanted = Quaternion.LookRotation(looks) * Quaternion.Euler(s.Nod, s.Turn, s.Tilt);
        head = isFresh ? wanted : Quaternion.Slerp(head, wanted, 1f - Mathf.Exp(-9f * delta));
        Bones.Neck.rotation = Quaternion.Slerp(Bones.Chest.rotation, head, 0.45f);
        Bones.Head.rotation = head;
        Vector3 at = Prey ?? eyes + ahead * 6f;
        untilBlink -= delta;
        // Never both at the same time.
        if (untilBlink < 0f) untilBlink = 2.4f + 3f * Mathf.Repeat(clock * 7.3f, 1f);
        for (int i = 0; i < 2; i++)
        {
            float blinks = Mathf.Clamp01(1f - Mathf.Abs(untilBlink - 0.12f - i * 0.16f) / 0.07f), wild = Mathf.Clamp01(s.Split * 1.4f);
            Transform eye = Bones.Eyes[i], half = Bones.Halves[i];
            Quaternion to = Quaternion.LookRotation(Quaternion.Inverse(half.rotation) * (at - eye.position)) * Quaternion.Euler(2.4f * Mathf.Sin(clock * 0.9f + i), 2f * Mathf.Sin(clock * 0.7f + i * 2f), 0f);
            eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, to, 30f);
            Bones.Lids[i].localRotation = Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(i == 0 ? -34f : -27f, -62f, wild), 14f, Mathf.Max(s.Lids, blinks)), 0f, (i == 0 ? 1f : -1f) * Mathf.Lerp(13f, -9f, s.Beg));
            eye.GetComponent<MeshRenderer>().SetPropertyBlock(Pins());
        }
    }

    MaterialPropertyBlock Pins()
    {
        own.SetFloat(Pupil, Pinned);
        return own;
    }

    void Hand(int i, Vector3 from, Vector3 fingers, Vector3 palm, float grip, float spread, Quaternion heading)
    {
        float side = i == 0 ? -1f : 1f;
        Vector3 Out(Vector3 v) => heading * new Vector3(v.x * side, v.y, v.z);
        Walker.Limb arm = Bones.Arms[i];
        Vector3 target = arm.Upper.position + Out(from), along = Out(fingers).normalized;
        bool isTaking = pose is LordPose.Reach && i == 1 || pose is LordPose.Grab;
        if (isTaking && Prey is Vector3 prey)
        {
            // The middle of the palm comes there.
            Vector3 wrist = prey - along * 0.16f + Out(Vector3.right) * (pose == LordPose.Grab ? 0.2f : 0f);
            target = Vector3.Lerp(target, wrist, Mathf.Clamp01(since * 4f));
        }
        Vector3 bend = Out(new Vector3(0.75f, -0.55f, -0.75f));
        arm.Reach(target, bend, heading * Vector3.forward);
        // The palm decides how the lower arm turns, or the skin at the wrist would be wrung.
        Vector3 low = (arm.End.position - arm.Lower.position).normalized, look = Vector3.ProjectOnPlane(Out(palm), along).normalized;
        Quaternion hand = Quaternion.LookRotation(look, -along);
        Quaternion turned = Quaternion.FromToRotation(along, low) * hand;
        arm.Lower.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.Slerp(Vector3.ProjectOnPlane(arm.Upper.forward, low), turned * Vector3.forward, 0.7f), low), -low);
        float bent = Vector3.Angle(along, low);
        arm.End.rotation = bent <= 72f ? hand : Quaternion.Slerp(turned, hand, 72f / bent);
        for (int f = 0; f < 5; f++)
        {
            Transform first = Bones.Fingers[i * 10 + f * 2], second = Bones.Fingers[i * 10 + f * 2 + 1];
            // At rest they play, one after the other, as on the edge of a table.
            float plays = 7f * Mathf.Sin(clock * 3.1f - f * 0.8f + i * 2f) * Mathf.Clamp01(1f - Mathf.Abs(grip - 0.28f) * 6f), much = grip * 82f + plays;
            float apart = f == 0 ? 0f : side * (2.5f - f) * (spread * 9f - grip * 3f);
            if (f == 0)
            {
                first.localRotation = Quaternion.Euler(-much * 0.35f, side * -much * 0.55f, side * (spread * 14f - grip * 26f));
                second.localRotation = Quaternion.Euler(-much * 0.5f, 0f, side * -much * 0.35f);
                continue;
            }
            first.localRotation = Quaternion.Euler(-much * 0.92f, 0f, apart);
            second.localRotation = Quaternion.Euler(-much * 1.1f - 10f, 0f, 0f);
        }
    }

    // What was never whole: his face opens along its seam, and his chest over his heart.
    void Open(in LordStance s, float delta)
    {
        float split = Mathf.Clamp01(s.Split), speaks = 0f;
        if (syllables != null && Mouth.isPlaying) speaks = Plan.MouthOf(syllables, spoken += delta * Deep).open;
        float jaw = Mathf.Clamp01(s.Jaw + 0.45f * speaks);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Bones.Halves[i].localRotation = Quaternion.Euler(-6f * split, side * OpensHead * split, side * -9f * split);
            Bones.Faces[i].SetBlendShapeWeight(0, jaw * 100f);
            Bones.Faces[i].SetBlendShapeWeight(1, s.Beg * 100f);
            Bones.Faces[i].SetBlendShapeWeight(2, s.Small * 100f);
            int count = Bones.Fangs.Length / 2;
            for (int f = 0; f < count; f++)
            {
                float comes = Mathf.Clamp01(split * 3.2f - 0.25f - 1.1f * FilmTrack.Own(f, i + 1f));
                Transform fang = Bones.Fangs[i * count + f];
                fang.gameObject.SetActive(comes > 0.01f);
                fang.localScale = Vector3.one * Mathf.Max(0.01f, comes);
                fang.localRotation = Quaternion.Euler(0f, side * 8f * Mathf.Sin(clock * 5f + f) * split, 0f);
            }
        }
        // Twice, and then a while nothing.
        beat = Mathf.Repeat(beat + delta * Mathf.Lerp(Beats, 1.9f, Mathf.Max(split, s.Ribs)), 1f);
        float knocks = Mathf.Exp(-Mathf.Pow((beat - 0.12f) / 0.06f, 2f)) + 0.7f * Mathf.Exp(-Mathf.Pow((beat - 0.32f) / 0.07f, 2f)), ribs = Mathf.Clamp01(s.Ribs + 0.05f * knocks);
        Bones.Heart.localScale = Vector3.one * (1f + 0.13f * knocks);
        Bones.Brain.localScale = Vector3.one * (1f + 0.035f * knocks * split);
        Bones.Torso.SetBlendShapeWeight(0, ribs * 100f);
        int half = Bones.Ribs.Length / 2;
        for (int i = 0; i < Bones.Ribs.Length; i++)
        {
            float side = i < half ? -1f : 1f, own = Mathf.Clamp01(ribs * 1.5f - 0.5f * FilmTrack.Own(i, 3f)), along = (i % half) / (half - 1f) * 2f - 1f;
            Transform rib = Bones.Ribs[i];
            rib.localRotation = Quaternion.Euler(0f, side * (Mathf.Lerp(14f, 100f, own) + 5f * Mathf.Sin(clock * 6f + i) * ribs), 0f);
            Vector3 at = rib.localPosition;
            at.x = side * (0.055f + 0.1f * own * (1f - along * along * 0.8f));
            rib.localPosition = at;
        }
        Glow.intensity = ribs * (1.2f + 3.2f * knocks);
    }

    void Seat(Quaternion heading)
    {
        Vector3 hands = (Bones.Arms[0].End.TransformPoint(0f, -0.14f, 0.05f) + Bones.Arms[1].End.TransformPoint(0f, -0.14f, 0.05f)) / 2f;
        BombSeat.SetPositionAndRotation(hands, heading * Quaternion.Euler(0.3f * now.Lean, now.Twist * 0.6f, now.Roll));
    }

    // From the side of whoever looks and from behind him, only on him.
    void Shine()
    {
        if (IsLit || Crew.Now == null) return;
        Vector3 way = Vector3.ProjectOnPlane(Crew.Now.View.transform.position - transform.position, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, way), chest = Bones.Chest.position;
        (Sheen.transform.position, Sheen.intensity) = (chest + way * 1.9f + aside * 1.4f + Vector3.up * 0.9f, 4.5f);
        (Rim.transform.position, Rim.intensity) = (chest - way * 1.5f - aside * 1.2f + Vector3.up * 0.9f, 8f);
    }

    // The number of his room, so that a doorway cuts him where it should. In a film nothing does.
    void Mark(Vector3 at)
    {
        if (House.Now == null) return;
        int room = IsLit ? -1 : House.Now.DrawnIn(House.Now.SpotOf(at));
        if (room == marked) return;
        House.Mark(this, marked = room);
    }
}
