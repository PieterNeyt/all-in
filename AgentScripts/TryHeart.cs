using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Heart, breath and his steps, as they are for whoever is afraid. Every line is what is really played.
// Alone: trial.sh Night TryHeart TryHeart.Alone "[]" 200. Together, without a build: heart-two.sh, a host and a guest in two Editors; he only comes near the guest.
public static class TryHeart
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
    static List<string> log;
    static string file;
    static HeartAndBreath body;
    static void Say(string line) { log.Add(line); File.WriteAllLines(file, log); }
    static async Task Until(string what, Func<bool> isSo, float seconds) { for (float end = Time.realtimeSinceStartup + seconds; !isSo();) { if (Time.realtimeSinceStartup > end) throw new Exception($"waited in vain for {what}: scene {SceneManager.GetActiveScene().name}, passage shut {Passage.IsShut}, under way {Passage.IsUnderWay}, together {Session.IsTogether}, {NetPlayer.Everybody.Count} on the network, in {Crew.Now?.IsIn}, playing {Crew.Now?.Playing.Count}, phase {Night.Now?.State?.Phase}"); await Awaitable.NextFrameAsync(); } }
    static async Task Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) await Awaitable.NextFrameAsync(); }
    static T Of<T>(object thing, string name) => (T)thing.GetType().GetField(name, Hidden).GetValue(thing);
    static AudioSource Heart => Of<AudioSource>(body, "heart");
    static AudioSource Breath => Of<AudioSource>(Mixer.Here, "breath");

    static void Begin(string name)
    {
        Directory.CreateDirectory("Temp/Shots");
        (log, file) = (new List<string>(), $"Temp/Shots/heart_{name}.txt");
        Say($"{name}, body {(Session.IsTogether ? NetPlayer.Mine.Who.ToString() : "alone")}, decides {Session.Decides}");
    }

    static async Task ToTheNight()
    {
        await Until("the night", () => Crew.Now != null && House.Now != null && Night.Now != null && Shop.Now != null && Crew.Now.IsIn && !Passage.IsShut, 60f);
        if (Session.Decides)
        {
            await Wait(2f);
            Night.Now.State.HasKey = true;
            House.Now.Open(Night.Now.Bedroom, Night.Now.DoorOut, true);
        }
        await Until("the clock to run", () => Night.Now.State.Phase == NightPhase.Out, 40f);
        body = Object.FindAnyObjectByType<HeartAndBreath>();
        await Wait(1f);
    }

    // The end of the hall that leaves the most metres in front of him.
    static RoomSpot South()
    {
        for (float z = -30f; z < 30f; z += 0.5f) if (House.Now.Ground(NightRing.Hall).Stands(new Vector3(0f, 0f, z), 0.35f, out Vector3 floor) && Mathf.Abs(floor.y) < 1f) { Say($"he stands at {floor}"); return new RoomSpot(NightRing.Hall, floor); }
        throw new Exception("no floor in the hall");
    }

    static RoomSpot Free(Vector3 near)
    {
        for (float far = 0f; far < 5f; far += 0.25f) for (int i = 0; i < 16; i++) if (House.Now.Ground(NightRing.Hall).Stands(near + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far, 0.35f, out Vector3 floor)) return new RoomSpot(NightRing.Hall, floor);
        throw new Exception($"no floor at {near}");
    }

    // ---- Where it is decided: he lies still at so many metres, and then he walks

    static async Task Drive(int whom)
    {
        var rules = Of<HunterRules>(Hunter.Now, "rules");
        foreach (float far in new[] { 16f, 11f, 8f, 5f, 2.5f })
        {
            Say($"he goes to {far} m");
            RoomSpot to = Free(Crew.Now.At(whom).At + Vector3.forward * far);
            rules.Daze(60f);
            (Hunter.Now.State.Mood, Hunter.Now.State.Prey, Hunter.Now.State.Chased, Hunter.Now.State.At) = (HunterMood.Wanders, -1, -1, to);
            await Wait(6f);
        }
    }

    static async Task Walks(int whom)
    {
        var rules = Of<HunterRules>(Hunter.Now, "rules");
        Hunter.Now.State.At = Free(Crew.Now.At(whom).At + Vector3.forward * 14f);
        rules.Daze(0f);
        rules.Lure(Free(Crew.Now.At(whom).At + Vector3.forward * 4f), 9f);
        await Wait(9f);
        rules.Daze(60f);
    }

    // ---- What whoever plays here hears

    static async Task Listen(string name, float seconds, Dictionary<string, int> steps, bool isAfraid)
    {
        var playing = new HashSet<(AudioSource, AudioClip)>(); int beats = body.Beats; float since = Time.time; float next = Time.time + 2f;
        bool wasShot = false;
        while (Time.time < since + seconds)
        {
            await Awaitable.NextFrameAsync();
            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>())
            {
                if (source.clip == null) continue;
                var key = (source, source.clip);
                if (!source.isPlaying) playing.Remove(key);
                else if (playing.Add(key) && source.clip.name.Contains(" step")) steps[Mixer.Group(source.clip.name)] = steps.GetValueOrDefault(Mixer.Group(source.clip.name)) + 1;
            }
            if (isAfraid && body.Near > 0.9f && !wasShot && Of<float>(body, "since") < 0.03f) { ScreenCapture.CaptureScreenshot($"Temp/Shots/heart_{name}_beat.png"); wasShot = true; }
            if (Time.time < next) continue;
            bool isHeard = House.Now.Hear(Hunter.Now.Where, out Vector3 from, out float length, out _);
            Say($"{Time.time - since,5:0} s | {(isHeard ? length + Vector3.Distance(from, Crew.Now.View.transform.position) : -1f),5:0.0} m | near {body.Near:0.00} | {(body.Beats - beats) * 30,3} beats a minute, volume {Heart.volume:0.00} | breath {Breath.volume:0.00}, pace {Breath.pitch:0.00} | edge {Object.FindObjectsByType<UnityEngine.Rendering.Volume>().First(v => v.gameObject == body.gameObject).weight:0.00}{(Hunter.Now.IsHidden(Crew.Now.Me) ? " | hidden" : "")}");
            (beats, next) = (body.Beats, next + 2f);
        }
    }

    public static async Task<string> Alone()
    {
        Begin("alone");
        try
        {
            await ToTheNight();
            House.Now.Bring(South());
            await Wait(0.5f);
            var steps = new Dictionary<string, int>();
            Task drive = Drive(Crew.Now.Me);
            await Listen("alone", 30f, steps, true); await drive;
            await Until("a beat", () => Of<float>(body, "since") < 0.02f, 3f); ScreenCapture.CaptureScreenshot("Temp/Shots/heart_alone_beat.png"); await Until("the end of it", () => Of<float>(body, "since") > 0.36f, 3f); ScreenCapture.CaptureScreenshot("Temp/Shots/heart_alone_later.png"); await Awaitable.NextFrameAsync();
            Setting slider = Settings.BodySounds; int was = slider.Value; bool wasKept = PlayerPrefs.HasKey("Setting " + slider.Name);
            slider.Value = 0; Say("the slider at 0"); await Listen("alone", 3f, steps, false);
            slider.Value = was; if (!wasKept) PlayerPrefs.DeleteKey("Setting " + slider.Name);
            HidePlace place = Object.FindObjectsByType<HidePlace>(FindObjectsInactive.Include).First(p => p.Kind == HideKind.Cupboard && p.GetComponentInParent<Room>(true) == House.Now.Rooms.First(r => r != null && r.GetComponentsInChildren<HidePlace>(true).Any(h => h.Kind == HideKind.Cupboard)));
            int room = Array.IndexOf(House.Now.Rooms, place.GetComponentInParent<Room>(true));
            House.Now.Bring(new RoomSpot(room, House.Now.Rooms[room].transform.InverseTransformPoint(place.transform.TransformPoint(0f, 0f, 0.9f))));
            await Wait(0.5f); Hunter.Now.State.At = Crew.Now.At(Crew.Now.Me); await Wait(2f); Say("beside him in " + House.Now.Rooms[room].Name); await Listen("alone", 3f, steps, false);
            Hunter.Now.Hide(place); await Wait(0.6f); await Listen("alone", 5f, steps, false);
            Hunter.Now.ComeOut(); await Wait(1f);
            Night.Now.State.Left = Night.Length * 0.1f;
            foreach (string name in new[] { "Library", "BathHouse", "Dining hall", "Crypt", "Chair room" })
            {
                int there = Array.FindIndex(House.Now.Rooms, r => r != null && r.Name.Replace(" ", "") == name.Replace(" ", "")); if (there < 0) { Say("no room " + name); continue; }
                RoomSpot At(float far) { for (int i = 0; i < 400; i++) if (House.Now.Ground(there).Stands(Quaternion.Euler(0f, i * 41f, 0f) * Vector3.forward * (far + i * 0.01f), 0.35f, out Vector3 floor)) return new RoomSpot(there, floor); throw new Exception("no floor in " + name); }
                House.Now.Bring(At(3f)); await Wait(0.5f);
                var rules = Of<HunterRules>(Hunter.Now, "rules"); rules.Daze(0f); Hunter.Now.State.At = At(1f); var before = new Dictionary<string, int>(steps);
                rules.Lure(At(4f), 6f); await Listen("alone", 5f, steps, false); rules.Daze(60f);
                Say($"steps in {name}: " + string.Join(", ", steps.Where(s => s.Value > before.GetValueOrDefault(s.Key)).Select(s => $"{s.Key} {s.Value - before.GetValueOrDefault(s.Key)}")));
            }
            typeof(SettingsPage).GetField("tab", Hidden).SetValue(null, 3); SettingsPage.Open(() => { }); await Wait(1f); ScreenCapture.CaptureScreenshot("Temp/Shots/heart_alone_settings.png"); await Wait(0.5f);
            Say("DONE");
        }
        catch (Exception e) { Say("STOPPED " + e); }
        return "\n" + string.Join("\n", log);
    }

    public static async Task<string> Together(bool isHost)
    {
        Begin(isHost ? "host" : "guest");
        try
        {
            await Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 60f); await Wait(1f);
            var menu = Object.FindAnyObjectByType<Menu>(); typeof(Menu).GetMethod("Use", Hidden).Invoke(menu, new object[] { menu.Planks.First(p => p.What == Choice.Friend) });
            Session session = Session.Open(); 
            // Two Editors that load a scene stand still for longer than the game ever does.
            Object.FindAnyObjectByType<Unity.Netcode.Transports.UTP.UnityTransport>().DisconnectTimeoutMS = 180000;
            if (isHost) session.Host(false); else session.Join("127.0.0.1");
            await Until("the network", () => session.Problem != "" || session.IsOn && NetPlayer.Mine != null && NetWorld.Now != null, 60f); if (session.Problem != "") throw new Exception(session.Problem);
            Say("on the network"); await Until("the other one", () => NetPlayer.Everybody.Count == 2, 100f); await Wait(1f);
            if (isHost)
            {
                NightSave.Choose(false); NetWorld.Now.StartRpc();
                Intro film = null; await Until("the film", () => (film = Object.FindAnyObjectByType<Intro>()) != null && !Passage.IsShut, 100f); film.Skip(); Say("film skipped");
            }
            await Until("both to be in", () => SceneManager.GetActiveScene().name == NightSave.Scene && Crew.Now != null && Crew.Now.IsIn && !Passage.IsShut && Crew.Now.Playing.Count == 2, 120f);
            int guest = isHost ? (int)NetPlayer.Everybody.First(p => p != NetPlayer.Mine).Who : (int)NetPlayer.Mine.Who;
            await ToTheNight();
            Say($"I am body {Crew.Now.Me}, the guest is {guest}, decides {Session.Decides}");
            if (!isHost) House.Now.Bring(South());
            var steps = new Dictionary<string, int>();
            if (isHost)
            {
                await Until("the guest in the hall", () => Crew.Now.At(guest).Room == NightRing.Hall, 20f);
                House.Now.Bring(new RoomSpot(Night.Now.Bedroom, House.Now.Ground(Night.Now.Bedroom).Ports[Night.Now.DoorOut] - House.Now.Ground(Night.Now.Bedroom).PortsOut[Night.Now.DoorOut] * 3f)); await Wait(1f);
                Task drive = Drive(guest); await Listen("host", 30f, steps, false); await drive; Task walks = Walks(guest); await Listen("host", 9f, steps, false); await walks;
            }
            else await Listen("guest", 42f, steps, true);
            Say("steps heard: " + string.Join(", ", steps.Select(s => $"{s.Key} {s.Value}"))); Say("DONE"); await Wait(4f);
        }
        catch (Exception e) { Say("STOPPED " + e); }
        return "\n" + string.Join("\n", log);
    }
}
