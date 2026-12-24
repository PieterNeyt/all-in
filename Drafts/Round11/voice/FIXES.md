# Voice. After the rest of parts.txt; no scene or prefab has to be made again.

## Assets/Scripts/TalkCodec.cs
A key of the keyboard opened the open microphone for 0.4 s.

OLD
```
    const float Seconds = TalkCodec.Frame / (float)TalkCodec.Rate;

    float noise = -50f, left;
```
NEW
```
    const float Seconds = TalkCodec.Frame / (float)TalkCodec.Rate;
    // Pieces before it opens: a key of the keyboard is over by then. Talk sends them after all.
    public const int Waits = 3;

    float noise = -50f, left;
    int loud;
```
OLD
```
        left = decibels > Math.Max(noise + Above, Softest) ? Holds : left - Seconds;
```
NEW
```
        loud = decibels > Math.Max(noise + Above, Softest) ? loud + 1 : 0;
        left = loud >= Waits || loud > 0 && left > 0f ? Holds : left - Seconds;
```
After one of the two games stood still, voices came up to 0.67 s late for 2.3 s.

OLD
```
    const int GivesUp = 8, FadesIn = 80;
```
NEW
```
    const int GivesUp = 8, FadesIn = 80, Row = 8;
```
OLD
```
        double low = sorted[known / 40] - hurried;
```
NEW
```
        double low = sorted[known / 40] - hurried, soonest = lead;
        for (int i = 1; i < Math.Min(known, Row); i++) soonest = Math.Min(soonest, leads[(count - 1 - i) % Heard] - hurried);
        // A whole row far too early: one of the two games stood still, and this is what was left waiting.
        if (known >= Row && soonest > Safety + spread + TooLate)
        {
            double over = Math.Floor((soonest - Safety - spread) / Frame) * Frame;
            (at, hurried, speed, isJump, count) = (at + over, hurried + over, 1, true, 0);
            return;
        }
```
OLD
```
    // Rate is that of the speakers. False when there is nothing to hear.
```
NEW
```
    // Nobody reads it now: what waits here is old by the time somebody does.
    public void Stop()
    {
        lock (door) (isOn, last, level) = (false, 0f, 0f);
    }

    // Rate is that of the speakers. False when there is nothing to hear.
```

## Assets/Scripts/Hearing.cs
Whoever whispered for some minutes was heard twice as far with his ordinary voice after that.

OLD
```
    const float Unknown = -32f, Pause = 18f, Softer = 36f, Louder = 28f;
```
NEW
```
    const float Unknown = -32f, Pause = 18f, Softer = 36f, Louder = 28f, Sinks = 6f;
```
OLD
```
    float peak = -80f, level = Unknown;
```
NEW
```
    float peak = -80f, level = Unknown, settled;
```
OLD
```
        // The middle one. Later it only goes down: nobody becomes ordinary by shouting all the time.
```
NEW
```
        // The middle one. Later it only goes down, and not far: nobody becomes ordinary by shouting or whispering all the time.
```
OLD
```
        level = count <= Settles ? middle : Math.Min(level, middle);
```
NEW
```
        if (count <= Settles) level = settled = middle;
        else level = Math.Max(settled - Sinks, Math.Min(level, middle));
```
OLD
```
// What is ordinary for one person and one microphone, learned from the first minute and a half of talking. Only counts how often
```
NEW
```
// How loud somebody talks, without the peaks of single letters and without a tick of the microphone. Once for every piece.
public static class TalkLoud
{
    public static float Next(float was, float heard) => heard > was ? was + (heard - was) * 0.5f : was;
}

// What is ordinary for one person and one microphone, learned from the first minute and a half of talking. Only counts how often
```

## Assets/Scripts/Talk.cs

OLD
```
    const float LetGo = 0.15f, TriesAgain = 3f, SilentFor = 3f;
    const int BestRate = 48000;
```
NEW
```
    const float LetGo = 0.15f, TriesAgain = 3f, SilentFor = 3f;
    // In parts of 10 ms: what waits longer comes too late anyway.
    const int BestRate = 48000, TooOld = 24;
```
OLD
```
"Your microphone is open: you hear each other.";
```
NEW
```
"Your microphone is open: you hear each other. Use headphones, or they hear themselves.";
```
OLD
```
    readonly float[] before = new float[TalkCodec.Frame];
```
NEW
```
    // The last pieces, each at its number.
    readonly float[][] before = { new float[TalkCodec.Frame], new float[TalkCodec.Frame], new float[TalkCodec.Frame], new float[TalkCodec.Frame] };
```
OLD
```
    int read;
    float sinceKey = 1f, untilTry, silent, shown;
```
NEW
```
    int read, stoodAt;
    float sinceKey = 1f, untilTry, silent, shown, stands;
```
OLD
```
        (intake, gate, read, silent, hasSounded, Problem) = (new Intake(tape.frequency), new Gate(), 0, 0f, false, "");
```
NEW
```
        (intake, gate, read, silent, hasSounded, Problem) = (new Intake(tape.frequency), new Gate(), 0, 0f, false, "");
        (stoodAt, stands) = (0, 0f);
```
OLD
```
        Array.Clear(before, 0, before.Length);
```
NEW
```
        foreach (float[] piece in before) Array.Clear(piece, 0, piece.Length);
```
OLD
```
        int behind = Microphone.GetPosition(device) - read;
        if (behind < 0) behind += tape.samples;
```
NEW
```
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
```
OLD
```
            if (!was && Chosen == How.Open) Send(before, (ushort)(number - 1), decibels);
```
NEW
```
            if (!was && Chosen == How.Open)
                for (int i = Gate.Waits; i > 0; i--)
                {
                    var which = (ushort)(number - i);
                    float[] old = before[which % before.Length];
                    Send(old, which, TalkCodec.Decibels(old, old.Length));
                }
```
OLD
```
        if (Chosen == How.Open) Array.Copy(piece, before, before.Length);
```
NEW
```
        if (Chosen == How.Open) Array.Copy(piece, before[number % before.Length], piece.Length);
```

## Assets/Scripts/TalkNet.cs
The demon heard every peak of an ordinary voice at 7.5 to 9 m; the plan says 6.

OLD
```
    void Hear(float decibels) => Loudness = Mathf.Max(Loudness, ordinary.Hear(decibels));
```
NEW
```
    void Hear(float decibels) => Loudness = TalkLoud.Next(Loudness, ordinary.Hear(decibels));
```
OLD
```
    const float Wanted = -19f, Most = 8f;
```
NEW
```
    const float Wanted = -19f, Most = 8f;
    // When nobody reads the buffer: too far away to be heard. And what counts as heard here.
    const float Unread = 0.3f, Audible = 0.15f;
```
OLD
```
    int rate;
    volatile float loudness = 1f;
```
NEW
```
    int rate, readsSeen;
    float unread;
    volatile int reads;
    volatile float loudness = 1f;
```
OLD
```
        rate = AudioSettings.outputSampleRate;
        limiter = new Limiter(rate);
        ones = Echoes.Ones(rate);
        var curve
```
NEW
```
        var curve
```
OLD
```
        source.clip = ones;
        source.Play();
    }

    void OnDestroy()
    {
        if (body != null) body.Talking = 0f;
        Destroy(ones);
    }
```
NEW
```
        AudioSettings.OnAudioConfigurationChanged += Begin;
        Begin(false);
    }

    // Also when a headset is plugged in or falls away.
    void Begin(bool isOtherDevice)
    {
        if (ones != null) Destroy(ones);
        rate = AudioSettings.outputSampleRate;
        limiter = new Limiter(rate);
        source.clip = ones = Echoes.Ones(rate);
        source.Play();
    }

    void OnDestroy()
    {
        AudioSettings.OnAudioConfigurationChanged -= Begin;
        if (body != null) (body.Talking, body.IsHeard) = (0f, false);
        Destroy(ones);
    }
```
OLD
```
        loudness = Settings.FriendVoice.Value / 10f * Mathf.Clamp(Mathf.Pow(10f, (Wanted - usual.Level) / 20f), 1f, Most);
        Voice now = Voice.Of(who.Who);
        if (now != body && body != null) body.Talking = 0f;
```
NEW
```
        // What is usual is known after three seconds of talking: not all at once.
        float wanted = Settings.FriendVoice.Value / 10f * Mathf.Clamp(Mathf.Pow(10f, (Wanted - usual.Level) / 20f), 1f, Most);
        loudness = Mathf.Lerp(loudness, wanted, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        int read = reads;
        (unread, readsSeen) = (read == readsSeen ? unread + Time.unscaledDeltaTime : 0f, read);
        if (unread > Unread) buffer.Stop();
        Voice now = Voice.Of(who.Who);
        if (now != body && body != null) (body.Talking, body.IsHeard) = (0f, false);
```
OLD
```
            mixer.Add(source, ears, Fade);
        }
```
NEW
```
            mixer.Add(source, ears, Fade);
        }
        body.IsHeard = body.Talking > Audible && Fade(mixer.Far(transform.position)) * ears.Left > Audible;
```
OLD
```
        buffer.Read(wave, count, rate);
```
NEW
```
        reads++;
        buffer.Read(wave, count, rate);
```

## Assets/Scripts/Voice.cs
Music and air also went down for a friend who cannot be heard here.

OLD
```
    [NonSerialized] public float Talking;
```
NEW
```
    [NonSerialized] public float Talking;
    // And whether that can be heard where you are.
    [NonSerialized] public bool IsHeard;
```
OLD
```
    public static bool IsFriendTalking => Everybody.Exists(v => v.Talking > 0.15f);
```
NEW
```
    public static bool IsFriendTalking => Everybody.Exists(v => v.IsHeard);
```

## Assets/Scripts/Ears.cs

OLD
```
    void Awake() => head = new Head(AudioSettings.outputSampleRate);
```
NEW
```
    void Awake() => head = new Head(AudioSettings.outputSampleRate);

    // What walls, doors and the way around leave of it, from 0 to 1. Without the distance.
    public float Left => head.Loud;
```
OLD
```
    public void Forget() => isNew = true;
```
NEW
```
    public void Forget() => isNew = true;
    public float Loud => loud;
```

## Assets/Scripts/Mixer.cs

OLD
```
    // How a sound gets from a place to an ear, whoever that belongs to.
```
NEW
```
    // From the ears of whoever plays here, straight.
    public float Far(Vector3 place) => FindEars() ? (place - ears.transform.position).magnitude : float.PositiveInfinity;

    // How a sound gets from a place to an ear, whoever that belongs to.
```
