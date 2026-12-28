using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Models of Assets/Models side by side at one size, for Shot.Take: names with a | between them, at most three in a row.
public static class TryLoot
{
    public static string Sheet(string names, float turn, bool isDark)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        void Lamp(Vector3 way, Color color, float bright)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            (lamp.type, lamp.color, lamp.intensity, lamp.shadows) = (LightType.Directional, color, bright, LightShadows.Soft);
            lamp.transform.rotation = Quaternion.LookRotation(way);
        }
        Lamp(new Vector3(0.6f, -0.7f, 1f), new Color(1f, 0.82f, 0.6f), isDark ? 0.9f : 2.2f);
        Lamp(new Vector3(-1f, -0.2f, 0.4f), new Color(0.5f, 0.65f, 1f), isDark ? 0.25f : 0.7f);
        (RenderSettings.skybox, RenderSettings.ambientMode) = (null, UnityEngine.Rendering.AmbientMode.Flat);
        RenderSettings.ambientLight = Color.white * (isDark ? 0.08f : 0.28f);
        string[] all = names.Split('|');
        for (int i = 0; i < all.Length; i++)
        {
            GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{all[i]}.prefab"));
            if (one.TryGetComponent(out EggLook egg)) egg.Pieces.SetActive(false);
            Renderer[] parts = one.GetComponentsInChildren<Renderer>();
            Bounds box = parts[0].bounds;
            foreach (Renderer part in parts) box.Encapsulate(part.bounds);
            var place = new GameObject(all[i]).transform;
            one.transform.SetParent(place, false);
            one.transform.localPosition = -box.center;
            place.SetPositionAndRotation(new Vector3(i % 3 * 1.15f, -(i / 3) * 1.15f, 0f), Quaternion.Euler(-18f, 0f, 0f) * Quaternion.Euler(0f, 180f + turn, 0f));
            place.localScale = Vector3.one / Mathf.Max(box.size.x, box.size.y, box.size.z);
        }
        return "laid";
    }
}
