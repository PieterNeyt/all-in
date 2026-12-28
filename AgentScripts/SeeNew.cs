using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Pictures of rooms in the scene Night with the camera of the game, from every doorway and from the middle: Temp/Shots/new_<room>_<place>.png.
public static class SeeNew
{
    const float Eyes = 1.6f, FromDoor = 1.4f;

    public static async Task<string> Run(int from, int to)
    {
        for (float t = Time.realtimeSinceStartup + 60f; !(NightHands.IsPlaying && Crew.Now.Mine.HasControl) && Time.realtimeSinceStartup < t;) await Awaitable.NextFrameAsync();
        Hunter.Now.enabled = false;
        AudioListener.volume = 0f;
        Player mine = Crew.Now.Mine;
        Camera view = Crew.Now.View;
        mine.HasControl = false;
        view.transform.localPosition = Vector3.up * (Eyes - mine.EyeHeight);
        var picture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var copy = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        view.targetTexture = picture;
        var said = new StringBuilder("\n");
        async Task Take(string name)
        {
            await Awaitable.WaitForSecondsAsync(2.2f);
            await Awaitable.EndOfFrameAsync();
            RenderTexture.active = picture;
            copy.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Temp/Shots/new_{name}.png", copy.EncodeToPNG());
        }
        for (int room = from; room <= to; room++)
        {
            Night.Now.State.Left = Night.Length;
            Room here = House.Now.Rooms[room];
            if (here == null) continue;
            try
            {
                for (int port = 0; port < here.Ports.Length; port++)
                {
                    RoomSpot door = House.Now.PortOf(room, port);
                    House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * FromDoor, door.Turn + 180f));
                    await Take($"{room:00}_{port}");
                }
                said.AppendLine($"{room} {here.Name}: {here.Ports.Length} pictures");
            }
            catch (Exception e) { said.AppendLine($"WRONG {room} {here.Name}: {e.Message}"); }
        }
        view.targetTexture = null;
        return said.ToString();
    }
}
