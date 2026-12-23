using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The paper album: six pictures on a page, and at the end what the tourist wrote about the hotel.
public class AlbumPages : MonoBehaviour
{
    const int OnPage = 6;
    static readonly Vector2 Size = new Vector2(1120f, 670f), Picture = new Vector2(252f, 189f);

    Album album;
    Action closed;
    Player held;
    Pause pause;
    RectTransform card;
    int page;
    string saved = "";
    CursorLockMode was;

    // The pictures of this moment: the game can already be in the next round.
    AlbumState State => album.State;
    int Pages => (State.Shots.Count + OnPage - 1) / OnPage + 1;

    public static AlbumPages Open(Album album, Action closed)
    {
        Canvas canvas = Paper.Screen("Album", 60);
        Paper.Block("Dark", canvas.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(0.02f, 0.01f, 0.02f, 0.72f));
        var pages = canvas.gameObject.AddComponent<AlbumPages>();
        (pages.album, pages.closed, pages.was) = (album, closed, Cursor.lockState);
        pages.held = NetStage.Now.Me.HasControl ? NetStage.Now.Me : null;
        if (pages.held != null) pages.held.HasControl = false;
        // Escape is for the album now.
        pages.pause = FindAnyObjectByType<Pause>();
        if (pages.pause != null) pages.pause.enabled = false;
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
        pages.Show(0);
        return pages;
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (Press.Back) Close();
        else if (keys != null && (keys.rightArrowKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame)) Go(1);
        else if (keys != null && (keys.leftArrowKey.wasPressedThisFrame || keys.pageUpKey.wasPressedThisFrame)) Go(-1);
    }

    void Go(int way)
    {
        int next = Mathf.Clamp(page + way, 0, Pages - 1);
        if (next == page) return;
        Mixer.Here.Play("Step carpet", NetStage.Now.Me.Eye.position, 0.4f).pitch = 1.7f;
        Show(next);
    }

    void Close()
    {
        if (held != null) held.HasControl = true;
        if (pause != null) pause.enabled = true;
        (Cursor.lockState, Cursor.visible) = (was, was != CursorLockMode.Locked);
        Destroy(gameObject);
        closed();
    }

    void Show(int which)
    {
        page = which;
        if (card != null) Destroy(card.parent.gameObject);
        RectTransform leaf = Paper.Block("Leaf", transform, Vector2.zero, Vector2.zero, Color.clear).rectTransform;
        bool isLast = page == Pages - 1;
        card = Paper.Card(leaf, Size, isLast ? "A WORD FROM OUR GUEST" : page == 0 ? "ONE NIGHT" : "STILL ONE NIGHT");
        if (isLast) Review();
        else
            for (int i = page * OnPage; i < Mathf.Min(State.Shots.Count, (page + 1) * OnPage); i++) Stick(State.Shots[i], i % OnPage);

        var line = new Vector2(150f, 44f);
        float low = -Size.y / 2f + 42f;
        PaperButton close = Paper.Button(card, "CLOSE", new Vector2(430f, low), line, Close), next = null;
        if (page > 0) Paper.Button(card, "BACK", new Vector2(-430f, low), line, () => Go(-1));
        if (!isLast) next = Paper.Button(card, "NEXT", new Vector2(-270f, low), line, () => Go(1));
        (next ?? close).Select();
    }

    void Stick(AlbumShot shot, int place)
    {
        var at = new Vector2((place % 3 - 1) * 340f, place < 3 ? 128f : -124f);
        RectTransform frame = Paper.Block("Picture", card, at, Picture + new Vector2(20f, 62f), new Color32(248, 243, 230, 255)).rectTransform;
        // Glued by somebody who was enjoying himself.
        frame.localRotation = Quaternion.Euler(0f, 0f, shot.Number * 53 % 9 - 4f);
        Texture picture = album.PictureOf(shot);
        if (picture != null)
        {
            var view = new GameObject("View").AddComponent<RawImage>();
            view.rectTransform.SetParent(frame, false);
            (view.rectTransform.anchoredPosition, view.rectTransform.sizeDelta, view.texture, view.raycastTarget) = (new Vector2(0f, 21f), Picture, picture, false);
        }
        else
        {
            Paper.Block("Black", frame, new Vector2(0f, 21f), Picture, new Color32(24, 20, 22, 255));
            Paper.Write(frame, "This one did not develop.", 16, new Vector2(0f, 21f), Picture, TextAnchor.MiddleCenter, Paper.Edge);
        }
        Paper.Write(frame, AlbumRules.Caption(shot), 14, new Vector2(0f, -91f), new Vector2(Picture.x + 10f, 36f), TextAnchor.MiddleCenter, Paper.Ink);
        Paper.Write(frame, AlbumRules.By(shot), 11, new Vector2(0f, -115f), new Vector2(Picture.x + 10f, 16f), TextAnchor.MiddleCenter, shot.IsTourist ? Paper.Faded : Paper.Red);
        Paper.Block("Tape", frame, new Vector2(0f, Picture.y / 2f + 30f), new Vector2(74f, 20f), new Color(0.86f, 0.78f, 0.55f, 0.75f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, shot.Number * 29 % 7 - 3f);
    }

    void Review()
    {
        int stars = AlbumRules.Stars(State);
        // The sixth one is not from the tourist.
        for (int i = 0; i < 6; i++) Star(new Vector2((i - 2.5f) * 62f, 168f), i < stars ? new Color32(196, 148, 44, 255) : i == 5 ? (Color)Paper.Red : new Color32(206, 192, 162, 255));
        Paper.Write(card, AlbumRules.Review(State), 20, new Vector2(0f, 32f), new Vector2(800f, 210f), TextAnchor.MiddleCenter, Paper.Ink);
        Paper.Write(card, "Pip, from the tourist office of his own life", 17, new Vector2(0f, -92f), new Vector2(800f, 28f), TextAnchor.MiddleCenter, Paper.Faded);
        Paper.Write(card, "The sixth star is from me. You were wonderful guests. You are.", 19, new Vector2(0f, -132f), new Vector2(800f, 30f), TextAnchor.MiddleCenter, Paper.Red).fontStyle = FontStyle.Italic;
        Paper.Button(card, "SAVE THE PICTURES", new Vector2(0f, -190f), new Vector2(360f, 46f), Save);
        Paper.Write(card, saved, 14, new Vector2(0f, -226f), new Vector2(1000f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    void Save()
    {
        saved = "Saved in " + album.Save();
        Show(page);
    }

    void Star(Vector2 place, Color color)
    {
        var star = new GameObject("Star").AddComponent<PaperStar>();
        star.rectTransform.SetParent(card, false);
        (star.rectTransform.anchoredPosition, star.rectTransform.sizeDelta, star.color, star.raycastTarget) = (place, Vector2.one * 50f, color, false);
    }
}

// Five points, cut out by hand.
public class PaperStar : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float size = rectTransform.rect.width / 2f;
        mesh.AddVert(Vector3.zero, color, Vector2.zero);
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI / 5f, far = size * (i % 2 == 0 ? 1f : 0.42f);
            mesh.AddVert(new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * far, color, Vector2.zero);
        }
        for (int i = 0; i < 10; i++) mesh.AddTriangle(0, i + 1, (i + 1) % 10 + 1);
    }
}
