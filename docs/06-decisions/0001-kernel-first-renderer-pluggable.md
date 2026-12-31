---
title: "ADR 0001: Kernel first, renderer pluggable"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0001: Kernel first, renderer pluggable

**Status.** Proposed. Confirmed at gate G1 after the month-one renderer spike. The spike has been run
and its numbers are in the [results](../05-product/09-renderer-spike-results.md); the gate's decision is
still to be made against them.

## Context

FrooxEngine ran inside Unity for its first seven years, on Unity's Mono runtime, with a set of connector classes copying every change from the engine's scene into Unity objects. The Resonite wiki describes the cost plainly: "a crash in Unity took FrooxEngine down with it, and Mono made the engine slower." In August 2025 Resonite moved the engine into its own process on modern .NET and left Unity as a renderer that talks over shared-memory queues. The wiki page on FrooxEngine now lists .NET 11 and a Unity renderer in a separate process. The team has also published Renderite.Candidates, a public effort to choose a non-Unity renderer.

The engine research ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) scored five foundations for Hearth:

| Option | VR readiness | Renderer control | Headless fit | Licence risk | Path to Quest and web | Time to first playable | Total of 35 |
|---|---|---|---|---|---|---|---|
| Unity monolith | 5 | 2 | 2 | 2 | 5 | 4 | 25 |
| .NET kernel plus Unity renderer | 5 | 3 | 4 | 3 | 4 | 3 | 26 |
| .NET kernel plus Godot renderer | 4 | 4 | 5 | 5 | 3 | 3 | 27 |
| Stride or Evergine | 2 | 3 | 3 | 4 | 2 | 2 | 18 |
| Fully custom renderer | 2 | 5 | 5 | 5 | 2 | 1 | 21 |

Hearth's first audience is AI residents and their developers. Almost everything that defines the platform lives in the kernel. The renderer is the most replaceable part.

## Decision

1. **The kernel is a set of plain .NET libraries with no engine types.** It owns the entity model, the reactive core, the Ember VM, replication, persistence, the chronicle, Threshold and permissions. It runs in a client, in a headless host and in Studio. Every feature has a headless test.
2. **The renderer speaks one protocol**, the presentation contract, versioned on its own. A renderer receives render packets and returns input events.
3. **Godot 4 is the first renderer backend.** Unity is the fallback.
4. **The choice is confirmed by a spike in month one**, not by argument. One scene, 50 animated avatars, on SteamVR and on Monado, against a Unity build of the same scene.
5. **Physics, audio, input, asset import and transport are adapters** behind kernel interfaces. The kernel never names a physics engine or a transport library.

**Pass rule for the spike.** Godot stays the first backend if it holds 90 Hz at the target avatar count with frame time p99 under 11 ms, or within 30% of the Unity result. Otherwise Unity becomes the backend, and the Godot work stops at the protocol boundary.

## Consequences

- A renderer crash can no longer end a session, because the kernel is a separate process.
- Kernel work proceeds without a headset, which suits a small team and an AI-first audience.
- Unity's licensing risk disappears from the default path. Godot is MIT. The runtime fee episode of 2023 and its reversal in 2024 [Verified] are the reason this matters.
- .NET does not yet run natively on Android through NativeAOT [Verified], and Godot's web export does not support C# in stable builds [Verified]. Standalone headsets and web clients wait for Phase 4 or for a streaming design.
- The kernel is a multi-year build regardless of renderer. No library provides a replicated, editable world model.
- Two runtimes may coexist in one process during early iteration. Process separation comes when profiling or crash isolation demands it. Resonite's split took an experienced team months [Verified].
- Native engines follow the same rule. Chisel and Murmur sit behind two more kernel interfaces, `IGeometryEngine` and `ISpeechToText`, and their Rust code stays outside the kernel, reached through a C ABI. The renderer needs nothing new, because a checked mesh arrives as an ordinary glTF asset. Records [0007](0007-native-modelling-on-sculta.md) and [0008](0008-native-speech-input-on-handy-engine.md) hold the detail.

## Alternatives considered

- **Unity monolith.** Fastest to a good-looking demo. It recreates the dependency Resonite spent 2025 escaping, on a closed engine with a history of licence surprises.
- **Unity as renderer, as Resonite does.** A sound runner-up. It keeps a per-seat cost and the licence question open. It becomes the fallback if the spike fails.
- **Stride or Evergine.** Stride has no native OpenXR support [Verified]. Evergine has OpenXR and a thin ecosystem [Verified].
- **Fully custom renderer on Silk.NET.** Maximum control, years of rendering work, and a one-person talent pool. Renderide, a community wgpu renderer for Resonite, shows the path exists and that it is early.
- **Veldrid as an abstraction layer.** Dormant since about March 2024 [Secondary]. Not chosen.

## References

- [System overview](../03-architecture/01-system-overview.md)
- [Runtime services and renderer contract](../03-architecture/08-runtime-services-and-renderer-contract.md)
- [Engine foundation options](../07-appendix/research-reports/04-engine-foundation-options.md)
- [Primary-source extracts](../07-appendix/research-reports/07-primary-source-extracts.md), sections on FrooxEngine and the performance updates
