using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Three pictures of every shot of the two films of the lord, a row for each shot, with for every shot what was in the way of the view and how far his hands were from what they hold. And the mirror door in the game. scenes.sh makes the sheets.
public static class TryScenes
{
    const string Kept = "Night kept by name";

    static async Task Until(System.Func<bool> isSo, float seconds, string what)
    {
        for (float until = Time.realtimeSinceStartup + seconds; !isSo(); await Task.Yield())
            if (Time.realtimeSinceStartup > until) throw new System.Exception($"No {what}.");
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until; await Task.Yield()) { }
    }

    static Task Ready() => Until(() => NightHands.IsPlaying && Crew.Now.Mine.HasControl, 60f, "game");

    static async Task<string> Film(EndStage stage, LordFilm film, float[] shots, System.Func<int, Vector3> subject, System.Func<float> apart, System.Func<int> aside, string name)
    {
        await Until(() => film.IsOn, 10f, name);
        int count = shots.Length, made = 0;
        int[] frames = new int[count], hidden = new int[count], inside = new int[count], outside = new int[count];
        var gap = new float[count];
        float longest = 0f;
        int put = 0;
        for (; LastDay.Now.Is(stage) && film.IsOn; await Task.Yield())
        {
            float t = film.Since;
            int shot = System.Array.FindLastIndex(shots, s => s <= t);
            // Of the last shot only the beginning is known here.
            float ends = shot + 1 < count ? shots[shot + 1] : shots[shot] + 2.2f, at = shots[made / 3 < count ? made / 3 : 0];
            if (made < count * 3 && t >= at + new[] { 0.2f, 0.5f, 0.88f }[made % 3] * ((made / 3 + 1 < count ? shots[made / 3 + 1] : at + 2.2f) - at)) ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{made++:000}.png");
            longest = Mathf.Max(longest, Time.deltaTime);
            put = Mathf.Max(put, aside());
            // The frame of a cut still shows the shot before it.
            if (t < shots[shot] + 0.1f || t > ends && shot + 1 < count) continue;
            Vector3 eye = Crew.Now.View.transform.position, to = subject(shot), seen = Crew.Now.View.WorldToViewportPoint(to);
            frames[shot]++;
            if (Physics.Linecast(eye, Vector3.Lerp(eye, to, 0.85f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) hidden[shot]++;
            if (Physics.CheckSphere(eye, 0.06f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) inside[shot]++;
            if (seen.z < 0f || seen.x is < 0f or > 1f || seen.y is < 0f or > 1f) outside[shot]++;
            gap[shot] = Mathf.Max(gap[shot], apart());
        }
        return $"\n{name}: {put} things put aside, longest frame {longest * 1000f:0} ms\n" + string.Join("\n", Enumerable.Range(0, count).Select(i => $"  row {i + 1}: {frames[i]} frames, subject behind something in {hidden[i]}, out of the picture in {outside[i]}, view inside something in {inside[i]}, hands {gap[i] * 1000f:0} mm off"));
    }

    // Mild: no blood, no scares, a calm camera and few flashes.
    public static async Task<string> Films(bool isMild)
    {
        await Ready();
        Setting[] all = { Settings.Gore, Settings.JumpScares, Settings.CalmCamera, Settings.FewFlashes };
        int[] before = System.Array.ConvertAll(all, one => one.Value), mild = { 0, 0, 1, 1 };
        string name = isMild ? "mild" : "scenes";
        try
        {
            if (isMild) for (int i = 0; i < all.Length; i++) all[i].Value = mild[i];
            LordTurning turning = Object.FindAnyObjectByType<LordTurning>();
            LordSlaughter slaughter = Object.FindAnyObjectByType<LordSlaughter>();
            LastDay.Now.SendMessage("Go", EndStage.Turning);
            string said = await Film(EndStage.Turning, turning, LordTurning.Shots, shot => shot == 1 ? LordGrip.At(1) : Lord.Now.Bones.Head.position, () => turning.Apart, () => turning.Aside, name + "_a");
            // While she is about it, it is about her.
            return said + await Film(EndStage.Slaughter, slaughter, LordSlaughter.Shots, shot => shot is 3 or 4 or 5 ? slaughter.Maid.Body.TransformPoint(0f, 1.1f, 0f) : Lord.Now.Bones.Chest.position, () => slaughter.Apart, () => slaughter.Aside, name + "_b");
        }
        finally { for (int i = 0; i < all.Length; i++) all[i].Value = before[i]; }
    }

    // On the road of a real last day, right before the last door: shut, staring, tearing and open.
    public static async Task<string> Door()
    {
        await Ready();
        bool hadSave = PlayerPrefs.HasKey(Kept);
        string save = PlayerPrefs.GetString(Kept, "");
        try
        {
            Shop.Now.State.Parts = 15;
            Night.Now.Keep();
            NightSave.Choose(true);
            SceneManager.LoadScene(NightSave.Scene);
            await Wait(2f);
            await Until(() => NightHands.IsPlaying && Crew.Now.Mine.HasControl && NightHands.State.Phase == NightPhase.Home, 60f, "kept game");
            Chores.Now.State.Parts = Chores.PartsFor(1);
            await Until(() => LastDay.Now.Is(EndStage.Asked), 5f, "last day");
            LastDay day = LastDay.Now;
            // The stages would go on by themselves.
            day.enabled = false;
            int place = day.Road.Count - 2, room = day.Road[place], port = day.PortTo(place);
            (day.State.Stage, day.State.Passed) = (EndStage.Road, place);
            RoomSpot door = House.Now.PortOf(room, port);
            RoomSpot From(float far) => new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * far + Vector3.up * 0.05f, door.Turn);
            var said = new List<string>();
            int made = 0;
            async Task Shoot(string what)
            {
                ScreenCapture.CaptureScreenshot($"Temp/Shots/mirror_{made++:000}.png");
                said.Add(what);
                await Wait(0.15f);
            }
            async Task Stand(float far)
            {
                House.Now.Bring(From(far));
                await Wait(1.5f);
                NightHands.LookAt(House.Now.World(door) + Vector3.up * 1.5f);
                await Wait(0.8f);
            }
            await Stand(5.2f);
            await Shoot("far, shut");
            await Stand(2.6f);
            await Shoot("near, shut");
            await Stand(1.7f);
            await Shoot("yourself");
            await Stand(3.4f);
            House.Now.Open(room, port, true);
            foreach (float at in new[] { 1.6f, 1.4f, 1.4f, 3f })
            {
                await Wait(at);
                await Shoot("opening");
            }
            return $"{NightHands.Name(room)}, door {port}: {string.Join(", ", said)}";
        }
        finally
        {
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
    }
}
