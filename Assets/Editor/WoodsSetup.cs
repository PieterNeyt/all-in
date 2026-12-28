using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the woods behind the Glutton, in a place of their own beside the castle. What stands in them comes from the parts. Called by NightSetup.
public static class WoodsSetup
{
    static readonly Vector3 Far = new Vector3(2000f, 0f, 0f);
    const float Behind = 3f, Hand = 0.32f, Chest = 0.3f;

    public static string Add()
    {
        var woods = new GameObject("The woods").AddComponent<Woods>();
        woods.Place = new GameObject("Woods").transform;
        woods.Place.position = Far;
        // The parts that are only looked up when the game needs them.
        foreach (string name in Enumerable.Range(0, Crew.Most).Select(WoodsBarkModel.NameOf).Append(WoodsFoldModel.Name).Append(Goods.Of(Good.WoodHeart).Name))
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab") == null) throw new FileNotFoundException($"There is no model {name}. The models of the woods come before the scene, see night.sh.");
        // In this order every frame: the breath of the trees first, and what bends all of them last.
        woods.Parts = new Func<Transform, WoodsPart[]>[] { WoodsPlaceSetup.Add, WoodsTrunkSetup.Add, WoodsRobesSetup.Add, WoodsHellSetup.Add, WoodsSoundSetup.Add, WoodsFoldSetup.Add, WoodsSpewSetup.Add }.SelectMany(add => add(woods.Place)).ToArray();

        Wall("In the mouth", WoodsMap.BeforeMouth - 0.8f);
        woods.BeforeHoles = Wall("Before the holes", WoodsMap.HolesFrom - 0.5f);
        woods.BehindHoles = Wall("Behind the holes", WoodsMap.HolesTo + Behind, WoodsMap.RimX);
        woods.Roots = Enumerable.Range(0, Crew.Most).Select(i => Held($"Hands at root {i}", WoodsMap.Root(i), Hand, i)).ToArray();
        woods.Heart = Held("Hands at the heart", WoodsMap.Heart, Chest, -1);
        woods.Spit = woods.gameObject.AddComponent<WoodsSpit>();
        woods.Spit.Friends = Enumerable.Range(0, Crew.Most).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(CrewSetup.ModelOf((Speaker)i))).ToArray();
        woods.Spit.Floors = Enumerable.Range(0, 41).Select(i => GluttonRoom.FloorAt(Mathf.Lerp(-GluttonRoom.Half, GluttonRoom.Half, i / 40f))).ToArray();
        woods.Spit.Half = GluttonRoom.Half;
        woods.Place.gameObject.SetActive(false);
        return $"{woods.Parts.Length} parts";

        Collider Wall(string name, float z, float from = -WoodsMap.Half)
        {
            var wall = new GameObject(name).AddComponent<BoxCollider>();
            wall.transform.SetParent(woods.Place, false);
            (wall.center, wall.size) = (new Vector3((from + WoodsMap.Half) / 2f, 2f, z), new Vector3(WoodsMap.Half - from, 4f, 0.4f));
            return wall;
        }

        WoodsRoot Held(string name, Vector3 at, float size, int number)
        {
            var root = new GameObject(name).AddComponent<WoodsRoot>();
            root.transform.SetParent(woods.Place, false);
            root.transform.localPosition = at;
            root.gameObject.AddComponent<SphereCollider>().radius = size;
            root.Number = number;
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
