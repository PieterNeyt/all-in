using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Plays the story: both bodies walk after the host along his own way, until the two are tied. Fast.
public static class SeeStory
{
    public static async Task<string> Run(float speed, float most)
    {
        var log = new StringBuilder();
        var story = Object.FindAnyObjectByType<Story>();
        var actor = Object.FindAnyObjectByType<HostActor>();
        while (!story.Players[0].HasControl && Time.timeSinceLevelLoad < 30f) await Task.Yield();
        foreach (Player player in story.Players) player.HasControl = false;
        Object.FindAnyObjectByType<Partner>().enabled = false;
        var way = new List<Vector3>();
        var at = new[] { 0, 0 };
        var was = (Chapter)(-1);
        int said = -1;
        float begun = Time.time, wall = Time.realtimeSinceStartup;
        Time.timeScale = speed;
        try
        {
            while (story.State.Chapter != Chapter.End && Time.time - begun < most)
            {
                StoryState now = story.State;
                if (now.Chapter != was) log.AppendLine($"{Time.time - begun,6:0.0} s  == {was = now.Chapter}");
                if (now.Spoken != said)
                {
                    said = now.Spoken;
                    if (said > 0) log.AppendLine($"{Time.time - begun,6:0.0} s  {Lines.All[now.Line].Who}: {Lines.All[now.Line].Say(now.Variant).Text}");
                }
                if (now.IsHostHere && (way.Count == 0 || Vector3.Distance(way[way.Count - 1], now.HostAt) > 0.5f)) way.Add(now.HostAt);
                for (int i = 0; i < 2; i++)
                {
                    Player player = story.Players[i];
                    if (now.IsHeld || now.IsTied) continue;
                    // A metre and a half behind him, and in the bedroom to a place of their own.
                    bool isInside = now.Chapter >= Chapter.Bedroom && !now.IsHostWalking && story.Bedroom.bounds.Contains(now.HostAt + Vector3.up);
                    while (at[i] < way.Count - 4 && Flat(way[at[i]] - player.transform.position).magnitude < 0.6f) at[i]++;
                    Vector3 to = way.Count < 5 ? (now.IsHostHere && Flat(now.HostAt - player.transform.position).magnitude > 3f ? now.HostAt : player.transform.position) : isInside && at[i] >= way.Count - 5 ? story.Starts[(int)Chapter.Tied].position + Vector3.right * (0.9f * i) : way[at[i]];
                    Vector3 off = Flat(to - player.transform.position);
                    if (off.magnitude > 0.25f) player.transform.rotation = Quaternion.LookRotation(off);
                    player.Move(off.magnitude > 0.25f ? Vector2.up : Vector2.zero, false, false, Time.deltaTime);
                }
                Shoot();
                await Task.Yield();
            }
            // He runs, and then the castle.
            every = 0.35f;
            for (float t = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < t;) { if (false) { Vector3 off = Flat(story.State.HostAt - story.Players[0].transform.position); if (off.magnitude > 0.2f) story.Players[0].transform.rotation = Quaternion.LookRotation(off); } Shoot(); await Task.Yield(); }
            every = 2f;
            for (float t = Time.realtimeSinceStartup + 24f; Time.realtimeSinceStartup < t;) { Shoot(); await Task.Yield(); }
            log.AppendLine("scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            return log.ToString();
        }
        finally { Time.timeScale = 1f; }
        log.AppendLine($"{Time.time - begun,6:0.0} s  end: {story.State.Chapter}, tied {story.State.IsTied}, chain {story.Chain.IsOn}, {(Time.realtimeSinceStartup - wall):0} s real");
        log.AppendLine($"host {story.State.HostAt:F1}, players {string.Join(" ", story.Players.Select(p => p.transform.position.ToString("F1")))}, friends {string.Join(" ", StoryLinks.Friends.Select(f => f.Body.position.ToString("F1")))}");
        log.AppendLine($"doors {string.Join(", ", new[] { story.WayDoors[0], story.WayDoors[1], story.FriendsDoor, story.BedroomDoor }.Select(d => d.name + (d.IsShut ? " shut" : " open") + (d.Now.IsLocked ? " locked" : "")))}, in room {Object.FindAnyObjectByType<Fixed>().Here.Name}");
        return log.ToString();
    }

    static float every = 1.6f, next;
    static int shots;
    static void Shoot()
    {
        if (Time.realtimeSinceStartup < next) return;
        next = Time.realtimeSinceStartup + every;
        ScreenCapture.CaptureScreenshot($"Temp/Shots/see_{shots++:000}.png");
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
