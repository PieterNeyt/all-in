using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Late for dinner, in the scene Castle. Pictures in Temp/Shots/late_*.png, each named after what he does then. Where: open, table (crouched under the nearest thing that hides),
// corner (small room), away (looks, and runs away from him), nolook, or cubicle (the last one of the bath house). Measured: no pictures, because a picture makes a long frame itself.
public static class TryLate
{
    const int BathHouse = 5;

    public static async Task<string> Run(string where = "open", int room = 3, bool isMeasured = false)
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 14f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        typeof(Moving).GetMethod("GoTo", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(castle, new object[] { where == "cubicle" ? BathHouse : room });
        await Task.Delay(800);
        Player me = NetStage.Now.Me;
        if (where == "table") log.AppendLine(Hide(me) ? "hidden" : "nothing to hide under in this room");
        var torn = castle.Here.GetComponentInChildren<TornDoor>();
        if (where == "cubicle") me.Place(torn.Step + torn.Leaf.parent.forward * 1.1f + Vector3.up * 0.03f, torn.Leaf.parent.eulerAngles.y + 180f, 0f);
        castle.SetClock(24);
        CatchPhase before = CatchPhase.None;
        float shot = 0f, over = 0f, lastStep = Time.time;
        int n = 0;
        var frames = new List<(float seconds, CatchPhase phase, float at)>();
        void Picture(string name)
        {
            if (!isMeasured) ScreenCapture.CaptureScreenshot($"Temp/Shots/late_{where}_{n++:00}_{name}.png");
        }
        Vector3 stood = me.transform.position;
        for (float end = Time.realtimeSinceStartup + 90f; Time.realtimeSinceStartup < end && Object.FindAnyObjectByType<Dinner>() == null;)
        {
            await Task.Yield();
            LateCatch late = LateCatch.Here;
            if (late == null) continue;
            if (castle.State.IsOver && over == 0f) over = Time.time;
            CatchPhase now = late.State.Phase;
            // How long a frame took is only known in the next one, so it belongs to the phase of before.
            if (now != CatchPhase.None) frames.Add((Time.unscaledDeltaTime, before, Time.time - over));
            if (now != before)
            {
                log.AppendLine($"{Time.time - over:0.00} s {now}: he is {(late.Host.transform.position - me.transform.position).magnitude:0.0} m away, he shows {late.Host.gameObject.activeSelf}, I moved {(me.transform.position - stood).magnitude:0.00} m{(torn != null ? $", cubicle shut {torn.IsShut}" : "")}");
                (before, shot) = (now, 0f);
            }
            // Turns to him slowly, as somebody who hears a cough.
            bool isLooking = where != "nolook" && now is CatchPhase.Stands or CatchPhase.Waits && Time.time - lastStep > 1f;
            if (now is not (CatchPhase.Stands or CatchPhase.Waits)) lastStep = Time.time;
            if (isLooking) me.Look(new Vector2(Mathf.Clamp(Mathf.DeltaAngle(me.transform.eulerAngles.y, Quaternion.LookRotation(late.Host.transform.position - me.transform.position).eulerAngles.y), -200f * Time.deltaTime, 200f * Time.deltaTime), 0f));
            if (where == "away" && now == CatchPhase.Runs) me.Move(Vector2.up, true, false, Time.deltaTime);
            if (now == CatchPhase.None || now == CatchPhase.Silent && where != "cubicle" || Time.time < shot) continue;
            shot = Time.time + (now is CatchPhase.Runs or CatchPhase.Holds or CatchPhase.Waits ? 0.2f : 0.8f);
            Picture(now.ToString());
        }
        for (int i = 0; i < 14; i++)
        {
            await Task.Delay(400);
            Picture("dinner");
        }
        var dinner = Object.FindAnyObjectByType<Dinner>();
        log.AppendLine($"{(isMeasured ? "without pictures" : "WITH PICTURES, so the times say nothing")}, longest frames: {string.Join(", ", frames.OrderByDescending(f => f.seconds).Take(6).Select(f => $"{f.seconds * 1000f:0} ms in {f.phase} at {f.at:0.00} s"))}");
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
