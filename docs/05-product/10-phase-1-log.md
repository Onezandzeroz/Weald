---
title: "Phase 1 log"
volume: product
status: draft
version: "0.1"
updated: 2027-01-01
---

# Phase 1 log

One row per Phase 1 work item, for what the [renderer gate](09-renderer-spike-results.md) carried
into the phase, and for every [parity matrix](../07-appendix/05-resonite-feature-parity.md) row
that lands here, with what exists, what is verified, and what is next. Opened on 2027-01-01, when
slice 1 of the twelve, "the language runs", was committed. The [Phase 0 log](06-phase-0-log.md)
says what stood before. The repository is the evidence: every "verified" below names a test or a
command a reader can run.

The phase runs as twelve slices in dependency order, each green and committed before the next
starts: the language; the spike's carried items; the entity model completed; persistence; sessions;
Threshold v1; the desktop client and Studio; the gateway and Forge; the reference residents; Chisel;
the libraries; gate G2. A slice is detailed when it starts, and a decision is brought to you only
where it is yours.

Status words mean: **done** (the output exists and is verified), **partial** (some of the output
exists; the rest is named), **in progress** (the slice is under way), **not started**, **held**
(waiting on something named), **deferred** (put off by decision).

## The twelve rows

| Work | Status | What exists | Verified by |
|---|---|---|---|
| Entity model | **partial** | The Phase 0 entity tree, components, relations with the three on-removed rules, layers with drafts and promotion, the one front door, the chronicle with replay, canonical form and the content hash. An Ember's compiled schema registers like any component, with field ids stable across reordering. A native component is defined once in C# and its schema is generated as the kernel compiles, the content hash is a trie kept up to date as the world changes, and a still scene's packet is kept while nothing changes. Not yet: Prototypes, overrides, sockets and variants; modules by hash. | 227 kernel tests, among them the architecture rules checked against compiled metadata, the generated schemas held to their golden files, the kept trie held to one built from the state after any sequence of changes, and a still scene's packet held to the one before it. Slice 3 is in progress. |
| Behaviour | **in progress**, slice 1 done | Kindling grammar version 1, a draft until G2: expressions with units and checked arithmetic, statements, handlers with guards, functions, tests, `provide` and `use`, collections. The checker, the compiler to bytecode, the VM with fuel, `try`/`recover` and virtual time, and the runtime that binds Embers to the reactive graph and the handler queue. The commands `hearth kindling check`, `print`, `test` and `schema-pack`. Not yet: the language server, the linter, collapse and inline, the per-tick arena, and the `why` query of debug mode. | The vectors `door`, `context` and `collections` pass their own tests through the CLI. A fuel exhaustion, a denied need and a division by zero each land as typed errors on the status and in the chronicle. The same seed and ticks give the same replay. |
| Persistence | **partial** | Phase 0's records, stores, canonical form and hash, and the first corpus fixture. A world folder now carries the Kindling it runs and the native schemas it needs, and its Embers adopt the components the body saved. Not yet: the package format v1, a content-addressed store, migration chains, a gate that loads the corpus in CI. | The corpus gate: `first-light` and `door-world` load and hash to their frozen hashes. |
| Sessions | **not started** | Phase 0's replication v0 over a loopback. Slice 5 carries content, stream and intent, leases and a TCP transport. | 8 replication tests. |
| Threshold | **not started** | Phase 0's v0: NDJSON JSON-RPC over localhost TCP, seven tools, the Python client. Slice 6 brings v1, WebSocket, keys and tokens, the MCP server and perception gating. It cannot emit an event yet, which is why the host has `--fire`. | `sdks/python/smoke_threshold.py`, 34 checks. |
| Consent and disclosure | **not started** | The design: consent flags, perception gating at the source, the badge. With slices 6 and 7. | |
| Forge v0 | **not started** | The design, and `hearth kindling schema-pack`, the catalogue a model reads before it writes Kindling. Slice 8, with the inference gateway and its local adapters. | |
| Reference residents | **not started** | The design. Slice 9. | |
| Chisel | **not started** | The Phase 0 spike: the engine driven as a CLI and over MCP, timed. The binding from .NET needs the Rust crate and a toolchain, by your decision. Slice 10. | [Chisel spike results](07-chisel-spike-results.md). |
| Murmur | **deferred** | An interface with a stub, by your decision of 2026-12-29. | |
| Context values and collections | **done**, within a layer | A context value is a field of the entity, given by `provide`, read by `use` as one graph edge, with `context.missing` a typed dormant dependency and a closed scope hiding what is above it. Four collections with declared merge rules (per item, per key, per minted id, whole) and declared budgets. The wire merge comes with replication v1. | `context.kindling` and `collections.kindling` pass. A body's add to a list lands beside another writer's add in the same tick; a write over the budget is `BudgetExceeded` on the status before anything is written. |
| Standard and native libraries | **not started** | The design, with the coverage table to be generated against the Resonite lists. Slice 11. | |

## Slice 2: from the spike

The spike's three carried items, as of 2027-01-01: the code and the desktop timing runs are both
in.

- **The codec makes nothing per pose.** `BonePose` is a pose as a 48-byte value and `PoseFrame`
  writes and reads a poses-only packet into buffers the caller keeps; the spike sends the full
  packet once and poses-only frames after. A headless run at 50 avatars collects nothing, where
  the gate's logs show the old path at 860 KB a frame and about 400 gen0 collections per 4,000
  frames. Verified by the presentation tests, which measure a window of frames at zero bytes.
- **The frame budget rule** has its first form in `hearth lint`, calibrated on the recorded frame.
- **The stall has its timeline and a bound.** `stall_timeline.py` reads the frame log's engine
  columns. The matrix under 1.4, at the machine's clock, had no frame over 16.7 ms in 44,987
  measured frames, so the stall is bounded and not attributed: the old path and a hot machine are
  both gone from the comparison. The headset half was not re-taken.

## Slice 3: the entity model completed

Detailed as it starts, on 2027-01-01. Four milestones, each green and committed:

1. **Native schemas from one definition.** A native component is defined once, in C#, and a source
   generator emits its schema into the kernel at build time, so the schema, the field ids the
   kernel reads and the names the packet builder looks up cannot drift from one another. The
   existing native schemas become the generator's golden output, byte for byte. With it come two
   kernel items: the content hash maintained incrementally, so a change costs what it touches
   rather than a serialisation of the whole world, and a static scene's render packet cached until
   something in it changes.
2. **Prototypes as data.** A Prototype is an entity subtree carrying a `core.prototype` component;
   an instance is an entity carrying `core.instance`, which names its Prototype, and a materialised
   body derived from it. Every field of the body can be overridden by path, and a structural edit is
   an override too: adding, removing or reparenting is recorded as an operation, so it survives the
   Prototype changing. When a Prototype changes, every tracking instance recomputes and keeps its
   overrides; a pinned instance stays on its hash. A socket is a named place in the body where an
   instance may add content.
3. **Variants, modules and the text.** A variant is a named set of opinions over the base, chosen
   by the instance and still overridable field by field. A module is a pack with a manifest:
   imports pinned by content hash, and what it exports; nothing reaches into another module's
   internals, and the linter says so. Kindling gains the text of a Prototype and of an instance, so
   a world is one readable file set.
4. **A corpus world built from a Prototype**, with its tests in the gate.

**Starting values, mine unless you say otherwise.** The generator is a Roslyn source generator in
its own project, which adds the one package it needs, `Microsoft.CodeAnalysis.CSharp`, to the
repository: the alternative is a tool run before the build, which is less direct. A Prototype is
an entity in the world that carries a component, not a separate kind of record, so the entity
model stays one model. Instances materialise real child entities with deterministic ids, so
everything downstream (packets, replication, Embers) sees ordinary entities. The two corpus
worlds keep their frozen hashes through the migration.

### As built

**Native schemas from one definition**, milestone 1's first item, 2027-01-01. A native component
is one C# class under `kernel/Hearth.Kernel/Native/`: its name and minor versions, each field's id,
type, default, replication, unit, relation and hint, and its ports, all as attributes on constants.
`Hearth.SchemaGen`, a Roslyn source generator the kernel references only as it compiles, emits each
schema as the JSON the registry registers and each field's name beside its id. The seven JSON files
the kernel used to embed are now the generator's golden files under `specs/entity-schema/native/`.
A test holds the emitted text to them byte for byte and the seven fingerprints to their recorded
values, so every saved world and every Ember loads as before; both corpus worlds still hash to
their frozen hashes. The packet builder reads by the generated names and carries no literal of its
own.

The first run found one thing worth keeping: the generator wrote lines with the build machine's
ending, so the schema text would have differed between Windows and Linux before any byte of the
definition did. It writes a line feed now, whatever the machine.

**The content hash is a trie**, milestone 1's second item, 2027-01-01. Until now it was one SHA-256
over the whole canonical document, so every read printed the world again: 9.57 ms for 2,005
entities here, paid by each of an agent's tool calls, since every result carries the hash. A
sequential digest cannot be kept, so the content hash is now the root of a trie over the shared
state: one leaf per entity and per component, hashed from its part of the canonical document and
found through sixteen-way nodes by the nibbles of the id's hash; the root joins the two tries with
the world's root id and name. A field set reports its own writes to the world that took it in, and
the world marks the elements it adds, removes or promotes, so nothing changes without the trie
knowing. On 2,005 entities one field change and the hash after it cost 12.06 µs, where printing
the document costs 9.57 ms; a read with nothing changed costs 10 ns. The first read, which builds
the trie, costs 28.34 ms, three times the document, and sits off a load's path, because a record
is checked by its text. Six seeded sequences of 200 changes each, drafts and promotions among
them, hold the kept trie equal to one built from the state after every step.

**Two hashes, not one.** A record's hash used to be the same value as its world's, because both
were the digest of the text. They are two things now, and a record's stays what it was: the digest
of its body, which a version is identified by and a save is checked against. So the frozen hashes
of both corpus worlds stand, `world.sha256` in a folder is still the digest of the body as loaded,
and what a load checks is that the world it reads prints back to its body. The state's own hash is
pinned in the corpus tests as the schema fingerprints are, because it is the identity of a state: a
change in how it is taken is a change every saved session would see.

**A still scene's packet stands**, milestone 1's third item. `hearth host run <world> --pull` pulls
a packet a tick as a renderer does. The scene, its draws and lights, is built once for each viewer
and kept while the world's revision stands; a revision goes up with every change, drafts included.
On this machine a packet from a still scene of 2,003 draws costs 15 ns, against 2.16 ms to build
the scene each time. Of 60 ticks of `first-light`, 61 packets were pulled, one built the scene
and 60 kept it; of 120 ticks of `door-world`, with the door easing through 36 of them, 36 built
and 84 kept. Poses, panels and particles are not the scene's and come fresh each frame.

**Calls taken in slice 3, mine unless you say otherwise.**

- A leaf is found by the id's hash rather than the id. Ids made in one session share their leading
  bits, the timestamp, and the first trie's every path was a chain of about thirty nodes.
- The trie is told of changes by construction, not from the chronicle. A promotion flips an element
  into the session without an event naming it, and a removal can clear a stale reference without
  one, so hints from the log could have gone stale silently.
- A change in any viewer's draft rebuilds every viewer's scene for that frame. Narrower is possible
  and not needed yet.

**What the tests found on the way.** The first trie handed each leaf its input instead of its
digest, and read past a node's input into stale bytes; the corpus pins and the from-scratch check
showed both within one run. The comparison walk named a leaf that differed on both sides twice.

Milestone 1 is complete: 283 tests pass, kernel 227.

## Carried in from Phase 0

| Item | Status | What exists | Verified by |
|---|---|---|---|
| The frame stall at 50 avatars | **bounded**, not attributed | The frame log carries the engine's process and physics steps and the wall clock, and `stall_timeline.py` places every slow frame in a timeline. Under version 1.4, at the machine's clock, three runs at 50 avatars hold p99 at 6.76 ms with a worst frame of 9.86 ms: no stall in 44,987 measured frames. The path and the machine's state changed together, so the cause is not read out of it; if a stall returns, its frames are placed. | [Renderer spike results](09-renderer-spike-results.md), *Phase 1, slice 2*. |
| A frame budget rule | **done**, first form | `hearth lint <world>` prices a scene with the spike's numbers against three quarters of the frame; a mesh without a cost is named. Calibrated on the recorded 50-avatar frame within five percent. Lights, transparency, particles and the engine's skeleton update are the next terms. | The kernel tests, including the calibration. |
| The codec's allocations | **done** | A pose is a 48-byte value and poses-only frames are read into a kept buffer: nothing is allocated a frame where 860 KB was, and one collection a run where some four hundred were. The contract costs 27 µs per avatar a frame against 39 to 56. | The presentation tests measure a window at zero bytes; the matrix under 1.4. |
| The Unity comparison | **held** | Against real avatars, once Unity is installed and the kernel can run out of process. | |

## The Phase 1 parity rows

Six rows of the [matrix](../07-appendix/05-resonite-feature-parity.md) land here, all core.

| Resonite feature | Status | What exists | What is next |
|---|---|---|---|
| Making modular content | **not started** | | Slice 3: modules imported by hash. |
| Node library | **in progress** | The built-ins of version 1: arithmetic and rounding, `smooth`, `previous`, `delay`, `sample`, `now`, `vec`, `color`, `log`, and thirteen over collections: `count`, `contains`, `pick`, `getKey`, `setKey`, `removeKey`, `indexOf`, `add`, `insertAt`, `setAt`, `removeAt`, `remove`, `clear`. | The rest with the Kindling standard library, slice 11, with the coverage table. |
| Component categories | **not started** | `core.mesh`, `core.light`, `core.audioSource`, `core.grabbable`, `core.toggle` and the entity schema from Phase 0. | The native component families of Phase 1, slice 11. |
| Value types | **in progress** | The schema's field types, `Angle`, `Duration` and `Time` over `Float`, `Resident`, and four collections: `List`, `Array`, `Dictionary`, `Bag`. | The remaining Resonite value types as the libraries need them. |
| Dynamic variables | **done**, in this build | Context values replace name lookups: typed, late-bound, a typed error when missing, a closed scope to hide a scope's values. | A stable id per name, the three scopes as more than a name's first segment, reparenting. |
| Collections | **done**, within a layer | Merge rules and budgets as above; a bag mints an id per item so duplicates stay distinct; `pick` replaces the multiplexers. | Across the wire with replication v1; `isReadOnly`, `unpackPair`, `splitString`, `joinString` and integer keys; a per-tick arena; a compact chronicle entry for an item change. |

## Slice 1: the language runs

Committed on `main` in five milestones, each green when it landed: `a1ba94d` and `b7b9cfd`
(expressions, types with units, signals and drives), `556a8fb` (statements, handlers, functions,
the VM and tests), `2fd8008` (context values), `30d31cd` (collections), and the Door's world.

**What was built.** Kindling gained a lexer and parsers for expressions and statements with spans,
and its printer prints bodies verbatim, so every Phase 0 vector reproduces byte for byte. The type
catalogue is the schema's field types plus `Angle`, `Duration`, `Time` and `Resident`, and
arithmetic on unit types is checked at compile time: `Float * Angle` is an `Angle` and `Angle *
Angle` is an error naming both spans. A new `Embers` folder holds the checker, the compiler and
the runtime; a new `Vm` is the typed stack machine, with fuel of 10,000 per Ember per tick, `try`
and `recover`, no native handles, and virtual time with a seed per Ember so a run replays. Signals
are nodes in the reactive graph, memoized, with `previous`, `delay`, `sample` and `smooth` as the
only delay edges; a cycle through none of them is `CycleDetected`. Handlers go through the handler
queue and their writes land through the front door at the next intake. Context values and
collections came in milestones 3a and 3b, and the [Kindling spec](../../specs/kindling/README.md)
records the grammar, the rules and what each built-in does.

**The verification the plan asked for.**

| Check | Result |
|---|---|
| `dotnet test Hearth.slnx` | 247 tests pass: kernel 196, Kindling 19, host 20, replication 8, presentation 4. Each signal computes once per change; an idle Ember evaluates nothing; the same seed and ticks give the same replay. |
| `py -3.10 -I sdks/python/smoke_threshold.py` | 34 checks pass. |
| `hearth kindling test specs/kindling/vectors/door.kindling` | The Door's own test passes. |
| `hearth host run corpus/worlds/door-world --ticks 120 --fire Knock.pressed(alice)` | The leaf turns to 95 degrees in 36 ticks after the knock and the chronicle is still from then to tick 120. The plan wrote the command without `--fire`: the Door opens only on a knock, and nothing else could knock, so the host gained the option. |
| `tools/benchmarks` | The Door rows: a cold compile of 542 us, an attach of 2.5 ms, a tick with 2,400 idle Doors attached at the cost of a tick with none, 8.0 us for a tick with a handler run, and 219 us for the Door's own test. [Results](../../tools/benchmarks/RESULTS.md). |
| `check_docs` and the product PDF | Clean, and rebuilt. |

## Design calls taken in slice 1

Each is recorded where it lives, in the [Kindling spec](../../specs/kindling/README.md) or the
[behaviour design](../03-architecture/03-behaviour-system.md). None was yours to decide; each can
be changed while the grammar is a draft.

- A local is declared with `var`. There are no implicit locals, so a typo cannot create one.
- `status` is an implicit writable `String` on every Ember. An unhandled error lands on it and in
  the chronicle once for each distinct message.
- A need is an engine call, met unless the world withholds it, or a catalogue scope, met when the
  resident attaching the Ember holds it.
- Ports are lowerCamelCase, so the Door's knock is `Knock.pressed`.
- A signal, an output, a drive, a default or a guard calls only a function that writes and emits
  nothing.
- A handler's writes land at the next intake, and handlers within one tick read each other's writes.
- Nothing runs on a value that is not there: a chunk reading an unbound use, or a signal whose last
  evaluation failed, fails with the cause.
- A `use` is typed by the place it is written; a default that reads one is evaluated once, when the
  Ember attaches.
- An array merges as a whole, a list per item, a dictionary per key and a bag per minted id; a
  collection with no declared budget takes 1,024 items and 65,536 bytes; a bag has no literal.
- A world folder holds `world.body.json`, `kindling/`, `schemas/` and `world.sha256`, and an Ember
  adopts the component the world saved rather than adding one of its own.

## Bugs the tests and the runs found

- **A loaded world's Ember added a second component.** The first run of the Door's world reported
  three components where the body held two: attaching an Ember always added a component with the
  declared defaults, beside the one the world had saved, and the Ember would have run on the new
  one with the saved parameters ignored. An Ember now adopts the component it is attached to.
- **A drive's first evaluation lost its base.** A write to a collection was posted as the difference
  from the node's previous value, and on the first evaluation there was none, so an add would have
  gone as a whole write and replaced a concurrent writer's item. Found while writing the test for
  it, before it was committed. The difference is now taken against the field's value in the world
  as it stands.
- **A `provide` never landed.** The nodes that post a provided value were never built, and a test
  that read one from an Ember below found nothing.
- **A missing use reported nothing, and a stale mismatch stayed.** The first settle pass after
  attach did not put an unbound use on the dormant list, and a type-mismatch error stayed there
  after the provider gave the right type.
- **An item change on a never-written field.** Planning it from a field with no value failed; it
  now starts from the empty collection of the field's type.
- **A benchmark that could not end.** A first context benchmark added 48,000 entities under one
  root and ran 20,000 iterations of a 2.5 ms tick. It was killed, and the benchmark now adds and
  removes pairs with an iteration count that matches the cost.

## What is open

- The ten-developer study: the SDK, the test world and a timing script are prepared near the
  phase's end; you arrange the people.
- The one subjective pass with the headset worn, and the redundant per-user copy of the .NET SDK.
- A handler whose sibling appears after its Ember attached stays dormant until the Ember attaches
  again. An unhandled error reaches the chronicle and the status, not yet its owner's feed.
- The headset half of the matrix under 1.4, which needs SteamVR and the headset on the desk.
- The laptop's battery, worn to about 4 percent of its capacity after 40 cycles. A firmware reset
  cleared the processor cap it had caused; the pack itself is yours to replace.
- A comparison of the old full-packet path against the poses-only one, if the stall's cause is
  wanted rather than its bound. It would want hours of runs on one machine state.
- Incremental ordering of the reactive graph: an attach costs 2.5 ms because the graph derives its
  evaluation order again over every attached node. Work for slice 3.

## Where to read next

- [Phase 0 log](06-phase-0-log.md) for what stood before this phase.
- [Roadmap and staffing](02-roadmap-and-staffing.md) for the twelve rows and gate G2.
- [The Kindling spec](../../specs/kindling/README.md) for the grammar and its rules.
- [Values, bridges and extensions](../03-architecture/12-values-bridges-and-extensions.md) for
  context values and collections as built.
