using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The guests of the crypt who wake up, in the real castle, with sheets of moments: bash AgentScripts/trial.sh Night TryCrypt TryCrypt.Moves "[300]" 330. Also Rules and Own.
public static class TryCrypt
{
    const string Log = "Temp/Shots/crypt.txt", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const int Crypt = NightRing.Crypt;

    static bool isLit = true;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);
    static void Put(object to, string name, object value) => (to.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {to.GetType().Name}")).SetValue(to, value);
    static object Call(object on, string name, params object[] with) => (on.GetType().GetMethod(name, Hidden) ?? throw new Exception($"no {name} in {on.GetType().Name}")).Invoke(on, with);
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
            (lamp.type, lamp.range, lamp.intensity, lamp.enabled) = (LightType.Point, 6f, 1.6f, false);
        }
        Light light = eye.GetComponentInChildren<Light>();
        eye.fieldOfView = zoom;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        light.enabled = isLit;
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

    // ---- Others, as if each played on another computer. In places of the crypt.

    static readonly Dictionary<int, BodyState> far = new Dictionary<int, BodyState>();
    static readonly Dictionary<int, int> farRoom = new Dictionary<int, int>();
    static CryptSleepers crypt;
    static VampireRules rules;
    static Transform Room => crypt.Room.transform;
    static Vampire One(int i) => crypt.State.Guests[i];
    static VampireLook Look(int i) => crypt.Looks[i];

    static async Task Frame(NightHands hands)
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        foreach ((int body, BodyState state) in far)
        {
            if (!playing.Contains(body)) playing.Add(body);
            Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = farRoom.TryGetValue(body, out int room) ? room : Crypt, Body = state, Him = new RoomSpot(-1, Vector3.zero) });
        }
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        await hands.Frame();
    }

    static async Task Pass(NightHands hands, float seconds)
    {
        for (float t = Time.time + seconds; Time.time < t;) await Frame(hands);
    }

    static async Task Until(NightHands hands, Func<bool> isSo, float most, string what)
    {
        for (float t = Time.time + most; !isSo(); await Frame(hands)) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
    }

    static async Task Begin(NightHands hands)
    {
        crypt = Object.FindAnyObjectByType<CryptSleepers>();
        far.Clear();
        farRoom.Clear();
        House.Now.Bring(NightHands.Inside(Crypt));
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        for (int i = 0; i < 30; i++) await Frame(hands);
        rules = (VampireRules)typeof(CryptSleepers).GetProperty("Rules", Hidden).GetValue(crypt);
    }

    static Vector3 World(Vector3 place) => Room.TransformPoint(place);

    // From a place beside the bed; x is towards the side where he gets out.
    static Vector3 Beside(int i, float x, float y, float z)
    {
        VampireBed bed = crypt.Beds[i];
        return World(bed.At + bed.Way * new Vector3(x * bed.Aside, y, z));
    }

    static void Stand(int body, Vector3 place, float turn = 0f, Vector3 speed = default) => far[body] = new BodyState { Place = place, Turn = turn, Speed = speed, Wish = speed };

    static async Task Film(NightHands hands, string name, float[] when, Func<float> since, Func<int, Texture2D> see, int across = 4)
    {
        var sheet = new List<Texture2D>();
        foreach (float at in when)
        {
            for (float t = Time.time + 12f; since() < at; await Frame(hands)) if (Time.time > t) throw new NightHands.Trouble($"{name}: {at} never came, it is {since():F2}");
            sheet.Add(see(sheet.Count));
        }
        Sheet(sheet, across, "crypt_" + name);
    }

    static int Other => Enumerable.Range(0, Crew.Most).First(b => b != NightHands.Me);

    // Which: the sleeper that is looked at.
    public static Task<string> Moves(float seconds, int which) => Play("crypt_", seconds, false, async hands =>
    {
        await Begin(hands);
        int body = Other;
        Vector3 stands = crypt.Beds[which].Beside + crypt.Beds[which].Way * new Vector3(crypt.Beds[which].Aside * 0.4f, 0f, 3f);
        Stand(body, stands);
        await Pass(hands, 1f);
        await hands.Step("asleep", async () =>
        {
            await Film(hands, "asleep", new[] { 0f, 0f, 0f, 0f }, () => 1f, k => See(k switch { 0 => Beside(which, 1.5f, 1.7f, 2.2f), 1 => Beside(which, -1.6f, 1.7f, 2.2f), 2 => Beside(which, 0.3f, 1.9f, 3.3f), _ => Beside(which, 0.9f, 1.6f, 0.9f) }, Beside(which, 0f, 0.8f, 0.8f), 60f, 700, 525), 2);
            return "";
        });
        await hands.Step("sniffs", async () =>
        {
            rules.Ring(which, body, 1);
            await Film(hands, "sniffs", new[] { 0.05f, 0.2f, 0.35f, 0.5f, 0.7f, 1.1f, 1.7f, 2.3f, 2.9f, 3.6f, 4.4f, 5.3f }, () => One(which).Mood == VampireMood.Sniffs ? One(which).Since : 99f, k => See(Beside(which, 1.35f, 1.55f, 1.9f), Beside(which, 0f, 1.1f, 0.9f), 55f, 560, 420));
            await Until(hands, () => One(which).Mood == VampireMood.Sleeps && One(which).Since > 1.2f, 4f, "sleeping again");
            return "slept again, nobody moved";
        });
        await hands.Step("wakes", async () =>
        {
            rules.Ring(which, body, 1);
            hands.Must(One(which).Mood == VampireMood.Wakes, "does not wake: " + One(which).Mood);
            await Film(hands, "wakes", new[] { 0.1f, 0.25f, 0.4f, 0.55f, 0.9f, 1.3f, 1.5f, 1.65f, 1.8f, 1.95f, 2.1f, 2.25f, 2.4f, 2.6f, 2.9f, 3.25f }, () => One(which).Mood == VampireMood.Wakes ? One(which).Since : 99f, k => See(Beside(which, 2.1f, 1.5f, 2.6f), Beside(which, 0.35f, 0.9f, 0.9f), 52f, 560, 420));
            return "";
        });
        await hands.Step("hunts", async () =>
        {
            await Until(hands, () => One(which).Mood == VampireMood.Hunts, 3f, "hunting");
            float begun = Time.time;
            // Away from him, round the desk.
            Vector3 around = new Vector3(0f, 0f, 0f);
            var sheet = new List<Texture2D>();
            float angle = Mathf.Atan2(stands.x, stands.z), next = 0f;
            while (Time.time - begun < 3.4f && One(which).Mood == VampireMood.Hunts)
            {
                angle += Time.deltaTime * 1.35f;
                Vector3 place = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 2.5f, way = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
                Stand(body, place, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, way * 3.4f);
                await Frame(hands);
                if (Time.time - begun < next || sheet.Count >= 16) continue;
                next += 0.12f;
                Vector3 him = World(One(which).At), on = Quaternion.Euler(0f, One(which).Turn + Room.eulerAngles.y, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, on);
                sheet.Add(sheet.Count < 8 ? See(him + side * 2.2f + Vector3.up * 1.2f, him + Vector3.up * 0.95f, 52f, 560, 420) : See(him + on * 2.1f + side * 0.3f + Vector3.up * 1.5f, him + Vector3.up * 1.1f, 52f, 560, 420));
            }
            Sheet(sheet, 4, "crypt_hunts");
            return $"{One(which).Mood}";
        });
        await hands.Step("bites", async () =>
        {
            Stand(body, One(which).At + Quaternion.Euler(0f, One(which).Turn, 0f) * Vector3.forward * 1.6f, One(which).Turn + 160f);
            await Until(hands, () => One(which).Mood == VampireMood.Bites, 6f, "a bite");
            await Film(hands, "bites", new[] { 0.05f, 0.15f, 0.25f, 0.32f, 0.4f, 0.5f, 0.7f, 0.95f, 1.12f, 1.22f, 1.35f, 1.55f }, () => One(which).Mood == VampireMood.Bites ? One(which).Since : 99f, k =>
            {
                Vector3 him = World(One(which).At), on = Quaternion.Euler(0f, One(which).Turn + Room.eulerAngles.y, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, on);
                return See(him + on * 0.3f - side * 1.6f + Vector3.up * 1.55f, him + on * 0.25f + Vector3.up * 1.25f, 50f, 560, 420);
            });
            hands.Must(BloodTrail.Now.IsPale(body), "not pale");
            return "pale";
        });
        await hands.Step("goes back", async () =>
        {
            var sheet = new List<Texture2D>();
            for (float next = Time.time + 0.4f; One(which).Mood == VampireMood.Returns; await Frame(hands))
            {
                if (Time.time < next || sheet.Count >= 8) continue;
                next += 0.3f;
                Vector3 him = World(One(which).At), on = Quaternion.Euler(0f, One(which).Turn + Room.eulerAngles.y, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, on);
                sheet.Add(See(him + on * 1.7f + side * (sheet.Count % 2 == 0 ? 1.2f : -1.2f) + Vector3.up * 1.4f, him + Vector3.up, 55f, 560, 420));
            }
            Sheet(sheet, 4, "crypt_returns");
            await Film(hands, "liesdown", new[] { 0.1f, 0.5f, 0.9f, 1.2f, 1.5f, 1.8f, 2.2f, 2.6f }, () => One(which).Mood == VampireMood.LiesDown ? One(which).Since : 99f, k => See(Beside(which, 2.1f, 1.5f, 2.6f), Beside(which, 0.35f, 0.9f, 0.9f), 52f, 560, 420));
            await Until(hands, () => !Look(which).IsAwake, 3f, "asleep");
            return "asleep";
        });
        await hands.Step("lid", async () =>
        {
            crypt.ShutLid(which);
            await Film(hands, "lid", new[] { 0.1f, 0.2f, 0.3f, 0.6f, 12f, 23.4f }, () => One(which).Mood == VampireMood.Shut ? One(which).Since : 99f, k => See(k % 2 == 0 ? Beside(which, 1.5f, 1.7f, 2.2f) : Beside(which, -1.5f, 1.7f, 2f), Beside(which, 0f, 0.8f, 0.8f), 58f, 700, 525), 3);
            return "";
        });
        far.Clear();
    });

    // What the victim sees, with the lamps of the game alone.
    public static Task<string> Own(float seconds, int which) => Play("crypt_", seconds, false, async hands =>
    {
        await Begin(hands);
        isLit = false;
        int me = NightHands.Me;
        VampireBed bed = crypt.Beds[which];
        await hands.Step("own", async () =>
        {
            House.Now.Bring(new RoomSpot(Crypt, bed.At + bed.Way * new Vector3(bed.Aside * 1.1f, 0f, 2.5f), 0f));
            await hands.Wait(0.4f);
            NightHands.LookAt(Beside(which, 0f, 1.1f, 0.6f));
            rules.Rob(which, me, 1);
            var sheet = new List<Texture2D>();
            float[] when = { 0.02f, 0.4f, 0.7f, 1.2f, 1.7f, 2.1f, 2.5f, 3.2f };
            foreach (float at in when)
            {
                while (One(which).Mood == VampireMood.Wakes && One(which).Since < at) await Frame(hands);
                sheet.Add(Render(Crew.Now.View, 560, 420));
            }
            await Until(hands, () => One(which).Mood == VampireMood.Bites, 8f, "a bite");
            foreach (float at in new[] { 0.05f, 0.15f, 0.25f, 0.33f, 0.5f, 0.9f, 1.25f, 1.55f })
            {
                while (One(which).Mood == VampireMood.Bites && One(which).Since < at) await Frame(hands);
                sheet.Add(Render(Crew.Now.View, 560, 420));
            }
            Sheet(sheet, 4, "crypt_own");
            hands.Must(BloodTrail.Now.IsPale(me), "not pale");
            for (int i = 0; i < 3; i++)
            {
                hands.Shoot("haze " + i);
                await hands.Wait(1.2f);
            }
            return $"bitten, {BloodTrail.Now.State.Spots.Count} drops";
        });
        isLit = true;
    });

    static async Task Quiet(NightHands hands)
    {
        far.Clear();
        farRoom.Clear();
        foreach (int b in Crew.Now.Playing) if (b != NightHands.Me) Crew.Now.Bodies[b].transform.position = Vector3.down * 500f;
        Of<List<int>>(Crew.Now, "playing").RemoveAll(b => b != NightHands.Me);
        House.Now.Bring(NightHands.Inside(Crypt));
        BloodTrail.Now.Clean();
        rules.Reset();
        await hands.Wait(1.4f);
    }

    // Every case that is decided by the rules, with the real castle around it.
    public static Task<string> Cases(float seconds) => Play("crypt_", seconds, false, async hands =>
    {
        await Begin(hands);
        int me = NightHands.Me, a = Other, b = Enumerable.Range(0, Crew.Most).Last(x => x != me && x != a);
        Vector3 Near(int i, float z) => crypt.Beds[i].Beside + crypt.Beds[i].Way * new Vector3(0f, 0f, z);

        await hands.Step("somebody moves", async () =>
        {
            Stand(a, Near(1, 1.5f));
            await Pass(hands, 0.5f);
            rules.Ring(1, a, 1);
            await Pass(hands, 1.4f);
            hands.Must(One(1).Mood == VampireMood.Sniffs, "awake although nobody moved");
            Stand(a, Near(1, 1.6f), 0f, Vector3.right * 2.5f);
            await Until(hands, () => One(1).Mood == VampireMood.Wakes, 1.5f, "waking of a step");
            return $"after {One(1).Turns} moods";
        });
        await Quiet(hands);
        await hands.Step("crouching away", async () =>
        {
            Stand(a, Near(1, 3.2f));
            await Pass(hands, 0.5f);
            rules.Ring(1, a, 1);
            BodyState low = new BodyState { Place = Near(1, 3.4f), Crouched = 1f, Speed = Vector3.right * 1.3f };
            far[a] = low;
            await Pass(hands, 6f);
            hands.Must(One(1).Mood == VampireMood.Sleeps, "woke of somebody who crouched: " + One(1).Mood);
            return "sleeps on";
        });
        await Quiet(hands);
        await hands.Step("how many", async () =>
        {
            Stand(a, Near(1, 2f));
            for (int i = 0; i < 6; i++) rules.Rob(i, a, 2);
            int two = crypt.State.Guests.Count(g => g.IsUp), sit = crypt.State.Guests.Count(g => g.Mood == VampireMood.Sniffs);
            rules.Reset();
            for (int i = 0; i < 6; i++) rules.Rob(i, a, 4);
            int four = crypt.State.Guests.Count(g => g.IsUp);
            hands.Must(two == 1 && sit == 5 && four == 2, $"{two} up, {sit} sit, {four} up with four");
            await Pass(hands, 0.1f);
            return $"with two players {two}, with four {four}";
        });
        await Quiet(hands);
        await hands.Step("out of the room", async () =>
        {
            Stand(a, Near(1, 2.4f));
            await Pass(hands, 0.4f);
            rules.Rob(1, a, 1);
            await Until(hands, () => One(1).Mood == VampireMood.Hunts, 5f, "the hunt");
            Vector3 door = House.Now.PortOf(Crypt, NightRing.Previous).At;
            Stand(a, door + Vector3.right * 1f, 270f, Vector3.left * 4f);
            await Pass(hands, 0.6f);
            farRoom[a] = NightRing.Hall;
            Stand(a, Vector3.zero);
            await Until(hands, () => One(1).Mood == VampireMood.Seeks, 1f, "the search");
            await Until(hands, () => One(1).Since > 1f, 8f, "a place to stand");
            float left = (One(1).At - door).magnitude;
            await Until(hands, () => One(1).Mood == VampireMood.Sleeps, 25f, "his bed again");
            return $"stood {left:F1} m from the door, and is in bed again";
        });
        await Quiet(hands);
        await hands.Step("hides", async () =>
        {
            Stand(a, Near(1, 2.4f));
            await Pass(hands, 0.4f);
            rules.Rob(1, a, 1);
            await Until(hands, () => One(1).Mood == VampireMood.Hunts, 5f, "the hunt");
            HidePlace place = Room.GetComponentsInChildren<HidePlace>(true).First(h => h.Leaf != null);
            Hunter.Now.State.Hidden[a] = Of<HunterCastle>(Hunter.Now, "castle").CodeOf(place);
            Stand(a, Room.InverseTransformPoint(place.transform.position), place.transform.eulerAngles.y - Room.eulerAngles.y);
            await Until(hands, () => One(1).Mood == VampireMood.Seeks && One(1).Since > 1.2f, 10f, "standing before it");
            Vector3 him = World(One(1).At), on = Quaternion.Euler(0f, One(1).Turn + Room.eulerAngles.y, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, on);
            float before = (One(1).At - Room.InverseTransformPoint(place.transform.position)).magnitude;
            await Film(hands, "seeks", new[] { 1.3f, 1.5f, 1.8f, 2.1f, 2.4f, 2.7f, 3f, 3.3f }, () => One(1).Mood == VampireMood.Seeks ? One(1).Since : 99f, k => See(him + side * 1.9f - on * 0.3f + Vector3.up * 1.6f, him + on * 0.3f + Vector3.up * 1.1f, 55f, 560, 420));
            await Until(hands, () => One(1).Mood == VampireMood.Returns, 4f, "giving up");
            Hunter.Now.State.Hidden[a] = -1;
            return $"{before:F1} m before {place.name}, never opened it";
        });
        await Quiet(hands);
        await hands.Step("torch", async () =>
        {
            RoomSpot at = new RoomSpot(Crypt, Near(1, 2.6f), 0f);
            House.Now.Bring(at);
            Bags.Now.Give(me, Good.Torch);
            Tools.Now.State.Lit |= 1 << me;
            await hands.Wait(0.4f);
            hands.Must(Tools.Now.IsLit(me), "the torch does not burn");
            rules.Rob(1, me, 1);
            while (One(1).Mood == VampireMood.Wakes) { NightHands.LookAt(World(One(1).At) + Vector3.up * 1.3f); await Frame(hands); }
            float begun = Time.time;
            var sheet = new List<Texture2D>();
            while (One(1).Mood is VampireMood.Hunts or VampireMood.Cowers)
            {
                hands.Must(Time.time - begun < 12f, "the light does not help");
                NightHands.LookAt(World(One(1).At) + Vector3.up * 1.3f);
                await Frame(hands);
                if (One(1).Mood == VampireMood.Cowers && sheet.Count < 8 && One(1).Since > sheet.Count * 0.35f) sheet.Add(sheet.Count % 2 == 0 ? Render(Crew.Now.View, 560, 420) : See(World(One(1).At) + Room.right * 1.7f + Vector3.up * 1.5f, World(One(1).At) + Vector3.up, 55f, 560, 420));
            }
            Sheet(sheet, 4, "crypt_cowers");
            hands.Must(One(1).Mood == VampireMood.Returns && !BloodTrail.Now.IsPale(me), "he got through: " + One(1).Mood);
            return $"gave up after {Time.time - begun:F1} s of light {One(1).Lit:F1}";
        });
        Tools.Now.State.Lit = 0;
        await Quiet(hands);
        await hands.Step("both arms full", async () =>
        {
            Stand(a, Near(1, 2f));
            await Pass(hands, 0.4f);
            Bags.Now.Give(a, Good.Skeleton);
            hands.Must(Bags.Now.IsLaden(a), "not laden");
            rules.Rob(1, a, 1);
            await Until(hands, () => BloodTrail.Now.IsPale(a), 8f, "the bite");
            hands.Must(!Bags.Now.IsLaden(a), "still has it");
            return "it fell, he is pale";
        });
        await hands.Step("pale is safe", async () =>
        {
            await Until(hands, () => One(1).Mood == VampireMood.Sleeps, 15f, "his bed");
            hands.Must(One(1).Rings == 0, "not full");
            rules.Rob(3, a, 1);
            await Until(hands, () => One(3).Mood == VampireMood.Returns, 12f, "going back");
            hands.Must(BloodTrail.Now.State.Bites[a] == 1, "bitten twice");
            return "bitten once";
        });
        await Quiet(hands);
        await hands.Step("he comes in", async () =>
        {
            Stand(a, Near(1, 4f));
            await Pass(hands, 0.4f);
            rules.Rob(1, a, 1);
            rules.Ring(4, a, 1);
            await Until(hands, () => One(1).Mood == VampireMood.Hunts, 5f, "the hunt");
            (Hunter.Now.State.Mood, Hunter.Now.State.At) = (HunterMood.Wanders, new RoomSpot(Crypt, House.Now.PortOf(Crypt, NightRing.Next).At));
            await Until(hands, () => One(1).Mood == VampireMood.Returns && One(4).Mood == VampireMood.Sleeps, 0.5f, "fear");
            await Until(hands, () => One(1).Mood == VampireMood.Sleeps, 9f, "his bed");
            rules.Ring(2, a, 1);
            await Pass(hands, 0.2f);
            hands.Must(crypt.State.Guests.All(g => g.Mood == VampireMood.Sleeps), "somebody is awake while he is there");
            Hunter.Now.State.Mood = HunterMood.Away;
            return "everybody in bed";
        });
        await Quiet(hands);
        await hands.Step("midnight", async () =>
        {
            Stand(a, Near(1, 4f));
            await Pass(hands, 0.4f);
            rules.Rob(1, a, 1);
            await Until(hands, () => One(1).Mood == VampireMood.Hunts, 5f, "the hunt");
            Night.Now.State.Dead |= 1 << a;
            await Until(hands, () => One(1).Mood == VampireMood.Seeks, 0.5f, "letting go of a dead one");
            Night.Now.State.Dead = 0;
            Night.Now.State.Phase = NightPhase.Demon;
            await Pass(hands, 0.2f);
            string mood = One(1).Mood.ToString();
            Night.Now.State.Phase = NightPhase.Out;
            hands.Must(mood == "Returns", "goes on at midnight: " + mood);
            return "back to bed";
        });
        await Quiet(hands);
        await hands.Step("the rich bed", async () =>
        {
            BagThing rich = Bags.Now.State.Things.Find(t => t.At.Room == Crypt && t.Extra == 15);
            hands.Must(rich != null, "nothing there");
            int whose = Enumerable.Range(0, 6).OrderBy(i => (crypt.Beds[i].At - rich.At.At).sqrMagnitude).First();
            LootThing thing = Bags.Now.ThingOf(rich.Id);
            Tell($"  {rich.What} of {BagRules.WorthOf(rich)} at bed {whose}, {thing.Bounds.size:F2}");
            House.Now.Bring(new RoomSpot(Crypt, Near(whose, 0.6f)));
            await hands.Wait(0.6f);
            See0(whose);
            string said = await hands.Take(rich.Id);
            await hands.Wait(0.3f);
            hands.Must(One(whose).Mood == VampireMood.Wakes && One(whose).Prey == me, "he sleeps on: " + One(whose).Mood);
            await hands.Click(Look(whose).Lid);
            await hands.Wait(0.2f);
            hands.Must(One(whose).Mood == VampireMood.Shut, "not shut in: " + One(whose).Mood);
            return $"taken ({said}), and pushed down again";
        });
        void See0(int i) => Sheet(new List<Texture2D> { See(Beside(i, 1.2f, 1.7f, 2.6f), Beside(i, 0f, 0.8f, 1.1f), 55f, 800, 600), See(Beside(i, 0.2f, 1.7f, 2.9f), Beside(i, 0f, 0.8f, 1.1f), 55f, 800, 600) }, 2, "crypt_rich");
        await Quiet(hands);
        await hands.Step("a cord", async () =>
        {
            Vector3 middle = Vector3.Lerp(crypt.From[1], crypt.To[1], 0.3f);
            House.Now.Bring(new RoomSpot(Crypt, new Vector3(middle.x, 0f, middle.z)));
            await hands.Wait(0.3f);
            hands.Must(One(1).Mood == VampireMood.Sniffs && crypt.State.Rings[1] == 1, $"{One(1).Mood}, {crypt.State.Rings[1]} rings");
            return "he sits up";
        });
    });

    // The demon goes after the drops, through two rooms.
    public static Task<string> Trail(float seconds) => Play("crypt_", seconds, true, async hands =>
    {
        await Begin(hands);
        int a = Other;
        await hands.Step("trail", async () =>
        {
            Vector3 from = new Vector3(-5.8f, 0f, 1.9f);
            Stand(a, from);
            await Pass(hands, 0.3f);
            BloodTrail.Now.Bleed(a);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 4f)
            {
                Stand(a, Vector3.Lerp(from, new Vector3(5.8f, 0f, 1.9f), t), 90f, Vector3.right * 2.7f);
                await Frame(hands);
            }
            int drops = BloodTrail.Now.State.Spots.Count;
            farRoom[a] = NightRing.Hall;
            Stand(a, Vector3.zero);
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            House.Now.Bring(NightHands.Inside(Crypt));
            Sheet(new List<Texture2D> { See(World(new Vector3(-6f, 1.7f, 1.9f)), World(new Vector3(-2f, 0f, 1.9f)), 60f, 900, 600), See(World(new Vector3(-3.5f, 1.2f, 2.6f)), World(new Vector3(-3f, 0f, 1.9f)), 60f, 900, 600) }, 2, "crypt_trail");
            Hunter.Now.LetGo(0);
            Hunter.Now.State.Mood = HunterMood.Wanders;
            Hunter.Now.State.At = new RoomSpot(Crypt, new Vector3(-5f, 0f, 2.2f), 270f);
            Hunter.Now.State.Hidden[NightHands.Me] = Of<HunterCastle>(Hunter.Now, "castle").CodeOf(Room.GetComponentsInChildren<HidePlace>(true).First(h => h.Leaf != null));
            var path = new List<string>();
            for (int k = 0; k < 24; k++)
            {
                path.Add($"{Hunter.Now.State.Mood.ToString()[0]}{Hunter.Now.State.At.Room}:{Hunter.Now.State.At.At.x:F1}");
                await Pass(hands, 0.7f);
            }
            return $"{drops} drops; he: {string.Join(" ", path)}";
        });
    });
}
