using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;
using Hearth.Kernel.Vm;

namespace Hearth.Kernel.Embers;

/// <summary>A test that failed: the test's name, the line of its failing step, and what was found.</summary>
public sealed record TestFailure(string Test, int Line, string Message, IReadOnlyDictionary<string, string> Details)
{
    public override string ToString() => $"{Test} (line {Line}): {Message}";
}

/// <summary>What running one Ember's tests found.</summary>
public sealed record TestReport(string Ember, int Run, IReadOnlyList<TestFailure> Failures)
{
    public int Passed => Run - Failures.Count;

    public bool PassedAll => Failures.Count == 0;

    public override string ToString() => $"{Ember}: {Passed} of {Run} test(s) passed";
}

/// <summary>
/// Runs the tests of a compiled Ember, each in a world of its own. A fixture becomes a resident of
/// that world; a sibling component an event is fired on is stood in for by a component with that
/// event, so the handlers bind. Every when step runs the tick loop once, so a handler's writes have
/// landed by the next expect. A test stops at its first failing step.
/// </summary>
public static class EmberTestRunner
{
    public static TestReport Run(CompiledEmber program)
    {
        var failed = new HashSet<string>(StringComparer.Ordinal);
        var failures = new List<TestFailure>();
        foreach (var test in program.Tests)
        {
            var found = One(program, test);
            if (found.Count > 0)
            {
                failures.AddRange(found);
                failed.Add(test.Name);
            }
        }

        return new TestReport(program.Source.Name, program.Tests.Count, failures);
    }

    private static IReadOnlyList<TestFailure> One(CompiledEmber program, CompiledTest test)
    {
        var failures = new List<TestFailure>();
        TestFailure Fail(int line, string message, string expected, string found) =>
            new(test.Name, line, message, new Dictionary<string, string> { ["expected"] = expected, ["found"] = found });

        TestFailure Fault(int line, HearthError error) => new(test.Name, line, error.Message, error.Details);

        var world = World.Create();
        var maker = Resident.Human("Maker", Role.Maker);
        world.Join(maker);
        var loop = new TickLoop(world, new ReactiveGraph());
        var runtime = new EmberRuntime(loop);
        var subject = world.Commit(new AddEntity(world.Root, Name: program.Source.Name), maker.Id, LayerId.Session);
        if (subject.IsError)
        {
            failures.Add(Fault(test.At.Line, subject.Error!));
            return failures;
        }

        var entity = subject.Value.CreatedEntities[0];

        // A sibling an event is fired on is stood in for before the Ember attaches, so its handlers bind to the stand-in.
        var standIns = new Dictionary<string, (Schema Schema, ElementId Component)>(StringComparer.Ordinal);
        foreach (var fire in test.Steps.OfType<TFire>().Where(static f => f.Type is not null).GroupBy(static f => f.Type).OrderBy(static g => g.Key, StringComparer.Ordinal))
        {
            var events = new List<PortDef>();
            foreach (var eventName in fire.Select(static f => f.Event).Distinct(StringComparer.Ordinal))
            {
                var listener = program.Handlers.FirstOrDefault(h => h.Signature.Type == fire.Key && h.Signature.Member == eventName);
                var parameter = listener?.Signature.Parameter;
                events.Add(new PortDef
                {
                    Id = 1 + events.Count,
                    Name = eventName,
                    Params = parameter is null ? new Dictionary<string, string>() : new Dictionary<string, string> { [parameter.Name] = parameter.Type!.ToCanonicalString() },
                });
            }

            var stub = new Schema
            {
                Name = $"{program.Source.Pack}.{fire.Key}",
                Major = 1,
                Minor = 0,
                Description = $"A stand-in for the component {fire.Key}, which a test of {program.Source.Name} fires events on.",
                Fields = [],
                Events = events,
            };
            var registered = world.Schemas.Register(stub);
            var added = registered.IsError ? Result<CommitReceipt>.Fail(registered.Error!) : world.Commit(new AddComponent(entity, stub.Name, stub.Major), maker.Id, LayerId.Session);
            if (added.IsError)
            {
                failures.Add(Fault(test.At.Line, added.Error!));
                return failures;
            }

            standIns[fire.Key!] = (stub, added.Value.CreatedComponents[0]);
        }

        var fixtures = new Dictionary<string, Resident>(StringComparer.Ordinal);
        var slots = new Slot[test.Fixtures.Count];
        for (var i = 0; i < test.Fixtures.Count; i++)
        {
            var fixture = test.Fixtures[i];
            var resident = Resident.Human(char.ToUpperInvariant(fixture.Name[0]) + fixture.Name[1..], Role.Visitor);
            world.Join(resident);
            fixtures[fixture.Name] = resident;
            slots[fixture.Index] = Slot.Of(resident.Id.Id);
        }

        var attached = runtime.Attach(program, entity, ResidentId.System);
        if (attached.IsError)
        {
            failures.Add(Fault(test.At.Line, attached.Error!));
            return failures;
        }

        var instance = attached.Value;
        instance.Recording = true;
        foreach (var step in test.Steps)
        {
            // Evaluates one expression of the step; a fault fails the step at the expression's line.
            Result<Slot> Eval(CompiledExpression expression, out int line)
            {
                line = expression.Chunk.Spans[0].Line;
                return instance.Run(expression.Chunk, expression.Reads, slots.AsSpan());
            }

            Slot[] Arguments(IReadOnlyList<CompiledExpression> expressions)
            {
                var values = new Slot[expressions.Count];
                for (var i = 0; i < expressions.Count; i++)
                {
                    var value = Eval(expressions[i], out var line);
                    if (value.IsError)
                    {
                        failures.Add(Fault(line, value.Error!));
                        values[i] = Slot.None;
                    }
                    else
                    {
                        values[i] = value.Value;
                    }
                }

                return values;
            }

            if (failures.Count > 0)
            {
                break;
            }

            switch (step)
            {
                case TGiven given:
                    foreach (var (variable, expression) in given.Settings)
                    {
                        var value = Eval(expression, out var line);
                        if (value.IsError)
                        {
                            failures.Add(Fault(line, value.Error!));
                            break;
                        }

                        var set = world.Commit(new SetField(instance.Component, variable.FieldId, value.Value.ToValue()), ResidentId.System, LayerId.Session);
                        if (set.IsError)
                        {
                            failures.Add(Fault(line, set.Error!));
                            break;
                        }
                    }

                    // A dotted name is a context value the test provides on the Ember's entity, as an ancestor would. The bindings settle at once, so the next step runs against them.
                    if (failures.Count == 0)
                    {
                        foreach (var (name, expression) in given.Provides)
                        {
                            var value = Eval(expression, out var line);
                            if (value.IsError)
                            {
                                failures.Add(Fault(line, value.Error!));
                                break;
                            }

                            var provided = world.Commit(new ProvideContext(instance.Entity, name, value.Value.ToValue()), ResidentId.System, LayerId.Session);
                            if (provided.IsError)
                            {
                                failures.Add(Fault(line, provided.Error!));
                                break;
                            }
                        }
                    }

                    runtime.SettleContext();
                    break;

                case TFire fire:
                {
                    var args = Arguments(fire.Arguments);
                    if (failures.Count > 0)
                    {
                        break;
                    }

                    instance.ClearEmitted();
                    runtime.Raise(fire.Type is null ? instance.Component : standIns[fire.Type!].Component, fire.Event, args);
                    loop.Step();
                    break;
                }

                case TCallStep call:
                {
                    var args = Arguments(call.Arguments);
                    if (failures.Count > 0)
                    {
                        break;
                    }

                    instance.ClearEmitted();
                    instance.Call(program.Functions[call.Function], args);
                    loop.Step();
                    break;
                }

                case TAdvance advance:
                    instance.ClearEmitted();
                    foreach (var _ in loop.Run(advance.Ticks))
                    {
                    }

                    break;

                case TExpect expect:
                {
                    var conditions = Arguments(expect.Conditions);
                    var wanted = expect.Emissions.Select(e => (e.Event, Arguments: Arguments(e.Arguments))).ToArray();
                    if (failures.Count > 0)
                    {
                        break;
                    }

                    for (var i = 0; i < expect.Conditions.Count; i++)
                    {
                        var found = conditions[i].Kind == SlotKind.Bool ? conditions[i].ToString() : $"a {conditions[i].Kind}";
                        if (conditions[i].Kind != SlotKind.Bool || !conditions[i].AsBool)
                        {
                            failures.Add(Fail(expect.Conditions[i].Chunk.Spans[0].Line, $"The expression does not hold: {found}.", "true", found));
                        }
                    }

                    foreach (var (name, carried) in wanted)
                    {
                        var port = program.Events[name].Port;
                        if (instance.Emitted.Any(e => e.Port == port && e.Arguments.AsSpan().SequenceEqual(carried)))
                        {
                            continue;
                        }

                        var shown = instance.Emitted.Select(e => $"{program.Schema.Events[e.Port].Name}({string.Join(", ", e.Arguments.Select(static a => a.ToString()))})").ToArray();
                        var expected = $"{name}({string.Join(", ", carried.Select(static a => a.ToString()))})";
                        failures.Add(Fail(expect.At.Line, $"{program.Source.Name} did not emit {expected} since the last when.", expected, shown.Length == 0 ? "nothing emitted" : string.Join("; ", shown)));
                    }

                    break;
                }
            }

            if (failures.Count > 0)
            {
                break;
            }
        }

        return failures;
    }
}
