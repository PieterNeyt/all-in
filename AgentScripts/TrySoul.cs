using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The soul in its cage, freed alone and by four, and its flight, with sheets of moments: bash AgentScripts/trial.sh Night TrySoul TrySoul.All "[400]" 420. Also Cage, Four, Flight and Calm.
public static class TrySoul
{
    const string Log = "Temp/Shots/soul.txt", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);
    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
    // Not kept: those are the settings of whoever plays on this computer.
    static void Set(Setting one, int value) => typeof(Setting).GetField("value", Hidden).SetValue(one, value);
    static void Go(EndStage stage) => typeof(LastDay).GetMethod("Go", Hidden).Invoke(LastDay.Now, new object[] { stage });
    static SoulCage Soul => SoulCage.Now;
    static SoulFlight Flown => Object.FindAnyObjectByType<SoulFlight>();

    static async Task<string> Play(float seconds, Func<NightHands, Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        (int calm, int few) = (Settings.CalmCamera.Value, Settings.FewFlashes.Value);
        var hands = new NightHands("Temp/Shots/soul_", seconds, Tell);
        try
        {
            await hands.Step("begin", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
                Application.runInBackground = true;
                Hunter.Now.enabled = false;
                Night.Now.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 20f);
                return "out";
            });
            Time.captureDeltaTime = 1f / 30f;
            await play(hands);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            (Time.captureDeltaTime, AudioListener.volume) = (0f, loud);
            Set(Settings.CalmCamera, calm);
            Set(Settings.FewFlashes, few);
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

    static Camera eye;

    static Texture2D See(Vector3 from, Vector3 to, float zoom, int wide, int high)
    {
        if (eye == null)
        {
            eye = new GameObject("eye of the trial").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            (eye.enabled, eye.nearClipPlane) = (false, 0.03f);
        }
        eye.fieldOfView = zoom;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        return Render(eye, wide, high);
    }

    // When everything has moved: before that the view still hangs on his head.
    static IEnumerator AtEnd(Action what)
    {
        yield return new WaitForEndOfFrame();
        what();
    }

    static async Task Frame(NightHands hands, Action atEnd = null)
    {
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        if (atEnd != null) Crew.Now.StartCoroutine(AtEnd(atEnd));
        await hands.Frame();
    }

    static async Task For(NightHands hands, float seconds) { for (float t = Time.time + seconds; Time.time < t;) await Frame(hands); }

    static Vector3 In(float x, float y, float z) => Soul.All.TransformPoint(x, y, z);

    static async Task Before(NightHands hands, float far)
    {
        Go(EndStage.Mirror);
        Transform room = House.Now.Rooms[Soul.Room].transform;
        House.Now.Bring(new RoomSpot(Soul.Room, room.InverseTransformPoint(In(0f, 0f, far)), Soul.transform.localEulerAngles.y + 180f));
        await For(hands, 0.4f);
        Crew.Now.Mine.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Soul.All.position - Crew.Now.Mine.transform.position, Vector3.up));
        for (int i = 0; i < 4; i++) await Frame(hands);
    }

    public static Task<string> All(float seconds) => Play(seconds, async hands =>
    {
        await Caged(hands);
        await Freed(hands, 1);
        await Flies(hands, "flight");
    });

    public static Task<string> Cage(float seconds) => Play(seconds, async hands => { await Caged(hands); await Freed(hands, 1); });
    public static Task<string> Flight(float seconds) => Play(seconds, async hands => { await Before(hands, 1.7f); Soul.State.Free = 3f; await For(hands, 1f); await Flies(hands, "flight"); });
    public static Task<string> Calm(float seconds) => Play(seconds, async hands =>
    {
        Set(Settings.CalmCamera, 1);
        Set(Settings.FewFlashes, 1);
        await Before(hands, 1.7f);
        Soul.State.Free = 3f;
        await For(hands, 1f);
        await Flies(hands, "calm");
    });
    public static Task<string> Four(float seconds) => Play(seconds, async hands => await Freed(hands, 4));

    static Task Caged(NightHands hands) => hands.Step("the cage", async () =>
    {
        await Before(hands, 1.7f);
        var sheet = new List<Texture2D>();
        await For(hands, 2f);
        foreach ((float x, float y, float z, float at, float zoom) in new[] { (0f, 1.65f, 1.7f, 1.5f, 60f), (1.6f, 1.6f, 1.5f, 1.5f, 55f), (-1.4f, 1.2f, 1.8f, 1.5f, 55f), (0.1f, 1.7f, 0.95f, 1.72f, 40f), (-2.5f, 1.65f, 4.6f, 1.6f, 60f), (0.4f, 0.5f, 1.5f, 1.5f, 60f) })
            await Frame(hands, () => sheet.Add(See(In(x, y, z), In(0f, at, 0f), zoom, 800, 600)));
        await Frame(hands);
        Sheet(sheet, 3, "soul_cage");
        var said = new List<string>();
        int last = Soul.State.Said;
        var words = Of<SoulWords>(Soul, "words");
        for (int i = 0; i < 12; i++)
        {
            float until = Time.time + 9f;
            while (Soul.State.Said == last && Time.time < until) await Frame(hands);
            last = Soul.State.Said;
            said.Add($"{SoulWords.MoodOf(Soul.State.Says)} '{SoulWords.Text(Soul.State.Says)}'");
            await For(hands, 1.1f);
            await Frame(hands, () => sheet.Add(Render(Crew.Now.View, 640, 480)));
            await Frame(hands);
            // Not two minutes of waiting.
            if (i == 4) typeof(SoulWords).GetField("before", Hidden).SetValue(words, 60f);
            if (i == 8) typeof(SoulWords).GetField("before", Hidden).SetValue(words, 101f);
        }
        Sheet(sheet, 4, "soul_talks");
        return string.Join("; ", said);
    });

    static Task Freed(NightHands hands, int people) => hands.Step($"freed by {people}", async () =>
    {
        await Before(hands, 1.25f);
        int me = Crew.Now.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).Take(people - 1).ToArray();
        var playing = Of<List<int>>(Crew.Now, "playing");
        Transform room = House.Now.Rooms[Soul.Room].transform;
        void Tell4()
        {
            for (int i = 0; i < others.Length; i++)
            {
                if (!playing.Contains(others[i])) playing.Add(others[i]);
                Vector3 at = In(new[] { -1f, 0.95f, -1.6f }[i], 0f, new[] { 1.1f, 1.15f, 1.6f }[i]), to = Soul.All.position - at;
                Crew.Now.Hear((ulong)(990 + others[i]), others[i], new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = Soul.Room, Him = new RoomSpot(-1, Vector3.zero), Body = new BodyState { Place = room.InverseTransformPoint(at), Turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg - room.eulerAngles.y } });
            }
        }
        for (int i = 0; i < 20; i++) { Tell4(); await Frame(hands); }
        string prompts = $"prompt '{Soul.Prompt}'";
        var sheet = new List<Texture2D>();
        Soul.Hold(true);
        for (int i = 0; i < 25; i++) { Tell4(); await Frame(hands); }
        prompts += $", then '{Soul.Prompt}'";
        if (people > 1) hands.Must(Soul.State.Worn == 0f, "it gives way while not everybody pulls");
        MethodInfo judge = typeof(SoulCage).GetMethod("Judge", Hidden);
        foreach (int body in others) judge.Invoke(Soul, new object[] { new SoulAsk { Holds = true }, body });
        float begun = Time.time, opened = 0f;
        float[] pulls = { 0.6f, 1.95f, 2.15f, 4.2f, 6.2f, 7.9f }, frees = { 0.12f, 0.35f, 0.7f, 1.1f, 1.6f, 2.2f, 2.8f, 3.4f, 4f, 4.8f };
        int pulled = 0, freed = 0;
        while (LastDay.Now.Is(EndStage.Mirror))
        {
            Tell4();
            if (Time.time - begun > 25f) throw new NightHands.Trouble($"it does not open: worn {Soul.State.Worn}, hands {Soul.State.Hands}");
            bool isDue = !Soul.IsFree && pulled < pulls.Length && Time.time - begun > pulls[pulled] || Soul.IsFree && freed < frees.Length && Soul.State.Free > frees[freed];
            if (Soul.IsFree && opened == 0f) opened = Time.time - begun;
            if (isDue && !Soul.IsFree) pulled++;
            else if (isDue) freed++;
            if (isDue && people == 1) await Frame(hands, () => sheet.Add(Render(Crew.Now.View, 640, 480)));
            else if (isDue) await Frame(hands, () => sheet.Add(See(In(1.7f, 1.9f, 3.4f), In(0f, 1.35f, 0.3f), 60f, 640, 480)));
            else await Frame(hands);
        }
        Sheet(sheet, 4, $"soul_freed_{people}");
        foreach (int body in others) playing.Remove(body);
        return $"{prompts}; open after {opened:0.0} s";
    });

    static Task Flies(NightHands hands, string name) => hands.Step(name, async () =>
    {
        RoomSpot stood = Crew.Now.At(Crew.Now.Me);
        if (!LastDay.Now.Is(EndStage.Flight)) Go(EndStage.Flight);
        await Frame(hands);
        SoulFlight flight = Flown;
        var way = Of<SoulWay>(flight, "way");
        string told = $"{way.Length:0} m, {flight.Lasts:0.0} s, rooms {string.Join(" ", way.Legs.ConvertAll(l => House.Now.Rooms[l.Room].Name))}, demon {(Of<SoulWitness>(flight, "demon") != null ? $"at {Of<SoulWitness>(flight, "demon").Passes:0}" : "nowhere")}, maid {(Of<bool>(flight, "hasMaid") ? $"at {Of<float>(flight, "maidPasses"):0}" : "nowhere")}";
        var sheet = new List<Texture2D>();
        int sheets = 0, hidden = 0;
        float next = 0f, most = 0f, turned = 0f;
        Vector3 was = Crew.Now.View.transform.position;
        Quaternion wasTurn = Crew.Now.View.transform.rotation;
        int here = House.Now.Here;
        while (LastDay.Now.Is(EndStage.Flight))
        {
            bool isDue = flight.Since >= next;
            if (isDue) next += 0.5f;
            Vector3 heart = Vector3.zero;
            await Frame(hands, () =>
            {
                Transform view = Crew.Now.View.transform;
                // The rooms are put elsewhere when the film goes into the next one, but the one where one is stands still.
                float moved = Vector3.Distance(view.position, was) / Time.deltaTime, turns = Quaternion.Angle(view.rotation, wasTurn) / Time.deltaTime;
                most = Mathf.Max(most, moved);
                turned = Mathf.Max(turned, turns);
                (was, wasTurn) = (view.position, view.rotation);
                heart = Soul.Soul.HeartPlace;
                if (flight.Since < flight.Lasts - 3f && Physics.Linecast(view.position, heart, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider is not CharacterController) hidden++;
                if (isDue) sheet.Add(Render(Crew.Now.View, 640, 400));
            });
            if (sheet.Count == 16) Sheet(sheet, 4, $"soul_{name}_{++sheets}");
        }
        await Frame(hands);
        Sheet(sheet, 4, $"soul_{name}_{++sheets}");
        for (int i = 0; i < 5; i++) await Frame(hands);
        RoomSpot now = Crew.Now.At(Crew.Now.Me);
        hands.Must(House.Now.Film == -1 && now.Room == stood.Room && (now.At - stood.At).magnitude < 0.3f, $"he stands at {now.Room} {now.At} and not at {stood.Room} {stood.At}");
        hands.Must(Crew.Now.Mine.HasControl, "no control afterwards");
        hands.Must(LastDay.Now.Is(EndStage.Turning), "the next stage did not come");
        return $"{told}; fastest {most:0.0} m/s and {turned:0} degrees/s, soul behind something in {hidden} frames";
    });
}
