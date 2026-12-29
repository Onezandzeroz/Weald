---
title: "ADR 0003: Schema-first entity model"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0003: Schema-first entity model

**Status.** Proposed.

## Context

FrooxEngine keeps its component definitions in compiled C#. A saved record stores an assembly-qualified type name such as `FrooxEngine.MeshRenderer`, and one sub-document per field keyed by the C# field name, each with its own UUID ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)). Loading depends on those exact types and names existing. The result is a system where the engine's code and the content are welded together:

- The real-time protocol "assumes that both clients have the same version of the code" [Verified].
- Builders wire field to field, which the wiki calls "the #1 conceptual hurdle" [Verified].
- Reuse happens by duplication. There is no prefab with tracked overrides.
- The only safe handle to an object is its position in a tree, so reorganising a world breaks things.

The prior-art research ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md)) points to three remedies with a track record: protobuf's field-number discipline for version tolerance, OpenUSD's composition arcs for reusable and overridable structure, and Flecs and Bevy relationships for typed references.

## Decision

1. **Entities, not slots.** Every element has a permanent 128-bit ID. Names resolve to IDs at compile time. Renaming and moving break nothing.
2. **Schemas are data.** Every component type, native or user-made, has a versioned schema with stable numeric field IDs. Native schemas are emitted by a source generator. User schemas travel with the content. Replication, persistence, Threshold and the inspector all read the same schema.
3. **Field IDs are forever.** Add-only within a major version. Removed fields are reserved.
4. **Relations replace field pointers.** References point to entities, to components by interface, or to assets. Each relation declares kind, target type, cardinality and what happens when the target disappears.
5. **Prototypes are the one reuse mechanism.** A Prototype is an encapsulated entity subtree with parameters, events, actions and affordances. Instances hold overrides as data. Structural edits are legal overrides. Prototypes may offer variants and declare sockets.
6. **Layers hold opinions.** Base, session and per-resident draft layers. Promotion moves opinions into the session layer.
7. **One canonical form and one content hash** per structure. Layout is never content.
8. **Migrate, never break.** Records declare the engine range they accept. A migration chain runs on load. Unknown components go dormant and keep their bytes.
9. **Modules with explicit exports.** No global lookups across module boundaries.

## Consequences

- Mixed client versions join one session. The Resonite lockout becomes a non-event.
- "Who references this?" becomes a constant-time query in every tool.
- Forge and agent residents read and write structure as Kindling text, because text is a projection of the canonical form.
- Threshold derives tool schemas from Prototypes with no glue.
- The design costs more up front than slots and fields. The schema meta-schema, the source generator and the migration tooling are Phase 1 work.
- Overriding semantics have to be exact. Unity's nested prefabs and Godot's scene inheritance show what vague rules do to users' trust.

## Alternatives considered

- **Slots and components as in FrooxEngine, with names for fields.** Simple and proven. It welds code to content and keeps field-level wiring.
- **A pure ECS.** Excellent for simulation, hostile to user inspection and in-VR editing. Hearth keeps an entity tree and gains ECS-style dirty propagation inside the reactive core.
- **CRDTs for all state.** Right for authoring, wrong for simulation. Authoring edits merge; simulation state is owned.

## References

- [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md)
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md)
- [Clean data model prior art](../07-appendix/research-reports/05-clean-data-model-prior-art.md)
