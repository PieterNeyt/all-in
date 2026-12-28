using System;
using UnityEditor;
using UnityEngine;

// Editor: the sawn tree with the man in it, at the end of the way. After WoodsTrunkModel.All.
public static class WoodsTrunkSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static WoodsPart[] Add(Transform woods)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{WoodsTrunkModel.Name}.prefab");
        if (prefab == null) throw new InvalidOperationException("The man in the tree is not there. First run WoodsTrunkModel.All().");
        var trunk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, woods);
        trunk.transform.localPosition = WoodsMap.Trunk;
        trunk.transform.localRotation = Quaternion.LookRotation(WoodsMap.Face);
        var man = trunk.GetComponent<WoodsTrunk>();
        Light(man);
        foreach (MeshRenderer part in man.Whole.GetComponentsInChildren<MeshRenderer>(true)) if (part.name is "Bark" or "Feet") part.sharedMaterial = WoodsHellSetup.Bark();
        Transform dark = CastleSetup.Put(Dark().name, man.Whole.transform);
        dark.localPosition = V(0f, 0f, WoodsTrunkWood.Front - 0.65f);
        man.Pallors = new[]
        {
            new WoodsTrunkPallor { Skin = man.Body, Hole = man.HeartIn, Wood = WoodsTrunkWood.Front + 0.03f },
            new WoodsTrunkPallor { Skin = man.Face, Hole = V(0f, 90f, 0f), Wood = -1f },
        };
        return new WoodsPart[] { man };
    }

    // The trunk is hollow. Without this the moon shines through every gap around him, and onto the ground before him.
    static GameObject Dark()
    {
        var s = new Sculpt();
        // Two sides: the moon stands behind it.
        foreach (float side in new[] { -1f, 1f })
            s.Sheet(Paint.Of("#050202", 0f), (r, c) =>
            {
                float angle = side * c * 2f * Mathf.PI;
                return (V(0.15f + 5.3f * r * Mathf.Cos(angle), 5.2f + 5.3f * r * Mathf.Sin(angle), 0.02f * side), side * Vector3.forward);
            }, 2, 49);
        var model = new Model("Woods trunk dark");
        model.Part("Dark", null, Vector3.zero, s);
        return model.Save();
    }

    // Pale from aside, so his skin keeps its own colours and every rib and ring throws a shadow; cold from the other side against his shoulder; his chest gives the only red.
    static void Light(WoodsTrunk man)
    {
        man.Lamp.transform.localPosition = man.HeartIn + V(0f, 0.02f, 0.12f);
        (man.Lamp.color, man.Lamp.range) = (new Color(1f, 0.36f, 0.2f), 2.4f);
        man.Key = Lamp(man, "Key", LightType.Spot, V(-3.4f, 3.3f, 6.2f), V(0f, 1.6f, 2.35f), new Color(1f, 0.89f, 0.74f), 46f, 14f);
        (man.Key.spotAngle, man.Key.innerSpotAngle, man.Key.shadows, man.Key.shadowStrength) = (58f, 16f, LightShadows.Soft, 0.9f);
        man.Cold = Lamp(man, "Cold", LightType.Spot, V(2.3f, 3.1f, 2.85f), V(0.1f, 1.55f, 2.35f), new Color(0.6f, 0.78f, 1f), 11f, 4.2f);
        (man.Cold.spotAngle, man.Cold.innerSpotAngle) = (75f, 30f);
        man.Wide = Lamp(man, "Wide", LightType.Point, V(1.8f, 7.6f, 5.2f), Vector3.zero, new Color(1f, 0.72f, 0.5f), 10f, 12f);
    }

    static Light Lamp(WoodsTrunk man, string name, LightType type, Vector3 at, Vector3 to, Color color, float power, float range)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(man.Whole.transform, false);
        lamp.transform.localPosition = at;
        lamp.transform.localRotation = Quaternion.LookRotation(to - at);
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (type, color, power, range, LightShadows.None);
        return lamp;
    }
}
