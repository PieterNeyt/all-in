using System.Threading.Tasks;
using UnityEngine;

// The two films of the lord in the scene Night. trial.sh Night TryLord TryLord.Turning "[]" 90; also Slaughter, Both, Mild and Moves. Per shot: scenes.sh.
public static class TryLord
{
    static async Task<string> Ready()
    {
        for (float until = Time.realtimeSinceStartup + 60f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        return null;
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until; await Task.Yield()) { }
    }

    // A picture every so many seconds of the film itself.
    static async Task Sheet(EndStage stage, string name, float every)
    {
        LordFilm film = stage == EndStage.Turning ? Object.FindAnyObjectByType<LordTurning>() : Object.FindAnyObjectByType<LordSlaughter>();
        for (int i = 0; LastDay.Now.Is(stage); await Task.Yield())
        {
            if (!film.IsOn || film.Since < i * every) continue;
            ScreenCapture.CaptureScreenshot($"Temp/Shots/{name}_{i++:000}.png");
        }
    }

    static void Go(EndStage stage) => LastDay.Now.SendMessage("Go", stage);

    static string Now() => $"stage {LastDay.Now.State.Stage}, control {Crew.Now.Mine.HasControl}, room {Crew.Now.At(Crew.Now.Me).Room}";

    public static async Task<string> Turning()
    {
        if (await Ready() is string wrong) return wrong;
        // As on the last day: he has all his parts.
        Shop.Now.MakeWhole();
        await Wait(1.5f);
        Go(EndStage.Turning);
        await Wait(1.2f);
        string ducks = $"ducked {Shop.Now.Gerald.IsDucked} danger {Shop.Now.Gerald.IsInDanger} head {Shop.Now.transform.InverseTransformPoint(Shop.Now.Gerald.Head.position):0.00}, ";
        await Sheet(EndStage.Turning, "turning", 0.4f);
        return ducks + Now();
    }

    public static async Task<string> Slaughter()
    {
        if (await Ready() is string wrong) return wrong;
        Go(EndStage.Slaughter);
        await Sheet(EndStage.Slaughter, "slaughter", 0.4f);
        await Wait(1f);
        ScreenCapture.CaptureScreenshot("Temp/Shots/slaughter_after.png");
        await Wait(0.3f);
        return Now();
    }

    // The film in which nothing is bloody, nothing jumps and the camera is calm.
    public static async Task<string> Mild()
    {
        if (await Ready() is string wrong) return wrong;
        Setting[] all = { Settings.Gore, Settings.JumpScares, Settings.CalmCamera, Settings.FewFlashes };
        int[] before = System.Array.ConvertAll(all, one => one.Value);
        try
        {
            (Settings.Gore.Value, Settings.JumpScares.Value, Settings.CalmCamera.Value, Settings.FewFlashes.Value) = (0, 0, 1, 1);
            Go(EndStage.Turning);
            await Sheet(EndStage.Turning, "mildturn", 0.8f);
            await Sheet(EndStage.Slaughter, "mildkill", 0.8f);
        }
        finally { for (int i = 0; i < all.Length; i++) all[i].Value = before[i]; }
        return Now();
    }

    // Both, one after the other, twice: the last day can begin again. The second time stopped in the middle.
    public static async Task<string> Both()
    {
        if (await Ready() is string wrong) return wrong;
        Go(EndStage.Turning);
        await Sheet(EndStage.Turning, "both", 1f);
        await Sheet(EndStage.Slaughter, "bothkill", 1f);
        string first = Now();
        Go(EndStage.Asked);
        await Wait(1f);
        ScreenCapture.CaptureScreenshot("Temp/Shots/both_mended.png");
        await Wait(0.3f);
        Go(EndStage.Turning);
        await Wait(8f);
        LastDay.Now.Next(EndStage.Turning);
        await Wait(9f);
        LastDay.Now.Next(EndStage.Slaughter);
        await Wait(1f);
        return $"{first}; again: {Now()}";
    }

    // How he walks, runs, goes through a door and slides: the most that a standing foot moves in a frame, in millimetres.
    public static async Task<string> Moves()
    {
        if (await Ready() is string wrong) return wrong;
        Crew.Now.Mine.HasControl = false;
        Lord lord = Lord.Now;
        int room = House.Now.Behind(NightRing.Hall, NightRing.Left, out int port);
        string said = "";
        int made = 0;
        foreach ((LordPose pose, float speed) in new[] { (LordPose.Walk, 1.4f), (LordPose.Run, 5.2f), (LordPose.CarryBomb, 0.9f) })
        {
            lord.Hide();
            float z = -3f, worst = 0f, next = 0f, begun = Time.time;
            var before = new Vector3[2];
            int steps = 0;
            void Count(Vector3 at, float hard) => steps++;
            lord.Stepped += Count;
            while (z < 7f)
            {
                House.Now.Fly(NightRing.Hall, NightRing.DoorId(NightRing.Hall, NightRing.Left), NightRing.DoorId(room, port));
                RoomSpot way = House.Now.PortOf(NightRing.Hall, NightRing.Left);
                Vector3 door = House.Now.World(way);
                Quaternion inwards = Quaternion.Euler(0f, way.Turn + House.Now.Rooms[NightRing.Hall].transform.eulerAngles.y + 180f, 0f);
                z += speed * Time.deltaTime;
                Vector3 at = door + inwards * new Vector3(0f, 0f, z);
                lord.Show(pose, at, inwards.eulerAngles.y, speed);
                for (int i = 0; i < 2; i++)
                {
                    // Its ball, while it is on the floor.
                    Vector3 ball = lord.Bones.Legs[i].End.TransformPoint(0f, -0.11f, 0.15f);
                    if (ball.y < door.y + 0.035f && before[i].y < door.y + 0.035f && z > -2f) worst = Mathf.Max(worst, Vector3.ProjectOnPlane(ball - before[i], Vector3.up).magnitude);
                    before[i] = ball;
                }
                Crew.Now.View.transform.position = door + inwards * new Vector3(3.6f, 1.5f, Mathf.Max(z, 0.4f) + 1.6f);
                Crew.Now.View.transform.LookAt(at + Vector3.up * 1.5f);
                if (Time.time - begun > next)
                {
                    next += 10f / speed / 16f;
                    ScreenCapture.CaptureScreenshot($"Temp/Shots/moves_{made++:000}.png");
                }
                await Task.Yield();
            }
            lord.Stepped -= Count;
            said += $"{pose} at {speed}: {steps} steps, slides {worst * 1000f:0.0} mm at most in a frame; ";
        }
        lord.Hide();
        House.Now.Land();
        return said;
    }
}
