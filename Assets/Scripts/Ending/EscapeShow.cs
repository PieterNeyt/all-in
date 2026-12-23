using System;
using UnityEngine;

// Shows what EscapeGame knows: doors, wheel, gate, the light outside and the sun in the dining hall. Every machine for itself.
[DefaultExecutionOrder(29)]
public class EscapeShow : MonoBehaviour
{
    public const float SunAfter = 13f, SunTime = 8f;
    const float Strikes = 7f, StrikeEvery = 1.7f, WaveTime = 2.2f, GateOpen = 72f, DoorOpen = 88f, LeafOpen = -172f, BlackAfter = 0.35f;

    [Serializable]
    public struct Weather
    {
        public Color Mist, Glow, Sky, Equator, Ground;
        public float Density, Floor, Height, Light;
    }

    public EscapeGame Game;
    public HostHands Hands;
    public Gait[] Bodies;
    public Camera View;
    public Transform LastDoor; // hinge of the door behind the two bolts
    public Transform[] Bolts, Gates, CastleDoors;
    public Transform Wheel, Sandwich;
    public GameObject[] Halls, Yard, Dining;
    public Collider[] GateShut, LastDoorShut;
    public Transform Doorway;
    public Air Air;
    public Light Dawn;
    public Weather In, Out;
    // Of the bro at the table: he is not on two chairs at once.
    public GameObject BroAtDoor;
    public MeshFilter[] Windows;
    public Light[] SunLamps;
    public Transform ClockAt;
    public Transform HostSeat;

    static readonly Color SunColor = new Color(1.9f, 1.05f, 0.42f);

    readonly float[] waved = { -9f, -9f }, boltAt = new float[2], sunPower = new float[8];
    readonly int[] waves = new int[2];
    readonly Vector3[] boltRest = new Vector3[2];
    bool hadSandwich;
    Quaternion[] gateRest, doorRest;
    Quaternion wheelRest, leafRest;
    Color[][] nightWindows, windows;
    float leaf, wheel, gate, back, sun, atTable;
    float untilRattle;
    int struck, passing = -1;
    bool wasOpen;
    readonly bool[] isSat = new bool[2];
    EscapeStep heard;

    void Start()
    {
        gateRest = Array.ConvertAll(Gates, g => g.localRotation);
        doorRest = Array.ConvertAll(CastleDoors, d => d.localRotation);
        (wheelRest, leafRest) = (Wheel.localRotation, LastDoor.localRotation);
        for (int i = 0; i < 2; i++) boltRest[i] = Bolts[i].localPosition;
        nightWindows = Array.ConvertAll(Windows, w => w.mesh.colors);
        windows = Array.ConvertAll(nightWindows, c => (Color[])c.Clone());
        for (int i = 0; i < SunLamps.Length; i++) (sunPower[i], SunLamps[i].intensity) = (SunLamps[i].intensity, 0f);
    }

    void Update()
    {
        EscapeState now = Game.State;
        // Not before it is black.
        atTable = now.Step == EscapeStep.Breakfast || now.Step == EscapeStep.Morning ? atTable + Time.deltaTime : 0f;
        bool isAtTable = atTable > BlackAfter;
        Put(Halls, !isAtTable);
        Put(Yard, !isAtTable && now.Step != EscapeStep.Frames);
        Put(Dining, isAtTable);
        if (BroAtDoor.activeSelf == isAtTable) BroAtDoor.SetActive(!isAtTable);
        Sandwich.gameObject.SetActive(now.HasSandwich);
        Doors(now);
        Light(isAtTable, now.Step);
        if (now.Step == EscapeStep.Morning) Rise();
        else (sun, struck) = (0f, 0);
        Hear(now, isAtTable);
        (Hands.IsUnseen, Hands.Wave, Hands.Seat) = (!now.IsHostShown, now.HostWave, isAtTable ? HostSeat : null);
    }

    // Where you are, who gets up or sits down, and the music: none before the sun is there.
    void Hear(EscapeState now, bool isAtTable)
    {
        Mixer mixer = Mixer.Here;
        bool isOutside = now.Step > EscapeStep.Frames && !IsInWing(View.transform.position - Doorway.position);
        mixer.Place(isAtTable ? "Dining" : isOutside ? "Yard" : "gallery");
        if (now.Passing != passing && now.Passing >= 0) mixer.Play("Rug lifted", BroAtDoor.transform.position + Vector3.up, 0.7f);
        if (now.HasSandwich && !hadSandwich) mixer.Play("Paper rustles", BroAtDoor.transform.position + Vector3.up * 0.8f);
        (passing, hadSandwich) = (now.Passing, now.HasSandwich);
        for (int i = 0; i < 2; i++)
        {
            bool isSitting = now.Seats[i] >= 0;
            if (isSitting != isSat[i]) mixer.Play(now.Step == EscapeStep.Yard || now.Step == EscapeStep.Away ? "Van door" : "Creak", NetStage.Now.Bodies[i].Eye.position, 0.8f);
            isSat[i] = isSitting;
        }
        if (now.Step == EscapeStep.Away && heard == EscapeStep.Yard) mixer.Play("Van starts", Game.VanSeats[0].transform.position);
        heard = now.Step;
        if (now.Step == EscapeStep.Morning && sun < SunAfter) mixer.Hold(0.5f);
        mixer.Piece(now.Step == EscapeStep.Morning ? "Music safe" : null);
    }

    // The outer walls of the corridor and the hall of frames, see EndingModels.
    static bool IsInWing(Vector3 at) => at.z > 0f && at.z < 13.5f && at.x > -2.1f && at.x < (at.z < 8.4f ? 2.1f : 17.6f);

    static void Put(GameObject[] things, bool isOn)
    {
        foreach (GameObject thing in things) if (thing.activeSelf != isOn) thing.SetActive(isOn);
    }

    void Doors(EscapeState now)
    {
        float delta = Time.deltaTime;
        for (int i = 0; i < 2; i++)
        {
            if (now.Bolts[i] && boltAt[i] == 0f) Mixer.Here.Play("Bolt slides", Bolts[i].position);
            boltAt[i] = Mathf.MoveTowards(boltAt[i], now.Bolts[i] ? 1f : 0f, delta * 2.5f);
            Bolts[i].localPosition = boltRest[i] + Vector3.left * (0.13f * Mathf.SmoothStep(0f, 1f, boltAt[i]));
        }
        bool isOpen = now.Step > EscapeStep.Frames;
        if (isOpen && leaf == 0f) Mixer.Here.Play("Door opens", LastDoor.position, 0.9f);
        leaf = Mathf.MoveTowards(leaf, isOpen ? 1f : 0f, delta * 0.45f);
        LastDoor.localRotation = leafRest * Quaternion.Euler(0f, LeafOpen * Mathf.SmoothStep(0f, 1f, leaf), 0f);
        foreach (Collider shut in LastDoorShut) shut.enabled = !isOpen;

        bool isRight = Array.IndexOf(now.Grips, EscapeGrip.WheelRight) >= 0, isLeft = Array.IndexOf(now.Grips, EscapeGrip.WheelLeft) >= 0;
        if (isRight && now.Wheel < 1f) Mixer.Here.Keep("Gate wheel", Wheel, 0.9f, 0.9f + 0.25f * now.Wheel);
        // Nobody holds it.
        if (!isRight && now.Wheel > 0f && !now.IsGateOpen) Mixer.Here.Keep("Gate chain", Wheel, 0.8f, 0.85f + 0.3f * now.Wheel);
        untilRattle -= delta;
        if (isLeft && untilRattle <= 0f)
        {
            untilRattle = 0.8f;
            Mixer.Here.Play("Cage rattles", Wheel.position, 0.5f);
        }
        wheel = Mathf.Lerp(wheel, now.Wheel, 1f - Mathf.Exp(-12f * delta));
        // The wrong way it only shakes.
        Wheel.localRotation = wheelRest * Quaternion.Euler(0f, 0f, wheel * -400f + (isLeft ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 5f : 0f));

        // As long as it moves: loud while somebody pushes, softer when it falls back.
        if (Mathf.Abs(now.Gate - gate) > 0.003f) Mixer.Here.Keep("Gate groans", Gates[0], now.Gate > gate ? 1f : 0.45f, now.Gate > gate ? 0.9f + 0.2f * gate : 0.8f);
        // Whoever comes in later finds it open.
        if (now.IsGateOpen && !wasOpen && gate > 0.5f)
        {
            Mixer.Here.Play("Gate bangs open", Gates[0].position);
            Mixer.Here.Sting("Music won");
        }
        wasOpen = now.IsGateOpen;
        gate = Mathf.Abs(now.Gate - gate) < 0.002f ? now.Gate : Mathf.Lerp(gate, now.Gate, 1f - Mathf.Exp(-12f * delta));
        for (int i = 0; i < 2; i++) Gates[i].localRotation = gateRest[i] * Quaternion.Euler(0f, (i == 0 ? GateOpen : -GateOpen) * gate, 0f);
        foreach (Collider shut in GateShut) shut.enabled = !now.IsGateOpen;

        bool isWelcome = Game.IsAtDoors(NetStage.Now.Me) || Game.IsAtDoors(NetStage.Now.Other);
        if (isWelcome && back == 0f) Mixer.Here.Play("Hall door", CastleDoors[0].position, 0.9f);
        back = Mathf.MoveTowards(back, isWelcome ? 1f : 0f, delta * 0.5f);
        for (int i = 0; i < 2; i++) CastleDoors[i].localRotation = doorRest[i] * Quaternion.Euler(0f, (i == 0 ? -DoorOpen : DoorOpen) * Mathf.SmoothStep(0f, 1f, back), 0f);
    }

    // The closer to the open air, the more of the morning there is.
    void Light(bool isAtTable, EscapeStep step)
    {
        bool isOpen = !isAtTable && step != EscapeStep.Frames;
        Vector3 at = View.transform.position - Doorway.position;
        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = IsInWing(at) ? 0f : Mathf.InverseLerp(0.85f, 2.1f, Mathf.Abs(at.x));
        float t = !isOpen ? 0f : Mathf.Lerp(0.12f, 1f, Mathf.Max(ahead, beside));
        View.clearFlags = isOpen ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        View.farClipPlane = isOpen ? 420f : 60f;
        Dawn.intensity = Mathf.Lerp(In.Light, Out.Light, t);
        RenderSettings.ambientSkyColor = Color.Lerp(In.Sky, Out.Sky, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(In.Equator, Out.Equator, t);
        RenderSettings.ambientGroundColor = Color.Lerp(In.Ground, Out.Ground, t);
        (Air.Mist, Air.Glow) = (Color.Lerp(In.Mist, Out.Mist, t), Color.Lerp(In.Glow, Out.Glow, t));
        (Air.Density, Air.Floor, Air.Height) = (Mathf.Lerp(In.Density, Out.Density, t), t > 0f ? Out.Floor : In.Floor, Mathf.Lerp(In.Height, Out.Height, t));
        Air.Set();
    }

    // For the first time in a hundred years.
    void Rise()
    {
        sun += Time.deltaTime;
        if (struck < Strikes && sun > 1.5f + struck * StrikeEvery)
        {
            struck++;
            Mixer.Here.Play("Clock strike", ClockAt.position);
        }
        float t = Mathf.SmoothStep(0f, 1f, (sun - SunAfter) / SunTime);
        if (sun < SunAfter) return;
        for (int i = 0; i < SunLamps.Length; i++) SunLamps[i].intensity = sunPower[i] * t;
        // Light() makes it night again every frame, the windows stay as they are.
        for (int i = 0; i < Windows.Length && sun < SunAfter + SunTime + 1f; i++)
        {
            for (int k = 0; k < windows[i].Length; k++) windows[i][k] = Color.Lerp(nightWindows[i][k], SunColor, t);
            Windows[i].mesh.colors = windows[i];
        }
        RenderSettings.ambientSkyColor = Color.Lerp(In.Sky, new Color(0.5f, 0.36f, 0.22f), t);
        RenderSettings.ambientEquatorColor = Color.Lerp(In.Equator, new Color(0.55f, 0.36f, 0.2f), t);
    }

    // After the bodies have moved.
    void LateUpdate()
    {
        EscapeState now = Game.State;
        for (int i = 0; i < 2; i++)
        {
            if (now.Waves[i] != waves[i]) (waves[i], waved[i]) = (now.Waves[i], Time.time);
            if (now.Seats[i] >= 0) continue;
            Walker walker = Bodies[i].Walker;
            if (Time.time - waved[i] < WaveTime) HostHands.Raise(walker, 0, Time.time);
            if (now.Grips[i] == EscapeGrip.None) continue;
            Vector3 thing = now.Grips[i] == EscapeGrip.Gate ? walker.Chest + walker.transform.forward * 0.22f : Wheel.position;
            for (int hand = 0; hand < 2; hand++) walker.Hand(hand, thing + walker.transform.right * (hand == 0 ? -0.2f : 0.2f), 0.8f);
        }
    }
}
