using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pictures of the lord without playing, far below everything. script run --file AgentScripts/SeeLord.cs --entry SeeLord.Turnaround (or Faces, Poses)
public static class SeeLord
{
    static readonly Vector3 Place = new Vector3(0f, -700f, 0f);
    static Lord lord;
    static Camera view;
    static GameObject all;
    static int made;

    static void Begin()
    {
        Directory.CreateDirectory("Temp/Shots");
        all = new GameObject("See lord");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/The Lord.prefab");
        lord = Object.Instantiate(prefab, all.transform).GetComponent<Lord>();
        lord.IsLit = true;
        lord.SendMessage("Awake");
        view = new GameObject("View").AddComponent<Camera>();
        view.transform.SetParent(all.transform);
        (view.clearFlags, view.backgroundColor, view.nearClipPlane, view.farClipPlane) = (CameraClearFlags.SolidColor, new Color(0.035f, 0.035f, 0.045f), 0.05f, 40f);
        view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.SetParent(all.transform);
        (floor.transform.position, floor.transform.localScale) = (Place + Vector3.down * 0.05f, new Vector3(12f, 0.1f, 12f));
        floor.GetComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        Physics.SyncTransforms();
        made = 0;
    }

    static void Shoot(string name, Vector3 from, Vector3 at, float wide, int w = 700, int h = 900)
    {
        var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        view.transform.position = Place + from;
        view.transform.LookAt(Place + at);
        (view.fieldOfView, view.targetTexture) = (wide, target);
        Vector3 chest = lord.Bones.Chest.position, way = Vector3.ProjectOnPlane(view.transform.position - chest, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, way);
        (lord.Sheen.transform.position, lord.Sheen.intensity) = (chest + way * 1.9f + aside * 1.4f + Vector3.up * 0.9f, 4.5f);
        (lord.Rim.transform.position, lord.Rim.intensity) = (chest - way * 1.5f - aside * 1.2f + Vector3.up * 0.9f, 8f);
        view.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        File.WriteAllBytes($"Temp/Shots/{name}_{made++:00}.png", picture.EncodeToPNG());
        RenderTexture.active = null;
        view.targetTexture = null;
        Object.DestroyImmediate(picture);
        target.Release();
    }

    static void Show(LordStance s) => lord.Show(s, Place, 0f, 0f);
    static LordStance Stand => LordPoses.Of(LordPose.Stand, 0f, 0f, 0f, 0f, 0.4f);

    public static string Turnaround()
    {
        Begin();
        try
        {
            Show(Stand);
            for (int i = 0; i < 4; i++) Shoot("lordturn", Quaternion.Euler(0f, 25f + i * 90f, 0f) * new Vector3(0f, 1.8f, 5f), new Vector3(0f, 1.65f, 0f), 42f);
        }
        finally { Object.DestroyImmediate(all); }
        return "4";
    }

    public static string Faces()
    {
        Begin();
        try
        {
            LordStance s = Stand;
            s.Tilt = 0f;
            void Take(LordStance one)
            {
                Show(one);
                Vector3 head = lord.Bones.Head.position - Place + Vector3.up * 0.18f;
                Shoot("lordface", head + new Vector3(0.35f, 0.05f, 1.35f), head, 40f, 800, 800);
            }
            Take(s);
            LordStance beg = s;
            beg.Beg = 1f;
            Take(beg);
            LordStance jaw = s;
            jaw.Jaw = 0.9f;
            Take(jaw);
            foreach (float open in new[] { 0.15f, 0.5f, 1f })
            {
                LordStance one = s;
                (one.Split, one.Ribs, one.Jaw) = (open, open, open);
                Take(one);
            }
            Vector3 h = lord.Bones.Chest.position - Place + Vector3.up * 0.2f;
            Shoot("lordface", h + new Vector3(0.3f, 0.1f, 1.6f), h, 40f, 800, 800);
            Shoot("lordface", h + new Vector3(1.5f, 0.6f, 0.3f), h + Vector3.up * 0.6f, 44f, 800, 800);
        }
        finally { Object.DestroyImmediate(all); }
        return "8";
    }

    public static string Poses()
    {
        Begin();
        try
        {
            void Take(LordPose pose, float since, float wave = 0f, float moves = 0f, float runs = 0f)
            {
                Show(LordPoses.Of(pose, since, wave, moves, runs, 0.4f + since));
                Shoot("lordpose", new Vector3(3.2f, 1.7f, 4.4f), new Vector3(0f, 1.55f, 0.3f), 44f, 600, 700);
            }
            Take(LordPose.Stand, 0f);
            Take(LordPose.Walk, 0f, 0.25f, 1f);
            Take(LordPose.Run, 0f, 0.25f, 1f, 1f);
            Take(LordPose.Run, 0f, 0.75f, 1f, 1f);
            Take(LordPose.Reach, 1f);
            Take(LordPose.Grab, 0.12f);
            Take(LordPose.Grab, 0.4f);
            Take(LordPose.Grab, 1.2f);
            Take(LordPose.Tear, 0.8f);
            Take(LordPose.Tear, 1.4f);
            Take(LordPose.Roar, 0.4f);
            Take(LordPose.Roar, 1f);
            Take(LordPose.Throw, 0.36f);
            Take(LordPose.Throw, 0.6f);
            Take(LordPose.CarryBomb, 0.5f, 0.25f, 1f);
            Take(LordPose.Tugged, 0.5f);
        }
        finally { Object.DestroyImmediate(all); }
        return "16";
    }
}
