using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

// The models of tasks 13 to 24 against a plain light, and which of their places in the scene Night are free. unity command script run --file AgentScripts/ChoresBLook.cs --entry ChoresBLook.Models
public static class ChoresBLook
{
    static readonly (string name, float far, float high)[] All = { ("Chore shape", 2.6f, 1.1f), ("Chore arm", 0.9f, 0f), ("Chore plate", 0.55f, 0.02f), ("Chore place candle", 0.5f, 0.12f), ("Chore soup kettle", 1.6f, 0.35f), ("Chore candle stand", 1.9f, 0.7f), ("Chore push frame", 4.6f, 1.6f), ("Chore name card", 0.4f, 0.04f), ("Crown reflection", 0.3f, 0.04f), ("Chore patient bed", 1.9f, 0.7f), ("Chore rotten tooth", 0.07f, 0f), ("Chore pliers", 0.45f, 0.11f), ("Chore mouth cork", 0.09f, 0f), ("Chore face in the foam", 0.16f, 0f), ("Chore mixing table", 2.1f, 0.8f), ("Chore smell bottle", 0.35f, 0.07f), ("Chore smell card", 0.6f, 0f), ("Chore doll 0", 0.75f, 0f), ("Chore doll 1", 0.75f, 0f), ("Chore doll 2", 0.75f, 0f), ("Chore doll 3", 0.75f, 0f), ("Chore doll stool", 1.7f, 0.45f), ("Chore doll needle", 0.16f, 0.035f), ("Chore spirit table", 1.8f, 0.55f), ("Chore spirit glass", 0.25f, 0.04f), ("Chore spirit glow", 0.2f, 0f) };

    public static string Models()
    {
        var made = new List<GameObject>();
        var report = new List<string>();
        Vector3 origin = new Vector3(0f, 500f, 0f);
        var camera = new GameObject("Look").AddComponent<Camera>();
        made.Add(camera.gameObject);
        (camera.clearFlags, camera.backgroundColor, camera.fieldOfView, camera.nearClipPlane) = (CameraClearFlags.SolidColor, new Color(0.13f, 0.13f, 0.15f), 45f, 0.02f);
        foreach ((float turn, float power) in new[] { (35f, 1.5f), (-140f, 0.6f) })
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            (sun.type, sun.intensity, sun.transform.rotation) = (LightType.Directional, power, Quaternion.Euler(38f, turn, 0f));
            made.Add(sun.gameObject);
        }
        const int size = 480;
        var target = new RenderTexture(size, size, 24) { antiAliasing = 4 };
        camera.targetTexture = target;
        for (int page = 0; page * 3 < All.Length; page++)
        {
            var sheet = new Texture2D(size * 4, size * 3, TextureFormat.RGB24, false);
            for (int row = 0; row < 3 && page * 3 + row < All.Length; row++)
            {
                (string name, float far, float high) = All[page * 3 + row];
                Transform thing = CastleSetup.Put(name, null);
                thing.position = origin;
                report.Add($"{name}: {thing.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3)}");
                float[] turns = { 25f, 115f, 205f, 295f };
                for (int k = 0; k < 4; k++)
                {
                    Vector3 middle = origin + Vector3.up * high;
                    camera.transform.position = middle + Quaternion.Euler(k == 1 ? 40f : 14f, turns[k], 0f) * Vector3.back * far;
                    camera.transform.LookAt(middle);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, size, size), k * size, (2 - row) * size);
                }
                UnityEngine.Object.DestroyImmediate(thing.gameObject);
            }
            sheet.Apply();
            System.IO.Directory.CreateDirectory("Temp/Shots");
            System.IO.File.WriteAllBytes($"Temp/Shots/choresb_models_{page}.png", sheet.EncodeToPNG());
        }
        RenderTexture.active = null;
        foreach (GameObject one in made) UnityEngine.Object.DestroyImmediate(one);
        return string.Join("\n", report);
    }

    // In the open scene Night: what stands in the way at every place the tasks need.
    public static string Free()
    {
        Physics.SyncTransforms();
        var house = UnityEngine.Object.FindAnyObjectByType<House>();
        var report = new List<string>();
        void Look(Room room, string what, Vector3 at, float round, float high, Component own)
        {
            Vector3 foot = room.transform.TransformPoint(at);
            string[] hit = Physics.OverlapCapsule(foot + Vector3.up * (round + 0.06f), foot + Vector3.up * (high - round), round, ~0, QueryTriggerInteraction.Ignore).Where(c => own == null || !c.transform.IsChildOf(own.transform)).Select(c => c.name).Distinct().ToArray();
            string loot = string.Join(", ", room.GetComponentsInChildren<Stash>(true).Where(s => (Flat(room.transform.InverseTransformPoint(s.transform.position)) - Flat(at)).magnitude < round + 0.25f).Select(s => "loot " + s.name));
            string hide = string.Join(", ", room.GetComponentsInChildren<HidePlace>(true).Where(s => (Flat(room.transform.InverseTransformPoint(s.transform.position)) - Flat(at)).magnitude < round + 0.6f).Select(s => "hide " + s.name));
            bool hasFloor = Physics.Raycast(foot + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 1f, ~0, QueryTriggerInteraction.Ignore);
            report.Add($"{room.Name} {what} {at:0.00}: {(hit.Length == 0 ? "free" : string.Join(", ", hit))} {loot} {hide} floor {(hasFloor ? $"{floor.point.y - foot.y:0.00}" : "none")}");
        }
        foreach (Chore chore in UnityEngine.Object.FindObjectsByType<Chore>(FindObjectsInactive.Include)) if (chore.Room is 2 or 4 or >= 10)
            Look(house.Rooms[chore.Room], "drop " + chore.Words, house.Rooms[chore.Room].transform.InverseTransformPoint(chore.Drop.position), 0.7f, 1.5f, null);
        var kettle = UnityEngine.Object.FindAnyObjectByType<SoupKettle>(FindObjectsInactive.Include);
        Vector3[] way = kettle.Way;
        for (int i = 0; i < way.Length - 2; i++)
            for (float t = 0f; t < 1f; t += 0.25f) Look(kettle.Room, $"kettle {i}", Vector3.Lerp(way[i], way[i + 1], t), 0.95f, 2f, kettle);
        var candles = UnityEngine.Object.FindAnyObjectByType<WindCandles>(FindObjectsInactive.Include);
        foreach (Transform wick in candles.Wicks) Look(candles.Room, "candle", candles.Room.transform.InverseTransformPoint(wick.position - Vector3.up * 1.262f), 0.2f, 1.4f, candles);
        var push = UnityEngine.Object.FindAnyObjectByType<PushWalls>(FindObjectsInactive.Include);
        foreach (Transform rib in push.Ribs)
            foreach (float z in new[] { -0.5f, 0f, 0.5f }) Look(push.Room, rib.name, push.Room.transform.InverseTransformPoint(rib.position) + Vector3.forward * z, 0.15f, 3f, push);
        void Stands(Room room, params Transform[] stands) { foreach (Transform stand in stands) Look(room, stand.name, room.transform.InverseTransformPoint(stand.position), 0.3f, 1.8f, null); }
        // Of these the whole thing too: they stand where nothing stood before.
        var tooth = UnityEngine.Object.FindAnyObjectByType<ToothPull>(FindObjectsInactive.Include);
        Stands(tooth.Room, tooth.StandAt);
        foreach (float z in new[] { -0.7f, 0f, 0.7f }) Look(tooth.Room, "bed of the patient", tooth.Room.transform.InverseTransformPoint(tooth.transform.TransformPoint(0f, 0f, z)), 0.36f, 1.2f, tooth);
        var doll = UnityEngine.Object.FindAnyObjectByType<DollChore>(FindObjectsInactive.Include);
        Stands(doll.Room, doll.StandAt);
        Look(doll.Room, "doll", doll.transform.localPosition, 0.3f, 1.2f, doll);
        var spirit = UnityEngine.Object.FindAnyObjectByType<SpiritBoard>(FindObjectsInactive.Include);
        Stands(spirit.Room, spirit.StandAt);
        Look(spirit.Room, "spirit table", spirit.transform.localPosition, 0.55f, 1.2f, spirit);
        return string.Join("\n", report);
    }

    static Vector2 Flat(Vector3 at) => new Vector2(at.x, at.z);
}
