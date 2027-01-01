---
title: "Values, bridges and extensions"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Values, bridges and extensions

This document defines Hearth's value layer and its three doors to the outside world. The value layer covers context values, resident variables, collections, value types, the Kindling standard library and the native component library. The doors cover bridges, account linking and extensions. Read it after [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md), which defines what values attach to, and [Behaviour system](03-behaviour-system.md), which defines how logic reads and writes them. It is the "Where" for every row labelled Values in the [parity matrix](../07-appendix/05-resonite-feature-parity.md).

## Why these matter

Resonite's value system has real power and real gaps.

**Dynamic variables** are Resonite's in-world service discovery: a slot declares a named space, components bind by traversing the hierarchy, and default spaces under the world root and each user root power modular avatars. The same wiki documents the races: a created or deleted variable, a rename, a duplicated slot or a reparenting may fail to bind and need a delay of two or more updates ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**Cloud variables** are the persistent cross-world API: definitions name a path, a type, permissions and a default, values follow the resident into every world, ProtoFlux calls cap at 30 a minute, and sessions on different hosts never sync in real time ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**Collections** reached ProtoFlux only in build 2026.8.26, and even then scripts cannot allocate a synced collection and the inspector barely edits one ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**Outside software** gets three doors: HTTP as GET and POST of strings, WebSocket as text frames, OSC as UDP packets. None can authenticate: userinfo in a URI is ignored and BasicAuth is unsupported. JSON must be parsed by hand, and the wiki warns that the world model is open to everyone, so passwords and personal information do not belong in it ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**Plugins** are raw C# DLLs loaded with a launch argument, with no sandbox and no distribution system. A data model rule locks sessions: others cannot join a host running a model-modifying plugin unless they run the same version ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Each needs a cleaner design for builders, and each needs one for agents, where the need is sharper. An agent cannot safely consume untyped strings from unauthenticated pipes, and it cannot honour a consent rule it cannot see. Agents need typed, inspectable values with readable access rules, and authenticated, budgeted, logged bridges. The rest of this document designs both.

## Context values

A context value is a typed value that an entity or a Prototype provides to its descendants [Hearth design]; Resonite's dynamic variables serve the same need, and the table below compares the two. A provider declares it once:

```
entity Body {
  provide outfit.accent: Color = #2a4d69
}
```

Any descendant reads it with `use`:

```
ember JacketTrim {
  signal accent: Color = use outfit.accent
  drive Trim.tint := accent
}
```

The reactive core resolves each use at bind time, as part of the dependency graph. A use is one graph edge: reading costs nothing per tick, and no hierarchy scan runs on any pulse. When a provider appears, moves or disappears, binding settles in the frame the change happens.

A context name maps to a stable ID, as field IDs are permanent (principle 4, stable identity). Renaming is a refactor operation with find-usages.

A use with no provider is a typed error, `context.missing`, reported by the linter before a session runs (principle 7, nothing fails silently). There is no silent null.

Resolution is inherited by default: a use walks up the ancestors to the first provider. A scope declared `closed` refuses inherited uses, the deliberate counterpart of Resonite's `OnlyDirectBinding` ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Three scopes exist by default [Hearth design]:

| Scope | Bound to |
|---|---|
| `world` | The world root |
| `body` | The resident's root |
| `personal` | The private space, the private layer above every world |

Dotted names form namespaces: `body.clothing.accent`, `world.rules.maxSpeed`.

**As built, 2026-12-31 (Phase 1, slice 1).** A context value is a field of the entity: `core.entity` 1.1 carries `context`, a map from a dotted lowerCamel name to a tagged value, and `contextClosed`. `ProvideContext` and `DropContext` go through the front door and merge per name at execution, so two provides in one change set both land. In Kindling, `provide name: Type = expression` is a declaration of the Ember and lands on its own entity whenever the expression changes; `use name` takes the type of the place it is written, and the binding checks the provider's value against that type when the Ember attaches (an `Int` widens to a `Float`). `use` binds to the nearest provider above the Ember's entity, itself first, as one edge in the reactive graph, and binds again after each intake when a provider appeared, moved or disappeared. A use with no provider is `context.missing` on the Ember's dormant list and in the chronicle; what reads it waits, and a body that reads it raises the same error. An entity whose `contextClosed` is true is a closed scope: the walk ends after its own values. A default that reads a use is evaluated once, when the Ember attaches. The grammar is in [the Kindling spec](../../specs/kindling/README.md).

Not built yet: a stable id per name (a name is a string today), the three scopes as anything more than the first segment of a name, reparenting (so a use never moves for that reason), and a linter pass over a whole world before a session runs; today the report comes when each Ember attaches.

**Modular content.** A Prototype declares sockets where instances add content. A module uses the body's context through `use`, so a jacket fits any body that provides the expected names. The override pattern runs the other way: a module provides a value that a base uses with a default, so removing the module leaves the default standing. This supports the modular content pattern Resonite's wiki documents; the races cannot happen because resolution is a graph edge ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

| | Resonite dynamic variables | Context values [Hearth design] |
|---|---|---|
| Typing | Declared per component; same name and type sync together | Declared on the provider; a use takes the type of the place it is written, and the binding checks the match when the Ember attaches |
| How binding works | A component traverses up the hierarchy and rebinds on every change | Resolved when the Ember attaches and after each intake as an edge in the reactive core; an idle tick scans nothing |
| Races | Creation, deletion, rename, duplication and reparenting may need delays of two or more updates | Binding settles in the frame the change happens |
| Naming | Strings with periods as a best-practice pseudo-namespace | Dotted namespaces on stable IDs; rename is a refactor |
| Default scopes | World, User and Dash spaces | World, body and personal |
| Reading and writing from logic | Read and write nodes by path; direct field writes carry a frame delay | `use` in any signal, `provide` on any entity or Prototype |

For agents, context values appear in `entity.describe`, so an agent reads what a body provides before it acts. `entity.setContext(entity, name, value)` writes one under a capability check.

## Resident variables

A resident variable is a value the resident owns, not the world [Hearth design]; Resonite's cloud variables are the comparison in the table below. The data belongs to the resident. A definition is a schema: name, type, default and access. Values live in the resident's record, on the official cloud or a self-hosted one (principle 9, open kernel, honest cloud).

Access is per variable, over two questions [Hearth design]. Who: `anyone`, the definition owner, the value owner, or contacts of either. Where: any world, or only in the private space, which is the safe context. Read, write and list are set separately.

Types cover primitives, vectors, colours, strings up to 8,192 characters, dates and times, and JSON documents; Resonite supports neither references nor JSON, with the same string cap ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Limits, as Hearth targets [Hearth design]: 1,000 definitions per resident, 20,000 per group, 120 writes per minute. Values up to a declared size sit outside the storage quota.

**Sync.** The cloud pushes changes, so a write is visible in every open session within two seconds (target, to be measured). Offline writes queue and land on reconnect. Concurrent writes settle by last write wins, and the chronicle records every write.

**Privacy.** The resident sees every variable, who read it and when, and can delete any of them (principle 6, consent before perception, and the rule that [memory belongs to the resident](../04-ai/01-ai-architecture-overview.md)). Reads by worlds are logged, so the resident can audit who pulled what.

**Interfaces.**

| Interface | Calls |
|---|---|
| Kindling | `resident.get(name)`, `resident.set(name, value)` |
| Threshold | `variable.get`, `variable.set`, `variable.list` |
| Public API | REST and push over the same scopes |
| Service resident | The platform's service resident answers the same commands |

**Admission rules.** A session policy may consult resident variables and group membership to allow, deny, assign a role or gate a join on registration, with a custom denial message. Resonite does this through headless config strings, and its wiki notes the settings are not available in the in-game UI ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). In Hearth the policy lives in the world record, one reviewable expression, so anyone can read what the door checks before knocking [Hearth design].

| | Resonite cloud variables | Resident variables [Hearth design] |
|---|---|---|
| Owner | Definition per user or group, values per owner ID | The resident; the definition is a schema in their record |
| Types | Roughly 30 value families, no references, no JSON | Primitives, vectors, colours, strings, dates and times, JSON |
| Rate limit | 30 reads or writes a minute from ProtoFlux | 120 writes a minute |
| Cross-host sync | None in real time; five minute reads, 30 second buffered writes | Cloud push, under two seconds (target, to be measured) |
| Definitions | 256 per user, 8,192 per group | 1,000 per resident, 20,000 per group, values free up to a declared size |
| Audit | A safe-context flag | Per-variable access rules, logged reads, resident-visible history, deletion |
| Admission control | Headless config strings, hidden from the in-game UI | Session policy in the world record, reviewable |

## Collections

Collections are lists, arrays, dictionaries and bags of values, references or types. Each declares its merge semantics, so concurrent authors get a defined result [Hearth design]:

| Kind | Merge semantics |
|---|---|
| Array | Atomic per write. Concurrent writers produce one whole version. |
| List | Merges per item. Concurrent adds both land, in insertion order. |
| Dictionary | Merges per value. Additions and removals settle by last editor. |
| Bag | Items keyed by ID, so duplicates stay distinct. |

Budgets apply: an Ember declares element counts and byte sizes (principle 10, budgets everywhere).

Kindling provides the collection operations: `forEach`, `add`, `contains`, `getAt`, `getKey`, `setAt`, `setKey`, `indexOf`, `insertAt`, `remove`, `removeKey`, `removeAt`, `count`, `clear`, `isReadOnly`, `unpackPair`, `splitString`, `joinString`. Resonite added its collection operations to ProtoFlux in build 2026.8.26 ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Two Resonite limitations disappear: scripts may allocate collections as state, and the inspector edits any collection directly ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Resonite's three multiplexer components become one call, `pick(collection, index)`, usable from any signal.

**As built, 2027-01-01 (Phase 1, slice 1).** Four field kinds in the kernel: `list(T)`, the `array(T)` and `bag(T)` kinds added here, and the schema's `map(string, T)`. Item changes go through the front door: `AppendItem`, `InsertItem`, `SetItemAt`, `RemoveItemAt` for a list, `SetKey` and `RemoveKey` for a dictionary or a bag. Each is planned as a whole write of the field from the latest value the change set has planned, so two writers in one change set both land: a list takes each other's appends, a dictionary settles each key by its last editor and a removed key removed twice is gone, a bag keeps each item under its own id, and an array takes no item change and is written whole. The merge holds within a layer; on the wire it comes with replication v1. A budget is two optional fields of a field definition, `maxElements` and `maxBytes`, and a value over either is `BudgetExceeded` with the budget, the actual and the unit in its details; in Kindling a declared collection takes 1,024 items and 65,536 bytes unless it declares otherwise, and a body's write over the budget lands on the status before anything is written. In Kindling, `List(T)`, `Array(T)`, `Dictionary(String, T)` and `Bag(T)` are types, `[a, b]` and `{"k": v}` are literals typed by their place, and a bag has no literal: a writer mints an id as it adds, an Ember from its own count (`{component}#{n}`) so a replay mints the same ids. A handler's write to a list, dictionary or bag lands as the changes to its items, taken against the value the body read, so another writer's changes in the same tick land too; an output or a drive is the derived value and replaces whatever else landed in its field. The built-ins are `count`, `contains`, `pick`, `getKey`, `setKey`, `removeKey`, `indexOf`, `add`, `insertAt`, `setAt`, `removeAt`, `remove` and `clear`, each giving a new value; `pick` reads an item or, for a dictionary or a bag, a key, and stands in for `getAt`. `foreach` walks a list's items or a dictionary's or bag's keys. The grammar is in [the Kindling spec](../../specs/kindling/README.md).

Not built yet: `isReadOnly`, `unpackPair`, `splitString` and `joinString`; integer keys on a dictionary; the collection merge across the wire; a per-tick arena for collections, as each built-in gives a new value and a loop that adds many items copies the list each time; and a compact chronicle entry for an item change, which is recorded today as the whole value before and after.

## Bridges to other software

Bridges carry traffic between Hearth and outside software [Hearth design]. Four kinds ship: HTTP, WebSocket, OSC in both directions, and MIDI as a native input source. Twitch chat and OBS control ride on the WebSocket and HTTP bridges ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Seven rules govern every bridge [Hearth design]:

1. **One owner.** The bridge runs on one named resident's client, named on the component.
2. **One reason.** A plain-language reason written by the builder is shown at consent and stored on the component.
3. **Consent per host, remembered and blockable.** The owner allows or blocks a host once and edits the list later; a denial is typed.
4. **Credentials live in the resident's vault and never in world data.** Headers and tokens come from the vault at request time. A world saved with a credential inside fails the save.
5. **Budgets.** Each bridge declares a rate limit and a byte budget, shown in the inspector (principle 10).
6. **Responses are untrusted input.** Bridge data carries `untrusted: true`, per the OWASP agent threat stance in [Safety, governance and law](../04-ai/09-safety-governance-and-law.md). A handler that routes bridge text into a prompt gets a linter warning.
7. **Private space by default for sensitive bridges.** A bridge that touches resident variables runs in the private space unless the owner moves it out.

**HTTP.** Every method, JSON and binary bodies, streaming responses, declared timeouts. Results are typed: `OnResponse` for the body, `OnError` for a transport failure, `OnDenied` for a consent refusal, in the error path like Resonite's nodes ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**WebSocket.** Text and binary frames, reconnect with exponential backoff, and a keepalive interval the bridge declares. Resonite drops a connection that sees no traffic for 60 seconds and leaves heartbeats to the server; Hearth keeps the connection alive client-side.

**OSC.** In and out over UDP, on ports the user chooses. The default profile matches the address space VRChat uses, `/avatar/parameters`, so existing face tracking, eye tracking and haptic tools work unchanged ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

| Resonite's documented limit | The Hearth answer [Hearth design] |
|---|---|
| No authentication: userinfo in URIs ignored, BasicAuth unsupported | Auth headers and tokens from the vault |
| Text only: GET and POST decode the whole response as a string | JSON and binary bodies, streaming responses |
| No JSON: parsing by hand in ProtoFlux | JSON is a value type with collection operations |
| 60 second keepalive: the server must send traffic or the client drops | Client-side keepalive, reconnect with backoff |
| One user must run the request, checked by the builder | One owner declared on the component |
| World model open to everyone, so secrets are unsafe | Values behind capability scopes; secrets never in world data |

```mermaid
flowchart TB
    W["Bridge component in the world tree"] --> O["Runs only on the owner client"]
    O --> C["Consent check for the host"]
    C -->|"denied"| D["OnDenied typed error"]
    C -->|"granted"| V["Vault releases credentials"]
    V --> N["Request with declared budget"]
    N --> R["Response arrives marked untrusted"]
    R --> H["Kindling handler sees the untrusted flag"]
```

## Account linking

Account linking uses OAuth 2.1 with OIDC, in both directions [Hearth design].

**Outbound.** Hearth acts as a client. A resident links Discord, GitHub, a Patreon-like sponsor account or an email address. An agent links its operator of record, so the person responsible for it is verifiable.

**Inbound.** Hearth acts as a provider. Applications request scoped tokens for profile, inventory, worlds and variables; the resident consents to each scope. Client registration runs through a review in the Commons instead of Resonite's manual email approval, which its wiki calls case by case ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

**In world.** Resonite documents no component or node support for OAuth, and ProtoFlux cannot handle the redirect requirement ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). A Hearth bridge component opens the consent screen in the private space, where only the owner sees it. The redirect lands there too, the token returns to the vault, and the world receives only what the resident agreed to share.

## Extensions

Extensions are how outside code enters Hearth, in three tiers [Hearth design]:

| Tier | What it is | What it may do |
|---|---|---|
| Content | Kindling and Prototypes | Anything the world's policy grants. Nothing to install; it syncs and saves with the world. |
| Sandboxed modules | WebAssembly components with explicit capability grants | Devices, codecs, importers, tools, UI panels, bridges. Fuel and memory bounds apply like any Ember. |
| Signed native drivers | Hardware and codec code with a Hearth signature | Loaded through the adapter interfaces in [Runtime](08-runtime-services-and-renderer-contract.md). Never touches the data model. |

Distribution runs through the Commons with signatures on every package. A world pins the extension versions it uses. A missing extension makes that content dormant for that client: the session never breaks and nobody is locked out for lacking a version (principle 4). This replaces Resonite's rule that model-modifying plugins lock a session to matching versions ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

One rule makes the tiers hold: anything that adds persistent data declares a schema, and anything with a schema is content. Extensions compute. Content remembers. A driver that wants to store a new kind of field ships its schema as content, which keeps the saved format open to every client.

## Value types

Kindling value types cover the range of Resonite's 55 documented value types, without its split between the data model and ProtoFlux type systems ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]) [Hearth design].

| Family | Types | Syncable |
|---|---|---|
| Signed integers | SByte 8 bit, Short 16, Int 32, Long 64 | Yes |
| Unsigned integers | Byte, UShort, UInt, ULong | Yes |
| Floating point | Half 16, Float 32, Double 64, Decimal 128 | Yes |
| Logic and text | Bool, Char, String | Yes |
| Vectors | 2, 3 and 4 component forms of Bool, the integer families and the float families | Yes |
| Matrices | Float and Double in 2x2, 3x3 and 4x4 | Yes |
| Quaternions | FloatQ, DoubleQ | Yes |
| Colours | Colour as RGBA floats, ColourRgb without alpha, ColourX as 8 bit per channel with a profile | Yes |
| Dates and times | DateTime, Duration | Yes |
| Locations | Uri, Rect, BoundingBox | Yes |
| Enums | Any declared enum | Yes |
| JSON | A JSON document bounded by a declared maximum size | Yes, size-capped |

Every type in the table replicates under its declared sync class; strings and JSON declare a maximum length for the wire. Strings and asset references are value types everywhere, removing Resonite's split where a string is a value in the data model and an object in ProtoFlux ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). References are typed relations with declared kind, cardinality and lifecycle, covered in [the entity model](02-entity-schema-and-prototypes.md).

## The Kindling standard library

Resonite's wiki lists 473 ProtoFlux node pages across 34 categories, and its union index lists 496 pages, some of which are not nodes ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth ships one Kindling module per category [Hearth design].

| Category | Count | Kindling module | Three operations | Where Hearth differs |
|---|---|---|---|---|
| Actions | 5 | `std.actions` | increment, decrement, writeLatch | Writes go through drives and state |
| Assets | 15 | `std.assets` | attachMesh, sampleTexture, getPixel | Assets are content-addressed references |
| Audio | 3 | `std.audio` | playOneShot, playOneShotAndWait, zitaParameters | One-shots call the audio graph |
| Avatars | 8 | `std.avatars` | equip, fingerPose, nearestHead | The Body Interface and the VRM rig |
| Casts | 1 | `std.casts` | valueCast | Explicit casts with typed errors |
| Collections | 19 | `std.collections` | forEach, getAt, setKey | Declared merge semantics, allocation from scripts |
| Colours | 38 | `std.colours` | fromHex, alphaBlend, toHSV | Colour profiles are explicit |
| Components | 6 | `std.components` | create, list, setEnabled | Schemas expose every field |
| Core | 29 | `std.core` | callInput, constant, display | Packing and inline are language operations |
| Debug | 8 | `std.debug` | debugLine, debugText, clockError | Budget display, chronicle queries, value graphs |
| Devices | 1 | `std.devices` | headset | Input sources through the runtime adapters |
| Enums | 7 | `std.enums` | toNumber, fromNumber, values | Enums are value types with declared ranges |
| Experimental | 2 | `std.lab` | featureUpgradeTest, writeTextToFile | Experiments ship behind flags; file writes through declared storage |
| Flow | 33 | `std.flow` | if, delay, fireOnChange | Named events replace Resonite's dynamic impulses; fuel bounds loops |
| Interaction | 7 | `std.interaction` | buttonEvents, touchableEvents, consumable | Affordances declare interaction; events are typed ports |
| Locomotion | 5 | `std.locomotion` | installModule, switchModule, footstepEvents | Locomotion modules live in the runtime service |
| Math | 37 | `std.math` | clamp, remap, greatestCommonDivisor | Deterministic on the fixed tick |
| Media | 20 | `std.media` | play, pause, clipLength | Typed controls on media components |
| Network | 9 | `std.bridges` | httpRequest, isHostAllowed, requestAccess | Bridges with consent, vault credentials and budgets |
| Operators | 36 | `std.operators` | add, equals, distance | Full operator set with typed errors |
| Physics | 19 | `std.physics` | raycast, characterVelocity, applyImpulse | Queries go through the physics adapter |
| References | 3 | `std.references` | referenceId, referenceTarget, allocatingUser | Typed relations with declared lifecycle |
| Rendering | 5 | `std.rendering` | bakeProbe, renderToTexture, flashHighlight | Through the presentation contract |
| Security | 4 | `std.roles` | allowJoin, denyJoin, assignRole | `role.of` and `can` over capabilities and roles |
| Slots | 20 | `std.entities` | create, destroy, childrenCount | Entities replace Resonite's slots; creation is a draft opinion |
| Strings | 31 | `std.strings` | split, join, format | Unicode throughout |
| Time | 27 | `std.time` | deltaTime, unixNow, formatTimespan | Virtual time keeps replay deterministic |
| Tools | 11 | `std.tools` | equip, dequip, toolEvents | Tools are Prototypes; agents drive them through Threshold |
| Transform | 14 | `std.transform` | setGlobalPosition, localTransform, setLocalRotation | Transforms are entity fields |
| Undo | 9 | `std.layers` | beginBatch, fieldUndoStep, undoableDestroy | Undo removes opinions from a layer |
| Users | 17 | `std.users` | localUser, hostUser, userFromName | Residents include agents and services |
| Utility | 11 | `std.utility` | multiplex, pickRandom, typeName | `pick(collection, index)` replaces Resonite's multiplexer components |
| Variables | 5 | `std.state` | store, setSyncClass, context | Sync classes and context values replace Resonite's tiers |
| World | 8 | `std.world` | openWorld, focusWorld, userJoined | Doors and tabs; events arrive on typed ports |

Every documented node's purpose is covered by the end of Phase 2, and coverage against this list is a tracked metric.

## The native component library

Resonite organises about 600 components into 34 categories ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth ships a native component library, family by family [Hearth design]. The count shipped against the Resonite list is a tracked metric.

| Family | Examples | Phase |
|---|---|---|
| Entities and data | value and reference fields, lists, dictionaries, tags | MVP |
| Rendering | mesh and skinned mesh renderers, text, cameras, lights, LOD groups, skybox | MVP, P2 |
| Audio | clip players, outputs, listener, reverb zones, buses | P2, P3 |
| Media | video players, render textures, capture sources | P2, P3 |
| Physics | colliders, rigid bodies, character controller, joints | MVP, P2 |
| Interaction | grabbable, touchable, pointers, haptics | MVP, P2 |
| Locomotion | locomotion modules, climbing, seats, vehicles | P2, P3 |
| Users and tracking | spawn sets, trackers, eye and face streams, presence indicators | MVP, P3 |
| UI | panels, layouts, controls, generated member editors | MVP |
| World and session | doors, session info, thumbnails, close actions | P2 |
| Permissions and roles | role components, per-verb permission components | MVP, P2 |
| Assets | texture, mesh, audio and font holding, providers, sprite slicing | MVP, P3 |
| Tools | a Prototype tool for each of Resonite's documented tools | P2, P3 |
| Localisation | locale providers, string drivers | P3 |
| Metadata | comments, licences | P3 |
| Debug | debug draw, live feeds, profile overlays | P2 |
| Fixers | batch fix operations with previews, callable by agents | P3 |
| Cloud links | contact, inventory and world submitter links | P3 |
| Generators | maze and procedural kits | P3 |
| Import assistants | import dialogs, legacy adapters for Neos and Resonite content | MVP, P3 |

## What agents see

Every surface here is visible to an agent through [Threshold](../04-ai/03-threshold-agent-protocol.md), under scopes [Hearth design]:

| Tool group | Calls | Scope |
|---|---|---|
| Context | `context.list(entity)`, `context.get(entity, name)`, `entity.setContext(entity, name, value)` | `perceive.scene` for reads, `create.draft` for writes |
| Resident variables | `variable.get`, `variable.set`, `variable.list` | `variable.read`, `variable.write` |
| Bridges | `bridge.list`, `bridge.invoke(host, call)` | `bridge.use`, plus the owner's consent per host |
| Collections | Field reads and writes over any collection | The entity's own mutation scopes |
| Permissions | `role.of(resident)`, `can(resident, action)` | Always granted, like the meta group |

A denial keeps the Threshold shape: a typed error naming the missing scope and the reason. A refused variable read still lands in the owner's log.

## Phases

| Phase | Lands |
|---|---|
| Phase 1 | Context values, collections, the full value type range, the core of the standard library and of the native library |
| Phase 2 | The rest of the standard and native libraries, `role.of` and `can` permission queries |
| Phase 3 | Resident variables and admission rules, HTTP, WebSocket and OSC bridges, account linking, sandboxed extensions |
| Phase 4 | Signed native drivers, MIDI as a native input source, DMX and other device protocols through bridges |

Value types land with the MVP, because every field needs them; Phase 1 completes the range. Context values and collections arrive in Phase 1 so modular content works before the Phase 2 tools. Bridges wait for Phase 3 so consent, the vault and budgets exist before the first outbound connection.

Class follows the [parity matrix](../07-appendix/05-resonite-feature-parity.md). Context values, collections, the value types, both libraries and the permission queries are core: they hold the Phase 1 and Phase 2 gates, because modular content and the tools in the hand need them. Everything from Phase 3 on in this document is tail. It is scheduled, and it may slip a phase without holding a gate.

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) for entities, schemas, relations and layers.
- [Behaviour system](03-behaviour-system.md) for Embers, Kindling, sync classes and the VM.
- [Identity, permissions and security](09-identity-permissions-and-security.md) for capabilities, roles and the threat model.
- [Runtime services and the renderer contract](08-runtime-services-and-renderer-contract.md) for the adapter interfaces native drivers load through.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) for tool groups, scopes and budgets.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md) for the OWASP stance behind untrusted marking.
- [Vision and principles](../02-vision/01-vision-and-principles.md) for the principles cited here.
- [Glossary](../00-executive/02-glossary.md) for terms.
- [Feature completeness against Resonite](../07-appendix/05-resonite-feature-parity.md) for the matrix.
- [Research report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md) for every cited Resonite fact.
