const fs=require('fs');const H='../../hunter/Check/Sim/';let s=fs.readFileSync(H+'Program.cs','utf8').replace(/\r/g,'');
const r=(a,b)=>{if(s.split(a).length!==2)throw new Error('MISS '+a);s=s.replace(a,()=>b)};
r(`        foreach (Person person in People) prey[person.Body] = person.AsPrey;
        return prey;`,`        foreach (Person person in People) prey[person.Body] = person.AsPrey;
        // The host has all of it a line there and back later than the guest did it, seen from the guest.
        heard.Enqueue(prey);
        while (heard.Count > Late / Delta + 1.5f) heard.Dequeue();
        prey = heard.Peek();
        foreach (Person person in People) prey[person.Body].IsLoose = !person.IsTied;
        return prey;`);
r(`    int Minute =>`,`    public static float Late, Waits;
    readonly Queue<HunterPrey[]> heard = new Queue<HunterPrey[]>();
    public int Grabs, AtHome, Elsewhere, Far, Never;
    readonly Dictionary<Person, Queue<float>> seen = new Dictionary<Person, Queue<float>>();
    bool wasTaking;
    // As the victim has it on his own screen when he is taken.
    void WatchGrab()
    {
        foreach (Person one in People)
        {
            if (!seen.TryGetValue(one, out var far)) seen.Add(one, far = new Queue<float>());
            far.Enqueue(one.Far(Hunter.State.At));
            while (far.Count > Late / Delta + 2.5f) far.Dequeue();
        }
        bool isTaking = Hunter.State.Mood == HunterMood.Drags;
        if (isTaking && !wasTaking)
        {
            Person who = People[Hunter.State.Prey];
            Grabs++;
            if (!who.IsOutside) AtHome++;
            else if (who.At.Room != Hunter.State.At.Room) Elsewhere++;
            if (who.Far(Hunter.State.At) > 2f) Far++;
            if (seen[who].Min() > 1.5f) Never++;
        }
        wasTaking = isTaking;
    }

    int Minute =>`);
r(`            World.Tick(Delta,`,`            WatchGrab();
            World.Tick(Delta,`);
const i=s.indexOf('static class Program');
s=s.slice(0,i)+`static class Program
{
    static void Main(string[] args)
    {
        string[] lines = File.ReadAllLines(args[0]).Where(l => l != "").ToArray();
        int count = int.Parse(args[1]);
        foreach ((string name, int players, bool late) in new[] { ("two, a whole night", 2, false), ("two, outside when time is up", 2, true) })
            foreach (float ms in new[] { 0f, 100f, 200f, 350f })
            {
                Night.Late = ms / 1000f;
                var nights = new List<Night>();
                var worlds = new System.Collections.Concurrent.ConcurrentBag<World>();
                System.Threading.Tasks.Parallel.For(0, count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
                {
                    if (!worlds.TryTake(out World world)) world = new World(lines);
                    var night = new Night(world, players, i % 4, i + 1, late);
                    night.Play();
                    worlds.Add(world);
                    lock (nights) nights.Add(night);
                });
                double all = Math.Max(1, nights.Sum(n => n.Grabs)), home = nights.Sum(n => n.People.Count(p => !p.IsTied && !p.IsOutside && p.Caught == 0));
                Console.WriteLine($"{name,-30} there and back {ms,3} ms: taken {all / count:0.00} a night; on his own screen already home {100 * nights.Sum(n => n.AtHome) / all:0.0}%, in another room {100 * nights.Sum(n => n.Elsewhere) / all:0.0}%, further than 2 m from him {100 * nights.Sum(n => n.Far) / all:0.0}%, never within 1.5 m of him before that {100 * nights.Sum(n => n.Never) / all:0.0}%; home without a catch {100 * home / (count * players):0}%");
            }
    }
}
`;
fs.writeFileSync(process.argv[3]+'/Program.cs',s);
