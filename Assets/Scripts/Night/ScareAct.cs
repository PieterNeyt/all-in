using System;
using UnityEngine;

// As far as he has come when he takes somebody: still the host, with the first cracks, half, or whole.
public enum ScareStage { Host, Cracks, Half, Demon }

// Fingers up with the palm to you, up before his own face, or past both sides of your head.
public enum ScarePalm { Round, ToYou, ToHim }

// One way to frighten whoever he has, played by DemonScare. Tracks are a time and a value in turn, as in DemonTurn; every one ends in the same black, so the rules never notice which it was.
public class ScareAct
{
    static readonly float[] Low = { 0f, 0.34f, -0.75f, 0.5f };

    public string Name;
    public ScareStage Stage;
    // It is silent until Main, and then this comes.
    public float Main;
    public string Sound;
    public float Loud = 1f;
    public (float at, string name, float loud)[] Cues = new (float, string, float)[0];
    // How much he trembles, his eyes jump and his jaw shakes.
    public float Mad;
    // At least so much demon he is after Changes.
    public float Becomes;
    public bool Hangs, Spits, HasHalves;
    // In seconds: how long the castle around him takes to go dark.
    public float Dies = 0.2f;
    // Aside, up and ahead of your eyes.
    public Vector3 Lamp = new Vector3(0f, -0.3f, 0.12f);
    public ScarePalm Palm, PalmAfter;
    // Your view: from 0 where you looked to 1 at him, and in degrees off that.
    public float[] Turns = { 0f, 0f, 0.16f, 1f }, Yaw = { 0f, 0f }, Pitch = { 0f, 0f }, Roll = { 0f, 0f };
    // The middle of his face: metres before you, degrees around you, metres above your eyes.
    public float[] Far, Side = { 0f, 0f }, Up = { 0f, -0.045f };
    // His head: askew, down, and away from you.
    public float[] Tilt = { 0f, 0f }, Nod = { 0f, 0f }, Away = { 0f, 0f };
    public float[] Open = { 0f, 0f }, Changes = { 0f, 0f }, Light;
    public float[] Knocks = new float[0];
    // Of his left and his right wrist: a time, and metres outwards, up and ahead of your eyes.
    public float[] Left = Low, Right = Low;

    static readonly ScareAct[] all =
    {
        // ---- Still the host: nothing jumps, he is only wrong
        new ScareAct
        {
            Name = "Too long", Stage = ScareStage.Host, Main = 0.9f, Sound = "Breathing close", Loud = 0.8f, Dies = 0.6f,
            Turns = new[] { 0f, 0f, 0.5f, 1f }, Roll = new[] { 0.6f, 0f, 1.5f, -7f },
            Far = new[] { 0f, 0.74f, 0.5f, 0.62f, 1.45f, 0.42f, 1.7f, 0.33f }, Up = new[] { 0f, -0.02f }, Tilt = new[] { 0.35f, 0f, 1.35f, 21f }, Open = new[] { 0.9f, 0f, 1.6f, 0.12f },
            Light = new[] { 0f, 0f, 0.4f, 0.5f, 1.4f, 0.75f },
        },
        new ScareAct
        {
            Name = "At your ear", Stage = ScareStage.Host, Main = 0.45f, Sound = "Whispers behind", Loud = 0.9f, Dies = 0.4f, Lamp = new Vector3(-0.25f, -0.12f, 0.2f),
            Turns = new[] { 0f, 0f, 0.3f, 1f }, Yaw = new[] { 0.7f, 0f, 1.45f, 17f },
            Far = new[] { 0f, 0.52f, 0.55f, 0.42f, 1.25f, 0.4f, 1.6f, 0.34f }, Side = new[] { 0f, 66f, 0.55f, 38f, 1.2f, 35f, 1.6f, 22f }, Up = new[] { 0f, -0.01f },
            Tilt = new[] { 0f, 8f, 1.12f, 8f, 1.3f, -9f }, Away = new[] { 1.12f, -50f, 1.24f, 0f }, Open = new[] { 0.4f, 0f, 0.55f, 0.1f, 0.8f, 0.04f, 1f, 0.12f, 1.2f, 0f },
            Light = new[] { 0f, 0f, 0.4f, 0.6f }, Right = new[] { 0f, 0.34f, -0.7f, 0.45f, 0.35f, 0.34f, -0.7f, 0.45f, 1f, 0.24f, -0.22f, 0.32f },
        },
        new ScareAct
        {
            Name = "Shuts your eyes", Stage = ScareStage.Host, Main = 0.3f, Sound = "Host hums", Loud = 0.8f, Dies = 0.6f, Palm = ScarePalm.ToYou, PalmAfter = ScarePalm.ToYou,
            Turns = new[] { 0f, 0f, 0.35f, 1f }, Pitch = new[] { 1.1f, 0f, 1.6f, -6f },
            Far = new[] { 0f, 0.68f, 1.2f, 0.56f }, Up = new[] { 0f, 0f }, Tilt = new[] { 0f, -5f, 1.1f, -14f }, Nod = new[] { 0.6f, 0f, 1.3f, 9f },
            Light = new[] { 0f, 0f, 0.4f, 0.6f }, Left = new[] { 0.35f, 0.32f, -0.7f, 0.45f, 1.05f, 0.1f, -0.2f, 0.32f, 1.55f, 0.02f, -0.11f, 0.17f },
        },
        new ScareAct
        {
            Name = "Bows", Stage = ScareStage.Host, Main = 1.05f, Sound = "Turn neck", Loud = 0.8f, Dies = 0.4f, Cues = new[] { (1.25f, "Breathing close", 0.7f) },
            Turns = new[] { 0f, 0f, 0.3f, 1f },
            Far = new[] { 0f, 0.76f, 0.4f, 0.76f, 1f, 0.52f, 1.6f, 0.38f }, Up = new[] { 0.35f, -0.26f, 0.95f, -0.03f }, Nod = new[] { 0.4f, 50f, 0.95f, 4f }, Tilt = new[] { 1.05f, 0f, 1.12f, 28f, 1.6f, 23f },
            Light = new[] { 0f, 0f, 0.3f, 0.5f, 1f, 0.7f },
        },

        // ---- The first cracks: halfway something comes through
        new ScareAct
        {
            Name = "Behind his hands", Stage = ScareStage.Cracks, Main = 0.98f, Sound = "Demon growls", Mad = 0.4f, Becomes = 0.62f, Palm = ScarePalm.ToHim,
            Cues = new[] { (0.5f, "Turn twitch", 0.7f), (0.98f, "Turn mask", 0.9f) },
            Far = new[] { 0f, 0.7f, 0.98f, 0.66f, 1.12f, 0.37f, 1.6f, 0.31f }, Tilt = new[] { 0.5f, 0f, 0.55f, 14f, 0.63f, 3f, 0.98f, 3f, 1.1f, -16f }, Open = new[] { 0.95f, 0f, 1.08f, 0.8f, 1.5f, 0.9f }, Changes = new[] { 0.9f, 0f, 1.08f, 1f },
            Light = new[] { 0f, 0f, 0.2f, 0.55f, 0.98f, 0.6f, 1.08f, 0.95f }, Knocks = new[] { 1f },
            Left = new[] { 0.95f, 0.075f, -0.15f, 0.37f, 1.08f, 0.38f, -0.1f, 0.36f, 1.5f, 0.3f, -0.03f, 0.3f }, Right = new[] { 0.95f, 0.07f, -0.17f, 0.37f, 1.1f, 0.38f, -0.14f, 0.36f, 1.5f, 0.3f, -0.08f, 0.3f },
        },
        new ScareAct
        {
            Name = "Twitches", Stage = ScareStage.Cracks, Main = 1.08f, Sound = "Demon growls", Mad = 0.5f, Becomes = 0.62f,
            Cues = new[] { (0.34f, "Turn twitch", 0.8f), (0.58f, "Turn neck", 0.8f), (0.82f, "Turn twitch", 0.9f), (1.08f, "Turn jaw", 1f) },
            Far = new[] { 0.34f, 0.68f, 0.38f, 0.58f, 0.58f, 0.58f, 0.62f, 0.49f, 0.82f, 0.49f, 0.86f, 0.42f, 1.08f, 0.42f, 1.2f, 0.31f },
            Tilt = new[] { 0.34f, 0f, 0.39f, -26f, 0.58f, -24f, 0.63f, 33f, 0.82f, 31f, 0.87f, -9f, 1.08f, -9f, 1.2f, 12f }, Away = new[] { 0.34f, 0f, 0.39f, 14f, 0.58f, 12f, 0.63f, -20f, 0.82f, -18f, 0.87f, 0f },
            Open = new[] { 0.58f, 0f, 0.63f, 0.2f, 1.08f, 0.15f, 1.16f, 1f, 1.6f, 0.94f }, Changes = new[] { 0.34f, 0f, 0.39f, 0.3f, 0.58f, 0.3f, 0.63f, 0.6f, 1.08f, 0.6f, 1.2f, 1f },
            Light = new[] { 0f, 0f, 0.16f, 0.55f, 1.08f, 0.65f, 1.18f, 0.95f }, Knocks = new[] { 1.08f },
        },
        new ScareAct
        {
            Name = "The other side", Stage = ScareStage.Cracks, Main = 1.18f, Sound = "Demon growls", Mad = 0.4f, Becomes = 0.62f, HasHalves = true, Lamp = new Vector3(-0.2f, -0.18f, 0.12f),
            Cues = new[] { (0.62f, "Turn stretch", 0.7f), (1.18f, "Turn tear", 0.9f) },
            Turns = new[] { 0f, 0f, 0.4f, 1f }, Roll = new[] { 0.5f, 0f, 1.12f, 5f, 1.25f, -3f },
            Far = new[] { 0f, 0.6f, 1.18f, 0.5f, 1.3f, 0.3f }, Away = new[] { 0.5f, -66f, 1.12f, 24f, 1.26f, 4f }, Tilt = new[] { 0f, 0f, 1.12f, 6f, 1.26f, -12f }, Open = new[] { 1.14f, 0f, 1.26f, 0.95f }, Changes = new[] { 0.35f, 0f, 0.9f, 1f },
            Light = new[] { 0f, 0f, 0.3f, 0.6f, 1.18f, 0.65f, 1.28f, 0.95f }, Knocks = new[] { 1.18f },
        },

        // ---- Half: his left side is loose
        new ScareAct
        {
            Name = "The claw first", Stage = ScareStage.Half, Main = 0.92f, Sound = "Turn scream", Loud = 0.6f, Mad = 0.8f, Spits = true, HasHalves = true, Palm = ScarePalm.ToYou,
            Cues = new[] { (0.22f, "Turn fingers", 0.8f), (0.92f, "Turn jaw", 0.8f) },
            Roll = new[] { 0.42f, 0f, 0.5f, 7f, 0.9f, 8f, 1.02f, -4f },
            Far = new[] { 0f, 0.86f, 0.9f, 0.74f, 1.02f, 0.31f, 1.2f, 0.34f, 1.3f, 0.26f }, Up = new[] { 0.9f, -0.045f, 1.02f, 0.05f }, Tilt = new[] { 0f, -8f, 0.9f, -22f, 1.02f, 10f }, Open = new[] { 0.5f, 0f, 0.9f, 0.25f, 1.01f, 1f, 1.2f, 0.7f, 1.3f, 1.05f },
            Light = new[] { 0f, 0f, 0.2f, 0.5f, 0.92f, 0.6f, 1.02f, 1f }, Knocks = new[] { 0.42f, 0.92f, 1.24f },
            Left = new[] { 0.18f, 0.42f, -0.65f, 0.6f, 0.42f, 0.08f, -0.22f, 0.4f, 0.8f, 0.1f, -0.2f, 0.37f, 0.98f, 0.34f, -0.06f, 0.32f },
        },
        new ScareAct
        {
            Name = "From below", Stage = ScareStage.Half, Main = 0.86f, Sound = "Turn scream", Loud = 0.6f, Mad = 0.8f, Spits = true, Lamp = new Vector3(0f, -0.2f, 0.05f),
            Cues = new[] { (0.35f, "Turn breath", 0.8f), (0.84f, "Turn jaw", 0.8f) },
            Pitch = new[] { 0.12f, 0f, 0.42f, 22f, 0.84f, 21f, 0.95f, -11f, 1.3f, -5f },
            Far = new[] { 0f, 0.56f, 0.8f, 0.5f, 0.95f, 0.32f, 1.4f, 0.26f }, Up = new[] { 0f, -0.75f, 0.4f, -0.4f, 0.82f, -0.34f, 0.94f, 0.04f }, Tilt = new[] { 0.3f, 0f, 0.8f, 13f, 0.95f, -8f }, Open = new[] { 0.5f, 0f, 0.86f, 0.25f, 0.95f, 1f },
            Light = new[] { 0f, 0f, 0.3f, 0.55f, 0.86f, 0.6f, 0.96f, 1f }, Knocks = new[] { 0.86f },
            Left = new[] { 0.75f, 0.4f, -0.75f, 0.45f, 0.95f, 0.3f, -0.02f, 0.3f }, Right = new[] { 0.78f, 0.4f, -0.75f, 0.45f, 1f, 0.3f, -0.1f, 0.3f },
        },
        new ScareAct
        {
            Name = "Sideways", Stage = ScareStage.Half, Main = 0.6f, Sound = "Turn scream", Loud = 0.6f, Mad = 0.8f, Spits = true,
            Cues = new[] { (0.58f, "Turn neck", 0.9f), (1.22f, "Turn jaw", 1f) },
            Far = new[] { 0f, 0.6f, 0.3f, 0.48f, 0.58f, 0.46f, 0.72f, 0.31f, 1.1f, 0.38f, 1.2f, 0.38f, 1.3f, 0.25f }, Side = new[] { 0f, 75f, 0.3f, 32f, 0.57f, 28f, 0.7f, 0f }, Up = new[] { 0.6f, -0.02f, 0.72f, 0.05f },
            Tilt = new[] { 0.57f, -84f, 0.7f, 10f, 1.2f, 14f, 1.3f, -11f }, Open = new[] { 0.1f, 0f, 0.55f, 0.3f, 0.7f, 1f, 1.1f, 0.4f, 1.2f, 0.35f, 1.3f, 1.05f },
            Light = new[] { 0f, 0f, 0.2f, 0.6f, 0.6f, 0.6f, 0.7f, 1f }, Knocks = new[] { 0.6f, 1.22f },
            Right = new[] { 0.6f, 0.36f, -0.7f, 0.45f, 0.75f, 0.3f, 0.02f, 0.3f },
        },

        // ---- Whole
        new ScareAct
        {
            Name = "Bites", Stage = ScareStage.Demon, Main = 0.36f, Sound = "Demon screams", Loud = 0.6f, Mad = 1f, Spits = true,
            Far = new[] { 0f, 0.7f, 0.36f, 0.46f, 0.46f, 0.31f, 0.98f, 0.265f, 1.06f, 0.375f, 1.08f, 0.375f, 1.17f, 0.245f, 1.48f, 0.245f, 1.76f, 0.07f },
            Up = new[] { 0.36f, -0.045f, 0.46f, 0.05f, 0.98f, 0.05f, 1.06f, 0f, 1.17f, 0.05f, 1.48f, 0.05f, 1.76f, 0.13f }, Tilt = new[] { 0f, 0f, 0.36f, 14f, 0.46f, -9f, 1.1f, -9f, 1.17f, 11f },
            Open = new[] { 0.16f, 0f, 0.36f, 0.22f, 0.46f, 1f, 0.98f, 1f, 1.06f, 0.28f, 1.08f, 0.28f, 1.17f, 1.05f },
            Light = new[] { 0f, 0f, 0.16f, 0.6f, 0.36f, 0.6f, 0.46f, 1.05f }, Knocks = new[] { 0.36f, 1.1f },
            Left = new[] { 0.36f, 0.42f, 0.05f, 0.3f, 0.46f, 0.27f, 0.05f, 0.3f }, Right = new[] { 0.36f, 0.42f, -0.06f, 0.3f, 0.46f, 0.27f, -0.06f, 0.3f },
        },
        new ScareAct
        {
            Name = "From above", Stage = ScareStage.Demon, Main = 1f, Sound = "Demon screams", Loud = 0.6f, Mad = 1f, Spits = true, Hangs = true,
            Cues = new[] { (0.3f, "Turn breath", 0.8f), (0.7f, "Turn stretch", 0.8f) },
            Pitch = new[] { 0.3f, 0f, 0.65f, 5f, 0.98f, 3f, 1.1f, -5f },
            Far = new[] { 0f, 0.56f, 1f, 0.52f, 1.1f, 0.31f, 1.5f, 0.27f, 1.76f, 0.08f }, Up = new[] { 0.66f, 1.1f, 0.84f, -0.02f, 0.9f, 0.05f, 1f, 0.03f, 1.1f, -0.05f, 1.5f, -0.05f, 1.76f, -0.12f }, Tilt = new[] { 0.66f, 18f, 0.9f, -12f, 1f, -10f, 1.1f, 7f }, Open = new[] { 0.7f, 0.05f, 1f, 0.25f, 1.09f, 1.03f },
            Light = new[] { 0.62f, 0f, 0.76f, 0.6f, 1f, 0.6f, 1.1f, 1.05f }, Knocks = new[] { 1f },
            Left = new[] { 0.7f, 0.42f, 1.1f, 0.5f, 0.92f, 0.42f, 0.5f, 0.45f, 1.1f, 0.29f, 0f, 0.3f }, Right = new[] { 0.74f, 0.42f, 1.1f, 0.5f, 0.96f, 0.42f, 0.5f, 0.45f, 1.13f, 0.29f, 0.08f, 0.3f },
        },
        new ScareAct
        {
            Name = "Behind you", Stage = ScareStage.Demon, Main = 0.86f, Sound = "Demon screams", Loud = 0.6f, Mad = 1f, Spits = true, Dies = 0.35f,
            Cues = new[] { (0.35f, "Breathing close", 1f) },
            Turns = new[] { 0f, 0f, 0.3f, 1f }, Yaw = new[] { 0.45f, 0f, 0.8f, 16f, 0.96f, 0f },
            Far = new[] { 0f, 0.55f, 0.72f, 0.44f, 0.86f, 0.42f, 0.98f, 0.3f, 1.5f, 0.25f, 1.76f, 0.07f }, Side = new[] { 0.45f, 105f, 0.74f, 54f, 0.86f, 50f, 0.97f, 0f }, Up = new[] { 0.86f, -0.02f, 0.97f, 0.05f, 1.5f, 0.05f, 1.76f, 0.13f },
            Tilt = new[] { 0.45f, -10f, 0.86f, -24f, 0.97f, 12f }, Open = new[] { 0.45f, 0.1f, 0.86f, 0.3f, 0.96f, 1.05f },
            Light = new[] { 0f, 0f, 0.3f, 0.4f, 0.86f, 0.6f, 0.96f, 1.05f }, Knocks = new[] { 0.86f },
            Left = new[] { 0.3f, 0.55f, -0.1f, 0.1f, 0.72f, 0.3f, -0.1f, 0.3f, 1f, 0.28f, 0.04f, 0.3f }, Right = new[] { 0.86f, 0.42f, -0.7f, 0.5f, 1.02f, 0.28f, -0.05f, 0.3f },
        },
        new ScareAct
        {
            Name = "Out of the dark", Stage = ScareStage.Demon, Main = 1.02f, Sound = "Demon screams", Loud = 0.6f, Mad = 1f, Spits = true, Lamp = new Vector3(0f, -0.25f, 0.3f),
            Cues = new[] { (0.5f, "Turn neck", 0.7f) },
            Far = new[] { 0f, 1.15f, 1.02f, 1.1f, 1.17f, 0.29f, 1.5f, 0.25f, 1.76f, 0.07f }, Up = new[] { 0f, -0.4f, 0.45f, -0.34f, 0.98f, 0.12f, 1.17f, 0.05f, 1.5f, 0.05f, 1.76f, 0.13f }, Tilt = new[] { 0.4f, 0f, 0.5f, 38f, 1.02f, 44f, 1.17f, -10f }, Open = new[] { 0.4f, 0.1f, 0.95f, 0.5f, 1.02f, 0.4f, 1.13f, 1.05f },
            Light = new[] { 0.05f, 0f, 0.35f, 0.5f, 1.02f, 0.6f, 1.15f, 1.05f }, Knocks = new[] { 1.12f },
            Left = new[] { 0.4f, 0.6f, -0.65f, 0.9f, 1.02f, 0.55f, -0.4f, 0.85f, 1.17f, 0.29f, 0.03f, 0.3f }, Right = new[] { 0.5f, 0.6f, -0.65f, 0.9f, 1.02f, 0.55f, -0.5f, 0.85f, 1.2f, 0.29f, -0.06f, 0.3f },
        },
    };

    // Which one is next, for every stage.
    static readonly int[] next = { -1, -1, -1, -1 };

    public static ScareAct[] Of(ScareStage stage) => Array.FindAll(all, act => act.Stage == stage);

    public static ScareStage StageOf(float danger) => danger < DemonHalf.Faults ? ScareStage.Host : danger < HourRules.Half ? ScareStage.Cracks : danger < 1f ? ScareStage.Half : ScareStage.Demon;

    // Only whoever he has sees it, so it is chosen there: all of a stage in turn, from anywhere, and never the same twice in a row.
    public static ScareAct Next(float danger)
    {
        ScareStage stage = StageOf(danger);
        ScareAct[] acts = Of(stage);
        ref int which = ref next[(int)stage];
        which = which < 0 ? UnityEngine.Random.Range(0, acts.Length) : (which + 1) % acts.Length;
        return acts[which];
    }
}
