using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The wheel and its six acts in the scene Night: on the own body with the real key, and on the three others as if each played on another computer.
// bash AgentScripts/trial.sh Night TryEmotes TryEmotes.Run '[320]' 350. Output: Temp/Shots/emotes.txt, emotes_*.png (what the player sees) and emotes_front_*.png (from the front).
public static class TryEmotes
{
    const string Log = "Temp/Shots/emotes.txt", SaveKey = "Night kept", Backup = "Night kept before the emotes";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly Emote[] All = { Emote.Finger, Emote.Thanks, Emote.Dead, Emote.Mime, Emote.Fishing, Emote.Toilet };

    // The moments of a picture, in seconds.
    static float[] Moments(Emote what) => what switch
    {
        Emote.Finger => new[] { 0.9f, 2f },
        Emote.Thanks => new[] { 0.8f, 1.5f, 2.6f },
        Emote.Dead => new[] { 1.9f, 3f, 4.8f },
        Emote.Mime => new[] { 1.4f, 3.1f, 4f, 6.6f },
        Emote.Fishing => new[] { 1.4f, 3.3f, 4.6f, 5.9f },
        _ => new[] { 1.9f, 3.3f, 5.2f, 6.6f },
    };

    static NightHands hands;
    static Vector3 Spot => NightPorter.Now.transform.TransformPoint(new Vector3(0.3f, 0f, 3.4f));
    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, Hidden).GetValue(from);

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        hands = new NightHands("Temp/Shots/emotes_", seconds, Tell);
        try
        {
            await hands.Step("begin", Begin);
            await hands.Step("the wheel", Wheel);
            foreach (Emote what in All) await hands.Step($"{what} on the own body", () => Own(what));
            await hands.Step("walking away ends it", Walks);
            for (int body = 0; body < Crew.Most; body++)
            {
                int who = body;
                if (who != NightHands.Me) foreach (Emote what in All) await hands.Step($"{what} on {(Speaker)who}", () => Other(who, what));
            }
            await hands.Step("two who thank each other", Two);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "EMOTES OK" : $"EMOTES NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Begin()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        await hands.Wait(0.5f);
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        Stand();
        await hands.Wait(1f);
        return $"in the hall, room {NightHands.Here}";
    }

    static void Stand()
    {
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        House.Now.Bring(new RoomSpot(NightRing.Hall, hall.InverseTransformPoint(Spot), NightPorter.Now.transform.eulerAngles.y - hall.eulerAngles.y + 180f));
    }

    static EmoteWheel TheWheel => Of<EmoteWheel>(Emotes.Now, "wheel");
    static Vector2 WayOf(Emote what) => new Vector2(Mathf.Sin((int)what * Mathf.PI / 3f), Mathf.Cos((int)what * Mathf.PI / 3f));

    static async Task<string> Wheel()
    {
        await hands.Down(Do.Emote);
        await hands.Until("the wheel", () => TheWheel.IsOpen, 1f);
        hands.Shoot("wheel middle");
        await hands.Wait(0.2f);
        TheWheel.Turn(WayOf(Emote.Dead), Vector2.zero);
        await hands.Frame();
        hands.Shoot("wheel chosen");
        await hands.Wait(0.2f);
        TheWheel.Turn(Vector2.zero, Vector2.zero);
        await hands.Up();
        await hands.Wait(0.3f);
        hands.Must(!TheWheel.IsOpen, "the wheel is still there");
        hands.Must(Emotes.Now.Of(NightHands.Me) == Emote.None, "the middle played something");
        return "";
    }

    static async Task Choose(Emote what)
    {
        await hands.Down(Do.Emote);
        await hands.Until("the wheel", () => TheWheel.IsOpen, 1f);
        TheWheel.Turn(WayOf(what), Vector2.zero);
        await hands.Up();
        await hands.Until($"{what} to begin", () => Emotes.Now.Of(NightHands.Me) == what, 1f);
    }

    static async Task<string> Own(Emote what)
    {
        Stand();
        await hands.Wait(0.4f);
        await Choose(what);
        float began = Time.time, far = 0f;
        foreach (float moment in Moments(what))
        {
            while (Time.time - began < moment)
            {
                far = Mathf.Max(far, Crew.Now.View.transform.localPosition.magnitude);
                await hands.Frame();
            }
            hands.Shoot($"own {what} {moment:0.0}");
            await hands.Frame();
            if (what != Emote.Finger) Front(NightHands.Me, $"own_{what}_{moment:0.0}");
        }
        if (what == Emote.Thanks) await hands.Push(Do.Jump);
        await hands.Until($"{what} to end", () => Emotes.Now.Of(NightHands.Me) == Emote.None, 9f);
        await hands.Wait(1f);
        float left = Crew.Now.View.transform.localPosition.magnitude;
        hands.Must(left < 0.01f, $"the view is still {left:0.00} m from the eye");
        hands.Must(what == Emote.Finger ? far < 0.01f : far > 0.6f, $"the view went {far:0.00} m back");
        return $"the view went {far:0.0} m back";
    }

    static async Task<string> Walks()
    {
        Stand();
        await hands.Wait(0.4f);
        await Choose(Emote.Thanks);
        await hands.Wait(1f);
        await hands.Down(Do.Forward);
        await hands.Wait(0.7f);
        await hands.Up();
        hands.Must(Emotes.Now.Of(NightHands.Me) == Emote.None, "he still bounces");
        return "";
    }

    // As if the other one played on another computer.
    static void Hear(int body, Vector3 place, float turn)
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        if (!playing.Contains(body)) playing.Add(body);
        RoomSpot at = House.Now.SpotOf(place, turn);
        Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
    }

    static void Gone(int body)
    {
        Of<List<int>>(Crew.Now, "playing").Remove(body);
        Crew.Now.Bodies[body].gameObject.SetActive(false);
    }

    static void Judge(int body, Emote what) => typeof(Emotes).GetMethod("Judge", Hidden).Invoke(Emotes.Now, new object[] { new EmoteAsk { Which = (int)what }, body });

    static async Task Stay(int body, Vector3 place, float turn, float seconds)
    {
        for (float until = Time.time + seconds; Time.time < until;)
        {
            Hear(body, place, turn);
            await hands.Frame();
        }
    }

    static async Task<string> Other(int body, Emote what)
    {
        Stand();
        Vector3 before = NightHands.Mine.transform.position, way = NightHands.Mine.transform.forward, place = before + way * 2.6f;
        float turn = NightHands.Mine.transform.eulerAngles.y + 180f;
        await Stay(body, place, turn, 0.8f);
        Judge(body, what);
        await Stay(body, place, turn, 0.15f);
        hands.Must(Emotes.Now.Of(body) == what, "he does nothing");
        float began = Time.time - 0.15f;
        foreach (float moment in Moments(what))
        {
            await Stay(body, place, turn, moment - (Time.time - began));
            Front(body, $"{(Speaker)body}_{what}_{moment:0.0}");
        }
        if (what == Emote.Thanks) Judge(body, Emote.None);
        for (float until = Time.time + 9f; Emotes.Now.Of(body) != Emote.None && Time.time < until;) await Stay(body, place, turn, 0.1f);
        hands.Must(Emotes.Now.Of(body) == Emote.None, "it does not end");
        await Stay(body, place, turn, 0.5f);
        Gone(body);
        return "";
    }

    static async Task<string> Two()
    {
        int body = Enumerable.Range(0, Crew.Most).First(b => b != NightHands.Me);
        Stand();
        Vector3 place = NightHands.Mine.transform.position + NightHands.Mine.transform.forward * 1.6f;
        float turn = NightHands.Mine.transform.eulerAngles.y + 180f;
        await Stay(body, place, turn, 0.8f);
        Judge(body, Emote.Thanks);
        await Stay(body, place, turn, 1f);
        Judge(NightHands.Me, Emote.Thanks);
        await Stay(body, place, turn, 2.2f);
        hands.Must(Emotes.Now.Of(NightHands.Me) == Emote.Thanks && Emotes.Now.Of(body) == Emote.Thanks, "they do not both bounce");
        hands.Shoot("two");
        await Stay(body, place, turn, 0.2f);
        Judge(NightHands.Me, Emote.None);
        Gone(body);
        await hands.Wait(1f);
        return "";
    }

    static void Front(int body, string name)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        camera.CopyFrom(Crew.Now.View);
        (camera.enabled, camera.nearClipPlane, camera.fieldOfView) = (false, 0.03f, 50f);
        Transform who = Crew.Now.Bodies[body].transform;
        Vector3 middle = Bags.Now.WalkerOf(body).Body.position, to = new Vector3(middle.x, who.position.y + 0.8f, middle.z), from = to + who.forward * 2.7f + who.right * 1.1f + Vector3.up * 0.6f;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = from + Vector3.up * 0.5f;
        (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 9f, 3f);
        var target = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        File.WriteAllBytes($"Temp/Shots/emotes_front_{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(lamp.gameObject);
    }
}
