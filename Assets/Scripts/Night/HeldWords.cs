using System;

// What one does with the thing in his hand, for whoever just took it, and as long as he holds focus. Things that say it themselves are not here, see OneUse, DoorThings, CompassLook and Trips.
public class HeldWords
{
    const float Reads = 8f;
    const string WitchRoom = "in the witch room, below the stairs of the hall";

    int id;
    float read;

    // Only asked when nothing else is said, so that it waits for the rest.
    public string Now(float delta)
    {
        BagThing held = Bags.Now.Holds(Crew.Now.Me);
        if (held == null || !Crew.Now.Mine.HasControl || Hunter.Now.IsHidden(Crew.Now.Me))
        {
            if (held == null) id = 0;
            return "";
        }
        if (held.Id != id) (id, read) = (held.Id, 0f);
        read += delta;
        return read < Reads || Keys.Held(Do.Focus) ? Of(held) : "";
    }

    static string Of(BagThing held)
    {
        if (Goods.IsBody(held.What)) return Crew.Now.IsPlaying(Goods.Whose(held.What)) ? $"Lay {NetPlayer.NameOf(Goods.Whose(held.What))} on the circle {WitchRoom}" : "";
        if (Goods.IsPart(held.What)) return "Bring it to Gerald, in your room";
        if (Goods.IsIngredient(held.What)) return "For the kettle. The witch book says what it wants, and when";
        string tool = Prompts.Key(Do.Tool);
        int me = Crew.Now.Me;
        return held.What switch
        {
            Good.Torch => tool + (Tools.Now.IsLit(me) ? " Put it out" : " Light it. He sees it too"),
            Good.Goggles => Tools.Left(me) <= 0f ? "The battery is empty until the next night" : tool + (Tools.Now.IsWearing(me) ? " Take them off" : " Put them on: friends, he and fresh footprints glow"),
            Good.Horn => tool + " Blow. Who is near lets go and flees" + (held.Used >= Tools.HornBlows - 1f ? ". Once more" : ""),
            Good.Broom => tool + " Hit. It dazes him, and then it is broken",
            Good.Spell or Good.Welder or Good.Crowbar or Good.GoldTooth => LockWords(held.What),
            Good.SoulWick => "Light the kettle with it, " + WitchRoom,
            Good.Brew => "Throw it over the body on the circle",
            Good.LonelyHeart => "Put it down in a room. Its bell leads you back there",
            Good.BombPart => "Put it on the bomb, in your room",
            Good.Proof => "Bring it to the porter, at the desk in the great hall",
            _ => "",
        };
    }

    static string LockWords(Good tool) => Night.Now.IsOpened(Locks.RoomOf(tool)) ? "That door is open already" : tool switch
    {
        Good.Spell => "Read it at the door that is sealed",
        Good.Welder => "For the door that is welded shut",
        Good.Crowbar => "For the door that is boarded up",
        Good.GoldTooth => "For the door with a mouth. It misses a tooth",
        _ => throw new ArgumentException($"{tool} opens no door."),
    };
}
