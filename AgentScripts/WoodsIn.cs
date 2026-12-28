using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// The woods into a scene Night that is already there, without NightSetup. Every entry is one step, in this order; woods-in.sh runs them. A line for each in Temp/woods-in.log.
public static class WoodsIn
{
    const string Log = "Temp/woods-in.log", Lineup = "Assets/Scenes/Lineup.unity", Night = "Assets/Scenes/Night.unity";

    public static string Glutton() => Step("Glutton", () => Model.Report(global::Glutton.Build(), 250000));
    public static string Land() => Step("Land", () => { WoodsLand.All(); return "made"; });
    public static string Trunk() => Step("Trunk", WoodsTrunkModel.All);
    public static string Hell() => Step("Hell", () => $"{WoodsRobes.Models().Length} hoods\n{WoodsHellSetup.All()}");
    // Needs the new Glutton, the friends and the dead friends.
    public static string Fold() => Step("Fold", () => WoodsFoldSetup.All().Length + " models");
    public static string Screams() => Step("Screams", () => GluttonSound.Make());
    public static string Sounds() => Step("Sounds", () => WoodsSound.Make());
    public static string Steps() => Step("Steps", () => StepSound.Make());
    public static string Mix() => Step("Mix", MixerSetup.Refresh);
    public static string Scene() => Step("Scene", IntoNight);

    static string Step(string name, Func<string> what)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Not while the game runs.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the open scene first.");
        var watch = Stopwatch.StartNew();
        void Tell(string words) => File.AppendAllText(Log, $"{DateTime.Now:HH:mm:ss} {name} {words}\n");
        Tell("begins");
        EditorSceneManager.OpenScene(Lineup);
        try
        {
            string said = what();
            AssetDatabase.SaveAssets();
            Tell($"OK in {watch.Elapsed.TotalSeconds:0} s: {said.Replace("\n", " | ")}");
            return said;
        }
        catch (Exception e)
        {
            Tell($"FAILED after {watch.Elapsed.TotalSeconds:0} s: {e}");
            throw;
        }
        finally
        {
            // Half a step stays out of the scene.
            EditorSceneManager.OpenScene(Lineup);
        }
    }

    static string IntoNight()
    {
        var scene = EditorSceneManager.OpenScene(Night);
        // Of an earlier time.
        foreach (GameObject root in scene.GetRootGameObjects().Where(o => o.name is "The woods" or "Woods" or "Bark on the dead")) Object.DestroyImmediate(root);

        // Its meshes were made again, and the rooms in the scene are no prefabs any more.
        Room room = Object.FindAnyObjectByType<House>().Rooms[NightRing.Glutton];
        Transform old = room.GetComponentInChildren<GluttonMouth>(true).transform, mouth = CastleSetup.Put(global::Glutton.Name, old.parent);
        mouth.SetLocalPositionAndRotation(old.localPosition, old.localRotation);
        Object.DestroyImmediate(old.gameObject);
        foreach (Transform cheek in room.transform.Cast<Transform>().Where(t => t.name == "Cheek").ToArray()) Object.DestroyImmediate(cheek.gameObject);
        GluttonSetup.Add(room);
        foreach (Transform part in mouth.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;

        // The heart is a new thing to carry and to sell.
        var bags = Object.FindAnyObjectByType<Bags>();
        bags.Models = Enumerable.Range(0, Goods.Count).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Goods.Of((Good)i).Name}.prefab")).ToArray();
        var shop = Object.FindAnyObjectByType<Shop>(FindObjectsInactive.Include);
        (shop.Models, shop.Pictures) = (bags.Models, ShopPictures.Make(bags.Models));

        string said = WoodsSetup.Add();
        CheapShadows.Give(mouth);
        foreach (GameObject root in scene.GetRootGameObjects().Where(o => o.name is "Woods" or "Bark on the dead")) said += "\n" + CheapShadows.Give(root.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + Night);
        return said;
    }
}
