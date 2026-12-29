---
title: "System overview"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# System overview

## The shape

Hearth is a **kernel** with **pluggable edges**. The kernel is a set of plain .NET libraries with no engine types in it. It owns the world model, the reactive core, the behaviour VM, replication, persistence, the chronicle, the permissions system and the agent gateway. Everything else attaches through an interface: the renderer through the presentation contract, physics and audio through runtime services, the cloud through platform interfaces, and agents through Threshold.

Resonite reached a similar shape in August 2025 after two years of staged work. Its engine now runs on .NET 11 in one process and talks to a Unity renderer over shared-memory queues built on the MIT-licensed Renderite libraries. The split removed the crash coupling ("a crash in Unity took FrooxEngine down with it") and made the renderer replaceable. Hearth starts there instead of arriving there.

## Layers

Hearth is built in five layers around a renderer. The table says what each layer owns and what it must never do. The picture after it shows the parts.

## What each layer owns

| Layer | Owns | Must never |
|---|---|---|
| Kernel | World model, evaluation order, behaviour execution, replication, persistence, chronicle, permissions, Threshold | Reference a renderer, a physics engine, a cloud vendor or a model provider |
| Runtime services | Physics stepping, audio mixing, input device handling, asset decoding, byte transport, shape evaluation, speech-to-text | Hold world state. Each is replaceable behind its interface. |
| Renderer | Drawing, GPU resource management, view presentation, raw input capture | Know what a component is. It receives render packets and returns input events. |
| Platform services | Accounts, stored records, assets, session discovery, model routing, moderation, billing | Be required for local play. LAN and offline modes run on the kernel alone. |
| Agents | Perception interpretation, goals, speech content, building proposals | Touch the world except through Threshold tools |
| Experience | Views, input mapping, editor ergonomics | Hold authoritative state. A client without a Keeper role is a viewer plus an input source. |

## The layers in one picture

```mermaid
flowchart LR
    subgraph L4["Experience"]
        VR["PC VR client"]
        DESK["Desktop client"]
        STUDIO["Studio desktop editor"]
        WEB["Web client later"]
    end
    subgraph L3["Agents"]
        SDK["Agent SDK Python, TypeScript, C#"]
        REF["Reference residents"]
        FORGE["Forge copilot"]
        EXT["External agents"]
    end
    subgraph L2["Platform services: official cloud or self-hosted"]
        ID["Identity and charters"]
        REC["Records and asset store"]
        SESS["Session brokerage"]
        COMMONS["Commons discovery"]
        GATEWAY["Inference gateway"]
        MOD["Moderation and audit"]
        CREDITS["Credits and metering"]
    end
    subgraph L1["Kernel: pure .NET, no engine types"]
        MODEL["Entity, schema, Prototype model"]
        REACTIVE["Reactive core"]
        VM["Ember VM"]
        REPL["Replication and sessions"]
        PERSIST["Persistence and migration"]
        CHRON["Chronicle"]
        THR["Threshold server"]
        PERM["Permissions and capabilities"]
        REFLEX["Reflex pack"]
    end
    subgraph L0["Runtime services behind kernel interfaces"]
        PHYS["Physics"]
        AUDIO["Audio"]
        XIN["XR and desktop input"]
        ASSET["Asset import"]
        NET["Transports"]
        GEOM["Geometry: Chisel"]
        STT["Speech to text: Murmur"]
        BRIDGE["Bridges: HTTP, OSC, MIDI"]
        EXTEN["Extensions: sandboxed modules"]
    end
    REN["Renderer process: Godot backend, Unity fallback"]

    VR --> REN
    DESK --> REN
    STUDIO --> REN
    L4 --> THR
    L3 --> THR
    THR --> REPL
    SDK --> GATEWAY
    FORGE --> GATEWAY
    L1 --> L0
    L1 --> L2
    REPL --> NET
    MODEL --> REN
```

## Five dependency rules

CI enforces these with architecture tests. A pull request that breaks one fails.

1. **Dependencies point inward.** The kernel imports nothing from a layer above it.
2. **Runtime services are adapters.** The kernel defines interfaces such as `IPhysicsWorld` and `IAudioMixer`. Implementations live in separate assemblies.
3. **The renderer speaks one protocol.** The presentation contract is versioned on its own. A renderer has no link to kernel types.
4. **One front door for change.** Every mutation, from a hand gesture in VR to an agent's tool call, passes through the same validation path: schema check, permission check, layer write, chronicle entry, replication queue. No path skips a step.
5. **Cloud is optional.** Identity, storage and discovery have in-memory and on-disk implementations used by tests, LAN sessions and offline mode.

## Processes

```mermaid
flowchart LR
    subgraph HOST["Host process: kernel"]
        K["Kernel"]
        T["Threshold server"]
    end
    R["Renderer process"]
    A1["In-host agent module"]
    A2["Sidecar agent on localhost"]
    A3["Remote agent"]
    F["Forge"]
    C["Cloud services"]

    K <-->|"presentation contract, shared memory"| R
    T --> A1
    T <-->|"IPC"| A2
    T <-->|"WebSocket or WebRTC"| A3
    A3 --> F
    K <-->|"HTTPS"| C
```

A **host** is any process that runs the kernel. Three forms cover every case.

- **Embedded.** The kernel runs inside the PC VR or desktop client. The player who starts a world is the Keeper.
- **Headless.** A kernel process with no renderer, containerised, for always-on worlds and resident agents.
- **Cloud.** The official headless fleet, with the same protocol.

Agents attach in three ways. An **in-host module** links the SDK and runs in the kernel process for the lowest latency. A **sidecar** runs on the same machine over IPC. A **remote agent** connects over the network like any resident. All three call the same tools under the same capability checks.

Two native engines sit at the edge of the kernel, and they run in different places for good reasons. **Chisel**, the modelling service, runs in-process, off the frame thread, because a shape evaluation takes milliseconds and must see the Prototype it belongs to. **Murmur**, the speech-to-text service, runs its model in a child process of the speaker's client, because a model can stall a GPU driver and that must never end a session. Both reach the world through the kernel's interfaces and through Threshold, never through a side channel of their own.

## Repository layout

```
hearth/
  kernel/            model, reactive, vm, replication, persistence, chronicle, threshold, permissions
  runtime/           physics, audio, input, assets, transport   (adapters)
  engine/            chisel and murmur: pinned upstream crates and C ABI shims in Rust
  presentation/      render packet protocol and shared-memory transport
  renderer.godot/    first renderer backend
  renderer.unity/    fallback backend, built only if the spike fails
  host/              headless host and container images
  clients/           pcvr, desktop
  studio/            desktop editor
  cloud/             identity, records, assets, discovery, gateway, moderation, billing
  sdks/              python, typescript, dotnet
  forge/             copilot and its tools
  residents/         reference agents
  specs/             protocol, schema and Kindling specifications
  corpus/            frozen content for compatibility tests
  tools/             linters, benchmark harnesses, migration tools
```

`specs/` is normative. Code reviews treat a spec change as the primary change and the implementation as its consequence.

## What runs where

| Concern | Where it runs | Why |
|---|---|---|
| Authority and validation | Keeper process | One place decides what is true in a session |
| Reflex behaviours | Every kernel process | Lip-sync and gaze must survive packet loss |
| Voice mixing | Client | Each listener mixes for its own position |
| Speech-to-text | The speaker's client, in a worker process | Consent at the source, and a model crash must not kill a session |
| Shape evaluation | The authoring client or the Keeper, off the frame thread | A shape must see its Prototype, and a slow evaluation must not stall frames |
| Speech-to-text, text-to-speech | Inference gateway or agent side | Model providers sit outside the trust boundary |
| Transcript moderation | Gateway, before text reaches an agent | Untrusted audio never reaches a model unmoderated |
| Physics | Keeper, with local prediction on the owning client | Simulation state is owned, never merged |

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) defines what the world is made of.
- [Behaviour system](03-behaviour-system.md) defines how it acts.
- [Replication and sessions](04-replication-and-sessions.md) defines how it stays in sync.
- [Runtime services and renderer contract](08-runtime-services-and-renderer-contract.md) defines the edges.
- Decision [0001: kernel first, renderer pluggable](../06-decisions/0001-kernel-first-renderer-pluggable.md) records why.
