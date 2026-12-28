using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// The bomb after every step side by side, or one of them, or the loose parts, for Shot.Take.
public static class BombSheet
{
    static void Light(bool isDark)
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
        RenderSettings.ambientLight = Color.white * (isDark ? 0.08f : 0.3f);
    }

    static Transform Whole(int steps, Vector3 at, float turn)
    {
        Transform bomb = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Bomb.prefab")).transform;
        bomb.SetPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        for (int i = 1; i <= 12; i++) CastleSetup.Named(bomb, $"Step {i}").gameObject.SetActive(i <= steps);
        return bomb;
    }

    // Parts: "0,1,2" are the steps that are shown, six in a row.
    public static string Steps(string steps, float turn, bool isDark)
    {
        Light(isDark);
        int[] all = Array.ConvertAll(steps.Split(','), int.Parse);
        for (int i = 0; i < all.Length; i++) Whole(all[i], new Vector3(i % 6 * 2.35f, -(i / 6) * 2f, 0f), 180f + turn);
        return $"{all.Length} bombs";
    }

    public static string Loose(float turn)
    {
        Light(false);
        for (int i = 0; i < 4; i++)
        {
            GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Bomb part.prefab"));
            one.transform.SetPositionAndRotation(new Vector3(i * 0.75f, 0f, 0f), Quaternion.Euler(0f, 180f + turn, 0f));
            one.GetComponent<BombPartLook>().Show(i);
        }
        return "laid";
    }

    public static string Sign()
    {
        Light(false);
        Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Bomb sign.prefab")).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Transform digits = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Bomb digits.prefab")).transform;
        digits.SetPositionAndRotation(new Vector3(3.5f, -3.1f, 0f), Quaternion.Euler(0f, 180f, 0f));
        return "hung";
    }
}
