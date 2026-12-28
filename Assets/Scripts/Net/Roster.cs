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
        // The seat he would like to have while all of them are taken.
        public Seat Wish;
    }

    readonly Seat[] seats;
    int left;

    public Roster(int most)
    {
        seats = new Seat[most];
        for (int i = 0; i < most; i++) seats[i] = new Seat();
    }

    public int BodyOf(ulong id) => Array.FindIndex(seats, s => s.IsHere && s.Id == id);
    // Also of whoever left; empty when nobody had it.
    public string PersonOf(int body) => seats[body].Person;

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

    // The next body to the right, 1, or to the left, -1, that nobody has. Nobody is ever put out of his own.
    // While all are taken it asks for that of somebody else, and somebody who is asked says yes with any arrow.
    public void Turn(ulong id, int way)
    {
        int now = BodyOf(id), most = seats.Length;
        if (now < 0) return;
        for (int i = 1; i < most; i++)
        {
            int next = (now + way * i + most * i) % most;
            if (seats[next].IsHere) continue;
            Swap(now, next);
            return;
        }
        int asker = Array.FindIndex(seats, s => s.Wish == seats[now]);
        if (asker >= 0)
        {
            Swap(now, asker);
            return;
        }
        int asked = ((seats[now].Wish == null ? now : Array.IndexOf(seats, seats[now].Wish)) + way + most) % most;
        // Past the last one he asks nobody any more.
        seats[now].Wish = asked == now ? null : seats[asked];
    }

    // The body this one asks for, or -1.
    public int WishOf(ulong id)
    {
        int body = BodyOf(id);
        return body < 0 || seats[body].Wish == null ? -1 : Array.IndexOf(seats, seats[body].Wish);
    }

    // What was asked was about who had what before.
    void Swap(int one, int other)
    {
        (seats[one], seats[other]) = (seats[other], seats[one]);
        ForgetWishes();
    }

    void ForgetWishes()
    {
        foreach (Seat seat in seats) seat.Wish = null;
    }

    // Before the night the place is free at once.
    public void Leave(ulong id, bool isKept)
    {
        int body = BodyOf(id);
        if (body < 0) return;
        ForgetWishes();
        if (!isKept) seats[body] = new Seat();
        else (seats[body].IsHere, seats[body].LeftAt) = (false, left++);
    }
}
