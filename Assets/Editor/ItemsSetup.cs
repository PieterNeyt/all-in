using UnityEditor;
using UnityEngine;

// Editor: what the things of Gerald that are used up do in the night. After GeraldSetup.Models.
public static class ItemsSetup
{
    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab") ?? throw new System.InvalidOperationException($"There is no model {name}: make the models of Gerald first.");

    static T New<T>(Crew crew, string name) where T : Component
    {
        var made = new GameObject(name).AddComponent<T>();
        made.transform.SetParent(crew.transform, false);
        return made;
    }

    static Material Matter(string name, string shader)
    {
        string path = Model.Folder + "/" + name + ".mat";
        var matter = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (matter == null) AssetDatabase.CreateAsset(matter = new Material(Shader.Find(shader)), path);
        return matter;
    }

    public static void Add(Crew crew)
    {
        New<ChalkLines>(crew, "Chalk").Chalk = Matter("Chalk lines", "All In/Chalk");
        var heat = New<HeatSight>(crew, "Heat sight");
        (heat.Cold, heat.Warm) = (Shader.Find("All In/Heat cold"), Shader.Find("All In/Heat"));
        var things = New<DoorThings>(crew, "Door things");
        New<WindUpMouse>(crew, "Wind-up mouse").Model = Load(Goods.Of(Good.Mouse).Name);
        New<HomesickYarn>(crew, "Homesick yarn").Ball = Load(Goods.Of(Good.Yarn).Name);
        New<LonelyHeart>(crew, "Lonely heart");
        New<NosebleedTonic>(crew, "Nosebleed tonic");
        (things.Rope, things.Wedge) = (Load("Rope tied"), Load(Goods.Of(Good.Wedge).Name));
    }
}
