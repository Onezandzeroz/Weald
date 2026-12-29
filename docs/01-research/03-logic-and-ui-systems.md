---
title: "Logic and UI systems: LogiX, ProtoFlux and UIX"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# Logic and UI systems: LogiX, ProtoFlux and UIX

This document explains how Neos and Resonite let builders write logic and interfaces, how graphs are stored on disk, and why builders call the result spaghetti. You get the storage format, the component census from a real user cache, the documented UI pain points, and the permission model, each with its evidence label. Everything here is the baseline Hearth's behaviour and UI work measures itself against.

## LogiX: node scripting co-edited in 3D

LogiX was Neos's node-based scripting system. Builders placed nodes in 3D space with a tool, and several people could edit one graph at the same time ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). Execution used the impulse model: impulse wires push discrete execution along a chain, separate from data wires that carry values continuously ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

Nodes are typed and constrained by interfaces. `IValue<T>` is any readable typed value, `IField<T>` is any typed field on any component, `IGrabbable` marks graspable objects, and `IAssetProvider<T>` marks asset sources ([report 07]). Two gotchas survive in every builder's muscle memory. String and Uri are value types in FrooxEngine but object types in ProtoFlux, so `ValueWrite<string>` does not exist and `ObjectWrite<string>` takes its place. References point to fields (members), not components or slots, which the wiki ranks as "the #1 conceptual hurdle" ([report 07]).

Non-async chains "run entirely in one engine update, halting the engine until done". Async chains are coroutines that suspend across frames while keeping their locals ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

## How a graph is stored

The local install study read real cached worlds out of the user's Neos data folder ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)). Three findings define the format.

- **A graph is not a separate structure.** Every LogiX node is a component document in the slot tree. Its `Type` is the assembly-qualified node class, and a generic node stores the full .NET instantiation string, for example `FrooxEngine.LogiX.Actions.WriteValueNode`1[[System.String, mscorlib, Version=4.0...]]`.
- **Wires have no table.** A connection is a reference UUID stored on the input port, pointing at the connected output port's element ID. The engine resolves it as an ordinary inter-element reference.
- **Visual state rides along.** Node positions and display flags are sync fields on the node component, saved and replicated like any other value.

Each node document carries its own UUID plus one sub-document per port, and each port carries its own UUID. The node classes live inside FrooxEngine.dll; the `LogiX.dll` in the install is a 4,096 byte stub ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)). A condensed schematic of one node:

```
component document            // one LogiX node inside the slot tree
  "Type": FrooxEngine.LogiX.Actions.WriteValueNode`1[[System.String, mscorlib, ...]]
  id: <uuid>                  // the node itself
  persistent: true            // sync metadata
  UpdateOrder: 0
  Enabled: <own uuid, value>
  <data input>: <own uuid>    // value or reference UUID inline
  Run: <own uuid>             // impulse input port
  OnDone: <own uuid>          // impulse output port
```

## What the component census says

The study counted component type names as string occurrences across the 2,510 recoverable `.lz4bson` world payloads in the cache ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)). LZ4 back-references truncate some names, and the 503 `.7zbson` payloads could not be decompressed, so read the numbers as a floor.

| Component | Count | What it is |
|---|---|---|
| Grabbable | 458 | makes an object graspable |
| PermissionController | 288 | per-object role rules |
| SettingsManager | 262 | world settings |
| MeshRenderer | 258 | draws a mesh |
| StaticTexture2D | 160 | texture asset reference |
| GrabbableReparentBlock | 132 | stops grabs from reparenting |
| UIX.RectTransform | 118 | UI layout rectangle |
| FinalIK.VRIK | 101 | full-body avatar rig |
| MaterialTip | 74 | tip tool that applies material |
| LogiX.DriverNode | 70 | drives a field from a graph |

The interpretation: interaction affordances dominate stored content, and logic is a small fraction [Inferred]. Grabbing, permission scoping and rendering are what users actually save. UI panels and avatar rigs come next. A successor should spend its optimisation budget accordingly.

## ProtoFlux: the replacement

Resonite replaced LogiX with ProtoFlux. The migration guide is blunt: "LogiX is gone" ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). The same team developed ProtoFlux during 2022 and 2023, and its development codename was literally "Spaghett", renamed on 2023-04-17 ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

ProtoFlux keeps the impulse model and adds machinery around it ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

- **ExecutionContexts.** Every impulse carries one, and it holds the chain's locals. Context "is lost across a disconnect to a different node group", so passing values between groups is a documented trap.
- **Engine blocking.** A non-async chain runs in one engine update and halts the engine until done. Resonite's fixed update-stage list confirms the shape: ProtoFluxEvents, ProtoFluxUpdates and the discrete change stages sit inside one per-frame sequence ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).
- **Async chains** are coroutines. **Start Async Task** branches the context, and afterward "neither context is able to affect the other".

```mermaid
flowchart TB
    I["Impulse enters a chain"] --> N["Non-async chain runs in one engine update"]
    N --> H["Engine halts until the chain finishes"]
    I --> A["Async chain runs as a coroutine"]
    A --> S["Start Async Task creates a branched context"]
    S --> X["Neither context affects the other"]
```

**Variables come in three kinds**, and choosing is a performance decision ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

| Kind | Synced | Documented risk |
|---|---|---|
| Data Model Store | Yes, to all users on write | "can impact performance if overused" |
| Store | No | "could lead to desync" |
| Local | No, instanced per execution | none documented |

**Packing** hides a graph inside a slot. A packed graph "will still function like normal" but loses its visuals and gains some optimisation ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

Grabbing a field offers three node variants: **Source** reads or writes the field, **Drive** writes it continuously on every client, and **Reference** passes it as a value to nodes such as Tween Value ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

Four documented limits matter most for a successor ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

- **No memoization.** ProtoFlux "doesn't memoize values and re-evaluates nodes even when inputs don't change" [Verified, Yosh's notes on the wiki].
- **No component access.** "There is no official way to access a Slot's components with ProtoFlux."
- **No permission query.** As of March 2026 there is no official ProtoFlux way to check a player's permissions.
- **Split openness.** The core VM in the Yellow-Dog-Man/ProtoFlux repository is MIT, but most nodes compile with FrooxEngine in CI and stay closed.

The community built **ProtoGraph**, a text language that compiles to ProtoFlux nodes one way ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). It mirrors ProtoFlux "1 to 1", runs through the flux-sdk compiler with an LSP and a VS Code extension, and gives modules and git workflows. Its limit is structural: text goes in, nodes come out, nothing returns. Performance stays bounded by the ProtoFlux VM.

## UIX: RectTransforms by hand

UIX builds interfaces from the same primitives as everything else ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). A **Canvas** plus a **RectTransform** define the space, with normalized anchors, pixel offsets and a pivot. Children get **Image**, **Text**, **Button** with automatic state colours, **Mask**, **ScrollRect**, and layout components such as VerticalLayout, ContentSizeFitter and LayoutElement. Buttons reach logic through ButtonEvents nodes that reference the Button component. The census agrees: UIX.RectTransform is the seventh most common component in the cache, with UIX.Text, UIX.Image, UIX.Button and UIX.ScrollRect following behind it ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)).

The documented pain points ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)):

- UI bleed-through must be fixed by hand with material ZWrite and offset settings.
- Layouts sometimes refuse to recalculate until you "duplicate the canvas".
- Animating RectTransform values directly "won't work as expected"; the wiki points to RectTransformLerp instead.
- Duplicating a RectTransform removes it from its slot.
- The official UIX tutorial is a stub.

UIX closely mirrors Unity's uGUI concepts [Inferred/Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). A builder who knows uGUI can guess it. A builder who does not inherits uGUI's layout model with none of its tooling.

## The permission system

World permissions use five roles ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

| Role | Capabilities |
|---|---|
| Admin | Full administrative capabilities of the world and its users |
| Builder | Full editing permissions of the world |
| Moderator | Kick, silence, respawn, change users' roles |
| Guest | Interact with the world and spawn items |
| Spectator | Use an avatar, move around, chat |

Moderation actions are jump, respawn, silence, kick and ban. Default roles depend on the joiner's category: anonymous, registered, host's contacts, or host. The gap that bites builders is the one above: no official ProtoFlux node can read a player's role, so permission-aware gadgets need modding or workarounds.

## Why builders call it spaghetti

Each cause below has its evidence, and every one of them exists in both LogiX and ProtoFlux ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

| Cause | Evidence |
|---|---|
| Wires are the only connector, field to field | "References point to fields (members), not components or slots", ranked "the #1 conceptual hurdle" [Verified] |
| No boundary around a piece of logic | ExecutionContext "is lost across a disconnect to a different node group"; packing hides a graph instead of encapsulating it [Verified] |
| Evaluation never remembers a result | "doesn't memoize values and re-evaluates nodes even when inputs don't change" [Verified] |
| No text form to read, diff or review | ProtoGraph compiles one way; a textual scripting option is absent from every official document [Verified by absence] |
| Layout is manual work in 3D | The LabVIEW field study found programmers rely on secondary notation, which a 3D canvas erodes; community "print systems" exist to restore order [Verified study, Inferred application] |
| State kinds are traps | Synced Data Model Store costs when overused, unsynced Store desyncs [Verified] |

The codename agrees with the users. The team called the system "Spaghett" for about a year before renaming it.

## What Hearth changes

Hearth's answers are structural, and each one targets a row of the table above ([Behaviour system](../03-architecture/03-behaviour-system.md)):

- Signals describe values by expression, so most wires disappear. Wires exist only inside a handler chain, and a wire crossing an Ember boundary fails the save.
- Embers are the boundary. Collapse to Ember and inline are language operations, in the spirit of Unreal's Collapse to Function.
- Kindling is the canonical text form, and `parse(print(model)) == model` is tested on every save. That is what ProtoGraph could not do.
- Evaluation is dirty-marking plus memoized signals, so an idle graph costs zero.
- Failures are typed errors with a source span. Nothing stops mid-chain in silence.
- UI is a declarative component tree on the same reactive core, so RectTransform math becomes data ([UI framework](../03-architecture/06-ui-framework.md)).

## Where to read next

- [How FrooxEngine works](02-how-frooxengine-works.md) - the sync model underneath both logic systems.
- [Behaviour system: Embers and Kindling](../03-architecture/03-behaviour-system.md) - the design that answers each cause above.
- [UI framework](../03-architecture/06-ui-framework.md) - declarative UI on the same reactive core.
- [Decision 0004: behaviours as typed ports with text duality](../06-decisions/0004-behaviours-as-typed-ports-with-text-duality.md) - the recorded reasoning.
