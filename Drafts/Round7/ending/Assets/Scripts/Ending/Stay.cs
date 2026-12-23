using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// What these players did in this castle, counted on every computer from what both know, for the bill at the end.
// Each part of the night has its own page: whoever plays a part again starts that page and all after it anew.
public class Stay : MonoBehaviour
{
    const string Key = "Stay";

    [Serializable]
    public class Page
    {
        public bool HadDinner, HadComfort, HadCamera, HadYard;
        public float Seconds, BigHung, ThinHung;
        public int WrongCards, Photos, BigWaves, ThinWaves;
        public bool HasSandwich;
    }

    [Serializable]
    class Book
    {
        public Page[] Pages;
    }

    static Book book;

    Page page;
    DinnerTable dinner;
    BelowGame below;
    EscapeGame escape;
    int mistakes, flashes;
    readonly int[] waves = new int[2];

    // All pages together.
    public static Page Total
    {
        get
        {
            var all = new Page();
            foreach (Page one in book.Pages)
            {
                (all.HadDinner, all.HadComfort, all.HadCamera, all.HadYard, all.HasSandwich) = (all.HadDinner || one.HadDinner, all.HadComfort || one.HadComfort, all.HadCamera || one.HadCamera, all.HadYard || one.HadYard, all.HasSandwich || one.HasSandwich);
                (all.Seconds, all.BigHung, all.ThinHung) = (all.Seconds + one.Seconds, all.BigHung + one.BigHung, all.ThinHung + one.ThinHung);
                (all.WrongCards, all.Photos, all.BigWaves, all.ThinWaves) = (all.WrongCards + one.WrongCards, all.Photos + one.Photos, all.BigWaves + one.BigWaves, all.ThinWaves + one.ThinWaves);
            }
            return all;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Make()
    {
        book = JsonUtility.FromJson<Book>(PlayerPrefs.GetString(Key, "{}"));
        // The castle can have more parts than when this was kept.
        if (book.Pages == null || book.Pages.Length != Chapters.All.Length) book.Pages = Array.ConvertAll(Chapters.All, _ => new Page());
        DontDestroyOnLoad(new GameObject("Stay").AddComponent<Stay>().gameObject);
    }

    void OnEnable() => SceneManager.sceneLoaded += Open;

    void OnDisable() => SceneManager.sceneLoaded -= Open;

    void Open(Scene scene, LoadSceneMode _)
    {
        int part = Chapters.IndexOf(scene.name);
        page = null;
        if (part >= 0)
        {
            for (int i = part; i < book.Pages.Length; i++) book.Pages[i] = new Page();
            page = book.Pages[part];
        }
        (dinner, below, escape) = (FindAnyObjectByType<DinnerTable>(), FindAnyObjectByType<BelowGame>(), FindAnyObjectByType<EscapeGame>());
        (mistakes, flashes, waves[0], waves[1]) = (0, 0, 0, 0);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
        PlayerPrefs.Save();
    }

    void Update()
    {
        if (page == null || Passage.IsShut) return;
        page.Seconds += Time.deltaTime;
        if (dinner != null) CountCards(dinner.State);
        if (below != null) CountHanging(below.State);
        if (escape != null && NetStage.Now != null) CountPhotos(escape.State);
    }

    // After the fourth the table begins again and counts from nothing.
    void CountCards(DinnerState now)
    {
        page.HadDinner |= now.Step >= DinnerStep.Puzzle;
        page.WrongCards += Mathf.Max(0, now.Mistakes - mistakes);
        mistakes = now.Mistakes;
    }

    void CountHanging(BelowState now)
    {
        page.HadComfort = true;
        if (now.Bound[BelowLook.Big].By != BelowHold.None) page.BigHung += Time.deltaTime;
        if (now.Bound[BelowLook.Thin].By != BelowHold.None) page.ThinHung += Time.deltaTime;
    }

    // On the floor the camera flashes by itself, that is nobody's photo.
    void CountPhotos(EscapeState now)
    {
        page.HadCamera |= now.Holder >= 0;
        if (now.Holder >= 0) page.Photos += Mathf.Max(0, now.Flashes - flashes);
        flashes = now.Flashes;
        page.HadYard |= now.Step >= EscapeStep.Yard;
        page.HasSandwich = now.HasSandwich;
        for (int i = 0; i < 2; i++)
        {
            int more = Mathf.Max(0, now.Waves[i] - waves[i]);
            waves[i] = now.Waves[i];
            if (NetStage.Now.Bodies[i].Physique.IsStrong) page.BigWaves += more;
            else page.ThinWaves += more;
        }
    }
}
