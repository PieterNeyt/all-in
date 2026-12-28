using System;
using System.Collections.Generic;
using UnityEngine;

// The trip of whoever plays here. Plays its acts by the clock. After everything that moves bodies and the view, because it moves them last.
[DefaultExecutionOrder(60)]
public class Tripping : MonoBehaviour
{
    [Serializable]
    public struct Part
    {
        public TripAct Act;
        public float From, Length;
    }

    public static Tripping Now { get; private set; }

    public Camera View;
    public Part[] Parts;

    [NonSerialized] public TripLook Look;
    [NonSerialized] public List<TripFriend> Friends = new List<TripFriend>();
    public TripKind Kind { get; private set; }
    // The same seed gives the same trip.
    public uint Seed { get; private set; }
    public float Seconds { get; private set; }
    // The second that the ending begins, always the last part: the finale or the landing.
    public float Ending => Parts[Parts.Length - 1].From;
    public bool HasFinale => Parts[Parts.Length - 1].Act is TripFinale;
    public bool IsOn { get; private set; }
    // Less movement, no sudden things: the player asked for it.
    public bool IsCalm => Settings.CalmCamera.IsOn;

    bool[] isPlaying;
    int prepared;

    void Awake() => Now = this;
    void OnDestroy() { if (IsOn) Stop(); if (Now == this) Now = null; }

    public void Begin(uint seed, TripKind kind)
    {
        if (IsOn) throw new InvalidOperationException("There is a trip already.");
        (Seed, Kind, Seconds, IsOn, isPlaying, prepared) = (seed, kind, 0f, true, new bool[Parts.Length], 0);
    }

    // Straight to a moment, for whoever tests.
    public void GoTo(float seconds) => Seconds = seconds;

    public void Stop()
    {
        for (int i = 0; i < Parts.Length; i++) if (isPlaying[i]) Parts[i].Act.End(this);
        (IsOn, Look) = (false, default);
    }

    void LateUpdate()
    {
        if (!IsOn) return;
        Seconds += Time.deltaTime;
        Look = TripMood.At(Seconds, Ending);
        // Spread over the quiet seconds, so nobody feels it.
        if (prepared < Parts.Length && Seconds > 1f + prepared * (TripRules.Quiet - 1f) / Parts.Length) Parts[prepared++].Act.Prepare();
        bool isOver = true;
        for (int i = 0; i < Parts.Length; i++)
        {
            Part part = Parts[i];
            float at = Seconds - part.From;
            bool isNow = at >= 0f && at < part.Length;
            isOver &= at >= part.Length;
            if (isNow && !isPlaying[i]) part.Act.Begin(this);
            if (!isNow && isPlaying[i]) part.Act.End(this);
            isPlaying[i] = isNow;
            if (isNow) part.Act.Show(this, at, part.Length);
        }
        if (isOver) Stop();
    }
}
