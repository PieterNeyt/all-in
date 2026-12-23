using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

// What a guest gets that the host does not: the messages field by field, and host and guest with a delay between them. Uses the rules of the game itself.
static class Sim
{
    static int Main(string[] args)
    {
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            foreach (string folder in args)
                if (File.Exists(Path.Combine(folder, name.Name + ".dll"))) return context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(folder, name.Name + ".dll")));
            return null;
        };
        Messages.Look();
        Ladder.Look();
        Riding.Look();
        Bent.Look();
        Photo.Look();
        Hitch.Look();
        return 0;
    }
}

static class Messages
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    static readonly HashSet<Type> seen = new HashSet<Type>();
    static int wrong;

    public static void Look()
    {
        Type[] types;
        Assembly game = typeof(LibraryRules).Assembly;
        try { types = game.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); Console.WriteLine($"not loaded: {e.LoaderExceptions.Select(x => x.Message).Distinct().Count()}"); }
        int lines = 0;
        foreach (Type type in types)
        {
            if (type.IsAbstract) continue;
            Type post = type;
            while (post != null && !(post.IsGenericType && post.GetGenericTypeDefinition().Name == "Post`2")) post = post.BaseType;
            if (post == null) continue;
            lines++;
            foreach (Type sent in post.GetGenericArguments()) Fields(sent, $"{type.Name}: {sent.Name}");
            object fresh = Activator.CreateInstance(post.GetGenericArguments()[0]);
            Nulls(fresh, $"{type.Name}: {fresh.GetType().Name}");
        }
        Console.WriteLine($"MESSAGES {lines} lines, {seen.Count} types looked at, {wrong} fields that do not arrive");
    }

    static void Say(string words) { wrong++; Console.WriteLine("  LOST " + words); }

    static void Fields(Type type, string where)
    {
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type.Namespace == "UnityEngine" || !seen.Add(type)) return;
        if (!type.IsSerializable) Say($"{where} has no [Serializable]");
        for (Type part = type; part != null && part != typeof(object) && part != typeof(ValueType); part = part.BaseType)
        {
            if (!part.IsSerializable) Say($"{where}: base {part.Name} has no [Serializable]");
            foreach (FieldInfo field in part.GetFields(All))
            {
                string name = $"{where}.{field.Name}";
                if (!field.IsPublic || field.IsInitOnly || field.IsNotSerialized) { Say($"{name} is private or readonly"); continue; }
                Type of = field.FieldType;
                if (of.IsArray && of.GetArrayRank() > 1) { Say($"{name} has two dimensions"); continue; }
                Type inner = of.IsArray ? of.GetElementType() : of.IsGenericType && of.GetGenericTypeDefinition() == typeof(List<>) ? of.GetGenericArguments()[0] : of;
                if (inner.IsArray || inner.IsGenericType) { Say($"{name} is a {of}"); continue; }
                if (inner.IsEnum && (Enum.GetUnderlyingType(inner) == typeof(long) || Enum.GetUnderlyingType(inner) == typeof(ulong))) Say($"{name} is too long an enum");
                Fields(inner, name);
            }
        }
    }

    // JsonUtility makes something new of null, and numbers without an end do not come back.
    static void Nulls(object of, string where)
    {
        foreach (FieldInfo field in of.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            object value = field.GetValue(of);
            if (value == null) Say($"{where}.{field.Name} is null at the start and arrives as something new");
            if (value is float number && (float.IsNaN(number) || float.IsInfinity(number))) Say($"{where}.{field.Name} is {number}");
        }
    }
}

// The guest pushes the ladder for a moment and lets go, as Player.Hold and LibraryGame.LetGo do it.
static class Ladder
{
    public static void Look()
    {
        foreach (bool isFixed in new[] { false, true })
            foreach (float oneWay in new[] { 0.02f, 0.06f, 0.15f, 0.25f, 0.35f })
            {
                var state = new LibraryState();
                var rules = new LibraryRules(state, 1);
                var toHost = new Queue<(float at, bool isPush)>();
                var toGuest = new Queue<(float at, int pusher)>();
                int known = -1, sent = -1;
                float untilAgain = 0f, freed = -1f, nextSend = 0f;
                bool isHeld = true;
                for (float t = 0f; t < 6f; t += 1f / 60f)
                {
                    while (toGuest.Count > 0 && toGuest.Peek().at <= t) known = toGuest.Dequeue().pusher;
                    if (isHeld)
                    {
                        if (t > 0.5f)
                        {
                            isHeld = false;
                            if (isFixed || known == 0) toHost.Enqueue((t + oneWay, false));
                        }
                        else if ((untilAgain -= 1f / 60f) <= 0f)
                        {
                            untilAgain = 0.4f;
                            toHost.Enqueue((t + oneWay, true));
                        }
                    }
                    while (toHost.Count > 0 && toHost.Peek().at <= t)
                        if (toHost.Dequeue().isPush) rules.Grab(0, true);
                        else if (rules.Leave(0)) freed = t;
                    if (state.Pusher != sent && t >= nextSend)
                    {
                        (sent, nextSend) = (state.Pusher, t + 0.05f);
                        toGuest.Enqueue((t + oneWay, sent));
                    }
                }
                Console.WriteLine($"LADDER {(isFixed ? "fixed" : "now  ")} one way {oneWay * 1000f:0} ms: after a short push the guest {(state.Pusher == 0 ? "still pushes: the ladder follows him around" : $"let go at {freed:0.00} s")}");
            }
    }
}

// The guest sits on the shoulders of the host, who runs. Shoulders.IsApart on the host, with RemoteBody on both sides.
static class Riding
{
    public class Shown
    {
        readonly List<(float at, float place)> heard = new List<(float, float)>();
        public readonly Queue<(float arrives, float at, float place)> line = new Queue<(float, float, float)>();
        float apart;

        public float At(float now, float before)
        {
            while (line.Count > 0 && line.Peek().arrives <= now)
            {
                (float arrives, float at, float place) = line.Dequeue();
                float difference = now - at;
                apart = heard.Count == 0 ? difference : apart + (difference - apart) * 0.05f;
                heard.Add((at, place));
            }
            if (heard.Count == 0) return before;
            float when = now - apart - 0.12f;
            while (heard.Count > 1 && heard[1].at <= when) heard.RemoveAt(0);
            if (heard.Count < 2) return heard[0].place;
            float t = Math.Clamp((when - heard[0].at) / (heard[1].at - heard[0].at), 0f, 1f);
            return heard[0].place + (heard[1].place - heard[0].place) * t;
        }
    }

    public static void Look()
    {
        const float Frame = 1f / 60f, Elsewhere = 2.5f;
        foreach (float speed in new[] { Player.WalkSpeed, Player.SprintSpeed })
            foreach (float oneWay in new[] { 0.01f, 0.04f, 0.08f, 0.15f })
                foreach (float stall in new[] { 0f, 0.2f, 0.4f })
                {
                    var wobble = new Wobble();
                    wobble.Begin();
                    Shown carrier = new Shown(), rider = new Shown();
                    float host = 0f, guest = 0f, nextTick = 0f, furthest = 0f, last = 0f, apartAt = -1f, fellAt = -1f, lastArrival = 0f;
                    for (float t = 0f; t < 20f && apartAt < 0f && fellAt < 0f; t += Frame)
                    {
                        if (t > 1f) host += speed * Frame;
                        guest = carrier.At(t, guest);
                        if (t >= nextTick)
                        {
                            nextTick += 0.05f;
                            float late = t > 3f && t < 3f + stall ? 3f + stall - t : 0f;
                            lastArrival = Math.Max(lastArrival, t + oneWay + late);
                            carrier.line.Enqueue((lastArrival, t, host));
                            rider.line.Enqueue((lastArrival, t, guest));
                        }
                        float off = Math.Abs(rider.At(t, 0f) - last);
                        furthest = Math.Max(furthest, off);
                        if (off > Elsewhere) apartAt = t - 1f;
                        last = host;
                        if (t > 1f) wobble.Go(speed, 0f, false, Frame);
                        if (wobble.Now >= 1f) fellAt = t - 1f;
                    }
                    Console.WriteLine($"RIDING {speed:0.0} m/s, one way {oneWay * 1000f:0} ms, stops for {stall * 1000f:0} ms: {furthest:0.00} m behind, {(apartAt >= 0f ? $"THROWN APART after {apartAt:0.0} s" : fellAt >= 0f ? $"falls by wobbling after {fellAt:0.0} s" : "stays up")}");
                }
    }
}

// The bent corridor begins after 3 m of walking with both inside, and then 5 s of silence. As BentGame.Decide.
static class Bent
{
    public static void Look()
    {
        foreach (bool isFixed in new[] { false, true })
            foreach (bool isHost in new[] { true, false })
            {
                float walked = 0f, still = 0f, begins = -1f;
                for (float t = 0f; t < 120f && begins < 0f; t += 1f / 60f)
                {
                    float moving = t < 6f ? Player.WalkSpeed : 0f, host = isHost ? moving : 0f, guest = isHost ? 0f : moving;
                    walked += (isFixed ? Math.Max(host, guest) : host) / 60f;
                    still = host < 0.15f && guest < 0.15f ? still + 1f / 60f : 0f;
                    if (walked > 3f && still > 5f) begins = t;
                }
                Console.WriteLine($"BENT {(isFixed ? "fixed" : "now  ")} only the {(isHost ? "host " : "guest")} walks: {(begins < 0f ? "never begins" : $"begins after {begins:0} s")}");
            }
    }
}

// A guest comes in while three photos were taken before. Album.Update, with the first state after the travel.
static class Photo
{
    public static void Look()
    {
        foreach (bool isFixed in new[] { false, true })
        {
            int shown = -1, taken = 0, wrong = 0;
            bool hasHeard = false;
            for (int frame = 0; frame < 60; frame++)
            {
                if (frame == 6) (taken, hasHeard) = (3, true);
                if (shown < 0) shown = !isFixed || hasHeard ? taken : -1;
                else if (shown < taken) (shown, wrong) = (taken, wrong + 1);
            }
            Console.WriteLine($"ALBUM {(isFixed ? "fixed" : "now  ")} late guest: {wrong} photo of an old moment");
        }
    }
}

// The guest carries the host and runs for 3 s, the line stops for a moment, then he stands still. Shoulders.LateUpdate on the guest.
static class Hitch
{
    public static void Look()
    {
        foreach (bool isFixed in new[] { false, true })
            foreach (float stall in new[] { 0.2f, 0.4f })
            {
                Riding.Shown carrier = new Riding.Shown(), rider = new Riding.Shown();
                bool isApart = false;
                float guest = 0f, host = 0f, last = 0f, nextTick = 0f, arrives = 0f;
                for (float t = 0f; t < 10f; t += 1f / 60f)
                {
                    if (t > 1f && t < 4f) guest += Player.SprintSpeed / 60f;
                    host = carrier.At(t, host);
                    if (t >= nextTick)
                    {
                        nextTick += 0.05f;
                        arrives = Math.Max(arrives, t + 0.04f + (t > 3f && t < 3f + stall ? 3f + stall - t : 0f));
                        carrier.line.Enqueue((arrives, t, guest));
                        rider.line.Enqueue((arrives, t, host));
                    }
                    if (!isFixed) isApart |= Math.Abs(rider.At(t, 0f) - last) > 2.5f;
                    if (!isApart) last = guest;
                }
                Console.WriteLine($"HITCH {(isFixed ? "fixed" : "now  ")} stops for {stall * 1000f:0} ms, 6 s later on the guest: {(isApart ? "the rider is still loose from him" : "the rider sits")}");
            }
    }
}
