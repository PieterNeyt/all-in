using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The lamps of a room while somebody is at a task there: less, and of another colour. They have owners of their own, so only while the picture is made. After NightClock, which sets the bounced light again.
[DefaultExecutionOrder(41)]
public class ChoreLight : MonoBehaviour
{
    const float Changes = 0.8f;

    public Room Room;

    Color[] own;
    Flicker[] candles;
    float wanted, dark, flicks, flicked;
    Color tint = Color.white, wantedTint = Color.white;

    void Awake() => (own, candles) = (new Color[Room.Lamps.Length], Room.GetComponentsInChildren<Flicker>(true));

    // Every frame; what makes it darkest counts.
    public void Show(float dark, Color tint)
    {
        if (dark < wanted) return;
        (wanted, wantedTint) = (dark, tint);
    }

    // Every frame, and at once: for lamps that flicker.
    public void Flicker(float dark) => flicks = Mathf.Max(flicks, dark);

    void OnEnable()
    {
        RenderPipelineManager.beginContextRendering += Take;
        RenderPipelineManager.endContextRendering += GiveBack;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginContextRendering -= Take;
        RenderPipelineManager.endContextRendering -= GiveBack;
    }

    void LateUpdate()
    {
        dark = Mathf.MoveTowards(dark, wanted, Changes * Time.deltaTime);
        tint = Color.Lerp(tint, wantedTint, 1f - Mathf.Exp(-2f * Time.deltaTime));
        (wanted, wantedTint) = (0f, Color.white);
        (flicked, flicks) = (flicks, 0f);
        if (dark > 0f || flicked > 0f) Room.GetComponent<RoomLight>().Power *= (1f - dark * 0.8f) * (1f - flicked);
        // They burn themselves again every frame.
        if (flicked > 0f && Room.IsShown) foreach (Flicker candle in candles) foreach (Transform flame in candle.Flames) flame.localScale *= 1f - flicked;
    }

    void Take(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < own.Length; i++)
        {
            own[i] = Room.Lamps[i].color;
            Room.Lamps[i].color = own[i] * tint * ((1f - dark) * (1f - flicked));
        }
    }

    void GiveBack(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < own.Length; i++) Room.Lamps[i].color = own[i];
    }
}
