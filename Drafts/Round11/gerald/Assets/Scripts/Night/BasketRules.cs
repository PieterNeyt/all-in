// When the basket goes up and when he pays, apart from the scene.
public class BasketRules
{
    // Seconds: after the last piece, on the way, for every piece, and before it comes down again.
    public const float Waits = 1.2f, Rise = 1.6f, Counts = 0.7f, After = 0.8f;

    float since;
    int count;

    public bool IsUp { get; private set; }
    // Everything is paid and the basket is on its way down.
    public bool IsEmpty { get; private set; } = true;

    public void Put() => (since, IsEmpty) = (0f, false);

    // How many of the pieces he has paid by now.
    public int Advance(float delta, int pieces)
    {
        if (IsEmpty) return 0;
        since += delta;
        if (!IsUp)
        {
            if (since >= Waits) (IsUp, since, count) = (true, 0f, 0);
            return 0;
        }
        if (count < pieces)
        {
            // One at a time, also in a slow frame.
            if (since >= Rise + (count + 1) * Counts) count++;
        }
        else if (since >= Rise + count * Counts + After) (IsUp, IsEmpty) = (false, true);
        return count;
    }
}
