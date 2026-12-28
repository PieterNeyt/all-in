using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// No other room may stand solid through the room where somebody is. The order of a night in which it went wrong. trial.sh Night TryRooms TryRooms.Run "[]" 60
public static class TryRooms
{
    public static async Task<string> Run()
    {
        for (float until = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying || !Crew.Now.Mine.HasControl; await Task.Yield())
            if (Time.realtimeSinceStartup > until) return "The game did not begin.";
        var told = new StringBuilder();
        Night.Now.State.HasKey = true;
        Night.Now.State.Order = House.Now.Deal(6, NightRooms.Every);
        Night.Now.State.Phase = NightPhase.Out;
        Night.Now.State.Left = 9999f;
        await Wait(0.3f);
        Hunter.Now.Daze(9999f);
        foreach (int room in new[] { 9, 0, 9, 6, 9, 6, 0, 6, 9 })
        {
            House.Now.Bring(NightHands.Inside(room));
            for (int p = 0; p < House.Ports(room); p++) House.Now.Open(room, p, true);
            for (int i = 0; i < 6; i++) {  await Wait(i < 4 ? 0.05f : 0.9f); }
            Tell(told, "brought to " + room);
        }
        return told.ToString();
    }

    static void Tell(StringBuilder told, string when)
    {
        Room here = House.Now.Rooms[House.Now.Here];
        string others = string.Join(", ", House.Now.Rooms.Where(r => r != null && (r.transform.position - here.transform.position).magnitude < 60f).Select(r => $"{r.Name} {here.transform.InverseTransformPoint(r.transform.position).ToString("0")} {r.transform.eulerAngles.y:0} {(r.IsShown ? "shown" : "dark")}"));
        Bounds inside = new Bounds(here.transform.TransformPoint(here.Bounds.center), here.transform.rotation * here.Bounds.size);
        inside.size = new Vector3(Mathf.Abs(inside.size.x) - 1.5f, 2f, Mathf.Abs(inside.size.z) - 1.5f);
        var strange = Physics.OverlapBox(inside.center, inside.extents, Quaternion.identity).Where(c => c.transform.root.GetComponentInParent<Room>() is Room r && r != here).Select(c => $"{c.name} of {c.transform.root.name}").Distinct().Take(8);
        told.AppendLine($"{when}: here {House.Now.Here} {here.Name}; stand: {others}; through it: {string.Join(", ", strange)}; me {here.transform.InverseTransformPoint(Crew.Now.Mine.transform.position).ToString("0.0")}");
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) await Task.Yield();
    }
}
