using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Everything another computer has to know about how bad it is.
[Serializable]
public struct HurtState
{
    public enum Phase { Up, Down, Strapped }

    public int Stage, Straps;
    public Phase Now;

    public int Pack() => Stage | (int)Now << 2 | Straps << 4;

    public static HurtState Unpack(int value) => new HurtState { Stage = value & 3, Now = (Phase)(value >> 2 & 3), Straps = value >> 4 & 3 };
}

// What a player feels when a trap or the host gets him. Stage 1 and 2 pass near the other one; at 3 you check out,
// and wake up on a chair until your friend undoes the straps. Sits on the object of the Player, which the friend can touch.
[DefaultExecutionOrder(-5)]
public class Hurt : MonoBehaviour, IUsable
{
    const int Worst = 3, AllStraps = 3;
    const float FallSeconds = 1.1f, BlackSeconds = 3.2f, WakeSeconds = 2.5f, ShortestPause = 2f, SeatHigh = 0.46f, SeatTurn = 70f;
    static float Near = 3f, HealSeconds = 25f, LoosenSeconds = 20f;

    public Player Player;
    public Hurt Other;
    public OwnBody Body;
    public Chain Chain;
    // On the floor below the chair in the torture room, z to where he looks.
    public Transform Seat;
    // Off on a computer that only follows the host.
    public bool Decides = true;

    public event Action<Hurt> Changed;
    public event Action<Hurt> Asked;

    public HurtState State { get; private set; }
    public bool CanStand => State.Now == HurtState.Phase.Up;

    Volume edge, black;
    VolumeProfile edgeProfile, blackProfile;
    Vignette ring;
    AudioSource heart;
    AudioClip beat;
    bool wasTied;
    float feels, since, healing, loosening, untilStagger, sinceHarm = ShortestPause;

    // Only for the friend. The straps say nothing about who is in them.
    public string Prompt => State.Now != HurtState.Phase.Strapped ? "" : State.Straps == AllStraps ? "Undo the straps" : State.Straps == 1 ? "One more strap" : "Next strap";

    void Awake()
    {
        Player.Hurt = this;
        (edge, edgeProfile) = Picture("Hurt edge", 50f);
        ring = edgeProfile.Add<Vignette>();
        ring.intensity.Override(0.58f);
        ring.smoothness.Override(0.75f);
        var pale = edgeProfile.Add<ColorAdjustments>();
        pale.saturation.Override(-45f);
        (black, blackProfile) = Picture("Checked out", 60f);
        blackProfile.Add<ColorAdjustments>().colorFilter.Override(Color.black);
        beat = Beat();
        heart = gameObject.AddComponent<AudioSource>();
        (heart.clip, heart.loop, heart.playOnAwake, heart.spatialBlend) = (beat, true, false, 0f);
    }

    void Start()
    {
        Tune.Button($"Hurt/{Player.Who}: one stage", () => Harm(1), this);
        Tune.Button($"Hurt/{Player.Who}: check out", () => Harm(Worst), this);
        Tune.Button($"Hurt/{Player.Who}: one strap", Loosen, this);
        Tune.Slider("Hurt/Seconds per stage", () => HealSeconds, v => HealSeconds = v, 1f, 90f);
        Tune.Slider("Hurt/Near is", () => Near, v => Near = v, 1f, 10f);
        Tune.Slider("Hurt/A strap gives way after", () => LoosenSeconds, v => LoosenSeconds = v, 1f, 90f);
    }

    void OnDestroy()
    {
        foreach (UnityEngine.Object made in new UnityEngine.Object[] { edgeProfile, blackProfile, beat }) Destroy(made);
    }

    (Volume, VolumeProfile) Picture(string name, float priority)
    {
        var volume = new GameObject(name).AddComponent<Volume>();
        volume.transform.SetParent(transform, false);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        (volume.isGlobal, volume.priority, volume.weight, volume.sharedProfile) = (true, priority, 0f, profile);
        return (volume, profile);
    }

    // Two dull thumps and a rest.
    static AudioClip Beat()
    {
        const int rate = 22050;
        var wave = new float[rate];
        for (int i = 0; i < wave.Length; i++)
        {
            float t = i / (float)rate;
            float Thump(float at, float loud) => t < at ? 0f : Mathf.Sin((t - at) * 2f * Mathf.PI * (44f + 26f * Mathf.Exp(-(t - at) * 30f))) * Mathf.Exp(-(t - at) * 17f) * Mathf.Min(1f, (t - at) * 200f) * loud;
            wave[i] = Thump(0.02f, 0.8f) + Thump(0.3f, 0.55f);
        }
        AudioClip clip = AudioClip.Create("Heartbeat", wave.Length, 1, rate, false);
        clip.SetData(wave, 0);
        return clip;
    }

    // Called by a trap or the host, on the computer that decides.
    public void Harm(int stages)
    {
        if (!Decides) throw new InvalidOperationException("Only the host hurts somebody.");
        // One trap counts once.
        if (!CanStand || sinceHarm < ShortestPause) return;
        sinceHarm = healing = 0f;
        int stage = Mathf.Min(Worst, State.Stage + stages);
        Tell(new HurtState { Stage = stage, Now = stage == Worst ? HurtState.Phase.Down : HurtState.Phase.Up });
    }

    public void Use(Player player)
    {
        if (player == Player || State.Now != HurtState.Phase.Strapped) return;
        if (Decides) Loosen();
        else Asked?.Invoke(this);
    }

    // One strap less. The last one sets him free, with a headache.
    public void Loosen()
    {
        if (State.Now != HurtState.Phase.Strapped) return;
        loosening = 0f;
        HurtState state = State;
        state.Straps--;
        if (state.Straps == 0) (state.Now, state.Stage) = (HurtState.Phase.Up, 1);
        Tell(state);
        if (CanStand && wasTied && (Other.Player.transform.position - Player.transform.position).magnitude < Chain.Length * 1.5f) Chain.Attach();
    }

    void Tell(HurtState state)
    {
        Show(state, false);
        Changed?.Invoke(this);
    }

    // At once: for somebody who has just come in.
    public void Show(HurtState state, bool atOnce)
    {
        HurtState before = State;
        State = state;
        if (state.Stage > before.Stage && !atOnce)
        {
            feels = Worst;
            Player.Nudge(-Player.transform.forward * 1.2f);
        }
        if (state.Now == before.Now) return;
        since = atOnce ? BlackSeconds : 0f;
        Body.Gait.enabled = CanStand;
        if (state.Now == HurtState.Phase.Down && Decides)
        {
            wasTied = Chain.IsOn;
            Chain.Release();
        }
        if (state.Now == HurtState.Phase.Strapped) Player.Place(Seat.position, Seat.eulerAngles.y, -20f);
        if (CanStand) Player.Place(Seat.position + Seat.forward * 0.75f, Seat.eulerAngles.y, 0f);
    }

    void Update()
    {
        float delta = Time.deltaTime;
        since += delta;
        sinceHarm += delta;
        if (Decides) Decide(delta);
        // Weak knees: now and then a step he did not mean.
        if (!CanStand || State.Stage < 2 || Player.Speed.magnitude < 0.5f) return;
        untilStagger -= delta;
        if (untilStagger > 0f) return;
        untilStagger = UnityEngine.Random.Range(1.4f, 3f);
        Player.Nudge(Player.transform.right * (UnityEngine.Random.value < 0.5f ? -1.1f : 1.1f));
    }

    void Decide(float delta)
    {
        if (State.Now == HurtState.Phase.Down && since > BlackSeconds) Tell(new HurtState { Stage = Worst, Now = HurtState.Phase.Strapped, Straps = AllStraps });
        else if (State.Now == HurtState.Phase.Strapped && !Other.CanStand)
        {
            // Nobody is left to help, so the old leather does.
            loosening += delta;
            if (loosening > LoosenSeconds) Loosen();
        }
        else if (CanStand && State.Stage > 0)
        {
            bool isNear = Other.CanStand && (Other.Player.transform.position - Player.transform.position).magnitude < Near;
            if (isNear) healing += delta;
            if (healing < HealSeconds) return;
            healing = 0f;
            Tell(new HurtState { Stage = State.Stage - 1 });
        }
    }

    // Asked by Player before every step.
    public void Slow(ref Vector2 wish, ref bool sprint)
    {
        if (State.Stage < 2) return;
        wish *= 0.75f;
        sprint = false;
    }

    // After Player has put the eye in its place, before Gait.
    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        feels = Mathf.MoveTowards(feels, State.Stage, delta * 1.2f);
        if (State.Now == HurtState.Phase.Down) Fall();
        else if (State.Now == HurtState.Phase.Strapped) Sit();
        else if (!Settings.CalmCamera.IsOn && feels > 0f) Player.Eye.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * feels * 0.6f, 0f, Mathf.Sin(Time.time * 0.9f) * feels * 1.3f);
        Feel();
    }

    // Like a plank.
    void Fall()
    {
        float t = Mathf.Clamp01(since / FallSeconds), down = t * t * (3f - 2f * t) * t;
        Transform body = Body.Gait.transform;
        body.rotation = Quaternion.Euler(0f, Player.transform.eulerAngles.y, 0f) * Quaternion.Euler(-86f * down, 0f, 0f);
        body.position += Vector3.up * 0.14f * down;
        Player.Eye.localPosition = Vector3.Lerp(Player.Eye.localPosition, new Vector3(0f, 0.22f, -0.35f), down);
        if (!Settings.CalmCamera.IsOn) Player.Eye.localRotation *= Quaternion.Euler(-55f * down, 0f, 24f * down);
    }

    void Sit()
    {
        float turn = Mathf.Clamp(Mathf.DeltaAngle(Seat.eulerAngles.y, Player.transform.eulerAngles.y), -SeatTurn, SeatTurn);
        Player.transform.SetPositionAndRotation(Seat.position, Quaternion.Euler(0f, Seat.eulerAngles.y + turn, 0f));
        Walker walker = Body.Gait.Walker;
        Quaternion heading = Quaternion.Euler(0f, Seat.eulerAngles.y, 0f);
        Vector3 up = Vector3.up, ahead = heading * Vector3.forward, right = heading * Vector3.right;
        walker.transform.SetPositionAndRotation(Seat.position, heading);
        walker.Body.SetPositionAndRotation(Seat.position + up * (SeatHigh + 0.1f) - ahead * 0.06f, heading);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, thigh = walker.Legs[i].Lower.localPosition.magnitude;
            walker.Legs[i].Reach(Seat.position + ahead * (thigh + 0.02f) + right * walker.Apart(i) * 1.2f + up * 0.085f, ahead + up, ahead);
            walker.Legs[i].End.rotation = heading;
            // Both wrists on the arms of the chair.
            walker.Arms[i].Reach(Seat.position + right * side * 0.29f + ahead * 0.22f + up * (SeatHigh + 0.24f), right * side - ahead, ahead);
        }
        walker.Head.rotation = Quaternion.Slerp(heading, Player.Eye.rotation, 0.85f);
        Player.Eye.position = walker.Head.position + up * 0.2f + ahead * 0.16f;
    }

    void Feel()
    {
        // Only one of the two is behind these eyes.
        bool isMe = Body.View.transform.IsChildOf(Player.Eye);
        float much = isMe ? feels / Worst : 0f;
        float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 6.3f) * (Settings.CalmCamera.IsOn ? 0f : 1f);
        edge.weight = Mathf.Clamp01(much * pulse);
        ring.color.Override(Settings.Gore.IsOn ? new Color(0.2f, 0.004f, 0.006f) : new Color(0.1f, 0.03f, 0.07f));
        black.weight = !isMe || CanStand ? 0f : State.Now == HurtState.Phase.Down ? Mathf.InverseLerp(FallSeconds * 0.7f, FallSeconds * 1.3f, since) : 1f - Mathf.SmoothStep(0f, 1f, since / WakeSeconds);
        heart.volume = much * 0.7f;
        heart.pitch = 0.85f + 0.45f * much;
        if (much > 0f != heart.isPlaying)
        {
            if (much > 0f) heart.Play();
            else heart.Stop();
        }
        if (!isMe) return;
        if (!Body.View.TryGetComponent(out AudioLowPassFilter dull)) dull = Body.View.gameObject.AddComponent<AudioLowPassFilter>();
        dull.enabled = much > 0f;
        dull.cutoffFrequency = 22000f * Mathf.Pow(700f / 22000f, Mathf.Clamp01(Mathf.Max(much * 0.85f, black.weight)));
    }
}
