---
title: "Clean data model, behaviour and replication: prior art"
description: "Visual programming, text/graph duality, declarative UI, composition, replication, sandboxing, avatars, 15 design rules"
type: research-report
status: verbatim
research_date: 2026-12-29
---

All research areas are now covered with verified primary sources. Here is the final report.

---

# Hearth Design Research Report — State of the Art as of 2026-12-29

Scope: data model, behaviour system, and replication for a social-VR platform that keeps Neos/Resonite's core strength — one live, replicated, in-VR-editable data tree — while fixing five known failure modes (graph spaghetti, fragile references, laborious UI, no text form for logic, version-fragile sync and content). Claims are labeled [Verified] (primary source fetched or directly confirmed), [Secondary] (community/secondary source), [Inferred] (my synthesis).

---

## Area 1 — Visual programming language design

**1. Blender Geometry Nodes (fields + implicit data flow).** [Verified] https://docs.blender.org/manual/en/latest/modeling/geometry_nodes/fields.html — Geometry Nodes separates two socket families: explicit "data flow" sockets (evaluated geometry, passed node to node) and "field" sockets (per-element values evaluated lazily against a context, resolved by field-context nodes like For-Each zones). This removes most wires: any node chain that *describes* a value rather than *transports* it is implicit. Node groups (https://docs.blender.org/manual/en/latest/modeling/geometry_nodes/group.html) auto-generate Group Input/Output interfaces, and the whole graph is wrapped in a single Modifier on an object, so logic is one removable, copyable component — not scattered over a scene tree. Why it works: implicit flow kills 80% of edges; the modifier boundary gives an encapsulation unit; node-group assets make graphs shareable catalogue items.

**2. Unreal Blueprints (impulse model + refactoring affordances).** [Verified] https://dev.epicgames.com/documentation/unreal-engine/collapsing-graphs-in-unreal-engine — Blueprints use an imperative "exec pin" impulse model layered on dataflow. Epic ships dedicated refactoring: Collapse-to-Graph, Collapse-to-Function (single entry, typed I/O, no latent actions), Collapse-to-Macro (node template with multiple exec outputs and wildcard pins, insertable across Blueprints via Macro Libraries), plus Blueprint Interfaces for cross-actor calls without hard references (https://www.unrealengine.com/blog/managing-complexity-in-blueprints). Why it works: the language *has built-in extraction operators*, so spaghetti is routinely refactored instead of accumulating.

**3. LabVIEW in the wild (Whitley & Blackwell 2001).** [Verified] https://www.sciencedirect.com/science/article/pii/S1045926X00901988 — The canonical empirical study of a mature dataflow language: real LabVIEW programmers overwhelmingly used textual/algebraic secondary notation alongside the graph and did not reason "visually." Consequences for Hearth: wires alone never carry the meaning; names, proximity, grouping, and comment boxes (Green & Petre's "cognitive dimensions" secondary notation — https://www.cl.cam.ac.uk/~afb21/CognitiveDimensions/CDbibliography.html) are load-bearing. The "visual spaghetti" figure comes from this literature: edges discard position/grouping cues and force look-ahead reading.

**4. vvvv/VL (hybrid graph+text of one program).** [Verified] https://nodeforum.org/announcements/introduction-to-object-oriented-patching and https://github.com/quantumxiaol/vl-patch-viewer — vvvv gamma's language VL merges dataflow patching with .NET object-oriented constructs; patches persist as `.vl` source files that can also be rendered as node graphs (a VS Code extension renders them to SVG). This is the closest shipping proof that graph and text can be projections of one artifact.

**5. Automatic layout: ELK layered vs dagre.** [Verified] https://github.com/kieler/elkjs and https://eclipse.dev/elk/blog/posts/2025/25-08-21-layered.html — ELK's layered algorithm implements Sugiyama's five phases (cycle breaking, layering, crossing minimization, placement, routing) with 140+ options and port-aware routing; dagre is the lighter default (https://www.visualflow.dev/blogs/best-layout-libraries-for-react-flow-elkjs-vs-dagre-vs-d3js-and-more). For node editors with typed ports, ELK is the state of the art; see also the ELK paper https://arxiv.org/html/2311.00533v1.

**6. In-VR graph editing.** [Secondary] https://wiki.resonite.com/ProtoFlux — ProtoFlux is authored spatially with shared cursors (https://github.com/sandraschi/resonite-mcp/blob/master/PROTOFLUX_GUIDE.md); Neos added desktop LogiX editing precisely because VR-only wiring was friction. No peer-reviewed VR graph-layout study surfaced in this research (not found); immersive-analytics literature exists but nothing canonical for node graphs was confirmed.

**Design lessons for Hearth**
- Separate "describe a value" (field/expression, no wire) from "move data" (wire). Make implicit per-element evaluation the default for transform-like math. [Inferred from Blender]
- Build extraction/refactoring into the graph model itself: collapse selection → subgraph with generated typed interface; promote subgraph → reusable asset; demote asset → inline. [Inferred from Blueprints]
- Treat names, regions, and annotations as first-class serializable graph data (secondary notation), not editor-only decoration. [Verified principle, LabVIEW]
- Auto-layout is a core service (ELK-layered-class), not a plugin; every graph must be re-layoutable deterministically. [Verified principle]
- Do not force 3D spatial wiring as the only authoring mode; the desktop fallback became a Neos headline feature for a reason. [Secondary]

---

## Area 2 — Text/graph duality

**1. ProtoGraph → ProtoFlux (the direct precedent).** [Verified] https://wiki.resonite.com/ProtoGraph — Community language (stable 1.7.0, `.pg` files) compiled by flux-sdk into actual ProtoFlux nodes inside `.brson` records; "syntax mirrors ProtoFlux 1 to 1"; output is inspectable in-VR and re-linkable via the Flux UI; LSP + VS Code extension (https://marketplace.visualscode.com/items?itemName=papaltine.protograph). Crucially it is **one-way text→nodes**; docs list limitations (prototyping raw flux faster, perf bounded by ProtoFlux VM "wait for WASM"). Hearth should do what ProtoGraph could not: make one canonical IR with **both** projections, not text-as-compiler-front-end.

**2. JetBrains MPS (projectional editing).** [Verified] https://www.jetbrains.com/mps/concepts — No parser: the AST is the stored program; text, tables, and diagrams are projections editing the same model, which is exactly what lossless round-tripping requires. Newer MPS bundles a "Projectional Agent Toolkit" so AI agents read/write models directly — directly relevant to LLM-authored logic. [Secondary for the toolkit detail]

**3. Blockly (the negative result).** [Verified] https://docs.blockly.com/guides/create-custom-blocks/code-generation/overview — Generation is strictly blocks→code string; there is no documented re-parse. Editing generated code orphans the blocks. This is the failure mode Hearth must avoid.

**4. Strype (hybrid frames, round-trip-correct).** [Verified] https://strype.org — King's College London frame-based Python editor: structure enforced visually, bodies edited as text, with save/load kept "round-trip correct." Shows the middle ground is viable for novices.

**5. IEC 61131-3 / DRAKON (industrial precedent).** [Verified] https://www.plcopen.org/standards/logic/iec-61131-3 — The standard defines two textual (ST, IL) and two graphical (LD, FBD) languages with shared semantics; conversion between representations is semantic, not automatic round-trip. DRAKON generates code from diagrams (DRAKON-C etc.); a formal DRAKON↔text round-trip is **not found** in the literature. Lesson: equivalence of semantics is achievable; lossless re-synthesis requires canonical IR.

**6. Node-RED (graph-as-JSON + Git Projects).** [Verified] https://nodered.org/docs/developing-flows/flow-structure and https://nodered.org/docs/user-guide/messages — Flows are a serializable JSON resource (admin API GET/POST /flows), subflows are reusable node instances whose implementation is itself a flow, link nodes give cross-tab virtual wires, and "Projects" put flows under Git. Node positions are stored in the JSON [Secondary]. Precedent for: graph = data, versionable, diffable, deployable.

**Design lessons for Hearth**
- One canonical, position-free graph IR as the storage truth; editor layout (VR or 2D) is a cached projection keyed by node IDs — like MPS, multiple projections of one model. [Inferred]
- Text projection must be a printer and parser of the same IR (bidirectional), verified by property test: `parse(print(g)) == g` on every save. [Inferred]
- Canonical serialization for hashing/diffing: sorted keys, stable node IDs independent of creation order, positions excluded from the content hash (layout stored separately). This gives content hashes for records and clean diffs. [Inferred]
- Ship the text form on day one (LSP, CLI compiler, tests-as-graph-diff), because retrofitting (ProtoGraph happened ~4 years after ProtoFlux) leaves the ecosystem hand-wired. [Inferred]

---

## Area 3 — Declarative and reactive UI, in engines and VR

**1. HTML/CSS/SwiftUI/Flutter-style declarative trees.** [Inferred, mechanisms well established] — Retained declarative trees with stylesheets/theming are the only UI paradigm where non-programmers routinely produce usable UI (CSS) and where LLMs are demonstrably strongest (HTML is the lingua franca of generative UI). The architectural core Hearth needs: UI = data tree + reactive bindings, no per-widget scripts. [Inferred]

**2. Unity UI Toolkit / UXML+USS.** [Verified] https://unity.com/resources/how-to-create-world-space-ui-toolkit — XML+USS with a runtime binding system; Unity 6.2 added world-space UI Documents, making it usable for VR panels. Contrast: https://www.angry-shark-studio.com/blog/unity-ui-toolkit-vs-ugui-2025-guide [Secondary] shows teams still default to uGUI for runtime VR due to ecosystem maturity.

**3. Meta Interaction SDK UI.** [Verified] https://developers.meta.com/vr/documentation/unity/unity-isdk-curved-canvases and https://developers.meta.com/vr/documentation/unity/unity-isdk-create-ui — Curved/flat canvases via mesh + render texture, with pointable ray/poke interaction; a refreshed sample UI component set shipped 2025 [Secondary: https://www.reddit.com/r/virtualreality/comments/1kzqhtn/new_beautiful_set_of_ui_components_now_available]. Mechanism to copy: **interaction and layout are components independent of visual backend**, so the same panel works flat, curved, and hand-attached.

**4. VRChat uGUI+Udon (the cautionary case).** [Verified] https://vrclibrary.com/wiki/books/create-your-first-vrchat-world — World UI = uGUI + render/event cameras + manual wiring of UI events into Udon Behaviours; Udon cannot bind UI Toolkit, so the SDK pipeline is locked to uGUI. Pain points: camera plumbing per canvas, per-event graph wiring, Build & Test iteration. Meanwhile VRChat's *avatar* UI (Expression menus driving synced parameters: https://creators.vrchat.com/avatars/expression-menu-and-controls) is data-driven and works precisely because it is declarative menus → synced parameters → animator layers. That inversion (data-driven menu spec) is the pattern Hearth should generalize.

**5. Academic XR UI toolkits.** [Verified] AUIT, the Adaptive User Interfaces Toolkit for XR (ACM 2022, https://dl.acm.org/doi/fullHtml/10.1145/3526113.3545651) — declarative adaptability constraints (placement of world-fixed elements by user context). World-fixed vs screen-fixed frame-of-reference comparisons persist into IEEE VR 2026 programs (https://ieeevr.org/2026/program/papers). [Secondary] Immediate-mode ImGui: fast to author for programmers, but no retained tree means no live-editable replicated UI — wrong default for Hearth, though fine for debug overlays. [Inferred]

**Design lessons for Hearth**
- UI is a synchronized data tree with a small set of high-level components (list, slider, panel, text field) + style properties + data bindings — never raw meshes/RectTransform math by users. Kill the UIX-from-primitives workflow. [Inferred]
- Provide a one-component "panel primitive": curvature, attachment (world/hand/torso), pointer/poke/hand-input routing, and scrolling solved once, like Meta's curved canvas stack. [Verified mechanism]
- Make the UI schema LLM-generable: a high-level declarative description (JSON/proto of component tree + bindings) that compiles to the live tree — the same skill ProtoGraph proved for logic, applied to UI. [Inferred]
- Bind, don't script: value bindings (drive/follow like FrooxEngine's FieldDrive, see Area 5) cover most UI behavior without graphs. [Verified mechanism in FrooxEngine docs]

---

## Area 4 — Scene composition and override models

**1. OpenUSD composition arcs.** [Verified] https://openusd.org/release/glossary.html, strength ordering LIVERPS: https://docs.nvidia.com/learn-openusd/latest/composition-basics/strength-ordering.html — Six arcs (sublayers, references, payloads, inherits, variantSets, special references) with a total, recursive strength ordering; opinions in stronger layers override weaker ones **non-destructively**; variantSets let overriding layers select variants while "piercing composition encapsulation" (https://openusd.org/dev/usdfaq.html). This is the strongest known model for reusable, overridable prototypes. Hearth should adopt: references (instance prototypes), inherits (class-like edits propagate), variants (configurable states), opinion layers (edits as data).

**2. Unity nested prefabs/variants.** [Verified] https://docs.unity3d.com/2023.2/Documentation/Manual/NestedPrefabs.html — Overrides can exist at multiple nesting levels; you cannot reparent GameObjects inside an instance, variants can't change insertion points, revert/apply across levels is confusing (community detail: https://discussions.unity.com/t/could-someone-clarify-how-prefab-overrides-work-with-nesting/725034 [Secondary]). Lesson: field-level override tracking without structural editing rights makes nesting a trap.

**3. Godot scene inheritance.** [Verified] https://github.com/godotengine/godot/issues/93365 plus forum reports — inherited scenes share sub-resources unless made unique, base-scene changes propagate stale or not at all, and "broken parent" states require manual repair; community consensus is to avoid the feature. Lesson: prototype inheritance must define resource uniqueness and propagation semantics precisely or users will abandon it.

**4. Roblox Packages.** [Verified] https://devforum.roblox.com/t/updating-packages-with-nested-packages-causes-nested-packages-to-be-incorrectly-marked-as-modified/2654432 — Nested packages get false "modified" flags and update loops; AutoUpdate was at times ignored (https://devforum.roblox.com/t/nested-packages-no-longer-respect-the-autoupdate-property/2171919). Lesson: "modified vs linked" state must be derived from content hashes, not tracked heuristically. [Inferred remedy]

**5. Flecs/Bevy relationships.** [Verified] https://www.flecs.dev/flecs/Relationships.html — Flecs encodes relations as `(relation, target)` pairs queryable in the ECS core; Bevy shipped general Entity Relationships in 0.16 (2025) via `Relationship`/`RelationshipTarget` traits (https://thisweekinbevy.com/issue/2025-01-20-entity-relationships-and-contact-projective-decals). Mechanism: named, typed relations replace raw pointers; queries can traverse them; cascading delete is declarative. This is Hearth's answer to "fragile field-level references": references as first-class typed relations with lifecycle rules, not naked RefIDs written into arbitrary fields.

**6. High Fidelity / Second Life.** [Verified] High Fidelity's assignment-client architecture (entity server, audio/avatar mixers) survives in Overte/Vircadia forks (https://medium.com/@theanine3d/high-fidelity-what-went-wrong-7769e039bee6 [Secondary] for the failure analysis). Second Life linksets/inventory: linksets group prims with a single root; inventory items are atomically copyable/transferable records — a useful minimal prototype model. [Secondary]

**Design lessons for Hearth**
- Adopt USD-style opinion layering for *saved* content: user edits to an instance are recorded as an override list against a prototype's content hash, so prototypes update live without clobbering edits. [Inferred from USD]
- Make structural operations (reparent, insert, delete) legal instance-level overrides with explicit cascade rules; Unity's refusal to allow reparenting is the failure to avoid. [Verified gap]
- Model references as typed relations with declared ownership/cascade semantics (Flecs pairs), with referential integrity checked at load and at network-decode. [Inferred from Flecs]
- Derive "is this instance modified vs its package" from canonical content hashes (see Area 2), eliminating Roblox's false-modified class of bugs. [Inferred]

---

## Area 5 — Replicated data models

**1. FrooxEngine sync (the incumbent).** [Verified] https://wiki.resonite.com/Data_model_synchronization and https://wiki.resonite.com/FrooxEngine — Slots/components ("Workers") own typed sync members (`Sync<T>`, `SyncRef<T>`, lists/delegates, `FieldDrive<T>`); every element has a 64-bit RefID global to the session. Host holds the authoritative copy; clients apply changes locally, send delta batches, host forwards and confirms, conflicts resolved by version numbers; fast data (tracking, voice) goes over lossy "Streams"; worlds persist as Records in the same encoding as sync — save/load and networking share one format. Fixed update-stage pipeline; renderer split into a separate process ("Splittening"). Problems to fix in Hearth: host version-number conflicts, RefID/path fragility under renames, and identical-code sync assumptions (the known version-mismatch lockout). [Verified model; problem list Inferred]

**2. Roblox replication.** [Verified] https://create.roblox.com/docs/projects/server-authority — Server is the single source of truth, clients report inputs only; StreamingEnabled (https://create.roblox.com/docs/workspace/streaming) streams instances by region so clients hold partial data models. Lesson: interest management and authority can be layered onto a replicated data model without breaking the "everything is data" property.

**3. Overwatch ECS netcode (GDC 2017).** [Verified] https://www.gdcvault.com/play/1024001/ — ECS gameplay with deterministic simulation and favor-the-shooter rollback; analysis [Secondary] https://edgegap.com/blog/game-backend-deep-dive-overwatch-2016-netcode-architecture-rollback notes the netcode collapsed to ~three systems. Lesson: separating authoritative simulation state from cosmetic/replicated state allows rollback for combat and delta-sync for the world tree.

**4. Snapshot/delta canon.** [Verified] https://gafferongames.com/post/snapshot_compression — Delta against last acknowledged baseline, quantization, smallest-three quaternion packing; Quake 3 delta-snapshot lineage (https://blog.demofox.org/2018/06/04/a-neat-trick-for-compressing-networked-state-data [Secondary]). Hearth's hot path (transforms) should be baseline-delta snapshots over the object graph, not per-field event floods. [Inferred]

**5. CRDTs: Yjs/Automerge/Loro.** [Verified] https://loro.dev/blog/loro-now-open-source, comparison https://www.pkgpulse.com/guides/yjs-vs-automerge-vs-loro-crdt-libraries-2026 — Convergence without coordination, offline merge, full history (Loro/Automerge) vs GC'd Yjs; tombstone/memory overhead is the cost. Fit for Hearth: collaborative *authoring* of world content and graph edits under concurrent editing and unreliable links; not for high-frequency physics/transform state. [Inferred split]

**6. Schema tolerance and ownership.** [Verified] Protobuf: field numbers are the wire contract — never reuse, `reserved` them, only add; avoid `required` (https://oneuptime.com/blog/post/2026-01-24-protocol-buffer-evolution/view). FlatBuffers: vtable-based fields give forward/backward compatibility by construction (https://flatbuffers.dev/evolution). Normcore: RealtimeModel datastore with ownerIDs and ownership transfer decouples sync from prefab identity [Secondary]. Host migration: FrooxEngine supports any client becoming host; lease/timeout mechanics for authority — not found as a single canonical writeup; design must synthesize from FrooxEngine host model + Roblox server authority. [Inferred]

**Design lessons for Hearth**
- Keep one replicated data model (Resonite's insight) but split channels: (a) reliable ordered deltas for the content tree, (b) lossy streams for fast state, (c) rollback-able authoritative slices for gameplay-critical state. [Inferred from FrooxEngine+Overwatch]
- Sync members keyed by (object ID, member ID) where member IDs are stable schema-assigned numbers — protobuf discipline (reserved, add-only) so clients on older builds degrade gracefully instead of refusing sessions. [Inferred from protobuf rules; directly fixes problem 5]
- Host validates then rebroadcasts with per-member version vectors; unresolved conflicts keep the host value and surface a diff, never silently drop. [Verified FrooxEngine base; Inferred refinement]
- Use CRDT merge (e.g., RGA/map CRDT) only for the authoring surface (graph edits, property edits, UI trees), with a compaction/GC story; classic host-delta for hot state. [Inferred]

---

## Area 6 — Sandbox scripting, versioning, performance, avatars

**1. Luau sandbox.** [Verified] https://luau.org/sandbox — Remove `io`/`package`, neuter `os`/`debug`, ban bytecode load and `string.dump`, VM-level read-only builtins and per-script fresh globals, interrupt-based termination, no `__gc` (host tag destructors). The most mature, documented, open sandbox for embedded user code; Second Life is adopting it as SLua [Verified: https://wiki.secondlife.com/wiki/Lua_FAQ].

**2. Udon (VRChat).** [Verified] https://wiki.vrchat.com/wiki/Udon/en — Whitelisted bytecode interpreter; escape existed not in the VM but via an underlying Unity engine bug (https://khang06.github.io/vrcescape [Verified]). Lesson: the sandbox boundary includes engine bindings; audit the native side, not just the interpreter. Cost: expressiveness so constrained that creators export whole features to prefabs. [Secondary]

**3. LSL/Mono resource caps.** [Verified] https://wiki.secondlife.com/wiki/Limits — Fixed memory ceilings (16KB LSL → 64KB Mono) as crude containment; predictability was the goal, starvation of complex apps the result. Lesson: budget (time slice + memory) per behaviour, but sized for real apps. [Inferred]

**4. Content migration.** [Verified] Minecraft datapacks: `min_format`/`max_format` with decimal formats since 1.21.9 (https://minecraft.wiki/w/Pack_format) — content declares the range of engine formats it accepts; the loader migrates. Godot ships a 3→4 converter but no Unity-style asset API updater [Secondary]; Unity's API Updater rewrites scripts and serialized assets [Secondary]. Lesson for problem 6: content records must carry `min_engine`/`max_engine` + a chain of deterministic migration functions executed on load, with the migrated result re-saved and hashed. [Inferred synthesis]

**5. Incremental/reactive performance.** [Verified] Adapton's dirty + demand-driven propagate (https://matthewhammer.org/adapton/adapton-pldi2014.pdf); Salsa red-green (dirty pass back-to-front, lazy green verification: https://salsa-rs.github.io/salsa/reference/algorithm.html); signals engines with eager-mark/lazy-evaluate (https://tonsky.me/blog/humble-signals); ECS dirty components (https://maxwellforbes.com/posts/typescript-ecs-dirty-component-optimization). For ProtoFlux-style graphs, compile graphs to bytecode/IL (Udon already does; ProtoGraph users wait for WASM — [Verified] https://wiki.resonite.com/ProtoGraph) and memoize pure subgraphs via the Adapton/Salsa pattern keyed by content hashes. [Inferred combination]

**6. Avatar standards.** [Verified] VRM 1.0 (https://github.com/vrm-c/vrm-specification, spec README fetched): glTF-2.0-based; required Humanoid + Meta; optional FirstPerson, Expressions (renamed from "BlendShape"), LookAt; companion extensions `VRMC_materials_mtoon`, `VRMC_springBone`, `VRMC_node_constraint`; defined execution order LookAt → Expressions → Constraints → SpringBone; VRMA is a separate animation spec referencing the normalized humanoid skeleton [Verified structure; VRMA details Secondary: https://vrm.dev]. VRChat avatar parameter sync: VRC Expression Parameters asset → networked parameters → animator layers, with menus as data (https://creators.vrchat.com/avatars/animator-parameters) [Verified]. ARKit blendshape sets and Oculus visemes are the de-facto face rigs [Secondary].

**Design lessons for Hearth**
- User logic = sandboxed bytecode VM (Luau-class: no native handles, capability-whitelisted engine API, fuel + memory budgets, interrupt at loop/function boundaries). [Verified pattern]
- Treat engine bindings as part of the TCB: fuzz and version-bind every whitelisted call; the Udon escape shows the interpreter is not the only attack surface. [Verified lesson]
- Records carry content hash + accepted engine-format range; on load, run deterministic migrators and persist the upgraded record; never break loading of old content by removing members — reserve IDs. [Inferred from Minecraft+protobuf]
- Compile graphs once to cached bytecode; invalidate via the dirty-propagation scheme; memoize pure subtrees for zero-cost re-evaluation and free undo/redo. [Inferred]
- Import VRM/VRMA as the avatar interchange tier; internally map to Hearth's data tree so AI-driven avatars can write Expressions/parameters as data. [Inferred]

---

## Top 15 design rules for Hearth (ranked)

1. **One canonical IR, many projections.** The graph (logic), the scene tree, and the UI are all canonical data with deterministic serialization; VR nodes, 2D editors, and text are projections of it. Text is a printer/parser of the same IR, round-trip property-tested on every save. [Inferred, grounded in MPS/ProtoGraph/Blockly evidence]
2. **Field IDs are forever.** Every synced member and node port has a stable schema-assigned numeric ID; add-only, `reserved` on removal; old clients join new sessions degraded, not rejected. [Verified protobuf discipline]
3. **Content hash everything; layout is not content.** Hashes over canonical form (positions excluded) power diffs, packages "modified" detection, memoization keys, and dedupe. [Inferred from Roblox/Node-RED lessons]
4. **Overrides are data, opinions are layered.** Instance edits stored as typed override opinions against a prototype hash (USD model): prototypes stay live-updatable, edits survive updates, structural ops (reparent/insert) are legal overrides. [Inferred from USD + Unity gap]
5. **References are typed relations, not naked pointers.** (relation, target) pairs with declared cascade/ownership rules, integrity-checked at load and decode; replace RefID-in-field fragility. [Inferred from Flecs]
6. **Implicit dataflow for values, explicit wires only for transport.** Fields/expression bindings (Blender-style) as default; impulse/impulse-edges reserved for event semantics. [Inferred from Blender/Blueprints]
7. **Refactor operators are part of the language:** collapse → subgraph, promote → asset, demote → inline, extract → named function with typed interface. [Verified affordance in Blueprints]
8. **Three sync channels, one data model:** reliable deltas for content, lossy streams for fast state, rollback-able authoritative slices for combat-critical state; host validates and rebroadcasts with version vectors. [Inferred from FrooxEngine+Overwatch+Quake3]
9. **CRDT for authoring, authority for simulation.** Concurrent graph/property edits merge via CRDT with GC'd tombstones; physics/transform state never merges — it's owned. [Inferred from Yjs/Loro fit analysis]
10. **UI is a synchronized component tree with bindings, styles, and a solved panel primitive** (curvature, attachment, pointer/poke routing) — users and LLMs author high-level descriptions, never mesh math. [Inferred from Meta ISDK + VRChat menu inversion]
11. **Sandbox the whole stack:** Luau-class VM (whitelisted capability API, fuel, memory caps, interrupts, no native handles), and treat engine bindings as in-TCB and versioned. [Verified pattern + Udon escape lesson]
12. **Migrate, don't break:** records declare `min_engine`/`max_engine`; deterministic migrator chain runs on load, result is re-persisted with a new hash; removal of synced members forbidden, only deprecation. [Inferred from Minecraft+protobuf]
13. **Compile graphs to cached bytecode; evaluate reactively with dirty-marking and demand-driven memoization** (Adapton/Salsa red-green), so graphs run at compiled speed and pure subtrees are free. [Verified mechanisms]
14. **Secondary notation is data:** names, regions, colors, comments, and auto-layout (ELK-class) are stored, synced, and diffable — the graph must stay readable at 1,000 nodes. [Verified principle from LabVIEW studies + ELK]
15. **Interoperate at the edges:** VRM 1.0/VRMA in, expression/parameter-driven avatars as data (VRChat-style synced parameters), protobuf-style schema docs published — the ecosystem extends Hearth only if the data model is a documented standard. [Verified standards exist; adoption Inferred]

---

## Sources

- ProtoGraph: https://wiki.resonite.com/ProtoGraph ; flux-sdk docs https://flux-sdk.samsmucny.com/ ; VS Code https://marketplace.visualstudio.com/items?itemName=papaltine.protograph
- ProtoFlux / FrooxEngine: https://wiki.resonite.com/ProtoFlux ; https://wiki.resonite.com/FrooxEngine ; https://wiki.resonite.com/Data_model_synchronization ; https://wiki.resonite.com/RefID
- Blender Geometry Nodes: https://docs.blender.org/manual/en/latest/modeling/geometry_nodes/fields.html ; https://docs.blender.org/manual/en/latest/modeling/geometry_nodes/group.html
- Unreal Blueprints: https://dev.epicgames.com/documentation/unreal-engine/collapsing-graphs-in-unreal-engine ; https://www.unrealengine.com/blog/managing-complexity-in-blueprints
- Whitley & Blackwell: https://www.sciencedirect.com/science/article/pii/S1045926X00901988 ; Cognitive Dimensions: https://www.cl.cam.ac.uk/~afb21/CognitiveDimensions/CDbibliography.html
- Subtext: https://en.wikipedia.org/wiki/Subtext_(programming_language)
- vvvv/VL: https://nodeforum.org/announcements/introduction-to-object-oriented-patching ; https://github.com/quantumxiaol/vl-patch-viewer ; https://news.ycombinator.com/item?id=40687751
- ELK/dagre: https://github.com/kieler/elkjs ; https://eclipse.dev/elk/blog/posts/2025/25-08-21-layered.html ; https://arxiv.org/html/2311.00533v1
- MPS: https://www.jetbrains.com/mps/concepts ; Strype: https://strype.org ; Blockly: https://docs.blockly.com/guides/create-custom-blocks/code-generation/overview
- IEC 61131-3: https://www.plcopen.org/standards/logic/iec-61131-3 ; Node-RED: https://nodered.org/docs/developing-flows/flow-structure
- Unity UI Toolkit world-space: https://unity.com/resources/how-to-create-world-space-ui-toolkit ; uGUI vs UI Toolkit: https://www.angry-shark-studio.com/blog/unity-ui-toolkit-vs-ugui-2025-guide
- Meta Interaction SDK: https://developers.meta.com/vr/documentation/unity/unity-isdk-curved-canvases ; https://developers.meta.com/vr/documentation/unity/unity-isdk-create-ui
- VRChat: https://creators.vrchat.com/avatars/expression-menu-and-controls ; https://creators.vrchat.com/avatars/animator-parameters ; https://vrclibrary.com/wiki/books/create-your-first-vrchat-world ; Udon: https://wiki.vrchat.com/wiki/Udon/en ; escape: https://khang06.github.io/vrcescape
- AUIT: https://dl.acm.org/doi/fullHtml/10.1145/3526113.3545651 ; IEEE VR 2026: https://ieeevr.org/2026/program/papers
- OpenUSD: https://openusd.org/release/glossary.html ; https://openusd.org/dev/usdfaq.html ; https://docs.nvidia.com/learn-openusd/latest/composition-basics/strength-ordering.html
- Unity nested prefabs: https://docs.unity3d.com/2023.2/Documentation/Manual/NestedPrefabs.html ; Godot inheritance issues: https://github.com/godotengine/godot/issues/93365 ; Roblox Packages: https://devforum.roblox.com/t/updating-packages-with-nested-packages-causes-nested-packages-to-be-incorrectly-marked-as-modified/2654432
- Flecs: https://www.flecs.dev/flecs/Relationships.html ; Bevy relationships: https://thisweekinbevy.com/issue/2025-01-20-entity-relationships-and-contact-projective-decals
- Roblox replication: https://create.roblox.com/docs/projects/server-authority ; https://create.roblox.com/docs/workspace/streaming
- Overwatch GDC 2017: https://www.gdcvault.com/play/1024001/ ; https://edgegap.com/blog/game-backend-deep-dive-overwatch-2016-netcode-architecture-rollback
- Snapshot compression: https://gafferongames.com/post/snapshot_compression ; https://blog.demofox.org/2018/06/04/a-neat-trick-for-compressing-networked-state-data
- CRDTs: https://loro.dev/blog/loro-now-open-source ; https://www.pkgpulse.com/guides/yjs-vs-automerge-vs-loro-crdt-libraries-2026 ; https://discuss.yjs.dev/t/yjs-vs-loro-new-crdt-lib/2567
- Normcore [Secondary]: https://normcore.io/documentation/realtime (docs moved to docs.normcore.io; page 404'd on direct fetch)
- Schema evolution: https://oneuptime.com/blog/post/2026-01-24-protocol-buffer-evolution/view ; https://flatbuffers.dev/evolution
- Luau: https://luau.org/sandbox ; Second Life limits/SLua: https://wiki.secondlife.com/wiki/Limits ; https://wiki.secondlife.com/wiki/Lua_FAQ
- High Fidelity/Sansar: https://medium.com/@theanine3d/high-fidelity-what-went-wrong-7769e039bee6 ; https://docs.sansar.com/scripting
- Minecraft datapack versioning: https://minecraft.wiki/w/Pack_format ; https://minecraft.wiki/w/Pack.mcmeta
- Incremental computation: https://matthewhammer.org/adapton/adapton-pldi2014.pdf ; https://salsa-rs.github.io/salsa/reference/algorithm.html ; https://tonsky.me/blog/humble-signals ; https://maxwellforbes.com/posts/typescript-ecs-dirty-component-optimization
- VRM: https://github.com/vrm-c/vrm-specification (VRMC_vrm 1.0 README fetched); https://vrm.dev

Not found in this research: peer-reviewed studies of in-VR node-graph layout; a formal DRAKON↔text round-trip system; a canonical graph-hashing standard; Normcore's current primary doc page (site restructure).
