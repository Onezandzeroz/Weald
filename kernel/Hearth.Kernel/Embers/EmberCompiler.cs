using System.Collections.Concurrent;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Reactive;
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
/// registers as, its variables, its signals and delay nodes as chunks, its functions, its handlers,
/// its drives and its tests.
/// </summary>
public sealed class CompiledEmber
{
    public required Ember Source { get; init; }

    public required Schema Schema { get; init; }

    public required IReadOnlyList<Variable> Variables { get; init; }

    /// <summary>Param, input and state defaults that are constants, by name, in their declared types.</summary>
    public required IReadOnlyDictionary<string, Value> Constants { get; init; }

    /// <summary>Field ids by name, for the params, inputs, outputs, states and status.</summary>
    public required IReadOnlyDictionary<string, int> FieldIds { get; init; }

    /// <summary>Input and state defaults that read other values. Each is evaluated once, when the Ember attaches.</summary>
    public required IReadOnlyList<CompiledInitialiser> Initialisers { get; init; }

    public required IReadOnlyList<CompiledSignal> Signals { get; init; }

    public required IReadOnlyList<CompiledOutput> Outputs { get; init; }

    public required IReadOnlyList<CompiledDelay> Delays { get; init; }

    public required IReadOnlyList<CompiledDrive> Drives { get; init; }

    /// <summary>The context values the Ember provides to what hangs under its entity, each posted to it whenever it changes.</summary>
    public required IReadOnlyList<CompiledProvide> Provides { get; init; }

    /// <summary>The context values the Ember reads, each bound to the nearest provider above its entity when the Ember attaches.</summary>
    public required IReadOnlyList<ContextUse> Uses { get; init; }

    /// <summary>The Ember's functions, in the order compiled code calls them by number.</summary>
    public required IReadOnlyList<CompiledFunction> Functions { get; init; }

    public required IReadOnlyList<CompiledHandler> Handlers { get; init; }

    public required IReadOnlyList<CompiledTest> Tests { get; init; }

    /// <summary>The Ember's own events by name.</summary>
    public required IReadOnlyDictionary<string, EventSignature> Events { get; init; }

    /// <summary>The implicit status: a writable String on every Ember, where an unhandled error lands.</summary>
    public required Variable Status { get; init; }

    public required ContentHash Hash { get; init; }

    public Variable VariableOf(string name) => Variables.First(v => v.Name == name);
}

/// <summary>
/// Compiles Kindling into an Ember: types every declared value, checks every expression with the unit
/// arithmetic, finds the cycles that no delay breaks, and emits chunks for the VM. Compiled code is
/// cached by the content hash of its source. It never throws for bad input.
/// </summary>
public static class EmberCompiler
{
    public const int CacheLimit = 1024;

    /// <summary>The name of the implicit writable every Ember carries.</summary>
    public const string StatusName = "status";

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

    public static Result<CompiledEmber> Compile(Ember ember, ContentHash hash) => new Checking(ember, hash).Run();

    /// <summary>A Kindling parse fault as a kernel error, with its position.</summary>
    public static HearthError ToKernel(KindlingError error) =>
        new HearthError(ErrorCode.ValidationFailed, error.Message, error.Path, Source.Of(error.At))
            .WithDetail("expected", error.Expected ?? string.Empty).WithDetail("found", error.Found ?? string.Empty);

    /// <summary>A type or name failure from the checker: the position, and what was expected beside what was found.</summary>
    public static HearthError Fault(string message, SourceSpan at, string expected, string found) =>
        new HearthError(ErrorCode.ValidationFailed, message, TypeCatalog.Where(at), at).WithDetail("expected", expected).WithDetail("found", found);

    /// <summary>Depth-first search for a cycle through direct reads between derived values. Returns it in edge order, or null.</summary>
    public static IReadOnlyList<(string Name, int Line)>? FindCycle(IEnumerable<(string Name, IReadOnlyList<Read> Reads, int Line)> derived)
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

    /// <summary>
    /// The steps of one test as they are checked, before their expressions are compiled. The fixtures
    /// are found while the steps are checked, so each chunk is compiled once their count is known.
    /// </summary>
    private abstract record RawStep(SourceSpan At);

    private sealed record RawGiven(IReadOnlyList<(Variable Variable, TExpr Value)> Settings, IReadOnlyList<(string Name, TExpr Value)> Provides, SourceSpan At) : RawStep(At);

    private sealed record RawFire(string? Type, string Event, IReadOnlyList<TExpr> Arguments, SourceSpan At) : RawStep(At);

    private sealed record RawCall(int Function, IReadOnlyList<TExpr> Arguments, SourceSpan At) : RawStep(At);

    private sealed record RawAdvance(int Ticks, SourceSpan At) : RawStep(At);

    private sealed record RawExpect(IReadOnlyList<TExpr> Conditions, IReadOnlyList<(string Event, IReadOnlyList<TExpr> Arguments)> Emissions, SourceSpan At) : RawStep(At);

    /// <summary>What one pass checks and compiles. Only the last pass's result is kept.</summary>
    private sealed record Bodies(
        List<CompiledInitialiser> Initialisers,
        List<CompiledSignal> Signals,
        List<CompiledOutput> Outputs,
        List<CompiledProvide> Provides,
        List<CompiledDelay> Delays,
        List<CompiledDrive> Drives,
        List<CompiledFunction> Functions,
        List<CompiledHandler> Handlers,
        List<CompiledTest> Tests);

    /// <summary>
    /// One Ember's compilation. The signatures and the fixtures persist across the inference passes,
    /// so a type one pass finds is there for the next.
    /// </summary>
    private sealed class Checking
    {
        private const int MaxInferencePasses = 16;

        private readonly Ember _ember;

        private readonly ContentHash _hash;

        private readonly HashSet<string> _taken;

        private readonly Dictionary<string, FieldType> _types = new(StringComparer.Ordinal);

        private readonly List<Variable> _variables = [];

        private readonly Dictionary<string, Variable> _byName = new(StringComparer.Ordinal);

        private readonly Dictionary<string, int> _fieldIds = new(StringComparer.Ordinal);

        private readonly Dictionary<string, Value> _constants = new(StringComparer.Ordinal);

        private readonly Dictionary<string, EventSignature> _events = new(StringComparer.Ordinal);

        private readonly Dictionary<string, FunctionSignature> _functions = new(StringComparer.Ordinal);

        private readonly Dictionary<string, IReadOnlyList<Stmt>> _functionBodies = new(StringComparer.Ordinal);

        private readonly List<HandlerSignature> _handlers = [];

        /// <summary>Each context value the Ember reads, by name, in the order it first reads them. A use takes the type of the place it is written, which persists across the passes as a parameter's does.</summary>
        private readonly Dictionary<string, ContextUse> _uses = new(StringComparer.Ordinal);

        /// <summary>The context values the Ember provides, by name, with their declared types.</summary>
        private readonly Dictionary<string, (ProvideDecl Decl, FieldType Type)> _provides = new(StringComparer.Ordinal);

        private readonly Dictionary<TestDecl, IReadOnlyList<Span>> _testLines = [];

        /// <summary>Each test's fixtures by name. They persist across the passes, so an inferred type is kept.</summary>
        private readonly Dictionary<string, Dictionary<string, Local>> _fixtures = new(StringComparer.Ordinal);

        /// <summary>Expressions and bodies by the text and place they were parsed from. The passes re-check them; none re-parses them.</summary>
        private readonly Dictionary<string, Result<Expr>> _parsedExpressions = new(StringComparer.Ordinal);

        private readonly Dictionary<BodySource, Result<IReadOnlyList<Stmt>>> _parsedBodies = [];

        private readonly Dictionary<(string Text, int Line, int Column), Result<TestStep>> _parsedSteps = [];

        public Checking(Ember ember, ContentHash hash)
        {
            _ember = ember;
            _hash = hash;
            _taken = ember.AllNames().ToHashSet(StringComparer.Ordinal);
            _taken.Add(StatusName);
        }

        public Result<CompiledEmber> Run()
        {
            var ember = _ember;
            var declared = ember.Params.Select(static d => (Decl: d, Kind: ValueKind.Param))
                .Concat(ember.Inputs.Select(static d => (Decl: d, Kind: ValueKind.Input)))
                .Concat(ember.Outputs.Select(static d => (Decl: d, Kind: ValueKind.Output)))
                .Concat(ember.States.Select(static d => (Decl: d, Kind: ValueKind.State)))
                .Concat(ember.Signals.Select(static d => (Decl: d, Kind: ValueKind.Signal))).ToArray();
            var clash = Array.Find(declared, static d => d.Decl.Name == StatusName);
            if (clash.Decl is not null)
            {
                return Result<CompiledEmber>.Fail(Fault($"{StatusName} is the Ember's own: an implicit writable String on every Ember, where an unhandled error lands. It cannot be declared.", Source.Of(clash.Decl.At), "a name of its own", StatusName));
            }

            // Every declared type is one of the catalogue.
            foreach (var (decl, kind) in declared)
            {
                if (!TypeCatalog.TryParse(decl.Type, out var type))
                {
                    return Result<CompiledEmber>.Fail(Fault($"{decl.Name} is declared as \"{decl.Type}\", which is not a type of the catalogue.", Source.Of(decl.At), "a type of the catalogue", decl.Type));
                }

                if (decl.Budget is not null && !type.IsCollection)
                {
                    return Result<CompiledEmber>.Fail(Fault($"{decl.Name} is a {TypeCatalog.NameOf(type)}, and a budget belongs on a collection.", Source.Of(decl.At), "a collection", TypeCatalog.NameOf(type)));
                }

                var budget = TypeCatalog.BudgetOf(type, decl.Budget);
                _types[decl.Name] = type;
                Add(new Variable(decl.Name, kind, type, 0, _variables.Count, budget?.MaxElements ?? 0, budget?.MaxBytes ?? 0));
            }

            foreach (var decl in ember.Events)
            {
                var parameters = new List<(string Name, FieldType Type)>();
                foreach (var parameter in decl.Params)
                {
                    var parsed = EmberSchema.ParseParam(parameter);
                    if (parsed.IsError)
                    {
                        return Result<CompiledEmber>.Fail(parsed.Error!.WithDetail("line", decl.At.Line.ToString())
                            .WithDetail("found", $"{decl.Name}({string.Join(", ", decl.Params)})"));
                    }

                    parameters.Add(parsed.Value);
                }

                _events[decl.Name] = new EventSignature(_events.Count, parameters, Source.Of(decl.At));
            }

            // Every field carries its stable id, and the status is a field like an output: empty until something writes it.
            var ids = EmberSchema.StableIds(ember, _variables.Where(static v => v.Kind != ValueKind.Signal).Select(static v => v.Name).Append(StatusName), ember.Events.Select(static e => e.Name));
            foreach (var variable in _variables.Where(static v => v.Kind != ValueKind.Signal).ToArray())
            {
                var id = ids["field:" + variable.Name];
                _fieldIds[variable.Name] = id;
                var field = variable with { FieldId = id };
                _variables[variable.Index] = field;
                _byName[variable.Name] = field;
            }

            var status = new Variable(StatusName, ValueKind.Output, FieldType.String, ids["field:" + StatusName], _variables.Count);
            _fieldIds[StatusName] = status.FieldId;
            Add(status);

            foreach (var decl in ember.Functions)
            {
                var body = Statements(decl.Origin!);
                if (body.IsError)
                {
                    return Result<CompiledEmber>.Fail(body.Error!);
                }

                // A parameter may name its type, `xs: List(Int)`, or take the type of its first use.
                var parameters = new List<Local>();
                foreach (var written in decl.Params)
                {
                    var colon = written.IndexOf(':', StringComparison.Ordinal);
                    var parameterName = (colon < 0 ? written : written[..colon]).Trim();
                    var typeName = (colon < 0 ? string.Empty : written[(colon + 1)..]).Trim();
                    if (parameterName.Length == 0 || char.IsUpper(parameterName[0]))
                    {
                        return Result<CompiledEmber>.Fail(Fault($"A function parameter is a name, or `name: Type`, and \"{written}\" is not.", Source.Of(decl.At), "a name, or name: Type", written));
                    }

                    FieldType? writtenType = null;
                    if (colon >= 0)
                    {
                        if (!TypeCatalog.TryParse(typeName, out var parsedType))
                        {
                            return Result<CompiledEmber>.Fail(Fault($"A function parameter is a name, or `name: Type`, and \"{written}\" is not.", Source.Of(decl.At), "a name, or name: Type", written));
                        }

                        writtenType = parsedType;
                    }

                    parameters.Add(new Local(parameterName, parameters.Count) { Type = writtenType, BoundAt = writtenType is null ? null : Source.Of(decl.At) });
                }

                _functionBodies[decl.Name] = body.Value;
                _functions[decl.Name] = new FunctionSignature(decl.Name, parameters, Source.Of(decl.At)) { Index = _functions.Count };
            }

            FindImpureFunctions();

            foreach (var decl in ember.Handlers)
            {
                var signature = new HandlerSignature(decl.Source, decl.Parameter is null ? null : new Local(decl.Parameter, 0), decl.Guard is not null, Source.Of(decl.At));

                // A handler on one of the Ember's own events takes its parameter's type from the event's declaration.
                if (signature.Type is null)
                {
                    if (!_events.TryGetValue(signature.Member, out var own))
                    {
                        return Result<CompiledEmber>.Fail(Fault($"\"{signature.Member}\" is not an event of this Ember, and no component is named by it: a handler listens to one or the other.", Source.Of(decl.At), "an event of this Ember, or Component.event", signature.Member));
                    }

                    if (own.Parameters.Count != (signature.Parameter is null ? 0 : 1))
                    {
                        return Result<CompiledEmber>.Fail(Fault($"The event {signature.Member} takes {own.Parameters.Count} parameter(s), and this handler names {(signature.Parameter is null ? "none" : "one")}.", Source.Of(decl.At), $"{own.Parameters.Count} parameter(s)", signature.Parameter is null ? "none" : "one"));
                    }

                    if (signature.Parameter is { } parameter)
                    {
                        parameter.Type = own.Parameters[0].Type;
                        parameter.BoundAt = Source.Of(decl.At);
                    }
                }

                _handlers.Add(signature);
            }

            foreach (var decl in ember.Tests)
            {
                _testLines[decl] = TestLines(decl);
            }

            // A provide is typed like a declared value, and its name is a context name.
            foreach (var decl in ember.Provides)
            {
                if (!EntitySchema.ContextNamePattern.IsMatch(decl.Name))
                {
                    return Result<CompiledEmber>.Fail(Fault($"A context name is dotted lowerCamel, such as outfit.accent, and \"{decl.Name}\" is not.", Source.Of(decl.At), "a dotted lowerCamel name", decl.Name));
                }

                if (!TypeCatalog.TryParse(decl.Type, out var type) || type.Kind == FieldKind.Raw)
                {
                    return Result<CompiledEmber>.Fail(Fault($"{decl.Name} is provided as \"{decl.Type}\", which is not a type a context value can carry: it has no type of its own to travel with.", Source.Of(decl.At), "a type of the catalogue", decl.Type));
                }

                if (!_provides.TryAdd(decl.Name, (decl, type)))
                {
                    return Result<CompiledEmber>.Fail(Fault($"{decl.Name} is provided twice in this Ember.", Source.Of(decl.At), "a name provided once", decl.Name));
                }
            }

            var result = Check(inferring: false);
            if (result.IsError)
            {
                // A parameter with no written type takes the type of its first use. The passes repeat while
                // each finds more types than the last; the one after them reports what still does not fit.
                var before = BoundCount();
                for (var pass = 0; pass < MaxInferencePasses; pass++)
                {
                    Check(inferring: true);
                    var after = BoundCount();
                    if (after == before)
                    {
                        break;
                    }

                    before = after;
                }

                result = Check(inferring: false);
                if (result.IsError)
                {
                    return Result<CompiledEmber>.Fail(result.Error!);
                }
            }

            // A use is typed by the place it is written. One that nothing shows has no type to read at.
            var open = _uses.Values.FirstOrDefault(static u => u.Type is null);
            if (open is not null)
            {
                return Result<CompiledEmber>.Fail(Fault($"Nothing shows the type of \"{open.Name}\": a use takes the type of the place it is written. Give it one, as var accent: Colour := use {open.Name}.", open.At, "a place with a type", $"use {open.Name}"));
            }

            // What the Ember provides for itself it must read at the type it provides it.
            foreach (var use in _uses.Values)
            {
                if (_provides.TryGetValue(use.Name, out var own) && !TypeCatalog.Widens(own.Type, use.Type!))
                {
                    return Result<CompiledEmber>.Fail(Fault($"\"{use.Name}\" is provided as a {TypeCatalog.NameOf(own.Type)} here and read as a {TypeCatalog.NameOf(use.Type!)} at line {use.BoundAt?.Line}.", Source.Of(own.Decl.At), TypeCatalog.NameOf(own.Type), TypeCatalog.NameOf(use.Type!)));
                }
            }

            var bodies = result.Value;
            var schema = EmberSchema.Build(ember, _types, _constants, status.FieldId);
            var valid = SchemaRules.Validate(schema);
            if (valid.IsError)
            {
                return Result<CompiledEmber>.Fail(valid.Error!);
            }

            return new CompiledEmber
            {
                Source = ember,
                Schema = schema,
                Variables = _variables,
                Constants = _constants,
                FieldIds = _fieldIds,
                Initialisers = bodies.Initialisers,
                Signals = bodies.Signals,
                Outputs = bodies.Outputs,
                Provides = bodies.Provides,
                Delays = bodies.Delays,
                Uses = _uses.Values.OrderBy(static u => u.Index).ToArray(),
                Drives = bodies.Drives,
                Functions = bodies.Functions,
                Handlers = bodies.Handlers,
                Tests = bodies.Tests,
                Events = _events,
                Status = status,
                Hash = _hash,
            };
        }

        private void Add(Variable variable)
        {
            _variables.Add(variable);
            _byName[variable.Name] = variable;
        }

        private int BoundCount() =>
            _functions.Values.Sum(static f => f.Parameters.Count(static p => p.Type is not null))
            + _handlers.Sum(static h => h.Parameter?.Type is not null ? 1 : 0)
            + _fixtures.Values.Sum(static f => f.Values.Count(static l => l.Type is not null))
            + _uses.Values.Count(static u => u.Type is not null);

        /// <summary>
        /// The Ember's use of a context value by that name, declared on first use at the next slot of
        /// its frame. A use's name is a context name.
        /// </summary>
        private Result<ContextUse> Use(string name, SourceSpan at)
        {
            if (_uses.TryGetValue(name, out var known))
            {
                return known;
            }

            if (!EntitySchema.ContextNamePattern.IsMatch(name))
            {
                return Result<ContextUse>.Fail(Fault($"A context name is dotted lowerCamel, such as outfit.accent, and \"{name}\" is not.", at, "a dotted lowerCamel name", name));
            }

            var use = new ContextUse(name, at, _variables.Count + _uses.Count);
            _uses[name] = use;
            return use;
        }

        /// <summary>
        /// Marks every function that writes or emits, counting the functions it calls: a function is
        /// impure when its body has an effect or calls one that is. The marking repeats until nothing
        /// changes, so a cycle of calls is followed all the way round.
        /// </summary>
        private void FindImpureFunctions()
        {
            var impure = new HashSet<string>(StringComparer.Ordinal);
            bool Grew()
            {
                var before = impure.Count;
                foreach (var (name, body) in _functionBodies)
                {
                    if (!impure.Contains(name) && body.Any(statement => HasEffect(statement, impure)))
                    {
                        impure.Add(name);
                    }
                }

                return impure.Count != before;
            }

            while (Grew())
            {
            }

            foreach (var signature in _functions.Values)
            {
                signature.Pure = !impure.Contains(signature.Name);
            }
        }

        private bool HasEffect(Stmt statement, ISet<string> impure) => statement switch
        {
            WriteStmt => true,
            CallStmt { Call: CallExpr { Receiver: null } call } => _events.ContainsKey(call.Name) || impure.Contains(call.Name),
            IfStmt branch => HasEffect(branch.Then, impure) || (branch.Else is not null && HasEffect(branch.Else, impure)),
            BlockStmt block => block.Body.Any(s => HasEffect(s, impure)),
            WhileStmt loop => loop.Body.Body.Any(s => HasEffect(s, impure)),
            TryStmt guard => guard.Body.Body.Any(s => HasEffect(s, impure)) || guard.Recover.Body.Any(s => HasEffect(s, impure)),
            _ => false,
        };

        /// <summary>
        /// Where each line of a test sits in the source. The structure parser keeps a test's lines
        /// without the blank ones, so each is found again in the body it came from, in order.
        /// </summary>
        private static IReadOnlyList<Span> TestLines(TestDecl decl)
        {
            var origin = decl.Origin ?? new BodySource(decl.At.Line, 1, string.Empty);
            var lines = origin.Text.Split('\n');
            var positions = new List<Span>(decl.Lines.Count);
            var next = 0;
            foreach (var kept in decl.Lines)
            {
                while (next < lines.Length && lines[next].Trim() != kept)
                {
                    next++;
                }

                if (next >= lines.Length)
                {
                    positions.Add(new Span(origin.FirstLine + next, 1));
                    continue;
                }

                var line = lines[next];
                var column = (next == 0 ? origin.FirstColumn - 1 : 0) + (line.Length - line.TrimStart().Length) + 1;
                positions.Add(new Span(origin.FirstLine + next, column));
                next++;
            }

            return positions;
        }

        private CheckScope Scope(bool inferring, bool expressionsOnly = false) => new(_taken, expressionsOnly)
        {
            Functions = _functions,
            Events = _events,
            Inferring = inferring,
        };

        private Result<Bodies> Check(bool inferring)
        {
            foreach (var function in _functions.Values)
            {
                function.Returns = TypeCatalog.Unknown;
            }

            var name = _ember.Name;
            var checker = new ExpressionChecker(_variables, Scope(inferring, expressionsOnly: true), context: Use);

            // Defaults. A param's is a constant; an input's or a state's may read params, inputs and states.
            var initialisers = new List<(string Name, TExpr Tree)>();
            foreach (var decl in _ember.Params.Concat(_ember.Inputs).Concat(_ember.States))
            {
                if (decl.Default is null)
                {
                    continue;
                }

                var expression = Parse(decl.Default, decl.TextAt!.Value);
                if (expression.IsError)
                {
                    return Result<Bodies>.Fail(expression.Error!);
                }

                var tree = checker.CheckAs(expression.Value, _types[decl.Name]);
                if (tree.IsError)
                {
                    return Result<Bodies>.Fail(tree.Error!);
                }

                var constant = ConstantOf(tree.Value);
                if (constant is not null)
                {
                    if (!inferring)
                    {
                        _constants[decl.Name] = constant;
                    }
                }
                else if (decl.Kind == PortKind.Param)
                {
                    return Result<Bodies>.Fail(Fault($"The default of a param is a constant, and {decl.Name}'s reads other values.", Source.Of(decl.At), "a constant", decl.Default));
                }
                else
                {
                    if (Reads.Direct(tree.Value).Any(static v => v.Kind is ValueKind.Signal or ValueKind.Output))
                    {
                        return Result<Bodies>.Fail(Fault($"The default of {decl.Name} reads a signal or an output, which has no value until the Ember runs.", Source.Of(decl.At), "a param, an input or a state", decl.Default));
                    }

                    initialisers.Add((decl.Name, tree.Value));
                }
            }

            var signals = new List<CompiledSignal>();
            var lines = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var decl in _ember.Signals)
            {
                var expression = Parse(decl.Default!, decl.TextAt!.Value);
                var tree = expression.IsError ? Result<TExpr>.Fail(expression.Error!) : checker.CheckAs(expression.Value, _types[decl.Name]);
                if (tree.IsError)
                {
                    return Result<Bodies>.Fail(tree.Error!);
                }

                lines[decl.Name] = decl.TextAt!.Value.Line;
                signals.Add(new CompiledSignal(decl.Name, _types[decl.Name], _byName[decl.Name], ChunkCompiler.Compile(tree.Value, $"{name}.{decl.Name}"), Reads.Distinct(tree.Value)));
            }

            var outputs = new List<CompiledOutput>();
            foreach (var decl in _ember.Outputs.Where(static d => d.Default is not null))
            {
                var expression = Parse(decl.Default!, decl.TextAt!.Value);
                var tree = expression.IsError ? Result<TExpr>.Fail(expression.Error!) : checker.CheckAs(expression.Value, _types[decl.Name]);
                if (tree.IsError)
                {
                    return Result<Bodies>.Fail(tree.Error!);
                }

                lines[decl.Name] = decl.TextAt!.Value.Line;
                outputs.Add(new CompiledOutput(decl.Name, _fieldIds[decl.Name], _types[decl.Name], ChunkCompiler.Compile(tree.Value, $"{name}.{decl.Name}"), Reads.Distinct(tree.Value)));
            }

            // A provide is derived like an output: it may read what an output may, and posts to the Ember's entity when it changes.
            var provides = new List<CompiledProvide>();
            foreach (var (declared, (decl, type)) in _provides)
            {
                var expression = Parse(decl.Default!, decl.TextAt!.Value);
                var tree = expression.IsError ? Result<TExpr>.Fail(expression.Error!) : checker.CheckAs(expression.Value, type);
                if (tree.IsError)
                {
                    return Result<Bodies>.Fail(tree.Error!);
                }

                provides.Add(new CompiledProvide(declared, type, ChunkCompiler.Compile(tree.Value, $"{name}.provide {declared}"), Reads.Distinct(tree.Value), Source.Of(decl.At)));
            }

            // A signal cycle with no delay primitive on it never settles, so it is refused here, naming the line of each.
            var cycle = FindCycle(signals.Select(s => (s.Name, s.Reads, lines[s.Name])).Concat(outputs.Select(o => (o.Name, o.Reads, lines[o.Name]))));
            if (cycle is not null)
            {
                return Result<Bodies>.Fail(new HearthError(ErrorCode.CycleDetected,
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
            foreach (var (what, tree) in initialisers)
            {
                if (Reads.Of(tree).Any(static r => r.Delay is not null))
                {
                    return Result<Bodies>.Fail(Fault($"The default of {what} uses a delay primitive, which has no value until the Ember runs.", tree.At, "an expression without a delay primitive", "a delay primitive"));
                }

                compiledInitialisers.Add(new CompiledInitialiser(what, _byName[what], ChunkCompiler.Compile(tree, $"{name}.{what} initial"), Reads.Distinct(tree)));
            }

            var drives = new List<CompiledDrive>();
            foreach (var decl in _ember.Drives)
            {
                var expression = Parse(decl.Expression, decl.ExpressionAt);
                if (expression.IsError)
                {
                    return Result<Bodies>.Fail(expression.Error!);
                }

                var tree = checker.Check(expression.Value);
                if (tree.IsError)
                {
                    return Result<Bodies>.Fail(tree.Error!);
                }

                var parts = decl.Target.Split('.');
                drives.Add(new CompiledDrive(parts[0], parts[1], ChunkCompiler.Compile(tree.Value, $"{name}.drive {decl.Target}"), Reads.Distinct(tree.Value), tree.Value.Type, Source.Of(decl.ExpressionAt)));
            }

            var functions = new List<CompiledFunction>();
            foreach (var signature in _functions.Values)
            {
                var scope = Scope(inferring);
                foreach (var parameter in signature.Parameters)
                {
                    scope.AddParameter(parameter);
                }

                var statements = new StatementChecker(_variables, scope, new ExpressionChecker(_variables, scope, context: Use), signature).Check(_functionBodies[signature.Name]);
                if (statements.IsError)
                {
                    return Result<Bodies>.Fail(statements.Error!);
                }

                if (!inferring && signature.Returns == TypeCatalog.Unknown)
                {
                    signature.Returns = TypeCatalog.Nothing;
                }

                functions.Add(new CompiledFunction(signature, ChunkCompiler.Compile(statements.Value, $"{name}.{signature.Name}", scope.Count, signature.At), scope.Count, signature.At));
            }

            var handlers = new List<CompiledHandler>();
            foreach (var (decl, signature) in _ember.Handlers.Zip(_handlers))
            {
                var scope = Scope(inferring);
                if (signature.Parameter is { } parameter)
                {
                    scope.AddParameter(parameter);
                }

                Chunk? guard = null;
                if (decl.Guard is not null)
                {
                    var expression = Parse(decl.Guard, decl.GuardAt!.Value);
                    if (expression.IsError)
                    {
                        return Result<Bodies>.Fail(expression.Error!);
                    }

                    // A guard is an expression of the handler's parameters: it may call only a pure function.
                    scope.ExpressionsOnly = true;
                    var checkedGuard = new ExpressionChecker(_variables, scope, context: Use).Check(expression.Value);
                    scope.ExpressionsOnly = false;
                    if (checkedGuard.IsError)
                    {
                        return Result<Bodies>.Fail(checkedGuard.Error!);
                    }

                    if (checkedGuard.Value.Type != FieldType.Bool && !(inferring && checkedGuard.Value.Type == TypeCatalog.Unknown))
                    {
                        return Result<Bodies>.Fail(Fault($"A guard is a Bool, and this is a {TypeCatalog.NameOf(checkedGuard.Value.Type)}.", Source.Of(decl.GuardAt.Value), "a Bool", TypeCatalog.NameOf(checkedGuard.Value.Type)));
                    }

                    guard = ChunkCompiler.Compile(checkedGuard.Value, $"{name}.on {decl.Source} when", signature.Parameter is null ? 0 : 1);
                }

                var body = Statements(decl.Origin!);
                if (body.IsError)
                {
                    return Result<Bodies>.Fail(body.Error!);
                }

                var statements = new StatementChecker(_variables, scope, new ExpressionChecker(_variables, scope, context: Use), null).Check(body.Value);
                if (statements.IsError)
                {
                    return Result<Bodies>.Fail(statements.Error!);
                }

                // The parameter of a sibling's event shows its type in the body. One the body never shows stays open until the Ember attaches.
                handlers.Add(new CompiledHandler(signature, guard, ChunkCompiler.Compile(statements.Value, $"{name}.on {decl.Source}", scope.Count, signature.At), scope.Count, signature.At));
            }

            var tests = new List<CompiledTest>();
            foreach (var decl in _ember.Tests)
            {
                var test = Test(decl, inferring);
                if (test.IsError)
                {
                    return Result<Bodies>.Fail(test.Error!);
                }

                tests.Add(test.Value);
            }

            return new Bodies(compiledInitialisers, signals, outputs, provides, delays, drives, functions, handlers, tests);
        }

        private Result<CompiledTest> Test(TestDecl decl, bool inferring)
        {
            if (!_fixtures.TryGetValue(decl.Name, out var fixtures))
            {
                fixtures = _fixtures[decl.Name] = [];
            }

            var scope = Scope(inferring, expressionsOnly: true);
            var checker = new ExpressionChecker(_variables, scope, context: Use);
            var raw = new List<RawStep>();
            var positions = _testLines[decl];
            for (var i = 0; i < decl.Lines.Count; i++)
            {
                var at = Source.Of(positions[i]);
                var parsed = Step(decl.Lines[i], positions[i]);
                if (parsed.IsError)
                {
                    return Result<CompiledTest>.Fail(parsed.Error!);
                }

                Result<TExpr> Argument(Expr argument, FieldType? hint) => hint is { } type ? checker.CheckAs(argument, type) : checker.Check(argument);

                // A bare name that is no value of the Ember is a fixture of the test. It is declared before the step is checked, so its type is found by use.
                Result? Declared(IReadOnlyList<Expr> expressions)
                {
                    foreach (var expr in expressions)
                    {
                        var declared = DeclareFixtures(expr, scope);
                        if (declared is { } fault)
                        {
                            return Result.Fail(fault);
                        }
                    }

                    return null;
                }

                switch (parsed.Value)
                {
                    case GivenStep given:
                    {
                        if (Declared(given.Values.Select(static v => v.Value).ToArray()) is { } notDeclared)
                        {
                            return Result<CompiledTest>.Fail(notDeclared.Error!);
                        }

                        var settings = new List<(Variable Variable, TExpr Value)>();
                        var provided = new List<(string Name, TExpr Value)>();
                        foreach (var (target, expr) in given.Values)
                        {
                            // A dotted name is a context value the test provides on the Ember's entity, as an ancestor would. The Ember reads it at the type it uses it.
                            if (target.Contains('.', StringComparison.Ordinal))
                            {
                                if (!_uses.TryGetValue(target, out var use))
                                {
                                    return Result<CompiledTest>.Fail(Fault($"{target} is provided here, and nothing in this Ember reads it: a test provides what a use reads.", Source.Of(expr.At), "a name this Ember uses", target));
                                }

                                if (use.Type is { } readAs)
                                {
                                    var read = checker.CheckAs(expr, readAs);
                                    if (read.IsError)
                                    {
                                        return Result<CompiledTest>.Fail(read.Error!);
                                    }

                                    provided.Add((target, read.Value));
                                }

                                continue;
                            }

                            if (!_byName.TryGetValue(target, out var variable))
                            {
                                return Result<CompiledTest>.Fail(Fault($"\"{target}\" is not declared in this Ember.", Source.Of(expr.At), "a param, an input or a state", target));
                            }

                            var what = variable.Kind switch
                            {
                                ValueKind.Signal => "a signal, which is derived",
                                ValueKind.Output => variable.Name == StatusName ? "the status, which the Ember writes" : "an output, which the Ember writes",
                                _ => string.Empty,
                            };
                            if (what.Length > 0)
                            {
                                return Result<CompiledTest>.Fail(Fault($"{target} is {what}. A test sets a param, an input or a state.", Source.Of(expr.At), "a param, an input or a state", target));
                            }

                            var value = checker.CheckAs(expr, variable.Type);
                            if (value.IsError)
                            {
                                return Result<CompiledTest>.Fail(value.Error!);
                            }

                            settings.Add((variable, value.Value));
                        }

                        raw.Add(new RawGiven(settings, provided, at));
                        break;
                    }

                    case WhenStep { Call: CallExpr call }:
                    {
                        var callAt = Source.Of(call.At);
                        var arguments = new List<TExpr>();

                        // `Type.event(args)` fires a sibling's event: the receiver is the sibling's short name.
                        var raised = (call.Receiver as NameExpr)?.Name is { } source && char.IsUpper(source[0]) ? source : null;
                        if (call.Receiver is not null && raised is null)
                        {
                            return Result<CompiledTest>.Fail(Fault($"{Syntax.Print(call)} is a call on a value. A when fires an event, calls a function or advances time.", callAt, "an event or a function", Syntax.Print(call)));
                        }

                        if (Declared(call.Args) is { } notDeclared)
                        {
                            return Result<CompiledTest>.Fail(notDeclared.Error!);
                        }

                        if (raised is null && call.Name == "advance")
                        {
                            if (call.Args.Count != 1 || TicksOf(call.Args[0]) is not { } ticks)
                            {
                                return Result<CompiledTest>.Fail(Fault("advance takes a duration literal, such as advance(0.6 s).", callAt, "a Duration literal", Syntax.Print(call)));
                            }

                            raw.Add(new RawAdvance(ticks, callAt));
                            break;
                        }

                        if (raised is null && _functions.TryGetValue(call.Name, out var function))
                        {
                            if (call.Args.Count != function.Parameters.Count)
                            {
                                return Result<CompiledTest>.Fail(Fault($"The function {call.Name} takes {function.Parameters.Count} argument(s), not {call.Args.Count}.", callAt, $"{function.Parameters.Count} argument(s)", call.Args.Count.ToString()));
                            }

                            for (var a = 0; a < call.Args.Count; a++)
                            {
                                var argument = Argument(call.Args[a], function.Parameters[a].Type);
                                if (argument.IsError)
                                {
                                    return Result<CompiledTest>.Fail(argument.Error!);
                                }

                                arguments.Add(argument.Value);
                            }

                            raw.Add(new RawCall(function.Index, arguments, callAt));
                            break;
                        }

                        // An event: a sibling's by `Type.event`, or one of the Ember's own by name. Its arguments show their types through the handlers that listen.
                        var type = raised;
                        var member = call.Name;
                        var listeners = _handlers.Where(h => h.Type == type && h.Member == member).ToArray();
                        if (listeners.Length == 0)
                        {
                            return Result<CompiledTest>.Fail(Fault($"\"{call.Name}\" is fired here, and no handler of this Ember listens to it, so the test cannot know what its arguments are.", callAt, "an event a handler of this Ember listens to", call.Name));
                        }

                        var hints = type is null && _events.TryGetValue(member, out var own)
                            ? own.Parameters.Select(static p => (FieldType?)p.Type).ToArray()
                            : listeners.Select(h => h.Parameter?.Type).ToArray();
                        for (var a = 0; a < call.Args.Count; a++)
                        {
                            var argument = Argument(call.Args[a], a < hints.Length ? hints[a] : null);
                            if (argument.IsError)
                            {
                                return Result<CompiledTest>.Fail(argument.Error!);
                            }

                            arguments.Add(argument.Value);
                        }

                        raw.Add(new RawFire(type, member, arguments, callAt));
                        break;
                    }

                    case ExpectStep expect:
                    {
                        var conditions = new List<TExpr>();
                        var emissions = new List<(string Event, IReadOnlyList<TExpr> Arguments)>();
                        if (Declared(expect.Values.SelectMany(static e => e is CallExpr { Receiver: null } c ? c.Args : [e]).ToArray()) is { } notDeclared)
                        {
                            return Result<CompiledTest>.Fail(notDeclared.Error!);
                        }

                        foreach (var expr in expect.Values)
                        {
                            if (expr is CallExpr { Receiver: null, Name: var emitted } call && _events.TryGetValue(emitted, out var own))
                            {
                                if (call.Args.Count != own.Parameters.Count)
                                {
                                    return Result<CompiledTest>.Fail(Fault($"The event {emitted} takes {own.Parameters.Count} parameter(s), not {call.Args.Count}.", Source.Of(call.At), $"{own.Parameters.Count} parameter(s)", call.Args.Count.ToString()));
                                }

                                var arguments = new List<TExpr>();
                                for (var a = 0; a < call.Args.Count; a++)
                                {
                                    var argument = checker.CheckAs(call.Args[a], own.Parameters[a].Type);
                                    if (argument.IsError)
                                    {
                                        return Result<CompiledTest>.Fail(argument.Error!);
                                    }

                                    arguments.Add(argument.Value);
                                }

                                emissions.Add((emitted, arguments));
                                continue;
                            }

                            var condition = checker.Check(expr);
                            if (condition.IsError)
                            {
                                return Result<CompiledTest>.Fail(condition.Error!);
                            }

                            if (condition.Value.Type != FieldType.Bool && !(inferring && condition.Value.Type == TypeCatalog.Unknown))
                            {
                                return Result<CompiledTest>.Fail(Fault($"An expect holds a Bool, and this is a {TypeCatalog.NameOf(condition.Value.Type)}.", Source.Of(expr.At), "a Bool", TypeCatalog.NameOf(condition.Value.Type)));
                            }

                            conditions.Add(condition.Value);
                        }

                        raw.Add(new RawExpect(conditions, emissions, at));
                        break;
                    }

                    default:
                        return Result<CompiledTest>.Fail(Fault($"A {parsed.Value.GetType().Name} is not a test step.", at, "given, when or expect", parsed.Value.GetType().Name));
                }
            }

            var locals = scope.Locals.Values.OrderBy(static l => l.Index).ToArray();
            foreach (var local in locals)
            {
                if (local.Type is null)
                {
                    if (!inferring)
                    {
                        return Result<CompiledTest>.Fail(Fault($"The type of the fixture \"{local.Name}\" cannot be inferred: nothing in the test shows what it is.", Source.Of(decl.At), "a typed fixture", local.Name));
                    }

                    continue;
                }

                if (!local.Type.IsResidentRef && !inferring)
                {
                    return Result<CompiledTest>.Fail(Fault($"A fixture is a resident, and \"{local.Name}\" is a {TypeCatalog.NameOf(local.Type)}.", Source.Of(decl.At), "a resident", TypeCatalog.NameOf(local.Type)));
                }
            }

            // The fixtures are the locals every expression of the test reads, so each chunk is compiled once their count is known.
            CompiledExpression Expression(TExpr tree) => new(ChunkCompiler.Compile(tree, $"{_ember.Name}.test \"{decl.Name}\"", locals.Length), Reads.Distinct(tree));

            var steps = raw.Select(step => (TStep)(step switch
            {
                RawGiven g => new TGiven(g.Settings.Select(s => (s.Variable, Expression(s.Value))).ToArray(), g.Provides.Select(p => (p.Name, Expression(p.Value))).ToArray(), g.At),
                RawFire f => new TFire(f.Type, f.Event, f.Arguments.Select(Expression).ToArray(), f.At),
                RawCall c => new TCallStep(c.Function, c.Arguments.Select(Expression).ToArray(), c.At),
                RawAdvance advance => new TAdvance(advance.Ticks, advance.At),
                _ => new TExpect(((RawExpect)step).Conditions.Select(Expression).ToArray(), ((RawExpect)step).Emissions.Select(e => new ExpectedEmission(e.Event, e.Arguments.Select(Expression).ToArray())).ToArray(), step.At),
            })).ToArray();
            return new CompiledTest(decl.Name, steps, locals, Source.Of(decl.At));
        }

        /// <summary>
        /// Declares each bare name under an expression that is neither a value of the Ember nor a
        /// local of the test yet as a fixture. A capitalised name names something outside the Ember
        /// and is left alone.
        /// </summary>
        private HearthError? DeclareFixtures(Expr expr, CheckScope scope)
        {
            switch (expr)
            {
                case NameExpr { Name: var name } bare when !char.IsUpper(name[0]) && !_byName.ContainsKey(name) && scope.Local(name) is null:
                    var declared = scope.Declare(name, null, Source.Of(bare.At));
                    return declared.IsError ? declared.Error : null;
                case MemberExpr member:
                    return DeclareFixtures(member.Target, scope);
                case CallExpr call:
                    var fault = call.Receiver is null ? null : DeclareFixtures(call.Receiver, scope);
                    return fault ?? call.Args.Select(argument => DeclareFixtures(argument, scope)).FirstOrDefault(static f => f is not null);
                case UnaryExpr unary:
                    return DeclareFixtures(unary.Operand, scope);
                case BinaryExpr binary:
                    return DeclareFixtures(binary.Left, scope) ?? DeclareFixtures(binary.Right, scope);
                case ConditionalExpr conditional:
                    return DeclareFixtures(conditional.Condition, scope) ?? DeclareFixtures(conditional.Then, scope) ?? DeclareFixtures(conditional.Else, scope);
                default:
                    return null;
            }
        }

        /// <summary>One line of a test, parsed once however many passes read it.</summary>
        private Result<TestStep> Step(string text, Span at)
        {
            var key = (text, at.Line, at.Column);
            if (_parsedSteps.TryGetValue(key, out var known))
            {
                return known;
            }

            var parsed = Syntax.ParseTestStep(text, at);
            var result = parsed.IsOk ? Result<TestStep>.Ok(parsed.Value) : Result<TestStep>.Fail(ToKernel(parsed.Error!));
            _parsedSteps[key] = result;
            return result;
        }

        private static int? TicksOf(Expr duration) => duration is NumberExpr { Unit: "s" or "ms" } number
            ? (int)Math.Round(number.Value * (number.Unit == "ms" ? 0.001 : 1.0) * TickLoop.TicksPerSecond)
            : null;

        private Result<Expr> Parse(string text, Span at)
        {
            var key = $"{at.Line}:{at.Column}:{text}";
            if (_parsedExpressions.TryGetValue(key, out var known))
            {
                return known;
            }

            var parsed = Syntax.ParseExpression(text, at);
            var result = parsed.IsOk ? Result<Expr>.Ok(parsed.Value) : Result<Expr>.Fail(ToKernel(parsed.Error!));
            _parsedExpressions[key] = result;
            return result;
        }

        private Result<IReadOnlyList<Stmt>> Statements(BodySource source)
        {
            if (_parsedBodies.TryGetValue(source, out var known))
            {
                return known;
            }

            var parsed = Syntax.ParseStatements(source);
            Result<IReadOnlyList<Stmt>> result = parsed.IsError
                ? Result<IReadOnlyList<Stmt>>.Fail(ToKernel(parsed.Error!))
                : Result<IReadOnlyList<Stmt>>.Ok(parsed.Value is BlockStmt block ? block.Body : [parsed.Value]);
            _parsedBodies[source] = result;
            return result;
        }

        /// <summary>The value of a tree that is a constant, including an Int written where a Float is declared.</summary>
        private static Value? ConstantOf(TExpr tree) => tree switch
        {
            TConst constant => constant.Value,
            TConvert { Operand: TConst inner, Type: var to } when inner.Value is IntValue integer && to.Kind == FieldKind.Float => new FloatValue(integer.Item),
            _ => null,
        };
    }
}
