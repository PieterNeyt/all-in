using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What the drug room does to the eyes of whoever plays here: the edge closes in, the colours go wrong and everything swims.
public class ChoreDizzy : MonoBehaviour
{
    const float Comes = 0.9f, Goes = 0.35f, Edge = 0.52f, Hue = 24f, Grey = 25f, Bends = 0.3f, Splits = 0.55f, Slow = 0.7f, Priority = 45f;

    Volume volume;
    VolumeProfile profile;
    LensDistortion lens;
    ColorAdjustments colours;
    float wanted, much;

    void Awake()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume = gameObject.AddComponent<Volume>();
        (volume.sharedProfile, volume.priority, volume.weight) = (profile, Priority, 0f);
        var edge = profile.Add<Vignette>();
        edge.intensity.Override(Edge);
        edge.smoothness.Override(0.7f);
        edge.color.Override(new Color(0.02f, 0.05f, 0.01f));
        profile.Add<ChromaticAberration>().intensity.Override(Splits);
        colours = profile.Add<ColorAdjustments>();
        colours.saturation.Override(-Grey);
        lens = profile.Add<LensDistortion>();
    }

    void OnDestroy() => Destroy(profile);

    // Every frame, from 0 to 1.
    public void Show(float dizzy) => wanted = Mathf.Max(wanted, dizzy);

    void LateUpdate()
    {
        much = Mathf.MoveTowards(much, wanted, (wanted > much ? Comes : Goes) * Time.deltaTime);
        wanted = 0f;
        volume.weight = much;
        if (much == 0f) return;
        float wave = Mathf.Sin(Time.time * Slow * 2f), other = Mathf.Sin(Time.time * Slow * 3.1f + 1f);
        colours.hueShift.Override(Hue * wave);
        lens.intensity.Override(Settings.CalmCamera.IsOn ? 0f : Bends * other);
    }
}
