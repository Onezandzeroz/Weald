using System.Diagnostics.CodeAnalysis;
using Hearth.Kernel.Chronicles;
using Hearth.Kernel.Errors;
using Hearth.Kernel.Ids;
using Hearth.Kernel.Schemas;
using Hearth.Kernel.Values;

namespace Hearth.Kernel.Model;

/// <summary>
/// One session's world: the entity tree, the components, the relation index, the opinion layers,
/// the residents and the chronicle. Every mutation passes through <see cref="Commit"/>: schema
/// check, permission check, layer write, chronicle entry, replication hook. No path skips a step.
/// </summary>
public sealed class World
{
    private readonly Dictionary<ElementId, Entity> _entities = [];

    private readonly Dictionary<ElementId, Component> _components = [];

    private readonly Dictionary<ElementId, LayerId> _born = [];

    private readonly Dictionary<ResidentId, Layer> _drafts = [];

    private readonly Dictionary<(ElementId Target, int FieldId), Opinion> _sessionOpinions = [];

    private readonly List<Opinion> _sessionHistory = [];

    private readonly Dictionary<ResidentId, Resident> _residents = [];

    private readonly List<ChronicleEvent> _replicationQueue = [];

    private readonly Schema _entitySchema;

    private World(SchemaRegistry schemas, WorldPolicy policy)
    {
        Schemas = schemas;
        Policy = policy;
        _entitySchema = schemas.Latest(EntitySchema.Name, 1) ?? throw new InvalidOperationException("The kernel needs its own core.entity schema.");
        Root = ElementId.New();
        _entities[Root] = NewEntityFields(Root, ElementId.Empty);
        _content = new ContentTrie(this);
        Take(Root, _entities[Root].Fields);
        _born[Root] = LayerId.Base;
        Chronicle.Appended += OnChronicleAppended;
    }

    public SchemaRegistry Schemas { get; }

    public Chronicle Chronicle { get; } = new();

    public RelationIndex Relations { get; private set; } = new();

    public WorldPolicy Policy { get; }

    /// <summary>The entity every other entity descends from. It has no parent.</summary>
    public ElementId Root { get; internal set; }

    // ---------------------------------------------------------------- loading entry points

    /// <summary>Shared entities: everything not born in a draft.</summary>
    internal IEnumerable<Entity> SessionEntities() => _entities.Where(pair => !BornIn(pair.Key).IsDraft).Select(static pair => pair.Value);

    /// <summary>Shared components: everything not born in a draft.</summary>
    internal IEnumerable<Component> SessionComponents() => _components.Where(pair => !BornIn(pair.Key).IsDraft).Select(static pair => pair.Value);

    /// <summary>Places an entity loaded from a record into the base layer. The loader rebuilds indexes afterwards.</summary>
    internal void LoadEntity(ElementId id, FieldSet fields)
    {
        Take(id, fields);
        _entities[id] = new Entity { Id = id, Fields = fields };
        _born[id] = LayerId.Base;
    }

    /// <summary>Places a component loaded from a record into the base layer. A schema this build lacks leaves it dormant.</summary>
    internal void LoadComponent(ElementId id, ElementId owner, string schemaName, int major, int minor, FieldSet fields)
    {
        Take(id, fields);
        _components[id] = new Component
        {
            Id = id,
            Owner = owner,
            SchemaName = schemaName,
            Major = major,
            Minor = minor,
            Fields = fields,
            Schema = Schemas.Latest(schemaName, major),
        };
        _born[id] = LayerId.Base;
    }

    /// <summary>Adopts the record's root and drops the empty placeholder root made at construction.</summary>
    internal void SetRoot(ElementId root)
    {
        Mark(Root);
        if (Root != root)
        {
            _entities.Remove(Root);
            _born.Remove(Root);
        }

        Root = root;
        Mark(root);
    }

    /// <summary>
    /// Rebuilds the relation index and the structural lists after a load. The <c>parent</c> reference
    /// and a component's <c>owner</c> are the source of truth: a child is listed under its parent
    /// whatever the loaded document said. A document's own <c>children</c> and <c>components</c>
    /// lists keep their order, because sibling order is content; an element the list missed is
    /// appended in identifier order. A world written by hand or by another tool therefore loads with
    /// the tree it declares, and a stale list can never hide or reorder a child.
    /// </summary>
    internal void RebuildIndexes()
    {
        var declaredChildren = new Dictionary<ElementId, IReadOnlyList<ElementId>>();
        var declaredComponents = new Dictionary<ElementId, IReadOnlyList<ElementId>>();
        var actualChildren = new Dictionary<ElementId, List<ElementId>>();
        var actualComponents = new Dictionary<ElementId, List<ElementId>>();
        foreach (var entity in _entities.Values)
        {
            declaredChildren[entity.Id] = entity.Children;
            declaredComponents[entity.Id] = entity.Components;
        }
        foreach (var entity in _entities.Values.OrderBy(static e => e.Id, ElementId.ComparerInstance))
        {
            if (!entity.Parent.IsEmpty)
            {
                AddTo(actualChildren, entity.Parent, entity.Id);
            }
        }

        foreach (var component in _components.Values.OrderBy(static c => c.Id, ElementId.ComparerInstance))
        {
            AddTo(actualComponents, component.Owner, component.Id);
        }

        Relations = new RelationIndex();
        foreach (var entity in _entities.Values)
        {
            entity.Fields.Set(EntitySchema.ChildrenField, Reconcile(declaredChildren[entity.Id], actualChildren.GetValueOrDefault(entity.Id)));
            entity.Fields.Set(EntitySchema.ComponentsField, Reconcile(declaredComponents[entity.Id], actualComponents.GetValueOrDefault(entity.Id)));
            Relations.Set(entity.Id, EntitySchema.ParentField, entity.Parent.IsEmpty ? [] : [entity.Parent]);
            Relations.Set(entity.Id, EntitySchema.ChildrenField, entity.Children);
            Relations.Set(entity.Id, EntitySchema.ComponentsField, entity.Components);
        }

        foreach (var component in _components.Values)
        {
            foreach (var field in component.Schema?.Fields.Where(static f => f.IsRelation) ?? [])
            {
                if (component.Fields.Get(field.Id) is { } value)
                {
                    Relations.Set(component.Id, field.Id, Targets(value));
                }
            }
        }
    }

    private static void AddTo(Dictionary<ElementId, List<ElementId>> lists, ElementId owner, ElementId item)
    {
        if (!lists.TryGetValue(owner, out var items))
        {
            items = [];
            lists[owner] = items;
        }

        items.Add(item);
    }

    /// <summary>The declared list, with every member that is really there and no member that is not.</summary>
    private static ListValue Reconcile(IReadOnlyList<ElementId> declared, List<ElementId>? actual)
    {
        List<ElementId> present = actual is null ? [] : [.. actual];
        var ordered = declared.Where(present.Contains).ToList();
        ordered.AddRange(present.Except(ordered));
        return new ListValue(ordered.Select(static id => (Value)new RefValue(id)).ToArray());
    }

    /// <summary>The fixed-rate simulation tick, advanced by the tick loop.</summary>
    public ulong Tick { get; set; }

    /// <summary>Fires for every chronicled event, after it has a sequence number.</summary>
    public event Action<ChronicleEvent>? Changed;

    private string? _name;

    /// <summary>The world's name, which its root entity carries. A change reaches the content hash through the root.</summary>
    public string? Name
    {
        get => _name;
        set
        {
            if (_name != value)
            {
                _name = value;
                Mark(Root);
            }
        }
    }

    private readonly ContentTrie _content;

    /// <summary>
    /// Goes up by one with every change to the world: a write to any element's fields, an element added, removed or
    /// promoted, the root or the name set. Drafts count. Two reads at one revision saw the same world, which is what
    /// lets a still scene's packet stand.
    /// </summary>
    public ulong Revision { get; private set; }

    /// <summary>
    /// The content hash of the shared state, kept as a trie over the entities and components. Reading it after a
    /// change rewrites the leaves that changed and the nodes above them, and nothing else; reading it with nothing
    /// changed costs nothing. Drafts are not shared state and do not enter it.
    /// </summary>
    public ContentHash ContentHash => _content.Root;

    /// <summary>The content hash worked out from the state as it stands, with no help from the kept trie: the check on <see cref="ContentHash"/>.</summary>
    public ContentHash ContentHashFromScratch() => new ContentTrie(this).Root;

    /// <summary>What the last update of <see cref="ContentHash"/> cost, in leaves rewritten and nodes rehashed.</summary>
    public ContentHashCost ContentHashCost
    {
        get
        {
            _content.CatchUp();
            return _content.Cost;
        }
    }

    /// <summary>The elements whose content differs between this world and another, on either side, as the two tries find them.</summary>
    public IReadOnlyList<ElementId> DifferencesFrom(World other) => ContentTrie.Differences(_content, other._content);

    /// <summary>Takes a field set in: from here every write to it reaches the content trie.</summary>
    private void Take(ElementId id, FieldSet fields)
    {
        fields.Owner = id;
        fields.Changed = OnFieldsChanged;
        Mark(id);
    }

    private void OnFieldsChanged(ElementId owner, int fieldId) => Mark(owner);

    /// <summary>
    /// Counts one change and tells the content trie. Every change to the world passes through here: a write to any
    /// field set the world has taken in, an element added, removed or promoted, the root or the name set.
    /// </summary>
    private void Mark(ElementId id)
    {
        Revision++;
        _content.Touch(id);
    }

    public int EntityCount => _entities.Count(e => !BornIn(e.Key).IsDraft);

    public int ComponentCount => _components.Count(c => !BornIn(c.Key).IsDraft);

    /// <summary>An empty world with a root, the native schemas and an open policy.</summary>
    public static World Create(SchemaRegistry? schemas = null, WorldPolicy? policy = null)
    {
        var registry = schemas ?? SchemaRegistry.CreateDefault().Value;
        return new World(registry, policy ?? WorldPolicy.Open);
    }

    private static Entity NewEntityFields(ElementId id, ElementId parent) => new()
    {
        Id = id,
        Fields = new FieldSet(EntityDefaults(parent)),
    };

    private static IEnumerable<KeyValuePair<int, Value>> EntityDefaults(ElementId parent)
    {
        yield return new(EntitySchema.ParentField, parent.IsEmpty ? RefValue.None : new RefValue(parent));
        yield return new(EntitySchema.ChildrenField, ListValue.Empty);
        yield return new(EntitySchema.ComponentsField, ListValue.Empty);
        yield return new(EntitySchema.NameField, new StringValue(string.Empty));
        yield return new(EntitySchema.ActiveField, new BoolValue(true));
        yield return new(EntitySchema.PositionField, EntitySchema.DefaultPosition);
        yield return new(EntitySchema.RotationField, EntitySchema.DefaultRotation);
        yield return new(EntitySchema.ScaleField, EntitySchema.DefaultScale);
        yield return new(EntitySchema.TagsField, ListValue.Empty);
        yield return new(EntitySchema.ContextField, MapValue.Empty);
        yield return new(EntitySchema.ContextClosedField, new BoolValue(false));
    }

    private void OnChronicleAppended(ChronicleEvent e)
    {
        _replicationQueue.Add(e);
        Changed?.Invoke(e);
    }

    // ---------------------------------------------------------------- reading

    public Entity? GetEntity(ElementId id) => _entities.GetValueOrDefault(id);

    public bool TryGetEntity(ElementId id, [NotNullWhen(true)] out Entity? entity) => _entities.TryGetValue(id, out entity);

    public Component? GetComponent(ElementId id) => _components.GetValueOrDefault(id);

    public bool Exists(ElementId id) => _entities.ContainsKey(id) || _components.ContainsKey(id);

    /// <summary>The layer an element was born in. Draft-born elements belong to one resident until promoted.</summary>
    public LayerId BornIn(ElementId id) => _born.GetValueOrDefault(id, LayerId.Base);

    public FieldSet? FieldsOf(ElementId id) =>
        _entities.GetValueOrDefault(id)?.Fields ?? _components.GetValueOrDefault(id)?.Fields;

    public Schema? SchemaOf(ElementId id) =>
        _entities.ContainsKey(id) ? _entitySchema : _components.GetValueOrDefault(id)?.Schema;

    public Result<Value> Read(ElementId holder, int fieldId) =>
        FieldsOf(holder)?.GetRequired(fieldId, PathOf(holder))
        ?? Result<Value>.Fail(new HearthError(ErrorCode.NotFound, $"No element {holder.ToShortString()}."));

    public Result<Value> Read(ElementId holder, string fieldName)
    {
        var schema = SchemaOf(holder);
        var field = schema?.Field(fieldName);
        return field is null
            ? Result<Value>.Fail(new HearthError(ErrorCode.NotFound, $"{PathOf(holder)} has no field \"{fieldName}\"."))
            : Read(holder, field.Id);
    }

    public IEnumerable<Entity> Children(Entity entity) => entity.Children.Select(GetEntity).OfType<Entity>();

    /// <summary>Pre-order walk of a subtree: the entity, then each child's subtree in order.</summary>
    public IEnumerable<Entity> Descendants(ElementId of)
    {
        if (!_entities.TryGetValue(of, out var start))
        {
            yield break;
        }

        var stack = new Stack<ElementId>();
        stack.Push(of);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!_entities.TryGetValue(current, out var entity))
            {
                continue;
            }

            yield return entity;
            var children = entity.Children;
            for (var i = children.Count - 1; i >= 0; i--)
            {
                stack.Push(children[i]);
            }
        }
    }

    /// <summary>World transform of an entity: its local transform composed under its ancestors'.</summary>
    public Affine WorldTransform(Entity entity)
    {
        var world = Affine.FromLocal(entity.Position, entity.Rotation, entity.Scale);
        var parent = entity.Parent;
        var guard = 0;
        while (!parent.IsEmpty && _entities.TryGetValue(parent, out var parentEntity) && guard++ < 1024)
        {
            world = Affine.FromLocal(parentEntity.Position, parentEntity.Rotation, parentEntity.Scale).Compose(world);
            parent = parentEntity.Parent;
        }

        return world;
    }

    /// <summary>
    /// World transform of an entity as one viewer sees it: their draft's opinions on position, rotation,
    /// scale and parent shadow the shared values at every level of the chain. The shared walk above
    /// never consults a draft, which is what keeps one person's unfinished move out of everyone's frame.
    /// </summary>
    public Affine WorldTransform(Entity entity, WorldView view)
    {
        var local = LocalTransform(entity, view);
        var parent = ReadThrough(view, entity.Id, EntitySchema.ParentField) is RefValue { IsNone: false } parentRef ? parentRef.Target : ElementId.Empty;
        var guard = 0;
        while (!parent.IsEmpty && _entities.TryGetValue(parent, out var parentEntity) && guard++ < 1024)
        {
            local = LocalTransform(parentEntity, view).Compose(local);
            parent = ReadThrough(view, parent, EntitySchema.ParentField) is RefValue { IsNone: false } link ? link.Target : ElementId.Empty;
        }

        return local;
    }

    private Affine LocalTransform(Entity entity, WorldView view) =>
        Affine.FromLocal(
            ReadThrough(view, entity.Id, EntitySchema.PositionField) as VectorValue,
            ReadThrough(view, entity.Id, EntitySchema.RotationField) as QuaternionValue,
            ReadThrough(view, entity.Id, EntitySchema.ScaleField) as VectorValue);

    private Value? ReadThrough(WorldView view, ElementId holder, int fieldId)
    {
        var read = view.Read(holder, fieldId);
        return read.IsOk ? read.Value : null;
    }

    /// <summary>The components attached to an entity, in attachment order.</summary>
    public IEnumerable<Component> ComponentsOf(Entity entity) => entity.Components.Select(GetComponent).OfType<Component>();

    /// <summary>The components of an entity that satisfy an interface, which is how relations bind by capability.</summary>
    public IReadOnlyList<Component> ResolveInterface(ElementId entity, string interfaceName) =>
        _entities.TryGetValue(entity, out var owner)
            ? ComponentsOf(owner).Where(c => c.Schema?.ImplementsInterface(interfaceName) == true).ToArray()
            : [];

    /// <summary>The elements a relation field names. An interface relation resolves to the target's components that implement it.</summary>
    public IReadOnlyList<ElementId> ResolveRelation(ElementId holder, int fieldId)
    {
        var schema = SchemaOf(holder);
        var field = schema?.Field(fieldId);
        if (field is null || FieldsOf(holder)?.Get(fieldId) is not { } value)
        {
            return [];
        }

        var targets = Targets(value).ToList();
        if (field.Type.RelationTarget is { Kind: FieldKind.Ref, TargetName: { } name } && name.StartsWith(FieldType.InterfaceTargetPrefix, StringComparison.Ordinal))
        {
            var interfaceName = name[FieldType.InterfaceTargetPrefix.Length..];
            return targets.SelectMany(t => ResolveInterface(t, interfaceName).Select(static c => (ElementId)c.Id)).ToArray();
        }

        return targets;
    }

    /// <summary>Who references this element. One lookup.</summary>
    public IReadOnlyList<RelationRef> ReferencedBy(ElementId target) => Relations.ReferencedBy(target);

    /// <summary>A human-readable path from the root, used in error messages and tool output.</summary>
    public string PathOf(ElementId id)
    {
        var parts = new List<string>();
        var guard = 0;
        while (!id.IsEmpty && guard++ < 1024)
        {
            if (_entities.TryGetValue(id, out var entity))
            {
                parts.Add(string.IsNullOrEmpty(entity.Name) ? $"#{id.ToShortString()}" : entity.Name);
                id = entity.Parent;
                continue;
            }

            if (_components.TryGetValue(id, out var component))
            {
                parts.Add($"{component.SchemaName}#{id.ToShortString()}");
                id = component.Owner;
                continue;
            }

            break;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    // ---------------------------------------------------------------- residents

    public Resident? GetResident(ResidentId id) => _residents.GetValueOrDefault(id);

    public IReadOnlyCollection<Resident> Residents => _residents.Values;

    /// <summary>Admits a resident. Agents are refused when the policy does not admit their tier or the cap is reached.</summary>
    public Result<Resident> Join(Resident resident)
    {
        if (_residents.ContainsKey(resident.Id))
        {
            return resident;
        }

        if (resident.IsAgent)
        {
            if (!Policy.AgentTiersAdmitted.Contains(resident.Tier))
            {
                return Result<Resident>.Fail(new HearthError(ErrorCode.PermissionDenied, $"This world does not admit {resident.Tier} agents.", null, null,
                    new Dictionary<string, string> { ["scope"] = "session.join", ["reason"] = "policy" }));
            }

            if (_residents.Values.Count(static r => r.IsAgent) >= Policy.MaxAgents)
            {
                return Result<Resident>.Fail(new HearthError(ErrorCode.PermissionDenied, $"This world's agent cap of {Policy.MaxAgents} is full.", null, null,
                    new Dictionary<string, string> { ["scope"] = "session.join", ["reason"] = "policy" }));
            }
        }

        _residents[resident.Id] = resident;
        return resident;
    }

    public void Leave(ResidentId id)
    {
        _residents.Remove(id);
        _drafts.Remove(id);
    }

    /// <summary>Whether an Ember's need is met for the resident attaching it. The kernel's own needs are met unless the world withholds them.</summary>
    public bool Grants(ResidentId actor, string need) => Policy.Grants(actor.IsSystem ? null : GetResident(actor), need);

    public Decision Can(ResidentId actor, string scope, Resident? subject = null)
    {
        if (actor.IsSystem)
        {
            return Decision.Allow;
        }

        return GetResident(actor) is { } resident ? Policy.Check(resident, scope, subject) : Decision.Deny(scope, DenialSource.Policy);
    }

    // ---------------------------------------------------------------- layers

    /// <summary>The draft layer of a resident, or null before they open one.</summary>
    public Layer? Draft(ResidentId owner) => _drafts.GetValueOrDefault(owner);

    public Layer OpenDraft(ResidentId owner)
    {
        if (_drafts.TryGetValue(owner, out var existing))
        {
            return existing;
        }

        var layer = new Layer(new LayerId(2 + _drafts.Count), owner);
        _drafts[owner] = layer;
        return layer;
    }

    public void DiscardDraft(ResidentId owner, ResidentId actor)
    {
        if (!_drafts.TryGetValue(owner, out var draft))
        {
            return;
        }

        var decision = Can(actor, Scopes.CreateDraft);
        if (!decision.Allowed && actor != owner)
        {
            return;
        }

        // Draft-born elements vanish with the draft; overlays on shared elements simply stop applying.
        foreach (var id in _born.Where(pair => pair.Value == draft.Id).Select(static pair => pair.Key).ToArray())
        {
            RemoveElement(id);
        }

        draft.Clear();
    }

    /// <summary>A view over the world with the viewer's own draft on top. Others never see a draft.</summary>
    public WorldView View(ResidentId viewer) => new(this, viewer);

    // ---------------------------------------------------------------- the front door

    public Result<CommitReceipt> Commit(Change change, ResidentId actor, LayerId layer) => Commit(ChangeSet.Of(change), actor, layer);

    /// <summary>
    /// Applies an atomic set of changes. Every change passes its permission check and its schema check
    /// before anything is written; one failure means nothing lands. Successful changes are written to
    /// the layer, appended to the chronicle and queued for replication.
    /// </summary>
    public Result<CommitReceipt> Commit(ChangeSet set, ResidentId actor, LayerId layer)
    {
        if (!actor.IsSystem && !_residents.ContainsKey(actor))
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"Resident {actor} has not joined this world."));
        }

        if (layer.IsDraft && (_drafts.GetValueOrDefault(actor) is not { } own || own.Id != layer))
        {
            return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.PermissionDenied, "A draft layer belongs to its owner.", null, null,
                new Dictionary<string, string> { ["scope"] = Scopes.CreateDraft, ["reason"] = "policy" }));
        }

        var resident = actor.IsSystem ? Resident.System : _residents[actor];

        // A resident's edit inside an instance is kept as an override on that instance, or refused with the reason.
        if (!actor.IsSystem)
        {
            var captured = Capture.Rewrite(this, set);
            if (captured.IsError)
            {
                return Result<CommitReceipt>.Fail(captured.Error);
            }

            set = captured.Value;
        }

        var plan = new List<Planned>();
        foreach (var change in set.Changes)
        {
            // What an earlier change of the set removes cannot be written, attached to or hung under in the same set.
            var subject = Subject(change);
            if (!subject.IsEmpty && GoneEarlier(plan, subject))
            {
                return Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{subject.ToShortString()} is removed earlier in this set, so nothing more can be done to it here.", PathOf(subject)));
            }

            var planned = Plan(change, resident, layer, plan);
            if (planned.IsError)
            {
                return Result<CommitReceipt>.Fail(planned.Error);
            }

            plan.Add(planned.Value);
        }

        var createdEntities = new List<ElementId>();
        var createdComponents = new List<ElementId>();
        var first = Chronicle.LastSequence + 1;
        var count = 0;
        foreach (var item in plan)
        {
            count += Execute(item, resident, layer, set.Id, createdEntities, createdComponents);
        }

        return new CommitReceipt(set.Id, first, Math.Max(first, Chronicle.LastSequence), count, createdEntities, createdComponents);
    }

    /// <summary>One validated change ready to execute, with everything execution needs.</summary>
    private sealed record Planned
    {
        public required OpKind Kind { get; init; }

        public required ElementId Target { get; init; }

        public int FieldId { get; init; }

        public Value? Value { get; init; }

        public FieldSet? Fields { get; init; }

        public string? SchemaName { get; init; }

        public int Major { get; init; }

        public int Minor { get; init; }

        public ElementId Owner { get; init; }

        public string? Note { get; init; }

        /// <summary>True for the writes the kernel makes itself so relations stay consistent. The actor is still recorded.</summary>
        public bool Consequential { get; init; }

        /// <summary>The one name of a map field a write changes, for a context value. Null for a write of the whole field.</summary>
        public string? Key { get; init; }
    }

    private Result<Planned> Plan(Change change, Resident actor, LayerId layer, List<Planned> plan)
    {
        switch (change)
        {
            case SetField set:
                return PlanSetField(set, actor, layer, plan);
            case AddEntity add:
                return PlanAddEntity(add, actor, layer, plan);
            case RemoveEntity remove:
                return PlanRemove(remove.Entity, actor, layer, change.Note, plan, isEntity: true);
            case AddComponent addComponent:
                return PlanAddComponent(addComponent, actor, layer, plan);
            case RemoveComponent removeComponent:
                return PlanRemove(removeComponent.Component, actor, layer, change.Note, plan, isEntity: false);
            case ProvideContext provide:
                return PlanContext(provide.Entity, provide.Name, provide.Value, actor, layer);
            case DropContext drop:
                return PlanContext(drop.Entity, drop.Name, null, actor, layer);
            case SetItemAt setAt:
                return PlanItem(setAt.Holder, setAt.FieldId, (field, current) => CollectionEdits.SetAt(field, current, setAt.Index, setAt.Value), actor, layer, plan, setAt.Note);
            case AppendItem append:
                return PlanItem(append.Holder, append.FieldId, (field, current) => CollectionEdits.Append(field, current, append.Value), actor, layer, plan, append.Note);
            case InsertItem insert:
                return PlanItem(insert.Holder, insert.FieldId, (field, current) => CollectionEdits.Insert(field, current, insert.Index, insert.Value), actor, layer, plan, insert.Note);
            case RemoveItemAt removeAt:
                return PlanItem(removeAt.Holder, removeAt.FieldId, (field, current) => CollectionEdits.RemoveAt(field, current, removeAt.Index), actor, layer, plan, removeAt.Note);
            case SetKey setKey:
                return PlanItem(setKey.Holder, setKey.FieldId, (field, current) => CollectionEdits.SetKey(field, current, setKey.Key, setKey.Value), actor, layer, plan, setKey.Note);
            case RemoveKey removeKey:
                return PlanItem(removeKey.Holder, removeKey.FieldId, (field, current) => CollectionEdits.RemoveKey(field, current, removeKey.Key), actor, layer, plan, removeKey.Note);
            case Notice notice:
                return new Planned { Kind = OpKind.Notice, Target = Root, Note = notice.Text };
            default:
                return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Unknown change {change.GetType().Name}."));
        }
    }

    private Result WriteDenied(Resident actor, LayerId layer, string what)
    {
        var decision = Can(actor.Id, layer.IsDraft ? Scopes.CreateDraft : Scopes.CreatePromote);
        return decision.Allowed ? Result.Ok() : Result.Fail(decision.ToError(what));
    }

    /// <summary>
    /// The change of this set that creates an element, when an earlier one does: a later change may then attach
    /// to it, hang under it or write one of its fields before anything is written. An instance's body lands
    /// whole, as a replicated batch will.
    /// </summary>
    private static Planned? CreatedEarlier(List<Planned> plan, ElementId id) =>
        plan.FirstOrDefault(item => (item.Kind is OpKind.AddEntity or OpKind.AddComponent) && item.Target == id);

    /// <summary>The element a change is about: what it writes, removes, attaches to or hangs under. A notice is about nothing.</summary>
    private static ElementId Subject(Change change) => change switch
    {
        SetField set => set.Holder,
        AddEntity add => add.Parent,
        RemoveEntity remove => remove.Entity,
        AddComponent component => component.Entity,
        RemoveComponent component => component.Component,
        SetItemAt item => item.Holder,
        AppendItem append => append.Holder,
        InsertItem insert => insert.Holder,
        RemoveItemAt removeAt => removeAt.Holder,
        SetKey setKey => setKey.Holder,
        RemoveKey removeKey => removeKey.Holder,
        ProvideContext provide => provide.Entity,
        DropContext drop => drop.Entity,
        _ => ElementId.Empty,
    };

    /// <summary>
    /// True when an earlier change of the set removes the element, or the entity a component hangs on, or an
    /// entity above it: every change is planned against the world as it stands, so one that depends on a
    /// removal landing first would reach an element that is no longer there.
    /// </summary>
    private bool GoneEarlier(List<Planned> plan, ElementId element)
    {
        foreach (var removal in plan.Where(static item => item.Kind is OpKind.RemoveEntity or OpKind.RemoveComponent))
        {
            for (var current = element; !current.IsEmpty; current = Inside(current))
            {
                if (current == removal.Target)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>The entity a component hangs on, the entity above an entity, or empty at the top or for an element nothing knows.</summary>
    private ElementId Inside(ElementId id) =>
        _components.TryGetValue(id, out var component) ? component.Owner : _entities.GetValueOrDefault(id)?.Parent ?? ElementId.Empty;

    /// <summary>
    /// A list of the tree's own members in another order: the same elements, each still a member, and nothing
    /// else. Only the system writes these lists, to put what it materialised in the order the body says.
    /// </summary>
    private Result SameMembers(ElementId holder, int fieldId, Value value)
    {
        var entity = _entities[holder];
        var current = Targets(entity.Fields.Get(fieldId) ?? ListValue.Empty).ToArray();
        var proposed = Targets(value).ToArray();
        if (current.Length != proposed.Length || !current.ToHashSet().SetEquals(proposed) || proposed.Distinct().Count() != proposed.Length)
        {
            return Result.Fail(new HearthError(ErrorCode.ValidationFailed,
                $"{PathOf(holder)}/{_entitySchema.Field(fieldId)!.Name} must hold the same elements in another order, not another set of them.", PathOf(holder)));
        }

        foreach (var member in proposed)
        {
            var belongs = fieldId == EntitySchema.ChildrenField
                ? _entities.GetValueOrDefault(member) is { } child && child.Parent == holder
                : _components.GetValueOrDefault(member) is { } component && component.Owner == holder;
            if (!belongs)
            {
                return Result.Fail(new HearthError(ErrorCode.ValidationFailed,
                    $"{member.ToShortString()} is not a member of {PathOf(holder)}, so it cannot be ordered there.", PathOf(holder)));
            }
        }

        return Result.Ok();
    }

    private Result<Planned> PlanSetField(SetField set, Resident actor, LayerId layer, List<Planned> plan)
    {
        var writable = FieldToWrite(set.Holder, set.FieldId, actor, layer, plan, out var isEntity, out _, out var named);
        if (writable.IsError)
        {
            return Result<Planned>.Fail(writable.Error!);
        }

        var field = named!;
        var path = $"{PathOf(set.Holder)}/{field.Name}";
        var check = ValueChecks.Validate(field.Type, set.Value, path);
        if (check.IsError)
        {
            return Result<Planned>.Fail(check.Error);
        }

        var budget = ValueChecks.WithinBudget(field, set.Value, path);
        if (budget.IsError)
        {
            return Result<Planned>.Fail(budget.Error!);
        }

        if (isEntity && set.FieldId is EntitySchema.ChildrenField or EntitySchema.ComponentsField)
        {
            var members = SameMembers(set.Holder, set.FieldId, set.Value);
            if (members.IsError)
            {
                return Result<Planned>.Fail(members.Error!);
            }
        }

        foreach (var target in Targets(set.Value))
        {
            // A resident reference names a resident of the session rather than an element, so it is looked up there.
            var found = field.Type.IsResidentRef ? _residents.ContainsKey(new ResidentId(target)) : Exists(target);
            if (!found)
            {
                return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Relation target {target.ToShortString()} does not exist.", $"{PathOf(set.Holder)}/{field.Name}"));
            }
        }

        if (isEntity && set.FieldId == EntitySchema.ParentField)
        {
            var newParent = Targets(set.Value).FirstOrDefault();
            if (!newParent.IsEmpty)
            {
                if (!_entities.ContainsKey(newParent) && CreatedEarlier(plan, newParent) is not { Kind: OpKind.AddEntity })
                {
                    return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Parent {newParent.ToShortString()} does not exist.", PathOf(set.Holder)));
                }

                if (newParent == set.Holder || Descendants(set.Holder).Any(d => d.Id == newParent))
                {
                    return Result<Planned>.Fail(new HearthError(ErrorCode.CycleDetected, $"An entity cannot be parented under itself or its own subtree.", PathOf(set.Holder))
                        .WithDetail("parent", newParent.ToString()));
                }
            }
        }

        return new Planned { Kind = OpKind.SetField, Target = set.Holder, FieldId = set.FieldId, Value = set.Value, Note = set.Note };
    }

    /// <summary>
    /// The field a write names, after the checks every write shares: the actor may write, the holder
    /// is there, or an earlier change of the set creates it, and the actor may see it on this layer,
    /// its schema is known, and the field is one of the schema's and not structural for a resident.
    /// </summary>
    private Result FieldToWrite(ElementId holder, int fieldId, Resident actor, LayerId layer, List<Planned> plan, out bool isEntity, out Schema? schema, out FieldDef? field)
    {
        schema = null;
        field = null;
        isEntity = false;
        var denied = WriteDenied(actor, layer, "Writing a field");
        if (denied.IsError)
        {
            return denied;
        }

        var earlier = CreatedEarlier(plan, holder);
        isEntity = _entities.ContainsKey(holder) || earlier is { Kind: OpKind.AddEntity };
        var isComponent = _components.ContainsKey(holder) || earlier is { Kind: OpKind.AddComponent };
        if (!isEntity && !isComponent)
        {
            return Result.Fail(new HearthError(ErrorCode.NotFound, $"No element {holder.ToShortString()} to write."));
        }

        // An element the set creates was checked when its own change was planned.
        if (earlier is null)
        {
            var visibility = CheckWritable(holder, actor, layer);
            if (visibility.IsError)
            {
                return visibility;
            }
        }

        schema = isEntity
            ? _entitySchema
            : earlier is null ? _components[holder].Schema : Schemas.Latest(earlier.SchemaName!, earlier.Major);
        if (schema is null)
        {
            return Result.Fail(new HearthError(ErrorCode.Dormant, $"{PathOf(holder)} is dormant: this build does not know its schema, so it takes no part in simulation.", PathOf(holder)));
        }

        if (isEntity && fieldId is EntitySchema.ChildrenField or EntitySchema.ComponentsField && !actor.IsSystem)
        {
            return Result.Fail(new HearthError(ErrorCode.ValidationFailed, "Children and components are structural. Add or remove them instead of writing the list.", $"{PathOf(holder)}/{schema.Field(fieldId)!.Name}"));
        }

        field = schema.Field(fieldId);
        return field is null
            ? Result.Fail(new HearthError(ErrorCode.ValidationFailed, $"Field id {fieldId} is not in {schema.Version}.", PathOf(holder)).WithDetail("schema", schema.Version.ToString()))
            : Result.Ok();
    }

    /// <summary>
    /// Plans a change to one item of a collection as the write of the whole value it produces. It
    /// starts from the latest value planned for the field in this change set, so two changes to one
    /// field both land, and the budget is checked on what they leave.
    /// </summary>
    private Result<Planned> PlanItem(ElementId holder, int fieldId, Func<FieldDef, Value?, Result<Value>> apply, Resident actor, LayerId layer, List<Planned> plan, string? note)
    {
        var writable = FieldToWrite(holder, fieldId, actor, layer, plan, out _, out _, out var target);
        if (writable.IsError)
        {
            return Result<Planned>.Fail(writable.Error!);
        }

        var field = target!;
        if (fieldId is EntitySchema.ContextField or EntitySchema.ContextClosedField)
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, "Context values are provided and withdrawn by name, with ProvideContext and DropContext.", $"{PathOf(holder)}/{field.Name}"));
        }

        var applied = apply(field, PlannedOrCurrent(holder, fieldId, plan) ?? CollectionEdits.EmptyOf(field.Type));
        if (applied.IsError)
        {
            return Result<Planned>.Fail(applied.Error!);
        }

        var path = $"{PathOf(holder)}/{field.Name}";
        var budget = ValueChecks.WithinBudget(field, applied.Value, path);
        if (budget.IsError)
        {
            return Result<Planned>.Fail(budget.Error!);
        }

        foreach (var reference in Targets(applied.Value))
        {
            var exists = field.Type.Element?.IsResidentRef == true ? _residents.ContainsKey(new ResidentId(reference)) : Exists(reference);
            if (!exists)
            {
                return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Relation target {reference.ToShortString()} does not exist.", path));
            }
        }

        return new Planned { Kind = OpKind.SetField, Target = holder, FieldId = fieldId, Value = applied.Value, Note = note };
    }

    /// <summary>The value a field will have once everything planned so far in this change set has landed, or its value now.</summary>
    private Value? PlannedOrCurrent(ElementId holder, int fieldId, List<Planned> plan)
    {
        for (var i = plan.Count - 1; i >= 0; i--)
        {
            if (plan[i].Kind == OpKind.SetField && plan[i].Target == holder && plan[i].FieldId == fieldId)
            {
                return plan[i].Value;
            }
        }

        return FieldsOf(holder)?.Get(fieldId);
    }

    /// <summary>
    /// A context value provided or withdrawn on an entity. It is planned like a field write of the
    /// entity's context; the merge with the other names happens at execution, so two provides in one
    /// tick both land.
    /// </summary>
    private Result<Planned> PlanContext(ElementId entity, string name, Value? value, Resident actor, LayerId layer)
    {
        var denied = WriteDenied(actor, layer, value is null ? "Withdrawing a context value" : "Providing a context value");
        if (denied.IsError)
        {
            return Result<Planned>.Fail(denied.Error!);
        }

        if (!_entities.ContainsKey(entity))
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"No entity {entity.ToShortString()} to provide context on.", entity.ToShortString()));
        }

        var visibility = CheckWritable(entity, actor, layer);
        if (visibility.IsError)
        {
            return Result<Planned>.Fail(visibility.Error!);
        }

        if (!EntitySchema.ContextNamePattern.IsMatch(name))
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, $"A context name is dotted lowerCamel, such as outfit.accent, and \"{name}\" is not.", PathOf(entity))
                .WithDetail("expected", "a dotted lowerCamel name").WithDetail("found", name));
        }

        if (value is null)
        {
            return new Planned { Kind = OpKind.SetField, Target = entity, FieldId = EntitySchema.ContextField, Key = name };
        }

        if (value is RawValue)
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, $"A context value carries its own type, and raw data has none.", $"{PathOf(entity)}/context.{name}")
                .WithDetail("expected", "a typed value").WithDetail("found", "raw data"));
        }

        foreach (var target in Targets(value))
        {
            // A reference may name a resident of the session or an element of the world; the type travels with the value, so either is accepted here.
            if (!_residents.ContainsKey(new ResidentId(target)) && !Exists(target))
            {
                return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Relation target {target.ToShortString()} does not exist.", $"{PathOf(entity)}/context.{name}"));
            }
        }

        return new Planned { Kind = OpKind.SetField, Target = entity, FieldId = EntitySchema.ContextField, Value = value, Key = name };
    }

    /// <summary>The context map as a write of one name leaves it: the other names as they are, this one set or gone.</summary>
    private static MapValue WithContext(MapValue current, string name, Value? value)
    {
        var entries = current.Entries.Where(pair => pair.Key != name).ToList();
        if (value is not null)
        {
            entries.Add(new(name, new RawValue(value.ToJson())));
        }

        return new MapValue(entries);
    }

    /// <summary>The context values an entity provides, by name, as the kernel keeps them: each in its tagged form.</summary>
    public IReadOnlyList<KeyValuePair<string, RawValue>> ContextOf(ElementId entity) =>
        _entities.GetValueOrDefault(entity)?.Fields.Get<MapValue>(EntitySchema.ContextField)?.Entries.Select(static pair => new KeyValuePair<string, RawValue>(pair.Key, (RawValue)pair.Value)).ToArray()
        ?? [];

    /// <summary>The context value an entity provides under a name, in its tagged form, or null when it provides none.</summary>
    public RawValue? ContextValue(ElementId entity, string name) =>
        _entities.GetValueOrDefault(entity)?.Fields.Get<MapValue>(EntitySchema.ContextField) is { } map
            ? map.Entries.Where(pair => pair.Key == name).Select(static pair => (RawValue?)pair.Value).FirstOrDefault()
            : null;

    /// <summary>
    /// The entity whose context provides a name to what hangs under <paramref name="from"/>: the
    /// nearest that provides it, itself first. An entity whose scope is closed ends the walk after
    /// its own values. Empty when nothing provides the name.
    /// </summary>
    public ElementId ContextProvider(ElementId from, string name)
    {
        var current = from;
        var guard = 0;
        while (!current.IsEmpty && _entities.TryGetValue(current, out var entity) && guard++ < 1024)
        {
            if (ContextValue(current, name) is not null)
            {
                return current;
            }

            if (entity.Fields.Get<BoolValue>(EntitySchema.ContextClosedField)?.Item == true)
            {
                return ElementId.Empty;
            }

            current = entity.Parent;
        }

        return ElementId.Empty;
    }

    private Result CheckWritable(ElementId target, Resident actor, LayerId layer)
    {
        var born = BornIn(target);
        if (born.IsDraft)
        {
            if (_drafts.GetValueOrDefault(actor.Id) is not { } own || own.Id != born)
            {
                return Result.Fail(new HearthError(ErrorCode.PermissionDenied, $"{PathOf(target)} belongs to another resident's draft.", null, null,
                    new Dictionary<string, string> { ["scope"] = Scopes.CreateDraft, ["reason"] = "policy" }));
            }

            if (!layer.IsDraft)
            {
                return Result.Fail(new HearthError(ErrorCode.PermissionDenied, $"{PathOf(target)} is still a draft. Promote it before writing to the session.", null, null,
                    new Dictionary<string, string> { ["scope"] = Scopes.CreatePromote, ["reason"] = "policy" }));
            }
        }

        return Result.Ok();
    }

    private Result<Planned> PlanAddEntity(AddEntity add, Resident actor, LayerId layer, List<Planned> plan)
    {
        var denied = WriteDenied(actor, layer, "Adding an entity");
        if (denied.IsError)
        {
            return Result<Planned>.Fail(denied.Error!);
        }

        // A parent the set creates earlier was checked when its own change was planned.
        if (!_entities.ContainsKey(add.Parent) && CreatedEarlier(plan, add.Parent) is not { Kind: OpKind.AddEntity })
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Parent {add.Parent.ToShortString()} does not exist."));
        }

        if (_entities.ContainsKey(add.Parent))
        {
            var visibility = CheckWritable(add.Parent, actor, layer);
            if (visibility.IsError)
            {
                return Result<Planned>.Fail(visibility.Error!);
            }
        }

        var id = add.Id ?? ElementId.New();
        if (Exists(id))
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.Conflict, $"Element {id.ToShortString()} already exists.").WithDetail("id", id.ToString()));
        }

        var fields = new Dictionary<int, Value>(EntityDefaults(add.Parent));
        if (add.Name is not null)
        {
            fields[EntitySchema.NameField] = new StringValue(add.Name);
        }

        if (add.Fields is not null)
        {
            foreach (var (fieldId, value) in add.Fields)
            {
                if (fieldId is EntitySchema.ParentField or EntitySchema.ChildrenField or EntitySchema.ComponentsField)
                {
                    return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, "Parent, children and components are set by the kernel when an entity is added.", $"#{id.ToShortString()}/{_entitySchema.Field(fieldId)!.Name}"));
                }

                var field = _entitySchema.Field(fieldId);
                if (field is null)
                {
                    return Result<Planned>.Fail(new HearthError(ErrorCode.ValidationFailed, $"Field id {fieldId} is not in {_entitySchema.Version}.", $"#{id.ToShortString()}"));
                }

                var check = ValueChecks.Validate(field.Type, value, $"#{id.ToShortString()}/{field.Name}");
                if (check.IsError)
                {
                    return Result<Planned>.Fail(check.Error);
                }

                fields[fieldId] = value;
            }
        }

        return new Planned { Kind = OpKind.AddEntity, Target = id, Fields = new FieldSet(fields), Note = add.Note };
    }

    private Result<Planned> PlanAddComponent(AddComponent add, Resident actor, LayerId layer, List<Planned> plan)
    {
        var denied = WriteDenied(actor, layer, "Adding a component");
        if (denied.IsError)
        {
            return Result<Planned>.Fail(denied.Error!);
        }

        // An entity the set creates earlier was checked when its own change was planned.
        if (!_entities.ContainsKey(add.Entity) && CreatedEarlier(plan, add.Entity) is not { Kind: OpKind.AddEntity })
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Entity {add.Entity.ToShortString()} does not exist."));
        }

        if (_entities.ContainsKey(add.Entity))
        {
            var visibility = CheckWritable(add.Entity, actor, layer);
            if (visibility.IsError)
            {
                return Result<Planned>.Fail(visibility.Error!);
            }
        }

        var id = add.Id ?? ElementId.New();
        if (Exists(id))
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.Conflict, $"Element {id.ToShortString()} already exists.").WithDetail("id", id.ToString()));
        }

        var schema = Schemas.Latest(add.SchemaName, add.Major);
        var fields = new Dictionary<int, Value>();
        if (schema is not null)
        {
            foreach (var field in schema.Fields.Where(static f => f.Default is not null))
            {
                fields[field.Id] = field.Default!;
            }
        }

        if (add.Fields is not null)
        {
            foreach (var (fieldId, value) in add.Fields)
            {
                var field = schema?.Field(fieldId);
                if (field is null)
                {
                    // A field this build does not know is kept exactly as given. It will be written back untouched.
                    fields[fieldId] = value is RawValue ? value : new RawValue(value.ToJson());
                    continue;
                }

                var check = ValueChecks.Validate(field.Type, value, $"{PathOf(add.Entity)}/{schema!.Name}/{field.Name}");
                if (check.IsError)
                {
                    return Result<Planned>.Fail(check.Error);
                }

                fields[fieldId] = value;
            }

            foreach (var pair in fields.Where(pair => schema?.Field(pair.Key)?.IsRelation == true))
            {
                var relation = schema!.Field(pair.Key)!;
                foreach (var target in Targets(pair.Value))
                {
                    var found = relation.Type.IsResidentRef ? _residents.ContainsKey(new ResidentId(target)) : Exists(target);
                    if (!found)
                    {
                        return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"Relation target {target.ToShortString()} does not exist.", PathOf(add.Entity)));
                    }
                }
            }
        }

        return new Planned
        {
            Kind = OpKind.AddComponent,
            Target = id,
            Fields = new FieldSet(fields),
            SchemaName = add.SchemaName,
            Major = add.Major,
            Minor = schema?.Minor ?? 0,
            Owner = add.Entity,
            Note = add.Note,
        };
    }

    /// <summary>
    /// Plans a removal. Every inbound relation from outside the removal set is resolved by its rule:
    /// error refuses the removal naming the referrers, cascade grows the set, clear schedules a write.
    /// </summary>
    private Result<Planned> PlanRemove(ElementId target, Resident actor, LayerId layer, string? note, List<Planned> plan, bool isEntity)
    {
        var exists = isEntity ? _entities.ContainsKey(target) : _components.ContainsKey(target);
        if (!exists)
        {
            return Result<Planned>.Fail(new HearthError(ErrorCode.NotFound, $"No element {target.ToShortString()} to remove."));
        }

        var born = BornIn(target);
        var ownDraft = _drafts.GetValueOrDefault(actor.Id);
        if (born.IsDraft)
        {
            if (ownDraft is null || ownDraft.Id != born)
            {
                return Result<Planned>.Fail(new HearthError(ErrorCode.PermissionDenied, $"{PathOf(target)} belongs to another resident's draft.", null, null,
                    new Dictionary<string, string> { ["scope"] = Scopes.CreateDraft, ["reason"] = "policy" }));
            }

            // Removing one's own draft-born element is a real removal inside the draft.
            var deniedOwn = WriteDenied(actor, layer, "Removing a draft element");
            if (deniedOwn.IsError)
            {
                return Result<Planned>.Fail(deniedOwn.Error!);
            }

            if (isEntity)
            {
                foreach (var descendant in Descendants(target).Skip(1))
                {
                    plan.Add(new Planned { Kind = OpKind.RemoveEntity, Target = descendant.Id, Consequential = true, Note = "cascade" });
                }
            }

            return new Planned { Kind = isEntity ? OpKind.RemoveEntity : OpKind.RemoveComponent, Target = target, Note = note };
        }

        if (layer.IsDraft)
        {
            // A draft may propose removing a shared element. The proposal is an opinion; nothing is removed yet.
            var deniedDraft = WriteDenied(actor, layer, "Proposing a removal");
            if (deniedDraft.IsError)
            {
                return Result<Planned>.Fail(deniedDraft.Error!);
            }

            return new Planned { Kind = isEntity ? OpKind.RemoveEntity : OpKind.RemoveComponent, Target = target, Note = note };
        }

        var denied = WriteDenied(actor, layer, "Removing an element");
        if (denied.IsError)
        {
            return Result<Planned>.Fail(denied.Error!);
        }

        var set = new HashSet<ElementId>();
        if (isEntity)
        {
            foreach (var descendant in Descendants(target))
            {
                set.Add(descendant.Id);
                foreach (var component in ComponentsOf(descendant))
                {
                    set.Add(component.Id);
                }
            }
        }
        else
        {
            set.Add(target);
        }

        // Cascade can grow the set; iterate until it stops growing.
        bool grew;
        var blockers = new List<RelationRef>();
        var clears = new Dictionary<(ElementId Holder, int FieldId), HashSet<ElementId>>();
        do
        {
            grew = false;
            blockers.Clear();
            clears.Clear();
            foreach (var element in set.ToArray())
            {
                foreach (var reference in Relations.ReferencedBy(element).Where(r => !set.Contains(r.Holder)))
                {
                    var field = SchemaOf(reference.Holder)?.Field(reference.FieldId);
                    var rule = field?.Relation?.OnRemoved ?? OnTargetRemoved.Clear;
                    switch (rule)
                    {
                        case OnTargetRemoved.Error:
                            blockers.Add(reference);
                            break;
                        case OnTargetRemoved.Cascade:
                            if (Grow(set, reference.Holder))
                            {
                                grew = true;
                            }

                            break;                        default:
                            if (!clears.TryGetValue((reference.Holder, reference.FieldId), out var targets))
                            {
                                targets = [];
                                clears[(reference.Holder, reference.FieldId)] = targets;
                            }

                            targets.Add(element);
                            break;
                    }
                }
            }
        }
        while (grew);

        if (blockers.Count > 0)
        {
            var who = string.Join(", ", blockers.Select(b => $"{PathOf(b.Holder)}/{SchemaOf(b.Holder)?.Field(b.FieldId)?.Name}"));
            return Result<Planned>.Fail(new HearthError(ErrorCode.RelationBlocksRemoval, $"{PathOf(target)} cannot be removed: {blockers.Count} relation(s) with the error rule point at it or its subtree: {who}.", PathOf(target))
                .WithDetail("referrers", string.Join(";", blockers.Select(b => $"{b.Holder}/{b.FieldId}"))));
        }

        foreach (var ((holder, fieldId), removedTargets) in clears)
        {
            var current = FieldsOf(holder)?.Get(fieldId);
            if (current is null)
            {
                continue;
            }

            var remaining = Targets(current).Where(t => !set.Contains(t)).ToList();
            var field = SchemaOf(holder)!.Field(fieldId)!;
            plan.Add(new Planned
            {
                Kind = OpKind.SetField,
                Target = holder,
                FieldId = fieldId,
                Value = FromTargets(field.Type, remaining),
                Consequential = true,
                Note = $"cleared by the removal of {target.ToShortString()}",
            });
        }

        // Children first so a parent's removal never finds a dangling subtree.
        if (isEntity)
        {
            foreach (var descendant in Descendants(target).Skip(1).Reverse())
            {
                foreach (var component in ComponentsOf(descendant).Reverse())
                {
                    plan.Add(new Planned { Kind = OpKind.RemoveComponent, Target = component.Id, Consequential = true, Note = "cascade" });
                }

                plan.Add(new Planned { Kind = OpKind.RemoveEntity, Target = descendant.Id, Consequential = true, Note = "cascade" });
            }

            foreach (var component in ComponentsOf(_entities[target]).Reverse())
            {
                plan.Add(new Planned { Kind = OpKind.RemoveComponent, Target = component.Id, Consequential = true, Note = "cascade" });
            }
        }

        // Entities that joined the set by cascade go too, deepest first, each with its components.
        var own = isEntity ? Descendants(target).Select(static d => d.Id).ToHashSet() : [];
        foreach (var grown in set.Where(id => _entities.ContainsKey(id) && !own.Contains(id)).OrderByDescending(Depth))
        {
            foreach (var component in ComponentsOf(_entities[grown]).Reverse())
            {
                plan.Add(new Planned { Kind = OpKind.RemoveComponent, Target = component.Id, Consequential = true, Note = "cascade" });
            }

            plan.Add(new Planned { Kind = OpKind.RemoveEntity, Target = grown, Consequential = true, Note = "cascade" });
        }

        return new Planned { Kind = isEntity ? OpKind.RemoveEntity : OpKind.RemoveComponent, Target = target, Note = note };
    }

    private int Depth(ElementId id)
    {
        var depth = 0;
        var guard = 0;
        while (_entities.TryGetValue(id, out var entity) && !entity.Parent.IsEmpty && guard++ < 1024)
        {
            depth++;
            id = entity.Parent;
        }

        return depth;
    }

    /// <summary>Grows a removal set by the holder and everything that goes with it. True when the set changed.</summary>
    private bool Grow(HashSet<ElementId> set, ElementId holder)
    {
        var grew = false;
        if (_entities.TryGetValue(holder, out var holderEntity))
        {
            foreach (var descendant in Descendants(holder))
            {
                grew |= set.Add(descendant.Id);
                foreach (var component in ComponentsOf(descendant))
                {
                    grew |= set.Add(component.Id);
                }
            }
        }
        else if (_components.TryGetValue(holder, out var holderComponent) && _entities.TryGetValue(holderComponent.Owner, out var ownerEntity))
        {
            // A component is part of its entity: cascading from a component takes the entity.
            foreach (var descendant in Descendants(ownerEntity.Id))
            {
                grew |= set.Add(descendant.Id);
                foreach (var child in ComponentsOf(descendant))
                {
                    grew |= set.Add(child.Id);
                }
            }
        }
        else
        {
            grew |= set.Add(holder);
        }

        return grew;
    }

    private static IEnumerable<ElementId> Targets(Value value) => value switch
    {
        RefValue r when !r.IsNone => [r.Target],
        ListValue or SetValue or ArrayValue => ((IEnumerable<Value>)((value as ListValue)?.Items ?? (value as SetValue)?.Items ?? (value as ArrayValue)?.Items ?? []))
            .OfType<RefValue>().Where(static r => !r.IsNone).Select(static r => r.Target),
        BagValue bag => bag.Entries.Select(static pair => pair.Value).OfType<RefValue>().Where(static r => !r.IsNone).Select(static r => r.Target),
        _ => [],
    };

    private static Value FromTargets(FieldType type, IReadOnlyList<ElementId> targets)
    {
        if (type.Kind == FieldKind.Ref)
        {
            return targets.Count == 0 ? RefValue.None : new RefValue(targets[0]);
        }

        var refs = targets.Select(static t => (Value)new RefValue(t)).ToArray();
        return type.Kind == FieldKind.Set ? new SetValue(refs) : new ListValue(refs);
    }

    // ---------------------------------------------------------------- execution

    private int Execute(Planned item, Resident actor, LayerId layer, Guid batch, List<ElementId> createdEntities, List<ElementId> createdComponents)
    {
        // A draft opinion about a shared element is an overlay: the shared value does not move until promotion.
        var overlayOnly = layer.IsDraft && BornIn(item.Target) != layer && item.Kind != OpKind.Notice;
        switch (item.Kind)
        {
            case OpKind.SetField:
            {
                var fields = FieldsOf(item.Target)!;
                var before = fields.Get(item.FieldId);

                // A context value merges with the other names here, at execution, so two provides in one tick both land.
                var after = item.Key is { } name ? WithContext(before as MapValue ?? MapValue.Empty, name, item.Value) : item.Value!;
                if (Equals(before, after))
                {
                    return 0;
                }

                var schema = SchemaOf(item.Target)!;
                var field = schema.Field(item.FieldId)!;
                Record(OpKind.SetField, item.Target, item.FieldId, before, after, actor, layer, batch, item.Note);
                if (overlayOnly)
                {
                    return 1;
                }

                fields.Set(item.FieldId, after);
                if (field.IsRelation)
                {
                    Relations.Set(item.Target, item.FieldId, Targets(after));
                }

                if (item.Target == Root && item.FieldId == EntitySchema.NameField)
                {
                    Name = (after as StringValue)?.Item;
                }

                // A new parent means two children lists change. Both are chronicled so replay is exact.
                if (_entities.ContainsKey(item.Target) && item.FieldId == EntitySchema.ParentField)
                {
                    var oldParent = before is RefValue { IsNone: false } old ? old.Target : ElementId.Empty;
                    var newParent = after is RefValue { IsNone: false } fresh ? fresh.Target : ElementId.Empty;
                    if (!oldParent.IsEmpty && oldParent != newParent)
                    {
                        WriteChildren(oldParent, c => c.Where(t => t != item.Target).ToArray(), actor, layer, batch, item.Target);
                    }

                    if (!newParent.IsEmpty && newParent != oldParent)
                    {
                        WriteChildren(newParent, c => [.. c, item.Target], actor, layer, batch, item.Target);
                    }
                }

                return 1;
            }

            case OpKind.AddEntity:
            {
                var entity = new Entity { Id = item.Target, Fields = item.Fields!.Clone() };
                Take(item.Target, entity.Fields);
                _entities[item.Target] = entity;
                _born[item.Target] = layer;
                createdEntities.Add(item.Target);
                Relations.Set(item.Target, EntitySchema.ParentField, [entity.Parent]);
                Record(OpKind.AddEntity, item.Target, 0, null, FieldsMap(entity.Fields), actor, layer, batch, item.Note);

                // A shared entity joins its parent's children at once. A draft-born one joins on promotion,
                // so shared lists never name an element other residents cannot see.
                if (!layer.IsDraft)
                {
                    var parent = _entities[entity.Parent];
                    WriteChildrenUnchecked(parent, [.. parent.Children, item.Target]);
                    RecordConsequentialChildren(parent.Id, actor, layer, batch, item.Target);
                    return 2;
                }

                return 1;
            }

            case OpKind.RemoveEntity:
            {
                if (overlayOnly)
                {
                    Record(OpKind.RemoveEntity, item.Target, 0, null, null, actor, layer, batch, item.Note);
                    return 1;
                }

                var entity = _entities[item.Target];
                Record(OpKind.RemoveEntity, item.Target, 0, FieldsMap(entity.Fields), null, actor, layer, batch, item.Note);
                RemoveElement(item.Target);
                return 1;
            }

            case OpKind.AddComponent:
            {
                var component = new Component
                {
                    Id = item.Target,
                    Owner = item.Owner,
                    SchemaName = item.SchemaName!,
                    Major = item.Major,
                    Minor = item.Minor,
                    Fields = item.Fields!.Clone(),
                    Schema = Schemas.Latest(item.SchemaName!, item.Major),
                };
                Take(item.Target, component.Fields);
                _components[item.Target] = component;
                _born[item.Target] = layer;
                createdComponents.Add(item.Target);
                foreach (var field in component.Schema?.Fields.Where(static f => f.IsRelation) ?? [])
                {
                    if (component.Fields.Get(field.Id) is { } value)
                    {
                        Relations.Set(item.Target, field.Id, Targets(value));
                    }
                }

                Record(OpKind.AddComponent, item.Target, 0, ComponentHeader(component), FieldsMap(component.Fields), actor, layer, batch, item.Note);
                if (layer.IsDraft)
                {
                    return 1;
                }

                AttachToList(item.Owner, item.Target);
                RecordConsequentialComponents(item.Owner, actor, layer, batch, item.Target);
                return 2;
            }

            case OpKind.RemoveComponent:
            {
                var component = _components[item.Target];
                Record(OpKind.RemoveComponent, item.Target, 0, ComponentHeader(component), null, actor, layer, batch, item.Note);
                RemoveElement(item.Target);
                return 1;
            }

            case OpKind.Notice:
                Record(OpKind.Notice, item.Target, 0, null, null, actor, layer, batch, item.Note ?? string.Empty);
                return 1;

            default:
                return 0;
        }
    }

    private void RecordConsequentialChildren(ElementId parentId, Resident actor, LayerId layer, Guid batch, ElementId child)
    {
        var parent = _entities[parentId];
        Record(OpKind.SetField, parentId, EntitySchema.ChildrenField, null, parent.Fields.Get(EntitySchema.ChildrenField), actor, layer, batch, $"now contains {child.ToShortString()}");
    }

    private void RecordConsequentialComponents(ElementId ownerId, Resident actor, LayerId layer, Guid batch, ElementId component)
    {
        var owner = _entities[ownerId];
        Record(OpKind.SetField, ownerId, EntitySchema.ComponentsField, null, owner.Fields.Get(EntitySchema.ComponentsField), actor, layer, batch, $"now contains {component.ToShortString()}");
    }

    /// <summary>Puts a component at the end of its owner's components list and the relation index.</summary>
    private void AttachToList(ElementId ownerId, ElementId componentId)
    {
        var owner = _entities[ownerId];
        var list = owner.Fields.Get<ListValue>(EntitySchema.ComponentsField) ?? ListValue.Empty;
        owner.Fields.Set(EntitySchema.ComponentsField, new ListValue([.. list.Items, new RefValue(componentId)]));
        Relations.Set(ownerId, EntitySchema.ComponentsField, owner.Components);
    }

    /// <summary>Elements born in a resident's draft that hang under a parent or belong to an owner.</summary>
    internal IEnumerable<ElementId> DraftBornUnder(LayerId draft, ElementId parentOrOwner)
    {
        foreach (var (id, born) in _born)
        {
            if (born != draft)
            {
                continue;
            }

            if (_entities.TryGetValue(id, out var entity) && entity.Parent == parentOrOwner)
            {
                yield return id;
            }
            else if (_components.TryGetValue(id, out var component) && component.Owner == parentOrOwner)
            {
                yield return id;
            }
        }
    }

    private void WriteChildren(ElementId parentId, Func<IReadOnlyList<ElementId>, ElementId[]> transform, Resident actor, LayerId layer, Guid batch, ElementId moved)
    {
        var parent = _entities[parentId];
        var before = parent.Fields.Get(EntitySchema.ChildrenField);
        var after = new ListValue(transform(parent.Children).Select(static t => (Value)new RefValue(t)).ToArray());
        WriteChildrenUnchecked(parent, after.Items.OfType<RefValue>().Select(static r => r.Target).ToArray());
        Record(OpKind.SetField, parentId, EntitySchema.ChildrenField, before, after, actor, layer, batch, $"reparented {moved.ToShortString()}");
    }

    private void WriteChildrenUnchecked(Entity parent, ElementId[] children)
    {
        parent.Fields.Set(EntitySchema.ChildrenField, new ListValue(children.Select(static t => (Value)new RefValue(t)).ToArray()));
        Relations.Set(parent.Id, EntitySchema.ChildrenField, children);
    }

    /// <summary>Removes an element from every index. The caller has already recorded the event and resolved relations.</summary>
    private void RemoveElement(ElementId id)
    {
        Mark(id);
        Relations.ForgetHolder(id);
        _born.Remove(id);
        if (_entities.Remove(id, out var entity))
        {
            var parent = entity.Parent.IsEmpty ? null : _entities.GetValueOrDefault(entity.Parent);
            if (parent is not null)
            {
                WriteChildrenUnchecked(parent, parent.Children.Where(c => c != id).ToArray());
            }

            foreach (var child in ComponentsOf(entity))
            {
                Mark(child.Id);
                Relations.ForgetHolder(child.Id);
                _components.Remove(child.Id);
                _born.Remove(child.Id);
            }
        }

        if (_components.Remove(id, out var component))
        {
            var owner = _entities.GetValueOrDefault(component.Owner);
            if (owner is not null)
            {
                var remaining = owner.Components.Where(c => c != id).ToArray();
                owner.Fields.Set(EntitySchema.ComponentsField, new ListValue(remaining.Select(static t => (Value)new RefValue(t)).ToArray()));
                Relations.Set(owner.Id, EntitySchema.ComponentsField, remaining);
            }
        }

        // Inbound references were cleared by the plan; anything left pointing here is stale and dropped.
        foreach (var stale in Relations.ReferencedBy(id).ToArray())
        {
            var fields = FieldsOf(stale.Holder);
            var current = fields?.Get(stale.FieldId);
            if (current is null || SchemaOf(stale.Holder)?.Field(stale.FieldId) is not { } field)
            {
                continue;
            }

            var kept = Targets(current).Where(t => t != id).ToArray();
            fields!.Set(stale.FieldId, FromTargets(field.Type, kept));
            Relations.Set(stale.Holder, stale.FieldId, kept);
        }
    }

    private static MapValue FieldsMap(FieldSet fields) =>
        new(fields.Values.Select(pair => new KeyValuePair<string, Value>(pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), pair.Value)));

    private static MapValue ComponentHeader(Component component) => new(new Dictionary<string, Value>
    {
        ["schema"] = new StringValue(component.SchemaName),
        ["major"] = new IntValue(component.Major),
        ["minor"] = new IntValue(component.Minor),
        ["owner"] = new RefValue(component.Owner),
    });

    private void Record(OpKind kind, ElementId target, int fieldId, Value? before, Value? after, Resident actor, LayerId layer, Guid batch, string? note)
    {
        var e = Chronicle.Append(new ChronicleEvent
        {
            Tick = Tick,
            Actor = actor.Id,
            Layer = layer,
            Kind = kind,
            Target = target,
            FieldId = fieldId,
            Before = before,
            After = after,
            Batch = batch,
            Note = note,
        });

        var opinion = new Opinion
        {
            Sequence = e.Sequence,
            Tick = e.Tick,
            Author = e.Actor,
            Layer = layer,
            Kind = kind,
            Target = target,
            FieldId = fieldId,
            Before = before,
            After = after,
            Note = note,
        };

        // A notice is history, not a proposal: it never sits in a draft, or undo would pop it.
        if (layer.IsDraft && kind != OpKind.Notice)
        {
            if (_drafts.GetValueOrDefault(actor.Id) is { } draft)
            {
                draft.Add(opinion);
            }
        }
        else if (kind is OpKind.SetField)
        {
            _sessionOpinions[(target, fieldId)] = opinion;
            _sessionHistory.Add(opinion);
        }
        else if (kind is not OpKind.Notice)
        {
            _sessionHistory.Add(opinion);
        }
    }

    // ---------------------------------------------------------------- promotion and undo

    /// <summary>
    /// Moves a draft into the session layer. Each opinion is checked against the session: if another
    /// resident changed the same field after the draft wrote its opinion, the opinion is a conflict and
    /// stays in the draft. Everything else lands, and the report lists both.
    /// </summary>
    public Result<PromotionReport> Promote(ResidentId owner, ResidentId actor)
    {
        if (!_drafts.TryGetValue(owner, out var draft))
        {
            return Result<PromotionReport>.Fail(new HearthError(ErrorCode.NotFound, $"{owner} has no draft to promote."));
        }

        var denied = Can(actor, Scopes.CreatePromote);
        if (!denied.Allowed)
        {
            return Result<PromotionReport>.Fail(denied.ToError("Promoting a draft"));
        }

        var accepted = new List<string>();
        var conflicts = new List<Conflict>();
        var opinions = draft.Opinions.ToArray();
        var born = opinions.Where(o => o.Kind is OpKind.AddEntity or OpKind.AddComponent).Select(o => o.Target).ToHashSet();

        // Pass one: opinions about shared elements.
        foreach (var opinion in opinions)
        {
            if (born.Contains(opinion.Target) || opinion.Kind is OpKind.Notice)
            {
                // Fields of a draft-born element are already live inside the draft; promotion only flips the element.
                if (opinion.Kind == OpKind.SetField)
                {
                    draft.Remove(opinion.Sequence);
                }

                continue;
            }

            var path = PathOf(opinion.Target);
            if (Exists(opinion.Target) && BornIn(opinion.Target) == draft.Id)
            {
                continue;
            }

            if (_sessionOpinions.TryGetValue((opinion.Target, opinion.FieldId), out var other) && other.Author != owner && other.Sequence > opinion.Sequence)
            {
                conflicts.Add(new Conflict(opinion.Target, opinion.FieldId, $"{other.Author} wrote {path} after this draft did", other.Author, other.Sequence));
                continue;
            }

            var landed = opinion.Kind switch
            {
                OpKind.SetField => Commit(new SetField(opinion.Target, opinion.FieldId, opinion.After!) { Note = $"promoted from {owner}'s draft" }, actor, LayerId.Session),
                OpKind.RemoveEntity => Commit(new RemoveEntity(opinion.Target) { Note = $"promoted from {owner}'s draft" }, actor, LayerId.Session),
                OpKind.RemoveComponent => Commit(new RemoveComponent(opinion.Target) { Note = $"promoted from {owner}'s draft" }, actor, LayerId.Session),
                _ => Result<CommitReceipt>.Fail(new HearthError(ErrorCode.ValidationFailed, "Nothing to promote.")),
            };

            if (landed.IsError)
            {
                conflicts.Add(new Conflict(opinion.Target, opinion.FieldId, landed.Error.Message, owner, opinion.Sequence));
                continue;
            }

            draft.Remove(opinion.Sequence);
            accepted.Add(opinion.Describe(path));
        }

        // Pass two: draft-born elements become shared and join their parent's or owner's list.
        // All of them flip first, so a child's parent is already shared when the child is attached.
        var promoter = GetResident(actor) ?? Resident.System;
        var batch = Guid.NewGuid();
        foreach (var element in born.OrderBy(static id => id))
        {
            if (_born.GetValueOrDefault(element) != draft.Id)
            {
                continue;
            }

            _born[element] = LayerId.Session;
            Mark(element);
            if (_entities.TryGetValue(element, out var entity) && _entities.TryGetValue(entity.Parent, out var parent))
            {
                WriteChildrenUnchecked(parent, [.. parent.Children, element]);
                Record(OpKind.SetField, parent.Id, EntitySchema.ChildrenField, null, parent.Fields.Get(EntitySchema.ChildrenField), promoter, LayerId.Session, batch, $"promoted {element.ToShortString()} from {owner}'s draft");
            }
            else if (_components.TryGetValue(element, out var component) && _entities.ContainsKey(component.Owner))
            {
                AttachToList(component.Owner, element);
                var ownerEntity = _entities[component.Owner];
                Record(OpKind.SetField, ownerEntity.Id, EntitySchema.ComponentsField, null, ownerEntity.Fields.Get(EntitySchema.ComponentsField), promoter, LayerId.Session, batch, $"promoted {element.ToShortString()} from {owner}'s draft");
            }

            accepted.Add($"{PathOf(element)} promoted to the session layer");
        }

        foreach (var opinion in opinions.Where(o => o.Kind is OpKind.AddEntity or OpKind.AddComponent))
        {
            draft.Remove(opinion.Sequence);
        }

        return new PromotionReport(accepted.Count, accepted, conflicts);
    }

    /// <summary>Undoes the actor's latest opinion in their draft, or their latest field write in the session.</summary>
    public Result<CommitReceipt> Undo(ResidentId actor)
    {
        if (_drafts.TryGetValue(actor, out var draft) && draft.Opinions.Count > 0)
        {
            var last = draft.Opinions[^1];
            draft.Remove(last.Sequence);
            switch (last.Kind)
            {
                case OpKind.SetField when BornIn(last.Target) == draft.Id && last.Before is not null:
                    FieldsOf(last.Target)!.Set(last.FieldId, last.Before);
                    Record(OpKind.SetField, last.Target, last.FieldId, last.After, last.Before, _residents[actor], draft.Id, Guid.NewGuid(), "undo");
                    break;
                case OpKind.SetField:
                    Record(OpKind.Notice, last.Target, last.FieldId, null, null, _residents[actor], draft.Id, Guid.NewGuid(), "undo");
                    break;
                case OpKind.AddEntity or OpKind.AddComponent when Exists(last.Target) && BornIn(last.Target) == draft.Id:
                    foreach (var stale in draft.Opinions.Where(o => o.Target == last.Target).ToArray())
                    {
                        draft.Remove(stale.Sequence);
                    }

                    return Commit(last.Kind == OpKind.AddEntity ? new RemoveEntity(last.Target) : new RemoveComponent(last.Target) with { Note = "undo" }, actor, draft.Id);
                default:
                    Record(OpKind.Notice, last.Target, last.FieldId, null, null, _residents[actor], draft.Id, Guid.NewGuid(), "undo");
                    break;
            }

            return new CommitReceipt(Guid.Empty, Chronicle.LastSequence, Chronicle.LastSequence, 1, [], []);
        }

        var latest = _sessionHistory.LastOrDefault(o => o.Author == actor && o.Kind == OpKind.SetField);
        return latest is null
            ? Result<CommitReceipt>.Fail(new HearthError(ErrorCode.NotFound, $"{actor} has nothing to undo."))
            : Commit(new SetField(latest.Target, latest.FieldId, latest.Before ?? RefValue.None) with { Note = "undo" }, actor, LayerId.Session);
    }

    // ---------------------------------------------------------------- replay

    /// <summary>
    /// Applies chronicled events exactly as the Keeper did, without validation. State at sequence N
    /// plus the events after it reproduces state at any later sequence.
    /// </summary>
    public Result Replay(IEnumerable<ChronicleEvent> events)
    {
        foreach (var e in events)
        {
            Tick = Math.Max(Tick, e.Tick);
            switch (e.Kind)
            {
                case OpKind.SetField:
                {
                    var fields = FieldsOf(e.Target);
                    if (fields is null)
                    {
                        break;
                    }

                    var before = fields.Get(e.FieldId);
                    if (e.After is null)
                    {
                        fields.Remove(e.FieldId);
                    }
                    else
                    {
                        fields.Set(e.FieldId, e.After);
                    }

                    if (SchemaOf(e.Target)?.Field(e.FieldId) is { IsRelation: true })
                    {
                        Relations.Set(e.Target, e.FieldId, e.After is null ? [] : Targets(e.After));
                    }

                    if (_entities.ContainsKey(e.Target) && e.FieldId == EntitySchema.ParentField && before is RefValue { IsNone: false } old)
                    {
                        var oldParent = _entities.GetValueOrDefault(old.Target);
                        if (oldParent is not null && oldParent.Children.Contains(e.Target))
                        {
                            WriteChildrenUnchecked(oldParent, oldParent.Children.Where(c => c != e.Target).ToArray());
                        }
                    }

                    if (e.Target == Root && e.FieldId == EntitySchema.NameField)
                    {
                        Name = (e.After as StringValue)?.Item;
                    }

                    break;
                }

                case OpKind.AddEntity:
                {
                    var map = (e.After as MapValue)?.Entries.ToDictionary(pair => int.Parse(pair.Key, System.Globalization.CultureInfo.InvariantCulture), pair => pair.Value)
                        ?? [];
                    var entity = new Entity { Id = e.Target, Fields = new FieldSet(map) };
                    Take(e.Target, entity.Fields);
                    _entities[e.Target] = entity;
                    _born[e.Target] = e.Layer.IsDraft ? e.Layer : LayerId.Session;
                    Relations.Set(e.Target, EntitySchema.ParentField, [entity.Parent]);
                    var parent = _entities.GetValueOrDefault(entity.Parent);
                    if (parent is not null && !e.Layer.IsDraft)
                    {
                        WriteChildrenUnchecked(parent, [.. parent.Children, e.Target]);
                    }

                    break;
                }

                case OpKind.RemoveEntity:
                    RemoveElement(e.Target);
                    break;

                case OpKind.AddComponent:
                {
                    var header = (e.Before as MapValue)?.Entries.ToDictionary(static pair => pair.Key, static pair => pair.Value) ?? [];
                    var map = (e.After as MapValue)?.Entries.ToDictionary(pair => int.Parse(pair.Key, System.Globalization.CultureInfo.InvariantCulture), pair => pair.Value) ?? [];
                    var schemaName = (header.GetValueOrDefault("schema") as StringValue)?.Item ?? "unknown";
                    var major = (int)((header.GetValueOrDefault("major") as IntValue)?.Item ?? 0);
                    var owner = (header.GetValueOrDefault("owner") as RefValue)?.Target ?? ElementId.Empty;
                    var component = new Component
                    {
                        Id = e.Target,
                        Owner = owner,
                        SchemaName = schemaName,
                        Major = major,
                        Minor = (int)((header.GetValueOrDefault("minor") as IntValue)?.Item ?? 0),
                        Fields = new FieldSet(map),
                    Schema = Schemas.Latest(schemaName, major),
                };
                Take(e.Target, component.Fields);
                _components[e.Target] = component;
                    _born[e.Target] = e.Layer.IsDraft ? e.Layer : LayerId.Session;
                    if (!e.Layer.IsDraft && _entities.ContainsKey(owner))
                    {
                        AttachToList(owner, e.Target);
                    }

                    foreach (var field in component.Schema?.Fields.Where(static f => f.IsRelation) ?? [])
                    {
                        if (component.Fields.Get(field.Id) is { } value)
                        {
                            Relations.Set(e.Target, field.Id, Targets(value));
                        }
                    }

                    break;
                }

                case OpKind.RemoveComponent:
                    RemoveElement(e.Target);
                    break;
            }

            if (e.Layer.IsDraft)
            {
                if (_drafts.TryGetValue(e.Actor, out var draft))
                {
                    draft.Add(new Opinion { Sequence = e.Sequence, Tick = e.Tick, Author = e.Actor, Layer = e.Layer, Kind = e.Kind, Target = e.Target, FieldId = e.FieldId, Before = e.Before, After = e.After, Note = e.Note });
                }
            }
            else if (e.Kind is OpKind.SetField)
            {
                var opinion = new Opinion { Sequence = e.Sequence, Tick = e.Tick, Author = e.Actor, Layer = e.Layer, Kind = e.Kind, Target = e.Target, FieldId = e.FieldId, Before = e.Before, After = e.After, Note = e.Note };
                _sessionOpinions[(e.Target, e.FieldId)] = opinion;
                _sessionHistory.Add(opinion);
            }

            Chronicle.Append(e);
        }

        return Result.Ok();
    }

    /// <summary>Events queued for replication since the last take.</summary>
    public IReadOnlyList<ChronicleEvent> TakeReplicationBatch()
    {
        var batch = _replicationQueue.ToArray();
        _replicationQueue.Clear();
        return batch;
    }
}

/// <summary>
/// The world as one resident sees it: the shared state with their own draft on top. A draft-born
/// element is visible only here; a draft opinion shadows the shared value of a field.
/// </summary>
public sealed class WorldView
{
    internal WorldView(World world, ResidentId viewer)
    {
        World = world;
        Viewer = viewer;
    }

    public World World { get; }

    public ResidentId Viewer { get; }

    public Layer? Draft => World.Draft(Viewer);

    /// <summary>True when the element is shared or was born in the viewer's own draft, and the draft does not propose removing it.</summary>
    public bool IsVisible(ElementId id)
    {
        var born = World.BornIn(id);
        if (born.IsDraft && !(Draft?.Id == born))
        {
            return false;
        }

        return Draft?.Opinions.Any(o => o.Target == id && o.Kind is OpKind.RemoveEntity or OpKind.RemoveComponent) != true;
    }

    /// <summary>The field as this viewer sees it: their draft's latest opinion, else the shared value.</summary>
    public Result<Value> Read(ElementId holder, int fieldId)
    {
        var draft = Draft;
        for (var i = (draft?.Opinions.Count ?? 0) - 1; i >= 0; i--)
        {
            var opinion = draft!.Opinions[i];
            if (opinion.Target == holder && opinion.FieldId == fieldId && opinion.Kind == OpKind.SetField)
            {
                return opinion.After ?? Result<Value>.Fail(new HearthError(ErrorCode.NotFound, "The draft removed this value."));
            }
        }

        return World.Read(holder, fieldId);
    }

    public IEnumerable<Entity> VisibleChildren(Entity entity) =>
        World.Children(entity).Where(e => IsVisible(e.Id)).Concat(DraftBornUnder(entity.Id).Select(World.GetEntity).OfType<Entity>());

    /// <summary>The components of an entity this viewer sees: the shared ones and the ones born in their draft.</summary>
    public IEnumerable<Component> VisibleComponents(Entity entity) =>
        World.ComponentsOf(entity).Where(c => IsVisible(c.Id)).Concat(DraftBornComponentsOf(entity.Id).Select(World.GetComponent).OfType<Component>());

    public IEnumerable<Entity> VisibleDescendants(ElementId root)
    {
        if (!World.TryGetEntity(root, out var start) || !IsVisible(root))
        {
            yield break;
        }

        var stack = new Stack<Entity>();
        stack.Push(start);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            yield return current;
            var children = VisibleChildren(current).ToArray();
            for (var i = children.Length - 1; i >= 0; i--)
            {
                stack.Push(children[i]);
            }
        }
    }

    private IEnumerable<ElementId> DraftBornUnder(ElementId parent)
    {
        var draft = Draft;
        return draft is null ? [] : World.DraftBornUnder(draft.Id, parent).Where(id => World.GetEntity(id) is not null);
    }

    private IEnumerable<ElementId> DraftBornComponentsOf(ElementId owner)
    {
        var draft = Draft;
        return draft is null ? [] : World.DraftBornUnder(draft.Id, owner).Where(id => World.GetComponent(id) is not null);
    }

    /// <summary>The viewer's proposed changes as text, in order. A diff before it is a change.</summary>
    public IReadOnlyList<string> DraftSummary()
    {
        var draft = Draft;
        return draft is null
            ? []
            : draft.Opinions.Select(o => o.Describe(World.PathOf(o.Target) is { Length: > 0 } path ? path : o.Target.ToShortString())).ToArray();
    }
}
