---
title: "Prior art for a clean platform"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# Prior art for a clean platform

This document distils the design research behind Hearth's data model, behaviour system and replication. It condenses the prior-art report on clean data models ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md)) and keeps that report's labels: [Verified] means a primary source was read, [Secondary] means a single secondary source, [Inferred] means synthesis. If you are designing one part of Hearth, read the matching section here and then the rule it feeds in the closing table.

## Visual programming

**Blender Geometry Nodes** separates two socket families [Verified]. Data-flow sockets pass geometry from node to node. Field sockets describe a per-element value that the engine evaluates lazily against a context, resolved by zone nodes such as For-Each. Any chain that describes a value instead of transporting it needs no wire, which removes most edges. Node groups auto-generate their input and output interfaces, and a whole graph wraps into one Modifier on an object: one removable, copyable component.

**Unreal Blueprints** layer an impulse model on dataflow and ship extraction as a first-class operation [Verified]. Collapse to Function creates a typed entry point, Collapse to Macro creates an insertable template with wildcard pins, and Blueprint Interfaces let actors call each other without hard references. Spaghetti gets refactored because the language makes refactoring cheap.

**LabVIEW in the wild** is the canonical field study. Whitley and Blackwell followed real LabVIEW programmers in 2001 and found they did not reason visually; they leaned on textual and algebraic secondary notation beside the graph [Verified]. Names, proximity, grouping and comment boxes carry the meaning. A dataflow language that erases those cues forces look-ahead reading and produces the classic spaghetti figures.

**vvvv VL** is the closest shipping proof that graph and text can be projections of one artifact [Verified]. Patches persist as `.vl` source files that also render as node graphs through a VS Code extension.

**Automatic layout**: ELK's layered algorithm implements Sugiyama's five phases with port-aware routing and more than 140 options; dagre is the lighter default [Verified]. For editors with typed ports, ELK is the state of the art. No peer-reviewed study of in-VR node-graph layout was found.

## Text and graph duality

**ProtoGraph** is the direct precedent, and it is one-way [Verified]. The community language compiles `.pg` text into ProtoFlux nodes inside records. Its documentation states it "mirrors ProtoFlux 1 to 1" and runs only as fast as the ProtoFlux VM. Text goes in, nodes come out, nothing returns. Hearth's requirement is the reverse direction: one canonical model with both projections.

**JetBrains MPS** shows the shape [Verified]. It has no parser: the AST is the stored program, and text, tables and diagrams are projections that edit the same model. Newer MPS bundles a Projectional Agent Toolkit so AI agents read and write models directly [Secondary].

**Blockly** is the negative result [Verified]. Generation runs strictly from blocks to a code string with no re-parse, so editing the generated code orphans the blocks.

**Strype**, King's College London's frame-based Python editor, keeps visual structure and textual bodies with round-trip-correct save and load [Verified]. The middle ground works for novices.

**IEC 61131-3** defines two textual and two graphical languages with shared semantics; conversion between them is semantic, not a round-trip [Verified]. A formal DRAKON-to-text round-trip system was not found in the literature.

**Node-RED** stores flows as JSON, exposes them over an admin API, and its Projects feature puts flows under Git [Verified]. Subflows are reusable node instances whose implementation is itself a flow. Graph as versionable, diffable data is proven here.

## Declarative and reactive UI

**Unity UI Toolkit** pairs UXML and USS with runtime bindings, and Unity 6.2 added world-space UI Documents that make it usable for VR panels [Verified]. Teams still default to uGUI for runtime VR because of ecosystem maturity [Secondary].

**Meta Interaction SDK** solves the panel problem once: curved and flat canvases built from mesh plus render texture, with pointable ray and poke interaction [Verified]. Interaction and layout are components independent of the visual backend, so one panel works flat, curved or hand-attached.

**VRChat's uGUI plus Udon** is the cautionary case [Verified]. A world UI needs a render camera and an event camera per canvas, and every UI event is wired into Udon by hand. Udon cannot bind UI Toolkit, so the pipeline stays locked to uGUI.

**VRChat expression menus** show the pattern to generalise [Verified]. Declarative menu definitions drive synced parameters and animator layers. The menu is data and the behaviour is data, and it works. Hearth generalises exactly this inversion.

**AUIT**, the Adaptive User Interfaces Toolkit for XR, expresses placement of world-fixed elements as declarative adaptability constraints tied to user context [Verified].

**Immediate mode** GUI is fast for programmers, but with no retained tree there is nothing to replicate or live-edit [Inferred]. It is the wrong default for shared UI, and fine for debug overlays.

## Scene composition

**OpenUSD** has the strongest composition model found [Verified]. Six arcs (sublayers, references, payloads, inherits, variantSets, special references) carry a total recursive strength ordering, LIVERPS. Opinions in stronger layers override weaker ones non-destructively, and variantSets select variants while piercing composition encapsulation. Hearth's Prototypes, overrides and variants adopt this in simplified form.

**Unity nested prefabs** forbid reparenting inside an instance, variants cannot change insertion points, and revert and apply across nesting levels confuse builders [Verified]. Field-level override tracking without structural editing rights makes nesting a trap.

**Godot scene inheritance** shares sub-resources unless made unique, propagates base changes late or not at all, and produces broken parent states that need manual repair [Verified]. Community guidance is to avoid the feature.

**Roblox Packages** mark nested packages as modified when they are not, and AutoUpdate was at times ignored [Verified]. A heuristic modified flag cannot be trusted. Whether an instance is modified must be derived from content hashes [Inferred].

**Flecs and Bevy** encode relations as typed, queryable pairs [Verified]. Flecs stores (relation, target) pairs in the ECS core; Bevy shipped general Entity Relationships in 0.16 with Relationship and RelationshipTarget traits, and cascading delete is declarative. This is the answer to naked field pointers.

**Second Life linksets** group prims under one root, and inventory items are atomically copyable records [Secondary]. A minimal but useful prototype model.

## Replication

**FrooxEngine sync** is the incumbent [Verified]. Slots and components own typed sync members, and every element has a 64-bit RefID global to the session. The host holds the authoritative copy, clients apply locally and send delta batches, and conflicts resolve by version numbers. Fast data uses lossy streams, and save and network share one encoding. The problems a successor must fix: version-number conflict handling, RefID fragility under renames, and the assumption that both clients run the same code [Verified model, Inferred problem list].

**Roblox** proves that server authority and interest management layer onto a replicated model without breaking its everything-is-data property [Verified]. Clients report inputs only, and StreamingEnabled streams instances by region so a client holds partial state.

**Overwatch's ECS netcode**, the GDC 2017 talk, separates authoritative simulation state from cosmetic replicated state, with deterministic simulation and favour-the-shooter rollback [Verified].

**Snapshot and delta compression** is the canon: delta against the last acknowledged baseline, quantization, smallest-three quaternion packing [Verified], a lineage going back to Quake 3 [Secondary].

**CRDTs** (Yjs, Automerge, Loro) converge without coordination and keep full history; tombstone and memory overhead is the cost [Verified]. Fit for Hearth: collaborative authoring of content and graph edits under concurrency and unreliable links, never high-frequency transform state [Inferred].

## Sandboxing and versioning

**Luau's sandbox** is the most mature documented model [Verified]: remove `io` and `package`, neuter `os` and `debug`, ban bytecode load and `string.dump`, read-only builtins, per-script fresh globals, interrupt-based termination. Second Life is adopting Luau as SLua.

**Udon** is a whitelisted bytecode interpreter whose known escape came through an underlying Unity engine bug, not through the VM [Verified]. The lesson: engine bindings are part of the trusted computing base and need audit and version pinning.

**LSL and Mono** capped scripts at fixed memory ceilings, 16 KB then 64 KB [Verified]. Predictability starved complex applications. Budget per behaviour, sized for real applications [Inferred].

**Minecraft datapacks** declare `min_format` and `max_format` since 1.21.9, and the loader migrates [Verified]. Content declaring the engine range it accepts is proven at enormous scale.

**Adapton, Salsa and signals** give the evaluation strategy [Verified]: dirty-marking plus demand-driven memoization, with red-green verification in Salsa's case. The combination for graphs: compile once to cached bytecode and memoize pure subtrees [Inferred].

## Avatar standards

**VRM 1.0** is a glTF 2.0 avatar layer [Verified]: required Humanoid and Meta nodes, optional FirstPerson, Expressions and LookAt, companion extensions for MToon materials, spring bones and node constraints, and a defined execution order from LookAt through Expressions, Constraints and SpringBone. **VRMA** is its companion animation format, referencing the normalized humanoid skeleton [Verified structure, details Secondary]. **VRChat parameters** sync through an Expression Parameters asset into networked parameters and animator layers, with menus as data [Verified]. ARKit blendshapes and Oculus visemes are the de-facto face rigs [Secondary].

## The fifteen design rules

Report 05 closes with fifteen ranked rules. The table keeps each rule's evidence label and adds where Hearth applies it.

| # | Rule | Evidence | Where Hearth applies it |
|---|---|---|---|
| 1 | One canonical model, many projections; text is a printer and parser of the same model | MPS, ProtoGraph, Blockly [Inferred, grounded] | [Behaviour system](../03-architecture/03-behaviour-system.md) |
| 2 | Field IDs are forever: add-only, reserved on removal, old clients degrade instead of refusing | protobuf discipline [Verified] | [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) |
| 3 | Content hash everything; layout is not content | Roblox false-modified bugs, Node-RED [Inferred] | Canonical form and content hashes |
| 4 | Overrides are data, opinions are layered; structural operations are legal overrides | USD, Unity's gap [Inferred] | Prototypes and layers |
| 5 | References are typed relations with cascade rules, checked at load and at decode | Flecs [Inferred] | Relations replace field pointers |
| 6 | Implicit dataflow for values; explicit wires only for transport and events | Blender, Blueprints [Inferred] | Signals and handlers |
| 7 | Refactor operators are part of the language | Blueprints [Verified] | Collapse to Ember and inline |
| 8 | Three sync channels over one data model | FrooxEngine, Overwatch, Quake 3 [Inferred] | [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| 9 | CRDT for authoring, authority for simulation | Yjs and Loro fit analysis [Inferred] | Layer merges in replication |
| 10 | UI is a synced component tree with bindings, styles and a solved panel primitive | Meta ISDK, VRChat menus [Inferred] | [UI framework](../03-architecture/06-ui-framework.md) |
| 11 | Sandbox the whole stack; bindings are in the trusted base | Luau pattern, Udon escape [Verified lesson] | The Ember VM |
| 12 | Migrate, never break: records carry an accepted engine range | Minecraft, protobuf [Inferred] | Migration, never breakage |
| 13 | Compile graphs to cached bytecode; evaluate with dirty marking and memoization | Adapton, Salsa [Verified mechanisms] | Execution in the behaviour system |
| 14 | Secondary notation is data; auto-layout is a core service | LabVIEW, ELK [Verified principle] | The graph projection |
| 15 | Interoperate at the edges: VRM in, published schema docs | VRM, protobuf docs [Verified standards] | The Phase 3 importer and avatar docs |

The research left three gaps, all marked "not found" in the report: a peer-reviewed study of in-VR graph layout, a formal DRAKON-to-text round-trip, and a canonical graph-hashing standard. Hearth treats the hashing gap as its own to fill, and the canonical form section of the entity model is where.

```mermaid
flowchart TB
    M["One canonical model"] --> G["Graph projection in VR and Studio"]
    M --> T["Kindling text form"]
    M --> S["Scene tree and inspector"]
    G -->|"edit"| M
    T -->|"edit"| M
    S -->|"edit"| M
```

## Where to read next

- [Behaviour system: Embers and Kindling](../03-architecture/03-behaviour-system.md) - rules 1, 6, 7, 13 and 14 at work.
- [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) - rules 2, 3, 4, 5 and 12.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md) - rules 8 and 9.
- [Decision 0003: schema-first entity model](../06-decisions/0003-schema-first-entity-model.md) - the recorded decision behind rule 2.
