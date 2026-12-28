using System;
using UnityEngine;
using Object = UnityEngine.Object;

// One choice of the player: a whole number between two ends, kept between games.
public class Setting
{
    public readonly string Name;
    public readonly int Low, Step;
    // Many choices are a bar, a few are walked through.
    public readonly bool IsBar;

    protected readonly string key;
    readonly Func<int, string> words;
    readonly int high;
    protected int value;

    public Setting(string name, int low, int high, int step, int standard, Func<int, string> words)
    {
        (Name, Low, this.high, Step, IsBar, this.words, key) = (name, low, high, step, high - low > 3, words, "Setting " + name);
        value = Mathf.Clamp(PlayerPrefs.GetInt(key, standard), low, high);
    }

    public Setting(string name, bool standard) : this(name, 0, 1, 1, standard ? 1 : 0, v => v == 1 ? "On" : "Off") { }

    public virtual int High => high;
    public string Words => words(Value);
    public bool IsOn => value == 1;

    public virtual int Value
    {
        get => value;
        set
        {
            int wanted = Mathf.Clamp(value, Low, High);
            if (wanted == this.value) return;
            this.value = wanted;
            PlayerPrefs.SetInt(key, wanted);
            Settings.Apply();
        }
    }
}

// The level of the picture. What the player chose himself is never changed; until then AutoQuality may go down, and that is kept for this graphics card.
public class QualitySetting : Setting
{
    const int Medium = 1;

    static string Found => "Quality found for " + SystemInfo.graphicsDeviceName;

    public QualitySetting() : base("Quality", 0, QualitySettings.names.Length - 1, 1, PlayerPrefs.GetInt(Found, Medium), v => QualitySettings.names[v]) { }

    // Only what the player chooses is written under the key of the setting.
    public bool MayLower => !PlayerPrefs.HasKey(key) && value > Low;

    public void Lower()
    {
        PlayerPrefs.SetInt(Found, --value);
        Settings.SetLevel(value);
    }
}

// Which microphone. Kept by its name, because the order changes with everything that is plugged in.
public class MicrophoneSetting : Setting
{
    public MicrophoneSetting() : base("Microphone", 0, 1, 1, 0, Called) { }

    static string Called(int value)
    {
        if (value == 0) return "Of Windows";
        string name = UnityEngine.Microphone.devices[value - 1];
        return name.Length > 18 ? name.Substring(0, 17).TrimEnd() + "." : name;
    }

    // Null is the one that Windows would choose, also when the chosen one is not there.
    public string Device
    {
        get
        {
            string name = PlayerPrefs.GetString(key, "");
            return name != "" && Array.IndexOf(UnityEngine.Microphone.devices, name) >= 0 ? name : null;
        }
    }

    public override int High => UnityEngine.Microphone.devices.Length;

    public override int Value
    {
        get => Array.IndexOf(UnityEngine.Microphone.devices, Device) + 1;
        set => PlayerPrefs.SetString(key, value <= 0 || High == 0 ? "" : UnityEngine.Microphone.devices[Mathf.Min(value, High) - 1]);
    }
}

public static class Settings
{
    public static readonly Setting
        MouseSpeed = new Setting("Mouse speed", 1, 30, 1, 10, v => $"{v / 10}.{v % 10}"),
        Invert = new Setting("Invert mouse", false),
        Volume = new Setting("Volume", 0, 20, 1, 20, v => v * 5 + "%"),
        FriendVoice = new Setting("Friends' voices", 0, 30, 1, 10, v => v * 10 + "%"),
        GhostVoice = new Setting("Ghost voices", 0, 30, 1, 10, v => v * 10 + "%"),
        Characters = new Setting("Characters talking", 0, 20, 1, 10, v => v * 10 + "%"),
        BodySounds = new Setting("Steps, heart and breath", 0, 20, 1, 10, v => v * 10 + "%"),
        Subtitles = new Setting("Subtitles", true),
        SubtitleSize = new Setting("Subtitle size", 0, 2, 1, 1, v => new[] { "Small", "Medium", "Large" }[v]),
        FullScreen = new Setting("Full screen", Screen.fullScreen),
        View = new Setting("Field of view", 60, 90, 2, 68, v => v + "\u00b0"),
        CalmCamera = new Setting("Reduce camera movement", false),
        JumpScares = new Setting("Jump scares", 0, 1, 1, 1, v => v == 1 ? "On" : "Fewer"),
        FewFlashes = new Setting("Fewer flashes", false),
        Gore = new Setting("Gore", 0, 1, 1, 1, v => v == 1 ? "On" : "Less");

    public static readonly QualitySetting Quality = new QualitySetting();

    // In the order of the page.
    public static readonly Setting[] All = { MouseSpeed, Invert, View, CalmCamera, JumpScares, FewFlashes, Gore, Volume, FriendVoice, GhostVoice, Characters, BodySounds, Subtitles, SubtitleSize, Quality, FullScreen };

    public static readonly Setting
        Headphones = new Setting("Headphones", true),
        VoiceChat = new Setting("Voice chat", 0, 2, 1, 2, v => new[] { "Off", "Push to talk", "Open microphone" }[v]),
        HostHears = new Setting("The host hears you", true);
    public static readonly MicrophoneSetting Microphone = new MicrophoneSetting();
    public static readonly Setting[] Voices = { Headphones, VoiceChat, Microphone, HostHears };

    public static float Loudness => Volume.Value / (float)Volume.High;
    // Of the steps and the breath of whoever hunts, and of your own heart and breath.
    public static float BodyLoudness => BodySounds.Value / 10f;
    // What a movement of the mouse is multiplied with.
    public static Vector2 Mouse => new Vector2(1f, Invert.IsOn ? -1f : 1f) * (MouseSpeed.Value / 10f);
    // On a screen that is 720 high.
    public static int SubtitleFont => new[] { 21, 27, 36 }[SubtitleSize.Value];

    // How much of the fine detail of a surface goes, for every quality level.
    static readonly float[] plain = { 1f, 0.5f, 0f, 0f };

    public static void SetLevel(int level)
    {
        if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        Shader.SetGlobalFloat("_Plain", plain[level]);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Apply()
    {
        AudioListener.volume = Loudness;
        // All blood turns into old wine.
        Shader.SetGlobalFloat("_LessGore", Gore.IsOn ? 0f : 1f);
        SetLevel(Quality.Value);
        // The whole screen always as sharp as the screen is, also when the last game was on another screen. A window always three quarters of it.
        DisplayInfo screen = Screen.mainWindowDisplayInfo;
        (int wide, int high) = (screen.width, screen.height);
        if (FullScreen.IsOn && (!Screen.fullScreen || Screen.width != wide || Screen.height != high)) Screen.SetResolution(wide, high, FullScreenMode.FullScreenWindow);
        else if (!FullScreen.IsOn && Screen.fullScreen) Screen.SetResolution(wide * 3 / 4, high * 3 / 4, FullScreenMode.Windowed);
        // Only the body you are in has a camera.
        foreach (Player player in Object.FindObjectsByType<Player>())
        {
            var eye = player.Eye.GetComponentInChildren<Camera>();
            if (eye != null) eye.fieldOfView = View.Value;
        }
        Brightness.Apply();
    }
}
