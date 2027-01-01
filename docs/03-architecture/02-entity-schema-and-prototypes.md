---
title: "Entity, schema and Prototypes"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Entity, schema and Prototypes

This document defines what a Hearth world is made of. It answers three complaints you raised about Neos: disorganised slot trees, hidden dependencies between objects, and references that break when things move. The short answer is that Hearth keeps the entity tree and adds four things Neos never had: **schemas as data**, **typed relations**, **Prototypes with tracked overrides**, and **layers**.

## Entities

An **entity** is the successor to the Slot. It holds an identity, a parent, a local transform, an active flag, a name, tags and an ordered list of components. Entities nest into a tree. Avatars, panels, gadgets, particles, agents' personas and the permission policy are all entities.

**Identity is permanent.** Every element has a 128-bit ID that combines a millisecond timestamp with 80 random bits. Clients mint IDs without coordination, two clients never collide, and IDs sort by creation time, which makes diffs and logs readable. An ID survives save, load, copy into a package and re-import. Hot paths use dense runtime handles; the ID is the persistent form.

**Names are for people.** A name is a label inside its parent's scope. The compiler resolves a name in Kindling to an ID once, at compile time. Renaming an entity changes no reference. Moving it changes no reference. This one rule removes a whole class of Neos breakage, where the only safe handle was a position in a tree.

## Schemas as data

A **schema** describes a component type: its fields with stable numeric IDs, its events, its actions, its ports, the capabilities it needs and how editors should present it.

```mermaid
flowchart LR
    S["Schema: versioned, stored as data"]
    C["Component instance"]
    E["Entity"]
    W["Wire format"]
    P["Persistence"]
    T["Threshold tools"]
    ED["Inspector and Studio"]

    S -->|"typed by"| C
    C -->|"attached to"| E
    S -->|"field IDs"| W
    S -->|"field IDs"| P
    S -->|"derived tool schema"| T
    S -->|"generated UI"| ED
```

Native components and user-authored ones share this path. A native component such as `AudioSource` is written in C#, and a source generator emits its schema into the assembly at build time. An Ember is authored in world and its schema lives in the content. At runtime the kernel sees no difference. The replication layer, the persistence layer, Threshold and the inspector all read the same schema.

*As built, Phase 1.* A native component is one class under `kernel/Hearth.Kernel/Native/`: its name and minor versions, each field's ID, type, default, replication policy, unit, relation and hint, and its ports, all as attributes on constants. `Hearth.SchemaGen`, a Roslyn source generator the kernel references only as it compiles, emits each schema as the JSON the registry registers and each field's name beside its ID, so the schema, the IDs the kernel reads and the names it looks up cannot drift. The seven schemas are kept as golden files under `specs/entity-schema/native/`, and a test holds the generated text to them byte for byte and their fingerprints to their recorded values.

**Field IDs are forever.** The wire and the saved format address fields by ID. A schema may add fields and may mark a field reserved. It may not reuse an ID or remove one within a major version. This is the protobuf discipline, and it is what lets a client one minor version behind join a session: unknown fields arrive, get preserved and get written back untouched.

**Schemas carry semantics for machines.** Each field has a type, a default, a unit where one applies, a replication policy and a hint. Each schema may declare affordances: `grasp`, `sit`, `open`, `read`. Threshold turns these into tool descriptions with no hand-written glue. This is the concrete meaning of "the world explains itself".

## Types

| Category | Members | Notes |
|---|---|---|
| Values | Bool, Int, Float, String, enums, Color, Vector, Quaternion, Duration, Time | Strings and asset references are value types everywhere. ProtoFlux's split between `ValueWrite<string>` and `ObjectWrite<string>` has no equivalent. |
| Collections | List, Map, Set | Replicated containers whose elements have IDs. Lists merge as sequences under concurrent authoring. |
| Assets | `Asset<T>` for meshes, textures, audio, animations | Content-addressed references. See [Persistence](05-persistence-records-and-assets.md). |
| Relations | `Ref<T>` | Typed edges. The next section covers them. |

## Relations replace field pointers

In Resonite you wire a field to a field. "References point to fields (members), not components or slots," the wiki says, and ranks the idea as the top hurdle for newcomers. Hearth references **entities, components by interface, and assets**. A relation is a first-class edge with four declared properties.

| Property | Values | Effect |
|---|---|---|
| Kind | child, component, link, interface, owner, asset | Tells tools and agents what the edge means |
| Target type | An entity type, a component interface, or an asset type | Checked at compile time and at network decode |
| Cardinality | one, many, ordered | Decides the container |
| On target removed | clear, cascade, error | No dangling references. Ever. |

The kernel keeps a reverse index for every relation. "Who references this?" is a constant-time lookup in every editor and in every agent's tool. A builder can select a Prototype and see every instance that depends on it before changing it.

Interface references bind by capability. A lamp may declare `input switch: any IToggle` instead of naming a specific button Prototype. Anything that implements `IToggle` plugs in. Modules stay decoupled because they depend on interfaces, not on each other's internals.

## Prototypes

Neos had one mechanism for reuse: duplicate. A builder copied a gadget, changed it, and the copies drifted. Unity has prefabs, and prefabs have their own trap: you cannot reparent inside an instance, and nested overrides confuse everyone. OpenUSD has the best answer found in this research, and Hearth adopts it in simplified form.

A **Prototype** is a reusable, encapsulated entity subtree with an exposed interface.

```
prototype Mug {
  description "A grabbable mug that can be filled"
  param capacity: Volume = 350 ml
  param tint: Color = #f2ece3
  event onSip
  action fill(Volume)

  affordance grasp: any hand
  affordance drink

  entity Body {
    mesh: glb "mug-body"          // asset, content-addressed
    material: Ceramic { tint: param tint }
    collider: ConvexHull
    grabbable { holdPose: Grip.Cylinder }
  }
  entity Liquid {
    mesh: Mesh.cylinder
    material: Liquid { level: ember Level.fillFraction }
  }
  ember Level { ... }
}
```

The syntax is a sketch. `specs/kindling` will define the grammar. The ideas matter more than the keywords.

- **Parameters** are the settings an instance may override.
- **Events and actions** are how other behaviours talk to the Prototype without reaching inside.
- **Affordances** are the machine-readable summary of what the thing is for.
- **The body** is an ordinary entity tree. It can include other Prototypes.

**Everything is a Prototype.** A world is a Prototype whose body is the scene. An avatar is a Prototype with a rig. A panel is a Prototype built from UI components. An agent's persona is a Prototype holding its charter reference, its memory scopes and its behaviour settings.

### Instances and overrides

An **instance** takes its structure from a Prototype and adds its own **overrides**. An override is one edit, stored as data on the instance: which property of which entity, and what value. When the Prototype changes, every instance recomputes, and every override survives. Structural edits are legal overrides too. Adding a child, removing one, or reparenting one inside an instance works, because the instance records the operation rather than copying the tree. Insertion points are explicit: a Prototype may declare **sockets**, named placeholders where instances add content.

Each instance chooses how it follows its Prototype. **Tracking** instances follow new compatible versions. **Pinned** instances stay on one content hash. A builder editing a Prototype in a live session sees every tracking instance update on the spot.

#### As built, 2027-01-01

The kernel carries this model in its own terms; the text above is what it is for.

- **A Prototype is an entity with a `core.prototype` component.** The component holds `parameters`, each with its tagged default, `sockets`, a map from a name to a body path, and `affordances`. The body is the entity subtree under it. The Prototype's ports are an Ember's: an Ember on the body compiles to a schema with events and actions as any Ember does, and runs in each instance on its own.
- **An instance is an entity with a `core.instance` component**: the Prototype it names, whether it tracks, and the snapshot a pinned instance keeps. Its children are the body materialised: ordinary entities whose ids are derived from the instance's id and each one's source, so a copy keeps its entity across recomputes and everything downstream sees ordinary entities. Each carries `instanceOf`, a link that cascades, and `bodyPath`. The instance entity takes the Prototype root's place and keeps its own transform.
- **A path names an element of a body** by its names from the root, `Frame/Shelf`. A name shared by siblings is told apart by six characters of its source, `Shelf#1a2b3c`, which follows the element wherever it moves.
- **An override is one `core.override` component on the instance**: an `op` of `set`, `remove`, `move` or `add`, the `path` it is about, and for a set the fields it writes, each by name with its tagged value; an entity's field is named as it is and a part's by its schema's short name, `toggle.isOn`. A `move` names the new parent and an index; an `add` names a socket or a path and the Prototype placed there. One edit is one component: chronicled, replicated, inspected and undone like any other.
- **A resident's edit inside an instance is captured at the front door.** A field write, a reparenting or a removal on a materialised element lands as it was made and is recorded as an override beside it. The system's writes are not captured: they are the world running. What no override can say is refused with the reason: a bare element or part added under an instance, a derived part removed, a list or a mark written.
- **A tracking instance recomputes in the tick its Prototype changes.** The body is read from the Prototype, the overrides are applied to it, and only what differs is written. A field follows the Prototype when the instance still holds what it was last given; a field the instance's own logic moved is left alone unless an override sets it. A pinned instance reads its body from its snapshot, which is the Prototype's body as text, hashed as a Prototype is.
- **The front door admits a body whole.** A change may attach to, hang under or write a field of an element an earlier change in the same set creates; the system may put an entity's children in another order; and nothing may be done in a set to what an earlier change of it removes.

Variants are built as above. Their text in Kindling, and modules, are the rest of slice 3's third milestone.

### Variants

A Prototype may offer **variants**: named option sets such as `theme: warm | cool | mono`. A variant is a layer of opinions over the base. An instance selects a variant and may still override individual fields. Themes for a whole UI ship as one variant set instead of a hundred duplicated panels.

#### As built, 2027-01-01

A variant is an entity under the Prototype's root carrying `core.variant`, a group and a name, with `core.override` components of its own: the same records an instance keeps. It is no part of the body. A Prototype names a default per group, an instance chooses one per group, and a group left out, or one whose choice the Prototype no longer offers, takes the default. The variants an instance takes are laid over its body before its own overrides, and what they set counts as the base the instance was given, so an instance's override wins while it stands and returns to the variant's value when withdrawn. A pinned instance snapshots the body with its variants applied.

## Layers

A **layer** is a named set of edits, and an **opinion** is one edit inside a layer. Every session has three kinds of layer.

| Layer | Who writes | Purpose |
|---|---|---|
| Base | Nobody, during the session | The saved world as loaded |
| Session | Every resident with build rights | Shared live edits. Ordinary building happens here. |
| Draft, one per resident | Its owner | Proposals. Others may preview a draft as a ghost overlay. |

Stronger layers win. A resident sees the base, then the session layer, then their own draft on top. **Promotion** moves opinions from a draft into the session layer. Conflicts surface as a list with reasons, and the promoter resolves each one.

Layers buy four things at once.

1. **Multi-user building with proposals.** An agent or a person works in a draft. Nothing shared changes until someone promotes it.
2. **Undo.** Removing an opinion is an undo. Each resident has an undo stack over their own opinions.
3. **Review.** A draft is a diff before it is a change. Forge presents its work this way.
4. **Orderly conflict resolution.** Concurrent edits to the same collection inside one layer merge as sequences. Edits across layers resolve by strength, and the loser is listed rather than dropped.

## Modules

A **module** is a package of Prototypes, schemas and assets with a manifest. A world is a root module plus the modules it imports. Imports are pinned by content hash and declare what they export. Nothing is global. A variable lives in its module, and another module reaches it only through an exported parameter, event or action.

This replaces the dynamic-variable namespace that Neos builders used for global lookups. Those lookups were the usual source of hidden dependencies: change a name in one gadget and another across the room stops working, with no error. A linter in Hearth rejects reach-ins into another module, and Studio shows the dependency graph between modules on demand.

## Canonical form and content hashes

Structure has one **canonical form**. IDs are sorted by a fixed rule, map keys are ordered, floats print in shortest round-trip notation, and layout, timestamps and view state are left out. Two hashes are taken from it. A **record's hash** is the digest of its text: a version of a world is identified by it, a save is checked against it, and a world loaded from it must print back to it. A world's **content hash** is the identity of its state, and it is kept rather than recomputed.

*As built, Phase 1.* The content hash is the root of a trie over the shared state. Every entity and every component is a leaf, found by the nibbles of its ID's hash and then of the ID itself, through sixteen-way nodes. A leaf is the SHA-256 of the element's part of the canonical document; the root joins the two tries with the world's root ID and name. A field set reports its own writes to the world that took it in, and the world marks the elements it adds, removes or promotes, so a change rewrites its own leaf and the nodes above it and nothing else, and a read with nothing changed costs nothing. Because the shape follows from the set of IDs alone, a world hashes the same however it was built, and two tries can be walked side by side to name the elements where two worlds differ, which a session will use to find what a returning participant missed. Drafts are not shared state and have no leaves.

| Use | How the hash helps |
|---|---|
| Prototype identity | A Prototype *is* its hash plus a version label |
| "Is this instance modified?" | Compare canonical forms. No heuristic flags, so no false "modified" states |
| Diffs | Diff two canonical forms as text |
| Compiled code | Embers compile once per hash and cache |
| Packages | Integrity check on import |
| Model prompts | Stable context prefixes make provider prompt caching hit |

## Migration, never breakage

A saved record carries the format version it was written in, the engine range it accepts and the list of schema versions it uses. On load the kernel runs three steps.

1. **Format migration.** Each format version registers an upgrade to the next.
2. **Schema migration.** Each schema may register a chain of pure functions from older versions. Each has tests.
3. **Dormancy.** A component whose schema the build does not know goes **dormant**. Its bytes are preserved exactly. It renders as a ghost in the editor and takes no part in simulation. A later build that knows the schema wakes it with nothing lost.

A frozen **corpus** of real content sits in the repository. Every pull request loads the whole corpus. Any load failure blocks the merge. Content created today will still load in five years, or the build does not ship.

## The chronicle

Every mutation in a session is an event in the **chronicle**: sequence number, tick, actor, layer, target, before and after. The Keeper appends, participants subscribe, and agents query "what changed since sequence N". Two consequences follow.

- **Agents catch up.** A resident that was asleep reads a summary of what it missed.
- **Replay.** State at sequence N plus events after it reproduces state at any later sequence. The time-scrubbing debugger in Studio is a view over the chronicle, not a separate recording.

## Shapes

A Prototype may carry **shape** blocks. A shape holds a script in Sculta's modelling language and a list of parameters. The script is the source of truth and is stored as canonical text. The mesh is a derived asset, keyed by the script hash, the parameter values and the engine version, and it enters the content-addressed store like any import. A Shape component's schema exposes its parameters, so the inspector draws handles for them and Threshold derives tools from them without glue. [Native modelling: Chisel](10-modelling-with-chisel.md) has the details.

## What an agent sees

The same model serves agents. Threshold lists the Prototypes in a module with their parameters, events and affordances as tool schemas. An agent reads "Mug: grasp with any hand, drink, fill(volume), emits onSip" and can act on it with no human-written adapter. See [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md).

## Where to read next

- [Behaviour system](03-behaviour-system.md) for Embers and Kindling.
- [Replication and sessions](04-replication-and-sessions.md) for how layers and opinions travel.
- [Persistence, records and assets](05-persistence-records-and-assets.md) for packages and the asset store.
- Decision [0003: schema-first entity model](../06-decisions/0003-schema-first-entity-model.md).
