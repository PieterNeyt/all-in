using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The mouth before the throne room: how it waits, eats and lies open, in sheets of moments, with what stands in the opening. trial.sh Night SeeMouth SeeMouth.Run "[\"idle eat open\"]" 500. Pictures Temp/Shots/mouth_*.png
public static class SeeMouth
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Step = 1f / 30f;
    static readonly List<string> said = new List<string>();
    static readonly List<Texture2D> sheet = new List<Texture2D>();
    static int room, port;
    static RoomLock hung;

    static ToothMouth Mouth => ToothMouths.Now.On(hung);

    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);

    public static async Task<string> Run(string what)
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        var hands = new NightHands("Temp/Shots/mouth_", 480f, said.Add);
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            Application.runInBackground = true;
            Hunter.Now.enabled = false;
            Object.FindAnyObjectByType<NameTags>().enabled = false;
            Time.captureDeltaTime = Step;
            if (what.Contains("doors")) await EveryDoor();
            FindDoor(what.Contains("hall"));
            if (what.Contains("rules")) await Rules(hands);
            if (what.Contains("idle")) await Idle();
            for (int body = 0; body < Crew.Most; body++) if (what.Contains("act" + body)) await Eat(body, true);
            if (what.Contains("eat")) await Eat(Crew.Now.Me, false);
            if (what.Contains("open")) await Open();
            if (what.Contains("him")) await Him();
        }
        catch (Exception e) { said.Add("STOPPED " + e); }
        finally { (Time.captureDeltaTime, AudioListener.volume) = (0f, loud); }
        return "\n" + string.Join("\n", said);
    }

    static IEnumerable<(int room, int port)> Doors() => Enumerable.Range(0, House.Ports(Locks.MouthRoom)).Select(i => (room: House.Now.Behind(Locks.MouthRoom, i, out int own), port: own)).Where(d => d.room != NightRing.Stone);

    static void Lock()
    {
        var opened = (bool[])Night.Now.State.Opened.Clone();
        opened[Locks.MouthRoom] = false;
        Night.Now.State.Opened = opened;
    }

    static void FindDoor(bool isHall)
    {
        for (uint seed = 1; seed < 400; seed++)
        {
            foreach ((int r, int p) in Doors()) if (!isHall || r == NightRing.Hall) { (room, port) = (r, p); hung = Object.FindObjectsByType<RoomLock>().First(l => l.Room == room && l.Port == port); said.Add($"door {port} of {House.Now.Rooms[room].Name}"); return; }
            Night.Now.State.Order = House.Now.Deal(seed, Night.Now.State.Opened);
        }
        throw new Exception("no such door");
    }

    static RoomSpot Before(float far, float aside = 0f)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        return new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * new Vector3(aside, 0f, far + 0.6f), door.Turn);
    }

    static async Task Next()
    {
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        await Awaitable.EndOfFrameAsync();
    }

    static async Task Wait(float seconds) { for (float t = 0f; t < seconds; t += Step) await Next(); }

    // Seen from the door: x to the left of whoever stands before it, y up, z to him.
    static void Shoot(Vector3 from, Vector3 to, float view = 60f)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        camera.CopyFrom(Crew.Now.View);
        (camera.enabled, camera.nearClipPlane, camera.fieldOfView) = (false, 0.03f, view);
        Vector3 at = hung.transform.TransformPoint(from);
        camera.transform.SetPositionAndRotation(at, Quaternion.LookRotation(hung.transform.TransformPoint(to) - at));
        Take(camera);
        Object.DestroyImmediate(camera.gameObject);
    }

    static void Take(Camera camera)
    {
        var target = RenderTexture.GetTemporary(960, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(960, 640, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 960, 640), 0, 0);
        RenderTexture.active = null;
        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        sheet.Add(image);
    }

    static void Own()
    {
        Camera view = Crew.Now.View;
        var camera = new GameObject("Shot").AddComponent<Camera>();
        camera.CopyFrom(view);
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
        Take(camera);
        Object.DestroyImmediate(camera.gameObject);
    }

    static void Save(string name, int columns)
    {
        int rows = (sheet.Count + columns - 1) / columns, wide = sheet[0].width, high = sheet[0].height;
        var all = new Texture2D(columns * wide, rows * high, TextureFormat.RGB24, false);
        for (int i = 0; i < sheet.Count; i++) all.SetPixels32(i % columns * wide, (rows - 1 - i / columns) * high, wide, high, sheet[i].GetPixels32());
        File.WriteAllBytes($"Temp/Shots/mouth_{name}.png", all.EncodeToPNG());
        foreach (Texture2D one in sheet) Object.DestroyImmediate(one);
        Object.DestroyImmediate(all);
        sheet.Clear();
    }

    // What of the flesh stands in the way of whoever walks through: inside the arch of 2.4 m and lower than 3 m.
    static string InTheWay()
    {
        var baked = new Mesh();
        Mouth.Skin.BakeMesh(baked, true);
        int count = 0;
        float least = 9f, front = 0f, wide = 0f;
        Vector3 worst = Vector3.zero;
        bool isHall = room == NightRing.Hall;
        foreach (Vector3 p in baked.vertices)
        {
            Vector3 at = Mouth.transform.InverseTransformPoint(Mouth.Skin.transform.TransformPoint(p));
            if (at.z < -0.03f) continue;
            (front, wide) = (Mathf.Max(front, at.z), Mathf.Max(wide, Mathf.Abs(at.x)));
            float edge = at.y < 1.55f ? 1.2f : -0.676f + Mathf.Sqrt(Mathf.Max(0f, 1.876f * 1.876f - (at.y - 1.55f) * (at.y - 1.55f)));
            float past = Mathf.Abs(at.x) - edge;
            if (past < least) (least, worst) = (past, at);
            if (past < 0f && at.y < 3f) count++;
        }
        Object.DestroyImmediate(baked);
        return $"{count} points in the opening, the nearest {least * 100f:0} cm from its edge at {worst}, it comes {front * 100f:0} cm out of the door and {wide * 100f:0} cm aside";
    }

    static async Task Idle()
    {
        House.Now.Bring(Before(4.5f));
        await Wait(1.5f);
        Shoot(new Vector3(0f, 1.5f, 2.7f), new Vector3(0f, 1.4f, 0f), 66f);
        Shoot(new Vector3(-1.5f, 1.5f, 1.2f), new Vector3(0.1f, 1.35f, 0f));
        Shoot(new Vector3(0.25f, 1.6f, 0.95f), new Vector3(0.17f, 1.5f, 0f));
        Shoot(new Vector3(1.2f, 0.6f, 0.8f), new Vector3(0.6f, 1.2f, 0f));
        said.Add("shut: " + InTheWay());
        Save("shut", 2);
        // Somebody comes near and walks past.
        for (int i = 0; i < 8; i++)
        {
            House.Now.Bring(Before(1.7f, Mathf.Lerp(-1f, 1f, i / 7f)));
            await Wait(0.8f);
            Shoot(new Vector3(-1.5f, 1.5f, 2.2f), new Vector3(0f, 1.3f, 0.2f));
        }
        Save("near", 4);
    }

    // The tooth goes in. With isAct his body from aside and what he sees himself, else only the mouth.
    static async Task Eat(int body, bool isAct)
    {
        bool[] opened = Night.Now.State.Opened;
        RoomSpot stands = Before(1.1f);
        bool isMe = body == Crew.Now.Me;
        House.Now.Bring(isMe ? stands : Before(3.4f, -1.2f));
        await Body(body, stands, 0.5f);
        Bags.Now.State.Things.RemoveAll(t => t.Body == body);
        Bags.Now.Lay(Good.GoldTooth, stands);
        BagThing tooth = Bags.Now.State.Things.Last(t => t.What == Good.GoldTooth);
        (tooth.Body, tooth.Slot) = (body, Bags.Now.State.Chosen[body]);
        await Body(body, stands, 0.5f);
        typeof(Locks).GetMethod("Judge", Hidden).Invoke(Locks.Now, new object[] { new LockAsk { Room = room, Port = port }, body });
        Walker walker = LockActs.Now.WalkerOf(body);
        float shot = 0f, until = isAct ? 3.6f : ToothAct.Pushes + ToothTimes.Ends + 1f;
        bool hasWalked = false;
        for (float t = 0f; t < until; t += Step)
        {
            await Body(body, stands, 0f);
            if (isMe && !isAct && !hasWalked && Locks.Now.State.Fed > 1.5f)
            {
                hasWalked = true;
                House.Now.Bring(Before(3.6f, -1.4f));
            }
            if (t < shot) continue;
            shot += isAct ? 0.3f : 0.35f;
            if (!isAct)
            {
                Shoot(new Vector3(-0.9f, 1.55f, 2.9f), new Vector3(0f, 1.6f, 0f), 66f);
                continue;
            }
            if (isMe) Own();
            Shoot(new Vector3(-1.9f, 1.5f, 1.7f), new Vector3(0f, 1.2f, 0.5f), 62f);
        }
        said.Add($"{(Speaker)body}: opened {Night.Now.IsOpened(Locks.MouthRoom)}, still has it {Bags.Now.Has(body, Good.GoldTooth)}, door open {House.Now.IsDoorOpen(room, port)}, fed {Locks.Now.State.Fed:0.0}");
        Save(isAct ? $"act_{(Speaker)body}" : "eat", isAct ? isMe ? 6 : 4 : 6);
        if (!isAct) return;
        Locks.Now.State.Fed = -1f;
        Night.Now.State.Opened = opened;
        await Wait(0.5f);
        if (isMe) return;
        Of<List<int>>(Crew.Now, "playing").Remove(body);
        Crew.Now.Bodies[body].gameObject.SetActive(false);
    }

    // Somebody else, as if he played on another computer.
    static async Task Body(int body, RoomSpot at, float seconds)
    {
        for (float t = 0f; t <= seconds; t += Step)
        {
            if (body != Crew.Now.Me)
            {
                var playing = Of<List<int>>(Crew.Now, "playing");
                if (!playing.Contains(body)) playing.Add(body);
                Crew.Now.Bodies[body].gameObject.SetActive(true);
                Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn, Up = -8f }, Him = new RoomSpot(-1, Vector3.zero) });
            }
            await Next();
        }
    }

    static void Check(string what, bool isRight) => said.Add((isRight ? "ok     " : "WRONG  ") + what);

    static void Ask(int body) => typeof(Locks).GetMethod("Judge", Hidden).Invoke(Locks.Now, new object[] { new LockAsk { Room = room, Port = port }, body });

    static async Task Give(int body, RoomSpot at)
    {
        await Body(body, at, 0.4f);
        Bags.Now.State.Things.RemoveAll(t => t.Body == body);
        Bags.Now.Lay(Good.GoldTooth, at);
        BagThing tooth = Bags.Now.State.Things.Last(t => t.What == Good.GoldTooth);
        (tooth.Body, tooth.Slot) = (body, Bags.Now.State.Chosen[body]);
        await Body(body, at, 0.2f);
    }

    // Two at once, somebody who lets go of it, a night that ends while it chews, and with the largest thing in both arms through what is left of it.
    static async Task Rules(NightHands hands)
    {
        bool[] opened = Night.Now.State.Opened;
        int me = Crew.Now.Me, friend = (me + 1) % Crew.Most;
        LocksState state = Locks.Now.State;
        LockWork work = state.Works[Locks.Mouth];
        RoomSpot mine = Before(1.1f, 0.4f), his = Before(1.1f, -0.4f);
        House.Now.Bring(mine);
        await Wait(0.5f);
        Check($"without the tooth it says \"{hung.Prompt}\"", Prompts.IsRefusal(hung.Prompt) && Prompts.IsRefusal(House.Now.DoorOf(room, port).Prompt) | House.Now.DoorOf(room, port).Now.IsLocked);
        Ask(me);
        Check("without the tooth nothing happens", work.Body < 0);
        await Give(me, mine);
        await Give(friend, his);
        Check($"with it: \"{hung.Prompt}\"", hung.Prompt == Locks.All[Locks.Mouth].Does);
        Ask(friend);
        Ask(me);
        Check("of two at once the first one goes", work.Body == friend);
        await Body(friend, his, 0.3f);
        Check($"the other one is asked nothing: \"{hung.Prompt}\"", hung.Prompt == "");
        await Body(friend, Before(3.4f, -0.4f), 0.6f);
        Check("who walks away keeps his tooth, and it is free again", work.Body < 0 && state.Fed < 0f && Bags.Now.Has(friend, Good.GoldTooth));
        await Body(friend, his, 0.5f);
        Ask(friend);
        Night.Now.State.Tied |= 1 << friend;
        await Body(friend, his, 0.2f);
        Check("who is caught halfway keeps his tooth", work.Body < 0 && Bags.Now.Has(friend, Good.GoldTooth));
        Night.Now.State.Tied &= ~(1 << friend);
        Ask(friend);
        await Body(friend, his, ToothAct.Pushes + 1f);
        Check($"fed {state.Fed:0.0}, his tooth is gone and mine is not", state.Fed > 0f && !Bags.Now.Has(friend, Good.GoldTooth) && Bags.Now.Has(me, Good.GoldTooth));
        Ask(me);
        Check($"while it chews nobody can: \"{hung.Prompt}\", the door \"{House.Now.DoorOf(room, port).Waits}\"", work.Body < 0 && hung.Prompt == "");
        Check("what a guest gets", JsonUtility.FromJson<LocksState>(JsonUtility.ToJson(state)) is LocksState copy && Mathf.Abs(copy.Fed - state.Fed) < 0.01f && copy.FedRoom == room && copy.FedPort == port && copy.Works.Length == Locks.All.Length);
        await Body(friend, Before(3f, -1.6f), ToothTimes.Tears - state.Fed + 0.2f);
        Check("it is open and the door too", Night.Now.IsOpened(Locks.MouthRoom) && House.Now.IsDoorOpen(room, port));
        await Body(friend, Before(3f, -1.6f), ToothTimes.Ends);
        Check("and it is done", state.Fed < 0f);

        // The key itself walks him through, with a skeleton in both arms.
        Bags.Now.State.Things.RemoveAll(t => t.Body == me);
        Bags.Now.Give(me, Good.Skeleton);
        House.Now.Bring(Before(1.6f));
        await Wait(0.6f);
        Check($"carries {Bags.Now.Held(me)}", Bags.Now.Held(me) == Good.Skeleton);
        await hands.Through(room, port);
        Check($"with the skeleton into {House.Now.Rooms[House.Now.Here].Name}", House.Now.Here == Locks.MouthRoom);

        // A night that ends does not wait for it.
        Bags.Now.State.Things.RemoveAll(t => t.Body == me);
        Night.Now.State.Opened = opened;
        (state.Fed, state.FedRoom, state.FedPort) = (1f, room, port);
        NightPhase was = Night.Now.State.Phase;
        Night.Now.State.Phase = NightPhase.Home;
        await Next();
        await Next();
        Night.Now.State.Phase = was;
        Check("when the night ends while it chews it is open too", Night.Now.IsOpened(Locks.MouthRoom) && state.Fed < 0f);
        Night.Now.State.Opened = opened;
        Of<List<int>>(Crew.Now, "playing").Remove(friend);
        Crew.Now.Bodies[friend].gameObject.SetActive(false);
        await Wait(0.5f);
    }

    static async Task Open()
    {
        Night.Now.Unlock(Locks.MouthRoom);
        Locks.Now.State.Fed = -1f;
        House.Now.Bring(Before(3f));
        await Wait(2f);
        said.Add("open: " + InTheWay());
        foreach (bool isOpen in new[] { false, true })
        {
            House.Now.Open(room, port, isOpen);
            await Wait(1.5f);
            Shoot(new Vector3(0f, 1.6f, 3f), new Vector3(0f, 1.7f, 0f), 72f);
            Shoot(new Vector3(-1.5f, 1.5f, 1.9f), new Vector3(0.5f, 1.6f, 0f), 70f);
            Shoot(new Vector3(0.2f, 1.6f, 1.1f), new Vector3(1.3f, 1.1f, 0f), 66f);
        }
        Shoot(new Vector3(0f, 1.5f, 1f), new Vector3(0f, 3.4f, 0f), 66f);
        Shoot(new Vector3(0f, 1.6f, -1.6f), new Vector3(0f, 1.6f, 1f), 72f);
        Shoot(new Vector3(-0.4f, 1.6f, 0.9f), new Vector3(1.2f, 0.4f, 0.4f), 66f);
        Save("open", 3);
    }

    // He goes through it while it is shut: the door opens for him and falls shut again.
    static async Task Him()
    {
        Lock();
        Locks.Now.State.Fed = -1f;
        House.Now.Bring(Before(3.4f, -1f));
        await Wait(1f);
        House.Now.Open(room, port, true);
        for (int i = 0; i < 12; i++)
        {
            Shoot(new Vector3(-0.9f, 1.55f, 2.9f), new Vector3(0f, 1.6f, 0f), 66f);
            await Wait(0.24f);
        }
        said.Add($"behind him: door open {House.Now.IsDoorOpen(room, port)}, still locked {House.Now.IsLocked(room, port)}");
        Save("him", 4);
    }

    // Every door that can ever have it, shut and open.
    static async Task EveryDoor()
    {
        Lock();
        var seen = new HashSet<(int, int)>();
        for (uint seed = 1; seed < 900 && seen.Count < 40; seed++)
        {
            Night.Now.State.Order = House.Now.Deal(seed, Night.Now.State.Opened);
            foreach ((int r, int p) in Doors())
            {
                if (!seen.Add((r, p))) continue;
                (room, port) = (r, p);
                hung = Object.FindObjectsByType<RoomLock>().FirstOrDefault(l => l.Room == r && l.Port == p);
                if (hung == null) { said.Add($"NO LOCK on door {p} of {House.Now.Rooms[r].Name}"); continue; }
                House.Now.Bring(Before(2.8f));
                await Wait(0.4f);
                Shoot(new Vector3(-0.4f, 1.6f, 2.5f), new Vector3(0f, 1.6f, 0f), 72f);
                Night.Now.Unlock(Locks.MouthRoom);
                await Wait(0.3f);
                Shoot(new Vector3(-0.4f, 1.6f, 2.5f), new Vector3(0f, 1.6f, 0f), 72f);
                Lock();
                said.Add($"{(sheet.Count - 2) / 2}: door {p} of {House.Now.Rooms[r].Name}");
            }
        }
        for (int part = 0; sheet.Count > 0; part++)
        {
            var rest = sheet.Skip(16).ToList();
            if (rest.Count > 0) sheet.RemoveRange(16, sheet.Count - 16);
            Save($"doors_{part}", 4);
            sheet.AddRange(rest);
        }
    }
}
