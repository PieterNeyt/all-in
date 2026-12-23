using UnityEngine;

// One way that somebody goes in one shot, over the ground plan of the courtyard.
public struct Walk
{
    public Speaker Who;
    public float Start, Go, Speed, Stride, Stop, TurnsAround;
    public Vector2[] Path; // x, z

    // Metres walked. Nobody starts at full speed.
    public float Gone(float at)
    {
        float t = Mathf.Max(0f, at - Go);
        float gone = Speed * (t < 0.4f ? t * t / 0.8f : t - 0.2f), late = gone - Stop + 0.4f;
        // And nobody stands still at once.
        return Stop > 0f && late > 0f ? Stop - 0.4f * Mathf.Exp(-late / 0.4f) : gone;
    }

    public Vector3 At(float metres)
    {
        int last = Path.Length - 2;
        for (int i = 0; i <= last; i++)
        {
            float length = (Path[i + 1] - Path[i]).magnitude;
            if (metres > length && i < last)
            {
                metres -= length;
                continue;
            }
            Vector2 point = Vector2.LerpUnclamped(Path[i], Path[i + 1], metres / length);
            return new Vector3(point.x, 0f, point.y);
        }
        return Vector3.zero;
    }
}
