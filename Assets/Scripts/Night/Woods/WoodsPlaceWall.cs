using UnityEngine;
using UnityEngine.Rendering;

// The wall with a hole for everybody: as many as there are, next to each other, each in the shape of who has to go in, with the name above it.
public class WoodsPlaceWall : WoodsPart
{
    // By body. The names are scratched here, as high as this and a little before the wood.
    public Transform[] Holes;
    public Light[] Glows;
    // Between the passages, one more than there are holes, and what stands left and right of all of them.
    public Transform[] Sides;
    public Transform Left, Right;
    public Material Clay;

    const float NameHigh = 2.42f, NameBefore = 0.13f, NameWide = 1.25f, NameSize = 0.024f;
    // The one of whoever looks beats like a heart.
    const float Mine = 8f, Others = 3.2f;
    static readonly Pen Nail = new Pen { Color = new Color(0.66f, 0.05f, 0.025f), Lean = -0.12f, Shake = 0.6f, Wide = 0.95f };

    readonly Mesh[] names = new Mesh[Crew.Most];
    int shown;

    public override void Show(WoodsMoment now)
    {
        // Nobody sees the wall move: it is in place before they come out of the last ring, and stays like that.
        if (shown != Woods.Now.State.In && now.Stage < WoodsStage.Holes) Arrange();
        if (now.Stage > WoodsStage.Holes) return;
        float beat = Mathf.Repeat(Time.time, 1.1f), heart = Mathf.Exp(-beat * 9f) + 0.7f * Mathf.Exp(-Mathf.Abs(beat - 0.28f) * 14f);
        for (int i = 0; i < Glows.Length; i++) Glows[i].intensity = i == Crew.Now.Me ? Mine * (0.55f + 0.45f * heart) : Others;
    }

    public override void Leave() => shown = 0;

    void Arrange()
    {
        shown = Woods.Now.State.In;
        int count = Woods.Now.RootCount;
        for (int body = 0; body < Holes.Length; body++)
        {
            int place = Woods.Now.PlaceOf(body);
            Holes[body].gameObject.SetActive(place >= 0);
            if (place < 0) continue;
            Holes[body].localPosition = new Vector3(WoodsMap.HoleX(place, count), 0f, WoodsMap.HolesFrom);
            Scratch(body);
        }
        float first = WoodsMap.HoleX(0, count) - WoodsMap.HolesApart / 2f;
        for (int i = 0; i < Sides.Length; i++)
        {
            Sides[i].gameObject.SetActive(i <= count);
            Sides[i].localPosition = new Vector3(first + i * WoodsMap.HolesApart, 0f, WoodsMap.HolesFrom);
        }
        (Left.localPosition, Right.localPosition) = (new Vector3(first, 0f, WoodsMap.HolesFrom), new Vector3(-first, 0f, WoodsMap.HolesFrom));
    }

    void Scratch(int body)
    {
        string called = NetPlayer.NameOf(body).ToUpperInvariant();
        float size = Mathf.Min(NameSize, NameWide / Ink.Wide(called));
        var ink = new Ink(body + 1);
        ink.Write(Nail, called, new Vector2(-NameWide / 2f, Ink.TallMiddle * size), size, NameWide, true);
        if (names[body] == null)
        {
            var name = new GameObject("Name");
            name.transform.SetParent(Holes[body], false);
            name.transform.localPosition = new Vector3(0f, NameHigh, NameBefore);
            name.AddComponent<MeshFilter>().sharedMesh = names[body] = new Mesh { name = "Name" };
            var look = name.AddComponent<MeshRenderer>();
            (look.sharedMaterial, look.shadowCastingMode) = (Clay, ShadowCastingMode.Off);
        }
        ink.ToMesh(names[body]);
    }

    void OnDestroy()
    {
        foreach (Mesh name in names) Destroy(name);
    }
}
