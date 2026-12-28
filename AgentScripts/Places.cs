using System.Linq;
using UnityEngine;

// How many places for loot and to hide every room has, and which secret ways. Night scene open, not playing.
//   unity command --project-path . script run --file AgentScripts/Places.cs --entry Places.Count
public static class Places
{
    public static string Count()
    {
        House house = Object.FindAnyObjectByType<House>();
        return "\n" + string.Join("\n", house.Rooms.Where(r => r != null).Select(room =>
        {
            Stash[] stashes = room.GetComponentsInChildren<Stash>(true);
            string kinds = string.Join(", ", stashes.GroupBy(s => s.Kind).Select(g => $"{g.Count()} {g.Key}")), sizes = string.Join(", ", stashes.GroupBy(s => s.Most).Select(g => $"{g.Count()} {g.Key}"));
            return $"{room.name}: {stashes.Length} for loot ({kinds}; {sizes}), {room.GetComponentsInChildren<HidePlace>(true).Length} to hide, {room.GetComponentsInChildren<Hook>(true).Length} hooks, ways: {string.Join(", ", room.GetComponentsInChildren<DuctEnd>(true).Select(e => e.Kind))}";
        }));
    }
}
