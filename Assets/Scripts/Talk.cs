using System;
using UnityEngine;
using UnityEngine.UI;

// The microphone of whoever plays here. TalkNet makes one for the session. It listens only while somebody else is there and
// the setting is not Off; nothing of it is kept but the last 20 ms.
public class Talk : MonoBehaviour
{
    public enum How { Off, Push, Open }

    // A key that is let go is often let go too soon.
    const float LetGo = 0.15f, TriesAgain = 3f, SilentFor = 3f;
    // In parts of 10 ms: what waits longer comes too late anyway.
    const int BestRate = 48000, TooOld = 24;

    public static Talk Now { get; private set; }

    public static How Chosen => (How)Settings.VoiceChat.Value;
    // What to do to be heard, for the lobby.
    public static string Hint => Chosen == How.Off ? "Voice chat is off. You can turn it on in the settings." : Chosen == How.Push ? $"Hold {Keys.Cap(Do.Talk)} to talk to each other." : "Your microphone is open: you hear each other. Use headphones, or they hear themselves.";

    // How loud somebody behind a computer talks at this moment, for them: 0.5 is their ordinary voice, 1 is shouting. Also right for
    // who is far away, and for whoever plays here. 0 when nobody plays them or when they do not want the host to hear it.
    public static float Loudness(Speaker who)
    {
        NetPlayer player = NetPlayer.Of(who);
        return player == null ? 0f : player.GetComponent<TalkNet>().Loudness;
    }

    [NonSerialized] public TalkNet Wire;

    // For the player to read, empty when all is well.
    public string Problem { get; private set; } = "";
    // What the microphone hears, 0 to 1, also while nothing is sent.
    public float Level { get; private set; }
    public bool IsListening => tape != null;
    public bool IsSending { get; private set; }

    readonly byte[] packet = new byte[TalkCodec.Size];
    // The last pieces, each at its number.
    readonly float[][] before = { new float[TalkCodec.Frame], new float[TalkCodec.Frame], new float[TalkCodec.Frame], new float[TalkCodec.Frame] };
    Action take;
    AudioClip tape;
    string device;
    Intake intake;
    Gate gate;
    TalkCodec.State state;
    float[] part, mono;
    ushort number;
    int read, stoodAt;
    float sinceKey = 1f, untilTry, silent, shown, stands;
    bool hasSounded;
    GameObject sign;
    Image dot;
    Text words;

    void Awake()
    {
        Now = this;
        take = Take;
        Canvas canvas = Paper.Screen("Talking", 6);
        sign = canvas.gameObject;
        sign.transform.SetParent(transform, false);
        dot = Paper.Block("Dot", canvas.transform, new Vector2(34f, 200f), new Vector2(12f, 12f), Paper.Red);
        words = Paper.Write(canvas.transform, "", 18, new Vector2(402f, 200f), new Vector2(700f, 30f), TextAnchor.MiddleLeft, Paper.Sheet);
        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = words.rectTransform.anchorMin = words.rectTransform.anchorMax = Vector2.zero;
        sign.SetActive(false);
    }

    void OnDestroy()
    {
        Shut();
        if (Now == this) Now = null;
    }

    void Update()
    {
        float delta = Time.unscaledDeltaTime;
        bool isWanted = Chosen != How.Off && Session.IsTogether && NetPlayer.Everybody.Count > 1;
        if (!isWanted) (Problem, untilTry) = ("", 0f);
        if (tape != null && (!isWanted || device != Settings.Microphone.Device)) Shut();
        // Pulled out.
        if (tape != null && !Microphone.IsRecording(device)) Fail("The microphone is gone.");
        untilTry -= delta;
        if (isWanted && tape == null && untilTry <= 0f) Open();

        sinceKey = Keys.Held(Do.Talk) ? 0f : sinceKey + delta;
        Level = Mathf.MoveTowards(Level, 0f, delta * 2f);
        if (tape == null) IsSending = false;
        else Listen(delta);
        Show(delta, isWanted);
    }

    void Open()
    {
        device = Settings.Microphone.Device;
        if (Microphone.devices.Length == 0)
        {
            Fail("No microphone. Nobody hears you.");
            return;
        }
        Microphone.GetDeviceCaps(device, out int least, out int most);
        // Twice 0 means that every rate is fine.
        int rate = most == 0 ? BestRate : Mathf.Clamp(BestRate, least, most);
        tape = Microphone.Start(device, true, 2, rate);
        if (tape == null)
        {
            Fail("Another program has your microphone.");
            return;
        }
        // 10 ms at a time.
        (part, mono) = (new float[tape.frequency / 100 * tape.channels], new float[tape.frequency / 100]);
        (intake, gate, read, silent, hasSounded, Problem) = (new Intake(tape.frequency), new Gate(), 0, 0f, false, "");
        (stoodAt, stands) = (0, 0f);
    }

    void Fail(string why)
    {
        Shut();
        (Problem, untilTry, shown) = (why, TriesAgain, Problem == why ? shown : 0f);
    }

    void Shut()
    {
        if (tape == null) return;
        Microphone.End(device);
        Destroy(tape);
        (tape, IsSending, Level) = (null, false, 0f);
        foreach (float[] piece in before) Array.Clear(piece, 0, piece.Length);
    }

    void Listen(float delta)
    {
        int now = Microphone.GetPosition(device), behind = now - read;
        // A headset that fell away can stand still and still say that it records.
        (stoodAt, stands) = (now, now == stoodAt ? stands + Mathf.Min(delta, 0.1f) : 0f);
        if (stands > SilentFor)
        {
            Fail("The microphone is gone.");
            return;
        }
        if (behind < 0) behind += tape.samples;
        // The game stood still. By two, because two parts are one piece.
        int over = (behind / mono.Length - TooOld + 1) / 2 * 2;
        if (over > 0)
        {
            read = (read + over * mono.Length) % tape.samples;
            behind -= over * mono.Length;
            number += (ushort)(over / 2);
        }
        float loudest = 0f;
        for (; behind >= mono.Length; behind -= mono.Length)
        {
            tape.GetData(part, read);
            read = (read + mono.Length) % tape.samples;
            int channels = tape.channels;
            for (int i = 0; i < mono.Length; i++)
            {
                mono[i] = 0f;
                for (int c = 0; c < channels; c++) mono[i] += part[i * channels + c] / channels;
                loudest = Mathf.Max(loudest, Mathf.Abs(mono[i]));
            }
            intake.Add(mono, mono.Length, take);
        }
        // Windows gives perfect silence to a program that may not listen.
        hasSounded |= loudest > 0f;
        // One that worked before is only wrong when it is silent while somebody holds the key.
        silent = loudest > 0f || hasSounded && sinceKey > 0f ? 0f : silent + delta;
        if (silent > SilentFor) Problem = "Your microphone is silent. Muted, or blocked by Windows?";
        else if (silent == 0f) Problem = "";
    }

    // Every 20 ms.
    void Take()
    {
        float[] piece = intake.Piece;
        float decibels = TalkCodec.Decibels(piece, piece.Length);
        Level = Mathf.Max(Level, TalkCodec.Loudness(decibels));
        bool isLoud = gate.Hear(decibels), was = IsSending;
        IsSending = Chosen == How.Open ? isLoud : sinceKey < LetGo;
        number++;
        if (IsSending)
        {
            // The first letter of a word is softer than what opened the microphone. Never from before the key.
            if (!was && Chosen == How.Open)
                for (int i = Gate.Waits; i > 0; i--)
                {
                    var which = (ushort)(number - i);
                    float[] old = before[which % before.Length];
                    Send(old, which, TalkCodec.Decibels(old, old.Length));
                }
            Send(piece, number, decibels);
        }
        if (Chosen == How.Open) Array.Copy(piece, before[number % before.Length], piece.Length);
    }

    void Send(float[] piece, ushort which, float decibels)
    {
        TalkCodec.Write(piece, which, !Settings.HostHears.IsOn, ref state, packet);
        Wire.Send(packet, decibels);
    }

    // A dot while others can hear you, and what is wrong for the first seconds or as long as you try to talk.
    void Show(float delta, bool isWanted)
    {
        shown = Problem == "" ? 0f : shown + delta;
        bool isTold = isWanted && Problem != "" && (shown < 6f || Chosen == How.Push && sinceKey == 0f);
        if (sign.activeSelf != (IsSending || isTold)) sign.SetActive(IsSending || isTold);
        if (!sign.activeSelf) return;
        // The dot says enough.
        string now = isTold && Reading.May(Claim.News) ? Problem : "";
        if (words.text != now) words.text = now;
        dot.rectTransform.sizeDelta = Vector2.one * (10f + Level * 10f);
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}

// A row on the page of the settings: what your microphone hears now.
public class TalkMeter : MonoBehaviour
{
    const float Wide = 270f;

    RectTransform fill;
    Text words;

    public static void Add(Transform card, float high)
    {
        var meter = new GameObject("Meter").AddComponent<TalkMeter>();
        meter.transform.SetParent(card, false);
        meter.transform.localPosition = new Vector3(0f, high, 0f);
        Paper.Write(meter.transform, "Microphone test", 22, new Vector2(-135f, 0f), new Vector2(310f, 34f), TextAnchor.MiddleLeft, Paper.Ink);
        Transform bar = Paper.Block("Bar", meter.transform, new Vector2(150f, 0f), new Vector2(Wide, 8f), Paper.Edge).transform;
        meter.fill = Paper.Block("Full", bar, Vector2.zero, new Vector2(0f, 8f), Paper.Red).rectTransform;
        meter.fill.pivot = meter.fill.anchorMin = meter.fill.anchorMax = new Vector2(0f, 0.5f);
        meter.words = Paper.Write(meter.transform, "", 15, new Vector2(150f, 0f), new Vector2(290f, 38f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    void Update()
    {
        Talk talk = Talk.Now;
        bool isListening = talk != null && talk.IsListening && talk.Problem == "";
        fill.parent.gameObject.SetActive(isListening);
        words.text = isListening ? "" : talk != null && talk.Problem != "" ? talk.Problem : Talk.Chosen == Talk.How.Off ? "Voice chat is off." : "The microphone only opens when a friend is with you.";
        if (isListening) fill.sizeDelta = new Vector2(Wide * talk.Level, 8f);
    }
}
