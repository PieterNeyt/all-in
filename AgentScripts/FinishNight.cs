using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// The last steps of NightSetup.Build in the open scene, after a stop halfway.
public static class FinishNight
{
    public static string Run()
    {
        foreach (FeelPlaces old in Object.FindObjectsByType<FeelPlaces>(FindObjectsInactive.Include)) Object.DestroyImmediate(old);
        foreach (RoomsFeel old in Object.FindObjectsByType<RoomsFeel>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
        House house = Object.FindAnyObjectByType<House>(FindObjectsInactive.Include);
        var dark = (Mesh)typeof(NightSetup).GetMethod("Dark", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null).Invoke(null, null);
        FeelSetup.Add(house);
        LifeSetup.Add(house);
        LastDaySetup.Add(house, dark);
        SoulSetup.Add(house);
        string ducts = DuctSetup.Add(house);
        var scene = EditorSceneManager.GetActiveScene();
        CheapShadows.Scene(scene);
        return "saved " + EditorSceneManager.SaveScene(scene) + "\n" + ducts;
    }
}
