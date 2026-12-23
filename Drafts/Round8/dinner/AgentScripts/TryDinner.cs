using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Plays "Set the table" by its rules, with some mistakes, until the end.
public static class TryDinner
{
    static async Task Wait(float s) { for (float t = Time.time + s; Time.time < t;) await Task.Yield(); }

    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        for (float t = Time.time + 14f; Tune.Entries.Count == 0 || Object.FindAnyObjectByType<DinnerTable>().Rules == null && Time.time < t;) await Task.Yield();
        await Wait(5f);
        var dinner = Object.FindAnyObjectByType<Dinner>();
        DinnerTable table = dinner.Table;
        int n = 0;
        void Shot() => ScreenCapture.CaptureScreenshot($"Temp/Shots/late_{n++:00}.png");
        // First the game after dinner: he stands up, laughs, slams the door.
        dinner.Jump(DinnerStep.Outside);
        DinnerPlay last = DinnerPlay.None;
        float began = Time.time, since = 0f;
        for (float t = Time.time + 75f; table.State.Play != DinnerPlay.On && Time.time < t;)
        {
            if (table.State.Play != last)
            {
                (last, since) = (table.State.Play, Time.time);
                log.AppendLine($"{Time.time - began:0.0} s: {last}, host at {dinner.State.HostAt:0.0}");
            }
            if (since > 0f && Time.time - since > (last == DinnerPlay.Laughs ? 5f : 1f)) { Shot(); since = 0f; }
            await Task.Yield();
        }
        log.AppendLine($"{Time.time - began:0.0} s: {table.State.Play}, step {table.State.Step}, door shut {dinner.HallDoor.IsShut}, locked {dinner.HallDoor.Now.IsLocked}, host here {dinner.State.IsHostHere}, outside {NetStage.Now.Bodies.Count(b => b.transform.position.z < -15.5f)}");
        await Wait(6f); Shot();
        dinner.Jump(DinnerStep.Puzzle);
        await Wait(9f);
        Player me = NetStage.Now.Bodies[0], other = NetStage.Now.Bodies[1];
        for (int i = 0; i < 4; i++) { table.Change(s => table.Rules.Lift(i)); await Wait(0.8f); }
        me.Place(new Vector3(-2.6f, 0f, 1f), 90f, 0f);
        await Wait(1.2f); Shot();
        for (int lid = 0; lid < 4; lid++)
        {
            int card = table.State.Under[lid];
            bool isTaken = false, isLaid = false;
            table.Change(s => isTaken = table.Rules.Take(0, lid));
            await Wait(1f);
            if (lid == 1)
            {
                table.Change(s => table.Rules.Lay(0, 3));
                await Wait(7f); Shot();
                log.AppendLine($"wrong on purpose: mistakes {table.State.Mistakes}, host on {table.State.HostSeat}, friends at {dinner.Tourist.transform.position:0.0} {dinner.Bro.transform.position:0.0}, here {dinner.State.IsHostHere}");
                table.Change(s => table.Rules.Take(0, lid));
                await Wait(1f);
            }
            table.Change(s => isLaid = table.Rules.Lay(0, DinnerRules.RightChair[card]));
            log.AppendLine($"card {card}: taken {isTaken}, laid {isLaid}, right {table.State.CountRight()}, step {table.State.Step}");
            await Wait(2f);
        }
        for (float t = Time.time + 25f; !table.State.IsFifthOut && Time.time < t;) await Task.Yield();
        await Wait(6f); Shot();
        for (int i = 0; i < 6; i++) { table.Change(s => table.Rules.Push(true)); await Wait(0.8f); }
        table.Change(s => table.Rules.Pull());
        log.AppendLine($"fifth out {table.State.IsFifthOut}, board {table.State.Board:0.0}, open {table.State.IsFifthOpen}");
        for (float t = Time.time + 60f; table.State.Step != DinnerStep.Reward && Time.time < t;) await Task.Yield();
        await Wait(6f); Shot();
        table.Change(s => table.Rules.TakeKey());
        await Wait(22f);
        for (float t = Time.time + 25f; dinner != null && dinner.HallDoor.Now.IsLocked && Time.time < t;) await Task.Yield();
        log.AppendLine($"key {table.State.HasKey}, door locked {dinner.HallDoor.Now.IsLocked}, step {table.State.Step}");
        me.Place(dinner.Entrance.bounds.center + Vector3.down * (dinner.Entrance.bounds.extents.y - 0.1f), 0f, 0f);
        await Wait(4.5f); Shot();
        await Wait(8f);
        log.AppendLine("then in " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        return log.ToString();
    }
}
