using UnityEngine;
using UnityEngine.UI;

// How many parts of himself Gerald has back, on paper: what he has in colour, what he lacks as a shadow. It says what, never where.
public class PartsTally : MonoBehaviour
{
    static readonly Color Shadow = new Color(0.1f, 0.07f, 0.08f, 0.62f);

    readonly RawImage[] pictures = new RawImage[GeraldGrowth.All];
    Text count;
    int shown = -1;

    // Words on the left, one picture for every part beside them. Middle is that of all of it, size that of a picture.
    public static void Add(Transform parent, Vector2 middle, float size, int letters)
    {
        var tally = new GameObject("Parts of Gerald").AddComponent<RectTransform>().gameObject.AddComponent<PartsTally>();
        var place = (RectTransform)tally.transform;
        place.SetParent(parent, false);
        place.anchoredPosition = middle;
        float words = letters * 5.6f, left = -(words + GeraldGrowth.All * size) / 2f;
        tally.count = Paper.Write(place, "", letters, new Vector2(left + words / 2f, 0f), new Vector2(words, size), TextAnchor.MiddleLeft, Paper.Ink);
        for (int i = 0; i < tally.pictures.Length; i++)
        {
            var picture = new GameObject("Part").AddComponent<RawImage>();
            picture.rectTransform.SetParent(place, false);
            (picture.rectTransform.anchoredPosition, picture.rectTransform.sizeDelta) = (new Vector2(left + words + (i + 0.5f) * size, 0f), Vector2.one * size);
            (picture.texture, picture.uvRect, picture.raycastTarget) = (Shop.Now.Pictures, Shop.PictureOf(Good.Brain + (byte)i), false);
            tally.pictures[i] = picture;
        }
        tally.Update();
    }

    void Update()
    {
        int parts = Shop.Now.State.Parts;
        if (parts == shown) return;
        shown = parts;
        count.text = $"{GeraldGrowth.Count(parts)} / {GeraldGrowth.All} parts";
        for (int i = 0; i < pictures.Length; i++) pictures[i].color = (parts >> i & 1) != 0 ? Color.white : Shadow;
    }
}
