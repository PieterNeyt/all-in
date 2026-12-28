using System.Linq;

// For trials: these tasks are the ones of tonight, for body 0, and nothing of them is done.
public static class ChoreDealer
{
    public static void Tonight(params int[] tasks)
    {
        // The board has a note for every player, not for all the tasks of a trial.
        if (tasks.Length > Crew.Most) foreach (TaskBoard board in UnityEngine.Object.FindObjectsByType<TaskBoard>(UnityEngine.FindObjectsInactive.Include)) board.enabled = false;
        Chores.Now.State.Night = Night.Now.State.Number;
        Chores.Now.State.Tonight = tasks.Select(task => new ChoreDeal { Task = task, Room = task / 2, IsTogether = task % 2 == 1 }).ToList();
    }
}
