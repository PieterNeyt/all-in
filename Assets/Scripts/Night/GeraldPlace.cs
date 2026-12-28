using UnityEngine;

// Where things are around him, in the space of his window (GeraldShop makes them there): the origin on the floor, +z into the room.
public static class GeraldPlace
{
    // His piece of the plank and its outer edge, and the bars.
    public const float Plank = 1.166f, Edge = -0.285f, Bars = -0.1f;
    // Between the bars on his left, where things come in and go out.
    public static readonly Vector3 Hatch = new Vector3(0.238f, 1.4f, 0.02f);
    // The rim of the dish next to the bar.
    public static readonly Vector3 Dish = new Vector3(-0.195f, 1.872f, -0.075f);
    // The door of the bedroom.
    public static readonly Vector3 Door = new Vector3(2.47f, 1.5f, 10.7f);

    // How far the two bars in the middle are from the middle.
    public static float BarAt(float high) => 0.105f + 0.085f * Mathf.Exp(-Mathf.Pow((high - 1.7f) / 0.22f, 2f));
    // And how much further aside and into the room when he has pushed it away.
    public static Vector3 Bent(float high)
    {
        float bent = Mathf.Exp(-Mathf.Pow((high - 1.78f) / 0.36f, 2f));
        return new Vector3(0.105f + 0.2f * bent - BarAt(high), 0f, 0.11f * bent);
    }
}
