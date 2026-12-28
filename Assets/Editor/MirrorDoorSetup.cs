using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Editor: the mirror door of the last day, waiting out of sight. MirrorDoorway hangs it where the road ends.
public static class MirrorDoorSetup
{
    public static void Add(GameObject day)
    {
        var made = new GameObject("Mirror doorway");
        made.transform.SetParent(day.transform, false);
        var door = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{MirrorDoorModel.Name}.prefab"), made.transform)).GetComponent<MirrorDoor>();
        var way = made.AddComponent<MirrorDoorway>();
        way.Door = door;
        way.Shut = Solid("Shut", door.transform, new Vector3(0f, 1.4f, -0.05f), new Vector3(1.7f, 2.8f, 0.2f));
        way.Handle = way.Shut.gameObject.AddComponent<MirrorHandle>();
        way.Beside = new Collider[2];
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            way.Beside[i] = Solid("Cell solid", door.transform, new Vector3(side * 1.95f, 0f, 0f), new Vector3(0.62f, 2.4f, 0.22f), new Vector3(0f, 1.2f, -0.08f));
            // The lip: what is open between them is as wide as the glass.
            Solid("Lip solid", door.transform, new Vector3(side * 1.1f, 1.4f, 0.08f), new Vector3(0.5f, 2.8f, 0.3f));
        }

        var self = new GameObject("Yourself in the mirror").AddComponent<MirrorSelf>();
        self.transform.SetParent(made.transform, false);
        self.Door = door;
        self.Eye = new GameObject("Eye").AddComponent<Camera>();
        self.Eye.transform.SetParent(self.transform, false);
        (self.Eye.clearFlags, self.Eye.backgroundColor, self.Eye.nearClipPlane, self.Eye.farClipPlane, self.Eye.enabled) = (CameraClearFlags.SolidColor, Color.black, 0.1f, 4f, false);
        UniversalAdditionalCameraData data = self.Eye.GetUniversalAdditionalCameraData();
        (data.renderPostProcessing, data.renderShadows, data.requiresColorOption, data.requiresDepthOption) = (false, false, CameraOverrideOption.Off, CameraOverrideOption.Off);
        self.Lamps = new[] { Lamp(self.transform, new Vector3(-0.9f, 2.1f, -1.4f), new Color(0.55f, 0.78f, 0.9f), 2.2f), Lamp(self.transform, new Vector3(1.1f, 1f, 0.9f), new Color(1f, 0.25f, 0.15f), 1.6f) };
        way.Self = self;
    }

    static Light Lamp(Transform parent, Vector3 from, Color color, float strong)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.position = MirrorSelf.Place + from;
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows, lamp.enabled) = (LightType.Point, color, strong, 5f, LightShadows.None, false);
        return lamp;
    }

    static Collider Solid(string name, Transform parent, Vector3 at, Vector3 size, Vector3 middle = default)
    {
        var box = new GameObject(name).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        box.transform.localPosition = at;
        (box.size, box.center) = (size, middle);
        return box;
    }
}
