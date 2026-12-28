using UnityEngine;

// What is played on the last day. Tone: one high note. Broken: he has burst out of the clock.
public enum EndPhase { None, Road, Tone, Broken, Chase }

// Which piece of the last day is heard and how loud each of its layers is. Without the scene.
public static class LastDayTune
{
    // Seconds of one beat, by EndPhase: 72, 112.5 and 128 to the minute. Always four in a bar, and whole samples.
    public static readonly float[] Beats = { 0f, 40000f / 48000f, 1f, 25600f / 48000f, 22500f / 48000f };
    public const string Hit = "Last break";
    public static readonly string[][] Names =
    {
        new string[0],
        new[] { "Last road clock", "Last road pulse", "Last road strings", "Last road iron", "Last road voices" },
        new[] { "Last tone" },
        new[] { "Last broken drums", "Last broken brass" },
        new[] { "Last chase drums", "Last chase bass", "Last chase strings", "Last chase brass", "Last chase choir" },
    };
    // The last metres: 150 to the minute, and almost three half tones higher. Beside him it is 136.
    const float Closest = 1.06f, Last = 1.172f;
    // Metres of the bomb from the front door.
    public const float LastMetres = 9f;

    public static float Bar(EndPhase phase) => Beats[(int)phase] * 4f;

    // Bursts: when the clock flies open in the film in which he turns.
    public static EndPhase PhaseOf(EndStage stage, float since, float bursts) => stage switch
    {
        EndStage.Road => EndPhase.Road,
        EndStage.Mirror or EndStage.Flight => EndPhase.Tone,
        EndStage.Turning => since < bursts ? EndPhase.Tone : EndPhase.Broken,
        EndStage.Slaughter => EndPhase.Broken,
        EndStage.Chase => EndPhase.Chase,
        _ => EndPhase.None,
    };

    // Done is how much of the road is behind everybody, near how close he is, both from 0 to 1.
    public static float Loud(EndPhase phase, int layer, float done, float near, bool isLast) => phase switch
    {
        EndPhase.Road => layer == 0 ? 1f : Mathf.Clamp01(done * (Names[(int)phase].Length - 1) - layer + 1f),
        EndPhase.Chase when !isLast => layer switch { 0 or 1 => Mathf.Lerp(0.75f, 1f, near), 2 => Mathf.InverseLerp(0.1f, 0.45f, near), 3 => Mathf.InverseLerp(0.45f, 0.85f, near), _ => 0f },
        _ => 1f,
    };

    public static float Pitch(EndPhase phase, float near, bool isLast) => phase != EndPhase.Chase ? 1f : isLast ? Last : Mathf.Lerp(1f, Closest, near);
}
