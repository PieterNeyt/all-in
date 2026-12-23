using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The settings that belong to no part of the game.
public static class Comforts
{
    public static readonly Setting
        StickSpeed = new Setting("Stick speed", 2, 20, 1, 8, v => v.ToString()),
        RunToggles = new Setting("Running", 0, 1, 1, 0, v => v == 1 ? "Press once" : "Hold"),
        CrouchToggles = new Setting("Crouching", 0, 1, 1, 0, v => v == 1 ? "Press once" : "Hold"),
        Brightness = new Setting("Brightness", -6, 6, 1, 0, v => v > 0 ? "+" + v : v.ToString());

    public static readonly Setting[] All = { StickSpeed, RunToggles, CrouchToggles, Brightness };
}

// One more look over that of every scene. It only changes the table of colours that URP makes anyway, so it costs next to nothing.
// The dark opens up and black stays black, unlike with exposure.
public static class Brightness
{
    const float Step = 0.05f, Priority = 100f;

    static Volume volume;
    static LiftGammaGain look;

    // What a colour (0 to 1, in linear light) is raised to.
    public static float Power => 1f / (1f + Comforts.Brightness.Value * Step);

    public static void Apply()
    {
        if (volume == null)
        {
            volume = new GameObject("Brightness").AddComponent<Volume>();
            UnityEngine.Object.DontDestroyOnLoad(volume.gameObject);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            look = profile.Add<LiftGammaGain>();
            (volume.isGlobal, volume.priority, volume.sharedProfile) = (true, Priority, profile);
        }
        look.gamma.Override(new Vector4(1f, 1f, 1f, Comforts.Brightness.Value * Step));
        volume.enabled = Comforts.Brightness.Value != 0;
    }
}

// Shown once by itself, before the first night.
public class BrightnessPage : Sheet
{
    const string Key = "Brightness seen";
    // How much light the face gives when nothing is changed: just above black on a screen that is right.
    const float Light = 0.0035f;

    Sketch face;
    int shown = int.MinValue;

    public static bool WasSeen => PlayerPrefs.GetInt(Key, 0) == 1;

    public static BrightnessPage Open(Action closed)
    {
        PlayerPrefs.SetInt(Key, 1);
        return Open<BrightnessPage>("Brightness", closed);
    }

    protected override void Write()
    {
        // Nothing bright around it, or the eyes do not get used to the dark.
        Paper.Block("Dark", transform, Vector2.zero, new Vector2(4000f, 2000f), Color.black);
        RectTransform card = Paper.Card(transform, new Vector2(SettingsPage.Wide, 600f), "HOW DARK IS IT THERE?");
        Transform night = Paper.Block("Night", card, new Vector2(0f, 65f), new Vector2(560f, 270f), Color.black).transform;
        face = Sketch.Add(night, Vector2.zero, HowPages.Face());
        Paper.Write(card, "Move it until the face is just barely visible.", 22, new Vector2(0f, -98f), new Vector2(620f, 32f), TextAnchor.MiddleCenter, Paper.Ink);
        SettingRow row = Paper.Line<SettingRow>(card, new Vector2(0f, -150f), new Vector2(620f, 44f));
        row.Fill(Comforts.Brightness);
        Paper.Button(card, "DONE", new Vector2(0f, -258f), new Vector2(200f, 44f), Close);
        row.Select();
    }

    // The same sum as the picture of the game gets, because paper lies on top of that.
    void Update()
    {
        if (shown == Comforts.Brightness.Value) return;
        shown = Comforts.Brightness.Value;
        float light = Mathf.LinearToGammaSpace(Mathf.Pow(Light, Brightness.Power));
        face.color = new Color(light, light, light);
    }
}
