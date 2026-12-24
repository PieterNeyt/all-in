using System;
using UnityEngine;

// A place in the bedroom where the key can lie. One click opens it, on every computer, and it stays open.
public class KeySpot : MonoBehaviour, IUsable
{
    const float Swing = 0.5f;

    public int Number;
    public string Verb = "Open", Heard;
    // What moves, and how far along its own axes: metres and degrees.
    public Transform Lid;
    public Vector3 Shift, Turned;
    // Where the key lies.
    public Transform Rest;

    Vector3 place;
    Quaternion turn;
    float open;

    bool IsOpen => NightRules.Has(Night.Now.State.Searched, Number);
    public string Prompt => IsOpen || Night.Now.State.Phase != NightPhase.Locked ? "" : Verb;

    void Awake() => (place, turn) = (Lid.localPosition, Lid.localRotation);

    public void Use(Player player) => Night.Now.Look(Number);

    void Update()
    {
        if (!IsOpen || open == 1f) return;
        if (open == 0f) Mixer.Here.Play(Heard, Lid.position, 0.7f);
        open = Mathf.MoveTowards(open, 1f, Time.deltaTime / Swing);
        float now = Mathf.SmoothStep(0f, 1f, open);
        Lid.localPosition = place + turn * Shift * now;
        Lid.localRotation = turn * Quaternion.Euler(Turned * now);
    }
}
