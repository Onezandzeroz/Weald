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
| Entity model | **partial** | The Phase 0 entity tree, components, relations with the three on-removed rules, layers with drafts and promotion, the one front door, the chronicle with replay, canonical form and the content hash. An Ember's compiled schema registers like any component, with field ids stable across reordering. A native component is defined once in C# and its schema is generated as the kernel compiles, the content hash is a trie kept up to date as the world changes, and a still scene's packet is kept while nothing changes. A Prototype is an entity carrying `core.prototype`; an instance materialises its body as ordinary entities with derived ids and is edited through `core.override` components, a resident's own edits captured at the front door; sockets take another Prototype's instance; a pinned instance stays on its snapshot. Not yet: variants; modules by hash; the text of a Prototype in Kindling. | 249 kernel tests, among them the architecture rules checked against compiled metadata, the generated schemas held to their golden files, the kept trie held to one built from the state after any sequence of changes, a still scene's packet held to the one before it, and eighteen that materialise an instance, follow its Prototype, keep an override through the Prototype's change, refuse what no override can say, and load it all back from a record. Slice 3 is in progress: milestones 3 and 4 are next. |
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

**Milestone 2, Prototypes as data, as designed on 2027-01-01** (mine unless you say otherwise;
built in the order listed):

- A Prototype is an entity carrying `core.prototype`: `parameters`, a map from name to a tagged
  default; `sockets`, a map from name to a body path; and `affordances`. Its body is the entity
  subtree under it. Its ports are an Ember's: an Ember on the Prototype's root compiles to a schema
  with events and actions, as it does today, so there is no second port model.
- An instance is an entity carrying `core.instance`, `prototype`, `tracking` and `snapshot`, whose
  children are a body materialised from the Prototype: real entities, with ids derived from the
  instance's id and each path, so a path keeps its entity across recomputes and everything
  downstream, the packet, replication and Embers, sees ordinary entities. The instance entity takes
  the Prototype root's place, and its own transform is its own.
- An override is one `core.override` component on the instance: `op` (`set`, `remove`, `move`,
  `add`), `path`, `field`, `value`, `parent`, `index` and `prototype`. One edit is one component:
  chronicled, replicated, inspected and undone like any other, in the order of the instance's
  component list. A path is the names from the body's root, `Frame/Shelf`, with `[n]` for a name
  repeated among siblings; a field is named, not numbered.
- A resident's edit inside an instance is captured at the front door. A field write, a removal or a
  move on a materialised entity becomes an override on the instance that owns it, the nearest
  instance above. The system's writes, an Ember's drives among them, are not captured: they are the
  world running. Content is added under an instance through a socket and a Prototype, never by a
  bare add.
- When a Prototype changes, its tracking instances recompute in the tick's intake phase. Only what
  differs is written, and a field the instance's own logic has moved is left alone unless it is
  overridden: three values decide, the one the Prototype last gave, the one there now and the one
  the Prototype gives now. A pinned instance keeps a snapshot of the body it was pinned to, as text
  on the instance.
- A socket is a named body path where content may be added, and an add places an instance of
  another Prototype there. An override whose path has left the Prototype is kept and not
  materialised, and the chronicle says so.
- For now a record saves materialised bodies as the ordinary entities they are. Leaving them out
  and recomputing on load is the persistence slice's question.

**Milestone 2 as built**, 2027-01-01, in the order above, with the calls taken on the way.

*Three schemas and a minor.* `core.prototype`, `core.instance` and `core.override` are defined like
the other native components and generated with them; `core.entity` is at 1.2 with `bodyPath` and
`instanceOf`, a link that cascades, so removing an instance removes its body. There are eleven
golden files, each held byte for byte and by its fingerprint. An override's `op` is an enum, and
its `fields` is a map from a field's name to the value in its tagged form, so an override needs no
schema to be read and a client a minor behind can carry one it cannot interpret.

*A body as data.* `Body` reads a Prototype's subtree as a tree of elements and the parts on them,
each with its fields; the root's mark is read with it, so a snapshot keeps the Prototype's sockets.
Each element is named among its siblings by its name, or by six characters of its source when a
sibling shares the name or it has none, which is what keeps a path steady as other siblings come
and go. `Body.Write` is compact text with every value tagged, `Body.Hash` is what a Prototype is,
with a version label, and `Body.Parse` reads a snapshot back. A copy's id is
`Derivation.Of(instance, source)`: the first sixteen bytes of a hash over a domain, the instance
and the source, so it is the same on every machine and never an id anything else has.

*The runtime.* `PrototypeRuntime` binds to the tick loop and settles after each intake, in passes
of up to sixteen, since a pass can place a nested instance that the next pass materialises. A
recompute reads the body from the Prototype or the snapshot, writes the structural overrides into
it and then the field overrides, and diffs it against what is there: a new element is added with its
derived id and its parts in one commit, one that left the body is removed, one that hangs elsewhere
is reparented through the front door's own parent write, and where the order differs it is written
once every element is there. Fields follow the three-way rule above. A settled instance costs
nothing: a recompute with no difference writes nothing.

*Behaviour inside a Prototype.* An Ember on a Prototype's root, or anywhere in its body, runs in
each instance on its own: a materialised part whose schema a brought-up Ember compiles to is
adopted as a loaded world's components are, and retired with the part. An Ember whose component
  leaves the world in any other way is retired at the next intake, so none runs again against an id
  nothing answers. An Ember's writes are the system's and are never captured as overrides.

*The front door, widened for bodies.* Three rules changed, each in the front door's own terms. A
set may build on what an earlier change of it creates: attach to it, hang under it or write one of
its fields, with the set still checked whole before anything lands, which is what a replicated
batch will need too. Only the system may write an entity's `children` or `components` list, and
only as the same members in another order. And nothing more may be done in a set to what an
earlier change of it removes: the first version of the runtime removed an element and then wrote
its path, and the world crashed at execution instead of refusing at planning.

*The capture.* `World.Commit` asks `Capture` to rewrite a resident's set before it is planned. A
field write on a materialised element becomes a `set` override on its instance, one per element and
grown by each write, beside the write itself, so the change shows at once; a part's field is keyed
by its schema's short name as it is, `toggle.isOn`. A parent write becomes a `move` beside the
write, a removal a `remove` beside the removal, and removing what an `add` placed undoes the add.
Refused, with the reason `materialised` and the instance named, and with nothing landing: a bare
element or a part added under a materialised element or an instance's root, a derived part removed,
a list, a mark or a context written, and an item change. The same set comes back when nothing in it
touched an instance, so an ordinary commit allocates nothing.

*The calls taken.*

- The files live with the entity model, in `Hearth.Kernel.Model`; there is no
  `Hearth.Kernel.Prototypes` namespace. A class and a namespace of one name made `Prototypes.Instantiate`
  resolve to the namespace from the tests.
- A repeated name is `Shelf#1a2b3c`, not `Shelf[2]`: the suffix follows the element wherever it
  moves, where an index would name whichever sibling came to be second.
- A removal and a move land at once, as a field write does, not at the next settle.
- An override's `fields` is one map per element, not a `field` and a `value` per component: a
  grab that writes a position each frame grows one override instead of adding one each tick.

*What the tests found.* An override's `op` was written as a string where the schema says an enum,
so every explicit override was refused by validation and, with it, the resident's own write. A move
rewrote the moved element's path without reparenting it, so the old parent's diff then took it for
gone and removed it. A placed element had a name in the body and none on its entity. A part placed
with its element would have shared the element's id. An override's value was read back as raw text
rather than as the value it tagged. The body was not given its paths before the structural
overrides were applied. Every recompute wrote each element's marks again, a commit per settle for
nothing. Each is a test now.

Milestone 2 is complete: 305 tests pass, kernel 249. `hearth host run` creates the runtime with the
world's Embers, prints how many instances the world holds, and each notice a recompute gives.

**Open from milestone 2, for milestone 4 or later:** `hearth host run --fire` names a component by
its short name and insists on exactly one in the world; with a Prototype and its instances there
are several, so the corpus world of milestone 4 needs a way to name an instance's part. A save
keeps materialised bodies as they stand; whether a record leaves them out and recomputes on load is
the persistence slice's question.

**Milestone 3, variants, modules and the text, as designed on 2027-01-01** (mine unless you say
otherwise; built in the order listed, each green before the next):

- *Variants.* A variant is an entity carrying `core.variant`, a group and a name, under the
  Prototype's root, with `core.override` components of its own: the same records an instance
  keeps, so one mechanism covers both. It is not part of the body, which the reader skips along
  with anything under it. Its opinions apply after the body and before the instance's own
  overrides, so an instance's override of the same field wins. A Prototype names a default per
  group (`core.prototype` 1.1, `defaults`), an instance chooses one per group (`core.instance` 1.1,
  `choices`), and a group with no choice, or a choice the Prototype no longer offers, takes the
  default. A variant is edited with the same calls as an instance, naming the variant's entity. A
  pinned instance snapshots the body with its chosen variants applied, so the hash it stays on is
  the base it was shown.
- *The text.* The pack gains `prototype`, `variant` and `instance` beside `ember`. A prototype
  holds its parameters, its sockets, its affordances, a variant group, its entities as a tree
  with components by their schema's short name and typed literal fields, and Embers written where
  they attach. An instance names its Prototype, its own fields, its variant choices and its
  overrides by path. The printer prints each in one canonical form, so text parses to itself; a
  compiler builds a prototype's subtree through the front door, field ids resolved by name from
  the registry; and the world can be printed back as the same grammar, so a Prototype's text, built
  and printed again, is the text it came from. An asset is written by its hash and format until the
  persistence slice's store can resolve a name to one.
- *Modules.* A module is a folder with a manifest: its name and version, what it exports, and each
  import pinned by the content hash of the imported module's canonical text. A load checks each pin
  against the module it reads and refuses a mismatch with both hashes named. Everything a module
  does not export is its own, and the linter says so: a reference from one module to a declaration
  of another that is not exported, or to a module not imported, is an error with its span.

*Variants as built*, milestone 3's first item, 2027-01-01. `core.variant` holds a group and a
name; `core.prototype` is at 1.1 with `defaults` and `core.instance` at 1.1 with `choices`; there
are fourteen golden files. A variant hangs under the Prototype's root with `core.override`
components of its own, and the body's reader skips it, so it is one mechanism with an instance's
edits and needs no second data shape. `Variants.Take` works out the ones an instance takes, by
group in ordinal order: the one it chooses where the Prototype offers it, else the Prototype's
default, else none. The runtime lays their opinions over the body before the instance's own
overrides and then clears the marks that would make them overrides, so what a variant sets is the
base the instance is given: an instance's override returns to the variant's value when withdrawn,
not to the Prototype's. A pinned instance snapshots the body with its variants applied. The calls
are `Prototypes.Offered`, `Offer`, `Default`, `Choose` and `Unchoose`, and a variant is edited with
`Set` and its kin, naming the variant's entity. 312 tests pass, kernel 256.

*What the tests found.* The world announces a component as it lands, before its owner's list
carries it. Telling an instance's own component from a variant's by looking at the owner at that
moment lost the nested instance a socket places, so a `core.instance` component is taken as
making its owner an instance by itself.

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
