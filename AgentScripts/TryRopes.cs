using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.LowLevel;
using Object = UnityEngine.Object;

// Taken by the demon, brought to a hook or a cross by a minion and freed by a friend or by himself, in the real castle, measured and with pictures. AgentScripts/ropes.sh runs it.
public static class TryRopes
{
    const string Log = "Temp/Shots/ropes.txt", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static HunterState Him => Hunter.Now.State;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);
    static void Put(object to, string name, object value) => (to.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {to.GetType().Name}")).SetValue(to, value);
    static object Call(object on, string name, params object[] with) => (on.GetType().GetMethod(name, Hidden) ?? throw new Exception($"no {name} in {on.GetType().Name}")).Invoke(on, with);
    static HunterRules Rules => Of<HunterRules>(Hunter.Now, "rules");
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    static async Task<string> Play(string pictures, float seconds, bool hasHunter, Func<NightHands, Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        var hands = new NightHands("Temp/Shots/" + pictures, seconds, Tell);
        try
        {
            await hands.Step("begin", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
                Application.runInBackground = true;
                Hunter.Now.enabled = hasHunter;
                Night.Now.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 20f);
                return "out";
            });
            await play(hands);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            (Time.captureDeltaTime, AudioListener.volume) = (0f, loud);
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "NO ERRORS" : $"{hands.Wrongs} WRONG");
        return "\n" + File.ReadAllText(Log);
    }

    static Camera eye;

    static Texture2D See(Vector3 from, Vector3 to, float zoom, int wide, int high)
    {
        if (eye == null)
        {
            eye = new GameObject("eye of the trial").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            (eye.enabled, eye.nearClipPlane) = (false, 0.03f);
            var lamp = new GameObject("lamp of the trial").AddComponent<Light>();
            lamp.transform.SetParent(eye.transform, false);
            lamp.transform.localPosition = new Vector3(0.3f, 0.3f, 0f);
            (lamp.type, lamp.range, lamp.intensity, lamp.enabled) = (LightType.Point, 6f, 2f, false);
        }
        Light light = eye.GetComponentInChildren<Light>();
        eye.fieldOfView = zoom;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        light.enabled = true;
        Texture2D picture = Render(eye, wide, high);
        light.enabled = false;
        return picture;
    }

    static Texture2D Render(Camera from, int wide, int high)
    {
        var target = RenderTexture.GetTemporary(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture was = from.targetTexture;
        from.targetTexture = target;
        from.Render();
        from.targetTexture = was;
        RenderTexture.active = target;
        var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }

    static void Sheet(List<Texture2D> pictures, int across, string name)
    {
        if (pictures.Count == 0) return;
        int wide = pictures[0].width, high = pictures[0].height, rows = (pictures.Count + across - 1) / across;
        var all = new Texture2D(wide * across, high * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < pictures.Count; i++) all.SetPixels32(i % across * wide, (rows - 1 - i / across) * high, wide, high, pictures[i].GetPixels32());
        File.WriteAllBytes($"Temp/Shots/{name}.png", all.EncodeToPNG());
        foreach (Texture2D one in pictures) Object.Destroy(one);
        pictures.Clear();
    }

    // ---- From the demon to the hook and away again

    static Dictionary<int, RoomSpot> far;

    // The others, as if each played on another computer.
    static async Task Frame(NightHands hands)
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        foreach ((int body, RoomSpot stands) in far)
        {
            if (!playing.Contains(body)) playing.Add(body);
            RoomSpot at = Night.Now.IsTied(body) ? NightTied.Now.SpotOf(body) : stands;
            Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        await hands.Frame();
    }

    static async Task Wait(NightHands hands, Func<bool> until, float most, string what)
    {
        for (float t = Time.time + most; !until(); await Frame(hands)) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
    }

    static void Catch(int body)
    {
        RoomSpot him = Crew.Now.At(body);
        int turn = 0;
        Vector3 floor;
        while (!House.Now.Ground(him.Room).Stands(him.At + Quaternion.Euler(0f, turn, 0f) * Vector3.forward, 0.35f, out floor)) if ((turn += 20) > 360) throw new NightHands.Trouble("no floor for the demon");
        Hunter.Now.State.At = new RoomSpot(him.Room, floor, turn + 180f);
        // Afraid he takes nobody, and would never let go.
        Hunter.Now.State.Scared = 0f;
        Call(Rules, "Grab", body);
    }

    static float Since(int body) => Minions.Now.State.Rides.Find(r => r.Body == body)?.Since ?? -99f;

    static Texture2D Hung(int body, bool isNear)
    {
        Transform below = NightTied.Now.HookOf(body).transform;
        return See(below.TransformPoint(isNear ? 0.5f : 0.7f, 1.4f, isNear ? 1.3f : 1.9f), below.position + Vector3.up * 1.2f, isNear ? 70f : 75f, 640, 480);
    }

    // In the room, where a friend would stand.
    static Vector3 Before(int body)
    {
        RoomSpot below = NightTied.Now.SpotOf(body);
        return below.At + Quaternion.Euler(0f, below.Turn, 0f) * Vector3.forward;
    }

    // Never where he was caught, in the bedroom, in the hall or down in the witch room.
    static void MustHangWell(NightHands hands, int body, int from)
    {
        int room = NightTied.Now.HookOf(body).Room;
        hands.Must(room != from && room != NightRing.Hall && room != NightRing.Ritual && room != Night.Now.Bedroom, $"body {body}, caught in {NightHands.Name(from)}, hangs in {NightHands.Name(room)}");
    }

    public static Task<string> Ropes(float seconds) => Play("ropes_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        far = new Dictionary<int, RoomSpot> { [(me + 1) % Crew.Most] = NightHands.Inside(Night.Now.Bedroom) };
        for (int i = 0; i < 40; i++) await Frame(hands);
        // The farthest room that has a way home.
        int away = Enumerable.Range(1, House.Now.Rooms.Length - 1).Where(r => House.Now.Rooms[r] != null && r != Night.Now.Bedroom && r != NightRing.Ritual).OrderByDescending(r => House.Now.Way(r, Night.Now.Bedroom).Count).First();
        await hands.Step("a horn", async () =>
        {
            House.Now.Bring(NightHands.Inside(away));
            await hands.Wait(1f);
            Catch(me);
            await Wait(hands, () => Since(me) > 3f, 8f, "the ride");
            hands.Shoot("ride");
            Hunter.Now.Scare(100f);
            hands.Must(Hunter.Now.HoldsMe, "the demon alone was scared and the minion let go");
            Minions.Now.Scare(Crew.Now.At(me), Tools.HornReach);
            await hands.Wait(0.4f);
            hands.Must(!Hunter.Now.HoldsMe && NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f, $"held {Hunter.Now.HoldsMe}, control {NightHands.Mine.HasControl}, seated {NightHands.Mine.Seated:0.0}");
            return $"free in {NightHands.Name(NightHands.Here)} at {NightHands.At.At:0.0}";
        });
        await hands.Step("over the floor to a hook", async () =>
        {
            House.Now.Bring(NightHands.Inside(away));
            await hands.Wait(1f);
            Catch(me);
            float begun = Time.time, worst = 0f;
            var (rooms, sheet) = (new List<int>(), new List<Texture2D>());
            await Wait(hands, () =>
            {
                float since = Since(me);
                if (since > 1f && Hunter.Now.State.Scared <= 0f) Hunter.Now.Scare(100f);
                if (since < 1.6f) return Night.Now.IsTied(me);
                if (!rooms.Contains(NightHands.Here)) rooms.Add(NightHands.Here);
                worst = Mathf.Max(worst, Flat(NightHands.Mine.transform.position, House.Now.World(Minions.Now.At(me))));
                if (sheet.Count < 12 && since > 1.7f + sheet.Count * 0.5f) sheet.Add(Render(Crew.Now.View, 420, 280));
                return Night.Now.IsTied(me);
            }, 60f, "the hook");
            float took = Time.time - begun;
            Sheet(sheet, 4, "ropes_ride");
            await hands.Wait(1f);
            hands.Shoot("own hook");
            MustHangWell(hands, me, away);
            hands.Must(NightHands.Here == NightTied.Now.HookOf(me).Room, $"he is in {NightHands.Name(NightHands.Here)} and his hook is not");
            return $"{took:0.0} s from the grab, through {string.Join(", ", rooms.Select(NightHands.Name))}, never further than {worst:0.0} m from the minion; {Night.Now.State.Phase}";
        });
    });

    public static Task<string> Hooks(float seconds) => Play("ropes_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).ToArray();
        House.Now.Bring(NightHands.Inside(Night.Now.Bedroom));
        // They have no name without somebody behind them.
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        far = others.ToDictionary(b => b, b => new RoomSpot(NightRing.Hall, new Vector3(-3f + b, 0.03f, 7f)));
        for (int i = 0; i < 40; i++) await Frame(hands);
        await hands.Step("two at once, and a third", async () =>
        {
            foreach (int body in others)
            {
                Catch(body);
                await Wait(hands, () => Since(body) > 0.2f, 4f, "the minion");
            }
            Hunter.Now.Scare(200f);
            int most = Minions.Now.State.Rides.Count;
            await Wait(hands, () => others.All(Night.Now.IsTied), 60f, "all three on a hook");
            foreach (int body in others) MustHangWell(hands, body, NightRing.Hall);
            hands.Must(others.Select(b => NightTied.Now.HookOf(b)).Distinct().Count() == others.Length, "two hang on the same hook");
            for (float t = Time.time + 1.5f; Time.time < t;) await Frame(hands);
            var pictures = new List<Texture2D>();
            // A room is only drawn when somebody is in it.
            foreach (bool isNear in new[] { false, true })
                foreach (int body in others)
                {
                    House.Now.Bring(NightHands.FreeAt(NightTied.Now.HookOf(body).Room, Before(body)));
                    for (int i = 0; i < 10; i++) await Frame(hands);
                    pictures.Add(Hung(body, isNear));
                }
            Sheet(pictures, 3, "ropes_hooks");
            return $"{most} rides together, in {string.Join(", ", others.Select(b => NightHands.Name(NightTied.Now.HookOf(b).Room)))}, {Night.Now.State.Phase}";
        });
        await hands.Step("a friend gets one down", async () =>
        {
            int one = others[0];
            Transform below = NightTied.Now.HookOf(one).transform;
            House.Now.Bring(NightHands.FreeAt(NightTied.Now.HookOf(one).Room, Before(one)));
            for (int i = 0; i < 10; i++) await Frame(hands);
            // Loose he stands where he hung.
            far[one] = NightTied.Now.SpotOf(one);
            Object.FindAnyObjectByType<Freer>().Begin(one);
            float begun = Time.time;
            bool isShot = false;
            await Wait(hands, () =>
            {
                if (!isShot && Time.time > begun + 1.8f) (isShot, _) = (true, Save(See(below.TransformPoint(1.6f, 1.5f, 1.3f), below.TransformPoint(0f, 1f, 0.5f), 65f, 640, 480), "ropes_friend"));
                return !Night.Now.IsTied(one);
            }, 8f, "loose");
            float took = Time.time - begun;
            for (float t = Time.time + 2f; Time.time < t;) await Frame(hands);
            hands.Must(NightHands.Mine.Seated == 0f && NightHands.Mine.HasControl, "the friend cannot walk");
            return $"after {took:0.0} s";
        });
        far.Clear();
    });

    public static Task<string> Over(float seconds) => Play("ropes_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).ToArray();
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        far = others.ToDictionary(b => b, b => new RoomSpot(NightRing.Hall, new Vector3(-3f + b, 0.03f, 7f)));
        for (int i = 0; i < 40; i++) await Frame(hands);
        await hands.Step("everybody on a hook, and the night goes on", async () =>
        {
            foreach (int body in others) if (!Night.Now.IsTied(body)) Night.Now.Tie(body);
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            for (float t = Time.time + 1f; Time.time < t;) await Frame(hands);
            Catch(me);
            await Wait(hands, () => Night.Now.IsTied(me), 60f, "his hook");
            for (float t = Time.time + 4f; Time.time < t;) await Frame(hands);
            hands.Must(Night.Now.State.Phase == NightPhase.Out && Night.Now.State.Tied == 15, $"{Night.Now.State.Phase}, tied {Night.Now.State.Tied}");
            float took = await hands.PullLoose();
            hands.Must(Night.Now.State.Phase == NightPhase.Out, $"{Night.Now.State.Phase} after he got loose");
            return $"loose after {took:0.0} s, the others still hang";
        });
        far.Clear();
    });

    // Alone, with the keys of the keyboard: once from a hook and once from a cross.
    public static Task<string> Loose(float seconds) => Play("ropes_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        far = new Dictionary<int, RoomSpot>();
        foreach (HangKind kind in new[] { HangKind.Hook, HangKind.Cross })
            await hands.Step($"loose from a {kind}", async () =>
            {
                House.Now.Bring(NightHands.Inside(NightRing.Hall));
                await hands.Wait(1f);
                // After two of the other kind it has to be this one.
                Of<int[]>(Night.Now, "crosses")[me] = kind == HangKind.Cross ? -2 : 2;
                Night.Now.State.Lives[me] = NightRules.Lives;
                Catch(me);
                var sheet = new List<Texture2D>();
                await Wait(hands, () =>
                {
                    if (Since(me) > 1f && Him.Scared <= 0f) Hunter.Now.Scare(100f);
                    MinionRide ride = Minions.Now.State.Rides.Find(r => r.Body == me);
                    if (ride != null && ride.Hung > sheet.Count * 0.2f && sheet.Count < 12) sheet.Add(Render(Crew.Now.View, 420, 280));
                    return Night.Now.IsTied(me);
                }, 60f, "the ride");
                Sheet(sheet, 4, $"ropes_up_{kind}");
                await hands.Wait(3f);
                Hook hook = NightTied.Now.HookOf(me);
                hands.Must(hook.Kind == kind, $"he hangs on a {hook.Kind}");
                hands.Must(Night.Now.State.Phase == NightPhase.Out, $"{Night.Now.State.Phase}: alone the night has to go on");
                hands.Shoot($"hangs {kind}");
                Knots knots = Object.FindAnyObjectByType<Knots>();
                await hands.Down(Do.Left);
                await hands.Wait(1f);
                hands.Shoot($"pulls {kind}");
                await hands.Up();
                await hands.Wait(1f);
                float worn = knots.State.Worn[me];
                hands.Must(worn > 0f && worn < 1f, $"one pull wore {worn:0.00} strands");
                float took = await hands.PullLoose();
                hands.Must(took > 7f && took < 25f, $"it took {took:0.0} s");
                await hands.Wait(1f);
                hands.Shoot($"lands {kind}");
                await hands.Until("him to stand on his feet", () => NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f && !NightHands.Mine.IsTied, 6f);
                await hands.WalkTo(NightHands.Inside(NightHands.Here), 0.4f);
                return $"in {NightHands.Name(hook.Room)}, after {took:0.0} s, and he walks";
            });
    });

    static bool Save(Texture2D picture, string name)
    {
        Sheet(new List<Texture2D> { picture }, 1, name);
        return true;
    }
}
