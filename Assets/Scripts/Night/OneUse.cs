using UnityEngine;

// What the things of Gerald that are used up have in common.
public static class OneUse
{
    // Between two nights whatever is let go is cleared away at once.
    public static bool IsHome => Night.Now.State.Phase == NightPhase.Home;

    // Whoever plays here holds it and presses the key for it. Says what it does until then.
    public static bool IsPressed(Good what, string words) => CanPress(what, words) && Keys.Down(Do.Tool);

    public static bool CanPress(Good what, string words)
    {
        Player me = Crew.Now.Mine;
        if (Bags.Now.Held(Crew.Now.Me) != what || !me.HasControl || !Tools.CanUse(Crew.Now.Me) || Hunter.Now.IsHidden(Crew.Now.Me)) return false;
        me.Tell(Prompts.Key(Do.Tool) + " " + words);
        return true;
    }

    // On the floor before his feet, or between them when something stands there.
    public static RoomSpot Before(int body, float far)
    {
        RoomSpot at = Crew.Now.At(body);
        NpcGround ground = House.Now.Ground(at.Room);
        return new RoomSpot(at.Room, ground.Stands(at.At + Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * far, 0.15f, out Vector3 floor) || ground.Stands(at.At, 0f, out floor) ? floor : at.At, at.Turn);
    }

    // In the places of its room, and drawn as that room is.
    public static void Put(Transform thing, int at)
    {
        Room room = House.Now.Rooms[at];
        thing.SetParent(room.transform, false);
        House.Mark(thing, at);
        foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !room.IsShown;
    }
}
