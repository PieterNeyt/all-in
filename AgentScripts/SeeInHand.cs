using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Every new piece of loot in a hand: through the own eyes, and as somebody else sees it. In Play Mode with Night open, on a copy high above the castle. Pictures Temp/Shots/hand/*.png
public static class SeeInHand
{
    static readonly Vector3 Place = new Vector3(0f, 300f, 0f);

    public static async Task<string> Run(int from, int to)
    {
        for (float until = Time.realtimeSinceStartup + 60f; !NightHands.IsPlaying;)
        {
            if (Time.realtimeSinceStartup > until) throw new TimeoutException("The game did not begin in 60 s.");
            await Task.Yield();
        }
        Directory.CreateDirectory("Temp/Shots/hand");
        Player player = Crew.Now.Bodies[1];
        Physique physique = Physique.Of(player.Who);
        Walker body = Object.Instantiate(player.GetComponentInChildren<Walker>(true).gameObject, Place, Quaternion.identity).GetComponent<Walker>();
        body.gameObject.SetActive(true);
        Vector3 eye = Place + Vector3.up * physique.Eye;
        var said = new List<string>();
        for (int good = from; good <= to; good++)
        {
            Good what = (Good)good;
            LootThing thing = LootThing.Make(Bags.Now.ModelOf(what, 0), -1, what);
            Stand(body, what);
            Grips.Hold(body, thing.transform, what, eye, Quaternion.identity, Quaternion.identity);
            Shoot(eye, Quaternion.Euler(12f, 0f, 0f), 60f, what + "_own");
            Stand(body, what);
            Grips.Carry(body, thing.transform, what, physique.Radius, 0f, Quaternion.identity, Quaternion.identity);
            Vector3 hand = body.Arms[1].End.position, there = hand + new Vector3(0.45f, 0.25f, 0.75f);
            Shoot(there, Quaternion.LookRotation(hand + Vector3.up * 0.06f - there), 45f, what + "_seen");
            said.Add(what.ToString());
            Object.DestroyImmediate(thing.gameObject);
        }
        Object.DestroyImmediate(body.gameObject);
        return string.Join(" ", said);
    }

    static void Stand(Walker body, Good what)
    {
        Vector3 place = Place - Vector3.forward * 0.16f;
        body.Stand(place, Quaternion.identity, place + Vector3.right * body.Apart(0), place + Vector3.right * body.Apart(1), Quaternion.Euler(4f, 0f, 0f), 0f);
        body.Head.rotation = Quaternion.identity;
        for (int i = 0; i < 2; i++)
        {
            body.Hand(i, body.Hanging(i));
            body.Open(i);
        }
        Stance.Shut(body, 1, Grips.IsClosed(what));
    }

    static void Shoot(Vector3 from, Quaternion turn, float wide, string name)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane, camera.clearFlags, camera.backgroundColor) = (wide, 0.02f, 20f, CameraClearFlags.SolidColor, new Color(0.2f, 0.21f, 0.23f));
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        camera.transform.SetPositionAndRotation(from, turn);
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = from + Vector3.up * 0.3f + turn * Vector3.left * 0.3f;
        (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 8f, 2f);
        var target = new RenderTexture(480, 400, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(480, 400, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 480, 400), 0, 0);
        File.WriteAllBytes($"Temp/Shots/hand/{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(lamp.gameObject);
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(target);
    }
}
