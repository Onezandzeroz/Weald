---
title: "Behaviour system: Embers and Kindling"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-31
---

# Behaviour system: Embers and Kindling

This is Hearth's answer to LogiX and ProtoFlux. It keeps what made them powerful, immediate feedback and real-time collaboration, and removes the four causes of spaghetti: wires that cross any distance, no boundary around a piece of logic, no text to read or diff, and evaluation that never remembers a result.

## Why node graphs become spaghetti

The research is clear on the causes.

- **Wires are the only connector.** In ProtoFlux every value travels along an edge. A graph of any size turns into a web across 3D space.
- **No memoization.** The wiki records that ProtoFlux "doesn't memoize values and re-evaluates nodes even when inputs don't change."
- **Field-level targets.** Wiring goes field to field, so a single slider touches five components in five places.
- **No abstraction boundary.** Node groups are a selection, not a component with an interface.
- **One representation.** Nothing in LogiX or ProtoFlux can be read as text, diffed, or handed to a model.

Unreal spends real effort on the same problem and ships **Collapse to Function** and **Collapse to Macro** as first-class operations. Blender Geometry Nodes removes most wires by letting a field *describe* a value instead of transporting it. JetBrains MPS stores a program once and projects it as text, tables or diagrams. Hearth combines the three.

## Embers

An **Ember** is a user-authored component with typed ports. It is the only unit of user logic, and it is a full citizen of the entity model: it has a schema, it attaches to entities, agents see it as a tool, and it can go dormant.

| Port | Direction | Kind | Set by |
|---|---|---|---|
| `param` | in | Constant per session | The parent or the instance. Overridable. |
| `input` | in | Signal or event | The parent, by binding |
| `output` | out | Signal or event | The Ember |
| `state` | internal | Stored value with a sync class | The Ember |
| `signal` | internal | Derived value | The Ember |

An Ember declares the engine calls it needs under `needs`. An Ember whose needs the world's policy does not grant attaches dormant with a typed error, and runs when the need is met.

## Kindling

**Kindling** is the canonical text form. It is a printer and a parser for the same model the graph shows. This sketch shows a door:

```
ember Door {
  needs [audio.play]

  param openAngle: Angle = 95 deg
  param openTime: Duration = 0.6 s

  input locked: Bool  = false
  input opener: Resident = none      // none means anyone may open

  output isOpen: Bool = open
  event  onOpened(who: Resident)
  event  onClosed

  state open: Bool (sync: owner)
  state lastUser: Resident (sync: owner)

  signal t: Float = smooth(open ? 1 : 0, openTime)
  signal angle: Angle = t * openAngle

  drive Leaf.rotation := angle

  on Knock.pressed(who) ->
    if locked then status := "locked"
    else if opener == none or opener == who then toggle(who)

  on Proximity.residentLeft(who) when open and lastUser == who ->
    close()

  fun toggle(who) { if open { close() } else { openFor(who) } }
  fun openFor(who) { open := true; lastUser := who; onOpened(who) }
  fun close()     { open := false; onClosed() }

  test "opens for anyone when unlocked" {
    given locked = false, opener = none
    when  Knock.pressed(alice)
    expect open == true, onOpened(alice)
  }
}
```

Four lines carry the design.

- `signal t: Float = smooth(open ? 1 : 0, openTime)` **describes** a value. It names its inputs. There is no wire.
- `drive Leaf.rotation := angle` is the **only** way logic writes a property. One line, one edge, shown in the property's inspector row.
- `on Knock.pressed(who) -> ...` is a **handler**. Wires exist only inside a handler chain.
- `state open: Bool (sync: owner)` makes **replication a declaration**, not an accident.

The grammar will be settled in `specs/kindling`. The rules below are the contract and do not depend on keywords.

Kindling also hosts one block that is not logic. A `shape` block holds a script in Sculta's modelling language whose parameters are Kindling values. Drag a handle in VR, a number changes, and the mesh re-evaluates through the same reactive core that drives signals. An agent writes the same block as text. [Native modelling: Chisel](10-modelling-with-chisel.md) covers it.

## The four wiring rules

1. **Signals bind by expression.** A signal reads inputs, parameters, state and other signals by name. In the graph projection a signal shows its dependencies as a small tree underneath it. Nothing stretches across the canvas.
2. **Drives write properties.** A drive is a declaration. It cannot be created by dragging.
3. **Handlers carry events.** A handler is a chain of statements that runs to completion. A chain may call functions. A chain never leaves its Ember. The Ember's output events are the only exits.
4. **Embers connect by binding.** The parent binds a child's inputs and handles its events. Studio shows this as a connection view: the child's ports on the left, matching sources on the right. In VR the same view is a panel. If a builder wants to see wires, they are drawn between adjacent panels and routed automatically.

A linter enforces the rules on every save. A graph with a wire crossing an Ember boundary is not a warning. It fails the save.

## The graph projection

The graph is generated from the model, never the other way round.

- **A Spark is one node** in the projection: a signal, a statement, a call or a drive. Sparks are produced from the model. A builder never places one by hand, so the graph cannot drift from its source.
- **Layout is computed.** ELK's layered algorithm places handlers as columns and nests signal trees. Positions are cached and excluded from the content hash.
- **Names, comments, groups and colours are data.** They are stored as annotations, synced, and diffable. The LabVIEW field study found that programmers never reason from wires alone. Secondary notation does the real work, so it belongs in the model.
- **Explain mode** shows a plain-language summary beside any Ember. Forge writes the summary, and a human can edit it.

## Refactoring is part of the language

| Operation | What it does |
|---|---|
| Collapse to Ember | Takes a selection. Boundary crossings become ports: reads become inputs, writes become outputs, drives on outside properties become output signals plus drives in the parent. |
| Inline Ember | The reverse. Removes the boundary and re-binds. |
| Extract handler | Turns statements into a named event and a handler on another Ember. |
| Promote to Prototype | Wraps an Ember and its entity subtree into a reusable Prototype. |
| Introduce parameter | Turns a literal into a `param` on every use. |
| Rename | Module-wide, safe, because names resolve to IDs. |
| Find usages | Constant time, through the relation index. |

Each operation is one gesture in VR and one command in Studio. Spaghetti gets refactored while it is small, because the language makes refactoring the shortest path.

## State, signals and events

Every value in an Ember is one of three things, and the distinction drives evaluation and replication.

| Kind | Changes | Replicates | Used for |
|---|---|---|---|
| **State** | When written | By its declared sync class | Switch positions, scores, inventories |
| **Signal** | When an input changes | Never. Each client derives it. | Derived angles, totals, UI text |
| **Event** | Discrete | If its handler writes state | Button presses, proximity, timers |

**Sync classes for state:**

| Class | Who writes | Replication | Default? |
|---|---|---|---|
| `local` | Each client | None | Yes |
| `owner` | The lease holder of the entity | Reliable, owner-writes | |
| `keeper` | The Keeper, after validation | Reliable, authoritative | |
| `stream` | The owner | Unreliable, throttled | Poses and continuous drives |

The default is `local`. Neos synced everything by default, and builders paid in bandwidth for values nobody else needed. In Hearth a builder declares replication when it matters, and the inspector shows every replicated value in the session.

## Execution

```mermaid
flowchart TB
    I["1 Intake: inputs, deltas, streams"] --> P["2 Propagate dirty marks"]
    P --> E["3 Evaluate dirty signals in order"]
    E --> H["4 Run queued handlers"]
    H -->|"writes"| I
    H --> C["5 Commit: drives, render packet, replication, chronicle"]
```

**Signals-first reactive core.** Native component properties and user signals sit in one dependency graph. The kernel derives update order from that graph. Builders never set an update-order number, because there is none to set.

1. **Intake.** Apply inputs, network deltas and stream samples. Mark dependents dirty.
2. **Propagate.** Push dirty marks forward through the graph. This step is cheap and touches nothing else.
3. **Evaluate.** Process dirty nodes in topological order. Each computes once per change. An idle graph costs zero.
4. **Events.** Run queued handlers by priority, first in first out within a priority. Handler writes re-enter at intake, so the loop iterates until quiet. An iteration cap bounds it.
5. **Commit.** Apply drives, build the render packet, queue replication, append the chronicle.

**Cycles.** A signal cycle fails to compile unless a delay breaks it: `previous(x)`, `delay(x, t)` or `sample(x)`. Event recursion is bounded by fuel.

**Context values bind at intake.** A `use` is one edge from the entity that provides the name to every node that reads it, so a change in that entity's context marks the readers dirty and nothing else does. After each intake, and before anything evaluates, every use whose provider appeared, moved or disappeared is bound again; a change made outside the loop is settled by the next tick. An idle tick scans nothing. See [context values](12-values-bridges-and-extensions.md#context-values).

**Latency classes.** A signal read is immediate. A handler's writes land at the end of the tick, so other residents never see a half-finished state. A `stream` state replicates on the lossy channel at a declared rate.

**Determinism.** The simulation runs on a fixed 60 Hz tick. Events process in a defined order. Randomness is seeded per Ember and time is virtual. State plus chronicle replays exactly, which is what makes the time-scrubbing debugger possible.

## The VM

Kindling compiles to bytecode for a typed stack machine. The VM follows the pattern that Luau and Udon established, and the lesson from Udon's escape, which came through an engine bug rather than the interpreter.

- **No native handles.** Every engine call goes through an API table, and each entry checks a capability.
- **Fuel.** Each Ember has an instruction budget per tick, checked at loop back-edges and calls.
- **Memory.** A per-tick arena bounds allocation.
- **Interrupts.** A handler that exhausts fuel stops at the next check and raises a typed error.
- **Bindings are in the trusted base.** Every API entry is fuzzed and version-bound. The VM is only as safe as its thinnest binding.

Compiled code is cached by Ember content hash. Hot Embers may move to a faster tier later. The protocol does not depend on it.

## Budgets are visible

The inspector shows each Ember's cost: microseconds per tick, evaluations per tick, events per tick, and fuel remaining. An over-budget Ember throttles and shows a status ring. Its owner receives a notice. Nothing hangs a session from the inside.

## Nothing fails silently

Expressions return a typed result. Division by zero, a missing target, a denied capability and a dormant dependency each produce an error with a code, a message and a source span. An unhandled error lands on the Ember's status, in its owner's feed and in the chronicle. Handlers may write `try { ... } recover (e) { ... }`. Nothing runs on a value that is not there: a chunk that reads a context value no provider gives fails with `context.missing`, and a signal that reads a signal whose last evaluation failed fails with an error that carries the cause, instead of computing on a zero that was never a value. The impulse that stops without a word does not exist.

## Testing

`test` blocks compile into fixtures. They run in Studio, in a headless host and in CI: in Phase 1, `hearth kindling test <file>` runs them. A world can ship with its own tests, and Commons listings show whether they pass. Property tests cover every Ember: random inputs within the declared ranges must not raise unhandled errors.

## Why models write Kindling well

Three properties make Kindling the right target for LLM authoring.

- **It is text with a stable shape.** The canonical printer always emits the same form for the same model, so a model sees consistent examples.
- **Types are declared and errors are specific.** "Line 14: `opener == who` compares Resident to String" lets a model fix its own output in one more turn.
- **A schema pack exists.** The kernel emits a compact text catalogue of native component schemas and built-in functions. Stable catalogues make provider prompt caching hit. Forge sends the pack once per session.

## Bringing Resonite content across

Phase 3 includes an importer. It reads Resonite packages into entities and native components where a schema matches. LogiX and ProtoFlux graphs import as dormant components with a readable dump. A best-effort converter handles common patterns: button-to-write chains, timers and drivers. Complex graphs stay dormant and keep their data until a builder or Forge rewrites them as Embers.

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) for what Embers attach to.
- [Replication and sessions](04-replication-and-sessions.md) for how sync classes travel.
- [UI framework](06-ui-framework.md) for the declarative UI built on the same reactive core.
- [Forge](../04-ai/07-forge-worldbuilding-copilot.md) for AI authoring of Kindling.
- Decision [0004: behaviours as typed ports with text duality](../06-decisions/0004-behaviours-as-typed-ports-with-text-duality.md).
