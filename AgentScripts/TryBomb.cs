using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// The bomb in the bedroom in the light of the game: how it grows, a part that is put on, and how it lives when it is whole. trial.sh Night TryBomb TryBomb.Run "[\"all\"]" 300. Pictures Temp/Shots/bomb_*.png
public static class TryBomb
{
    const float Step = 1f / 30f;
    static readonly List<string> said = new List<string>();

    // Stands for the code of the board, that calls Show every frame.
    class Shows : MonoBehaviour
    {
        public BombLook Look;
        public int Parts, Of = 12;
        void Update() => Look.Show(Parts, Of);
    }

    // Where one stands, which way he looks and how far down, in the bedroom.
    static readonly (string name, Vector3 at, float turn, float down)[] Views =
    {
        ("door", new Vector3(0.5f, 0f, -4.0f), 48f, 4f), ("bed", new Vector3(0.6f, 0f, 0.7f), 148f, 6f), ("front", new Vector3(0.1f, 0f, -2.0f), 92f, 8f), ("left", new Vector3(-3.6f, 0f, -1.4f), 97f, 2f), ("behind", new Vector3(4.6f, 0f, -0.9f), 238f, 10f),
    };

    static void Stand(int view)
    {
        var (_, at, turn, down) = Views[view];
        Transform room = House.Now.Rooms[NightRing.Bedroom].transform;
        Crew.Now.Mine.Place(room.TransformPoint(at + Vector3.up * 0.03f), room.eulerAngles.y + turn, down);
    }

    static async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await Awaitable.NextFrameAsync();
    }

    public static async Task<string> Run(string what)
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        var hands = new NightHands("Temp/Shots/bomb_", 280f, said.Add);
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            Application.runInBackground = true;
            Hunter.Now.enabled = false;
            Crew.Now.Mine.HasControl = false;
            BombLook look = Object.FindAnyObjectByType<BombLook>();
            // In the merged game BombPlace calls Show as well.
            foreach (MonoBehaviour other in look.GetComponents<MonoBehaviour>()) if (other != look) other.enabled = false;
            var shows = look.gameObject.AddComponent<Shows>();
            shows.Look = look;
            Time.captureDeltaTime = Step;
            said.Add($"heights {string.Join(" ", Array.ConvertAll(look.Heights, h => h.ToString("0.00")))}");

            if (what == "all" || what == "views")
                foreach (int parts in new[] { 0, 5, 12 })
                {
                    shows.Parts = parts;
                    for (int v = 0; v < Views.Length; v++)
                    {
                        Stand(v);
                        await Frames(75);
                        { hands.Shoot($"{Views[v].name}_{parts:00}"); await Frames(1); }
                    }
                }
            if (what == "all" || what == "steps")
            {
                Stand(2);
                for (int parts = 0; parts <= 12; parts++)
                {
                    shows.Parts = parts;
                    // A jump, so that nothing falls.
                    shows.Of = 13;
                    await Frames(2);
                    shows.Of = 12;
                    await Frames(45);
                    { hands.Shoot($"step_{parts:00}"); await Frames(1); }
                }
            }
            if (what == "all" || what == "puton")
                foreach (int parts in new[] { 4, 11 })
                {
                    Stand(2);
                    (shows.Parts, shows.Of) = (parts, 13);
                    await Frames(2);
                    shows.Of = 12;
                    await Frames(60);
                    shows.Parts = parts + 1;
                    float before = Time.time;
                    foreach (int at in new[] { 3, 6, 8, 10, 13, 17, 22, 30, 42 })
                    {
                        await hands.Until("the moment", () => Time.time - before >= at * Step - 0.001f, 60f);
                        { hands.Shoot($"put{parts + 1:00}_{at:00}"); await Frames(1); }
                    }
                }
            if (what == "all" || what == "count")
                foreach (int of in new[] { 6, 8, 10, 12 })
                {
                    (shows.Parts, shows.Of) = (0, of);
                    await Frames(5);
                    for (int parts = 1; parts <= of; parts++)
                    {
                        shows.Parts = parts;
                        await Frames(70);
                        int there = 0, plates = 0;
                        foreach (Transform step in look.Steps) if (step.gameObject.activeSelf) there++;
                        string words = "";
                        for (int i = 0; i < 3; i++) if (look.Plates[i].gameObject.activeSelf) (words, plates) = (words + Array.IndexOf(look.Digits, look.Plates[i].sharedMesh), plates + 1);
                        int percent = BombLook.PercentOf(parts, of);
                        if (words != percent.ToString() || there != BombLook.StepOf(parts, of) || look.IsAlive != (parts == of)) said.Add($"WRONG {parts} of {of}: sign {words}, {there} steps, alive {look.IsAlive}");
                    }
                    said.Add($"of {of} done");
                }
        }
        catch (Exception e) { said.Add("STOPPED " + e); }
        finally { (Time.captureDeltaTime, AudioListener.volume) = (0f, loud); }
        return "\n" + string.Join("\n", said);
    }
}
