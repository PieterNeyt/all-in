using Unity.Netcode;
using UnityEngine;

// The voice of one person on the wire, on the same prefab as NetPlayer. 50 packets a second of 165 bytes; what gets lost stays lost.
[RequireComponent(typeof(NetPlayer))]
public class TalkNet : NetworkBehaviour
{
    // Kept as long as somebody is here, so every part of the castle knows their voice.
    readonly Ordinary ordinary = new Ordinary();

    // See Talk.Loudness.
    public float Loudness { get; private set; }

    readonly float[] piece = new float[TalkCodec.Frame];
    TalkVoice voice;

    public override void OnNetworkSpawn()
    {
        if (IsOwner) gameObject.AddComponent<Talk>().Wire = this;
        else voice = TalkVoice.Add(GetComponent<NetPlayer>());
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner) Destroy(GetComponent<Talk>());
        else if (voice != null) Destroy(voice.gameObject);
    }

    void Update() => Loudness = Mathf.MoveTowards(Loudness, 0f, Time.unscaledDeltaTime * 4f);

    public void Send(byte[] packet, float decibels)
    {
        if (Settings.HostHears.IsOn) Hear(decibels);
        HeardRpc(packet);
    }

    void Hear(float decibels) => Loudness = Mathf.Max(Loudness, ordinary.Hear(decibels));

    // To everybody else; the host passes it on between guests.
    [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
    void HeardRpc(byte[] packet)
    {
        if (!TalkCodec.Read(packet, piece, out ushort number, out bool isPrivate)) return;
        if (!isPrivate) Hear(TalkCodec.Decibels(piece, piece.Length));
        if (Talk.Chosen != Talk.How.Off) voice.Hear(number, piece);
    }
}

// Where the voice of somebody else comes out: in the castle the head of their body, before that just in both ears.
// After Gait has put the head in its place, before the Mixer listens to where it is.
[DefaultExecutionOrder(25)]
public class TalkVoice : MonoBehaviour
{
    const float Clear = 4f, Gone = 22f;
    // Where the ordinary voice of everybody is brought to, in decibels, and how much a soft microphone gets at most.
    const float Wanted = -19f, Most = 8f;

    readonly JitterBuffer buffer = new JitterBuffer();
    readonly float[] wave = new float[4096];
    readonly Ordinary usual = new Ordinary();
    Limiter limiter;
    NetPlayer who;
    AudioSource source;
    AudioClip ones;
    Ears ears;
    Mixer mixer;
    Voice body;
    int rate;
    volatile float loudness = 1f;

    // Metres to loudness: clear up to 4, half as loud at 7, a quiet voice at 12 and nothing at 22.
    public static float Fade(float distance)
    {
        if (distance <= Clear) return 1f;
        float far = Mathf.Clamp01((distance - Clear) / (Gone - Clear));
        return Clear / distance * (1f - far * far);
    }

    public static TalkVoice Add(NetPlayer who)
    {
        // Filters work from top to bottom: first this one, which makes the sound, then Ears.
        var made = new GameObject("Voice chat", typeof(AudioSource));
        made.transform.SetParent(who.transform, false);
        var voice = made.AddComponent<TalkVoice>();
        voice.who = who;
        voice.ears = made.AddComponent<Ears>();
        return voice;
    }

    void Awake()
    {
        source = GetComponent<AudioSource>();
        rate = AudioSettings.outputSampleRate;
        limiter = new Limiter(rate);
        ones = Echoes.Ones(rate);
        var curve = new AnimationCurve();
        for (int i = 0; i <= 18; i++) curve.AddKey(new Keyframe(i / 18f, Fade(i / 18f * Gone), 0f, 0f));
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
        (source.playOnAwake, source.loop, source.priority, source.dopplerLevel, source.spread, source.spatialBlend) = (false, true, 0, 0f, 0f, 0f);
        (source.rolloffMode, source.minDistance, source.maxDistance) = (AudioRolloffMode.Custom, 0f, Gone);
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
        source.clip = ones;
        source.Play();
    }

    void OnDestroy()
    {
        if (body != null) body.Talking = 0f;
        Destroy(ones);
    }

    public void Hear(ushort number, float[] piece)
    {
        usual.Hear(TalkCodec.Decibels(piece, piece.Length));
        buffer.Add(number, piece);
    }

    void LateUpdate()
    {
        loudness = Settings.FriendVoice.Value / 10f * Mathf.Clamp(Mathf.Pow(10f, (Wanted - usual.Level) / 20f), 1f, Most);
        Voice now = Voice.Of(who.Who);
        if (now != body && body != null) body.Talking = 0f;
        body = now;
        bool isInCastle = body != null && Mixer.Here != null;
        source.spatialBlend = isInCastle ? 1f : 0f;
        ears.enabled = isInCastle;
        if (!isInCastle) return;
        body.Talking = buffer.Level;
        transform.position = body.transform.position;
        if (mixer != Mixer.Here)
        {
            mixer = Mixer.Here;
            mixer.Add(source, ears, Fade);
        }
    }

    // On the audio thread.
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (limiter == null) return;
        int count = Mathf.Min(data.Length / channels, wave.Length);
        buffer.Read(wave, count, rate);
        limiter.Pass(wave, count, loudness);
        for (int i = 0; i < count; i++) for (int c = 0; c < channels; c++) data[i * channels + c] *= wave[i];
    }
}
