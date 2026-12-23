using UnityEngine;
using static EndingScene;
using static Stonework;

// Editor: the reviews under the boards of the signpost.
public static class EndingAdvert
{
    const float CardWide = 0.86f, CardHigh = 0.32f, Middle = 0.36f, Front = -0.05f, Letter = 0.0052f;

    static readonly Pen Guest = new Pen { Color = new Color(0.03f, 0.02f, 0.03f), Lean = 0.12f, Shake = 0.16f, Wide = 0.7f };
    static readonly Color Gold = new Color(0.72f, 0.38f, 0.05f);

    public static void Hang(Transform sign)
    {
        var advert = Group("Reviews", sign).gameObject.AddComponent<MenuAdvert>();
        (advert.Home, advert.Breakfast) = (Group("After home", advert.transform).gameObject, Group("After breakfast", advert.transform).gameObject);
        Card(advert.Home.transform, -0.5f, 2f, "\"So fun! I never left!\"", "Gerald");
        Card(advert.Home.transform, 0.5f, -3f, "\"Lovely breakfast. No crusts.\"", "A guest");
        Card(advert.Breakfast.transform, 0f, -2f, "\"So fun! We never left!\"", "Two guests");
    }

    static void Card(Transform parent, float x, float lean, string words, string name)
    {
        var paper = new Sculpt();
        paper.Box(Paint.Of("#e6dabb", 0.1f), Vector3.zero, V(CardWide / 2f, CardHigh / 2f, 0.004f), 0.003f, null, 1);
        paper.Box(Paint.Of("#6b4a30", 0.1f), V(0f, 0f, 0.03f), V(CardWide / 2f - 0.06f, 0.05f, 0.025f), 0.006f, null, 1);
        Transform card = Part("Review of " + name, parent, V(x, Middle, Front), paper.ToMesh("Review"));
        card.localRotation = Quaternion.Euler(0f, 0f, lean);

        var ink = new Ink(name.Length);
        for (int i = 0; i < 5; i++) Star(ink, H((i - 2) * 0.085f, 0.1f), 0.036f);
        float left = -CardWide / 2f + 0.03f, wide = CardWide - 0.06f;
        ink.Write(Guest, words, H(left, 0.055f), Letter, wide, true);
        ink.Write(Guest, name, H(left, -0.06f), Letter, wide, true);
        Part("Words", card, V(0f, 0f, -0.006f), ink.ToMesh(null));
    }

    static void Star(Ink ink, Vector2 middle, float big)
    {
        int first = ink.Points.Count;
        ink.Points.Add(middle);
        for (int i = 0; i < 10; i++)
        {
            float turn = i * 36f * Mathf.Deg2Rad, far = i % 2 == 0 ? big : big * 0.42f;
            ink.Points.Add(middle + H(Mathf.Sin(turn), Mathf.Cos(turn)) * far);
            ink.Triangles.AddRange(new[] { first, first + 1 + i, first + 1 + (i + 1) % 10 });
        }
        for (int i = 0; i < 11; i++) ink.Colors.Add(Gold);
    }
}
