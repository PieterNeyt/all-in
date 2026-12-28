using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// names-check.sh: what is asked for and not made, what night.sh makes too late or never, and what nobody uses.
static class Check
{
    const string Sounds = "Assets/Sounds/", Things = "Assets/Models/";

    // A number at the end that is not known counts as a number.
    static string Group(string name) => (name.EndsWith(" *") ? name[..^2] : name).TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
    static bool Says(string name) => name.Count(char.IsLetter) > 2;
    // Two names that may be the same one, when a * stands for anything.
    static bool Fits(string a, string b)
    {
        if (!a.Contains(Code.Any) && !b.Contains(Code.Any)) return a == b;
        var seen = new Dictionary<(int, int), bool>();
        bool Go(int i, int j)
        {
            if (i == a.Length && j == b.Length) return true;
            if (seen.TryGetValue((i, j), out bool was)) return was;
            seen[(i, j)] = false;
            return seen[(i, j)] = i < a.Length && a[i] == Code.Any ? Go(i + 1, j) || j < b.Length && Go(i, j + 1) : j < b.Length && b[j] == Code.Any ? Go(i, j + 1) || i < a.Length && Go(i + 1, j) : i < a.Length && j < b.Length && a[i] == b[j] && Go(i + 1, j + 1);
        }
        return Go(0, 0);
    }

    class Known
    {
        readonly HashSet<string> exact = new();
        readonly List<string> loose = new();
        public void Add(string name) { if (name.Contains(Code.Any)) { if (Says(name) && !loose.Contains(name)) loose.Add(name); } else exact.Add(name); }
        public bool Has(string name) => exact.Contains(name) || loose.Any(l => Fits(l, name)) || name.Contains(Code.Any) && exact.Any(l => Fits(l, name));
        public IEnumerable<string> All => exact.Concat(loose);
    }

    // The names of files in a folder, without the folder and what kind of file it is.
    static IEnumerable<(string name, string place)> In(Dictionary<string, string> paths, string folder, string end) =>
        paths.Where(p => p.Key.StartsWith(folder) && p.Key.EndsWith(end) && !p.Key.Contains(folder + "Real/")).Select(p => (p.Key[folder.Length..^end.Length], p.Value));

    static Dictionary<string, string> Values(Names names, HashSet<ISymbol> within, IEnumerable<(ExpressionSyntax path, ISymbol owner)> all) =>
        names.Values(all.Where(a => within == null || within.Contains(a.owner)).Select(a => a.path).ToArray());

    static HashSet<ISymbol> Reached(IEnumerable<ISymbol> from)
    {
        var all = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var next = new Stack<ISymbol>(from);
        while (next.TryPop(out ISymbol one))
        {
            if (!all.Add(one)) continue;
            foreach (var where in new[] { Code.Uses, Code.Overrides }) if (where.TryGetValue(one, out var more)) foreach (ISymbol m in more) next.Push(m);
        }
        return all;
    }

    static void Main(string[] args)
    {
        // The project, the rsp of code-check for the editor, and the project with the recordings.
        (string project, string rsp, string recorded) = (args[0], args[1], args[2]);
        Directory.SetCurrentDirectory(project);
        string[] lines = File.ReadAllLines(rsp);
        string[] night = File.ReadAllLines("AgentScripts/night.sh");
        var steps = new List<(string said, string code, string room)>();
        var scripts = new HashSet<string>();
        int early = 0;
        foreach (string line in night)
        {
            if (line.Contains("$n -le 1")) early = steps.Count;
            foreach (Match m in Regex.Matches(line, @"^\s*E '(.*)'\s*$")) steps.Add((m.Groups[1].Value, m.Groups[1].Value, null));
            foreach (Match m in Regex.Matches(line, @"(?<![\w$])R (\w+) (\w+)")) { scripts.Add($"AgentScripts/{m.Groups[1].Value}.cs"); steps.Add((m.Value, $"{m.Groups[1].Value}.{m.Groups[2].Value}();", null)); }
            if (line.TrimStart().StartsWith("for r in")) foreach (Match m in Regex.Matches(line[..line.IndexOf("; do")], "\"([^\"]+)\"")) steps.Add(("room " + m.Groups[1].Value, $"RoomMaker.Make(\"{m.Groups[1].Value}\", true);", m.Groups[1].Value));
        }
        // Each step a member of its own, so that it is known what it reaches.
        string made = "using System.Linq; using UnityEngine;\nstatic class NightSh {\n" + string.Join("\n", steps.Select((s, i) => $"static async System.Threading.Tasks.Task<object> Step{i}() {{ {s.code} {(Regex.IsMatch(s.code, @"\breturn\b") ? "" : "return null;")} }}")) + "\n}";
        var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: lines.Where(l => Regex.IsMatch(l, "^[-/]define:")).SelectMany(l => l[8..].Trim('"').Split(';')));
        var trees = Directory.EnumerateFiles("Assets", "*.cs", SearchOption.AllDirectories).Concat(scripts.Where(File.Exists)).Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), options, f)).Append(CSharpSyntaxTree.ParseText(made, options, "night.sh")).ToArray();
        MetadataReference[] parts = lines.Where(l => Regex.IsMatch(l, "^[-/]r(eference)?:")).Select(l => l[(l.IndexOf(':') + 1)..].Trim('"')).Where(p => !Path.GetFileName(p).StartsWith("Assembly-CSharp") && File.Exists(p)).Distinct().Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();
        // The game on its own, as in Unity: there it does not see the classes of the editor.
        var library = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
        bool IsEditor(SyntaxTree t) => t.FilePath.Contains("Editor") || !t.FilePath.StartsWith("Assets");
        Code.Game = CSharpCompilation.Create("Assembly-CSharp", trees.Where(t => !IsEditor(t)), parts, library);
        Code.All = CSharpCompilation.Create("Assembly-CSharp-Editor", trees.Where(IsEditor), parts.Append(Code.Game.ToMetadataReference()), library);
        var wrong = Code.Game.GetDiagnostics().Concat(Code.All.GetDiagnostics()).Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        if (wrong.Length > 0) Console.WriteLine($"{wrong.Length} errors, the first: {wrong[0]}");
        Code.Read(trees);

        // Whoever saves a model gets it back from its file: that is not asking for it.
        var savers = Code.Saves.Select(o => o.owner).ToHashSet(SymbolEqualityComparer.Default);
        Code.Loads.RemoveAll(l => savers.Contains(l.owner));

        // ---- Everything together
        var whole = new Names(null);
        var saves = Values(whole, null, Code.Saves);
        var models = Values(whole, null, Code.Models);
        var loads = Values(whole, null, Code.Loads);
        var real = Directory.Exists(recorded + "/Assets/Sounds/Real") ? Directory.EnumerateFiles(recorded + "/Assets/Sounds/Real", "*.wav").Select(Path.GetFileNameWithoutExtension).ToArray() : throw new DirectoryNotFoundException(recorded + "/Assets/Sounds/Real");
        (Known sounds, Known groups, Known things) = (new(), new(), new());
        foreach (string name in In(saves, Sounds, ".wav").Select(s => s.name).Concat(real)) { sounds.Add(name); groups.Add(Group(name)); }
        foreach (string name in In(saves, Things, ".prefab").Select(s => s.name).Concat(models.Keys).Concat(models.Keys.Select(m => m + " film"))) things.Add(name);
        // Only what is said by what runs in the game, not by the tools: the groups of the mixer are the same for both.
        var heard = Values(whole, null, Code.Heard);
        Console.WriteLine($"{sounds.All.Count()} sounds made, of which {real.Length} recorded; {heard.Count} groups played. {things.All.Count()} models made.");

        Say("SOUNDS PLAYED THAT NOBODY MAKES", heard.Where(h => Says(h.Key) && !groups.Has(h.Key)).Select(h => (h.Key, h.Value)));
        Say("SOUNDS LOADED BY FILE THAT NOBODY MAKES", In(loads, Sounds, ".wav").Where(l => Says(l.name) && !sounds.Has(l.name)));
        Say("MODELS LOADED THAT NOBODY MAKES", In(loads, Things, ".prefab").Where(l => Says(l.name) && !things.Has(l.name)));

        Say("NAMES THAT ARE ONLY HALF KNOWN", heard.Concat(loads).Where(l => l.Key.Contains(Code.Any)).Select(l => (l.Key, l.Value)));

        if (Environment.GetEnvironmentVariable("TRACE") != null) return;
        // ---- night.sh, one step after another
        (Known soundsNow, Known groupsNow, Known thingsNow) = (new(), new(), new());
        foreach (string name in real) { soundsNow.Add(name); groupsNow.Add(Group(name)); }
        var late = new List<(string name, string place, int step)>();
        var makes = new List<(HashSet<string> sounds, HashSet<string> things)>();
        INamedTypeSymbol sh = Code.All.GetTypeByMetadataName("NightSh");
        var reached = new (Dictionary<string, string> saved, Dictionary<string, string> models, Dictionary<string, string> asked)[steps.Count];
        System.Threading.Tasks.Parallel.For(0, steps.Count, i =>
        {
            var from = new List<ISymbol> { sh.GetMembers("Step" + i).Single() };
            // RoomMaker finds a room by its name.
            if (steps[i].room != null) from.AddRange(RoomOf(steps[i].room));
            HashSet<ISymbol> within = Reached(from);
            var names = new Names(within);
            reached[i] = (Values(names, within, Code.Saves), Values(names, within, Code.Models), Values(names, within, Code.Loads));
        });
        for (int i = 0; i < steps.Count; i++)
        {
            var (saved, called, asked) = reached[i];
            var mine = (sounds: In(saved, Sounds, ".wav").Select(s => s.name).Where(Says).ToHashSet(), things: In(saved, Things, ".prefab").Select(s => s.name).Concat(called.Keys).Where(Says).ToHashSet());
            makes.Add(mine);
            foreach (string name in mine.sounds) { soundsNow.Add(name); groupsNow.Add(Group(name)); }
            foreach (string name in mine.things) thingsNow.Add(name);
            foreach (var (name, place) in In(asked, Things, ".prefab").Where(l => Says(l.name) && !thingsNow.Has(l.name)).Concat(In(asked, Sounds, ".wav").Where(l => Says(l.name) && !soundsNow.Has(l.name)))) late.Add((name, place, i));
        }
        string After(string name) => Enumerable.Range(0, steps.Count).Where(i => makes[i].sounds.Concat(makes[i].things).Any(m => Fits(m, name))).Select(i => $"made in \"{Short(steps[i].said)}\"").FirstOrDefault() ?? "never made in night.sh";
        // All rooms are read by the same code: what belongs to another room is seen here as asked for by every room.
        late.RemoveAll(l => steps[l.step].room != null && Enumerable.Range(0, steps.Count).Any(i => steps[i].room != null && makes[i].things.Any(m => Fits(m, l.name))));
        Say("NIGHT.SH NEEDS IT BEFORE IT IS MADE", late.GroupBy(l => l.name).Select(g => (g.Key, $"{g.First().place}, in \"{Short(steps[g.Min(x => x.step)].said)}\"; {After(g.Key)}")));
        Say("SOUNDS PLAYED THAT NIGHT.SH NEVER MAKES", heard.Where(h => Says(h.Key) && groups.Has(h.Key) && !groupsNow.Has(h.Key)).Select(h => (h.Key, h.Value)));

        // ---- Nobody asks for it
        (Known played, Known loaded, Known put) = (new(), new(), new());
        foreach (string name in heard.Keys) played.Add(name);
        foreach (string name in In(loads, Sounds, ".wav").Select(l => l.name)) loaded.Add(name);
        foreach (string name in In(loads, Things, ".prefab").Select(l => l.name)) put.Add(name);
        Say("SOUNDS MADE THAT NOBODY PLAYS", sounds.All.Where(s => !played.Has(Group(s)) && !loaded.Has(s)).GroupBy(Group).Select(g => (g.Key, g.Any(real.Contains) ? "recorded" : saves.FirstOrDefault(s => s.Key == $"{Sounds}{g.First()}.wav").Value ?? "")));
        Say("MODELS MADE THAT NOBODY LOADS BY NAME", things.All.Where(t => !t.EndsWith(" film") && !put.Has(t)).Select(t => (t, models.GetValueOrDefault(t, ""))));
    }

    static string Short(string s) => s.Length > 60 ? s[..60] + ".." : s;

    // The class of a room is the one that says the name in its Plan.
    static IEnumerable<ISymbol> RoomOf(string name)
    {
        var all = Code.All.GetSymbolsWithName(n => n is "Things" or "Build" or "Plan", SymbolFilter.Member).GroupBy(s => s.ContainingType, SymbolEqualityComparer.Default).Where(g => g.Any(s => s.Name == "Plan") && g.Any(s => s.Name == "Build"));
        var mine = all.Where(g => g.Key.DeclaringSyntaxReferences.Any(r => r.GetSyntax().DescendantNodes().OfType<LiteralExpressionSyntax>().Any(l => l.Token.ValueText == name)) || g.Key.Name.Equals(name.Replace(" ", ""), StringComparison.OrdinalIgnoreCase)).ToArray();
        if (mine.Length == 0) Console.WriteLine($"No class found for the room {name}.");
        return mine.SelectMany(g => g);
    }

    static void Say(string title, IEnumerable<(string name, string place)> all)
    {
        var list = all.OrderBy(a => a.name, StringComparer.Ordinal).ToArray();
        Console.WriteLine($"\n== {title}: {list.Length}");
        foreach (var (name, place) in list) Console.WriteLine($"  {name}{(string.IsNullOrEmpty(place) ? "" : $"   ({place})")}");
    }
}
