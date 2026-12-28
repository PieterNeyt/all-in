using System;
using System.Linq;

// Where he goes in a large castle while he hunts nobody, apart from the scene: a while in a room of his own choice, then a while after somebody, and so on. He never knows more than the part of the castle.
public class HunterTravel
{
    // In a room; after somebody half as long.
    const float ShortStay = 60f, LongStay = 120f, Alone = 120f;
    const int InRow = 2;

    readonly Random chance;
    // By body, for how many seconds he has not been near him.
    readonly float[] quiet = new float[4];
    float left;
    int last = -1, row;

    // The body he is after, or -1 when it is a room.
    public int Whom { get; private set; } = -1;
    public int Room { get; private set; } = -1;
    // Nobody is left alone for longer than this: he comes near him first.
    public bool IsLong => Whom >= 0 && quiet[Whom] >= Alone;
    // He is busy in a room of his own choice: then it is quiet everywhere else.
    public bool Stays(int room) => left > 0f && Room == room;

    public HunterTravel(Random chance) => this.chance = chance;

    public void Begin()
    {
        (left, last, row, Whom, Room) = (0f, -1, 0, -1, -1);
        Array.Clear(quiet, 0, quiet.Length);
    }

    public void Step(float delta)
    {
        left -= delta;
        for (int i = 0; i < quiet.Length; i++) quiet[i] += delta;
    }

    public void Met(int body) => quiet[body] = 0f;

    // MayGo: of a body, whether he can be after it now. Room: one he can come to.
    public void Choose(Func<int, bool> mayGo, Func<int> room)
    {
        int[] fit = Array.FindAll(new[] { 0, 1, 2, 3 }, body => mayGo(body) && (body != last || row < InRow));
        bool isAlone = Array.Exists(fit, body => quiet[body] >= Alone);
        if (left > 0f && (Whom >= 0 ? mayGo(Whom) : Room >= 0 && !isAlone)) return;
        left = ShortStay + (LongStay - ShortStay) * (float)chance.NextDouble();
        if (fit.Length == 0) (last, row) = (-1, 0);
        if (fit.Length == 0 || !isAlone && Room < 0)
        {
            (Whom, Room) = (-1, room());
            return;
        }
        (Whom, Room) = (fit.OrderByDescending(body => quiet[body]).ThenBy(_ => chance.Next()).First(), -1);
        left /= 2f;
        row = Whom == last ? row + 1 : 1;
        last = Whom;
    }
}
