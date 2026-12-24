using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Reads only. What code really runs, member by member, with the compiler itself.
// reach.dll root csproj out.json folders(,) minusDefines(,) roots.txt
// A seventh argument is a list of files to leave out: does the rest still compile?
// roots.txt: "skip Type.Member", "attached path.cs", "call Type.Method" or "boot" (all RuntimeInitializeOnLoadMethod).
string root = args[0].Replace('\\', '/'), project = File.ReadAllText(args[1]);
var without = args.Length > 6 ? File.ReadAllLines(args[6]).ToHashSet() : new HashSet<string>();
string[] folders = args[3].Split(','), minus = args[4].Split(',');
var defines = Regex.Match(project, "<DefineConstants>(.*?)<").Groups[1].Value.Split(';').Where(d => !minus.Any(m => m != "" && Regex.IsMatch(d, "^" + m + "$")));
var options = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: defines);
var trees = folders.SelectMany(f => Directory.GetFiles(root + "/" + f, "*.cs", SearchOption.AllDirectories)).Select(f => f.Replace('\\', '/')).Distinct().Where(f => !without.Contains(f.Substring(root.Length + 1)))
    .Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), options, f.Substring(root.Length + 1))).ToArray();
var references = Regex.Matches(project, "<HintPath>(.*?)</HintPath>").Select(m => m.Groups[1].Value).Select(p => Path.IsPathRooted(p) ? p : root + "/" + p).Where(File.Exists).Distinct().Where(p => !p.EndsWith("Assembly-CSharp.dll")).Select(p => MetadataReference.CreateFromFile(p));
var all = CSharpCompilation.Create("All", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
var errors = all.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
Console.WriteLine($"{trees.Length} files, {errors.Length} errors"); foreach (var e in errors.Take(args.Length > 6 ? 60 : 3)) Console.WriteLine("  " + e);

if (args.Length > 6) return;

string FileOf(ISymbol s) => s.DeclaringSyntaxReferences.FirstOrDefault()?.SyntaxTree.FilePath;
bool IsOurs(ISymbol s) => s != null && s.DeclaringSyntaxReferences.Length > 0;
var behaviour = all.GetTypeByMetadataName("UnityEngine.MonoBehaviour");
bool IsBehaviour(ITypeSymbol t) { for (; t != null; t = t.BaseType) if (SymbolEqualityComparer.Default.Equals(t, behaviour)) return true; return false; }

// 1. Per file: which files does it need to compile.
var needs = new SortedDictionary<string, SortedDictionary<string, string>>();
var models = trees.ToDictionary(t => t, t => all.GetSemanticModel(t));
// 2. Per member: what it uses, which types it makes, which words are in it.
var uses = new Dictionary<ISymbol, HashSet<ISymbol>>(SymbolEqualityComparer.Default);
var makes = new Dictionary<ISymbol, HashSet<INamedTypeSymbol>>(SymbolEqualityComparer.Default);
var words = new Dictionary<ISymbol, List<string>>(SymbolEqualityComparer.Default);
ISymbol Norm(ISymbol s)
{
    if (s is IMethodSymbol m) { if (m.ReducedFrom != null) s = m.ReducedFrom; if (s is IMethodSymbol a && a.AssociatedSymbol != null) s = a.AssociatedSymbol; while (s is IMethodSymbol l && l.MethodKind is MethodKind.LocalFunction or MethodKind.AnonymousFunction) s = s.ContainingSymbol; }
    return s?.OriginalDefinition;
}
foreach (var tree in trees)
{
    var model = models[tree]; var mine = needs[tree.FilePath] = new();
    foreach (var node in tree.GetRoot().DescendantNodes())
    {
        if (node is not (SimpleNameSyntax or BaseObjectCreationExpressionSyntax or LiteralExpressionSyntax or InterpolatedStringExpressionSyntax or ConstructorInitializerSyntax or ForEachStatementSyntax)) continue;
        SyntaxNode at = node.Ancestors().FirstOrDefault(n => n is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or EventFieldDeclarationSyntax or VariableDeclaratorSyntax { Parent: { Parent: FieldDeclarationSyntax } } or EnumMemberDeclarationSyntax or BaseTypeDeclarationSyntax or DelegateDeclarationSyntax or FieldDeclarationSyntax);
        if (at is FieldDeclarationSyntax field) at = field.Declaration.Variables[0];
        ISymbol owner = at == null ? null : Norm(model.GetDeclaredSymbol(at));
        void Word(string w) { if (owner != null) { if (!words.TryGetValue(owner, out var l)) words[owner] = l = new(); l.Add(w); } }
        if (node is LiteralExpressionSyntax lit) { if (lit.Token.Value is string text && text.Length > 1 && lit.Parent is not InterpolationSyntax) Word(text); continue; }
        if (node is InterpolatedStringExpressionSyntax inter) { Word(string.Concat(inter.Contents.Select(c => c is InterpolatedStringTextSyntax t ? t.TextToken.ValueText : "\u0001"))); continue; }
        var info = model.GetSymbolInfo(node);
        foreach (var raw in info.Symbol != null ? new[] { info.Symbol } : info.CandidateSymbols.ToArray())
        {
            ISymbol s = Norm(raw);
            foreach (var part in new ISymbol[] { s, s is INamedTypeSymbol ? null : s?.ContainingType?.OriginalDefinition })
            {
                if (part is null or ITypeParameterSymbol || !IsOurs(part) || part is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol) continue;
                string to = FileOf(part); if (to != tree.FilePath) mine.TryAdd(to, part.ToDisplayString());
                if (owner == null) continue;
                if (!uses.TryGetValue(owner, out var set)) uses[owner] = set = new(SymbolEqualityComparer.Default);
                set.Add(part);
            }
            void Made(ITypeSymbol t) { if (owner != null && t is INamedTypeSymbol n) { if (!makes.TryGetValue(owner, out var set)) makes[owner] = set = new(SymbolEqualityComparer.Default); set.Add(n.OriginalDefinition); } }
            if (node is BaseObjectCreationExpressionSyntax) { Made(raw.ContainingType); if (raw.ContainingType?.Name == "GameObject") foreach (var type in node.DescendantNodes().OfType<TypeOfExpressionSyntax>()) Made(model.GetTypeInfo(type.Type).Type); }
            if (raw is IMethodSymbol { Name: "AddComponent" } add) { foreach (var t in add.TypeArguments) if (t is INamedTypeSymbol) Made(t); }
            // Paper.Mark<T>, Sheet.Open<T>: a component made through a type argument of our own method.
            else if (raw is IMethodSymbol { IsGenericMethod: true } own && IsOurs(Norm(own))) foreach (var t in own.TypeArguments) Made(t);
        }
    }
}

// 3. Walk from the roots.
var alive = new HashSet<ISymbol>(SymbolEqualityComparer.Default); var made = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default); var from = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
var queue = new Queue<ISymbol>();
var skipped = File.ReadAllLines(args[5]).Where(l => l.StartsWith("skip ")).Select(l => l.Substring(5).Trim()).ToHashSet();
void Live(ISymbol s, ISymbol by) { s = Norm(s); if (!IsOurs(s) || skipped.Contains(s.ContainingType?.Name + "." + s.Name) || !alive.Add(s)) return; from[s] = by; queue.Enqueue(s); }
var magic = new HashSet<string>("Awake Start Update LateUpdate FixedUpdate OnEnable OnDisable OnDestroy OnTriggerEnter OnTriggerExit OnTriggerStay OnCollisionEnter OnApplicationQuit OnApplicationFocus OnApplicationPause OnGUI OnRenderObject OnPreRender OnPostRender OnPreCull OnWillRenderObject OnBecameVisible OnBecameInvisible OnValidate OnDrawGizmos OnAudioFilterRead OnControllerColliderHit OnTransformParentChanged OnRectTransformDimensionsChange".Split(' '));
var types = trees.SelectMany(t => t.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Select(d => (INamedTypeSymbol)models[t].GetDeclaredSymbol(d))).Distinct(SymbolEqualityComparer.Default).Cast<INamedTypeSymbol>().ToArray();
void Make(INamedTypeSymbol t, ISymbol by)
{
    for (; t != null && IsOurs(t); t = t.BaseType?.OriginalDefinition)
    {
        if (!made.Add(t)) return;
        Live(t, by);
        foreach (var m in t.GetMembers())
        {
            if (m is IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor }) Live(m, by);
            else if (IsBehaviour(t) && magic.Contains(m.Name)) Live(m, by);
            else if (m is IMethodSymbol && m.GetAttributes().Any(a => a.AttributeClass?.Name.Contains("Rpc") == true)) Live(m, by);
            // First values of fields run when it is made.
            else if (m is IFieldSymbol f && f.AssociatedSymbol == null || m is IPropertySymbol && uses.ContainsKey(Norm(m)) && m.DeclaringSyntaxReferences[0].GetSyntax() is PropertyDeclarationSyntax { Initializer: not null }) Live(m, by);
        }
    }
}
foreach (string line in File.ReadAllLines(args[5]).Where(l => l.Trim() != ""))
{
    string[] w = line.Split(' ', 2);
    if (w[0] == "attached") { var t = types.FirstOrDefault(t => FileOf(t) == w[1] && t.Name == Path.GetFileNameWithoutExtension(w[1])); if (t == null) Console.WriteLine("no type for " + line); else Make(t, null); }
    if (w[0] == "call") { string[] n = w[1].Split('.'); var t = types.FirstOrDefault(t => t.Name == n[0]); var found = t?.GetMembers(n[1]).ToArray() ?? []; if (found.Length == 0) Console.WriteLine("no " + w[1]); foreach (var m in found) Live(m, null); }
    if (w[0] == "boot") foreach (var t in types) foreach (var m in t.GetMembers().OfType<IMethodSymbol>()) if (m.GetAttributes().Any(a => a.AttributeClass?.Name == "RuntimeInitializeOnLoadMethodAttribute")) Live(m, null);
}
bool Implements(ISymbol m)
{
    ISymbol o = m is IMethodSymbol a ? a.OverriddenMethod : m is IPropertySymbol p ? p.OverriddenProperty : null;
    for (; o != null; o = o is IMethodSymbol a2 ? a2.OverriddenMethod : ((IPropertySymbol)o).OverriddenProperty) if (!IsOurs(Norm(o)) || alive.Contains(Norm(o))) return true;
    foreach (var i in m.ContainingType.AllInterfaces) foreach (var x in i.GetMembers()) if (SymbolEqualityComparer.Default.Equals(Norm(m.ContainingType.FindImplementationForInterfaceMember(x)), Norm(m)) && (!IsOurs(Norm(x)) || alive.Contains(Norm(x)))) return true;
    return false;
}
while (true)
{
    while (queue.Count > 0)
    {
        var s = queue.Dequeue();
        if (uses.TryGetValue(s, out var set)) foreach (var t in set) { Live(t, s); if (t is INamedTypeSymbol { TypeKind: TypeKind.Struct or TypeKind.Enum } v) Make(v, s); }
        if (makes.TryGetValue(s, out var news)) foreach (var t in news) if (IsOurs(t)) Make(t, s);
        // The first use of a class runs its static fields.
        if (s is INamedTypeSymbol c) foreach (var m in c.GetMembers()) if (m is IFieldSymbol { IsStatic: true, AssociatedSymbol: null } || m is IMethodSymbol { MethodKind: MethodKind.StaticConstructor }) Live(m, s);
    }
    int before = alive.Count;
    foreach (var t in made.ToArray()) foreach (var m in t.GetMembers()) if (m is IMethodSymbol or IPropertySymbol && !alive.Contains(Norm(m)) && Implements(m)) Live(m, t);
    if (alive.Count == before) break;
}

// 4. What is left of each file.
string Name(ISymbol s) => s.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
int Lines(ISymbol s) { var l = s.DeclaringSyntaxReferences[0].GetSyntax().GetLocation().GetLineSpan(); return l.EndLinePosition.Line - l.StartLinePosition.Line + 1; }
var files = new SortedDictionary<string, object>();
foreach (var tree in trees)
{
    var here = types.Where(t => t.DeclaringSyntaxReferences.Any(d => d.SyntaxTree == tree)).ToArray();
    var members = here.SelectMany(t => t.GetMembers()).Where(m => m is IMethodSymbol { AssociatedSymbol: null } or IPropertySymbol && IsOurs(m) && !m.IsImplicitlyDeclared).Where(m => FileOf(m) == tree.FilePath).Select(Norm).Distinct(SymbolEqualityComparer.Default).ToArray();
    foreach (var t in here) foreach (var d in t.DeclaringSyntaxReferences) if (d.SyntaxTree != tree) needs[tree.FilePath].TryAdd(d.SyntaxTree.FilePath, "the other half of " + t.Name);
    var live = members.Where(alive.Contains).ToArray();
    files[tree.FilePath] = new
    {
        lines = tree.GetText().Lines.Count, members = members.Length, live = live.Length, liveLines = live.Sum(Lines), memberLines = members.Sum(Lines), made = here.Where(made.Contains).Select(t => t.Name),
        isBehaviour = here.Any(IsBehaviour),
        first = live.Take(400).Select(m => Name(m) + " < " + (from[m] == null ? "ROOT" : Name(from[m]))),
        words = here.SelectMany(t => t.GetMembers().Append(t)).Select(Norm).Where(m => m != null && FileOf(m) == tree.FilePath && alive.Contains(m) && words.ContainsKey(m)).SelectMany(m => words[m]).Distinct(),
        needs = needs[tree.FilePath],
    };
}
File.WriteAllText(args[2], JsonSerializer.Serialize(files, new JsonSerializerOptions { WriteIndented = false }));
Console.WriteLine($"{alive.Count} members alive, {made.Count} types made");
