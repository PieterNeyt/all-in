using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Tries the last chase in the scene Night, alone and without the days before it: he roars, comes, throws, steals, is pulled at, reels, is fooled by a noise, kills at the third catch. Pictures in Temp/Shots/chase_*.
public static class TryChase
{
    static string log = "";
    static int wrongs, shots;
    static void Tell(string line) => log += $"{line}\n";
    static void Must(string what, bool isSo) { if (!isSo) wrongs++; Tell($"{(isSo ? "OK   " : "WRONG")} {what}"); }
    static LordState He => LordHunt.Now.State;
    static Player Mine => Crew.Now.Mine;

    static async Task Until(string what, Func<bool> isSo, float seconds)
    {
        float end = Time.time + seconds, begin = Time.time;
        while (!isSo() && Time.time < end) await Awaitable.NextFrameAsync();
        Must($"{what} ({Time.time - begin:0.0} s, {He.Mood})", isSo());
    }

    static async Task Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) await Awaitable.NextFrameAsync(); }

    static RoomSpot Free(int room, Vector3 near)
    {
        NpcGround ground = House.Now.Ground(room);
        for (float far = 0f; far < 9f; far += 0.3f)
            for (int i = 0; i < 12; i++)
                if (ground.Stands(near + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * far, 0.4f, out Vector3 floor)) return new RoomSpot(room, floor);
        throw new Exception("no floor");
    }

    static void Look(Vector3 at)
    {
        Vector3 way = at - Mine.Eye.position;
        Mine.Place(Mine.transform.position, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
    }

    static void Shoot(string name) => ScreenCapture.CaptureScreenshot($"Temp/Shots/chase_{shots++:00}_{name}.png");

    // From aside, so that his own body is seen.
    static async Task Aside(string name, Vector3 at, Vector3 from)
    {
        await Awaitable.EndOfFrameAsync();
        var eye = new GameObject("Aside").AddComponent<Camera>();
        eye.CopyFrom(Crew.Now.View);
        eye.enabled = false;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        var body = Mine.GetComponentInChildren<OwnBody>(true) ?? UnityEngine.Object.FindObjectsByType<OwnBody>().First(b => b.Player == Mine);
        body.Pose(true);
        var picture = new RenderTexture(960, 540, 24);
        eye.targetTexture = picture;
        eye.Render();
        body.Pose(false);
        RenderTexture.active = picture;
        var flat = new Texture2D(960, 540, TextureFormat.RGB24, false);
        flat.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes($"Temp/Shots/chase_{shots++:00}_{name}.png", flat.EncodeToPNG());
        UnityEngine.Object.Destroy(eye.gameObject);
    }

    // Port to port through every room, as the last day lays them behind each other.
    public static string Lengths()
    {
        float all = 0f;
        for (int room = 0; room < House.Now.Rooms.Length; room++)
        {
            if (House.Now.Rooms[room] == null || House.Ports(room) < 2) continue;
            NpcGround ground = House.Now.Ground(room);
            var ways = new List<float>();
            for (int a = 0; a < House.Ports(room); a++)
                for (int b = a + 1; b < House.Ports(room); b++)
                {
                    var way = new List<Vector3>();
                    Vector3 from = ground.Ports[a] - ground.PortsOut[a] * 1.1f, to = ground.Ports[b] - ground.PortsOut[b] * 1.1f;
                    if (!ground.Route(from, to, way)) { ways.Add(-1f); continue; }
                    float far = 2.2f;
                    foreach (Vector3 corner in way) { far += Vector3.Distance(from, corner); from = corner; }
                    ways.Add(far);
                }
            Tell($"{room} {House.Now.Rooms[room].Name}: {string.Join(" ", ways.Select(w => $"{w:0}"))} m");
            if (room > 1 && room != NightRing.Dining) all += ways.Average();
        }
        return $"the road without the hall: {all:0} m";
    }

    public static async Task<string> Run()
    {
        (log, wrongs, shots) = ("", 0, 0);
        Directory.CreateDirectory("Temp/Shots");
        foreach (string old in Directory.GetFiles("Temp/Shots", "chase_*")) File.Delete(old);
        float end = Time.realtimeSinceStartup + 60f;
        while ((Crew.Now == null || !Crew.Now.IsIn || Passage.IsShut) && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        await Wait(4f);
        Tell(Lengths());
        Night.Now.State.Opened = NightRooms.Every;
        int me = Crew.Now.Me, room = 9;
        var hisPlace = Free(room, House.Now.PortOf(room, 0).At - Quaternion.Euler(0f, House.Now.PortOf(room, 0).Turn, 0f) * Vector3.forward * 3f);
        RoomSpot mine = Free(room, House.Now.PortOf(room, 1).At - Quaternion.Euler(0f, House.Now.PortOf(room, 1).Turn, 0f) * Vector3.forward * 4f);
        House.Now.Bring(mine);
        Mine.HasControl = true;
        if (LordHunt.Now == null) throw new Exception("no LordHunt in the scene");
        LordHunt.Now.Begin(hisPlace, hisPlace, BombRun.Front);
        var bomb = UnityEngine.Object.FindAnyObjectByType<BombRun>() ?? new GameObject("Bomb run").AddComponent<BombRun>();
        await Wait(1.6f);
        Look(House.Now.World(LordHunt.Now.At) + Vector3.up * 2f);
        await Awaitable.NextFrameAsync();
        Shoot("roars");
        await Until("he comes", () => He.Mood == LordMood.Hunts, 12f);
        await Until("he reaches", () => He.Mood == LordMood.Grabs, 30f);
        Shoot("reaches");
        Look(House.Now.World(LordHunt.Now.At) + Vector3.up * 2f);
        await Until("he throws", () => He.Throws[me] == 1, 3f);
        Vector3 stood = Mine.transform.position;
        for (int i = 0; i < 4; i++)
        {
            await Wait(0.24f);
            Vector3 at = Mine.transform.position;
            Shoot($"flies_{i}");
            await Aside($"flies_{i}_aside", at + Vector3.up * 0.7f, House.Now.World(Free(room, House.Now.SpotOf(at).At + new Vector3(2.6f, 0f, 1.2f))) + Vector3.up * 1.6f);
        }
        Must($"thrown {Vector3.Distance(stood, Mine.transform.position):0.0} m, lies {He.Down[me]:0.0} s more", LordHunt.Now.IsDown(me));
        await Wait(2f);
        Shoot("lies");
        for (int i = 0; i < 3; i++) await Aside($"lies_aside_{i}", Mine.transform.position + Vector3.up * 0.3f, House.Now.World(Free(room, House.Now.SpotOf(Mine.transform.position).At + Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(2f, 0f, 1f))) + Vector3.up * 1.5f);
        Must("the body does not walk", Mine.IsTied);
        float before = He.Down[me];
        LordHunt.Now.PullUp(me);
        Must("nobody pulls himself up", He.Down[me] >= before - 0.01f);
        await Until("he gets up", () => He.Down[me] <= LordRules.Rises, 14f);
        for (int i = 0; i < 3; i++) { await Wait(0.35f); await Aside($"rises_{i}", Mine.transform.position + Vector3.up * 0.8f, House.Now.World(Free(room, House.Now.SpotOf(Mine.transform.position).At + new Vector3(2.4f, 0f, 1f))) + Vector3.up * 1.5f); }
        await Until("he stands", () => !LordHunt.Now.IsDown(me), 3f);
        await Wait(0.3f);
        Must("free again", !Mine.IsTied && Mine.Seated == 0f && Mine.EyeAt == null && He.Mood is LordMood.Hunts or LordMood.Throws);

        // The next room: he steals the bomb there and walks back with it.
        int next = House.Now.Behind(room, 1, out int own);
        if (next < 0) next = House.Now.Behind(room, 2, out own);
        Tell($"next room {next}");
        Vector3 inside = House.Now.PortOf(next, own).At - Quaternion.Euler(0f, House.Now.PortOf(next, own).Turn, 0f) * Vector3.forward * 5f;
        House.Now.Bring(Free(next, inside + Vector3.right * 4f));
        bomb.Begin(Free(next, inside));
        Vector3 Bomb() => House.Now.World(BombRun.Now.At);
        await Until("he bends for the bomb", () => He.Mood == LordMood.Bends || LordHunt.Now.IsDown(me), 40f);
        Look(Bomb());
        await Wait(0.5f);
        Shoot("bends");
        await Until("he has it", () => BombRun.Now.IsStolen, 40f);
        await Wait(1.2f);
        if (House.Now.IsPlaced(LordHunt.Now.At.Room)) Look(House.Now.World(LordHunt.Now.At) + Vector3.up * 1.5f);
        await Awaitable.NextFrameAsync();
        Shoot("carries");
        float was = Vector3.Distance(LordHunt.Now.At.At, House.Now.PortOf(LordHunt.Now.At.Room, 0).At);
        float until = Time.time + 25f;
        while (BombRun.Now.IsStolen && Time.time < until)
        {
            await Wait(0.4f);
            RoomSpot at = LordHunt.Now.At;
            if (LordHunt.Now.IsDown(me)) continue;
            House.Now.Bring(Free(at.Room, at.At + Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * 1.6f));
            Look(House.Now.World(at) + Vector3.up * 1.4f);
            bomb.Use(Mine);
            if (BombRun.Now.State.Loose is > 0.4f and < 0.55f) Shoot("pulls");
        }
        await Until("it is pulled loose and he reels", () => He.Mood == LordMood.Reels, 3f);
        await Wait(1.2f);
        Shoot("reels");
        LordHunt.Now.Daze(1f);
        Must("a short blow does not wake him up", He.Mood == LordMood.Reels);
        await Until("he hunts again", () => He.Mood == LordMood.Hunts, 20f);
        BombRun.Now.Drop();
        LordHunt.Now.Noise(Free(He.At.Room, He.At.At + Vector3.forward * 4f), 40f);
        Must("a noise draws him away", He.Mood == LordMood.Looks);
        await Until("not for long", () => He.Mood != LordMood.Looks, 8f);
        await Until("he throws again", () => He.Throws[me] == 2 || BombRun.Now.IsStolen, 40f);

        // The third time.
        He.Catches[me] = 2;
        await Until("he lets the bomb go or comes", () => He.Mood == LordMood.Hunts && !LordHunt.Now.IsDown(me), 90f);
        House.Now.Bring(Free(He.At.Room, He.At.At + Vector3.forward * 5f));
        await Until("the last catch", () => He.Catches[me] == 3, 60f);
        await Until("dead", () => Night.Now.IsDead(me), 4f);
        await Wait(1.5f);
        Must("watches", Spectate.Now.IsOn);
        Shoot("dead");
        await Wait(0.3f);
        LordHunt.Now.End();
        await Wait(0.3f);
        Must("gone", !LordHunt.IsOn && !Lord.Now.gameObject.activeSelf);
        Tell(wrongs == 0 ? "CHASE OK" : $"CHASE NOT OK: {wrongs}");
        return "\n" + log;
    }
}
