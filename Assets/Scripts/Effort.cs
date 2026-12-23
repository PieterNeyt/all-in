// Who of the two keeps at it. Whoever holds the key says so every now and then, so somebody who drops out stops by himself.
public class Effort
{
    public const float Lasts = 1.6f;

    readonly float[] left = new float[2];

    public void Keep(int body) => left[body] = Lasts;
    public void End(int body) => left[body] = 0f;
    public bool Is(int body) => left[body] > 0f;

    public void Step(float delta)
    {
        for (int i = 0; i < left.Length; i++) left[i] -= delta;
    }
}
