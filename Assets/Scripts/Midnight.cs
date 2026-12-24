using System;
using System.Collections.Generic;
using UnityEngine;

// The great clock strikes twelve, and then it turns around. Everything follows from one clock, so any moment can be shown.
public class Midnight : MonoBehaviour
{
    // In seconds since midnight.
    const int Strokes = 12;
    public const float Stroke = 1.6f;
    const float Silence = 2.5f, LastStroke = (Strokes - 1) * Stroke;
    public const float TurnStart = LastStroke + Stroke + Silence;
    const float TurnLength = 3.5f, TurnEnd = TurnStart + TurnLength, LooksAt = TurnEnd + 0.4f;
    public const float LaughStart = LooksAt + 2f;
    const float LaughLength = 6f, LaughEnd = LaughStart + LaughLength;
    const float LampsBack = 0.45f, MostDimmed = 0.93f, DimmedAfter = 0.5f;
    static readonly Color Red = new Color(1f, 0.16f, 0.07f);
    static readonly Vector3 JawOpen = new Vector3(0f, -0.3f, 0.14f);
    static readonly int Dimmed = Shader.PropertyToID("_Dimmed");

    // Second and degrees: sticks twice, slips back a little, and then lets go. The same moments as in ClockSound.
    static readonly (float at, float degrees)[] Movement = { (0f, 0f), (0.15f, 0f), (0.85f, 44f), (0.95f, 41f), (1.4f, 41f), (2f, 83f), (2.1f, 79f), (2.75f, 79f), (3.05f, 180f), (3.17f, 173f), (3.29f, 180f), (3.39f, 178f), (TurnLength, 180f) };
    // When the jaw falls shut in the laugh. The same moments as in ClockSound.
    static readonly float[] Knocks = { 0.8f, 1.4f, 1.92f, 2.38f, 2.8f, 3.26f, 3.84f, 4.6f, 5.6f };

    public Transform Turn, HourHand, MinuteHand, Pupils, Jaw;
    public Light[] Lamps;
    public Light FaceLight;
    public List<Camera> Viewers = new List<Camera>();
    public AudioSource Voice;
    public AudioClip Strike, Gears, Laugh;
    public float StartMinutes = 1435f;
    public bool IsRunning;

    public event Action Struck;

    float at, faceIntensity;
    float[] intensities;
    Color[] colors;
    int[] goesWith;

    void Awake()
    {
        at = (StartMinutes - 1440f) * 60f;
        faceIntensity = FaceLight.intensity;
        intensities = Array.ConvertAll(Lamps, l => l.intensity);
        colors = Array.ConvertAll(Lamps, l => l.color);
        // The dark comes from the far end of the hall towards the clock.
        float[] far = Array.ConvertAll(Lamps, l => -Vector3.Distance(l.transform.position, Turn.position));
        var order = new int[Lamps.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(far, order);
        goesWith = new int[Lamps.Length];
        for (int i = 0; i < order.Length; i++) goesWith[order[i]] = Mathf.CeilToInt((i + 1f) * Strokes / order.Length) - 1;
        Show(at);
        Tune.Button("Time/Midnight now", () => (at, IsRunning) = (-2f, true), this);
        Tune.Button("Time/One minute to midnight", () => (at, IsRunning) = (-60f, true), this);
        Tune.Text("Time/Until midnight", () => at < 0f ? $"{-at:0} s{(IsRunning ? "" : ", stands still")}" : "it has struck", this);
    }

    void OnDisable() => Shader.SetGlobalFloat(Dimmed, 0f);

    // After everybody has moved, otherwise the pupils are one frame late.
    void LateUpdate()
    {
        if (!IsRunning) return;
        float before = at;
        at += Time.deltaTime;
        Show(at);
        bool IsNow(float moment) => before <= moment && at > moment;
        for (int i = 0; i < Strokes; i++)
            if (IsNow(i * Stroke)) Voice.PlayOneShot(Strike);
        if (IsNow(TurnStart)) Voice.PlayOneShot(Gears);
        if (IsNow(LaughStart)) Voice.PlayOneShot(Laugh);
        if (IsNow(LaughEnd)) Struck?.Invoke();
    }

    public void Show(float at)
    {
        ShowHands(at);
        Turn.localRotation = Quaternion.Euler(0f, TurnedAt(at - TurnStart), 0f);
        float open = OpenAt(at - LaughStart);
        Jaw.localPosition = JawOpen * open;
        Jaw.localRotation = Quaternion.Euler(0f, 0f, 3f * open);
        Pupils.localPosition = Look(at);
        ShowLamps(at);
        ShowFaceLight(at, open);
        Shader.SetGlobalFloat(Dimmed, DimmedAt(at));
    }

    // The hands jump every minute, for the last time at midnight.
    public void ShowHands(float at)
    {
        float minutes = Mathf.Min(at, 1f) / 60f, whole = Mathf.Floor(minutes), shown = whole - 1f + Ease((minutes - whole) * 60f / 0.3f);
        HourHand.localRotation = Quaternion.Euler(0f, 0f, shown * 0.5f);
        MinuteHand.localRotation = Quaternion.Euler(0f, 0f, shown * 6f);
    }

    static float TurnedAt(float t)
    {
        for (int i = 1; i < Movement.Length; i++)
            if (t < Movement[i].at) return Mathf.Lerp(Movement[i - 1].degrees, Movement[i].degrees, Ease((t - Movement[i - 1].at) / (Movement[i].at - Movement[i - 1].at)));
        return 180f;
    }

    // Sinks open first; after that it snaps shut on every knock and falls open again.
    static float OpenAt(float t)
    {
        for (int i = 0; i < Knocks.Length; i++)
            if (t < Knocks[i])
            {
                float opened = i == 0 ? Ease(t / 0.6f) : Ease((t - Knocks[i - 1]) / 0.18f) * Mathf.Lerp(1f, 0.7f, i / 8f);
                return opened * Ease((Knocks[i] - t) / 0.1f);
            }
        return 0f;
    }

    Vector3 Look(float at)
    {
        if (at < LooksAt || Viewers.Count == 0) return Vector3.zero;
        Transform nearest = Viewers[0].transform;
        foreach (Camera viewer in Viewers)
            if ((viewer.transform.position - Turn.position).sqrMagnitude < (nearest.position - Turn.position).sqrMagnitude) nearest = viewer.transform;
        Vector3 way = Pupils.parent.InverseTransformPoint(nearest.position).normalized;
        return new Vector3(Mathf.Clamp(way.x * 2f, -1f, 1f) * 0.1f, Mathf.Clamp(way.y * 1.3f, -1f, 1f) * 0.05f, 0f) * Ease((at - LooksAt) / 0.12f);
    }

    void ShowLamps(float at)
    {
        bool isBack = at >= LaughEnd;
        for (int i = 0; i < Lamps.Length; i++)
        {
            float since = at - goesWith[i] * Stroke, level = 1f;
            if (isBack) level = LampsBack * Ease((at - LaughEnd - i * 0.1f) / 2f) * (0.85f + 0.3f * Mathf.PerlinNoise(at * 3f, i * 3.7f));
            else if (since > 0f) level = since > 0.55f ? 0f : Mathf.PerlinNoise(at * 14f, i * 3.7f) > 0.52f ? 0.8f : 0.06f;
            Lamps[i].intensity = intensities[i] * level;
            Lamps[i].color = isBack ? Color.Lerp(colors[i], Red, 0.6f) : colors[i];
        }
    }

    // Only an ember while it turns; with the last blow the face stands in the light.
    void ShowFaceLight(float at, float open)
    {
        float level = 1f - 0.9f * Ease((at - LastStroke - Stroke) / 0.6f);
        if (at > TurnStart + 3.05f) level = Mathf.Lerp(0.6f, 1f, open) * (0.88f + 0.24f * Mathf.PerlinNoise(at * 5f, 1f));
        FaceLight.intensity = faceIntensity * level;
    }

    // The baked light goes along with the lamps, a step with every stroke.
    public static float DimmedAt(float at)
    {
        if (at < 0f) return 0f;
        if (at >= LaughEnd) return Mathf.Lerp(MostDimmed, DimmedAfter, Ease((at - LaughEnd) / 2.5f));
        int stroke = Mathf.Min((int)(at / Stroke), Strokes - 1);
        return MostDimmed * (stroke + Ease((at - stroke * Stroke) / 0.55f)) / Strokes;
    }

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
}
