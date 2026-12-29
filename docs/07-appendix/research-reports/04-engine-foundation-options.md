---
title: "Engine and runtime foundation options"
description: "Unity, Godot, .NET engines, custom stack, Splittening prior art, supporting libraries, scoring"
type: research-report
status: verbatim
research_date: 2026-12-29
---

Research complete. Here is the full report.

---

# Hearth: Engine/Runtime Foundation Research Report

**Date: 2026-12-29.** All claims labeled [Verified] (confirmed against primary source this session), [Secondary] (single-source or community-reported), or [Inferred] (my analysis). Items I could not confirm are marked "not found."

## 1. Unity 6.x

**Licensing.** The Runtime Fee (announced Sept 2023) was fully cancelled in Sept 2024 and removed from the Editor terms; Unity reverted to subscription-only [Verified: https://unity.com/blog/unity-is-canceling-the-runtime-fee, https://unity.com/blog/terms-update-runtime-fee-cancellation]. Unity Personal is free under $200k revenue/funding; Pro rose ~8% to $2,200/seat/year effective Jan 2025 [Verified: https://www.cgchannel.com/2024/09/unity-scraps-controversial-runtime-fee-but-raises-prices]. New renewal terms for Pro/Enterprise took effect Jan 12, 2026 [Secondary: community reports]. Trust damage from the 2023 fee episode is real and material for platform planning [Inferred].

**VR/OpenXR, headless, processes.** Unity remains the dominant social-VR engine: VRChat ships on Unity with an SDK and mandatory SDK upgrade gates in 2025 [Verified: https://creators.vrchat.com/sdk/upgrade/current-unity-version]. Unity ships a Dedicated Server build target and desktop headless mode (Windows/Linux, IL2CPP) [Verified: https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/dedicated-server/desktop-headless-mode]. However, Unity does *not* offer "run my simulation headless in a separate .NET process while Unity renders" as a product — Resonite had to build exactly that by hand (Section 5). Editor runtime is still Mono-flavoured; FrooxEngine's developers cite Unity's embedded Mono running inside a MonoBehaviour as a hard performance ceiling [Verified: https://wiki.resonite.com/The_Performance_Updates]. Deep render-pipeline control (URP/HDRP customization) is possible but is a specialist skillset [Inferred]. Linux *editor* support exists but is a second-class platform [Inferred].

## 2. Godot 4.x

**OpenXR maturity.** Actively improving: Godot 4.5 added a D3D12 OpenXR backend, foveated rendering (Fragment Density Map) on Vulkan mobile, OpenXR render models (XR_EXT_render_model), and Meta Application SpaceWarp [Verified: https://godotengine.org/releases/4.5/]. Godot 4.6 reportedly ships OpenXR 1.1, spatial entities, and frame synthesis [Secondary: ziva.sh overview surfaced in search]. The Godot OpenXR Vendors plugin (GDExtension, Meta/Pico/Android XR) is under active development — recent releases add trackables, dynamic resolution, Direct Preview; hand tracking and passthrough documented [Verified: https://godotvr.github.io/godot_openxr_vendors/manual/meta/hand_tracking.html, https://github.com/GodotVR/godot_openxr_vendors/releases]. PCVR works via SteamVR; on Linux, Monado ships a SteamVR plugin and WiVRn/XRizer is the common path [Secondary: Khronos Godot OpenXR guide; Steam community guides]. Khronos publishes an official Godot OpenXR PCVR guide [Secondary].

**Rendering.** Official XR guidance steers projects to the Mobile renderer, which supports multiview (single-pass) over Vulkan and is the path meant to be portable between Quest and PCVR; the desktop Forward+ renderer does not do multiview [Secondary: https://forum.godotengine.org/t/performance-considerations-for-stand-alone-xr/52324/18, W4 Games XR optimization post]. Head-to-head Godot vs Unity PCVR benchmarks for avatar-heavy social scenes: **not found**.

**C#/.NET.** Desktop C# uses modern .NET CoreCLR (not Mono) [Verified: https://docs.godotengine.org/en/4.8/engine_details/development/compiling/compiling_with_dotnet.html]. Mono remains the runtime for mobile/web. Web export with C# is unsupported in stable releases (issue #70796 open; a "brittle" WASM .NET prototype was demoed at GodCon Boston, PR #106125, realistic landing 4.7+) [Verified: https://github.com/godotengine/godot/issues/70796, https://godotengine.org/article/live-from-godotcon-boston-web-dotnet-prototype]. 4.5 loads .NET assemblies directly from APK on Android [Verified: 4.5 release notes].

**Physics.** Jolt is built in since Godot 4.4 (selectable in project settings); claims that 4.5 made it the default could not be confirmed in the 4.5 release notes [Verified: built-in 4.4; default-flip: unverified].

**Social VR prior art.** V-Sekai is the flagship Godot social-VR effort and remains experimental/pre-release [Verified: https://github.com/V-Sekai/v-sekai-game] — encouraging for feasibility, cautionary for "production-ready today."

## 3. Other .NET engines

- **Stride:** active; 4.3 shipped Nov 14, 2025 targeting .NET 10, 4.4.x maintenance with 13–27x faster shader compilation on D3D12/Vulkan. Native OpenXR is still an open feature request (issue #2551) — existing VR support predates OpenXR and is not current-gen [Verified: https://www.stride3d.net/blog/announcing-stride-4-3-in-dotnet-10, https://github.com/stride3d/stride/issues/2551].
- **Evergine:** the strongest shipping OpenXR story among .NET engines — OpenXRPlatform over DX11/Vulkan/OpenGL, 2025 major release, Android XR support with Google [Verified: https://docs.evergine.com/2026.11.12/manual/xr/openxr/index.html, https://evergine.com/evergine-android-xr]. Small community, enterprise-consultancy DNA (Plain Concepts); ecosystem/talent pool thin [Inferred].
- **Flax:** VR/OpenXR still on the public TODO, not shipped [Verified: https://forum.flaxengine.com/t/vr-support/1653].
- **MonoGame/FNA:** no built-in VR/OpenXR; 2D/3D-sandbox heritage, would be a from-scratch renderer+XR effort [Inferred].
- **Kujira:** not found / no credible 2025 activity surfaced.

## 4. Custom .NET stack

- **Silk.NET:** actively maintained; 2.23.0 "Winter 2025 Update" with Vulkan 1.4.336 and OpenXR 1.1.54 bindings; 3.0 rewrite still in preview [Verified: https://www.nuget.org/packages/Silk.NET.OpenXR, https://github.com/dotnet/Silk.NET/issues/209].
- **Veldrid:** dormant — last meaningful commit ~March 2024, community flags it "avoid (dead project)" [Secondary: https://www.nuget.org/packages/SdlVulkan.Renderer.Inspector/6.18.1461]. It would still work, but will never gain WebGPU/Metal-era features.
- **wgpu:** .NET access via Silk.NET's WebGPU native bindings (fixed in 2.23 after 2.21 header/binary breakage); no mature full-featured managed wgpu renderer framework. Note Resonite's community renderer **Renderide** is Rust+wgpu with OpenXR and shared-memory IPC [Verified: https://doublestyx.github.io/Renderide].
- **Physics:** JoltPhysicsSharp is the de facto Jolt C# binding — active (v2.30, .NET 10/11 targets, MIT) [Verified: https://github.com/amerkoleci/JoltPhysicsSharp]. BepuPhysics v2 very active (stable 2.4.0, 2.5 betas, Sep 2025 "largest update so far") and pure C#, ideal for NativeAOT and server determinism [Verified: https://github.com/bepu/bepuphysics2/releases].
- **NativeAOT:** solid on Windows/Linux x64 [Inferred, well-established]; **Android still unsupported** (tracked for .NET 10/11, "not yet supported" per MAUI maintainers) — so .NET does not run natively on Quest today [Verified: https://github.com/dotnet/runtime/issues/106748, https://github.com/dotnet/maui/issues/29263]. Quest via .NET would have to wait for NativeAOT-Android or use MonoVM AOT through Godot's mobile Mono path [Inferred].

## 5. Closest prior art: The Splittening / Renderite

This is the single most important finding for Hearth's architecture. In beta 2025.8.20 (Aug 2025), Resonite "ripped FrooxEngine out of Unity and let it run under modern .NET 9" as a separate process [Verified: https://store.steampowered.com/news/app/2519830/view/521974358344728638, https://wiki.resonite.com/Beta_2025.8.20.1298]. Design: engine and renderer are distinct OS processes communicating via a shared-memory file (memory-mapped files); the Renderite libraries define the protocol; the Unity renderer "knows nothing of engine internals" [Verified: https://wiki.resonite.com/The_Performance_Updates, https://wiki.resonite.com/FrooxEngine]. Motivations: Unity's Mono-in-MonoBehaviour capped performance; a Unity crash killed the engine; enables a future non-Unity renderer [Verified: wiki]. Migration was deliberately incremental (particles → audio → process split, GitHub issues 587/2430/706) [Verified: wiki]. The IPC layer is open source (Renderite), and Renderite.Candidates is the public "Road To New Renderer" phase 2: requirements-driven evaluation of renderer candidates (open-source, commercial-use, ideally MIT; candidates submitted as PRs from a template; decision owned by Resonite team, timeline "years, potentially decades") [Verified: https://github.com/Yellow-Dog-Man/Renderite, https://github.com/Yellow-Dog-Man/Renderite.Candidates]. Quantified FPS numbers from the Steam post were not retrievable this session ("dramatically improved CPU performance" per summaries) [Secondary]. **Lessons for Hearth: the split is proven at production scale; it was months of hard work even for an experienced team; and Resonite itself has not yet picked a successor renderer — Godot- and wgpu-based candidates are still experimental (Renderide).**

## 6. Supporting .NET libraries for a kernel

- **Import:** original AssimpNet unmaintained; **SharpAssimp 6.0.5** (May 2025) is the maintained fork [Verified: https://www.nuget.org/packages/SharpAssimp/6.0.5]. **SharpGLTF** remains the standard C# glTF library [Secondary]. MeshOptimizer and KTX2/basis_universal .NET bindings: **not verified this session** — budget for writing small P/Invoke bindings.
- **ImageSharp:** Six Labors Split License — free for open source and for closed-source use by businesses under $1M gross revenue (Community license, application required); paid tiers $799–$4,999/yr; license key required to build [Verified: https://sixlabors.com/pricing/]. Low risk for a small studio.
- **Transport:** LiteNetLib active (v1.3.5, Dec 16 2025) with reliability layers, fragmentation, NAT hole punching [Verified: https://github.com/RevenantX/LiteNetLib/releases]. ENet C# wrappers are common but were not individually verified this session.
- **Voice/video:** LiveKit has a server-side .NET SDK (tokens/webhooks/server APIs, v1.2.8) and a production Unity client SDK, but no general-purpose plain-C# client SDK; C# media-plane WebRTC realistically means SIPSorcery (pure managed, active) [Verified/Secondary: https://www.nuget.org/packages/Livekit.Server.Sdk.Dotnet, https://github.com/livekit/client-sdk-unity]. Opus: Concentus (pure C#, based on libopus ~1.1, sporadic maintenance) or OpusSharp (native libopus wrapper) [Verified: https://github.com/lostromb/concentus].
- **Spatial audio:** Steam Audio has no official .NET SDK; it is an embeddable C API — plan a P/Invoke wrapper as Unity's own integration does [Verified: https://valvesoftware.github.io/steam-audio/doc/capi/index.html].
- **Serialization:** MessagePack-CSharp actively maintained (v4 rewrite; note DoS-hardening via `MessagePackSecurity.UntrustedData` for untrusted input — directly relevant to a user-content platform) [Verified: https://github.com/Cysharp/MessagePack-CSharp]. FlatBuffers offers schema versioning + zero-copy reads in C# [Verified: https://flatbuffers.dev/languages/c_sharp]. For a Neos-style "everything is a slot" data model, a schema-versioned, delta-friendly binary format (MessagePack keys or FlatBuffers) over System.Text.Json (tools/editor only) is the sane split [Inferred]. Cap'n Proto C#: not verified.

---

## (a) Scoring matrix (1 = poor, 5 = excellent)

Options: **U** = Unity 6 monolith; **U+K** = .NET kernel + Unity-as-renderer (Resonite model); **G+K** = .NET kernel + Godot 4 as renderer (in-process GDExtension/host or Renderite-style IPC); **S/E** = Stride or Evergine renderer; **C** = fully custom Silk.NET renderer.

| Criterion | U (monolith) | U+K | G+K | S/E | C (custom) |
|---|---|---|---|---|---|
| VR readiness today | 5 | 5 | 4 | 2 (Evergine 3) | 2 |
| Renderer/threading control | 2 | 3 | 4 | 3 | 5 |
| Headless & kernel fit | 2 | 4 | 5 | 3 | 5 |
| Licensing risk (5 = safe) | 2 | 3 | 5 | 4 | 5 |
| Ecosystem / talent | 5 | 4 | 3 | 2 | 1 |
| Path to Quest/web later | 5 | 4 | 3 (Quest 3, web 2) | 2 | 2 |
| Time-to-first-playable | 4 | 3 | 3 | 2 | 1 |
| **Total** | **25** | **26** | **27** | **18** | **21** |

Scores are my judgment from the verified evidence above [Inferred, grounded in Sections 1–6].

## (b) Recommendation

**Primary: .NET 9/10 kernel (plain assemblies: data model, replication, behaviours, agent gateway — unit-testable headless) + Godot 4 as the renderer front-end, communicating over a Renderite-style shared-memory protocol, with the option to run them in one process for early iteration.** Rationale:

1. **The architecture is proven.** Resonite runs this exact shape in production since Aug 2025 — engine on modern .NET 9 in its own process, renderer as a dumb backend over shared memory [Verified]. Hearth's defining feature (editable-everything world + AI agents) lives almost entirely in the kernel, so the renderer is genuinely fungible — Resonite's whole "Candidates" exercise exists precisely to keep that freedom.
2. **Runtime alignment.** Godot desktop C# runs on CoreCLR .NET 8/9, the same runtime as the kernel, avoiding Unity's Mono island [Verified]. Headless kernel tests run as plain `dotnet test` with no engine.
3. **VR + license fit.** OpenXR PCVR works on Windows (SteamVR) and Linux (Monado/SteamVR-plugin, WiVRn) today; Jolt is built in; Godot is MIT — zero licensing risk, which matters for a small team's TCO and for never repeating Unity's 2023 surprise [Verified].
4. **Escape hatches.** Because the kernel never depends on Godot types, the renderer can later be swapped (wgpu/Silk.NET, as Renderide attempts) or supplemented — and the Unity-as-renderer fallback remains available if Godot's PCVR performance disappoints, since the protocol design is public prior art.

**Runner-up: Unity 6 as the renderer (Resonite-model U+K), or Unity monolith if the team collapses to 1–2 people and wants the fastest path to a VRChat-quality-looking PCVR demo.** Unity has the best VR readiness and talent pool [Verified], Dedicated Server/headless targets for the rare engine-side server need [Verified], and Resonite demonstrates Unity-as-dumb-renderer is viable [Verified]. It is runner-up because it re-creates the exact dependency Resonite spent 2025 escaping, at $2,200/seat and with licensing-trust risk [Verified], and its Mono-in-editor runtime is the known performance ceiling for simulation code [Verified].

**Not recommended now:** Stride (no native OpenXR [Verified]), Evergine (good OpenXR but tiny ecosystem [Verified/Inferred]), fully custom Silk.NET renderer (control maximal, but years of rendering work; even Resonite with revenue hasn't finished this transition [Verified]).

## (c) Top 5 technical risks of the recommendation

1. **Godot PCVR GPU performance and features.** Avatar-heavy scenes at VRChat/Resonite scale are unproven in Godot; no benchmarks found; desktop Forward+ lacks single-pass instanced/multiview (multiview lives in the mobile renderer, which loses desktop visual quality) [Verified/Secondary]. *Mitigation: month-1 spike — one scene, 50 animated avatars, SteamVR + Monado; benchmark before committing.*
2. **Two-runtime / IPC complexity.** Godot embeds its own CoreCLR; the kernel is a second runtime. Frame-sync protocol bugs (memory-mapped queues, input latency, texture transfer) are exactly what consumed months of Resonite's Splittening [Verified]. *Mitigation: adopt the open-source Renderite protocol as a reference, start in-process, split processes only when profiling demands.*
3. **Kernel scope is a multi-year build regardless of renderer.** The Neos/Resonite data model (hierarchy of slots, sync permissions, cloud save, precaching) is the real product; no library provides it [Inferred]. *Mitigation: version the schema (MessagePack v4 + UntrustedData mode [Verified]) from commit one; headless integration tests as the definition of done.*
4. **Quest and web phases are genuinely constrained.** No C# on Godot web export in stable releases (4.7+ hopeful) [Verified]; NativeAOT on Android unsupported, so the kernel can't NativeAOT onto Quest [Verified]; Godot Quest native support is community-plugin-grade vs Unity/Meta first-party [Secondary]. *Mitigation: keep kernel renderer/platform-agnostic; plan Quest era around either .NET-on-Android maturing or a GDScript/device-host shell talking to a PC-streamed or server-resident kernel.*
5. **Godot platform churn and thin social-VR ecosystem.** C# web/GDExtension redesigns are in flight; V-Sekai, the largest prior art, is still pre-release after years [Verified]. Feature work upstream may not prioritize social-VR needs (large-world coordinates, streaming, many-draw-call scenes). *Mitigation: pin engine versions, contribute upstream where aligned (Godot XR community is active), keep the renderer contract narrow so churn stays behind the protocol.*

---

## Sources

- Unity runtime fee cancellation and pricing: https://unity.com/blog/unity-is-canceling-the-runtime-fee , https://unity.com/blog/terms-update-runtime-fee-cancellation , https://www.cgchannel.com/2024/09/unity-scraps-controversial-runtime-fee-but-raises-prices
- Unity headless/Dedicated Server: https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/dedicated-server/desktop-headless-mode
- VRChat on Unity: https://creators.vrchat.com/sdk/upgrade/current-unity-version , https://creators.vrchat.com/releases
- Godot 4.5 release notes (OpenXR D3D12, render models, SpaceWarp, APK assemblies): https://godotengine.org/releases/4.5/
- Godot C#/.NET runtime: https://docs.godotengine.org/en/4.8/engine_details/development/compiling/compiling_with_dotnet.html , https://godotengine.org/article/platform-state-in-csharp-for-godot-4-2
- Godot web/C# export: https://github.com/godotengine/godot/issues/70796 , https://godotengine.org/article/live-from-godotcon-boston-web-dotnet-prototype
- Godot OpenXR Vendors plugin: https://godotvr.github.io/godot_openxr_vendors/manual/meta/hand_tracking.html , https://godotvr.github.io/godot_openxr_vendors/manual/meta/passthrough.html , https://github.com/GodotVR/godot_openxr_vendors/releases , https://godotengine.org/article/godot-xr-update-feb-2025
- Godot XR rendering guidance: https://forum.godotengine.org/t/performance-considerations-for-stand-alone-xr/52324/18 , https://www.w4games.com/blog/w4-games-news-2/where-every-millisecond-counts-optimizing-godot-for-standalone-xr-53
- V-Sekai: https://v-sekai.org , https://github.com/V-Sekai/v-sekai-game
- Stride: https://www.stride3d.net/blog/announcing-stride-4-3-in-dotnet-10 , https://github.com/stride3d/stride/issues/2551
- Evergine / Flax VR: https://docs.evergine.com/2026.11.12/manual/xr/openxr/index.html , https://evergine.com/evergine-android-xr , https://forum.flaxengine.com/t/vr-support/1653
- Silk.NET / Veldrid / wgpu: https://www.nuget.org/packages/Silk.NET.OpenXR , https://github.com/dotnet/Silk.NET/issues/209 , https://www.nuget.org/packages/SdlVulkan.Renderer.Inspector/6.18.1461 , https://github.com/dotnet/Silk.NET/issues/2183
- Physics: https://github.com/amerkoleci/JoltPhysicsSharp , https://github.com/bepu/bepuphysics2/releases , https://docs.bepuphysics.com/roadmap.html
- .NET on Android/Quest: https://github.com/dotnet/runtime/issues/106748 , https://github.com/dotnet/android/issues/9784 , https://github.com/dotnet/maui/issues/29263
- Splittening / Renderite: https://store.steampowered.com/news/app/2519830/view/521974358344728638 , https://wiki.resonite.com/Beta_2025.8.20.1298 , https://wiki.resonite.com/The_Performance_Updates , https://wiki.resonite.com/FrooxEngine , https://github.com/Yellow-Dog-Man/Renderite , https://github.com/Yellow-Dog-Man/Renderite.Candidates , https://doublestyx.github.io/Renderide
- Supporting libraries: https://www.nuget.org/packages/SharpAssimp/6.0.5 , https://www.nuget.org/packages/SharpGLTF.Core , https://sixlabors.com/pricing/ , https://github.com/RevenantX/LiteNetLib/releases , https://www.nuget.org/packages/Livekit.Server.Sdk.Dotnet , https://github.com/livekit/client-sdk-unity , https://github.com/lostromb/concentus , https://www.nuget.org/packages/OpusSharp , https://valvesoftware.github.io/steam-audio/doc/capi/index.html , https://github.com/Cysharp/MessagePack-CSharp , https://flatbuffers.dev/languages/c_sharp
