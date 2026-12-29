---
title: "How FrooxEngine works"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# How FrooxEngine works

FrooxEngine is the C# engine behind Neos VR and Resonite; Hearth's designs descend from it. This anatomy comes from public documentation and a read-only inspection of a Neos install, cited with the reports' labels. Hearth copies no code. ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)).

## The data tree

The wiki states it in one sentence: "A world is a tree of Slots. Each Slot holds a list of Components. Each Component has typed Members (fields)." It calls that "the entire architecture" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)). Avatars, UI, meshes, audio and logic are all components on slots; there is no separate game state.

- **Workers.** Anything in the data model is a Worker with "a unique persistent ID"; Slots, Components and Users are all Workers [Verified].
- **RefIDs.** Every world element has "a 64-bit number that is the same for every user", which is how the network refers to elements [Verified].
- **Users are workers.** Each user owns a slot hierarchy under the world root marked by a UserRoot, holding the avatar, hands, locomotion, audio streams and a dynamic variable space [Verified].

Slots carry a transform, an active flag, a `Persistent` flag for unsaved subtrees, and `OrderOffset`-ordered children with ties broken by RefID [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

## Sync elements and change propagation

Every field is a Sync Element: an atomic unit of synchronisation with its own persistent identity. The family spans `Sync<T>`, `SyncRef<T>`, `SyncList<T>`, `SyncDictionary` and `SyncDelegate`, over the common `IWorldElement` interface [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

A change runs the same five steps everywhere [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

1. The local value updates immediately.
2. A change event fires locally, so drivers and ProtoFlux nodes react.
3. The change is queued for network replication.
4. Remote clients receive and apply the change.
5. Remote change events fire on those clients.

```mermaid
flowchart TB
    A["Local value updates"] --> B["Local change events fire"]
    B --> C["Change queued for replication"]
    C --> D["Remote clients apply the change"]
    D --> E["Remote change events fire"]
```

One mechanism therefore gives networking, persistence and undo.

## Value versus reference types

"The most important distinction in Resonite's type system", per the wiki [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

| Value types (structs) | Reference types (classes) |
|---|---|
| bool, int, long, float, double | Slot, User, Grabber |
| float2, float3, float4, floatQ | IButton, IGrabbable |
| colorX, enums, string, Uri | IAssetProvider\<T\> |

Gotcha: string and Uri are value types in FrooxEngine but object types in ProtoFlux. "Don't look for `ValueWrite<string>` in ProtoFlux, it doesn't exist" [Verified]. Hearth makes strings and asset references value types everywhere.

## Data containers, drivers, and the two ways a value travels

**Containers.** `ValueField<T>` and `ReferenceField<T>` are the plain component fields. `DynamicVariableSpace` scopes a namespace; `DynamicValueVariable<T>` is "the workhorse of Resonite data binding". `CloudValueVariable<T>` persists across worlds through the cloud [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

**Drivers.** A driver continuously overwrites a target field, computed locally on each client; the target shows a purple indicator. The components are `ValueDriver<T>`, `ValueMultiDriver<T>` and `ValueCopy<T>`. Wiki naming trap: `ValueDriver.ValueSource` is a member field on the driver, while `ValueSource<T>` is a separate ProtoFlux node. "Same name, completely different things" [Verified].

**Links versus drives.** Two colours distinguish how a value travels [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

| Link (cyan) | Drive (purple) |
|---|---|
| Value synced to all users | Computed locally on each client |
| Saved with the world | Not saved, recomputed on load |
| Written by the writing client | Every client independently |
| Set by ValueCopy, ReferenceCopy | Set by ValueDriver, ValueMultiDriver, ProtoFlux drives |

Hearth hardens the distinction into declared sync classes.

## Interfaces and ProtoFlux bridges

`IField<T>` is "any typed field on any component", `IValue<T>` is "a readable typed value", `IGlobalValueProxy<T>` proxies a global value, and `IButton`, `IGrabbable` and `IAssetProvider<T>` let components meet by capability rather than type name [Verified].

ProtoFlux reaches the data model through bridge nodes. The load-bearing one is `GlobalReference<T>`, a reference to a component field that "must be manually created when using the API"; `GlobalValue<T>` and the Source, Write and Stored families complete the set [Verified].

**The field-level wiring hurdle.** The wiki: "The #1 conceptual hurdle: References point to fields (members), not components or slots. You're wiring field-to-field, not component-to-component" [Verified]. One slider therefore touches several components in several places, and nothing records what depends on what. This property produces most of the spaghetti the [behaviour document](../03-architecture/03-behaviour-system.md) prevents.

## The 22-stage update loop

Worlds update one after another on a single update thread, each update walking a fixed stage list [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)):

```
 1 RefreshBegin
 2 UpdatingStreams
 3 PhysicsSync, PhysicsMoved, PhysicsUpdate
 4 RunningStartups
 5 WorldEvents, RunningEvents
 6 RenderReadbacks
 7 Input
 8 Coroutines
 9 Updates
10 ProtoFluxRebuild, ProtoFluxEvents, ProtoFluxUpdates,
   ProtoFluxContinuousChanges, ProtoFluxDiscreteChangesPre
11 Changes
12 Destructions
13 ProtoFluxDiscreteChangesPost
14 PhysicsSchleduleRefine
15 MovedSlots
16 UserPose
17 AudioSystem
18 ParticleSystems (PhotonDust)
19 MaterialUpdate
20 RenderUpdate
21 ValidatingPermissions
22 Finished
```

Slow work runs on background threads. If an update overruns, "the renderer keeps drawing the last state it has" [Verified].

What it reveals: one simulation thread; a fixed stage order; ProtoFlux interleaved with component updates in three passes, so scripting is a peer of components in the same loop; permission validation near the end of the frame. Hearth keeps the fixed order and a single authority per tick, deriving evaluation order from the dependency graph instead of a stage list.

## Libraries

| Library | What it does | Licence per the reports |
|---|---|---|
| Elements.Core | float3, colorX, MathX | MIT |
| Elements.Assets | MeshX, AnimX, 3DTEX | MIT |
| Elements.Data, Elements.Quantity | Data and quantity types | MIT |
| FrooxEngine.Store | Record storage | Closed; absent from the MIT list [Inferred] |
| ProtoFlux.Core and nodes | Scripting runtime and nodes | Core MIT; most nodes closed [Verified] |
| PhotonDust | Particle systems | Not found |
| SkyFrost.Base | Cloud API client | Not found |
| BepuPhysics2 | Pure C# physics | Apache-2.0 fork [Verified] |
| AssimpNet | Asset import wrapper | Not found |
| LiteNetLib | UDP transport with NAT punch and relay | Fork; not stated |
| LiteDB | BSON record database | Not found |
| Renderite.Shared | Renderer messages and shared memory | MIT |

Sources: ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)), ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

## Process architecture before and after the Splittening

**Before.** "Until the Splittening, FrooxEngine ran inside Unity itself, on Unity's older Mono runtime." Connector classes copied every change into Unity objects every frame. Desyncs between the two scenes were a crash source, bulk slot updates hitched, and a Unity crash took the engine down [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

**After.** Two processes cooperate [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)). `Renderite.Host.exe` is FrooxEngine on .NET 11 and handles "all game logic: worlds, components, ProtoFlux, physics, audio, networking, cloud, saving". `Renderite.Renderer.exe` is Unity with the Renderite renderer; it "draws what FrooxEngine tells it to". They talk "through shared memory queues from the Renderite libraries", and "the renderer knows nothing about worlds or components". Headless skips the renderer entirely. Beta 2025.8.20.1298 reported "massively improved framerate" and less hitching; no benchmark numbers were published [Verified quote; numbers not found] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

Hearth starts at this destination: a kernel process with no engine types, a renderer behind a versioned contract.

## Transport and sessions

The model is host-authoritative. The user who starts a session becomes the host, and "the host holds the authoritative copy of the world" [Verified]. Local changes apply immediately and travel "in a delta batch"; the host forwards and confirms. For simultaneous edits, "the host decides which change wins using version numbers" [Verified]. Fast data such as body tracking and voice uses streams, "not confirmed and may skip values". Control messages handle joining, authentication and asset transfers. Transports are LNL, Steam networking or QUIC. A NAT punch-through server brokers contact; a packet relay is the fallback [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

The cost sits in one sentence: the binary protocol "assumes that both clients have the same version of the code", and sessions on different versions are listed as incompatible [Verified]. Hearth keeps the host model and the deltas, and drops the assumption with field IDs and version tolerance.

## Persistence

Everything saves as **records** (`resrec`), metadata in compressed BSON, in a format designed for forward and backward compatibility; older content is auto-upgraded on load [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

The local Neos install kept records in an encrypted LiteDB whose readable schema strings reveal the CloudX record fields [Verified] ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)):

```
id, ownerId, recordType, name, assetUri,
globalVersion, localVersion,
lastModifyingUserId, lastModifyingMachineId,
description, ownerName, tags, path, thumbnailUri,
creationTime, lastModificationTime, firstPublishTime,
isPublic, isForPatrons, isListed, visits, rating,
randomOrder, neosDBmanifest, submissions
```

A new import gets a `local://` URL, "transferred completely within the session itself". Saving rewrites URLs to `resdb://`; the Neos-era prefix was `neosdb://`. The same asset in several worlds "only counts once against user's cloud quota", so storage de-duplicates by hash [Verified]. When the cloud shut down, `neosdb://` died with it; the Neos Archive project exists to fill that gap [Verified].

## The DataTree format observed in the Neos install

World and avatar payloads are BSON documents compressed with LZ4 (`.lz4bson`) or 7z (`.7zbson`). Slot documents carry these keys, a plain recursive tree [Verified] ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)):

```
Object
  ID                 dashed UUID string
  Name
  ParentReferenceID  UUID of the parent slot
  Children           array of slot references
  Components         array of component documents
```

Each component document carries an assembly-qualified `Type`, for example `FrooxEngine.LogiX.RelayNode`1[[System.String, mscorlib, ...]]`, its own UUID, and sync metadata (`persistent`, `UpdateOrder`, `Enabled`). One sub-document per sync field follows, keyed by the C# field name, each with its own UUID. A field holds a value inline, or a reference as the target element's UUID. Larger assets add `Engine` and `TypeVersions` headers up front. References are dashed UUID strings, never binary GUIDs [Verified].

Two observations matter here. LogiX wires have no separate table: a connection is a reference UUID on the input port, pointing at the output port's element ID [Verified]. And layout positions ride along as sync fields, so visual state is content, which is why content hashes need a canonical form that excludes it [Inferred].

## Inventory highlights of the Neos install

| Item | Observation | Label |
|---|---|---|
| FrooxEngine.dll | 9,026,048 bytes, version 2022.1.28.1335, hot-patched in place by the launcher; depot build is 2021.11.10.1253 | [Verified] |
| Unity runtime | 2019.4.19f1, from the Player.log banner | [Verified] |
| onnxruntime.dll | 24 MB of ONNX inference, running ML inside the engine | [Verified] |
| POpusCodec, RNNoise.NET | Voice encoding and denoising outside Unity | [Verified] |
| BepuPhysics, BepuUtilities | Physics in pure C#, outside Unity's physics | [Verified] |
| LiteNetLib, LiteDB | Transport and record storage | [Verified] |
| CodeX.dll, Mono.Cecil | Code components host, with runtime assembly inspection | [Verified] |

Also present: 45 mostly bypassed Unity module DLLs; no MessagePack anywhere, the DataTree is raw BSON [Verified] ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md)).

## What is closed and what is MIT

FrooxEngine is closed: "Most of FrooxEngine itself is not open source yet", no source licence exists to quote, and a view-only mirror: not found [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). In the Neos era the official repository held issues and a roadmap only, no code and no licence; modding was community-tolerated, with NeosModLoader LGPL and the Neos EULA listed as its governing term [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

MIT-licensed today: Renderite, Renderite.Unity.Renderer, the ProtoFlux core VM, Renderite.Candidates, Resonite.UnitySDK, ResoniteLink, Elements.Core, Elements.Data and Elements.Quantity [Verified]. ResoniteModLoader is LGPL-3.0; ProtoGraph is AGPLv3 [Verified]. Redistributing engine binaries is prohibited under the EULA; reference assemblies and alternative renderers are explicitly permitted. Open-sourcing more is a stated goal, blocked by workflow concerns rather than legal ones [Verified].

For Hearth this is decision 0002's boundary: an independent implementation that copies no code, learning formats from public documentation and shipped metadata only. MIT components are reusable under their licence.

## What Hearth keeps and what it changes

| FrooxEngine | Hearth | Why |
|---|---|---|
| One replicated tree: slots, components, typed fields | Kept. Slots become entities; fields keep per-element identity | The premise works |
| Sync elements with persistent IDs | Field IDs come from schemas, never assembly-qualified type names; unknown components go dormant | Version tolerance instead of lockout |
| Field-to-field references and drives | Typed relations to entities, components by interface and assets; drives become one-line declarations | Removes the top newcomer hurdle |
| Host-authoritative deltas, version-number conflicts | Three channels with per-field conflict policy, plus a chronicle | Streams leave the reliable channel; conflicts list reasons |
| resrec records and content-addressed, de-duplicated assets | Canonical text form, content hashes, migration chain, corpus gate | Formats survive engine releases |
| Engine and renderer in separate processes over shared memory | The presentation contract: a versioned protocol, Godot first, Unity fallback | No crash coupling, replaceable renderer |

The [entity model](../03-architecture/02-entity-schema-and-prototypes.md), [behaviour system](../03-architecture/03-behaviour-system.md) and [replication and sessions](../03-architecture/04-replication-and-sessions.md) own these rows.

## Where to read next

- [History and timeline](01-history-and-timeline.md) - how the platforms rose and split.
- [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) - the successor to this data tree.
- [Behaviour system](../03-architecture/03-behaviour-system.md) - the successor to LogiX and ProtoFlux.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md) - the three-channel design.
