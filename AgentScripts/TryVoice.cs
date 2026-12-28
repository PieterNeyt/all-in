using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The voices of friends who hang or are dead, watching, and the music of the chase, alone in the scene Night: the friend is made here, and so is his voice.
//   trial.sh Night TryVoice TryVoice.Run "[400]" 430      Temp/Shots/voice.txt and Temp/Shots/voice_*.png
public static class TryVoice
{
    const string Log = "Temp/Shots/voice.txt", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static int Friend => (NightHands.Me + 1) % Crew.Most;
    static int Other => (NightHands.Me + 2) % Crew.Most;
    static NightState State => NightHands.State;
    static readonly Dictionary<int, RoomSpot> stands = new Dictionary<int, RoomSpot>();
    static readonly List<GameObject> made = new List<GameObject>();
    static bool goesOn;
    static NetPlayer friend, other;
    static float[] speech;
    static float sentFrom;
    static ushort sent;
    static bool talks;

    static T Of<T>(object whose, string name) => (T)(whose.GetType().GetField(name, Hidden) ?? throw new Exception($"{whose.GetType()} has no {name}")).GetValue(whose);
    static void Put(object whose, string name, object value) => (whose.GetType().GetField(name, Hidden) ?? throw new Exception($"{whose.GetType()} has no {name}")).SetValue(whose, value);
    static void PutLine<T>(object whose, string name, T value) where T : unmanaged
    {
        object line = whose.GetType().GetField(name, Hidden).GetValue(whose);
        for (Type t = line.GetType(); t != null; t = t.BaseType)
            if (t.GetField("m_InternalValue", Hidden | BindingFlags.DeclaredOnly) is FieldInfo field) { field.SetValue(line, value); return; }
        throw new Exception("NetworkVariable has no m_InternalValue any more");
    }

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        string key = (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(key, ""));
        var hands = new NightHands("Temp/Shots/voice_", seconds, Tell);
        try { await Everything(hands); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        catch (Exception e) { Tell("STOPPED: " + e); }
        finally
        {
            goesOn = false;
            hands.LetGo();
            foreach (GameObject one in made) if (one != null) UnityEngine.Object.Destroy(one);
            made.Clear();
            NetPlayer.Everybody.Clear();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "VOICE OK" : $"VOICE NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Everything(NightHands hands)
    {
        await hands.Step("begin", () => Begin(hands));
        await hands.Step("which door the voice comes out of", () => Doors(hands));
        await hands.Step("how loud a friend who hangs is", () => Hung(hands));
        await hands.Step("the music of the chase", () => Chase(hands));
        await hands.Step("a ghost", () => Haunt(hands));
        await hands.Step("the settings", () => Page(hands));
        await hands.Step("watching", () => Watch(hands));
    }

    static async Task<string> Begin(NightHands hands)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
        Night.Now.Look(State.KeyPlace);
        Night.Now.TakeKey();
        await hands.Wait(0.5f);
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 15f);
        await hands.Wait(1f);
        Hunter.Now.enabled = false;
        Hunter.Now.State.Mood = HunterMood.Away;
        Hunter.Now.State.Chased = -1;
        (friend, other) = (Person(Friend, "Tom"), Person(Other, "Bartholomeus"));
        stands.Clear();
        stands[Friend] = stands[Other] = NightHands.Inside(NightHands.Home);
        goesOn = true;
        Keep();
        await hands.Wait(1f);
        return $"night {State.Number}, {Crew.Now.Playing.Count} play";
    }

    static NetPlayer Person(int body, string name)
    {
        var person = new GameObject("Made friend " + name, typeof(NetPlayer));
        made.Add(person);
        var player = person.GetComponent<NetPlayer>();
        PutLine(player, "who", (Speaker)body);
        Put(player, "typed", name);
        NetPlayer.Everybody.Add(player);
        var talk = person.AddComponent<TalkNet>();
        Put(talk, "voice", TalkVoice.Add(player));
        return player;
    }

    static TalkVoice VoiceOf(NetPlayer who) => Of<TalkVoice>(who.GetComponent<TalkNet>(), "voice");

    // Both friends as from another computer, the voice of the first, and enough time in the night.
    static async void Keep()
    {
        speech = Speech();
        while (goesOn && Crew.Now != null)
        {
            var playing = Of<List<int>>(Crew.Now, "playing");
            foreach ((int body, RoomSpot place) in stands)
            {
                if (!playing.Contains(body)) playing.Add(body);
                RoomSpot at = Night.Now.IsTied(body) ? NightTied.Now.SpotOf(body) : place;
                Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
            }
            State.Left = Mathf.Max(State.Left, 200f);
            if (talks)
            {
                if (sentFrom == 0f) sentFrom = Time.unscaledTime;
                for (; sent < (Time.unscaledTime - sentFrom) * 50f; sent++)
                {
                    var piece = new float[TalkCodec.Frame];
                    Array.Copy(speech, sent * TalkCodec.Frame % speech.Length, piece, 0, piece.Length);
                    VoiceOf(friend).Hear(sent, piece);
                }
            }
            await Task.Yield();
        }
    }

    // A buzz of 120 Hz through the shapes of vowels, with a little breath: the colours of a voice, never silent.
    static float[] Speech()
    {
        var wave = new float[TalkCodec.Rate * 2];
        var random = new System.Random(1);
        float[][] vowels = { new[] { 700f, 1200f, 2500f }, new[] { 300f, 2300f, 3000f }, new[] { 500f, 900f, 2400f }, new[] { 400f, 1900f, 2600f } };
        for (int f = 0; f < 3; f++)
        {
            float a = 0f, b = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float tone = vowels[i * 8 / wave.Length % 4][f], r = Mathf.Exp(-Mathf.PI * 90f / TalkCodec.Rate);
                float into = (i % 133 == 0 ? 1f : 0f) + (float)(random.NextDouble() - 0.5) * 0.06f, now = into + 2f * r * Mathf.Cos(2f * Mathf.PI * tone / TalkCodec.Rate) * a - r * r * b;
                (b, a) = (a, now);
                wave[i] += now / (f + 1);
            }
        }
        float loud = Mathf.Sqrt(wave.Average(x => x * x));
        for (int i = 0; i < wave.Length; i++) wave[i] *= 0.1f / loud;
        return wave;
    }

    // ---- The way

    static async Task<string> Doors(NightHands hands)
    {
        (int[] order, bool[] opened) = (State.Order, State.Opened);
        var random = new System.Random(5);
        int asked = 0, wrong = 0, placed = 0, wasWrong = 0, noWay = 0;
        var lengths = new List<float>();
        var shuts = new List<int>();
        var perPlace = new List<string>();
        for (int deal = 0; deal < 8; deal++)
        {
            // Every other night two rooms are still locked.
            State.Opened = NightRooms.Every;
            if (deal % 2 == 1) State.Opened[3] = State.Opened[6] = false;
            State.Order = House.Now.Deal((uint)(101 + deal), State.Opened);
            foreach (House.RoomDoor door in House.Now.Doors) if (!House.Now.IsLocked(door.Room, door.Port)) House.Now.Open(door.Room, door.Port, deal % 4 >= 2 && random.Next(2) == 0);
            await hands.Wait(1.2f);
            for (int here = 0; here < NightRing.Most; here++)
            {
                if (House.Now.Rooms[here] == null || !NightRing.IsThere(State.Order, here) || !NightRing.IsOpened(State.Opened, here)) continue;
                House.Now.Bring(NightHands.Inside(here));
                await hands.Frame();
                await hands.Frame();
                House.Now.Bring(NightHands.Inside(here));
                Vector3 ear = NightHands.Mine.Eye.position;
                Put(Mixer.Here, "gaps", House.Now.Gaps(Of<Room[]>(Mixer.Here, "rooms")));
                foreach (Hook hook in NightTied.Now.Hooks)
                {
                    if (hook.Room == here || !NightRing.IsThere(State.Order, hook.Room) || !NightRing.IsOpened(State.Opened, hook.Room)) continue;
                    var at = new RoomSpot(hook.Room, House.Now.Rooms[hook.Room].transform.InverseTransformPoint(hook.transform.position));
                    asked++;
                    if (!House.Now.Hear(at, out Vector3 from, out float length, out int shut)) { noWay++; continue; }
                    lengths.Add(length + (from - ear).magnitude);
                    shuts.Add(shut);
                    if (!IsRight(here, PortAt(here, from), hook.Room)) wrong++;
                    if (!House.Now.IsPlaced(hook.Room)) continue;
                    placed++;
                    if (!IsRight(here, PortAt(here, Mixer.Here.Way(ear, hook.Ring.position).From), hook.Room)) wasWrong++;
                }
            }
        }
        (State.Order, State.Opened) = (order, opened);
        foreach (House.RoomDoor door in House.Now.Doors) House.Now.Open(door.Room, door.Port, false);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(1.5f);
        hands.Must(wrong == 0 && noWay == 0, $"{wrong} times the wrong door, {noWay} times no way");
        lengths.Sort();
        shuts.Sort();
        string Share(List<float> all) => string.Join(" ", new[] { 0.1f, 0.5f, 0.75f, 0.9f, 0.99f }.Select(p => $"{all[(int)(p * (all.Count - 1))]:0}"));
        return $"{asked} ways; as it was, {wasWrong} of {placed} in rooms that stand here came from the wrong door; metres at 10 50 75 90 99%: {Share(lengths)}; shut doors: {string.Join(" ", new[] { 0.1f, 0.5f, 0.75f, 0.9f, 0.99f }.Select(p => shuts[(int)(p * (shuts.Count - 1))]))}; beyond 66 m {lengths.Count(l => l > 66f)}";
    }

    // Which door of this room is nearest to the way there.
    static int PortAt(int here, Vector3 from) => Enumerable.Range(0, House.Ports(here)).OrderBy(p => (House.Now.World(House.Now.PortOf(here, p)) + Vector3.up * 1.5f - from).sqrMagnitude).First();

    // It can be opened, and from the room behind it there is a way that does not come back here.
    static bool IsRight(int here, int port, int goal)
    {
        if (House.Now.IsLocked(here, port)) return false;
        int next = House.Now.Behind(here, port, out _);
        return next == goal || House.Now.Way(next, goal) is { Count: > 0 } way && way.All(step => step.room != here || next == here);
    }

    // ---- The ears

    // Only the voice and its echo; everything else is silent. In both ears, decibels.
    static async Task<(float left, float right)> Measure(NightHands hands, float seconds = 1.2f)
    {
        (float a, float b) = (0f, 0f);
        int count = 0;
        var (one, two) = (new float[1024], new float[1024]);
        for (float t = NightHands.Clock + seconds; NightHands.Clock < t; await hands.Frame())
        {
            foreach (AudioSource source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
                if (source.name != "Voice chat" && source.name != "Echo") source.mute = true;
            AudioListener.GetOutputData(one, 0);
            AudioListener.GetOutputData(two, 1);
            a += one.Average(x => x * x);
            b += two.Average(x => x * x);
            count++;
        }
        return (10f * Mathf.Log10(a / count + 1e-12f), 10f * Mathf.Log10(b / count + 1e-12f));
    }

    static void Unmute()
    {
        foreach (AudioSource source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude)) if (source.name != "Voice chat") source.mute = false;
    }

    static void Face(Vector3 place, float aside)
    {
        Vector3 to = place - NightHands.Mine.Eye.position;
        NightHands.Mine.Place(NightHands.Mine.transform.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + aside, 0f);
    }

    static async Task<string> Hung(NightHands hands)
    {
        talks = true;
        var said = new List<string>();
        string Told((float left, float right) ears) => $"{ears.left:0} {ears.right:0}";
        RoomSpot me = NightHands.At;
        stands[Friend] = new RoomSpot(me.Room, me.At + Quaternion.Euler(0f, me.Turn, 0f) * Vector3.forward * 3f, me.Turn);
        await hands.Wait(4f);
        said.Add($"3 m away in this room, not hung: {Told(await Measure(hands))} dB");
        stands[Friend] = NightHands.Inside(NightHands.Home);

        Hook[] hooks = NightTied.Now.Hooks;
        int[] rooms = hooks.Select(h => h.Room).Distinct().Where(r => House.Now.Way(NightRing.Hall, r).Count > 0).OrderBy(r => House.Now.Way(NightRing.Hall, r).Count).ToArray();
        foreach (int room in new[] { rooms[0], rooms[rooms.Length / 2], rooms[^1] })
        {
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            State.Hook[Friend] = Array.FindIndex(hooks, h => h.Room == room);
            if (!Night.Now.IsTied(Friend)) Tie(Friend, room, hooks);
            await hands.Wait(0.6f);
            var way = House.Now.Way(NightRing.Hall, room);
            foreach (bool isOpen in new[] { false, true })
            {
                async Task Doors() { foreach ((int r, int p) in way) House.Now.Open(r, p, isOpen); await hands.Wait(1.5f); }
                await Doors();
                if (NightTied.Now.CallOf(Friend) is not NightTied.Call call) throw new NightHands.Trouble($"no call from {NightHands.Name(room)}");
                Face(call.From, 0f);
                await hands.Wait(0.5f);
                float far = call.To(NightHands.Mine.Eye.position).Length;
                Face(call.From, 90f);
                await hands.Wait(0.6f);
                var left = await Measure(hands);
                Face(call.From, -90f);
                await hands.Wait(0.6f);
                var right = await Measure(hands);
                hands.Must(left.left > left.right + 3f && right.right > right.left + 3f, $"{NightHands.Name(room)}: the door is not where the voice is, {Told(left)} and {Told(right)}");
                hands.Must(PortAt(NightRing.Hall, call.From) == PortAt(NightRing.Hall, House.Now.World(House.Now.PortOf(way[0].room, way[0].port))) || IsRight(NightRing.Hall, PortAt(NightRing.Hall, call.From), room), "out of a door that does not lead there");
                said.Add($"{NightHands.Name(room)}, {way.Count} doors {(isOpen ? "open" : "shut")}, {far:0} m, door to the left {Told(left)}, to the right {Told(right)}");
            }
            // On the way: the voice may not fall away, and gets louder.
            if (room != rooms[^1]) continue;
            foreach (int step in way.Skip(1).Select(w => w.room).Append(room))
            {
                House.Now.Bring(NightHands.Inside(step));
                await hands.Wait(1.2f);
                said.Add($"from {NightHands.Name(step)}: {Told(await Measure(hands))}");
            }
        }
        // For the rules of the demon he is not there.
        PutLoud(friend, 1f);
        bool isPrey = Night.Now.IsLoose(Friend);
        hands.Must(!isPrey, "the demon can still notice who hangs");
        Night.Now.Untie(Friend);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        Unmute();
        return string.Join("\n        ", said);
    }

    static void PutLoud(NetPlayer who, float loud) => typeof(TalkNet).GetProperty("Loudness").GetSetMethod(true).Invoke(who.GetComponent<TalkNet>(), new object[] { loud });

    static void Tie(int body, int room, Hook[] hooks)
    {
        Night.Now.Tie(body);
        State.Hook[body] = Array.FindIndex(hooks, h => h.Room == room);
    }

    // ---- The music

    static async Task<string> Chase(NightHands hands)
    {
        talks = false;
        await hands.Wait(1f);
        ChaseMusic music = UnityEngine.Object.FindAnyObjectByType<ChaseMusic>();
        HunterState him = Hunter.Now.State;
        RoomSpot me = NightHands.At;
        him.At = new RoomSpot(me.Room, me.At + Vector3.forward * 5f, 0f);
        (him.Mood, him.Chased, him.Prey, him.IsLooking) = (HunterMood.Hunts, NightHands.Me, NightHands.Me, false);
        float Loud() => Of<float>(music, "loud");
        float Ends() => Of<AudioSource[]>(music, "ends").Count(e => e.isPlaying);
        await hands.Wait(2f);
        float full = Loud();
        hands.Must(full == 1f, $"the chase is {full}");
        him.Mood = HunterMood.Searches;
        var said = new List<string>();
        float begun = NightHands.Clock, sinks = -1f, gone = -1f, end = -1f;
        while (NightHands.Clock < begun + 9.5f)
        {
            await hands.Frame();
            float t = NightHands.Clock - begun;
            if (sinks < 0f && Loud() < full) sinks = t;
            if (gone < 0f && Loud() == 0f) gone = t;
            if (end < 0f && Ends() > 0) end = t;
        }
        hands.Must(Mathf.Abs(sinks - 5f) < 0.2f && Mathf.Abs(gone - 7.5f) < 0.3f, "not after 5 s");
        hands.Must(Of<int>(music, "now") == -1, "the piece is not over after 9 s");
        said.Add($"sinks after {sinks:0.0} s, the end piece at {end:0.0}, gone at {gone:0.0}");

        him.Mood = HunterMood.Hunts;
        await hands.Wait(1f);
        int piece = Of<int>(music, "now");
        him.Mood = HunterMood.Searches;
        await hands.Wait(4f);
        float still = Loud();
        him.Mood = HunterMood.Hunts;
        await hands.Wait(1f);
        hands.Must(still == 1f && Loud() == 1f && Of<int>(music, "now") == piece, $"found again after 4 s: {still}, {Loud()}, piece {piece} and {Of<int>(music, "now")}");
        him.Mood = HunterMood.Searches;
        await hands.Wait(6f);
        him.Mood = HunterMood.Hunts;
        await hands.Wait(1f);
        hands.Must(Loud() == 1f && Of<int>(music, "now") == piece, $"found again after 6 s: {Loud()}");
        him.Mood = HunterMood.Drags;
        await hands.Frame();
        await hands.Frame();
        hands.Must(Loud() == 0f && Ends() == 0 && Mixer.Here.Chase == 0f, $"caught: {Loud()}, {Ends()} ends");
        him.Mood = HunterMood.Away;

        // Somebody else, far away: nothing. Close by: softer.
        (him.Mood, him.Chased) = (HunterMood.Hunts, Friend);
        him.At = NightHands.Inside(NightRing.Dining);
        await hands.Wait(1.5f);
        hands.Must(Loud() == 0f, $"a chase two rooms away: {Loud()}");
        him.At = new RoomSpot(me.Room, me.At + Vector3.forward * 3f, 0f);
        await hands.Wait(1.5f);
        said.Add($"right beside the chase of a friend {Loud():0.00}");
        hands.Must(Loud() > 0.2f && Loud() < 0.6f, "beside it");
        (him.Mood, him.Chased) = (HunterMood.Away, -1);
        await hands.Wait(8f);
        return string.Join("; ", said);
    }

    // ---- The dead

    static async Task<string> Haunt(NightHands hands)
    {
        talks = true;
        RoomSpot me = NightHands.At;
        stands[Friend] = new RoomSpot(me.Room, me.At + Quaternion.Euler(0f, me.Turn, 0f) * Vector3.forward * 3f, me.Turn);
        await hands.Wait(2f);
        var alive = await Measure(hands, 2f);
        Unmute();
        Night.Now.Die(Friend, stands[Friend]);
        await hands.Wait(1.5f);
        hands.Shoot("he is dead");
        var alone = await Measure(hands, 1.5f);
        hands.Must(alone.left < -80f, $"a dead friend who watches somebody else is heard: {alone}");
        hands.Must(Crew.Now.Loudness(Friend) == 0f, "the demon hears the dead");
        // His computer says that he watches me.
        PutLine(friend.GetComponent<TalkNet>(), "watches", NightHands.Me);
        await hands.Wait(2f);
        var ghost = await Measure(hands, 2f);
        hands.Must(ghost.left > -60f && ghost.left < alive.left - 4f && Mathf.Abs(ghost.left - ghost.right) < 2f, "not a soft voice in both ears");
        PutLoud(friend, 1f);
        hands.Must(Crew.Now.Loudness(Friend) == 0f, "the demon hears the ghost");
        int was = Settings.GhostVoice.Value;
        Settings.GhostVoice.Value = 0;
        await hands.Wait(4.5f);
        var off = await Measure(hands);
        Settings.GhostVoice.Value = 30;
        await hands.Wait(2f);
        var most = await Measure(hands);
        Settings.GhostVoice.Value = was;
        hands.Must(off.left < -70f && most.left > ghost.left + 4f, "the setting does nothing");
        Unmute();
        talks = false;
        await hands.Until("the word of the ghost", () => IsTold("ghost"), 12f);
        await hands.Wait(1f);
        hands.Shoot("a ghost is with you");
        await hands.Wait(10f);
        PutLine(friend.GetComponent<TalkNet>(), "watches", -1);
        await hands.Wait(0.5f);
        PutLine(friend.GetComponent<TalkNet>(), "watches", NightHands.Me);
        await hands.Wait(1f);
        hands.Must(!NetNotice.IsShown, "told twice");
        return $"alive at 3 m {alive.left:0} {alive.right:0} dB, dead {alone.left:0}, as a ghost {ghost.left:0} {ghost.right:0}, at 0% {off.left:0}, at 300% {most.left:0}";
    }

    static bool IsTold(string word) => UnityEngine.Object.FindObjectsByType<NetNotice>().Any(n => n.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains(word));

    static async Task<string> Page(NightHands hands)
    {
        typeof(SettingsPage).GetField("tab", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, 3);
        SettingsPage page = SettingsPage.Open(() => { });
        await hands.Wait(0.5f);
        hands.Shoot("settings");
        await hands.Wait(0.3f);
        UnityEngine.Object.Destroy(page.gameObject);
        await hands.Wait(0.3f);
        return "";
    }

    static async Task<string> Watch(NightHands hands)
    {
        Night.Now.Revive(Friend);
        await hands.Wait(1f);
        RoomSpot me = NightHands.At;
        stands[Other] = new RoomSpot(me.Room, me.At + Vector3.right * 2f, 0f);
        Night.Now.Die(NightHands.Me, me);
        await hands.Until("him to watch", () => Spectate.Now.IsOn && Spectate.Now.Body >= 0, 5f);
        Cursor.lockState = CursorLockMode.Locked;
        await hands.Wait(9f);
        hands.Shoot("watching");
        int first = Spectate.Now.Body;
        var said = new List<string> { $"lock {Cursor.lockState}, first {NetPlayer.NameOf(first)}" };
        async Task Press(string what, UnityEngine.InputSystem.Key key, int wanted)
        {
            var board = UnityEngine.InputSystem.Keyboard.current;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
            await hands.Wait(0.15f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(board, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            await hands.Wait(0.3f);
            hands.Must(Spectate.Now.Body == wanted, $"{what}: watches {Spectate.Now.Body} and not {wanted}");
        }
        int second = first == Friend ? Other : Friend;
        await Press("right arrow", UnityEngine.InputSystem.Key.RightArrow, second);
        await hands.Wait(1f);
        hands.Shoot("watching another");
        await Press("left arrow", UnityEngine.InputSystem.Key.LeftArrow, first);
        await Press("E", UnityEngine.InputSystem.Key.E, second);

        var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
        async Task Shoulder(UnityEngine.InputSystem.LowLevel.GamepadButton button, int wanted)
        {
            var on = new UnityEngine.InputSystem.LowLevel.GamepadState { buttons = 1u << (int)button };
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, on);
            await hands.Wait(0.15f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new UnityEngine.InputSystem.LowLevel.GamepadState());
            await hands.Wait(0.3f);
            hands.Must(Spectate.Now.Body == wanted, $"{button}: watches {Spectate.Now.Body} and not {wanted}");
        }
        int was = Settings.VoiceChat.Value;
        Settings.VoiceChat.Value = (int)global::Talk.How.Push;
        await Shoulder(UnityEngine.InputSystem.LowLevel.GamepadButton.RightShoulder, first);
        await Shoulder(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder, first);
        hands.Shoot("with a gamepad");
        await hands.Wait(0.5f);
        Settings.VoiceChat.Value = (int)global::Talk.How.Open;
        await Shoulder(UnityEngine.InputSystem.LowLevel.GamepadButton.LeftShoulder, second);
        hands.Shoot("with a gamepad and an open microphone");
        await hands.Wait(0.3f);
        Settings.VoiceChat.Value = was;
        UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);

        // The dead hear the living he watches, and each other plainly.
        talks = true;
        Night.Now.Die(Friend, me);
        await hands.Wait(3f);
        var dead = await Measure(hands, 2f);
        hands.Must(dead.left > -40f, "the dead do not hear each other");
        Unmute();
        talks = false;
        return string.Join("; ", said) + $"; another dead friend {dead.left:0} {dead.right:0} dB";
    }
}
