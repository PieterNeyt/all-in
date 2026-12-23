using System;
using UnityEngine;

public enum Under { Stain, Scratches, Hatch }

// The corner of a carpet that can be lifted. Sits on the loose corner itself, that turns around its own x.
public class LiftRug : MonoBehaviour, IUsable
{
    const float Swing = 0.9f, LidOpen = -42f, LidWaits = 0.9f, LidTime = 0.22f;

    public Under Below;
    public float Angle;
    // Only for a hatch.
    public Transform Lid;
    public GameObject Rope;

    public event Action Asked;

    Quaternion rest;
    bool isUp;
    float up, since;

    public bool IsUp => isUp;
    public string Prompt => isUp ? "Let go" : "Lift";

    public void Use(Player player) => Asked?.Invoke();

    void Awake()
    {
        rest = transform.localRotation;
        enabled = false;
    }

    public void Show(bool isLifted)
    {
        if (isLifted == isUp) return;
        (isUp, since, enabled) = (isLifted, 0f, true);
        Mixer.Here.Play("Rug lifted", transform.position, 0.8f);
        if (Lid == null) return;
        Lid.localRotation = Quaternion.Euler(isUp ? LidOpen : 0f, 0f, 0f);
        Rope.SetActive(isUp);
    }

    void Update()
    {
        float before = since;
        since += Time.deltaTime;
        up = Mathf.MoveTowards(up, isUp ? 1f : 0f, Time.deltaTime / Swing);
        transform.localRotation = rest * Quaternion.Euler(Angle * Mathf.SmoothStep(0f, 1f, up), 0f, 0f);
        bool isDone = up == (isUp ? 1f : 0f);
        if (Lid != null && isUp)
        {
            // Pulled shut from below.
            Lid.localRotation = Quaternion.Euler(LidOpen * (1f - Mathf.Clamp01((since - LidWaits) / LidTime)), 0f, 0f);
            if (before < LidWaits + LidTime && since >= LidWaits + LidTime)
            {
                Mixer.Here.Play("Vent lid", Lid.position, 0.7f);
                Rope.SetActive(false);
            }
            isDone &= since > LidWaits + LidTime;
        }
        if (isDone) enabled = false;
    }
}
