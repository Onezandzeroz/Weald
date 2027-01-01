---
title: "Runtime services and the renderer contract"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Runtime services and the renderer contract

This document defines the edges of the Hearth kernel: what physics, audio, input, assets and transport plug into, and how the renderer is kept at arm's length. It names the kernel interfaces, the starting library behind each edge, the render packet layout, the process model, the native engines built in Rust, the Godot and Unity plans, and the month-one spike that decides the first renderer backend. Read it when you need to know where a subsystem lives and what it is allowed to assume.

## The five edges

The kernel owns the world model, evaluation, replication, persistence, the chronicle and permissions. [The system overview](01-system-overview.md) sets the rule: the kernel imports nothing from an implementation, and every runtime service is an adapter in its own assembly. CI fails any commit that breaks that rule. Two newer services follow the same rule and appear at the end of the sketch: geometry through `IGeometryEngine`, and speech-to-text through `ISpeechToText` in the audio subsystem.

```csharp
// kernel/src/Interfaces. Implementations live under runtime/, one assembly each.
public interface IPhysicsWorld {
    // Guarantees: fixed-step simulation the Keeper drives, replayable from the chronicle. Never assumes a renderer or a display exists.
    void Step(TimeSpan fixedDelta);
    IPhysicsBody AddBody(IPhysicsShape shape, in BodyProperties props);
    bool Raycast(in Ray ray, out RaycastHit hit);
}

public interface IAudioMixer {
    // Guarantees: spatial mixing per listener, consent flags carried on every source. Never assumes an output device or a voice codec.
    IAudioSource AddSource(IAudioStream stream, in SpatialProperties spatial);
    void MixFor(IListener listener, Span<float> output, int sampleRate);
}

public interface IInputSource {
    // Guarantees: timestamped events normalised to the kernel pose model. Never assumes which devices exist or that a headset is attached.
    event Action<InputEvent> OnEvent;
    DeviceSet DescribeDevices();
}

public interface IAssetImporter {
    // Guarantees: content-addressed output, bounded decode time and memory, hostile input treated as hostile. Never assumes the bytes came from a friend.
    ImportResult Import(ReadOnlySpan<byte> bytes, AssetFormat hint);
}

public interface ITransport {
    // Guarantees: per-channel ordering, encryption and replay protection. Never assumes a network exists, since a loopback transport serves local sessions.
    ValueTask BindAsync(Endpoint endpoint, CancellationToken ct);
    void Send(ChannelClass channel, ReadOnlySpan<byte> payload);
    event Action<Packet> OnPayload;
}

public interface IGeometryEngine {
    // Guarantees: one session per evaluation, bounded by the shape budget, never on the frame thread. Results arrive as events.
    ShapeResult Evaluate(ShapeScript script, IReadOnlyDictionary<string, double> parameters, ShapeBudget budget);
    PreviewImage Render(MeshAsset mesh, PreviewView view, int sizePixels);
    byte[] Export(MeshAsset mesh, MeshFormat format);
    LanguageExcerpt Spec(string topic);
}

public interface ISpeechToText {
    // Guarantees: the model runs in a child worker process on the speaker's client, and audio never leaves the device unless a separate consent sends it.
    void StartSession(SessionOptions options);
    void Feed(ReadOnlySpan<float> samples, int sampleRate);
    event Action<string> OnPartial;
    event Action<string> OnFinal;
}
```

## Physics

| | BepuPhysics v2 | Jolt via JoltPhysicsSharp |
|---|---|---|
| Language and linkage | Pure C#, no native binary | C++ core with a P/Invoke binding |
| Version | Stable 2.4.0, 2.5 betas as of September 2025 | v2.30, targets .NET 10 and 11 |
| Licence | Apache-2.0 | MIT |
| Deployment | NativeAOT friendly | Ships native libraries per platform |
| Record in this field | Resonite runs a bepuphysics2 fork as its physics | Built into Godot since 4.4 |

([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]; [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified])

**Hearth design: start with BepuPhysics v2 behind IPhysicsWorld.** It has no native dependency, which keeps the headless host and the container images simple, and it carries a production record in exactly this use case. Jolt stays a replaceable option behind the same interface, which matters because a Godot backend already embeds Jolt and its collider tooling.

**Determinism.** The Keeper alone steps authoritative physics. Other clients predict locally and reconcile against Keeper state. Replay from the chronicle needs identical floating-point results, so a session records the physics engine name and version, and the replay tools run that exact build. Bit-identical replay across different CPUs is not assumed: a replay on other hardware compares states with a declared tolerance and reports drift instead of hiding it [Hearth design].

## Interaction

Interaction is a set of native components, schema-declared like everything else: `grabbable` with hold poses per hand, `grabber`, `snapper`, `hinge`, `lever`, `socket`, two-handed holds solved as one constraint per frame, and IK for hands and feet driven from pose targets. Schemas carry affordances such as `grasp` and `open`, so tools and agents know what a thing accepts without reading its internals ([entity model](02-entity-schema-and-prototypes.md)).

**Spawn, movement and the smaller interactions.** A world declares a spawn set: points, areas and weighted arcs, each with a floor check and a distance check from other residents, and a fall-back to the origin. Resonite ships the same three spawner kinds ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). A character controller carries walking, climbing, seats and vehicles: a seat parents the body to its frame, and a vehicle is a seat on a moving body whose driver inputs arrive through the pose set. A consumable is used near the mouth in stages. Self-scaling changes the body's scale and resets to the avatar's declared default. All four are native components, so Kindling and Threshold reach them like any other [Hearth design]. They land in Phases 2 and 3.

Every grab follows one path. A hand closing in VR and an agent calling `grab(entity)` both produce an intent on the intent channel: reliable, processed in arrival order, simulated and decided by the Keeper. The owning client predicts locally so the object sticks to the hand. Grabbing transfers the ownership lease and releasing ends it, with both events in the chronicle ([replication](04-replication-and-sessions.md)).

## Audio

The audio graph is kernel data. Sources, effects and buses are components in the world tree, evaluated by the reactive core, so a builder wires audio the same way they wire a door. Mixing is per listener and runs on each client: a hundred listeners cost a hundred cheap mixes and no server audio.

Voice rides the stream channel as Opus. Two encoders are in reach: Concentus, pure C# off an early libopus, and OpusSharp, a wrapper over native libopus ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]). Phase 0 benchmarks both and picks one; the IAudioMixer contract does not change either way [Hearth design]. Steam Audio has no official .NET SDK and ships an embeddable C API, so it plugs in later through a thin P/Invoke wrapper, the route Unity's own integration takes ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]).

Resonite set the precedent for audio inside the engine: its team moved particles, then the Awwdio audio system, then split the process, staging the hardest subsystem moves first ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]).

## Asset import

The importer turns hostile bytes into content-addressed entries in the asset store. Decoding runs on background threads with per-file time and memory bounds, so a crafted file costs a failed import, never a dead session.

| Stage | Starting library | Status |
|---|---|---|
| Mesh and scene import | SharpAssimp 6.0.5, the maintained AssimpNet fork, May 2025 | [Verified] |
| glTF and VRM | SharpGLTF, the standard C# glTF library | [Secondary] |
| Mesh compression | meshoptimizer | .NET bindings to be written |
| Compressed textures | KTX2 and Basis Universal | .NET bindings to be written |
| Raster images | ImageSharp | Six Labors Split License, [Verified] |

The meshoptimizer and KTX2/Basis Universal bindings were not verified in research, and the plan budgets small P/Invoke wrappers for them ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)). ImageSharp is free for open-source use and for closed-source businesses under $1M gross revenue, with paid tiers from $799 to $4,999 a year ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]).

## Transports

| Traffic | Choice | Notes |
|---|---|---|
| Realtime session traffic | LiteNetLib 1.3.5, released 16 December 2025 | Reliability layers, fragmentation, NAT hole punching. Resonite ships a LiteNetLib fork with punch-through and relay [Verified] |
| Agents, Studio and tools | QUIC or WebSocket over TLS | Traversal friendly, rate limitable |
| Voice and agent audio | WebRTC data channels with an SFU | SIPSorcery is the pure managed C# stack. LiveKit ships a server .NET SDK, v1.2.8, and a Unity client SDK, with no general plain-C# client SDK [Verified] |

([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified])

Peer sessions punch through NAT with LiteNetLib and fall back to relays. Relays are official nodes plus self-hosted community nodes, so a peer session works without port forwarding.

## The presentation contract

Prior art first. After the Splittening, FrooxEngine talks to its Unity renderer through shared-memory queues built on the MIT-licensed Renderite libraries. The renderer "knows nothing about worlds or components", and input returns at the start of each frame ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). Hearth adopts the shape and specifies its own contract [Hearth design].

A render packet describes one frame. It carries a draw list with entity IDs, transforms and materials by content hash; lights; skeleton poses for animated bodies; UI textures, the rasters that panels produce; and particle state. It never carries components, schemas or logic. Asset transfer is a separate flow: the renderer asks for blobs by hash, uploads them to the GPU and caches by hash, so the tenth instance of a mug costs nothing to upload. Input events return as batches with device, control and timestamp. Frame synchronisation is pull-based: the kernel keeps writing the newest packet at tick rate and the renderer reads whatever is newest when it draws. If the kernel overruns, the renderer keeps drawing the last state it has, the behaviour Resonite shows under load ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]).

The layout below is a working sketch for `specs/presentation` [Hearth design].

```
// Presentation contract v1. Little-endian. One packet per frame per view.
packet RenderPacket {
  version        u16     contract version, agreed when the renderer starts
  frame          u64     monotonic frame number
  tick           u64     simulation tick this frame renders
  viewCount      u8      1 desktop, 2 stereo
  flags          u16     fullReload, posesOnly, relight
  drawCount      u32
  lightCount     u16
  poseCount      u16
  uiCount        u16
  particleCount  u16
  // then the arrays, each sized by its count above
}
draw {
  entityId       u128
  meshHash       u128    content address in the asset store
  materialHash   u128
  transform      f32x12  row-major 4x3
  flags          u8      castsShadow, transparent, uiLayer
}
light {
  entityId       u128
  kind           u8      directional, point, spot
  position       f32x3
  direction      f32x3
  color          f32x3
  range          f32
  angle          f32
}
pose {
  entityId       u128
  boneId         u32     bone names arrive with the mesh
  localRotation  f32x4
  localPosition  f32x3
}
uiTexture {
  panelId        u128
  textureHash    u128    the panel raster the renderer samples
  rect           f32x4
}
particleState {
  systemId       u128
  stateHash      u128    emitter parameters the renderer reproduces
  position       f32x3
}

packet InputBatch {
  frame          u64
  eventCount     u32
  events[] {
    device       u8      headset, leftHand, rightHand, desktop
    control      u16     kernel-normalised control code
    kind         u8      connected, pose, button, axis, text
    timestamp    u64
    payload      varies  pose is position and rotation, button is a state bit
  }
}
```

The contract is versioned on its own. The header version is checked when a renderer attaches, additive fields are minor, a removed field is major. A Godot renderer and a Unity renderer implement the same version, and neither links kernel types.

**As built, 2027-01-01 (Phase 1, slice 2).** A pose is a 48-byte struct, `BonePose`, and `PoseFrame` writes and reads a poses-only packet into buffers the caller keeps, so a frame of poses allocates nothing once they are sized; the first spike ran the old path, a record per draw and per pose on both sides, at 860 KB and about 400 gen0 collections per 4,000 frames at 50 avatars, and the new path collects nothing in a headless run of 340 measured frames. **The frame budget rule** has its first form: `FrameBudget` prices a render packet with the spike's numbers on one machine, the fixed cost of presenting a frame at a reference pixel count, a triangle in a pass, a draw on the kernel's side and a pose on the renderer's, and holds the total to three quarters of the frame. A mesh whose cost is not known is named, never guessed; a world folder records its meshes' triangles in `meshes.json`, as an importer will, and `hearth lint <world>` prints the ledger. The model prices the recorded 50-avatar frame within five percent. It does not yet price lights, particles, transparency or the engine's own skeleton update, which the timeline shows at about 3.6 ms for 2,750 poses; those are the rule's next terms, each with a measurement behind it.

**As built, 2027-01-01 (Phase 1, slice 3).** A still scene's packet stands. `ScenePackets` hands a world's packets out a frame at a time, as a renderer pulls them: the scene, its draws and its lights, is built once for each viewer and kept while the world's revision stands. A revision goes up with every change to the world, drafts included, so two packets at one revision carry the same scene by construction. On this machine a packet from a still scene of 2,003 draws costs 15 ns, against 2.16 ms to build the scene each time. Poses, panels and particles are not the scene's and come fresh each frame. `hearth host run <world> --pull` pulls a packet a tick and prints how many built the scene and how many kept it.

## Native engines in Rust

Two services embed engines written in Rust, and both follow the same pattern [Hearth design]. Upstream crates are vendored or pinned at exact versions. A thin C ABI owned by Hearth sits over them, and a .NET adapter implements the kernel interface, so the kernel never sees a Rust type. CI builds per-platform binaries with SHA-256 checksums, and Hearth builds from source only, never from a downloaded artefact. [Chisel](10-modelling-with-chisel.md) vendors Sculta at a pinned commit behind `chisel-abi`. [Murmur](11-speech-input-with-murmur.md) pins the Handy engine crates behind its worker protocol.

Where they run is the difference. Chisel runs in-process: one session per evaluation, off the frame thread, with the WebAssembly build as the isolation fallback for contexts that want a second boundary. Murmur runs as a child worker process that owns the model, because a GPU driver fault must not take the session down: a crash falls back to a CPU-only restart, and an idle worker unloads its model and returns the memory.

| Call | Where it runs | Isolation |
|---|---|---|
| Shape evaluation | The authoring client, or the Keeper for a headless world | In-process, off the frame thread, one session per evaluation, WebAssembly fallback |
| Speech-to-text | The speaker's client | A child worker process that owns the model, CPU-only restart after a crash |

The planning machine has no Rust toolchain today, so CI builds both artefacts.

## Process model

Start embedded. Kernel and renderer backend run in one process over in-memory queues, which keeps the edit-run loop fast and makes the month-one spike cheap. Split when profiling shows the backend costing kernel frames, or when crash isolation matters more than latency. The caution is on record: Resonite's Splittening took months of work for an experienced team ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]). Hearth keeps the contract transport-agnostic from day one, so the split becomes a swap of queues, then pays for it only when it must. Once split, a renderer crash is a renderer restart and the session survives, which is the charter's promise that a renderer crash never ends a session.

## The Godot backend

Godot 4 is the first backend, and the plan follows the platform's own XR guidance.

- **OpenXR on PC.** Windows through SteamVR, Linux through Monado, which ships a SteamVR plugin, with WiVRn and XRizer as common paths ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Secondary]).
- **The Mobile renderer with multiview.** It gives single-pass stereo over Vulkan and is the renderer Godot's XR guidance points to. Forward+ lacks multiview ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Secondary]).
- **C# on CoreCLR.** Godot desktop C# runs on modern CoreCLR, the same runtime family as the kernel ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]).
- **The OpenXR Vendors plugin later.** This GDExtension plugin, covering Meta, Pico and Android XR runtimes, is the later path toward standalone headsets. NativeAOT on Android is still unsupported, so standalone waits for .NET there or streams from a host ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]).

Meshes from Chisel arrive as glTF assets like any import, so the renderer needs nothing new for generated shapes.

Two parity items hang on this backend. A Linux client follows the renderer, because the Godot backend already runs on Linux through Monado, so Linux is a Phase 4 item that depends on the backend passing its spike. MIDI arrives as an input source behind `IInputSource`, in Phase 4, defined with the other bridges in [Values, bridges and extensions](12-values-bridges-and-extensions.md). Resonite ships a Linux build that its own wiki calls "not yet feature-complete" ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Known gaps: no C# web export in stable Godot, issue 70796, with a prototype demonstrated and a realistic landing around 4.7 ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]); and the Forward+ multiview gap above. Both sit outside the first release, which targets PC VR and desktop only.

## The Unity fallback

If the spike fails, Unity becomes the renderer and Hearth runs the Resonite shape. What carries over: the kernel, every runtime service, the presentation contract, records, assets, Threshold and the SDKs. Nothing above the contract changes. What does not: the Godot scene adapter, Godot-specific renderer settings, any optimisation written against Godot. The standing costs are the licence, about $2,200 per Pro seat a year, and the dependency Resonite spent 2025 escaping ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]). The contract keeps Unity to one job: draw packets, return input.

## The month-one spike

One scene settles it. Fifty animated avatars with blended locomotion, driven by a live kernel through the contract, rendered by Godot on SteamVR and on Monado, against a Unity build of the same scene fed the same data ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)). The reference hardware is a PC with a current mid-range GPU driving a PC VR headset; the spike in Phase 0 fixes the exact parts list before measurements begin ([MVP definition](../05-product/01-mvp-definition.md)). Measurements: frame time p99 and mean, kernel cost to build and serialise one packet, backend GPU time, input-to-frame latency.

The pass rule comes from [decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md): Godot stays the first backend if it holds 90 Hz at the target avatar count with frame time p99 under 11 ms, or lands within 30 percent of the Unity build of the same scene. Otherwise Unity becomes the backend and Godot work stops at the protocol boundary.

The spike is not only renderers. Two native-engine measurements ride along: bind the Chisel C ABI from .NET and measure evaluation latency and memory ([Native modelling: Chisel](10-modelling-with-chisel.md)), and run the Murmur worker and measure final-text latency on a CPU-only machine ([Native speech input: Murmur](11-speech-input-with-murmur.md)).

## What headless and Studio use

Headless uses none of it. A headless host runs the kernel with no renderer attached, the way Resonite's headless skips the renderer entirely ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). Studio takes a 2D view of the same packets: the editor is a renderer backend that draws render packets into a desktop viewport and overlays selection and gizmos. Same contract, same asset cache, one code path that draws a world, which keeps the editor honest about what a player sees.

## The shape in one picture

```mermaid
flowchart TB
    subgraph KP["Kernel process"]
        M["World model, reactive core, Ember VM"]
        I["Runtime service interfaces"]
        P["Presentation contract"]
    end
    subgraph RS["Runtime services: replaceable adapters"]
        PH["Physics: BepuPhysics v2, Jolt optional"]
        AU["Audio: graph mixer, Opus voice"]
        INP["Input: OpenXR and desktop devices"]
        AS["Assets: Assimp, glTF, KTX2, ImageSharp"]
        TR["Transport: LiteNetLib, QUIC, WebRTC"]
        GE["Geometry: Chisel, off the frame thread"]
        SP["Speech to text: Murmur worker process"]
    end
    G["Godot backend: first"]
    U["Unity backend: fallback"]
    H["Headless host: no renderer"]
    ST["Studio: 2D view of the same packets"]

    M --> I
    I --> RS
    M --> P
    P -->|"render packets out, input events back"| G
    P --> U
    P --> ST
    H -.->|"no renderer attached"| M
```

## Where to read next

- [System overview](01-system-overview.md) - the layers, the process forms and the five dependency rules.
- [Replication and sessions](04-replication-and-sessions.md) - the three channels these transports carry.
- [Persistence, records and assets](05-persistence-records-and-assets.md) - the content addressing behind the importer.
- [Decision 0001: kernel first, renderer pluggable](../06-decisions/0001-kernel-first-renderer-pluggable.md) - the spike rule and the renderer decision.
