using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Editor: the dark of the dinner, and what sleepy eyes make of it.
public static class DinnerLook
{
    const string LookPath = "Assets/Settings/Hall.asset", DrowsyPath = "Assets/Settings/Drowsy.asset";

    public static void Darkness()
    {
        // As in the great hall: it only keeps the corners from being pure black.
        var night = new GameObject("Night").AddComponent<Light>();
        night.type = LightType.Directional;
        night.transform.rotation = Quaternion.Euler(60f, 200f, 0f);
        (night.color, night.intensity) = (new Color(0.4f, 0.5f, 0.8f), 0.02f);
        var air = new GameObject("Dust").AddComponent<Air>();
        (air.Sun, air.Mist, air.Glow) = (night, new Color(0.012f, 0.01f, 0.012f), new Color(0.012f, 0.01f, 0.012f));
        (air.Density, air.Floor, air.Height, air.Indoors) = (0.012f, 0f, 12f, true);
        air.Set();
        (RenderSettings.skybox, RenderSettings.sun) = (null, night);
        (RenderSettings.defaultReflectionMode, RenderSettings.customReflectionTexture) = (DefaultReflectionMode.Custom, null);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (new Color(0.05f, 0.054f, 0.07f), new Color(0.055f, 0.057f, 0.068f), new Color(0.045f, 0.042f, 0.045f));
        var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
        if (look == null) throw new FileNotFoundException($"There is no {LookPath}: build the hall first.");
        new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>().sharedProfile = look;
    }

    public static UnityEngine.Rendering.Volume Drowsy()
    {
        AssetDatabase.DeleteAsset(DrowsyPath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, DrowsyPath);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>();
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        var blur = Effect<DepthOfField>();
        blur.mode.Override(DepthOfFieldMode.Gaussian);
        blur.gaussianStart.Override(0.1f);
        blur.gaussianEnd.Override(1.6f);
        blur.gaussianMaxRadius.Override(1.5f);
        Effect<Vignette>().intensity.Override(0.6f);
        Effect<ChromaticAberration>().intensity.Override(0.7f);
        Effect<ColorAdjustments>().saturation.Override(-45f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        var volume = new GameObject("Drowsy").AddComponent<UnityEngine.Rendering.Volume>();
        (volume.sharedProfile, volume.priority, volume.weight) = (profile, 5f, 0f);
        return volume;
    }

    // Behind the words, so that they can still be read. The flash shines through the lids.
    public static void Curtain(Transform canvas, DinnerScreen screen)
    {
        screen.Flash = StorySetup.Dark(canvas, "Flash");
        screen.Flash.transform.SetAsFirstSibling();
        (screen.Top, screen.Bottom) = (Lid(canvas, "Upper eyelid"), Lid(canvas, "Lower eyelid"));
    }

    static Image Lid(Transform canvas, string name)
    {
        var lid = new GameObject(name).AddComponent<Image>();
        lid.rectTransform.SetParent(canvas, false);
        (lid.color, lid.raycastTarget, lid.enabled) = (Color.black, false, false);
        (lid.rectTransform.offsetMin, lid.rectTransform.offsetMax) = (Vector2.zero, Vector2.zero);
        lid.transform.SetAsFirstSibling();
        return lid;
    }
}
