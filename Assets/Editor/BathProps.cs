using UnityEditor;
using UnityEngine;

// What the bath house needs for its tap and its drain.
public static class BathProps
{
    public const string Stream = "Bath stream", Pin = "Bath pin", Hook = "Bath hook", Bracket = "Bath bracket", Lever = "Bath flush lever";

    static readonly Paint Iron = Paint.Of("#2a272b", 0.4f, 0.6f), Brass = Paint.Of("#9a7238", 0.6f, 0.8f), Rag = Paint.Of("#7c1d22", 0.2f), Pouring = Paint.Of("#8fb8a8", 0.95f), China = Paint.Of("#cfd2c0", 0.8f), Rust = Paint.Of("#6a3a22", 0.25f, 0.3f);

    [MenuItem("Hotel/Parts/Rooms, bath props")]
    public static void Build()
    {
        void Save(string name, string part, Sculpt s)
        {
            var model = new Model(name);
            model.Part(part, null, Vector3.zero, s);
            model.Save();
        }
        Vector3[] Points(int count, System.Func<float, Vector3> at)
        {
            var points = new Vector3[count];
            for (int i = 0; i < count; i++) points[i] = at(i / (count - 1f));
            return points;
        }

        // One metre down from the origin, to be scaled; not quite round and thinner below.
        var stream = new Sculpt();
        stream.Tube(Pouring, Points(9, t => new Vector3(Mathf.Sin(t * 7f) * 0.008f, -t, Mathf.Cos(t * 5f) * 0.006f)), t => Mathf.Lerp(0.06f, 0.04f, t) + 0.004f * Mathf.Sin(t * 23f), 12);
        Save(Stream, "Stream", stream);

        // The bar lies along z, a ring and a red rag at the near end.
        var pin = new Sculpt();
        pin.Tube(Brass, 0.014f, 10, new Vector3(0f, 0f, -0.02f), new Vector3(0.002f, 0f, 0.12f), new Vector3(0f, 0f, 0.26f));
        pin.Tube(Brass, 0.007f, 7, Points(17, t => new Vector3(Mathf.Sin(t * 2f * Mathf.PI) * 0.045f, Mathf.Cos(t * 2f * Mathf.PI) * 0.045f, -0.03f)));
        pin.Box(Rag, new Vector3(0.012f, -0.09f, -0.032f), new Vector3(0.018f, 0.055f, 0.003f), 0.002f, Quaternion.Euler(4f, 0f, 9f), 1);
        pin.Box(Rag, new Vector3(-0.016f, -0.08f, -0.028f), new Vector3(0.014f, 0.045f, 0.003f), 0.002f, Quaternion.Euler(-6f, 0f, -13f), 1);
        Save(Pin, "Pin", pin);

        // On a wall, z out of it.
        var hook = new Sculpt();
        hook.Box(Rust, new Vector3(0f, 0f, 0.01f), new Vector3(0.05f, 0.08f, 0.012f), 0.008f, Quaternion.Euler(0f, 0f, 4f), 1);
        hook.Tube(Iron, 0.009f, 8, new Vector3(0f, 0.02f, 0.02f), new Vector3(0f, 0f, 0.07f), new Vector3(0f, -0.02f, 0.1f), new Vector3(0f, 0.03f, 0.12f));
        Save(Hook, "Hook", hook);

        var bracket = new Sculpt();
        bracket.Box(Rust, new Vector3(0f, 0f, 0.01f), new Vector3(0.06f, 0.11f, 0.014f), 0.008f, null, 1);
        bracket.Box(Iron, new Vector3(0f, 0f, 0.21f), new Vector3(0.018f, 0.03f, 0.2f), 0.006f, null, 1);
        bracket.Tube(Iron, 0.011f, 8, Points(17, t => new Vector3(0f, Mathf.Sin(t * 2f * Mathf.PI) * 0.034f, 0.44f + Mathf.Cos(t * 2f * Mathf.PI) * 0.034f)));
        Save(Bracket, "Bracket", bracket);

        // Turns around the origin, on top of the cistern.
        var lever = new Sculpt();
        lever.Tube(Brass, 0.011f, 8, Vector3.zero, new Vector3(0.01f, 0.12f, 0.02f), new Vector3(0f, 0.2f, 0.07f));
        lever.Lathe(Brass, new Vector3(0f, -0.01f, 0f), Vector3.up, 12, new Vector2(0.035f, 0f), new Vector2(0.03f, 0.02f), new Vector2(0f, 0.028f));
        lever.Lathe(China, new Vector3(0f, 0.19f, 0.065f), new Vector3(0f, 0.7f, 0.7f), 12, new Vector2(0f, 0f), new Vector2(0.026f, 0.012f), new Vector2(0.03f, 0.04f), new Vector2(0.016f, 0.066f), new Vector2(0f, 0.07f));
        Save(Lever, "Lever", lever);
    }
}
