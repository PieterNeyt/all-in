// Puts the events in a copy of the simulation of the hunter agent.
const fs=require('fs'),dir=process.argv[2];
function put(file,pairs){let x=fs.readFileSync(dir+'/'+file,'utf8').replace(/\r/g,'');for(const[a,b]of pairs){if(x.split(a).length!==2)throw new Error(file+': '+a);x=x.replace(a,()=>b)}fs.writeFileSync(dir+'/'+file,x)}
put('Program.cs',[
 ['    public readonly World World;','    public static NightEvent Event;\n    public readonly int Room;\n    readonly uint storm;\n    public readonly World World;'],
 ['        World.Deal(chance, unlocked);','        World.Deal(chance, unlocked);\n        (storm, Room) = ((uint)seed, EventRules.RoomOf((uint)seed, 1 << 2 | 1 << 6 | 1 << 9));'],
 ['        Hunter.Begin(Prey());','        if (Event == NightEvent.Rich) Hunter.BeginIn(Room, Prey());\n        else Hunter.Begin(Prey());'],
 ['            Left = Math.Max(0f, Left - Delta);','            Left = Math.Max(0f, Left - Delta * EventRules.Pace(Event));'],
 ['World.AreCandlesOut = Left < 60f;','World.AreCandlesOut = Event == NightEvent.Dark || Left < 60f;\n            Hunter.IsDeaf = Event == NightEvent.Thunder && EventRules.IsRolling(storm, Left);'],
 ['        foreach ((string name, int players, bool late) in (args.Length > 2 ? new[] { ("solo", 1, false) } : new[] { ("solo", 1, false), ("two", 2, false), ("four", 4, false), ("solo, outside when time is up", 1, true), ("two, outside when time is up", 2, true), ("four, outside when time is up", 4, true) }))',
  '        foreach (NightEvent tonight in new[] { NightEvent.None, NightEvent.Dark, NightEvent.Fast, NightEvent.Rich, NightEvent.Thunder })\n        foreach ((string name, int players, bool late) in new[] { ("solo", 1, false), ("two", 2, false), ("four", 4, false) })'],
 ['            var nights = new List<Night>();','            Night.Event = tonight;\n            var nights = new List<Night>();'],
 ['Report(name, nights, players, late);','Report($"{tonight}, {name}", nights, players, late);']]);
put('Person.cs',[['        int room = World.Accessible[chance.Next(World.Accessible.Count)];\n        if (!Somewhere(room, out Vector3 at)) return;','        int room = Night.Event == NightEvent.Rich && chance.NextDouble() < 0.6 ? night.Room : World.Accessible[chance.Next(World.Accessible.Count)];\n        if (!Somewhere(room, out Vector3 at)) return;']]);
