using UnityEngine;

// How the head goes along with the steps. The feet that are seen set the rhythm.
public class Stride
{
    const float Shortest = 0.3f, Longest = 1.4f, Crosses = 6f, Grows = 1f, MostLate = 0.2f;

    // In steps: whole at the moment that a foot lands. Late is made up for during the next steps.
    float at = 0.5f, late, length = 0.8f, walked;
    // Over which leg the head goes, from -1 to 1.
    float side = 1f, sideNow = 1f, high = 1f;

    public void Stand() => (at, late, walked) = (0.5f, 0f, 0f);

    // Usual is the step for which the head goes all the way. Shorter ones come faster: then it goes less far, so that it is never thrown about harder.
    public void Walk(float moved, float usual, float delta)
    {
        walked += moved;
        at = Mathf.Repeat(at + moved / length * (1f + late), 2f);
        sideNow = Mathf.MoveTowards(sideNow, side, Crosses * delta);
        high = Mathf.MoveTowards(high, Mathf.Min(1f, length * length / (usual * usual)), Grows * delta);
    }

    // 0 is the left foot.
    public void Landed(int foot)
    {
        length = Mathf.Clamp(Mathf.Lerp(length, walked, 0.5f), Shortest, Longest);
        walked = 0f;
        float whole = Mathf.Round(at);
        late = Mathf.Clamp(whole - at, -MostLate, MostLate);
        side = (foot == 1) == (whole % 2f == 0f) ? 1f : -1f;
    }

    // Lowest when a foot lands, and over the leg that carries in between.
    public Vector2 Sway => new Vector2(Mathf.Sin(at * Mathf.PI) * sideNow * 0.6f, -Mathf.Cos(at * Mathf.PI * 2f)) * high;
}
