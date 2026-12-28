using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Looks at one act at any second, from the eyes of whoever ate, in a dark room and without Play Mode.
public static class TripShow
{
    const int Wide = 960, High = 540;
    const float Tall = 1.4f;
    static Player you;

    // Moments: "0.5 2 3.5". Look: how far up at each moment, "0 10 20", or "him" to follow the paper with the eyes, or nothing to look straight on. Heads: how far you have turned aside before each moment. Friends: who really stands there, "Bro 10 2.4 Nerd -47 3": degrees aside and metres.
    public static string Sheet<T>(string name, string room, Vector3 eye, float turn, float length, string moments, string look = "", float fov = 65f, string friends = "", uint seed = 2, string heads = "", bool isCost = false) where T : TripAct
    {
        Object castle = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{room}.prefab");
        var stage = (GameObject)Object.Instantiate(castle);
        // The studio may have a scene open that has lamps of its own.
        List<GameObject> others = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(o => o != stage && o.activeSelf).ToList();
        others.ForEach(o => o.SetActive(false));
        Physics.SyncTransforms();
        float[] all = Numbers(moments), up = look == "him" ? Array.Empty<float>() : Numbers(look);
        var sheet = new Texture2D(Wide * 2, High * ((all.Length + 1) / 2), TextureFormat.RGB24, false);
        var made = new List<Object> { stage };
        string told = "";
        try
        {
            if (TripThings.Now == null || TripThings.Now.Tiny.Length != 4) StandIns(made);
            var trip = new GameObject("Trip").AddComponent<Tripping>();
            made.Add(trip.gameObject);
            var act = trip.gameObject.AddComponent<T>();
            trip.Parts = Array.Empty<Tripping.Part>();
            trip.Begin(seed);
            you = new GameObject("You").AddComponent<Player>();
            made.Add(you.gameObject);
            you.transform.SetPositionAndRotation(eye + Vector3.down * Tall, Quaternion.Euler(0f, turn, 0f));
            Camera first = Eye(made, eye, 0f, fov);
            trip.View = first;
            string[] real = friends.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < real.Length; i += 3)
            {
                float[] at = Numbers(real[i + 1] + " " + real[i + 2]);
                trip.Friends.Add(Friend(made, Enum.Parse<Speaker>(real[i]), eye + Quaternion.Euler(0f, turn + at[0], 0f) * new Vector3(0f, -Tall, at[1]), turn + at[0] + 160f));
            }
            Physics.SyncTransforms();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            typeof(T).GetMethod("Prepare").Invoke(act, null);
            told += $"\n{name}: Prepare {clock.Elapsed.TotalMilliseconds:0} ms, ";
            clock.Restart();
            act.Begin(trip);
            told += $"Begin {clock.Elapsed.TotalMilliseconds:0} ms, ";
            clock.Restart();
            act.Show(trip, 0f, length);
            told += $"first Show {clock.Elapsed.TotalMilliseconds:0} ms. ";
            float gone = 0f, nearest = 99f;
            int step = 0;
            for (int i = 0; i < all.Length; i++)
            {
                // A camera for every moment: what was drawn for another one is not in its picture.
                trip.View = first;
                if (heads != "") you.transform.rotation = Quaternion.Euler(0f, turn + Numbers(heads)[i], 0f);
                for (; gone < all[i]; gone += 1f / 30f)
                {
                    act.Show(trip, gone, length);
                    if (++step % 6 != 0 || gone < 3f || gone > 7.6f) continue;
                    foreach (MeshRenderer balloon in act.GetComponentsInChildren<MeshRenderer>())
                        if (balloon.enabled && balloon.name == "Trip balloon") foreach (Vector3 point in balloon.GetComponent<MeshFilter>().sharedMesh.vertices) nearest = Mathf.Min(nearest, Vector3.Distance(balloon.transform.TransformPoint(point), first.transform.position));
                }
                trip.View = Eye(made, eye, up.Length > 0 ? up[i] : 0f, fov);
                trip.Look = default;
                act.Show(trip, all[i], length);
                foreach (TripFriend friend in trip.Friends) if (friend.Root.GetComponentsInChildren<Renderer>().Any(r => r.enabled)) told += $"{all[i]}: {friend.Who} himself is seen too. ";
                GameObject paper = GameObject.Find("Trip paper");
                if (look == "him" && paper != null) trip.View.transform.rotation = Quaternion.LookRotation(paper.transform.position - trip.View.transform.position);
                Take(trip.View, sheet, i, all.Length);
            }
            told += $"Nearest balloon {nearest:0.00} m. ";
            if (isCost) told += Cost(act, trip, length);
            act.End(trip);
            foreach (TripFriend friend in trip.Friends) told += $"back again: {friend.Root.GetComponentsInChildren<Renderer>(true).Count(r => r.enabled)} of {TripSkins.Now.Friends[(int)friend.Who].GetComponentsInChildren<Renderer>(true).Count(r => r.enabled)} ";
        }
        finally
        {
            foreach (Object thing in made) Object.DestroyImmediate(thing);
            others.ForEach(o => o.SetActive(true));
        }
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/friends2_{name}.png", sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
        return told;
    }

    // The whole act at 60 frames a second, three times: only the last one counts, because the first compiles.
    static string Cost(TripAct act, Tripping trip, float length)
    {
        var took = new List<double>();
        long before = 0;
        for (int round = 0; round < 3; round++)
        {
            took.Clear();
            before = GC.GetAllocatedBytesForCurrentThread();
            for (float at = 0f; at < length * 0.94f; at += 1f / 60f)
            {
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                act.Show(trip, at, length);
                took.Add((System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            }
        }
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        int worst = took.IndexOf(took.Max());
        return $"\nCOST {act.GetType().Name}: middle {took.OrderBy(m => m).ElementAt(took.Count / 2):0.00} mean {took.Average():0.00} worst {took.Max():0.00} ms at {worst / 60f:0.0}, over 1.5: {took.Count(m => m > 1.5)} of {took.Count}, {made} bytes\n";
    }

    static float[] Numbers(string row) => row.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    static Camera Eye(List<Object> made, Vector3 at, float up, float fov)
    {
        var camera = new GameObject("Eye").AddComponent<Camera>();
        made.Add(camera.gameObject);
        (camera.enabled, camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (false, fov, 0.03f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetParent(you.transform, false);
        camera.transform.position = at;
        camera.transform.localRotation = Quaternion.Euler(-up, 0f, 0f);
        return camera;
    }

    static TripFriend Friend(List<Object> made, Speaker who, Vector3 at, float turn)
    {
        GameObject body = Object.Instantiate(TripSkins.Now.Friends[(int)who], at, Quaternion.Euler(0f, turn, 0f));
        made.Add(body);
        Transform Named(string name) => Array.Find(body.GetComponentsInChildren<Transform>(), t => t.name == name);
        return new TripFriend { Who = who, Root = body.transform, Body = Named("Body"), Head = Named("Head"), Voice = () => 0f };
    }

    // Skins with bones only move once a frame, so for a picture they are worked out here.
    static void Take(Camera camera, Texture2D sheet, int i, int many)
    {
        var baked = new List<Object>();
        SkinnedMeshRenderer[] skins = Object.FindObjectsByType<SkinnedMeshRenderer>().Where(s => s.enabled).ToArray();
        foreach (SkinnedMeshRenderer skin in skins)
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var copy = new GameObject("Baked");
            copy.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            copy.transform.localScale = skin.transform.lossyScale;
            copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = copy.AddComponent<MeshRenderer>();
            (renderer.sharedMaterial, renderer.shadowCastingMode) = (skin.sharedMaterial, skin.shadowCastingMode);
            baked.Add(copy);
            baked.Add(mesh);
            skin.enabled = false;
        }
        var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        sheet.ReadPixels(new Rect(0, 0, Wide, High), i % 2 * Wide, sheet.height - (i / 2 + 1) * High);
        RenderTexture.active = null;
        camera.targetTexture = null;
        foreach (Object thing in baked) Object.DestroyImmediate(thing);
        foreach (SkinnedMeshRenderer skin in skins) skin.enabled = true;
        target.Release();
        Object.DestroyImmediate(target);
    }

    // Until the part nursery is in: the simplest shape of every friend in one mesh, only in memory.
    static void StandIns(List<Object> made)
    {
        var things = ScriptableObject.CreateInstance<TripThings>();
        made.Add(things);
        things.Clay = TripSkins.Now.Clay;
        things.Tiny = new Mesh[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject friend = Object.Instantiate(TripSkins.Now.Friends[i]);
            var all = new Snips();
            foreach (MeshFilter part in friend.GetComponentsInChildren<MeshFilter>()) all.Add(part.sharedMesh, 7, friend.transform.worldToLocalMatrix * part.transform.localToWorldMatrix);
            made.Add(things.Tiny[i] = new Mesh { name = "Tiny " + i });
            all.Into(things.Tiny[i]);
            Object.DestroyImmediate(friend);
        }
        (things.Dolls, things.Heads) = (things.Tiny, things.Tiny);
        typeof(TripThings).GetField("now", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, things);
    }
}
