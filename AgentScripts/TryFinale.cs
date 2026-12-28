using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using Object = UnityEngine.Object;

// The end of the last day at the front door: what is heard of it, how long every frame takes, and what it looks like.
//   bash AgentScripts/trial.sh Night TryFinale TryFinale.Measure "[]" 200
public static class TryFinale
{
    const string Log = "Temp/Shots/finale.txt", Kept = "Night kept by name";
    static BombRun Bomb => BombRun.Now;

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    static async Task<string> Play(float seconds, Func<NightHands, Task> act)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        bool hadSave = PlayerPrefs.HasKey(Kept);
        string save = PlayerPrefs.GetString(Kept, "");
        var hands = new NightHands("Temp/Shots/finale_", seconds, Tell);
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 30f);
            Hunter.Now.Daze(100000f);
            await act(hands);
        }
        catch (Exception e) { Tell($"STOPPED: {e}"); }
        finally
        {
            UnityEditor.EditorUtility.audioMasterMute = true;
            (Time.timeScale, Time.captureDeltaTime) = (1f, 0f);
            hands.LetGo();
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
        return "\n" + File.ReadAllText(Log);
    }

    static RoomSpot Before(float metres) => NightHands.FreeAt(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(GreatDoor.Now.transform.TransformPoint(0f, 0f, metres)));

    // On the listener, after everything: hears the whole mix and lets nothing of it out, so that the Editor may stay silent for whoever works beside it.
    public class Tap : MonoBehaviour
    {
        double sum;
        int count;
        readonly object gate = new object();
        void OnAudioFilterRead(float[] data, int channels)
        {
            double all = 0;
            for (int i = 0; i < data.Length; i++) { all += data[i] * data[i]; data[i] = 0f; }
            lock (gate) (sum, count) = (sum + all, count + data.Length);
        }
        public float Take()
        {
            lock (gate)
            {
                float loud = count == 0 ? -1f : Mathf.Sqrt((float)(sum / count));
                (sum, count) = (0, 0);
                return loud;
            }
        }
    }

    // How loud the ears are now, and the longest frame, in lines of half a second.
    class Ear
    {
        readonly Tap tap = Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<Tap>();
        float since, worst, begun = Time.realtimeSinceStartup, last = Time.realtimeSinceStartup;
        int frames;
        public readonly List<string> Slow = new List<string>();
        public void Add(string where)
        {
            float now = Time.realtimeSinceStartup, frame = now - last;
            last = now;
            worst = Mathf.Max(worst, frame);
            frames++;
            if (frame > 0.07f) Slow.Add($"{frame * 1000f:0} ms at {now - begun:0.0} s ({where})");
            if ((since += frame) < 0.5f) return;
            string heard = string.Join(", ", Object.FindObjectsByType<AudioSource>().Where(s => s.isPlaying && s.clip != null && s.volume > 0.02f).OrderByDescending(s => s.volume * (s.TryGetComponent(out Ears ears) ? ears.Left : 1f)).Select(s => $"{s.clip.name} {s.volume:0.00}{(s.clip.loadState == AudioDataLoadState.Loaded ? "" : " " + s.clip.loadState)}").Take(9));
            Tell($"{now - begun,5:0.0} {where,-10} loud {20f * Mathf.Log10(Mathf.Max(1e-6f, tap.Take())):0} dB, {frames / since:0} fps, worst {worst * 1000f:0} ms | {heard}");
            (since, worst, frames) = (0f, 0f, 0);
        }
    }

    // Of every frame above 60 ms, from the profiler: what took long in it.
    class Slow
    {
        int seen;
        public Slow()
        {
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.enabled = true;
            seen = ProfilerDriver.lastFrameIndex;
        }
        public void Look(string where)
        {
            for (int last = ProfilerDriver.lastFrameIndex; seen < last;)
            {
                seen++;
                using HierarchyFrameDataView data = ProfilerDriver.GetHierarchyFrameDataView(seen, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (!data.valid || data.frameTimeMs < 60f) continue;
                var all = new List<(float own, string path)>();
                Collect(data, data.GetRootItemID(), "", all);
                Tell($"== {where}: {data.frameTimeMs:0} ms");
                foreach ((float own, string path) in all.OrderByDescending(a => a.own).Take(5)) Tell($"   {own,6:0.0}  {path}");
            }
        }
        static void Collect(HierarchyFrameDataView data, int item, string path, List<(float, string)> all)
        {
            var children = new List<int>();
            data.GetItemChildren(item, children);
            foreach (int child in children)
            {
                if (data.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnTotalTime) < 4f) continue;
                string at = path + "/" + data.GetItemName(child);
                all.Add((data.GetItemColumnDataAsFloat(child, HierarchyFrameDataView.columnSelfTime), at.Length > 230 ? "..." + at.Substring(at.Length - 230) : at));
                Collect(data, child, at, all);
            }
        }
    }

    public static Task<string> Profile() => Whole(true);
    public static Task<string> Measure() => Whole(false);

    // The bomb is set down as one does it, and then nothing is touched.
    static Task<string> Whole(bool isProfiled) => Play(180f, async hands =>
    {
        House.Now.Bring(Before(5f));
        await hands.Wait(2f);
        LastDay.Now.State.Stage = EndStage.Chase;
        Bomb.Begin(NightHands.Beside());
        await hands.Wait(0.3f);
        Bomb.Use(NightHands.Mine);
        await hands.Until("it", () => Bomb.Holds(NightHands.Me), 1f);
        await hands.WalkTo(Before(2f), 0.6f);
        await Chain(hands);
        var ear = new Ear();
        UnityEditor.EditorUtility.audioMasterMute = false;
        Slow slow = isProfiled ? new Slow() : null;
        for (float t = 0f; !GreatDoor.IsBlown && t < 40f; t += Time.unscaledDeltaTime) { ear.Add("fuse"); await hands.Frame(); }
        for (float t = 0f; t < 5f; t += Time.unscaledDeltaTime) { ear.Add("bang"); slow?.Look("bang"); await hands.Frame(); }
        Task walk = hands.Straight(GreatDoor.Now.transform.TransformPoint(0f, 0f, -2.2f), 0.4f);
        for (float t = 0f; !GreatDoor.Now.State.IsOver && t < 15f; t += Time.unscaledDeltaTime) { ear.Add("walk"); slow?.Look("walk"); await Task.Yield(); }
        for (float t = 0f; t < 18f; t += Time.unscaledDeltaTime) { ear.Add("morning"); slow?.Look("morning"); await Task.Yield(); }
        ProfilerDriver.enabled = false;
        Tell("slow: " + string.Join("; ", ear.Slow));
    });

    // Puts the bomb on the door at once.
    static async Task Set(NightHands hands, int players)
    {
        var playing = (List<int>)typeof(Crew).GetField("playing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Crew.Now);
        for (int body = 0; body < 4 && playing.Count < players; body++) if (!playing.Contains(body)) playing.Add(body);
        House.Now.Bring(Before(3f));
        await hands.Wait(2f);
        LastDay.Now.SendMessage("Go", EndStage.Chase);
        await hands.Wait(1f);
        Bomb.Begin(NightHands.Beside());
        await hands.Wait(0.3f);
        Bomb.Use(NightHands.Mine);
        await hands.Until("it", () => Bomb.Holds(NightHands.Me), 1f);
        await hands.WalkTo(Before(2f), 0.6f);
        await Chain(hands);
    }

    // The key that stays down.
    static Task Chain(NightHands hands) => hands.Until("the fuse", () =>
    {
        if (!Bomb.IsBurning) GreatDoor.Now.Use(NightHands.Mine);
        return Bomb.IsBurning;
    }, 14f);

    // A picture of every so many seconds of the film: trial.sh Night TryFinale TryFinale.Leap '["leap", 4, 12, 0.5, 0, 99]' 200, with a bit for each who is dead. From and until are seconds of the film.
    // Without blood, flashes, sudden sounds and a view that shakes.
    public static async Task<string> Mild(string name, int players, int dead, float every, float from, float until)
    {
        Setting[] all = { Settings.Gore, Settings.JumpScares, Settings.CalmCamera, Settings.FewFlashes };
        int[] before = Array.ConvertAll(all, s => s.Value);
        for (int i = 0; i < all.Length; i++) all[i].Value = i < 2 ? 0 : 1;
        try { return await Leap(name, players, dead, every, from, until); }
        finally { for (int i = 0; i < all.Length; i++) all[i].Value = before[i]; }
    }

    public static Task<string> Leap(string name, int players, int dead, float every, float from, float until) => Play(190f, async hands =>
    {
        var film = Object.FindAnyObjectByType<LordLeap>();
        await Set(hands, players);
        for (int body = 0; body < 4; body++) if ((dead >> body & 1) != 0) { NightHands.State.Dead |= 1 << body; LordHunt.Now.State.Heads.Add(body); }
        await hands.Until("the film", () => film.IsOn, 3f);
        Time.captureDeltaTime = 1f / 30f;
        for (int i = 0; film.IsOn && film.Since < until; await Task.Yield())
        {
            if (film.Since < from + i * every) continue;
            ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{film.Since * 100f:0000}.png");
            i++;
        }
        for (int i = 0; i < 8; i++) await Task.Yield();
        if (until > 50f) ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_9999.png");
        for (int i = 0; i < 4; i++) await Task.Yield();
        Tell($"after it: stage {LastDay.Now.State.Stage}, control {NightHands.Mine.HasControl}, bomb {Bomb.State.Where}, open {GreatDoor.IsBlown}, at {GreatDoor.Now.transform.InverseTransformPoint(NightHands.Mine.transform.position)}");
    });

    // What hangs on his belt, from close by: he stands, walks, runs and roars. trial.sh Night TryFinale TryFinale.Belt '["belt", 1]' 90
    public static Task<string> Belt(string name, int gore) => Play(80f, async hands =>
    {
        House.Now.Bring(Before(4f));
        await hands.Wait(1f);
        int before = Settings.Gore.Value;
        Settings.Gore.Value = gore;
        try
        {
            LordHunt.Now.State.Heads = new List<int> { 1, 0, 2, 3 };
            LordHunt.Now.enabled = false;
            var cam = new GameObject("Belt").AddComponent<Camera>();
            (cam.depth, cam.fieldOfView, cam.nearClipPlane) = (50, 40f, 0.05f);
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 9f, 7f);
            Time.captureDeltaTime = 1f / 60f;
            Transform door = GreatDoor.Now.transform;
            int n = 0;
            foreach ((LordPose pose, float speed, float lasts) in new[] { (LordPose.Stand, 0f, 1.2f), (LordPose.Walk, 1.4f, 2f), (LordPose.Run, 5.2f, 1.2f), (LordPose.Roar, 0f, 1.2f) })
            {
                float z = pose == LordPose.Run ? 3f : 5f, clock = 0f;
                for (int f = 0; clock < lasts; f++, await Task.Yield())
                {
                    clock += Time.deltaTime;
                    z += speed * Time.deltaTime;
                    Vector3 at = door.TransformPoint(0f, 0f, z);
                    Lord.Now.IsLit = false;
                    Lord.Now.Show(pose, at, door.eulerAngles.y, speed);
                    Vector3 hips = Lord.Now.Bones.Hips.position, from = hips + door.TransformDirection(new Vector3(n % 2 == 0 ? 1.1f : -1.1f, -0.1f, 1.7f));
                    cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(hips - Vector3.up * 0.25f - from));
                    lamp.transform.position = from + Vector3.up * 0.8f;
                    if (f % 24 == 20) ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{n++:00}.png");
                }
            }
        }
        finally { Settings.Gore.Value = before; }
    });

    // He catches somebody for the third time: trial.sh Night TryFinale TryFinale.Behead '["behead", 1, 1, 0.25]' 90. Who is 0 for the one who plays here.
    public static Task<string> Behead(string name, int who, int gore, float every) => Play(80f, async hands =>
    {
        int before = Settings.Gore.Value;
        Settings.Gore.Value = gore;
        try
        {
            House.Now.Bring(Before(who == 0 ? 5f : 8f));
            await hands.Wait(1f);
            LastDay.Now.SendMessage("Go", EndStage.Chase);
            await hands.Wait(0.5f);
            Transform door = GreatDoor.Now.transform;
            var playing = (List<int>)typeof(Crew).GetField("playing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Crew.Now);
            for (int body = 0; body < 3; body++) if (!playing.Contains(body)) playing.Add(body);
            RoomSpot stands = Before(5f), his = Before(3.6f);
            his.Turn = stands.Turn = 180f;
            void Say()
            {
                for (int body = 1; body < 3; body++)
                    Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = NightRing.Hall, Body = new BodyState { Place = body == who ? stands.At : Before(12f).At, Turn = 180f }, Him = new RoomSpot(-1, Vector3.zero) });
            }
            LordHunt.Now.Begin(his, his, BombRun.Front);
            LordHunt.Now.State.Catches[who] = LordHunt.Now.State.Lives - 1;
            LordHunt.Now.State.Since = LordRules.Wakes;
            for (float t = 0f; LordHunt.Now.State.Mood != LordMood.Beheads && t < 8f; t += Time.deltaTime) { Say(); await Task.Yield(); }
            Tell($"{LordHunt.Now.State.Mood}, after {LordHunt.Now.State.Prey}");
            Camera cam = null;
            if (who != 0)
            {
                cam = new GameObject("Aside").AddComponent<Camera>();
                (cam.depth, cam.fieldOfView, cam.nearClipPlane) = (50, 58f, 0.05f);
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 11f, 22f);
                Vector3 him = House.Now.World(LordHunt.Now.State.At);
                Vector3 to = House.Now.World(stands), ahead = Vector3.ProjectOnPlane(to - him, Vector3.up).normalized, aside = Vector3.Cross(ahead, Vector3.up);
                cam.transform.position = (him + to) / 2f - aside * 3f + ahead * 1.9f + Vector3.up * 1.5f;
                cam.transform.LookAt((him + to) / 2f + Vector3.up * 1.35f);
                lamp.transform.position = cam.transform.position + Vector3.up;
            }
            Time.captureDeltaTime = 1f / 30f;
            int n = 0;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                Say();
                if (t >= n * every) ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{n++:00}.png");
                if (LordHunt.Now.State.Mood == LordMood.Hunts && who != 0) LordHunt.Now.Daze(3f);
                await Task.Yield();
            }
            Tell($"heads {string.Join(" ", LordHunt.Now.State.Heads)}, dead {Night.Now.IsDead(who)}, mood {LordHunt.Now.State.Mood}, on the floor {string.Join(" ", Bags.Now.State.Things.Where(t => Goods.IsBody(t.What)).Select(t => $"{t.What} at {t.At.At}"))}");
        }
        finally { Settings.Gore.Value = before; }
    });

    // The walk out of the castle, with a bit for each who made it: trial.sh Night TryFinale TryFinale.Out '["out", 15, 0.8]' 120
    public static Task<string> Out(string name, int outside, float every) => Play(110f, async hands =>
    {
        LastDay.Now.SendMessage("Go", EndStage.Chase);
        LordHunt.Now.enabled = false;
        House.Now.Bring(Before(1f));
        await hands.Wait(6f);
        GreatDoor.Now.State.IsOpen = true;
        await hands.Wait(4f);
        (GreatDoor.Now.State.There, GreatDoor.Now.State.Out, GreatDoor.Now.State.IsOver) = (15, outside, true);
        WalkOut scene = null;
        while ((scene = Object.FindAnyObjectByType<WalkOut>()) == null) await Task.Yield();
        Time.captureDeltaTime = 1f / 30f;
        float since = 0f;
        for (int i = 0; since < 15.9f; since += Time.deltaTime, await Task.Yield())
            if (since >= i * every) ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{i++ * every * 100f:0000}.png");
        Tell($"sheet {Object.FindAnyObjectByType<EndPage>() != null}");
    });

    // Everybody is dead, in the order of the heads: trial.sh Night TryFinale TryFinale.Dinner '["dinner", 4, 1, 0.75]' 120
    public static async Task<string> Dinner(string name, int players, int gore, float every)
    {
        int before = Settings.Gore.Value;
        Settings.Gore.Value = gore;
        try
        {
            return await Play(110f, async hands =>
            {
                var film = Object.FindAnyObjectByType<LordDinner>();
                var playing = (List<int>)typeof(Crew).GetField("playing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Crew.Now);
                for (int body = 0; body < players; body++) if (!playing.Contains(body)) playing.Add(body);
                House.Now.Bring(Before(4f));
                LastDay.Now.SendMessage("Go", EndStage.Chase);
                await hands.Wait(3f);
                LordHunt.Now.State.Heads = Enumerable.Range(0, players).ToList();
                foreach (int body in playing.ToArray()) NightHands.State.Dead |= 1 << body;
                await hands.Until("the film", () => film.IsOn, 5f);
                Time.captureDeltaTime = 1f / 30f;
                for (int i = 0; film.IsOn; await Task.Yield())
                {
                    if (film.Since < i * every) continue;
                    ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{film.Since * 100f:0000}.png");
                    i++;
                }
                for (int i = 0; i < 60; i++) await Task.Yield();
                ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_9999.png");
                for (int i = 0; i < 4; i++) await Task.Yield();
                Tell($"after it: stage {LastDay.Now.State.Stage}, phase {NightHands.State.Phase}, dead {NightHands.State.Dead}, control {NightHands.Mine.HasControl}");
            });
        }
        finally { Settings.Gore.Value = before; }
    }

    // The last day lost twice: bought, everybody dead, the film, TRY AGAIN that begins at the chase with what they had there, and then NEW GAME. trial.sh Night TryFinale TryFinale.Lost '["dinner", 4, 0.5]' 400
    public static Task<string> Lost(string name, int players, float every) => Play(330f, async hands =>
    {
        var film = Object.FindAnyObjectByType<LordDinner>();
        string Has() => $"{NightHands.State.Money} coins, earned {GreatDoor.Now.State.Coins}, things {string.Join(" ", Bags.Now.State.Things.Where(t => !Goods.IsPart(t.What)).Select(t => t.What.ToString()).OrderBy(w => w))}";
        void Press(string words) => Object.FindObjectsByType<PaperButton>().First(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text == words).Used();
        async Task Picture(string of) { ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{of}.png"); for (int i = 0; i < 4; i++) await Task.Yield(); }
        async Task Die()
        {
            NightHands.State.Phase = NightPhase.Out;
            LastDay.Now.SendMessage("Go", EndStage.Chase);
            await hands.Wait(1f);
            var playing = (List<int>)typeof(Crew).GetField("playing", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(Crew.Now);
            for (int body = 0; body < players; body++) if (!playing.Contains(body)) playing.Add(body);
            LordHunt.Now.State.Heads = Enumerable.Range(0, players).ToList();
            foreach (int body in playing.ToArray()) NightHands.State.Dead |= 1 << body;
            await hands.Until("the film", () => film.IsOn, 5f);
        }
        House.Now.Bring(new RoomSpot(NightHands.Home, House.Now.PortOf(NightHands.Home, Night.Now.DoorOut).At - Quaternion.Euler(0f, House.Now.PortOf(NightHands.Home, Night.Now.DoorOut).Turn, 0f) * Vector3.forward * 2f));
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
        Night.Now.Earn(500);
        Bags.Now.Give(NightHands.Me, Good.Crow);
        await hands.Wait(1f);
        LastDay.Now.SendMessage("BeginToTry");
        await hands.Wait(1f);
        string start = Has();
        Tell("ready: " + start);
        Shop.Now.Buy(Good.Horn);
        await hands.Wait(1f);
        Tell($"trades {Shop.Now.IsTrading}, bought: {Has()}");
        await Die();
        Time.captureDeltaTime = 1f / 30f;
        for (int i = 0; film.IsOn; await Task.Yield())
        {
            if (film.Since < i * every) continue;
            ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{film.Since * 100f:0000}.png");
            i++;
        }
        Time.captureDeltaTime = 0f;
        await hands.Wait(2.5f);
        await Picture("9997");
        Tell($"on the sheet: stage {LastDay.Now.State.Stage}, {Has()}, kept to give back {NightSave.Kept.Words[Array.IndexOf(NightSave.Kept.Names, LastDay.Now.KeptName)].Contains("\"IsLost\":true")}, selected {UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject?.name}, mouse {Cursor.lockState}");
        Press("TRY AGAIN");
        await hands.Until("the chase", () => LastDay.Now.Is(EndStage.Chase) && !NightHands.State.Dead.Equals((byte)1) && NightHands.Mine.HasControl && NightHands.Here == NightRing.Mirror, 25f);
        await Picture("9998");
        Tell($"again: stage {LastDay.Now.State.Stage}, room {NightHands.Name(NightHands.Here)}, dead {NightHands.State.Dead}, the same {Has() == start}: {Has()}, mouse {Cursor.lockState}");
        await Die();
        LastDay.Now.Next(EndStage.Dinner);
        await hands.Wait(3f);
        Press("NEW GAME");
        await Picture("9999");
        Tell($"asked once: stage {LastDay.Now.State.Stage}, kept {NightSave.Has}");
        Press("YES, NEW GAME");
        await Task.Yield();
        Tell($"kept {NightSave.Has}");
        await hands.Until("the new castle", () => LastDay.Now != null && LastDay.Now.Is(EndStage.None) && NightHands.State.Phase == NightPhase.Locked, 40f);
        Tell($"new game: night {NightHands.State.Number}, {NightHands.State.Money} coins");
    });

    // What of the bang and the morning holds up a frame, one after the other.
    public static Task<string> Hitches() => Play(100f, async hands =>
    {
        House.Now.Bring(Before(5f));
        await hands.Wait(3f);
        async Task Watch(string what, Action act, int frames = 150)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            act();
            float own = clock.ElapsedMilliseconds, worst = 0f;
            int at = 0;
            for (int i = 0; i < frames; i++)
            {
                clock.Restart();
                await Task.Yield();
                if (clock.ElapsedMilliseconds > worst) (worst, at) = (clock.ElapsedMilliseconds, i);
            }
            Tell($"{what}: itself {own} ms, the longest frame after it {worst} ms (frame {at})");
        }
        await Watch("nothing", () => { });
        await Watch("sound of the bang", () => Mixer.Here.Play("Great bang", GreatDoor.Now.transform.position, 1f));
        var puffs = new Puffs(40, Color.red, 0.3f);
        await Watch("puffs", () => puffs.Draw(Crew.Now.View, NightRing.Hall, i => (GreatDoor.Now.transform.position + Vector3.forward * i * 0.1f, 1f, 0.5f)));
        await Watch("sparks", () => GreatDoor.Now.Sparks.Burst());
        await Watch("lamp", () => (GreatDoor.Now.Flash.enabled, GreatDoor.Now.Flash.intensity) = (true, 60f));
        await Watch("loading the morning", WalkOut.Prepare, 300);
        await Watch("the morning put there", () => WalkOut.Open(1), 100);
    });
}
