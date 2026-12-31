using System.Collections.Concurrent;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;
using Hearth.Kindling;
using Hearth.Kindling.Grammar;

namespace Hearth.Kernel.Embers;

/// <summary>A signal: a typed tree, its chunk, and what it reads so the runtime can wire its dependencies.</summary>
public sealed record CompiledSignal(string Name, FieldType Type, Variable Variable, Chunk Chunk, IReadOnlyList<Read> Reads);

/// <summary>An output with an expression: derived like a signal, and written into its field on the Ember's component.</summary>
public sealed record CompiledOutput(string Name, int FieldId, FieldType Type, Chunk Chunk, IReadOnlyList<Read> Reads);

/// <summary>A delay primitive lifted out of an expression: one chunk per argument, so the node reads its input without re-evaluating it.</summary>
public sealed record CompiledDelay(DelaySpec Spec, IReadOnlyList<Chunk> Arguments, IReadOnlyList<Read> Reads);

/// <summary>An input's or a state's default that reads other values: evaluated once, when the Ember attaches.</summary>
public sealed record CompiledInitialiser(string Name, Variable Variable, Chunk Chunk, IReadOnlyList<Read> Reads);

/// <summary>A drive's target and value. The target's type is resolved when the Ember attaches.</summary>
public sealed record CompiledDrive(string Type, string Member, Chunk Chunk, IReadOnlyList<Read> Reads, FieldType ValueType, SourceSpan At);

/// <summary>
/// An Ember compiled once from its text and shared by every instance of it: the component schema it
/// registers as, its variables, its signals and delay nodes as chunks, and its drives.
/// </summary>
public sealed class CompiledEmber
{
    public required Ember Source { get; init; }

    public required Schema Schema { get; init; }

    public required IReadOnlyList<Variable> Variables { get; init; }

    /// <summary>Param, input and state defaults that are constants, by name, in their declared types.</summary>
    public required IReadOnlyDictionary<string, Value> Constants { get; init; }

    /// <summary>Field ids by name, for the params, inputs, outputs and states.</summary>
    public required IReadOnlyDictionary<string, int> FieldIds { get; init; }

    /// <summary>Input and state defaults that read other values. Each is evaluated once, when the Ember attaches.</summary>
    public required IReadOnlyList<CompiledInitialiser> Initialisers { get; init; }

    public required IReadOnlyList<CompiledSignal> Signals { get; init; }

    public required IReadOnlyList<CompiledOutput> Outputs { get; init; }

    public required IReadOnlyList<CompiledDelay> Delays { get; init; }

    public required IReadOnlyList<CompiledDrive> Drives { get; init; }

    public required ContentHash Hash { get; init; }

    public Variable VariableOf(string name) => Variables.First(v => v.Name == name);
}

/// <summary>
/// Compiles Kindling into an Ember: types every declared value, checks every expression with the unit
/// arithmetic, finds signal cycles that no delay breaks, and emits chunks for the VM. Compiled code
/// is cached by the content hash of its source. It never throws for bad input.
/// </summary>
public static class EmberCompiler
{
    public const int CacheLimit = 1024;

    private static readonly ConcurrentDictionary<ContentHash, Result<CompiledEmber>> Cache = new();

    public static int CacheCount => Cache.Count;

    public static Result<CompiledEmber> Compile(string source)
    {
        var hash = ContentHash.Of(source);
        if (Cache.TryGetValue(hash, out var cached))
        {
            return cached;
        }

        var compiled = CompileFresh(source, hash);
        if (Cache.Count >= CacheLimit)
        {
            Cache.Clear();
        }

        Cache[hash] = compiled;
        return compiled;
    }

    /// <summary>Forgets one compiled Ember, so the next compile of its text is a cold one. For benchmarks and tests.</summary>
    public static void Drop(ContentHash hash) => Cache.TryRemove(hash, out _);

    private static Result<CompiledEmber> CompileFresh(string source, ContentHash hash)
    {
        var parsed = Parser.Parse(source);
        if (parsed.IsError)
        {
            return Result<CompiledEmber>.Fail(ToKernel(parsed.Error!));
        }

        if (parsed.Value.Embers.Count != 1)
        {
            return Result<CompiledEmber>.Fail(new HearthError(ErrorCode.ValidationFailed,
                $"A Kindling file compiles when it holds exactly one Ember; this holds {parsed.Value.Embers.Count}.", null, null));
        }

        return Compile(parsed.Value.Embers[0], hash);
    }

    public static Result<CompiledEmber> Compile(Ember ember, ContentHash hash)
    {
        var fields = ember.Params.Concat(ember.Inputs).Concat(ember.Outputs).Concat(ember.States).ToArray();
        var declared = fields.Concat(ember.Signals).ToArray();

        // Every declared type is one of the catalogue.
        var types = new Dictionary<string, FieldType>(StringComparer.Ordinal);
        foreach (var decl in declared)
        {
            if (!TypeCatalog.TryParse(decl.Type, out var type))
            {
                return Fail($"{decl.Name} is declared as \"{decl.Type}\", which is not a type of the catalogue.", decl.At, "a type of the catalogue", decl.Type);
            }

            types[decl.Name] = type;
        }

        foreach (var decl in ember.Events)
        {
            foreach (var parameter in decl.Params)
            {
                var parsed = EmberSchema.ParseParam(parameter);
                if (parsed.IsError)
                {
                    return Result<CompiledEmber>.Fail(parsed.Error!.WithDetail("line", decl.At.Line.ToString())
                        .WithDetail("found", $"{decl.Name}({string.Join(", ", decl.Params)})"));
                }
            }
        }

        // Every value is a variable. The fields carry their stable field id; a signal carries none.
        var ids = EmberSchema.StableIds(ember, fields.Select(static d => d.Name), ember.Events.Select(static e => e.Name));
        var variables = new List<Variable>();
        var fieldIds = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var decl in fields)
        {
            var id = ids["field:" + decl.Name];
            fieldIds[decl.Name] = id;
            variables.Add(new Variable(decl.Name, KindOf(decl.Kind), types[decl.Name], id, variables.Count));
        }

        foreach (var decl in ember.Signals)
        {
            variables.Add(new Variable(decl.Name, ValueKind.Signal, types[decl.Name], 0, variables.Count));
        }

        var byName = variables.ToDictionary(static v => v.Name, StringComparer.Ordinal);

        // Defaults. A param's is a constant; an input's or a state's may read params, inputs and states.
        var checker = new ExpressionChecker(variables);
        var constants = new Dictionary<string, Value>(StringComparer.Ordinal);
        var initialisers = new List<(string Name, TExpr Tree)>();
        foreach (var decl in ember.Params.Concat(ember.Inputs).Concat(ember.States))
        {
            if (decl.Default is null)
            {
                continue;
            }

            var expression = Parse(decl.Default, decl.TextAt!.Value);
            if (expression.IsError)
            {
                return Result<CompiledEmber>.Fail(expression.Error!);
            }

            var tree = checker.CheckAs(expression.Value, types[decl.Name]);
            if (tree.IsError)
            {
                return Result<CompiledEmber>.Fail(tree.Error!);
            }

            var constant = ConstantOf(tree.Value);
            if (constant is not null)
            {
                constants[decl.Name] = constant;
            }
            else if (decl.Kind == PortKind.Param)
            {
                return Fail($"The default of a param is a constant, and {decl.Name}'s reads other values.", decl.At, "a constant", decl.Default);
            }
            else
            {
                if (Reads.Direct(tree.Value).Any(static v => v.Kind is ValueKind.Signal or ValueKind.Output))
                {
                    return Fail($"The default of {decl.Name} reads a signal or an output, which has no value until the Ember runs.", decl.At, "a param, an input or a state", decl.Default);
                }

                initialisers.Add((decl.Name, tree.Value));
            }
        }

        var signals = new List<(CompiledSignal Signal, SourceSpan At)>();
        foreach (var decl in ember.Signals)
        {
            var tree = Checked(checker, Parse(decl.Default!, decl.TextAt!.Value), types[decl.Name]);
            if (tree.IsError)
            {
                return Result<CompiledEmber>.Fail(tree.Error!);
            }

            signals.Add((new CompiledSignal(decl.Name, types[decl.Name], byName[decl.Name], ChunkCompiler.Compile(tree.Value, $"{ember.Name}.{decl.Name}"), Reads.Distinct(tree.Value)), Source.Of(decl.TextAt!.Value)));
        }

        var outputs = new List<(CompiledOutput Output, SourceSpan At)>();
        foreach (var decl in ember.Outputs.Where(static d => d.Default is not null))
        {
            var tree = Checked(checker, Parse(decl.Default!, decl.TextAt!.Value), types[decl.Name]);
            if (tree.IsError)
            {
                return Result<CompiledEmber>.Fail(tree.Error!);
            }

            outputs.Add((new CompiledOutput(decl.Name, fieldIds[decl.Name], types[decl.Name], ChunkCompiler.Compile(tree.Value, $"{ember.Name}.{decl.Name}"), Reads.Distinct(tree.Value)), Source.Of(decl.TextAt!.Value)));
        }

        // A signal cycle with no delay primitive on it never settles, so it is refused here, naming the line of each.
        var cycle = FindCycle(signals.Select(static s => (s.Signal.Name, s.Signal.Reads, s.At.Line))
            .Concat(outputs.Select(static o => (o.Output.Name, o.Output.Reads, o.At.Line))));
        if (cycle is not null)
        {
            return Result<CompiledEmber>.Fail(new HearthError(ErrorCode.CycleDetected,
                $"A cycle of signals has no delay primitive on it: {string.Join(" -> ", cycle.Select(static c => $"{c.Name} (line {c.Line})"))}. Break it with previous(x), delay(x, t), sample(x) or smooth(x, t).", null, null)
                .WithDetail("nodes", string.Join(";", cycle.Select(static c => c.Name))));
        }

        var delays = new List<CompiledDelay>();
        foreach (var spec in checker.Delays)
        {
            delays.Add(new CompiledDelay(spec, spec.Arguments.Select((a, i) => ChunkCompiler.Compile(a, $"{spec.Name} argument {i + 1}")).ToArray(),
                spec.Arguments.SelectMany(Reads.Of).Distinct().ToArray()));
        }

        var compiledInitialisers = new List<CompiledInitialiser>();
        foreach (var (name, tree) in initialisers)
        {
            if (Reads.Of(tree).Any(static r => r.Delay is not null))
            {
                return Fail($"The default of {name} uses a delay primitive, which has no value until the Ember runs.", Source.Span(tree.At), "an expression without a delay primitive", "a delay primitive");
            }

            compiledInitialisers.Add(new CompiledInitialiser(name, byName[name], ChunkCompiler.Compile(tree, $"{ember.Name}.{name} initial"), Reads.Distinct(tree)));
        }

        var drives = new List<CompiledDrive>();
        foreach (var decl in ember.Drives)
        {
            var expression = Parse(decl.Expression, decl.ExpressionAt);
            if (expression.IsError)
            {
                return Result<CompiledEmber>.Fail(expression.Error!);
            }

            var tree = checker.Check(expression.Value);
            if (tree.IsError)
            {
                return Result<CompiledEmber>.Fail(tree.Error!);
            }

            var parts = decl.Target.Split('.');
            drives.Add(new CompiledDrive(parts[0], parts[1], ChunkCompiler.Compile(tree.Value, $"{ember.Name}.drive {decl.Target}"), Reads.Distinct(tree.Value), tree.Value.Type, Source.Of(decl.ExpressionAt)));
        }

        var schema = EmberSchema.Build(ember, types, constants);
        var valid = SchemaRules.Validate(schema);
        if (valid.IsError)
        {
            return Result<CompiledEmber>.Fail(valid.Error!);
        }

        return new CompiledEmber
        {
            Source = ember,
            Schema = schema,
            Variables = variables,
            Constants = constants,
            FieldIds = fieldIds,
            Initialisers = compiledInitialisers,
            Signals = signals.Select(static s => s.Signal).ToArray(),
            Outputs = outputs.Select(static o => o.Output).ToArray(),
            Delays = delays,
            Drives = drives,
            Hash = hash,
        };
    }

    private static ValueKind KindOf(PortKind kind) => kind switch
    {
        PortKind.Param => ValueKind.Param,
        PortKind.Input => ValueKind.Input,
        PortKind.Output => ValueKind.Output,
        PortKind.State => ValueKind.State,
        _ => ValueKind.Signal,
    };

    /// <summary>The value of a tree that is a constant, including an Int written where a Float is declared.</summary>
    private static Value? ConstantOf(TExpr tree) => tree switch
    {
        TConst constant => constant.Value,
        TConvert { Operand: TConst inner, Type: var to } when inner.Value is IntValue integer && to.Kind == FieldKind.Float => new FloatValue(integer.Item),
        _ => null,
    };

    private static Result<Expr> Parse(string text, Span at)
    {
        var parsed = Syntax.ParseExpression(text, at);
        return parsed.IsOk ? Result<Expr>.Ok(parsed.Value) : Result<Expr>.Fail(ToKernel(parsed.Error!));
    }

    /// <summary>Parses an expression and checks it against a declared type, keeping the first fault.</summary>
    private static Result<TExpr> Checked(ExpressionChecker checker, Result<Expr> expression, FieldType type) =>
        expression.IsError ? Result<TExpr>.Fail(expression.Error!) : checker.CheckAs(expression.Value, type);

    /// <summary>A Kindling parse fault as a kernel error, with its position.</summary>
    public static HearthError ToKernel(KindlingError error) =>
        new HearthError(ErrorCode.ValidationFailed, error.Message, error.Path, Source.Of(error.At))
            .WithDetail("expected", error.Expected ?? string.Empty).WithDetail("found", error.Found ?? string.Empty);

    private static Result<CompiledEmber> Fail(string message, Span at, string expected, string found) =>
        Result<CompiledEmber>.Fail(new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(Source.Of(at)), Source.Of(at))
            .WithDetail("expected", expected).WithDetail("found", found));

    /// <summary>Depth-first search for a cycle through direct reads between derived values. Returns it in edge order, or null.</summary>
    private static IReadOnlyList<(string Name, int Line)>? FindCycle(IEnumerable<(string Name, IReadOnlyList<Read> Reads, int Line)> derived)
    {
        var nodes = derived.ToDictionary(static d => d.Name, StringComparer.Ordinal);
        var edges = nodes.ToDictionary(
            static pair => pair.Key,
            pair => pair.Value.Reads.Where(static r => !r.Sampled && r.Delay is null && r.Variable is { Kind: ValueKind.Signal })
                .Select(static r => r.Variable!.Name).Where(nodes.ContainsKey).Distinct().ToArray(),
            StringComparer.Ordinal);

        var state = new Dictionary<string, int>(StringComparer.Ordinal);
        var path = new List<string>();
        IReadOnlyList<(string Name, int Line)>? Visit(string name)
        {
            state[name] = 1;
            path.Add(name);
            foreach (var next in edges[name])
            {
                if (state.GetValueOrDefault(next) == 1)
                {
                    var from = path.FindIndex(p => p == next);
                    return path.Skip(from).Select(n => (n, nodes[n].Line)).ToArray();
                }

                if (!state.ContainsKey(next) && Visit(next) is { } found)
                {
                    return found;
                }
            }

            state[name] = 2;
            path.RemoveAt(path.Count - 1);
            return null;
        }

        return nodes.Keys.Select(name => state.ContainsKey(name) ? null : Visit(name)).FirstOrDefault(static found => found is not null);
    }
}
