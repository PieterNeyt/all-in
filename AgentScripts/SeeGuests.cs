using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Whether everybody is drawn: three others stand at many places of a room, and a picture with them is compared with one without. bash AgentScripts/trial.sh Night SeeGuests SeeGuests.All "[10]" 200
public static class SeeGuests
{
    const int Wide = 320, High = 180;
    static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, Hidden).GetValue(from);
    static readonly Dictionary<int, RoomSpot> far = new Dictionary<int, RoomSpot>();

    static async Task Frames(int count)
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        for (int i = 0; i < count; i++)
        {
            foreach ((int body, RoomSpot at) in far)
            {
                if (!playing.Contains(body)) playing.Add(body);
                Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
            }
            Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 250f);
            await Awaitable.EndOfFrameAsync();
        }
    }

    static Color32[] Picture(RenderTexture target)
    {
        Camera view = Crew.Now.View;
        RenderTexture was = view.targetTexture;
        view.targetTexture = target;
        view.Render();
        view.targetTexture = was;
        RenderTexture.active = target;
        var copy = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        Color32[] all = copy.GetPixels32();
        UnityEngine.Object.Destroy(copy);
        return all;
    }

    static void Keep(string name)
    {
        var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var copy = new Texture2D(960, 540, TextureFormat.RGB24, false);
        copy.SetPixels32(Picture(target));
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/lost {name}.png", copy.EncodeToPNG());
    }

    public static async Task<string> All(int room)
    {
        for (float t = Time.realtimeSinceStartup + 60f; !(NightHands.IsPlaying && Crew.Now.Mine.HasControl) && Time.realtimeSinceStartup < t;) await Awaitable.NextFrameAsync();
        var said = new StringBuilder("\n");
        House house = House.Now;
        // How much floor of a room counts as inside its own duct.
        foreach (DuctEnd end in Ducts.Now.Ends)
            for (int which = 0; which < 2; which++)
            {
                Pose duct = DuctShape.In(end.Mouth, end.Kind, which);
                NpcGround ground = house.Ground(end.Room);
                Bounds size = house.Rooms[end.Room].Bounds;
                var wrong = new List<Vector3>();
                for (float x = size.min.x; x < size.max.x; x += 0.2f)
                    for (float z = size.min.z; z < size.max.z; z += 0.2f)
                        if (ground.Stands(new Vector3(x, 0f, z), 0.1f, out Vector3 floor) && DuctShape.Of(end.Kind).Has(Quaternion.Inverse(duct.rotation) * (floor - duct.position))) wrong.Add(floor);
                if (wrong.Count > 0) said.AppendLine($"{house.Rooms[end.Room].Name} {end.Kind} end {which} at {end.Mouth.position}: {wrong.Count} places of 20 cm of the floor count as in the duct, such as {wrong[0]} {wrong[wrong.Count / 2]}");
            }
        Hunter.Now.enabled = false;
        // They are made up, so they have no names.
        UnityEngine.Object.FindAnyObjectByType<NameTags>().enabled = false;
        Night.Now.State.HasKey = true;
        house.Open(NightHands.Home, Night.Now.DoorOut, true);
        for (float t = Time.time + 20f; Night.Now.State.Phase != NightPhase.Out && Time.time < t;) await Frames(1);
        int me = Crew.Now.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).ToArray();
        NpcGround floorOf = house.Ground(room);
        Bounds b2 = house.Rooms[room].Bounds;
        var places = new List<Vector3>();
        for (float x = b2.min.x + 0.4f; x < b2.max.x; x += 1.1f) for (float z = b2.min.z + 0.4f; z < b2.max.z; z += 1.1f) if (floorOf.Stands(new Vector3(x, 0f, z), 0.3f, out Vector3 floor)) places.Add(floor);
        // From inside the room, and from every room behind an open door of it.
        var views = new List<(RoomSpot at, string name)>();
        for (int port = 0; port < NightRing.Ports(room); port++)
        {
            RoomSpot door = house.PortOf(room, port);
            views.Add((new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.6f, door.Turn + 180f), "inside, door " + port));
            int behind = house.Behind(room, port, out int own);
            if (behind < 0 || house.Rooms[behind] == null) continue;
            RoomSpot back = house.PortOf(behind, own);
            views.Add((new RoomSpot(behind, back.At - Quaternion.Euler(0f, back.Turn, 0f) * Vector3.forward * 1.6f, back.Turn), "from " + house.Rooms[behind].Name));
        }
        var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        foreach ((RoomSpot at, string name) in views)
        {
            for (int port = 0; port < NightRing.Ports(room); port++) house.Open(room, port, true);
            house.Bring(at);
            await Frames(50);
            int seen = 0, gone = 0, hidden = 0;
            var lost = new List<string>();
            for (int i = 0; i < places.Count; i += 3)
            {
                for (int k = 0; k < 3; k++) far[others[k]] = new RoomSpot(room, places[(i + k) % places.Count], 40f * i);
                await Frames(14);
                for (int k = 0; k < 3; k++)
                {
                    Player body = Crew.Now.Bodies[others[k]];
                    Vector3 middle = house.World(far[others[k]]) + Vector3.up * 1.1f;
                    Crew.Now.View.transform.rotation = Quaternion.LookRotation(middle - Crew.Now.View.transform.position);
                    Renderer[] parts = body.GetComponentsInChildren<Renderer>(true);
                    bool isOn = body.gameObject.activeInHierarchy && parts.Any(p => p.enabled && !p.forceRenderingOff && p.gameObject.activeInHierarchy);
                    bool isClear = !Physics.Linecast(Crew.Now.View.transform.position, middle, ~0, QueryTriggerInteraction.Ignore) || Physics.RaycastAll(Crew.Now.View.transform.position, middle - Crew.Now.View.transform.position, (middle - Crew.Now.View.transform.position).magnitude, ~0, QueryTriggerInteraction.Ignore).All(h => h.collider.GetComponentInParent<Player>() != null);
                    Color32[] with = Picture(target);
                    bool[] were = Array.ConvertAll(parts, p => p.forceRenderingOff);
                    foreach (Renderer p in parts) p.forceRenderingOff = true;
                    Color32[] without = Picture(target);
                    for (int p = 0; p < parts.Length; p++) parts[p].forceRenderingOff = were[p];
                    int differs = with.Where((c, n) => Mathf.Abs(c.r - without[n].r) + Mathf.Abs(c.g - without[n].g) + Mathf.Abs(c.b - without[n].b) > 6).Count();
                    if (differs > 25) seen++;
                    else if (!isClear) hidden++;
                    else { gone++; Keep(gone + " " + name + " " + others[k]); lost.Add($"{others[k]}@{far[others[k]].At.x:0.0},{far[others[k]].At.z:0.0} differs {differs} on {isOn} active {body.gameObject.activeInHierarchy} placed {house.IsPlaced(room)} number {Of<int[]>(house, "marked")[others[k]]} state at {(body.transform.position - house.World(far[others[k]])).magnitude:0.0} m"); }
                }
            }
            said.AppendLine($"{name}: {seen} seen, {hidden} behind something, {gone} NOT SEEN though nothing is between");
            foreach (string one in lost.Take(8)) said.AppendLine("   " + one);
        }
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText("Temp/Shots/guests.txt", said.ToString());
        return said.ToString();
    }
}
