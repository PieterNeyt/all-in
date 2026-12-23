using System;
using UnityEngine;
using Object = UnityEngine.Object;

// One choice of the player: a whole number between two ends, kept between games.
public class Setting
{
    public readonly string Name;
    public readonly int Low, High, Step;

    readonly string key;
    readonly Func<int, string> words;
    int value;

    public Setting(string name, int low, int high, int step, int standard, Func<int, string> words)
    {
        (Name, Low, High, Step, this.words, key) = (name, low, high, step, words, "Setting " + name);
        value = Mathf.Clamp(PlayerPrefs.GetInt(key, standard), low, high);
    }

    public Setting(string name, bool standard) : this(name, 0, 1, 1, standard ? 1 : 0, v => v == 1 ? "On" : "Off") { }

    public string Words => words(value);
    public bool IsOn => value == 1;

    public int Value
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

public static class Settings
{
    public static readonly Setting
        MouseSpeed = new Setting("Mouse speed", 1, 30, 1, 10, v => $"{v / 10}.{v % 10}"),
        Invert = new Setting("Invert mouse", false),
        Volume = new Setting("Volume", 0, 20, 1, 20, v => v * 5 + "%"),
        Subtitles = new Setting("Subtitles", true),
        SubtitleSize = new Setting("Subtitle size", 0, 2, 1, 1, v => new[] { "Small", "Medium", "Large" }[v]),
        Quality = new Setting("Quality", 0, QualitySettings.names.Length - 1, 1, QualitySettings.GetQualityLevel(), v => QualitySettings.names[v]),
        FullScreen = new Setting("Full screen", Screen.fullScreen),
        View = new Setting("Field of view", 60, 90, 2, 68, v => v + "\u00b0"),
        CalmCamera = new Setting("Reduce camera movement", false);

    // In the order of the page.
    public static readonly Setting[] All = { MouseSpeed, Invert, View, CalmCamera, Volume, Subtitles, SubtitleSize, Quality, FullScreen };

    public static float Loudness => Volume.Value / (float)Volume.High;
    // What a movement of the mouse is multiplied with.
    public static Vector2 Mouse => new Vector2(1f, Invert.IsOn ? -1f : 1f) * (MouseSpeed.Value / 10f);
    // On a screen that is 720 high.
    public static int SubtitleFont => new[] { 21, 27, 36 }[SubtitleSize.Value];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Apply()
    {
        AudioListener.volume = Loudness;
        if (QualitySettings.GetQualityLevel() != Quality.Value) QualitySettings.SetQualityLevel(Quality.Value, true);
        if (Screen.fullScreen != FullScreen.IsOn) Screen.fullScreenMode = FullScreen.IsOn ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        foreach (Player player in Object.FindObjectsByType<Player>()) player.Eye.GetComponent<Camera>().fieldOfView = View.Value;
    }
}

// How far somebody has come. Each chapter is a scene that can be started from the menu.
public static class Chapters
{
    const string Key = "Chapter reached";

    public static readonly (string name, string scene)[] All = { ("THE ARRIVAL", "Start"), ("THE HALL", "Hall") };

    public static int Reached => PlayerPrefs.GetInt(Key, 0);

    public static void Reach(int chapter)
    {
        if (chapter <= Reached) return;
        PlayerPrefs.SetInt(Key, chapter);
        PlayerPrefs.Save();
    }
}
