using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;

// The table of light of NightSetup again in the scene that is there.
public static class LiftDark
{
    public static string Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        const BindingFlags own = BindingFlags.NonPublic | BindingFlags.Static;
        var table = ((int room, float gain, float least)[])typeof(NightSetup).GetField("Bounced", own).GetValue(null);
        var moon = (Color)typeof(NightSetup).GetField("Moonlight", own).GetValue(null);
        Room[] rooms = Object.FindAnyObjectByType<House>().Rooms;
        foreach (var (room, gain, least) in table)
        {
            var light = rooms[room].GetComponent<RoomLight>();
            (light.Gain, light.Least) = (gain, moon * least);
            UnityEditor.EditorUtility.SetDirty(light);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return "saved " + EditorSceneManager.SaveScene(scene) + " " + table.Length;
    }
}
