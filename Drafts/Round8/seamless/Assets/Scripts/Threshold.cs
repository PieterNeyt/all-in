using System;
using UnityEngine;

// Where everybody stands in a room that is in the next scene as well, so that they go on standing there.
public static class Threshold
{
    static string room;
    static int me;
    static readonly BodyState[] stood = new BodyState[2];

    // The room that both scenes have, for the moment when the story takes everybody along from inside it.
    static string Shared(string from, string to) => (from, to) switch
    {
        ("Hall", "Castle") => "Bedroom",
        ("Castle", "Dinner") => "Dining hall",
        _ => null,
    };

    // False: they are not both in it, and begin where the next part begins.
    public static bool Leave(string from, string to)
    {
        room = null;
        string wanted = Shared(from, to);
        NetStage stage = NetStage.Now;
        if (wanted == null || stage == null) return false;
        for (int i = 0; i < 2; i++)
        {
            Room here = Mixer.Here.RoomAt(stage.Bodies[i].transform.position);
            if (here == null || here.Name != wanted) return false;
            stood[i] = stage.Bodies[i].State;
            stood[i].Place = here.transform.InverseTransformPoint(stood[i].Place);
            stood[i].Turn -= here.transform.eulerAngles.y;
        }
        (room, me) = (wanted, Array.IndexOf(stage.Bodies, stage.Me));
        return true;
    }

    // In the Start of the next part, after everybody was put at its beginning.
    public static bool Enter()
    {
        if (room == null) return false;
        Room there = Array.Find(UnityEngine.Object.FindObjectsByType<Room>(), r => r.Name == room) ?? throw new InvalidOperationException($"There is no {room} in this scene.");
        NetStage stage = NetStage.Now;
        for (int i = 0; i < 2; i++)
        {
            BodyState now = stood[i];
            (now.Place, now.Turn, now.Speed, now.Wish) = (there.transform.TransformPoint(now.Place), now.Turn + there.transform.eulerAngles.y, Vector3.zero, Vector3.zero);
            stage.Bodies[i].Place(now.Place, now.Turn, now.Up);
            // Whoever crouched still does.
            stage.Bodies[i].Show(now, 1f);
        }
        // With two the network gives everybody their body.
        if (!Session.IsTogether) stage.Partner.Be(me);
        room = null;
        return true;
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => room = null;
}
