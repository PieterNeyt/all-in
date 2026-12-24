using System;

// Who has which body, by the number of its Speaker. Nobody twice. Only on the computer of the host, without the scene and without Unity.
public class Roster
{
    class Seat
    {
        public ulong Id;
        // Of the computer; it stays when somebody leaves the night, so that the same body waits.
        public string Person = "";
        public bool IsHere;
        public int LeftAt;
    }

    readonly Seat[] seats;
    int left;

    public Roster(int most)
    {
        seats = new Seat[most];
        for (int i = 0; i < most; i++) seats[i] = new Seat();
    }

    public int BodyOf(ulong id) => Array.FindIndex(seats, s => s.IsHere && s.Id == id);

    // The own body of before, otherwise one that nobody had, otherwise that of whoever is away the longest.
    public int Enter(ulong id, string person)
    {
        int body = Array.FindIndex(seats, s => !s.IsHere && s.Person == person);
        if (body < 0) body = Array.FindIndex(seats, s => s.Person == "");
        if (body < 0)
            for (int i = 0; i < seats.Length; i++)
                if (!seats[i].IsHere && (body < 0 || seats[i].LeftAt < seats[body].LeftAt)) body = i;
        if (body < 0) throw new InvalidOperationException("Everybody is here already.");
        seats[body] = new Seat { Id = id, Person = person, IsHere = true };
        return body;
    }

    // Taking the body of somebody else swaps the two. Whoever is ready keeps his.
    public bool Choose(ulong id, int wanted, Predicate<ulong> isReady)
    {
        int now = BodyOf(id);
        if (now < 0 || wanted < 0 || wanted >= seats.Length || wanted == now || isReady(id) || seats[wanted].IsHere && isReady(seats[wanted].Id)) return false;
        (seats[now], seats[wanted]) = (seats[wanted], seats[now]);
        return true;
    }

    // Before the night the place is free at once.
    public void Leave(ulong id, bool isKept)
    {
        int body = BodyOf(id);
        if (body < 0) return;
        if (!isKept) seats[body] = new Seat();
        else (seats[body].IsHere, seats[body].LeftAt) = (false, left++);
    }
}
