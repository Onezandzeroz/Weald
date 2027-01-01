using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Embers;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Model;
using Hearth.Kernel.Reactive;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// Keeps a world's instances true to their Prototypes. An instance whose definition changed, or whose Prototype
/// changed under it, is recomputed in the tick's intake phase: the body it should have is worked out from the
/// Prototype, or from the snapshot a pinned instance keeps, with its overrides applied, and only what differs is
/// written, as the system. A field the instance's own logic has moved is left alone unless an override sets it.
/// </summary>
public sealed class PrototypeRuntime
{
    /// <summary>How many passes one settle may take. A pass can place a nested instance, which the next pass materialises.</summary>
    public const int SettleCap = 16;

    private static readonly HashSet<int> TreeFields = [EntitySchema.ParentField, EntitySchema.ChildrenField, EntitySchema.ComponentsField, EntitySchema.BodyPathField, EntitySchema.InstanceOfField];

    private readonly World _world;

    private readonly EmberRuntime? _embers;

    private readonly HashSet<ElementId> _instances = [];

    private readonly HashSet<ElementId> _prototypes = [];

    /// <summary>What the last recompute gave each materialised field: the base of the three-way rule.</summary>
    private readonly Dictionary<(ElementId Element, int Field), Value> _given = [];

    private readonly HashSet<(ElementId, string)> _reported = [];

    private readonly List<Change> _changes = [];

    private readonly List<ElementId> _retiring = [];

    private readonly List<(ElementId Entity, ElementId Component)> _adopt = [];

    /// <summary>Elements whose children will stand in another order than the body says once this commit lands, with the order the body gives.</summary>
    private readonly List<(ElementId Holder, ElementId[] Wanted)> _orders = [];

    /// <summary>The copies of every element in the body being materialised, set for one recompute.</summary>
    private readonly HashSet<ElementId> _wanted = [];

    public PrototypeRuntime(TickLoop loop, EmberRuntime? embers = null)
    {
        _world = loop.World;
        _embers = embers;
        _world.Changed += Note;
        loop.AfterIntake += SettleAfterIntake;
    }

    public World World => _world;

    /// <summary>What a recompute could not do, told once for an instance: an override whose path has left its Prototype.</summary>
    public event Action<string>? Noted;

    /// <summary>How many instances the last settle took changes to bring up to date.</summary>
    public int LastSettled { get; private set; }

    private void SettleAfterIntake() => LastSettled = Settle();

    /// <summary>
    /// Recomputes every instance the world left out of date. The tick loop calls it after each intake, so an
    /// instance follows its Prototype in the tick it changed; a change made outside the loop is settled by the
    /// next tick, or by this. Returns how many instances it took changes to bring up to date.
    /// </summary>
    public int Settle()
    {
        var recomputed = 0;
        for (var pass = 0; ; pass++)
        {
            var work = Take();
            if (work.Count == 0)
            {
                return recomputed;
            }

            if (pass >= SettleCap)
            {
                _instances.Clear();
                _world.Commit(new Notice($"Instances were recomputed {pass} times over and some are still out of date. They wait for the next change."), ResidentId.System, LayerId.Session);
                return recomputed;
            }

            foreach (var instance in work)
            {
                if (Recompute(instance) > 0)
                {
                    recomputed++;
                }
            }
        }
    }

    /// <summary>The entity's <c>core.instance</c> component, or null when it is no instance.</summary>
    private Component? Definition(Entity entity)
    {
        foreach (var id in entity.Components)
        {
            if (_world.GetComponent(id) is { SchemaName: InstanceSchema.Name } definition)
            {
                return definition;
            }
        }

        return null;
    }

    private List<ElementId> Take()
    {
        if (_prototypes.Count > 0)
        {
            var changed = _prototypes.ToArray();
            _prototypes.Clear();
            foreach (var entity in _world.Descendants(_world.Root))
            {
                if (Definition(entity) is { } definition
                    && (definition.Get<BoolValue>(InstanceSchema.TrackingField)?.Item ?? true)
                    && definition.Get<RefValue>(InstanceSchema.PrototypeField) is { IsNone: false } from
                    && changed.Contains(from.Target))
                {
                    _instances.Add(entity.Id);
                }
            }
        }

        var work = _instances.Where(id => _world.GetEntity(id) is { } entity && Definition(entity) is not null).ToList();
        _instances.Clear();
        return work;
    }

    private void Note(ChronicleEvent change)
    {
        if (change.Kind == OpKind.Notice)
        {
            return;
        }

        if (_world.GetComponent(change.Target) is { } component)
        {
            if (component.SchemaName is InstanceSchema.Name or OverrideSchema.Name)
            {
                // An instance's own components are what it is made of: whatever touches them, it is recomputed. A definition
                // makes its owner one as it lands, before the owner's list carries it, so it is not looked for there.
                if (component.SchemaName == InstanceSchema.Name || (_world.GetEntity(component.Owner) is { } holder && Definition(holder) is not null))
                {
                    _instances.Add(component.Owner);
                    return;
                }

                // An override on a variant is the Prototype's: every instance is looked at again, and only those choosing it change.
                Changed(component.Owner);
                return;
            }

            // Under an instance, the system's writes are the world running and a resident's were captured at the door.
            if (change.Actor.IsSystem || (_world.GetEntity(component.Owner) is { IsMaterialised: true }))
            {
                return;
            }

            Changed(component.Owner);
            return;
        }

        if (change.Actor.IsSystem || _world.GetEntity(change.Target) is not { } entity || entity.IsMaterialised || Definition(entity) is not null)
        {
            return;
        }

        Changed(entity.Id);
    }

    /// <summary>A resident changed something that may be in a Prototype's body: the nearest Prototype above it is out of date.</summary>
    private void Changed(ElementId element)
    {
        for (var current = element; !current.IsEmpty; current = _world.GetEntity(current)?.Parent ?? ElementId.Empty)
        {
            if (_world.GetEntity(current) is not { } entity)
            {
                return;
            }

            if (entity.Components.Any(id => _world.GetComponent(id)?.SchemaName == PrototypeSchema.Name))
            {
                _prototypes.Add(current);
                return;
            }
        }
    }

    // ---------------------------------------------------------------- recompute

    /// <summary>Brings one instance to the body it should have. Returns how many changes it took.</summary>
    public int Recompute(ElementId instance)
    {
        if (_world.GetEntity(instance) is not { } entity || Definition(entity) is not { } definition)
        {
            return 0;
        }

        var tracking = definition.Get<BoolValue>(InstanceSchema.TrackingField)?.Item ?? true;
        var source = definition.Get<RefValue>(InstanceSchema.PrototypeField) is { IsNone: false } named ? named.Target : ElementId.Empty;
        Result<BodyElement> body;
        if (!tracking)
        {
            var snapshot = definition.Get<StringValue>(InstanceSchema.SnapshotField)?.Item;
            body = string.IsNullOrEmpty(snapshot)
                ? Result<BodyElement>.Fail(new HearthError(ErrorCode.NotFound, "is pinned but keeps no snapshot.", instance.ToShortString()))
                : Body.Parse(snapshot!, _world.Schemas);
        }
        else if (source.IsEmpty)
        {
            return 0;
        }
        else
        {
            body = Body.Read(_world, source);
        }

        if (body.IsError)
        {
            Tell(instance, body.Error.Message);
            return 0;
        }

        _changes.Clear();
        _retiring.Clear();
        _adopt.Clear();
        _orders.Clear();
        var problems = new List<string>();
        if (tracking)
        {
            // The variants the instance takes are opinions over the body, before its own: what they set is its base, not an override.
            // A pinned instance reads a snapshot that already has them.
            foreach (var variant in Variants.Take(_world, source, definition))
            {
                Apply(_world, body.Value, variant.Opinions, problems, $"its variant \"{variant.Name}\"");
            }

            LayDown(body.Value);
        }

        var overrides = entity.Components.Select(id => _world.GetComponent(id)).OfType<Component>()
            .Where(static component => component.SchemaName == OverrideSchema.Name).Select(Override.Read).ToArray();
        Apply(_world, body.Value, overrides, problems, "its override");

        // The instance entity takes its Prototype root's place: its components are the root's, beside its own definition.
        _wanted.Clear();
        Keep(body.Value, instance);
        SyncParts(instance, body.Value, instance, true);
        SyncChildren(instance, body.Value.Children, instance);
        foreach (var problem in problems)
        {
            Tell(instance, problem);
        }

        if (_changes.Count == 0 && _orders.Count == 0)
        {
            return 0;
        }

        var count = 0;
        if (_changes.Count > 0)
        {
            foreach (var gone in _retiring)
            {
                _embers?.Retire(gone);
            }

            var landed = _world.Commit(ChangeSet.Of(_changes.ToArray()), ResidentId.System, LayerId.Session);
            _changes.Clear();
            if (landed.IsError)
            {
                Tell(instance, landed.Error.Message);
                return 0;
            }

            count = landed.Value.Changes;
            foreach (var (holder, component) in _adopt)
            {
                _embers?.Adopt(holder, component);
            }
        }

        // The order the body says, written once every element is there: the same members in another order.
        if (_orders.Count > 0)
        {
            var orders = _orders.Select(order => (Change)new SetField(order.Holder, EntitySchema.ChildrenField, new ListValue(order.Wanted.Select(static id => (Value)new RefValue(id)).ToArray()))).ToArray();
            var ordered = _world.Commit(ChangeSet.Of(orders), ResidentId.System, LayerId.Session);
            if (ordered.IsError)
            {
                Tell(instance, ordered.Error.Message);
            }
            else
            {
                count += ordered.Value.Changes;
            }
        }

        return count;
    }

    private void Tell(ElementId instance, string problem)
    {
        if (!_reported.Add((instance, problem)))
        {
            return;
        }

        Noted?.Invoke($"{instance.ToShortString()}: {problem}");
        _world.Commit(new Notice($"{instance.ToShortString()}: {problem}"), ResidentId.System, LayerId.Session);
    }

    /// <summary>Writes the structural overrides into the body, then the field overrides. <paramref name="whose"/> names the writer in a problem: its override, or its variant.</summary>
    internal static void Apply(World world, BodyElement body, IReadOnlyList<Override> overrides, List<string> problems, string whose)
    {
        Body.Repath(body);
        foreach (var change in overrides.Where(static override_ => override_.Op != OverrideSchema.Set))
        {
            switch (change.Op)
            {
                case OverrideSchema.Remove:
                    if (Body.ParentOf(body, change.Path) is { } holder && holder.Children.RemoveAll(child => child.Path == change.Path) > 0)
                    {
                        Body.Repath(body);
                    }
                    else
                    {
                        problems.Add($"{whose} removes {change.Path}, and the Prototype has no such element; it is kept.");
                    }

                    break;
                case OverrideSchema.Move:
                    var parentPath = Socket(body, change.Parent);
                    if (Body.Find(body, change.Path) is { } moved && Body.Find(body, parentPath) is { } target && target != moved && !Body.Contains(moved, target))
                    {
                        Body.ParentOf(body, change.Path)?.Children.Remove(moved);
                        target.Children.Insert(At(change.Index, target.Children.Count), moved);
                        Body.Repath(body);
                    }
                    else
                    {
                        problems.Add($"{whose} moves {change.Path} under {change.Parent}, and the Prototype has no such elements; it is kept.");
                    }

                    break;
                case OverrideSchema.Add:
                    if (!change.Prototype.IsEmpty && world.GetEntity(change.Prototype) is { } placed && Body.Find(body, Socket(body, change.Parent)) is { } socket)
                    {
                        socket.Children.Insert(At(change.Index, socket.Children.Count), Placed(world, change.Id, placed.Name, change.Prototype));
                        Body.Repath(body);
                    }
                    else
                    {
                        problems.Add($"{whose} adds under {change.Parent}, and the Prototype has no such socket or path; it is kept.");
                    }

                    break;
                default:
                    problems.Add($"{whose} at {change.Path} is a {change.Op}, which this build does not know; it is kept.");
                    break;
            }
        }

        Body.Repath(body);
        foreach (var change in overrides.Where(static override_ => override_.Op == OverrideSchema.Set))
        {
            if (Body.Find(body, change.Path) is not { } element)
            {
                problems.Add($"{whose} sets {change.Path}, and the Prototype has no such element; it is kept.");
                continue;
            }

            foreach (var (key, tagged) in change.Fields.Entries)
            {
                var (holder, id) = Resolve(world, element, key);
                var read = id is null ? Result<Value>.Fail(new HearthError(ErrorCode.NotFound, "no such field", key)) : Override.Untag(tagged);
                if (read.IsError)
                {
                    problems.Add($"{whose} sets {change.Path}/{key}, which is not a field there; it is kept.");
                    continue;
                }

                holder.Fields[id!.Value] = read.Value;
                holder.Overridden.Add(id.Value);
            }
        }
    }

    private static int At(int index, int count) => Math.Clamp(index < 0 ? count : index, 0, count);

    /// <summary>The element an add places: an instance of the Prototype, named as the Prototype is.</summary>
    private static BodyElement Placed(World world, ElementId source, string name, ElementId prototype) => new()
    {
        Source = source,
        Name = name,
        Fields = new Dictionary<int, Value> { [EntitySchema.NameField] = new StringValue(name) },
        Components =
        [
            new BodyPart
            {
                Source = Derivation.Part(source),
                SchemaName = InstanceSchema.Name,
                Major = 1,
                Fields = new Dictionary<int, Value>
                {
                    [InstanceSchema.PrototypeField] = new RefValue(prototype),
                    [InstanceSchema.TrackingField] = new BoolValue(true),
                    [InstanceSchema.SnapshotField] = new StringValue(string.Empty),
                },
                Schema = world.Schemas.Latest(InstanceSchema.Name, 1),
            },
        ],
    };

    /// <summary>What a variant set on the body is the instance's base, not an override: the three-way rule takes it as given.</summary>
    private static void LayDown(BodyElement element)
    {
        element.Overridden.Clear();
        foreach (var part in element.Components)
        {
            part.Overridden.Clear();
        }

        foreach (var child in element.Children)
        {
            LayDown(child);
        }
    }

    /// <summary>A socket's path, as the Prototype declares it, or the name itself.</summary>
    private static string Socket(BodyElement body, string name)
    {
        var declared = body.Components.FirstOrDefault(part => part.SchemaName == PrototypeSchema.Name)?.Fields.GetValueOrDefault(PrototypeSchema.SocketsField) as MapValue;
        return declared?.Entries.FirstOrDefault(pair => pair.Key == name).Value is StringValue path ? path.Item : name;
    }

    /// <summary>A field key: the entity's own by name, a component's as its short schema name and the field.</summary>
    private static ((Dictionary<int, Value> Fields, HashSet<int> Overridden) Holder, int? Id) Resolve(World world, BodyElement element, string key)
    {
        var dot = key.IndexOf('.');
        if (dot < 0)
        {
            var own = world.Schemas.Latest(EntitySchema.Name, EntitySchema.Major)?.Field(key)?.Id;
            return ((element.Fields, element.Overridden), own is { } id && !TreeFields.Contains(id) ? id : null);
        }

        var part = element.Components.FirstOrDefault(candidate => Override.Short(candidate.SchemaName) == key[..dot]);
        return part is null ? ((element.Fields, element.Overridden), null) : ((part.Fields, part.Overridden), part.Schema?.Field(key[(dot + 1)..])?.Id);
    }

    private void SyncParts(ElementId holder, BodyElement model, ElementId instance, bool root)
    {
        var wanted = model.Components.Where(part => !root || part.SchemaName != PrototypeSchema.Name).ToArray();
        var ids = wanted.Select(part => Derivation.Of(instance, part.Source)).ToHashSet();

        // The holder may be an element this same commit adds: then it has nothing to lose, and takes every part new.
        if (_world.GetEntity(holder) is { } entity)
        {
            foreach (var existing in entity.Components.Select(id => _world.GetComponent(id)).OfType<Component>())
            {
                // On the instance entity the definition and the overrides are the instance's own; everything else is the Prototype root's.
                var own = root && existing.SchemaName is InstanceSchema.Name or OverrideSchema.Name or PrototypeSchema.Name;
                if (!own && !ids.Contains(existing.Id))
                {
                    _retiring.Add(existing.Id);
                    _changes.Add(new RemoveComponent(existing.Id));
                    Drop(existing.Id);
                }
            }
        }

        foreach (var part in wanted)
        {
            var id = Derivation.Of(instance, part.Source);
            if (_world.GetComponent(id) is null)
            {
                _changes.Add(new AddComponent(holder, part.SchemaName, part.Major, new Dictionary<int, Value>(part.Fields), id));
                foreach (var (field, value) in part.Fields)
                {
                    _given[(id, field)] = value;
                }

                _adopt.Add((holder, id));
            }
            else
            {
                foreach (var (field, value) in part.Fields)
                {
                    Decide(id, field, value, part.Overridden.Contains(field));
                }
            }
        }
    }

    private void SyncChildren(ElementId holder, List<BodyElement> model, ElementId instance)
    {
        var wanted = model.Select(child => Derivation.Of(instance, child.Source)).ToArray();
        if (_world.GetEntity(holder) is { } entity)
        {
            // Gone from the body altogether, and this instance's: it goes. What the body keeps hangs where the body says, which is done below.
            foreach (var existing in entity.Children.Where(id => !_wanted.Contains(id) && _world.GetEntity(id) is { InstanceOf: var owner } && owner == instance))
            {
                _changes.Add(new RemoveEntity(existing));
                if (_world.GetEntity(existing) is { } gone)
                {
                    Forget(gone);
                }
            }

            // After this commit: what stays, in its order, then what arrives at the end. Where that is not the body's order, the order is written once the elements are there.
            var staying = entity.Children.Where(wanted.Contains).ToArray();
            if (!staying.Concat(wanted.Where(id => !staying.Contains(id))).SequenceEqual(wanted))
            {
                _orders.Add((holder, wanted));
            }
        }

        for (var i = 0; i < model.Count; i++)
        {
            var child = model[i];
            var id = wanted[i];
            if (_world.GetEntity(id) is null)
            {
                var fields = new Dictionary<int, Value>(child.Fields)
                {
                    [EntitySchema.BodyPathField] = new StringValue(child.Path),
                    [EntitySchema.InstanceOfField] = new RefValue(instance),
                };
                _changes.Add(new AddEntity(holder, fields, id));
                foreach (var (field, value) in fields)
                {
                    _given[(id, field)] = value;
                }
            }
            else
            {
                // Kept by the body but hanging elsewhere: it comes here, through the front door's own reparenting.
                if (_world.GetEntity(id)!.Parent != holder)
                {
                    _changes.Add(new SetField(id, EntitySchema.ParentField, new RefValue(holder)));
                }

                foreach (var (field, value) in child.Fields)
                {
                    Decide(id, field, value, child.Overridden.Contains(field));
                }

                Sync(id, EntitySchema.BodyPathField, new StringValue(child.Path));
                Sync(id, EntitySchema.InstanceOfField, new RefValue(instance));
            }

            SyncParts(id, child, instance, false);
            SyncChildren(id, child.Children, instance);
        }
    }

    /// <summary>Every element of the body, as the ids its copies take: what the instance must keep, wherever in the body it now hangs.</summary>
    private void Keep(BodyElement element, ElementId instance)
    {
        _wanted.Add(Derivation.Of(instance, element.Source));
        foreach (var child in element.Children)
        {
            Keep(child, instance);
        }
    }

    /// <summary>
    /// The three-way rule. The instance takes what the body gives when it still holds what it was last given, or
    /// when an override says so; a field its own logic has moved is left alone. A field seen for the first time is
    /// taken as given: an instance is assumed to match its Prototype when it loads.
    /// </summary>
    private void Decide(ElementId holder, int field, Value desired, bool overridden)
    {
        var current = _world.FieldsOf(holder)?.Get(field);
        if (current is not null && Same(current, desired))
        {
            _given[(holder, field)] = desired;
            return;
        }

        if (!_given.TryGetValue((holder, field), out var given))
        {
            _given[(holder, field)] = desired;
            if (!overridden)
            {
                return;
            }
        }
        else if (!overridden && (current is null || !Same(current, given)))
        {
            return;
        }

        Ensure(holder, field, desired);
    }

    private void Ensure(ElementId holder, int field, Value desired)
    {
        _changes.Add(new SetField(holder, field, desired));
        _given[(holder, field)] = desired;
    }

    /// <summary>Makes a field what it should be, writing only when it differs, so a settled instance costs nothing.</summary>
    private void Sync(ElementId holder, int field, Value desired)
    {
        if (_world.FieldsOf(holder)?.Get(field) is not { } current || !Same(current, desired))
        {
            Ensure(holder, field, desired);
        }
    }

    private void Forget(Entity element)
    {
        Drop(element.Id);
        if (_world.GetEntity(element.Id) is { } entity)
        {
            foreach (var component in entity.Components)
            {
                Drop(component);
                _embers?.Retire(component);
            }

            foreach (var child in entity.Children)
            {
                if (_world.GetEntity(child) is { } below)
                {
                    Forget(below);
                }
            }
        }
    }

    private void Drop(ElementId element)
    {
        // A lambda that reads the element cannot be static.
        foreach (var key in _given.Keys.Where(key => key.Element == element).ToArray())
        {
            _given.Remove(key);
        }
    }

    private static bool Same(Value left, Value right) => ReferenceEquals(left, right) || left.ToJson() == right.ToJson();
}
