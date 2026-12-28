using UnityEditor;
using UnityEngine;

// Editor: the freed Gerald and his films, in the scene Night. After GeraldSetup and HunterSetup.
public static class LordSetup
{
    // Where nobody ever comes: he is only there when somebody shows him.
    static readonly Vector3 Nowhere = new Vector3(0f, -400f, 0f);

    public static void Add(Crew crew)
    {
        var lord = CastleSetup.Put(LordModel.Name, null).GetComponent<Lord>();
        lord.transform.position = Nowhere;
        Film<LordTurning>(crew);
        var maid = CastleSetup.Put("Cleaning lady", null).GetComponent<MaidLook>();
        maid.transform.position = Nowhere;
        Film<LordSlaughter>(crew).Maid = maid;
        Film<LordLeap>(crew);
        var dinner = Film<LordDinner>(crew);
        (dinner.Plate, dinner.Candle, dinner.Napkin) = (Load("Chore plate"), Load("Chore place candle"), Napkin());
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");

    // Two halves on one fold, along x.
    static GameObject Napkin()
    {
        var model = new Model("Dinner napkin");
        foreach (float side in new[] { -1f, 1f })
        {
            var s = new Sculpt();
            s.Box(Paint.Of("#d8cfbd", 0.1f), new Vector3(side * 0.1f, 0f, 0f), new Vector3(0.1f, 0.003f, 0.14f), 0.002f, null, 1);
            model.Part(side < 0f ? "Half L" : "Half R", null, Vector3.zero, s);
        }
        return model.Save();
    }

    static T Film<T>(Crew crew) where T : LordFilm
    {
        var film = new GameObject(typeof(T).Name).AddComponent<T>();
        film.transform.SetParent(crew.transform, false);
        film.Key = new GameObject("Key").AddComponent<Light>();
        film.Key.transform.SetParent(film.transform, false);
        (film.Key.type, film.Key.shadows) = (LightType.Point, LightShadows.Soft);
        film.Key.gameObject.SetActive(false);
        return film;
    }
}
