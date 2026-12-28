using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The cleaning lady comes for somebody: once a friend, whom the player pulls out, and once the player himself, whom she hangs. bash AgentScripts/trial.sh Night TryAttack TryAttack.All "[300]" 330
public static class TryAttack
{
    const string Log = "Temp/Shots/attack.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, Hidden).GetValue(from);
    static void Put(object to, string name, object value) => to.GetType().GetField(name, Hidden).SetValue(to, value);
    static MaidState Her => Maid.Now.State;
    static MaidRules Rules => Of<MaidRules>(Maid.Now, "rules");
    static int Me => Crew.Now.Me;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static readonly Dictionary<int, RoomSpot> far = new Dictionary<int, RoomSpot>();
    static NightHands hands;
    static Camera eye;

    static async Task Frame()
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        foreach ((int body, RoomSpot at) in far)
        {
            if (!playing.Contains(body)) playing.Add(body);
            Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 250f);
        await hands.Frame();
    }

    static async Task Wait(Func<bool> until, float most, string what)
    {
        for (float t = Time.time + most; !until(); await Frame()) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s; {Rules.Mind()}");
    }

    static async Task Wait(float seconds) { for (float t = Time.time + seconds; Time.time < t;) await Frame(); }

    // Only the light of the game, a little of it more so that something can be judged.
    static Texture2D See(Vector3 from, Vector3 to, float zoom, float lamp = 0.6f)
    {
        if (eye == null)
        {
            eye = new GameObject("eye of the trial").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            (eye.enabled, eye.nearClipPlane) = (false, 0.03f);
            var made = new GameObject("lamp of the trial").AddComponent<Light>();
            made.transform.SetParent(eye.transform, false);
            (made.type, made.range, made.enabled) = (LightType.Point, 7f, false);
        }
        Light light = eye.GetComponentInChildren<Light>();
        eye.fieldOfView = zoom;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        (light.enabled, light.intensity) = (lamp > 0f, lamp);
        Texture2D picture = Render(eye);
        light.enabled = false;
        return picture;
    }

    static Texture2D Render(Camera from)
    {
        const int wide = 640, high = 420;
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

    // From the side where there is most room, so that no wall stands before her.
    static Texture2D SeeHer(float away = 2.8f)
    {
        Transform her = Maid.Now.Look.transform;
        Vector3 middle = (her.position + Maid.Now.Look.Cart.position) / 2f + Vector3.up * 0.8f;
        if ((her.position - Maid.Now.Look.Cart.position).magnitude > 2.4f) middle = her.position + Vector3.up * 0.9f;
        Vector3 best = Vector3.zero;
        float most = -1f;
        for (int i = 0; i < 16; i++)
        {
            Vector3 way = Quaternion.Euler(0f, her.eulerAngles.y + 40f + i * 22.5f, 0f) * new Vector3(0f, 0.25f, 1f).normalized;
            float free = Physics.Raycast(middle, way, out RaycastHit hit, away, ~0, QueryTriggerInteraction.Ignore) ? hit.distance - 0.15f : away;
            if (free > most + 0.05f) (most, best) = (free, way);
        }
        return See(middle + best * most, middle, 62f);
    }

    public static async Task<string> All(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        hands = new NightHands("Temp/Shots/attack_", seconds, Tell);
        eye = null;
        far.Clear();
        try
        {
            await hands.Step("begin", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
                Application.runInBackground = true;
                Hunter.Now.enabled = false;
                // The friend is made up, so he has no name.
                Object.FindAnyObjectByType<NameTags>().enabled = false;
                Night.Now.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 30f);
                foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
                await Wait(() => Her.Mood != MaidMood.Away, 10f, "she comes");
                return NightHands.Name(Her.At.Room);
            });
            await hands.Step("mops", Mops);
            await hands.Step("a friend, pulled out", () => Attack(false));
            await hands.Step("me, on a hook", () => Attack(true));
        }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            AudioListener.volume = loud;
            hands.LetGo();
        }
        Tell(hands.Wrongs == 0 ? "NO ERRORS" : $"{hands.Wrongs} WRONG");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Mops()
    {
        await Wait(() => Her.Mood == MaidMood.Mops, 90f, "mops");
        int room = Her.At.Room;
        Put(Rules, "attacksFrom", float.PositiveInfinity);
        Vector3 aside = House.Now.Ground(room).Stands(Her.At.At + new Vector3(2f, 0f, 1.5f), 0.4f, out Vector3 near) ? near : NightHands.Inside(room).At;
        House.Now.Bring(new RoomSpot(room, aside));
        var sheet = new List<Texture2D>();
        await Wait(0.7f);
        sheet.Add(SeeHer());
        MaidFloorState floor = MaidFloor.Now.State;
        await Wait(() => floor.Wet.Count > 0, 10f, "wet");
        await Wait(1f);
        sheet.Add(SeeHer());
        MaidPatch patch = floor.Wet[floor.Wet.Count - 1];
        await Wait(() => patch.HasSign, 12f, "sign");
        sheet.Add(SeeHer());
        await Wait(3f);
        Vector3 at = House.Now.World(patch.At);
        Vector3 back = (Crew.Now.Mine.transform.position - at).normalized;
        sheet.Add(See(at + back * 2.4f + Vector3.up * 1.6f, at, 62f, 0f));
        sheet.Add(See(at + back * 1.5f + Vector3.up * 0.7f, at, 62f, 0f));
        sheet.Add(See(at + back * 0.4f + Vector3.up * 2.4f, at, 62f, 0.6f));
        Sheet(sheet, 3, "attack_mops");
        return $"in {NightHands.Name(room)}";
    }

    static bool Behind(NpcGround ground, out Vector3 at) => ground.Stands(Her.At.At - Quaternion.Euler(0f, Her.At.Turn, 0f) * Vector3.forward * 5f, 1.2f, out at);

    static async Task<string> Attack(bool isMe)
    {
        int body = isMe ? Me : Enumerable.Range(0, Crew.Most).First(b => b != Me);
        MaidFloor.Now.State.Dirt.Clear();
        Put(Rules, "attacksFrom", float.PositiveInfinity);
        // Until somebody can stand 3 metres before her, where she sees him.
        NpcGround ground = null;
        Vector3 there = default, mine = default;
        await Wait(() =>
        {
            if (Her.Mood != MaidMood.Walks || Of<int>(Rules, "through") >= 0) return false;
            ground = House.Now.Ground(Her.At.Room);
            for (int i = -3; i <= 3; i++)
                for (float metres = 3.3f; metres > 2.3f; metres -= 0.4f)
                    if (ground.Stands(Her.At.At + Quaternion.Euler(0f, Her.At.Turn + i * 15f, 0f) * Vector3.forward * metres, 0.4f, out there) && ground.Sees(Her.At.At, there) && (isMe || Behind(ground, out mine))) return true;
            return false;
        }, 60f, "a place before her");
        int room = Her.At.Room;
        var at = new RoomSpot(room, there, Her.At.Turn + 180f);
        if (isMe) House.Now.Bring(at);
        else
        {
            far[body] = at;
            // Behind her cart, or she takes the player.
            House.Now.Bring(new RoomSpot(room, mine, Her.At.Turn));
        }
        await Wait(0.3f);
        Put(Rules, "attacksFrom", 0f);
        var (outside, own, said) = (new List<Texture2D>(), new List<Texture2D>(), new List<string>());
        MaidMood was = Her.Mood;
        float begun = Time.time, entered = Time.time, next = 0f, untilPull = -1f;
        bool isDone = false, isPulling = false;
        int shrieks = Her.Shrieks;
        while (!isDone)
        {
            await Frame();
            if (Time.time - begun > 130f) throw new NightHands.Trouble($"takes too long: {Rules.Mind()}; {string.Join(", ", said)}");
            if (Her.Mood != was)
            {
                said.Add($"{was} {Time.time - entered:0.0} s");
                (was, entered, next) = (Her.Mood, Time.time, was == MaidMood.Walks ? 0.35f : 0.25f);
            }
            if (isMe) NightHands.LookAt(Maid.Now.Has(Me) ? Maid.Now.Look.transform.position + Vector3.up * 1.3f : Maid.Now.Look.transform.position + Vector3.up * 1.5f);
            float gap = Her.Mood is MaidMood.Drives or MaidMood.Walks ? 4f : 0.45f;
            if (Her.Mood != MaidMood.Walks && Time.time - entered >= next && outside.Count < 24)
            {
                next += gap;
                outside.Add(SeeHer());
                if (isMe) own.Add(Render(Crew.Now.View));
            }
            if (!isMe)
            {
                // Never further than an arm from her cart.
                if (Her.Mood == MaidMood.Drives && Time.time - entered > 5f && !isPulling)
                {
                    isPulling = true;
                    Vector3 cart = Her.Cart.At;
                    Vector3 beside = default;
                    bool has = Enumerable.Range(0, 12).Any(i => House.Now.Ground(Her.Cart.Room).Stands(cart + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 1.2f, 0.25f, out beside));
                    if (has) House.Now.Bring(new RoomSpot(Her.Cart.Room, beside));
                    await Wait(0.2f);
                    Maid.Now.Pull(body);
                    untilPull = Time.time;
                    said.Add($"helper {Her.Helper}");
                }
                if (isPulling && Her.Load < 0) { said.Add($"free after {Time.time - untilPull:0.0} s of holding, she {Her.Mood}"); isDone = true; }
            }
            else if (Night.Now.IsTied(Me)) { said.Add($"on a hook in {NightHands.Name(Crew.Now.At(Me).Room)}, taken in {NightHands.Name(room)}"); isDone = true; }
        }
        for (int i = 0; i < 3; i++)
        {
            await Wait(0.7f);
            Vector3 him = Crew.Now.Bodies[body].transform.position;
            Vector3 ahead = Crew.Now.Bodies[body].transform.forward;
            outside.Add(i == 2 ? SeeHer() : See(him + (ahead + Crew.Now.Bodies[body].transform.right * (i - 0.5f)) * 2f + Vector3.up * 1.3f, him + Vector3.up * 0.9f, 62f));
            if (isMe) own.Add(Render(Crew.Now.View));
        }
        Sheet(outside, 5, isMe ? "attack_me" : "attack_friend");
        Sheet(own, 5, "attack_own");
        hands.Must(Her.Shrieks > shrieks, "no shriek");
        if (!isMe) { Of<List<int>>(Crew.Now, "playing").Remove(body); far.Clear(); }
        return $"in {NightHands.Name(room)}: {string.Join(", ", said)}";
    }
}
