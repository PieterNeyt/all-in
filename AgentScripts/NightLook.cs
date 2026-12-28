using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Goes through the scene Night with the camera of the game, takes pictures and measures how dark they are and what they cost. AgentScripts/night-look.sh runs it.
public static class NightLook
{
    const string Folder = "Temp/Shots/", Log = Folder + "look.txt", Sheets = Folder + "look_sheets.txt";
    const int Wide = 1600, High = 900, Timed = 20, Rate = 60, DemonRoom = 2;
    const float Eyes = 1.6f, Around = 0.35f, FromDoor = 1.4f, FromHim = 3f, ScareFrom = 1.2f, ScareDanger = 0.5f;
    // Lamps die in 0.6 s, and a shadow goes over to another lamp in a second.
    const float Settles = 1.8f, Changes = 3f;
    // Black is what no screen shows. In parts of 255.
    const int Black = 5, White = 250;
    // Milliseconds, and what LampShadows allows.
    const float Slow = 16.7f;
    const int MostShadows = 3;

    // Everything but the mirrored bedroom: that one is only there on the last day.
    static readonly int[] Rooms = Enumerable.Range(0, NightRing.Most).Where(r => r != NightRing.Mirror).ToArray();

    // In percent of white, as the screen shows it. Where they come from: Drafts/Round11/look/README.md.
    class Limits
    {
        public float Darkest, Brightest, Lit, Black, Blown = 1f;
    }

    static readonly Limits Start = new Limits { Darkest = 4f, Brightest = 22f, Lit = 14f, Black = 35f }, Last = new Limits { Darkest = 1.5f, Brightest = 12f, Lit = 9f, Black = 50f };

    class Seen
    {
        public float Mean, Median, Light, Black, Blown, Middle, Cpu, Gpu;
        public long Triangles;
        public int Draws, Lamps, Shadows;
    }

    static RenderTexture picture;
    static Texture2D copy;
    static int drawn, drawnAt;

    static Player Mine => Crew.Now.Mine;
    static Camera View => Crew.Now.View;
    static Vector3 Eye => View.transform.position;

    // What: all, or a part of the name of a room, shop, demon or scare. Left: the seconds that the clock still has in the pictures of the last minute.
    public static async Task<string> Run(string what, float left)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Log, "");
        File.WriteAllText(Sheets, "");
        float loud = AudioListener.volume;
        RenderPipelineManager.endCameraRendering += Count;
        try
        {
            await Begin();
            AudioListener.volume = 0f;
            bool IsWanted(string name) => what == "all" || name.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0;
            var subjects = Rooms.Select(r => (name: House.Now.Rooms[r].Name, look: (Func<string, Task>)(name => LookAtRoom(name, r, left)))).ToList();
            subjects.Add(("Shop", LookAtShop));
            subjects.Add(("Demon", LookAtDemon));
            subjects.Add(("Scare", LookAtScare));
            subjects = subjects.Where(s => IsWanted(s.name)).ToList();
            if (subjects.Count == 0) throw new ArgumentException($"There is no {what}.");
            Tell($"{Wide}x{High}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, last minute = {left:0} s left, brightness of the player {Comforts.Brightness.Value} (has to be 0)");
            Tell($"{"",-17} {"place",-9} {"when",-10} {"mean",5} {"median",6} {"light",5} {"middle",6} {"black%",6} {"blown%",6} {"cpu ms",6} {"gpu ms",6} {"triangles",10} {"draws",5} {"lamps",5} {"shadow",6}");
            foreach (var (name, look) in subjects)
            {
                try { await look(name); }
                catch (Exception e) { Tell($"WRONG {name}: {e.GetType().Name} {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}"); }
            }
            Tell("LOOK DONE");
        }
        catch (Exception e) { Tell($"STOPPED {e.GetType().Name}: {e.Message}"); }
        finally
        {
            RenderPipelineManager.endCameraRendering -= Count;
            (AudioListener.volume, Time.captureDeltaTime) = (loud, 0f);
            if (picture != null)
            {
                if (Crew.Now != null) View.targetTexture = null;
                picture.Release();
                Object.Destroy(picture);
                Object.Destroy(copy);
            }
        }
        return File.ReadAllText(Log);
    }

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    // The night stays in its first phase: there the clock stands still, and nothing is kept.
    static async Task Begin()
    {
        float until = Time.realtimeSinceStartup + 40f;
        while (!NightHands.IsPlaying || !Mine.HasControl)
        {
            if (Time.realtimeSinceStartup > until) throw new TimeoutException("The game did not begin in 40 s.");
            await Task.Yield();
        }
        Hunter.Now.enabled = false;
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        Mine.HasControl = false;
        View.transform.localPosition = Vector3.up * (Eyes - Mine.EyeHeight);
        // The camera of the game itself, always as large and without what is written on the screen.
        picture = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        View.targetTexture = picture;
        await Drawn(3);
    }

    // ---- Time

    static void Count(ScriptableRenderContext _, Camera camera)
    {
        if (Crew.Now != null && camera == View) (drawn, drawnAt) = (drawn + 1, Time.frameCount);
    }

    static async Task Frame()
    {
        int now = Time.frameCount;
        while (Time.frameCount == now) await Task.Yield();
    }

    static async Task Drawn(int more)
    {
        int to = drawn + more;
        for (float until = Time.realtimeSinceStartup + 10f; drawn < to; await Frame())
            if (Time.realtimeSinceStartup > until) throw new TimeoutException("The Game view draws nothing: put it in front.");
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.time + seconds; Time.time < until;) await Frame();
        await Drawn(2);
    }

    // ---- Places

    // Target in the room; without one he looks the way the spot does.
    static void Stand(RoomSpot feet, Vector3? target = null)
    {
        House.Now.Bring(feet);
        if (target == null) return;
        Vector3 way = House.Now.World(new RoomSpot(feet.Room, target.Value)) - Eye;
        Mine.Place(Mine.transform.position, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
    }

    static RoomSpot Before(int room, int port)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        return new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * FromDoor, door.Turn + 180f);
    }

    // The free floor nearest to the middle, with the eyes where the room is longest.
    static void StandInMiddle(int room, out float free)
    {
        Bounds bounds = House.Now.Rooms[room].Bounds;
        var middle = new Vector3(bounds.center.x, 0f, bounds.center.z);
        NpcGround ground = House.Now.Ground(room);
        for (float far = 0f; far < 9f; far += 0.5f)
            for (int i = 0; i < 16; i++)
            {
                if (!ground.Stands(middle + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far, Around, out Vector3 floor)) continue;
                Stand(new RoomSpot(room, floor));
                Physics.SyncTransforms();
                float best = -1f, turn = 0f;
                for (int k = 0; k < 32; k++)
                {
                    float length = Physics.Raycast(Eye, Quaternion.Euler(0f, k * 11.25f, 0f) * Vector3.forward, out RaycastHit hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 60f;
                    if (length > best) (best, turn) = (length, k * 11.25f);
                }
                free = best;
                Mine.Place(Mine.transform.position, turn, 0f);
                return;
            }
        throw new Exception("There is no free floor in the middle.");
    }

    // A few steps before the first hiding place that can be seen from there, cupboards first.
    static void StandNearHide(int room, HidePlace[] hides)
    {
        Transform inside = House.Now.Rooms[room].transform;
        NpcGround ground = House.Now.Ground(room);
        foreach (HidePlace hide in hides.OrderBy(h => h.Kind))
            foreach (float far in new[] { 2.6f, 2.2f, 1.8f, 1.4f })
                foreach (float aside in new[] { 25f, -25f, 0f, 50f, -50f })
                {
                    Vector3 aim = hide.transform.position + Vector3.up * (hide.Kind == HideKind.Low ? 0.3f : 1.2f);
                    Vector3 place = hide.transform.position + Quaternion.Euler(0f, hide.transform.eulerAngles.y + aside, 0f) * Vector3.forward * far;
                    if (!ground.Stands(inside.InverseTransformPoint(place), Around, out Vector3 floor)) continue;
                    Vector3 eye = inside.TransformPoint(floor) + Vector3.up * Eyes;
                    // Its own leaf is in the way, and that is right.
                    if (Physics.Linecast(eye, Vector3.MoveTowards(aim, eye, 0.7f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    Stand(new RoomSpot(room, floor), inside.InverseTransformPoint(aim));
                    return;
                }
        throw new Exception("No hiding place can be seen from a few steps away.");
    }

    // ---- Subjects

    static async Task LookAtRoom(string name, int room, float left)
    {
        HidePlace[] hides = House.Now.Rooms[room].GetComponentsInChildren<HidePlace>(true);
        // The hall and the bedroom have none: there the look back from another door.
        (string name, Action stand)[] places =
        {
            ("door", () => Stand(Before(room, NightRing.Front(room)))),
            ("middle", () => StandInMiddle(room, out _)),
            hides.Length > 0 ? ("hide", () => StandNearHide(room, hides)) : ("far door", () => Stand(Before(room, room == NightRing.Hall ? NightRing.Right : NightRing.Previous))),
        };
        var start = new Dictionary<string, float>();
        foreach (bool isLast in new[] { false, true })
        {
            Night.Now.State.Left = isLast ? left : Night.Length;
            Limits limits = isLast && room != NightRing.Bedroom ? Last : Start;
            string when = isLast ? "last" : "start";
            foreach (var (place, stand) in places)
            {
                try
                {
                    stand();
                    await Wait(Settles);
                    Seen seen = await Look(true);
                    List<string> marks = Marks(seen, limits);
                    if (!isLast) start[place] = seen.Median;
                    else if (room != NightRing.Bedroom && start.TryGetValue(place, out float before) && seen.Median > 0.75f * before) marks.Add("HARDLY DARKER");
                    Keep(name, place, when, seen, marks);
                }
                catch (Exception e) when (!(e is TimeoutException)) { Tell($"WRONG {name} {place} {when}: {e.Message}"); }
            }
            Tell($"   lamps {when}: " + string.Join(", ", House.Now.Rooms[room].Lamps.Select(l => $"{l.name} {l.intensity:0.#}{(l.shadows != LightShadows.None ? " shadow" : "")}")));
        }
        Night.Now.State.Left = Night.Length;
    }

    static async Task LookAtShop(string name)
    {
        Night.Now.State.Left = Night.Length;
        Transform shop = Shop.Now.transform, inside = House.Now.Rooms[NightRing.Bedroom].transform;
        foreach (float far in new[] { 1.3f, 2.6f })
        {
            Stand(new RoomSpot(NightRing.Bedroom, inside.InverseTransformPoint(shop.TransformPoint(0f, 0f, far))), inside.InverseTransformPoint(Shop.Now.Gerald.Head.position));
            await Wait(Settles);
            // Now and then he is still and shields his lantern.
            for (float until = Time.time + 30f; Shop.Now.State.IsHushed && Time.time < until;) await Frame();
            await Wait(1f);
            Seen seen = await Look(true);
            List<string> marks = Marks(seen, Start);
            Face(seen, marks);
            if (Shop.Now.State.IsHushed) marks.Add("HE IS HUSHED, lantern low");
            Keep(name, $"{far:0.0} m", "start", seen, marks);
        }
    }

    // His four stages in the light of the beginning, to judge himself, and in the light there really is when he looks like that.
    static async Task LookAtDemon(string name)
    {
        foreach (bool isReal in new[] { false, true })
            foreach (float danger in new[] { 0f, 0.5f, 0.8f, 1f })
            {
                Night.Now.State.Left = isReal ? Night.Length * (1f - danger) : Night.Length;
                PutHim(FromHim, danger);
                await Wait(Changes);
                Seen seen = await Look(true);
                var marks = new List<string>();
                Face(seen, marks);
                Keep(name, $"{danger:0.0}", isReal ? "real light" : "start light", seen, marks);
            }
        // Where he is met first: in the last light, from further away.
        foreach (float far in new[] { 6f, 8.5f })
        {
            Night.Now.State.Left = 0.01f;
            PutHim(far, 1f);
            await Wait(Changes);
            Keep(name, $"{far:0} m", "real light", await Look(true), new List<string>());
        }
        TakeHimAway();
    }

    static async Task LookAtScare(string name)
    {
        if (!Settings.JumpScares.IsOn || Settings.CalmCamera.IsOn) Tell("   the settings of this player make the scare tamer (Jump scares fewer, or Reduce camera movement)");
        Night.Now.State.Left = Night.Length * (1f - ScareDanger);
        PutHim(ScareFrom, ScareDanger);
        await Wait(Changes);
        bool isOver = false;
        // Every frame the same step, so that a slow picture is of the right moment.
        Time.captureDeltaTime = 1f / Rate;
        try
        {
            await Frame();
            House.Now.Him.Scare(View, () => isOver = true);
            int frame = 0;
            foreach (float moment in new[] { 0.3f, 0.8f, 1.3f, 1.8f })
            {
                for (; frame < Mathf.RoundToInt(moment * Rate); frame++) await Frame();
                if (drawnAt != Time.frameCount - 1) throw new Exception($"The Game view skipped the frame of {moment} s.");
                Seen seen = await Look(false);
                var marks = new List<string>();
                if (moment < 1.74f) Face(seen, marks);
                else if (seen.Black < 99f) marks.Add("NOT BLACK");
                Keep(name, $"{moment:0.0} s", "scare", seen, marks);
            }
        }
        finally
        {
            for (int i = 0; i < Rate && !isOver && House.Now.Him.IsScaring; i++) await Frame();
            Time.captureDeltaTime = 0f;
            TakeHimAway();
        }
    }

    static void PutHim(float far, float danger)
    {
        House.Now.Him.gameObject.SetActive(false);
        StandInMiddle(DemonRoom, out float free);
        if (free < far + 0.5f) throw new Exception($"Only {free:0.0} m free before the eyes.");
        Transform him = House.Now.Him.transform, me = Mine.transform;
        him.SetPositionAndRotation(me.position + me.forward * far - Vector3.up * 0.05f, Quaternion.LookRotation(-me.forward));
        // House looks here for the room that he is drawn in.
        Hunter.Now.State.At = House.Now.SpotOf(him.position, him.eulerAngles.y);
        him.gameObject.SetActive(true);
        House.Now.Him.Become(danger);
        House.Now.Him.Move(Vector3.zero, Eye, HunterMood.Stares);
    }

    static void TakeHimAway()
    {
        House.Now.Him.gameObject.SetActive(false);
        Night.Now.State.Left = Night.Length;
    }

    // ---- Measuring

    static List<string> Marks(Seen seen, Limits limits)
    {
        var marks = new List<string>();
        if (seen.Median < limits.Darkest) marks.Add("TOO DARK");
        if (seen.Median > limits.Brightest) marks.Add("TOO BRIGHT");
        if (seen.Light < limits.Lit) marks.Add("NOTHING LIT");
        if (seen.Black > limits.Black) marks.Add("TOO MUCH BLACK");
        if (seen.Blown > limits.Blown) marks.Add("BLOWN OUT");
        if (Mathf.Max(seen.Cpu, seen.Gpu) > Slow) marks.Add("SLOW");
        if (seen.Shadows > MostShadows) marks.Add("TOO MANY SHADOWS");
        return marks;
    }

    // Of somebody in the middle of the picture: a fifth of the width, a third of the height.
    static void Face(Seen seen, List<string> marks)
    {
        if (seen.Middle < 8f) marks.Add("HE IS TOO DARK");
        if (seen.Middle > 55f) marks.Add("HE IS TOO BRIGHT");
    }

    static async Task<Seen> Look(bool isTimed)
    {
        var seen = new Seen();
        if (isTimed)
        {
            for (int i = 0; i < Timed; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                await Frame();
            }
            var times = new FrameTiming[Timed];
            int count = (int)FrameTimingManager.GetLatestTimings(Timed, times);
            float Middle(Func<FrameTiming, double> of) => count == 0 ? 0f : (float)times.Take(count).Select(of).OrderBy(t => t).ElementAt(count / 2);
            (seen.Cpu, seen.Gpu) = (Middle(t => Math.Max(t.cpuMainThreadFrameTime, t.cpuRenderThreadFrameTime)), Middle(t => t.gpuFrameTime));
            await Drawn(1);
        }
        (seen.Triangles, seen.Draws) = (UnityStats.triangles, UnityStats.drawCalls);
        // What stands parked far below is on, but lights nothing here.
        Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled && l.type != LightType.Directional && l.intensity > 0.01f && (l.transform.position - Eye).magnitude < 60f).ToArray();
        (seen.Lamps, seen.Shadows) = (lamps.Length, lamps.Count(l => l.shadows != LightShadows.None && l.shadowStrength > 0f));

        RenderTexture before = RenderTexture.active;
        RenderTexture.active = picture;
        copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        RenderTexture.active = before;
        Color32[] pixels = copy.GetPixels32();
        var steps = new int[256];
        int black = 0, blown = 0, inMiddle = 0;
        double sum = 0, middle = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 p = pixels[i];
            int most = Math.Max(p.r, Math.Max(p.g, p.b)), x = i % Wide, y = i / Wide;
            float light = 0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b;
            if (most <= Black) black++;
            if (most >= White) blown++;
            steps[(int)light]++;
            sum += light;
            if (x < Wide * 2 / 5 || x >= Wide * 3 / 5 || y < High / 3 || y >= High * 2 / 3) continue;
            middle += light;
            inMiddle++;
        }
        float At(float share)
        {
            int under = 0, step = 0;
            while (step < 255 && (under += steps[step]) < share * pixels.Length) step++;
            return step / 2.55f;
        }
        (seen.Mean, seen.Median, seen.Light, seen.Middle) = ((float)(sum / pixels.Length / 2.55), At(0.5f), At(0.9f), (float)(middle / inMiddle / 2.55));
        (seen.Black, seen.Blown) = (100f * black / pixels.Length, 100f * blown / pixels.Length);
        return seen;
    }

    // Writes the picture that Look read.
    static void Keep(string subject, string place, string when, Seen seen, List<string> marks)
    {
        string sheet = "look_" + subject.ToLowerInvariant().Replace(' ', '_'), said = string.Join(", ", marks);
        string file = $"{sheet}_{when}_{place}.png".Replace(' ', '_');
        File.WriteAllBytes(Folder + file, copy.EncodeToPNG());
        File.AppendAllText(Sheets, $"{sheet}|{file}|{subject}, {place}, {when}   median {seen.Median:0.0}  black {seen.Black:0}   {said}\n");
        string Ms(float time) => time > 0f ? $"{time:0.0}" : "-";
        Tell($"{subject,-17} {place,-9} {when,-10} {seen.Mean,5:0.0} {seen.Median,6:0.0} {seen.Light,5:0.0} {seen.Middle,6:0.0} {seen.Black,6:0.0} {seen.Blown,6:0.00} {Ms(seen.Cpu),6} {Ms(seen.Gpu),6} {seen.Triangles,10:N0} {seen.Draws,5} {seen.Lamps,5} {seen.Shadows,6}  {(marks.Count > 0 ? "<< " + said : "")}");
    }
}
