using System;

// Makes a voice as loud as wanted, and no higher than the ceiling: it looks 3 ms ahead and turns down in time. Without Unity.
public class Limiter
{
    public const float Ceiling = 0.6f;
    const int Ahead = 144;
    const float BackAgain = 0.15f;

    readonly float[] line = new float[Ahead];
    readonly float back;
    float gain = 1f, target = 1f, step;
    int place, hold;

    public Limiter(int rate) => back = 1f - MathF.Exp(-1f / (BackAgain * rate));

    public void Pass(float[] wave, int count, float loud)
    {
        for (int i = 0; i < count; i++)
        {
            float into = wave[i] * loud, size = Math.Abs(into);
            if (size * target > Ceiling)
            {
                target = Ceiling / size;
                step = Math.Max(step, (gain - target) / Ahead);
            }
            if (size > Ceiling) hold = Ahead;
            else if (hold > 0) hold--;
            if (hold > 0) gain = Math.Max(target, gain - step);
            else
            {
                (target, step) = (1f, 0f);
                gain += (1f - gain) * back;
            }
            wave[i] = Math.Clamp(line[place] * gain, -Ceiling, Ceiling);
            line[place] = into;
            if (++place == Ahead) place = 0;
        }
    }
}
