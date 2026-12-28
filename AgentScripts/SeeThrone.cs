using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Pictures of the throne room as it is played, at the height of the eyes: trial.sh Night SeeThrone SeeThrone.Run '["all"]' 300. Temp/Shots/throne_*.png
public static class SeeThrone
{
    const int Wide = 1600, High = 900, Room = NightRing.Throne;
    static readonly StringBuilder told = new StringBuilder();
    static RenderTexture picture;

    static Player Mine => Crew.Now.Mine;
    static Camera View => Crew.Now.View;

    public static async Task<string> Run(string what)
    {
        told.Clear();
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        Hunter.Now.enabled = false;
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        Mine.HasControl = false;
        picture = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        View.targetTexture = picture;
        try
        {
            (string name, Vector3 at, Vector3 to)[] places =
            {
                ("door_south", new Vector3(0f, 0f, -7.9f), new Vector3(0f, 3.3f, 8.5f)), ("door_west", new Vector3(-6.2f, 0f, -3.5f), new Vector3(1.5f, 2.2f, 3f)), ("door_east", new Vector3(6.2f, 0f, -3.5f), new Vector3(-1.5f, 2.2f, 3f)),
                ("from_throne", new Vector3(0f, 0.6f, 5.6f), new Vector3(0f, 1.2f, -6f)), ("patches", new Vector3(2.6f, 0f, -2.2f), new Vector3(-0.8f, 0f, 2.6f)), ("throne", new Vector3(0.9f, 0f, 2.9f), new Vector3(0f, 1.5f, 7f)),
                ("windows", new Vector3(0f, 0f, 1.2f), new Vector3(0f, 5.6f, 8.5f)), ("aisle_west", new Vector3(-5.2f, 0f, -1.9f), new Vector3(-5.8f, 1.1f, 6f)), ("aisle_east", new Vector3(5.2f, 0f, 7.6f), new Vector3(5.6f, 1.2f, -4f)),
                ("jewels", new Vector3(-5.1f, 0f, 0.45f), new Vector3(-6.3f, 0.95f, 0.4f)), ("balls", new Vector3(3.3f, 0f, -7f), new Vector3(3.3f, 0.95f, -8.2f)), ("south_wall", new Vector3(0f, 0f, 0f), new Vector3(0f, 3f, -8.5f)), ("vault", new Vector3(0f, 0f, -6f), new Vector3(0f, 7.5f, 1.5f)),
            };
            foreach ((string name, Vector3 at, Vector3 to) in places.Where(p => what == "all" || p.name.Contains(what)))
            {
                Stand(new RoomSpot(Room, at), to);
                await Wait(1.2f);
                Take(name);
            }
            if (what == "all" || what == "blow") await Blow();
            if (what == "all" || what == "turned") await Turned();
        }
        catch (Exception e) { told.AppendLine($"STOPPED {e}"); }
        View.targetTexture = null;
        return told.ToString();
    }

    // The trumpets when somebody comes in: a sheet of moments.
    static async Task Blow()
    {
        Stand(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 3f)), new Vector3(0f, 1.6f, 9f));
        await Wait(15f);
        Stand(new RoomSpot(Room, new Vector3(0.6f, 0f, -7.6f)), new Vector3(-3.6f, 3.2f, -3f));
        for (int i = 0; i < 6; i++) { await Wait(0.3f); Take("blow_" + i); }
    }

    // From every other room the throne room lies next to tonight: another place and another turn.
    static async Task Turned()
    {
        for (int port = 0; port < 3; port++)
        {
            int other = House.Now.Behind(Room, port, out int theirs);
            told.AppendLine($"port {port} leads to {other}");
            if (other < 0) continue;
            RoomSpot door = House.Now.PortOf(other, theirs);
            Vector3 way = Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward;
            Stand(new RoomSpot(other, door.At - way * 2.4f), door.At + way * 6f + Vector3.up * 1.5f);
            House.Now.Open(other, theirs, true);
            await Wait(2.5f);
            Transform room = House.Now.Rooms[Room].transform;
            told.AppendLine($"  from {House.Now.Rooms[other].Name}: at {room.position}, turned {room.eulerAngles.y:0}, shown {House.Now.Rooms[Room].IsShown}");
            Take("through_" + port);
        }
    }

    static void Stand(RoomSpot feet, Vector3 target)
    {
        House.Now.Bring(feet);
        Vector3 way = House.Now.World(new RoomSpot(feet.Room, target)) - View.transform.position;
        Mine.Place(Mine.transform.position, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.time + seconds; Time.time < until; await Task.Yield()) { }
    }

    static void Take(string name)
    {
        RenderTexture.active = picture;
        var copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
        RenderTexture.active = null;
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/throne_{name}.png", copy.EncodeToPNG());
        UnityEngine.Object.Destroy(copy);
        told.AppendLine($"throne_{name}: he stands at {House.Now.SpotOf(Mine.transform.position).At}");
    }
}
