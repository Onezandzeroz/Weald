---
title: "ADR 0004: Behaviours as typed ports with text duality"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0004: Behaviours as typed ports with text duality

**Status.** Proposed. Kindling grammar to be frozen at gate G2.

## Context

You named node wiring as the first source of spaghetti in Neos. The research explains why it happens in every node system and what has worked against it.

| Cause in LogiX and ProtoFlux | Evidence |
|---|---|
| Wires are the only connector, drawn across 3D space | [report 07](../07-appendix/research-reports/07-primary-source-extracts.md) |
| No memoization: nodes re-evaluate with unchanged inputs | [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md) [Verified] |
| No boundary around a piece of logic; groups are a selection | [report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md) |
| No text form. The community language ProtoGraph compiles one way | [report 02], [report 05] [Verified] |
| Silent failure: an impulse stops mid-chain | Community threads, [report 01](../07-appendix/research-reports/01-neos-vr-study.md) [Secondary] |

Systems that avoided the trap share four mechanisms: Blender's fields let a value be *described* instead of transported, Unreal ships collapse-to-function as a language operation, JetBrains MPS stores a program once and projects it as text or diagram, and Blockly shows the failure of one-way generation.

## Decision

1. **An Ember is a user-authored component with typed ports:** parameters, inputs, outputs, events and state. It is the only unit of user logic.
2. **Four wiring rules.** Signals bind by expression. Drives are the only way logic writes a property. Handlers carry events and never leave their Ember. Embers connect by binding in the parent.
3. **Wires never cross an Ember boundary.** A linter rejects the save.
4. **Kindling is the canonical text form.** Graph and text are projections of one model. A property test asserts `parse(print(model)) == model` on every save.
5. **Layout is computed, never content.** ELK-class layered layout, cached, excluded from the content hash. Names, comments and groups are stored annotations.
6. **Refactoring is part of the language.** Collapse to Ember, inline, extract handler, promote to Prototype, introduce parameter, rename, find usages.
7. **Execution is reactive and sandboxed.** A signals-first core derives update order and memoizes. Kindling compiles to bytecode for a VM with fuel, a memory arena, interrupts and a capability-gated API table.
8. **Sync is declared per value:** `local` by default, `owner`, `keeper` or `stream` when replication matters.
9. **Nothing fails silently.** Typed errors with a code, a message and a source span.
10. **Tests live in the source.** `test` blocks run in Studio, in a headless host and in CI.

## Consequences

- Graphs stay machine-layoutable at any size, which is what makes the VR view usable.
- Models write behaviour well, because Kindling is stable text with specific type errors and a schema pack for context.
- People can review logic as a diff. Review becomes possible for the first time.
- A shape is text too. A `shape` block in a Prototype carries a Sculta-Pipe script, quoted the way SQL sits inside a host language, so a model writes geometry as readily as behaviour. Record [0007](0007-native-modelling-on-sculta.md) covers the block.
- Some builders will miss free-form wiring. The connection view and short routed wires between adjacent panels cover the common cases, and the linter holds the line.
- The default of `local` state reverses Neos. Builders declare replication when they want it, and sessions carry less traffic.
- The VM and the language server are serious engineering. Phase 1 budgets for them.

## Alternatives considered

- **A general scripting language (Lua, Python, C#) in a sandbox.** Good for developers, poor for live co-editing in VR and for visual inspection. Kindling is designed so a text programmer feels at home, and a later bridge can expose an embedded script as an Ember.
- **ProtoFlux with better layout.** Layout does not fix missing boundaries, missing memoization or the missing text form.
- **Dataflow only, with no events.** Pure dataflow struggles with discrete actions such as "open once". Hearth keeps events inside handlers.
- **One-way generation, text to graph.** Rejected for the Blockly reason: edits diverge.

## References

- [Behaviour system: Embers and Kindling](../03-architecture/03-behaviour-system.md)
- [Logic and UI systems](../01-research/03-logic-and-ui-systems.md)
- [Clean data model prior art](../07-appendix/research-reports/05-clean-data-model-prior-art.md), areas 1, 2 and 6
