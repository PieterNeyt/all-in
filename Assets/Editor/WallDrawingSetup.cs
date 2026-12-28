using UnityEngine;

// The bed sheet with the drawing of what has to be done, on the wall of the bedroom behind the bomb: between the way out and the wardrobe, above the old suitcases.
public static class WallDrawingSetup
{
    public const string Name = "Wall drawing";
    static readonly Vector3 Place = new Vector3(2.8f, 2.3f, -4.4f);
    static readonly Paint Linen = Paint.Of("#b9ac90", 0.04f).With(Pattern.Cloth, "#83765c", 1.5f), Iron = Paint.Of("#2a2624", 0.35f, 0.5f);

    // A sheet between four nails, slack at the top. Read from -z.
    public static GameObject Make()
    {
        const float wide = WallDrawing.Wide + 0.06f, high = WallDrawing.High + 0.06f;
        var s = new Sculpt();
        s.Sheet(Linen, (r, c) =>
        {
            float x = (c - 0.5f) * wide, y = (r - 0.5f) * high, slack = Mathf.Sin(c * Mathf.PI);
            return (new Vector3(x, y - 0.03f * slack * r, 0.004f * Mathf.Sin(x * 9f)), Vector3.back);
        }, 3, 9);
        foreach (float side in new[] { -1f, 1f }) foreach (float end in new[] { -1f, 1f }) Lean.Head(s, Iron, new Vector3(side * (wide / 2f - 0.025f), end * (high / 2f - 0.025f), -0.004f), Vector3.back, 0.013f, 0.006f, 6);
        var model = new Model(Name);
        model.Part("Sheet", null, Vector3.zero, s);
        return model.Save();
    }

    public static void Add(Room bedroom)
    {
        Transform sheet = CastleSetup.Put(Name, bedroom.transform);
        sheet.SetLocalPositionAndRotation(Place, Quaternion.Euler(0f, 180f, 1.2f));
        var drawing = sheet.gameObject.AddComponent<WallDrawing>();
        (drawing.Bedroom, drawing.Written) = (bedroom, ChoresSetup.Writing(sheet, new Vector3(0f, 0f, -0.012f)));
    }
}
