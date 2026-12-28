using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Counts and sums of what NightSetup looked up in the open scene Night, to lay beside those of another build.
public static class NightSame
{
    public static string Go(string file)
    {
        House house = Object.FindAnyObjectByType<House>();
        var said = new List<string>();
        foreach (Room room in house.Rooms.Where(r => r != null))
            said.Add($"{room.Name}: hooks {Of<Hook>(room)}, ducts {Of<DuctEnd>(room)}, life {Of<LifePlaces>(room)}, feel {Of<FeelPlaces>(room)}, meshes {Meshes(room)}");
        said.Add("cart " + Sum(JsonUtility.ToJson(AssetDatabase.LoadAssetAtPath<CartThings>("Assets/Rooms/Cart things.asset"))));
        File.WriteAllLines(file, said);
        return $"{said.Count} lines in {file}, all together {Sum(string.Join("\n", said))}";
    }

    // References have another number in every scene.
    static string Of<T>(Room room) where T : MonoBehaviour
    {
        T[] all = room.GetComponentsInChildren<T>(true);
        return $"{all.Length} {Sum(string.Join("\n", all.Select(t => Regex.Replace(JsonUtility.ToJson(t), @"\{""\w*I[Dd]"":[^{}]*\}", "") + At(t.transform))))}";
    }

    static string At(Transform part) => $"{part.name} {part.position:R} {part.rotation:R}";

    static string Meshes(Room room)
    {
        MeshFilter[] all = room.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).ToArray();
        var sum = new Hash128();
        foreach (MeshFilter part in all)
        {
            sum.Append(At(part.transform));
            sum.Append(part.sharedMesh.vertices);
            sum.Append(part.sharedMesh.triangles);
        }
        return $"{all.Length} {sum}";
    }

    static string Sum(string text) => Hash128.Compute(text).ToString();
}
