using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Every name of a sound or a model that the code asks for, against every name that the code makes. A name is followed back to where it is written, through parameters, fields, arrays and tuples. What cannot be known becomes a *.
// Part: which place in a tuple a name comes from, or -1.
record struct Source(ExpressionSyntax From, int Part, ISymbol Owner);

static class Code
{
    public const char Any = '*';
    public static CSharpCompilation Game, All;
    static readonly System.Collections.Concurrent.ConcurrentDictionary<SyntaxTree, SemanticModel> models = new();
    // Where the value of something comes from, and what every member uses.
    public static readonly Dictionary<ISymbol, List<Source>> Into = new(SymbolEqualityComparer.Default);
    public static readonly Dictionary<ISymbol, HashSet<ISymbol>> Uses = new(SymbolEqualityComparer.Default), Overrides = new(SymbolEqualityComparer.Default);
    public static readonly List<(ExpressionSyntax path, ISymbol owner)> Loads = new(), Saves = new(), Models = new(), Heard = new();

    public static SemanticModel Of(SyntaxNode node)
    {
        if (!models.TryGetValue(node.SyntaxTree, out SemanticModel model)) models[node.SyntaxTree] = model = (Game.ContainsSyntaxTree(node.SyntaxTree) ? Game : All).GetSemanticModel(node.SyntaxTree);
        return model;
    }
    public static ISymbol Symbol(SyntaxNode node) => Of(node).GetSymbolInfo(node).Symbol?.OriginalDefinition;

    static ISymbol Owner(SyntaxNode node)
    {
        ISymbol found = Of(node).GetEnclosingSymbol(node.SpanStart);
        while (found is IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.LambdaMethod or MethodKind.AnonymousFunction }) found = found.ContainingSymbol;
        if (node.Ancestors().OfType<VariableDeclaratorSyntax>().FirstOrDefault(v => v.Parent.Parent is FieldDeclarationSyntax) is { } field) return Of(field).GetDeclaredSymbol(field);
        if (node.Ancestors().OfType<PropertyDeclarationSyntax>().FirstOrDefault() is { } property) return Of(property).GetDeclaredSymbol(property);
        return found is IMethodSymbol { AssociatedSymbol: { } whole } ? whole : found;
    }

    static void Give(ISymbol to, ExpressionSyntax from, int part, ISymbol owner)
    {
        if (to == null || from == null) return;
        to = to.OriginalDefinition;
        if (!Into.TryGetValue(to, out var all)) Into[to] = all = new();
        all.Add(new Source(from, part, owner));
    }

    static void Assign(ExpressionSyntax to, ExpressionSyntax from, ISymbol owner)
    {
        if (to is TupleExpressionSyntax many)
            for (int i = 0; i < many.Arguments.Count; i++)
            {
                ExpressionSyntax one = many.Arguments[i].Expression;
                if (from is TupleExpressionSyntax right) Assign(one, right.Arguments[i].Expression, owner);
                else Give(one is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax name } ? Of(name).GetDeclaredSymbol(name) : Symbol(one), from, i, owner);
            }
        else if (to is DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax names }) Names(names, from, owner);
        else if (to is ElementAccessExpressionSyntax at) Give(Symbol(at.Expression), from, -1, owner);
        else Give(Symbol(to), from, -1, owner);
    }

    static void Names(ParenthesizedVariableDesignationSyntax names, ExpressionSyntax from, ISymbol owner)
    {
        for (int i = 0; i < names.Variables.Count; i++) if (names.Variables[i] is SingleVariableDesignationSyntax one) Give(Of(one).GetDeclaredSymbol(one), from, i, owner);
    }

    static void Arguments(IMethodSymbol to, BaseArgumentListSyntax list, SyntaxNode call, ISymbol owner)
    {
        if (to == null || list == null) return;
        IMethodSymbol whole = (to.ReducedFrom ?? to).OriginalDefinition;
        int skip = to.ReducedFrom != null ? 1 : 0;
        if (skip == 1 && call is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax on }) Give(whole.Parameters[0], on.Expression, -1, owner);
        for (int i = 0; i < list.Arguments.Count; i++)
        {
            ArgumentSyntax one = list.Arguments[i];
            IParameterSymbol into = one.NameColon != null ? whole.Parameters.FirstOrDefault(p => p.Name == one.NameColon.Name.Identifier.Text) : i + skip < whole.Parameters.Length ? whole.Parameters[i + skip] : whole.Parameters.LastOrDefault();
            if (into == null) continue;
            if (into.RefKind == RefKind.Out && one.Expression is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax made } && call is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax from }) Give(Of(made).GetDeclaredSymbol(made), from.Expression, -1, owner);
            else Give(into, one.Expression, -1, owner);
        }
    }

    // A lambda gets what its variable is called with, or what is in the collection it is given to.
    static void Lambda(LambdaExpressionSyntax lambda, ISymbol owner)
    {
        var names = lambda is SimpleLambdaExpressionSyntax simple ? new[] { simple.Parameter } : ((ParenthesizedLambdaExpressionSyntax)lambda).ParameterList.Parameters.ToArray();
        if (lambda.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call })
        {
            if (Symbol(call) is IMethodSymbol to && to.DeclaringSyntaxReferences.Length > 0)
            {
                // One of our own: whatever it calls that parameter with.
                int place = ((ArgumentListSyntax)lambda.Parent.Parent).Arguments.IndexOf((ArgumentSyntax)lambda.Parent) + (Of(call).GetSymbolInfo(call).Symbol is IMethodSymbol { ReducedFrom: not null } ? 1 : 0);
                if (place < to.Parameters.Length) lambdas.Add((to.Parameters[place].OriginalDefinition, names));
            }
            else if (call.Expression is MemberAccessExpressionSyntax on && names.Length > 0)
            {
                ExpressionSyntax from = on.Expression.ToString() is "Array" or "System.Array" or "Enumerable" ? call.ArgumentList.Arguments[0].Expression : on.Expression;
                Give(Of(names[0]).GetDeclaredSymbol(names[0]), from, -1, owner);
                if (on.Name.Identifier.Text is "Zip" or "SelectMany" or "Aggregate" && names.Length > 1) Give(Of(names[1]).GetDeclaredSymbol(names[1]), on.Name.Identifier.Text == "Aggregate" ? from : call.ArgumentList.Arguments[0].Expression, -1, owner);
            }
        }
        else if (lambda.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax variable }) lambdas.Add((Of(variable).GetDeclaredSymbol(variable), names));
        else if (lambda.Parent is AssignmentExpressionSyntax set) lambdas.Add((Symbol(set.Left), names));
    }
    static readonly List<(ISymbol holder, ParameterSyntax[] names)> lambdas = new();
    static readonly List<(ISymbol holder, InvocationExpressionSyntax call, ISymbol owner)> delegates = new();

    static bool IsMember(ISymbol s) => s is IMethodSymbol or IPropertySymbol or IFieldSymbol && s.DeclaringSyntaxReferences.Length > 0;

    public static void Read(IEnumerable<SyntaxTree> trees)
    {
        foreach (SyntaxNode node in trees.SelectMany(t => t.GetRoot().DescendantNodes()))
        {
            switch (node)
            {
                case VariableDeclaratorSyntax { Initializer: { } first } v: Give(Of(v).GetDeclaredSymbol(v), first.Value, -1, Owner(first)); break;
                case PropertyDeclarationSyntax p:
                    Give(Of(p).GetDeclaredSymbol(p), p.ExpressionBody?.Expression ?? p.Initializer?.Value, -1, Of(p).GetDeclaredSymbol(p));
                    break;
                case ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax } arrow: Give(Returns(arrow), arrow.Expression, -1, Owner(arrow.Expression)); break;
                case ReturnStatementSyntax { Expression: { } back } r when !r.Ancestors().TakeWhile(a => a is not MemberDeclarationSyntax and not LocalFunctionStatementSyntax).Any(a => a is LambdaExpressionSyntax): Give(Returns(r), back, -1, Owner(r)); break;
                case YieldStatementSyntax { Expression: { } given } y: Give(Returns(y), given, -1, Owner(y)); break;
                case AssignmentExpressionSyntax a when a.Parent is not InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ObjectInitializerExpression } || a.Left is not ImplicitElementAccessSyntax: Assign(a.Left, a.Right, Owner(a)); break;
                case ForEachStatementSyntax f: Give(Of(f).GetDeclaredSymbol(f), f.Expression, -1, Owner(f)); break;
                case ForEachVariableStatementSyntax f:
                    if (f.Variable is TupleExpressionSyntax t)
                    {
                        for (int i = 0; i < t.Arguments.Count; i++) if (t.Arguments[i].Expression is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax n }) Give(Of(n).GetDeclaredSymbol(n), f.Expression, i, Owner(f));
                    }
                    else if (f.Variable is DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax ns }) Names(ns, f.Expression, Owner(f));
                    break;
                case ParameterSyntax { Default: { } standard } p: Give(Of(p).GetDeclaredSymbol(p), standard.Value, -1, null); break;
                case BaseObjectCreationExpressionSyntax c:
                    // A place in a room has the same type as a model that stands there, and is never loaded.
                    if (c.Ancestors().OfType<AssignmentExpressionSyntax>().Any(a => a.Left.ToString().EndsWith("Spots")) || c.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault() is { } around && System.Text.RegularExpressions.Regex.IsMatch(around.ToString(), @"^[^={(]*\b(\w*Spots|Meanings)\b")) break;
                    var maker = Of(c).GetSymbolInfo(c).Symbol as IMethodSymbol;
                    Arguments(maker, c.ArgumentList, c, Owner(c));
                    if (maker?.ContainingType.Name == "Model" && c.ArgumentList.Arguments.Count == 1) Models.Add((c.ArgumentList.Arguments[0].Expression, Owner(c)));
                    break;
                case ConstructorInitializerSyntax c: Arguments(Of(c).GetSymbolInfo(c).Symbol as IMethodSymbol, c.ArgumentList, c, Owner(c)); break;
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "TryGetValue" } find } asks when find.Expression.ToString() == "groups" && Owner(asks)?.ContainingType.Name == "Mixer": Heard.Add((asks.ArgumentList.Arguments[0].Expression, Owner(asks))); break;
                case ElementAccessExpressionSyntax at when at.Expression.ToString() == "groups" && Owner(at)?.ContainingType.Name == "Mixer": Heard.Add((at.ArgumentList.Arguments[0].Expression, Owner(at))); break;
                case InvocationExpressionSyntax call: Called(call); break;
                case LambdaExpressionSyntax lambda: Lambda(lambda, Owner(lambda.Parent)); break;
            }
            if (node is SimpleNameSyntax or BaseObjectCreationExpressionSyntax && Symbol(node) is { } used && Owner(node) is { } user)
            {
                if (used is IMethodSymbol { ReducedFrom: { } whole }) used = whole.OriginalDefinition;
                if (used is IMethodSymbol m && m.MethodKind == MethodKind.LocalFunction || !IsMember(used) && used is not IMethodSymbol) continue;
                if (!Uses.TryGetValue(user, out var all)) Uses[user] = all = new(SymbolEqualityComparer.Default);
                all.Add(used);
            }
            if (node is MemberDeclarationSyntax and not BaseTypeDeclarationSyntax and not BaseFieldDeclarationSyntax && Of(node).GetDeclaredSymbol(node) is { } member)
            {
                ISymbol under = member switch { IMethodSymbol m => m.OverriddenMethod, IPropertySymbol p => p.OverriddenProperty, _ => null };
                if (under != null)
                {
                    under = under.OriginalDefinition;
                    if (!Overrides.TryGetValue(under, out var all)) Overrides[under] = all = new(SymbolEqualityComparer.Default);
                    all.Add(member);
                }
            }
        }
        foreach (var (holder, names) in lambdas)
            foreach (var (called, call, owner) in delegates)
                if (SymbolEqualityComparer.Default.Equals(holder?.OriginalDefinition, called))
                    for (int i = 0; i < Math.Min(names.Length, call.ArgumentList.Arguments.Count); i++) Give(Of(names[i]).GetDeclaredSymbol(names[i]), call.ArgumentList.Arguments[i].Expression, -1, owner);
        // What an override gives back is given back by the one it stands for.
        foreach (var (under, all) in Overrides) foreach (ISymbol one in all) if (Into.TryGetValue(one, out var from)) { if (!Into.TryGetValue(under, out var to)) Into[under] = to = new(); to.AddRange(from); }
    }

    static ISymbol Returns(SyntaxNode node)
    {
        SyntaxNode at = node.Ancestors().First(a => a is MethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax or PropertyDeclarationSyntax or OperatorDeclarationSyntax or ConversionOperatorDeclarationSyntax or IndexerDeclarationSyntax or ConstructorDeclarationSyntax or LambdaExpressionSyntax);
        ISymbol found = at is LambdaExpressionSyntax ? null : Of(at).GetDeclaredSymbol(at);
        return found is IMethodSymbol { AssociatedSymbol: { } whole } ? whole : found;
    }

    static void Called(InvocationExpressionSyntax call)
    {
        if (Of(call).GetSymbolInfo(call).Symbol is not IMethodSymbol to) return;
        ISymbol owner = Owner(call);
        if (to.MethodKind == MethodKind.DelegateInvoke)
        {
            ExpressionSyntax on = call.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Invoke" } m ? m.Expression : call.Expression;
            if (Symbol(on) is { } holder) delegates.Add((holder, call, owner));
            return;
        }
        Arguments(to, call.ArgumentList, call, owner);
        var given = call.ArgumentList.Arguments;
        if (to.Name == "LoadAssetAtPath") Loads.Add((given[0].Expression, owner));
        if (to.Name is "SaveAsPrefabAsset" or "CreateAsset" && given.Count > 1) Saves.Add((given[1].Expression, owner));
        if (to.Name == "Save" && to.ContainingType.Name == "Track") Saves.Add((given[0].Expression, owner));
    }
}

// Follows names back; Within: only what is reached by these members, or everything.
class Names
{
    readonly HashSet<ISymbol> within;
    readonly Dictionary<(ISymbol, int), Dictionary<string, string>> known = new(new Same());
    bool isChanged;
    // Named: not the thing itself, but what it is called.
    const int Most = 4000, Named = -2;

    class Same : IEqualityComparer<(ISymbol, int)>
    {
        public bool Equals((ISymbol, int) a, (ISymbol, int) b) => a.Item2 == b.Item2 && SymbolEqualityComparer.Default.Equals(a.Item1, b.Item1);
        public int GetHashCode((ISymbol, int) a) => SymbolEqualityComparer.Default.GetHashCode(a.Item1) * 31 + a.Item2;
    }

    public Names(HashSet<ISymbol> within) => this.within = within;

    // Every value, with where it is written.
    public Dictionary<string, string> Values(ExpressionSyntax[] of)
    {
        var found = new Dictionary<string, string>();
        do
        {
            isChanged = false;
            foreach (ExpressionSyntax one in of) foreach (var (name, place) in Read(one, -1)) found.TryAdd(name, place);
            foreach (var key in known.Keys.ToArray())
                if (Code.Into.TryGetValue(key.Item1, out var sources))
                    foreach (Source one in sources)
                        if (within == null || one.Owner == null || one.Owner is IFieldSymbol or IPropertySymbol || within.Contains(one.Owner))
                            foreach (var (name, place) in Read(one.From, one.Part >= 0 ? one.Part : key.Item2)) if (known[key].Count < Most && known[key].TryAdd(name, place)) isChanged = true;
        } while (isChanged);
        if (Environment.GetEnvironmentVariable("TRACE") is { } what && within == null) foreach (var (key, all) in known) if (all.ContainsKey(what)) Console.WriteLine($"TRACE {key.Item1.ContainingSymbol}.{key.Item1.Name} {key.Item2}");
        return found;
    }

    static string Place(SyntaxNode node) => $"{node.SyntaxTree.FilePath.Replace('\\', '/')}:{node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}";
    static Dictionary<string, string> One(string name, SyntaxNode at) => new() { [name] = Place(at) };
    static Dictionary<string, string> Both(params Dictionary<string, string>[] all) => all.SelectMany(a => a).GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.First().Value);

    Dictionary<string, string> Join(Dictionary<string, string> a, Dictionary<string, string> b, SyntaxNode at)
    {
        if (a.Count * b.Count > Most) return a.Count <= b.Count ? Join(a, One("*", at), at) : Join(One("*", at), b, at);
        var all = new Dictionary<string, string>();
        foreach (var (x, px) in a) foreach (var (y, py) in b) all.TryAdd(Regex.Replace(x + y, @"\*+", "*"), px == "" ? py : px);
        return all;
    }

    Dictionary<string, string> Read(ExpressionSyntax e, int part)
    {
        Dictionary<string, string> Unknown() => One("*", e);
        if (e == null) return new();
        if (part == -1 && Code.Of(e).GetConstantValue(e) is { HasValue: true, Value: var value })
            return value == null ? new() : Code.Of(e).GetTypeInfo(e).Type is { TypeKind: TypeKind.Enum } kind ? One(kind.GetMembers().OfType<IFieldSymbol>().FirstOrDefault(f => Equals(f.ConstantValue, value))?.Name ?? "*", e) : One(value.ToString(), e);
        switch (e)
        {
            case ParenthesizedExpressionSyntax p: return Read(p.Expression, part);
            case CastExpressionSyntax c: return Code.Of(e).GetTypeInfo(e).Type is { TypeKind: TypeKind.Enum } to ? Enum(to, e) : Read(c.Expression, part);
            case PostfixUnaryExpressionSyntax p: return Read(p.Operand, part);
            case ConditionalExpressionSyntax c: return Both(Read(c.WhenTrue, part), Read(c.WhenFalse, part));
            case SwitchExpressionSyntax s: return Both(s.Arms.Select(a => Read(a.Expression, part)).ToArray());
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.CoalesceExpression): return Both(Read(b.Left, part), Read(b.Right, part));
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AddExpression): return Join(Read(b.Left, -1), Read(b.Right, -1), e);
            case ThrowExpressionSyntax: return new();
            case AwaitExpressionSyntax a: return Read(a.Expression, part);
            case ConditionalAccessExpressionSyntax c: return Read(c.WhenNotNull, part);
            case AssignmentExpressionSyntax a: return Read(a.Right, part);
            case RangeExpressionSyntax: return new();
            case InterpolatedStringExpressionSyntax text:
                var all = new Dictionary<string, string> { [""] = "" };
                foreach (var piece in text.Contents) all = Join(all, piece is InterpolatedStringTextSyntax words ? new() { [words.TextToken.ValueText] = "" } : piece is InterpolationSyntax { FormatClause: null } hole && Code.Of(e).GetConstantValue(hole.Expression) is { HasValue: true, Value: var fixedWord } ? new() { [$"{fixedWord}"] = "" } : piece is InterpolationSyntax { FormatClause: null } open && Word(open.Expression) ? Read(open.Expression, -1) : new() { ["*"] = "" }, e);
                // Where the name is written, not where the path is made.
                return all.ToDictionary(a => a.Key, a => a.Value == "" ? Place(e) : a.Value);
            case TupleExpressionSyntax t: return part >= 0 && part < t.Arguments.Count ? Read(t.Arguments[part].Expression, -1) : Both(t.Arguments.Select(a => Read(a.Expression, -1)).ToArray());
            case ArrayCreationExpressionSyntax a: return List(a.Initializer, part);
            case ImplicitArrayCreationExpressionSyntax a: return List(a.Initializer, part);
            case CollectionExpressionSyntax c: return Both(c.Elements.Select(x => Read(x is ExpressionElementSyntax one ? one.Expression : ((SpreadElementSyntax)x).Expression, part)).ToArray());
            case InitializerExpressionSyntax i: return List(i, part);
            case BaseObjectCreationExpressionSyntax c when part == Named: return Code.Of(e).GetTypeInfo(e).Type?.Name == "GameObject" && c.ArgumentList.Arguments.Count > 0 ? Read(c.ArgumentList.Arguments[0].Expression, -1) : new();
            case BaseObjectCreationExpressionSyntax c: return List(c.Initializer, part);
            case ElementAccessExpressionSyntax at: return Read(at.Expression, part);
            case LambdaExpressionSyntax l: return l.ExpressionBody != null ? Read(l.ExpressionBody, part) : Both(l.Block.DescendantNodes().OfType<ReturnStatementSyntax>().Select(r => Read(r.Expression, part)).ToArray());
            case InvocationExpressionSyntax call: return Call(call, part);
        }
        ISymbol symbol = Code.Symbol(e);
        // What a thing in the scene is called: the name it was made with.
        if (e is MemberAccessExpressionSyntax thing && symbol is IPropertySymbol { DeclaringSyntaxReferences.Length: 0 })
        {
            if (symbol.Name == "name") return Read(thing.Expression, Named) is { Count: > 0 } called ? called : Unknown();
            if (part == Named) return symbol.Name is "gameObject" or "transform" ? Read(thing.Expression, Named) : new();
        }
        // A place in a tuple: go on with where the tuple comes from.
        if (e is MemberAccessExpressionSyntax on && Code.Of(e).GetSymbolInfo(e).Symbol is IFieldSymbol { ContainingType.IsTupleType: true } item)
            return Read(on.Expression, item.ContainingType.TupleElements.ToList().FindIndex(x => x.Name == item.Name || x.CorrespondingTupleField?.Name == item.CorrespondingTupleField?.Name));
        if (e is MemberAccessExpressionSyntax inner && symbol is IPropertySymbol { DeclaringSyntaxReferences.Length: 0 }) return inner.Name.Identifier.Text is "Values" or "Value" or "Key" or "Keys" or "Current" ? Read(inner.Expression, part) : Unknown();
        if (symbol is null or INamespaceOrTypeSymbol) return Unknown();
        if (Code.Of(e).GetTypeInfo(e).Type is { TypeKind: TypeKind.Enum } type) return Enum(type, e);
        if (symbol.DeclaringSyntaxReferences.Length == 0) return Unknown();
        return Known(symbol, part);
    }

    static bool Word(ExpressionSyntax e) => Code.Of(e).GetTypeInfo(e).Type is { } type && (type.SpecialType is SpecialType.System_String or SpecialType.System_Object || type.TypeKind == TypeKind.Enum || Code.Of(e).GetConstantValue(e).HasValue);
    static Dictionary<string, string> Enum(ITypeSymbol type, SyntaxNode at) => type.GetMembers().OfType<IFieldSymbol>().Where(f => f.IsConst).ToDictionary(f => f.Name, _ => Place(at));

    Dictionary<string, string> Known(ISymbol symbol, int part)
    {
        var key = (symbol.OriginalDefinition, part);
        if (known.TryGetValue(key, out var all)) return all;
        isChanged = true;
        return known[key] = new();
    }

    Dictionary<string, string> List(InitializerExpressionSyntax list, int part) => list == null ? new() : Both(list.Expressions.Select(x => x switch
    {
        AssignmentExpressionSyntax set => set.Left is ImplicitElementAccessSyntax ? Read(set.Right, part) : new(),
        InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ComplexElementInitializerExpression } pair => Read(pair.Expressions.Last(), part),
        _ => Read(x, part),
    }).ToArray());

    Dictionary<string, string> Call(InvocationExpressionSyntax call, int part)
    {
        if (Code.Of(call).GetSymbolInfo(call).Symbol is not IMethodSymbol to) return One("*", call);
        ExpressionSyntax on = (call.Expression as MemberAccessExpressionSyntax)?.Expression;
        if (part == Named && to.DeclaringSyntaxReferences.Length == 0 && to.Name != "AddComponent") return new();
        if (part == Named && to.Name == "AddComponent") return Read(on, part);
        var given = call.ArgumentList.Arguments;
        IMethodSymbol whole = (to.ReducedFrom ?? to).OriginalDefinition;
        if (to.MethodKind == MethodKind.DelegateInvoke) return Read(call.Expression, part);
        if (whole.DeclaringSyntaxReferences.Length > 0) return Known(whole, part);
        if (to.ContainingType.SpecialType == SpecialType.System_String)
        {
            if (to.Name == "Split" && on != null) return Read(on, -1).SelectMany(p => p.Key.Split(given[0].Expression is LiteralExpressionSyntax cut ? cut.Token.ValueText : "\0").Select(w => (w, p.Value))).GroupBy(p => p.w).ToDictionary(g => g.Key, g => g.First().Value);
            return One("*", call);
        }
        if (to.Name == "ToString") return on != null && Word(on) ? Read(on, part) : One("*", call);
        if (to.Name == "GetValues" || to.Name == "GetNames") return One("*", call);
        if (to.Name is "Select" or "SelectMany" or "ConvertAll" && given.LastOrDefault()?.Expression is LambdaExpressionSyntax change) return Read(change, part);
        if (to.Name is "GetValueOrDefault") return Read(on, part);
        if (to.ContainingType.Name is "Enumerable" or "Array" or "List" or "HashSet" or "Dictionary" or "ImmutableArrayExtensions") return Both(given.Select(a => a.Expression).Where(a => a is not LambdaExpressionSyntax && !(Code.Of(a).GetTypeInfo(a).Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Boolean)).Append(to.IsStatic && to.ReducedFrom == null ? null : on).Select(a => Read(a, part)).ToArray());
        return One("*", call);
    }
}
