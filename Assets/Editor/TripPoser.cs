using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Any act at any second from the eyes of the player, without Play Mode. It is played from its beginning in steps of a thirtieth.
//   TripPoser.Sheet("friends_melt", () => TripPoser.Melt(), 14f, true, new[] { 1f, 4f, ... })   writes Temp/Shots/friends_melt.png: a sheet, and every moment on its own
// With: three friends stand in the room, or you are alone. Look: degrees to the right at a second, for whoever looks away.
public static class TripPoser
{
    const int Wide = 1280, High = 720;

    public static TripAct Fingers()
    {
        var act = new GameObject("Act").AddComponent<FingerAct>();
        (act.Hands, act.Heads) = (TripHands.Load(), TripBodies.Load<TripHead>("Trip head"));
        return act;
    }

    public static TripAct Melt()
    {
        var act = new GameObject("Act").AddComponent<MeltAct>();
        act.Bodies = TripBodies.Load<TripCopy>("Trip copy");
        return act;
    }

    public static string Sheet(string name, Func<TripAct> make, float length, bool with, float[] moments, Func<float, float> look = null, Speaker me = Speaker.Bro, uint seed = 5)
    {
        Scene before = SceneManager.GetActiveScene(), scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var others = new List<GameObject>();
        foreach (GameObject thing in before.GetRootGameObjects()) if (thing.activeSelf) others.Add(thing);
        foreach (GameObject thing in others) thing.SetActive(false);
        SceneManager.SetActiveScene(scene);
        try
        {
            Room();
            Tripping trip = Player(me);
            if (with) Friends(trip, me);
            Physics.SyncTransforms();
            TripAct act = make();
            trip.Parts = Array.Empty<Tripping.Part>();
            trip.Begin(seed);
            act.Begin(trip);
            var shots = new List<Texture2D>();
            float at = 0f;
            string costs = "";
            foreach (float moment in moments)
            {
                for (; at < moment; at += 1f / 30f)
                {
                    trip.View.transform.localRotation = Quaternion.Euler(2f, look == null ? 0f : look(at), 0f);
                    trip.Look = default;
                    act.Show(trip, at, length);
                }
                Texture2D shot = Take(trip.View, out string cost);
                costs += $"\n  {moment:0.0} s: {cost}";
                File.WriteAllBytes($"Temp/Shots/{name}_{moment:00.0}.png".Replace(',', '.'), shot.EncodeToPNG());
                shots.Add(shot);
            }
            Glue(name, shots);
            return $"{name}: {shots.Count} moments{costs}\n";
        }
        finally
        {
            SceneManager.SetActiveScene(before);
            EditorSceneManager.CloseScene(scene, true);
            foreach (GameObject thing in others) thing.SetActive(true);
        }
    }

    // A cellar with one candle and one lamp behind you.
    static void Room()
    {
        var sculpt = new Sculpt();
        Paint stone = Paint.Of("#4d463c", 0.12f).With(Pattern.Masonry, "#2a2620", 2.6f), floor = Paint.Of("#3a3129", 0.2f).Worn(Pattern.Stone, 0.5f, 1.5f);
        sculpt.Box(floor, new Vector3(0f, -0.1f, 2f), new Vector3(3.4f, 0.1f, 5f), 0.01f, null, 1);
        sculpt.Box(stone, new Vector3(0f, 3.1f, 2f), new Vector3(3.4f, 0.1f, 5f), 0.01f, null, 1);
        foreach (float side in new[] { -1f, 1f }) sculpt.Box(stone, new Vector3(side * 3.3f, 1.5f, 2f), new Vector3(0.1f, 1.6f, 5f), 0.01f, null, 1);
        foreach (float z in new[] { -2.9f, 6.4f }) sculpt.Box(stone, new Vector3(0f, 1.5f, z), new Vector3(3.4f, 1.6f, 0.1f), 0.01f, null, 1);
        var room = new GameObject("Room");
        room.AddComponent<MeshFilter>().sharedMesh = sculpt.ToMesh("Room");
        room.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        room.AddComponent<MeshCollider>().sharedMesh = room.GetComponent<MeshFilter>().sharedMesh;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.028f, 0.03f, 0.036f);
        RenderSettings.fog = false;
        Lamp(new Vector3(-1.7f, 1.35f, 1.7f), new Color(1f, 0.62f, 0.3f), 2.6f, 7f, LightShadows.Soft);
        Lamp(new Vector3(1.9f, 2.3f, 4.6f), new Color(0.45f, 0.6f, 0.85f), 1.7f, 7f, LightShadows.None);
        Lamp(new Vector3(0.7f, 2f, -0.7f), new Color(1f, 0.72f, 0.45f), 0.75f, 5f, LightShadows.None);
    }

    static void Lamp(Vector3 place, Color color, float strong, float far, LightShadows shadows)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = place;
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (LightType.Point, color, strong, far, shadows);
    }

    static Tripping Player(Speaker me)
    {
        var player = new GameObject("Player").AddComponent<Player>();
        player.Who = me;
        var view = new GameObject("View").AddComponent<Camera>();
        view.transform.SetParent(player.transform, false);
        view.transform.localPosition = Vector3.up * 1.62f;
        (view.nearClipPlane, view.farClipPlane, view.fieldOfView, view.clearFlags, view.backgroundColor) = (0.05f, 60f, 68f, CameraClearFlags.SolidColor, Color.black);
        view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var trip = new GameObject("Trip").AddComponent<Tripping>();
        trip.View = view;
        return trip;
    }

    static void Friends(Tripping trip, Speaker me)
    {
        Vector3[] places = { new Vector3(-0.75f, 0f, 3.1f), new Vector3(0.7f, 0f, 3.6f), new Vector3(1.7f, 0f, 2.7f) };
        for (int who = 0, i = 0; who < 4; who++)
        {
            if (who == (int)me) continue;
            GameObject root = Object.Instantiate(TripBodies.Friend((Speaker)who));
            var walker = root.AddComponent<Walker>();
            walker.Find((Speaker)who, Walker.Hold.Side);
            Vector3 feet = places[i++];
            Quaternion heading = Quaternion.LookRotation(-feet) * Quaternion.Euler(0f, i * 13f - 20f, 0f);
            walker.Stand(feet, heading, feet + heading * Vector3.right * walker.Apart(0), feet + heading * Vector3.right * walker.Apart(1), Quaternion.identity);
            for (int hand = 0; hand < 2; hand++) walker.Hand(hand, walker.Hanging(hand));
            trip.Friends.Add(new TripFriend { Who = (Speaker)who, Root = root.transform, Body = walker.Body, Head = walker.Head, Voice = who == 1 ? () => 0.7f : () => 0f });
        }
    }

    // Skinned meshes move once a frame, and all moments are in one frame. So the camera sees them baked.
    static Texture2D Take(Camera view, out string cost)
    {
        var stiff = new List<Object>();
        var living = new List<SkinnedMeshRenderer>();
        foreach (SkinnedMeshRenderer skin in Object.FindObjectsByType<SkinnedMeshRenderer>())
        {
            if (!skin.enabled) continue;
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var baked = new GameObject("Baked");
            baked.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            baked.transform.localScale = skin.transform.lossyScale;
            baked.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = baked.AddComponent<MeshRenderer>();
            (look.sharedMaterial, look.shadowCastingMode) = (skin.sharedMaterial, skin.shadowCastingMode);
            skin.enabled = false;
            living.Add(skin);
            stiff.Add(mesh);
            stiff.Add(baked);
        }
        // Small first: one heavy picture at once can take the graphics chip down.
        var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var first = new RenderTexture(Wide / 4, High / 4, 24);
        view.targetTexture = first;
        view.Render();
        view.targetTexture = target;
        view.Render();
        first.Release();
        Object.DestroyImmediate(first);
        RenderTexture.active = target;
        var image = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        image.Apply();
        long corners = 0;
        int draws = 0;
        foreach (Object thing in stiff)
        {
            if (thing is not GameObject one) continue;
            draws++;
            corners += one.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0);
        }
        cost = $"{draws} draws, {corners / 3000}k triangles at most";
        RenderTexture.active = null;
        view.targetTexture = null;
        target.Release();
        Object.DestroyImmediate(target);
        foreach (SkinnedMeshRenderer skin in living) skin.enabled = true;
        foreach (Object thing in stiff) Object.DestroyImmediate(thing);
        return image;
    }

    static void Glue(string name, List<Texture2D> shots)
    {
        const int Across = 3, Part = 2;
        int rows = (shots.Count + Across - 1) / Across, w = Wide / Part, h = High / Part;
        var sheet = new Texture2D(w * Across, h * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < shots.Count; i++)
        {
            Color[] from = shots[i].GetPixels();
            var to = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color sum = Color.clear;
                    for (int v = 0; v < Part; v++) for (int u = 0; u < Part; u++) sum += from[(y * Part + v) * Wide + x * Part + u];
                    to[y * w + x] = sum / (Part * Part);
                }
            sheet.SetPixels(i % Across * w, (rows - 1 - i / Across) * h, w, h, to);
            Object.DestroyImmediate(shots[i]);
        }
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
    }
}
