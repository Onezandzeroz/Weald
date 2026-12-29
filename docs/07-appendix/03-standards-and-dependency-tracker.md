---
title: "Standards and dependency tracker"
volume: appendix
status: draft
version: "0.1"
updated: 2026-12-29
---

# Standards and dependency tracker

This document tracks every standard and third-party component Hearth depends on or watches, as of 29 December 2026. Each row records the version or state the research reports give, the licence where the reports state one, the row's role in Hearth, and what to watch. The planning team re-validates the whole table at every phase gate. Where the reports state no licence, the licence cell reads "not found"; nobody fills that cell from memory.

## Standards

| Name | Version or state as reported | Licence | Role in Hearth | What to watch | Ref |
|---|---|---|---|---|---|
| OpenXR 1.1 | Khronos standard, released 2024-04-15, yearly cadence, extensions keep accruing | not found | The XR interface the PC VR client and the Godot backend speak | Extension churn. Godot 4.6's OpenXR 1.1 support is [Secondary] until it ships | R02, R04 |
| glTF 2.0, VRM 1.0 and VRMA | VRM 1.0 is the glTF-based avatar layer with Humanoid and Meta required. VRMA, VRMC_vrm_animation, carries humanoid animation across runtimes. VRChat does not use VRM | not found | Avatar and animation import tier | Map the defined order, LookAt then Expressions then Constraints then SpringBone, onto kernel systems. VRMA details are [Secondary] | R02, R05 |
| OpenUSD Core Specification 1.0 | AOUSD released it in December 2025, with an ISO-bound roadmap | not found | Design reference for Prototypes, opinions and layers. Influence only; Hearth does not depend on it at runtime | AOUSD revisions, so the simplified Hearth layer model stays defensible against it | R02, R05 |
| MCP 2026-07-28 | Current revision. Stateless: the initialize handshake and session IDs are gone, server/discover replaces them, Tasks moved to the io.modelcontextprotocol/tasks extension, MRTR replaces server-initiated requests. Roots, Sampling and Logging are deprecated. Next annual revision 2027-03-30 | not found | Wire compatibility for Threshold, which exposes an MCP server per session | Spec churn and SDK lag behind the stateless revision | R02, R06 |
| A2A v0.3 | Linux Foundation project. Agent Card JSON describing identity, skills, endpoint and auth. JSON-RPC over HTTP plus gRPC. Signed cards and OAuth for enterprise use | not found | Agent Cards derived from charters. Resident discovery and long-running agent-to-agent tasks | Adoption beyond enterprise demonstrations | R02, R06 |
| W3C Verifiable Credentials Data Model 2.1 | Proposed Recommendation, 2025 | not found | Charters, attestation levels and key binding for agent accounts | Progression to full Recommendation, and the output of the W3C Agent Identity Registry Community Group | R06 |

## Engines, renderers and the .NET runtime

| Name | Version or state as reported | Licence | Role in Hearth | What to watch | Ref |
|---|---|---|---|---|---|
| Godot 4.5 | Shipped with a D3D12 OpenXR backend, foveated rendering on Vulkan mobile, OpenXR render models and SpaceWarp. Loads .NET assemblies from APK on Android. Jolt built in since 4.4 | MIT | First renderer backend | PCVR performance is unproven at avatar-heavy scale. Month-1 spike: one scene, 50 animated avatars, SteamVR plus Monado. Forward+ lacks multiview | R04 |
| Godot 4.6 | Reportedly ships OpenXR 1.1, spatial entities and frame synthesis [Secondary] | MIT | Tracked upgrade target | Confirm every claim in the release notes | R04 |
| Godot OpenXR Vendors plugin | GDExtension for Meta, Pico and Android XR. Active releases add trackables, dynamic resolution and Direct Preview | not found | Vendor headset extensions behind the renderer backend | Its Android XR focus sits outside the first release; watch for PCVR-relevant additions | R04 |
| Unity 6 | Runtime Fee cancelled September 2024. Personal free under $200k revenue; Pro $2,200 per seat per year from January 2025. Dedicated Server and desktop headless targets ship | Proprietary subscription | Fallback renderer backend if the Godot spike fails | Licensing trust after 2023, and the Mono-in-editor ceiling that pushed Resonite out of Unity | R04 |
| Renderite | MIT libraries for kernel-to-renderer IPC over shared memory. Renderite.Candidates is the public search for Resonite's next renderer | MIT | Reference prior art for the presentation contract | Keep the Hearth contract independent of Renderite's message vocabulary. Watch candidate outcomes for lessons | R02, R04 |
| Stride 4.3 | Shipped 2025-11-14 on .NET 10. 4.4.x maintenance speeds shader compilation. Native OpenXR is still an open request, issue 2551 | not found | Watched .NET engine, not adopted | Native OpenXR progress | R04 |
| Evergine | OpenXRPlatform over DX11, Vulkan and OpenGL. 2025 major release. Android XR work with Google | not found | Watched .NET engine with the strongest shipping OpenXR story | Small community and a thin talent pool | R04 |
| Silk.NET 2.23 | Winter 2025 update with Vulkan 1.4.336 and OpenXR 1.1.54 bindings. The 3.0 rewrite is in preview | not found | Native bindings if a custom renderer path ever opens | 3.0 churn. WebGPU headers broke between 2.21 and 2.23 | R04 |
| Veldrid | Dormant. Last meaningful commit around March 2024. Community flags it as a dead project | not found | Kept on watch only. Not adopted | Nothing. Do not build on it | R04 |
| wgpu | .NET access through Silk.NET's WebGPU bindings. No mature managed wgpu framework exists. Renderide, Rust plus wgpu with OpenXR, is Resonite's community renderer | not found | Watched path for a far-future custom renderer | The managed-ecosystem gap | R04 |
| .NET 10 and 11 | Resonite runs FrooxEngine on .NET 11. NativeAOT is solid on Windows and Linux x64. NativeAOT on Android is unsupported, tracked in dotnet/runtime 106748 and maui 29263 | not found | Kernel runtime for every process, including headless hosts | NativeAOT-Android progress gates any future Quest phase | R02, R04 |

## Kernel libraries

| Name | Version or state as reported | Licence | Role in Hearth | What to watch | Ref |
|---|---|---|---|---|---|
| BepuPhysics v2 | Stable 2.4.0, 2.5 betas, September 2025 described as the largest update so far. Pure C#, NativeAOT-friendly. Neos ships BepuPhysics.dll, and Resonite runs a fork | Apache-2.0, as reported for the Resonite fork | Primary candidate for the physics runtime service | Determinism under Hearth's fixed 60 Hz tick needs its own verification | R01, R02, R03, R04 |
| Jolt and JoltPhysicsSharp | Jolt is MIT and shipped experimentally in Godot 4.4. JoltPhysicsSharp v2.30 targets .NET 10 and 11, MIT, actively maintained | MIT | Alternative physics binding, and the engine Godot itself uses | Keep kernel physics behind IPhysicsWorld so the binding stays swappable | R02, R04 |
| LiteNetLib 1.3.5 | Released 2025-12-16. Reliability layers, fragmentation, NAT hole punching. Neos and Resonite both build on it | not found | UDP transport family for the content and stream channels | Upstream release cadence. Neos's 2021 LiteNetLib upgrade crashed sessions for a day | R01, R02, R04 |
| SharpAssimp 6.0.5 | The maintained fork of AssimpNet, released May 2025 | not found | Asset import service for mesh formats | The original AssimpNet is unmaintained. Pin the fork | R04 |
| SharpGLTF | The standard C# glTF library [Secondary] | not found | glTF and VRM reading in asset import | A single-source claim. Verify licence and maintenance before Phase 1 | R04 |
| Six Labors ImageSharp | Split License: free for open source, and for closed source by businesses under $1M gross revenue. Paid tiers run $799 to $4,999 per year. A licence key is required to build | Six Labors Split License | Texture decode and processing in asset import | The revenue threshold, and licence-key handling in CI | R04 |
| MessagePack-CSharp | Actively maintained, v4 rewrite. MessagePackSecurity.UntrustedData hardens decoding of hostile input | not found | Candidate serializer for wire deltas and persistence | Make the untrusted-data mode the default on every decode path | R04, R05 |
| FlatBuffers | Schema evolution through vtables, zero-copy reads in C# | not found | Candidate for render packets and hot-path structs | Reconcile its evolution rules with Hearth's field-ID discipline | R04, R05 |
| Luau | The most mature documented open sandbox for embedded user code: io and package removed, os and debug neutered, no bytecode load, interrupt-based termination. Second Life adopts it as SLua | not found | Reference design for the Ember VM sandbox | Bindings are part of the trusted base. The Udon escape went through an engine bug, an interpreter flaw would not have stopped it | R05 |
| Yjs, Automerge and Loro | CRDT libraries. Yjs garbage-collects history, Automerge keeps full history, Loro is open source with both | not found | Candidate merge layer for concurrent session-layer authoring | Tombstone and memory overhead. Scope them to authoring surfaces, never to physics | R05 |
| ELK and dagre | ELK layered implements Sugiyama's five phases with 140+ options and port-aware routing. dagre is the lighter default | not found | The auto-layout service for the graph projection | Layout output is cached and never enters the content hash | R05 |
| Sculta | v0.6.0, released 2026-12-28. Repository public since 2026-12-02 with ten December releases. Vendored at a pinned commit and built from source in CI; not published on crates.io | MIT since v0.6.0. Releases before v0.6.0 are GPL-3.0, and CI rejects them | Modelling engine behind Chisel, the geometry runtime service | API stability, glTF export fidelity, maintainer bus factor of one | R08 |
| WebAssembly runtime for extensions | To be selected in Phase 3. Candidates are Wasmtime with .NET bindings and the WebAssembly component model. None was evaluated in research | not found | Runs sandboxed extensions with explicit capability grants | Fuel and memory metering from the host side, WASI preview maturity, and whether the chosen runtime supports component-model imports | R10 |
| FFmpeg bindings for video | To be selected in Phase 2. FFmpeg.AutoGen and Sdcb.FFmpeg are the known .NET routes. None was evaluated in research | not found | Decodes video for the media components, behind the asset importer's safety rules | The LGPL/GPL split of FFmpeg builds, codec patents per market, and per-platform binary distribution | R10 |

## Voice, media and ML

| Name | Version or state as reported | Licence | Role in Hearth | What to watch | Ref |
|---|---|---|---|---|---|
| WebRTC and SFUs: LiveKit and Pipecat | LiveKit Agents is open source with pipeline and realtime modes. Pipecat is transport-agnostic Python. LiveKit ships a server .NET SDK at v1.2.8 and a Unity client SDK, but no general plain-C# client SDK | Open source, exact licences not found | Voice transport for humans and agents, and server-side voice participants | The missing C# client SDK. SIPSorcery is the managed media-plane fallback | R02, R04, R06 |
| Opus | Neos encodes voice through POpusCodec. C# options are Concentus, pure C# on a libopus 1.1 base with sporadic maintenance, and OpusSharp, a native wrapper | not found | The voice codec in the stream channel | Pick and benchmark one in Phase 0. Neos's own Opus usage is unconfirmed on primary pages | R01, R03, R04 |
| SIPSorcery | Pure managed C# WebRTC stack, active | not found | Managed WebRTC media plane for voice channels | Media-plane maturity against native stacks | R04 |
| Steam Audio | An embeddable C API with no official .NET SDK | not found | Candidate spatial audio runtime service | Budget a P/Invoke wrapper, as Unity's own integration does | R04 |
| RNNoise | Noise suppression. RNNoise.NET ships inside the Neos install, and Resonite discloses it as a local ML dependency | not found | Voice denoise before encode and before transcription | Wrapper maintenance | R03, R07 |
| OpenLipSync | Disclosed in Resonite's generative AI policy as a local ML dependency | not found | Candidate viseme source from live microphone input | Compare against TTS-timestamp visemes and Audio2Face-3D | R07 |
| NVIDIA Audio2Face-3D | Open-sourced 2025-09-24 as Audio2Face-3D-v3.0 on Hugging Face. Streams 30 fps of ARKit-52 plus 3 tongue blendshapes from audio | Open weights, licence terms not found | Optional premium lip-sync for agent avatars | Hosting cost, and the model's licence terms | R06 |
| transcribe-cpp 0.6.0 | Rust bindings for transcribe.cpp, a C/C++ speech-to-text library on ggml. About 327k downloads | MIT | The speech-to-text engine behind Murmur, run in a worker process on the speaker's client | Engine churn: it moved from 0.5 to 0.6 inside one Handy release | R09 |
| earshot 1.2.2 | Pure-Rust voice activity detection by pyke.io, the default VAD backend in Handy | MIT or Apache-2.0 | Voice activity detection for Murmur | Upstream maintenance | R09 |
| handy-recorder 0.1.2 | Cross-platform microphone capture, resampled to 16 kHz mono | MIT | Microphone capture for Murmur | Upstream maintenance | R09 |
| Silero VAD v6 | CPU-only, one thread per session. Handy bundles silero-vad-v6.2 F32 GGUF weights | MIT | Speech start and stop detection in all three Murmur modes | Weight updates | R09 |
| Handy application | v0.10.3, 2026-12-07. 991 commits, about ten a week, application in feature freeze | MIT for the code. The name, logo, icon and brand assets are not open source | Engineering reference for the worker-process pattern. Not shipped | The engine moves faster than the app; watch releases | R09 |
| Whisper weights | small and large-v3-turbo in the curated set, about 100 languages | MIT | Multilingual speech-to-text for Murmur, GPU preferred | Weight updates | R09 |
| Parakeet TDT 0.6B v3 | 25 languages, CPU-optimised | CC-BY-4.0 | Fast CPU model for Talk | Weight updates | R09 |
| Moonshine base | English only, about 77 MB at Q8 | MIT | First-run default for dictation | Non-English Moonshine variants carry a non-commercial licence and stay out | R09 |
| Canary 1B | The original NVIDIA model | CC-BY-NC-4.0 | Excluded from the curated set | Nothing. It stays out unless the licence changes | R09 |

## Tracked services

| Name | Version or state as reported | Licence | Role in Hearth | What to watch | Ref |
|---|---|---|---|---|---|
| OpenAI Realtime API | gpt-realtime went GA in August 2025. WebRTC, WebSocket and SIP transports, remote MCP servers as tools, image input mid-conversation | Proprietary service | Tracked speech-to-speech option for expressive agents | Barge-in behaviour in multi-party voice is unverified. Hosted voice agents cost roughly $4 to $19 per hour | R06 |
| Gemini Live | WebRTC and WebSocket with divergent feature coverage: model turns carrying video frames work on WebSocket and are rejected on WebRTC. Native-audio models ship built-in turn detection | Proprietary service | Tracked speech-to-speech option | A documented bug class sends turnComplete mid-generation. Handle the quirks client-side | R06 |
| Amazon Nova Sonic | Speech-to-speech over a bidirectional stream on Bedrock, sub-700 ms from the end of user speech to first audio | Proprietary service | Tracked speech-to-speech option | Bedrock-only availability, and price drift | R06 |

## Review cadence

- The planning team re-validates this table at every phase gate. Re-validation means re-reading the primary source and updating the version-or-state cell with a fresh label, since a changelog skim is not a source.
- Tracked services drift fastest, because providers change features and prices without notice. Re-check that section quarterly, starting in Phase 0.
- A row moves to the risks list below when its watch item fires. A row leaves the table when the dependency is dropped, with a note in the decision log.
- A new dependency enters only with a report reference. A claim without a source stays "not found" until someone reads the source.
- The Sculta, Handy engine and speech model rows come from ([report 08](research-reports/08-sculta-study.md)) and ([report 09](research-reports/09-handy-study.md)), read on 2026-12-29 [Verified].

## Deprecations and risks

- **Veldrid is dormant.** Any renderer plan that assumes it inherits a dead project. Keep the escape hatch through Silk.NET or wgpu instead.
- **MCP spec churn.** Three revisions in 2025 and a stateless rewrite in 2026; SDKs lag behind. The next revision lands 2027-03-30. Threshold keeps resumability in its own envelope so that spec moves stay survivable.
- **Provider feature divergence.** Gemini Live behaves differently on WebRTC and WebSocket, turn detection differs per provider, and omni-moderation classifies text and image only, so voice must be transcribed before moderation.
- **NativeAOT on Android is unsupported.** No native Quest client on .NET in this phase. The Quest era waits for the runtime, or for a device-host shell around a served kernel.
- **Godot's C# web export is unsupported** in stable releases. A WASM prototype targets 4.7 or later, so the web client waits too.
- **Godot's Forward+ renderer lacks multiview.** The XR path is the mobile renderer, which trades desktop visual quality for portability.
- **Stride has no native OpenXR.** Evergine has OpenXR with a thin ecosystem. Neither is a drop-in renderer today.
- **Silk.NET 3.0 is a preview rewrite** with a breaking history, and the 2.21 WebGPU header breakage needed a 2.23 fix.
- **SharpGLTF rests on a single [Secondary] claim.** MeshOptimizer and KTX2 .NET bindings went unverified in the research and may need hand-written P/Invoke.
- **ImageSharp requires a licence key to build** and a revenue test to stay free. Bake both into CI from the start.
- **CRDT libraries carry tombstone and memory overhead.** They stay on the authoring path and off the physics path.
- **Licence-opaque speech model catalog entries.** Handy's catalog marks several models "other", including its default English pick, Parakeet Unified EN, whose upstream terms the research could not find ([report 09](research-reports/09-handy-study.md)) [Verified]. They stay out of the curated set until resolved.

## Where to read next

- [Engine and runtime foundation options](research-reports/04-engine-foundation-options.md) - the scoring behind the Godot-first choice.
- [AI residents state of the art](research-reports/06-ai-residents-state-of-the-art.md) - the voice, protocol and service rows in full.
- [Sculta engineering study](research-reports/08-sculta-study.md) - the modelling engine behind Chisel.
- [Handy engineering study](research-reports/09-handy-study.md) - the transcription engine behind Murmur.
- [Runtime services and renderer contract](../03-architecture/08-runtime-services-and-renderer-contract.md) - where these dependencies attach.
- [AI residents research](../01-research/06-landscape-ai-residents.md) - the platform and agent survey behind the tracked services.
