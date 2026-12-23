using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Late for dinner, in the scene Castle. Pictures in Temp/Shots/late_*.png, each named after what he does then. Where: open, table (crouched under the nearest thing that hides),
// corner (small room), away (looks, and runs away from him), or nolook.
public static class TryLate
{
    public static async Task<string> Run(string where = "open", int room = 3)
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 14f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        typeof(Moving).GetMethod("GoTo", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(castle, new object[] { room });
        await Task.Delay(800);
        Player me = NetStage.Now.Me;
        if (where == "table") log.AppendLine(Hide(me) ? "hidden" : "nothing to hide under in this room");
        castle.SetClock(24);
        CatchPhase before = CatchPhase.None;
        float shot = 0f, over = 0f, longest = 0f, lastStep = Time.time;
        int n = 0;
        Vector3 stood = me.transform.position;
        for (float end = Time.realtimeSinceStartup + 90f; Time.realtimeSinceStartup < end && Object.FindAnyObjectByType<Dinner>() == null;)
        {
            await Task.Yield();
            LateCatch late = LateCatch.Here;
            if (late == null) continue;
            if (castle.State.IsOver && over == 0f) over = Time.time;
            CatchPhase now = late.State.Phase;
            if (now != CatchPhase.None) longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            if (now != before)
            {
                log.AppendLine($"{Time.time - over:0.00} s {now}: he is {(late.Host.transform.position - me.transform.position).magnitude:0.0} m away, he shows {late.Host.gameObject.activeSelf}, I moved {(me.transform.position - stood).magnitude:0.00} m");
                (before, shot) = (now, 0f);
            }
            // Turns to him slowly, as somebody who hears a cough.
            bool isLooking = where != "nolook" && now is CatchPhase.Stands or CatchPhase.Waits && Time.time - lastStep > 1f;
            if (now is not (CatchPhase.Stands or CatchPhase.Waits)) lastStep = Time.time;
            if (isLooking) me.Look(new Vector2(Mathf.Clamp(Mathf.DeltaAngle(me.transform.eulerAngles.y, Quaternion.LookRotation(late.Host.transform.position - me.transform.position).eulerAngles.y), -200f * Time.deltaTime, 200f * Time.deltaTime), 0f));
            if (where == "away" && now == CatchPhase.Runs) me.Move(Vector2.up, true, false, Time.deltaTime);
            if (now is CatchPhase.None or CatchPhase.Silent || Time.time < shot) continue;
            shot = Time.time + (now is CatchPhase.Runs or CatchPhase.Holds ? 0.2f : 0.8f);
            ScreenCapture.CaptureScreenshot($"Temp/Shots/late_{where}_{n++:00}_{now}.png");
        }
        for (int i = 0; i < 14; i++)
        {
            await Task.Delay(400);
            ScreenCapture.CaptureScreenshot($"Temp/Shots/late_{where}_{n++:00}_dinner.png");
        }
        var dinner = Object.FindAnyObjectByType<Dinner>();
        log.AppendLine($"longest frame {longest * 1000f:0} ms");
        log.AppendLine(dinner == null ? "NO DINNER" : $"step {(DinnerStep)dinner.State.Step}, late {Carried.WereLate}, seats {dinner.Table.State.Seats[0]} {dinner.Table.State.Seats[1]}, control {NetStage.Now.Me.HasControl}");
        return log.ToString();
    }

    // The first place in the room where a crouched head has something above it.
    static bool Hide(Player me)
    {
        Vector3 from = me.transform.position;
        for (float far = 0.6f; far < 8f; far += 0.3f)
            for (int i = 0; i < 24; i++)
            {
                if (!(Sight.Floor(from + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * far) is Vector3 floor) || floor.y > from.y + 0.2f) continue;
                if (Physics.CheckSphere(floor + Vector3.up * 0.35f, 0.25f) || !Physics.Raycast(floor + Vector3.up * 0.55f, Vector3.up, 0.6f)) continue;
                me.Place(floor + Vector3.up * 0.03f, i * 15f, 0f);
                for (int k = 0; k < 60; k++) me.Move(Vector2.zero, false, true, 0.02f);
                return true;
            }
        return false;
    }
}
