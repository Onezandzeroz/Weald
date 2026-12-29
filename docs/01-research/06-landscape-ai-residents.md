---
title: "AI residents: the landscape in December 2026"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# AI residents: the landscape in December 2026

This document maps AI in social VR as of December 2026. You get the platform positions, the commercial and research systems, the standards worth tracking, and the engine options behind a new build, each carrying the research labels. The closing section states the opening all of this leaves for Hearth. Voice pipelines, agent identity protocols and safety law are covered in the AI volume and only pointed at here.

## Resonite: disclosure without participation

Resonite's official stance is hands-off: "We are not going to be implementing any content generative AI features officially; we won't stop others from doing so" ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). The Generative AI policy pairs that with hard lines: "User data will never be used to train generative AI models in an official capacity", training on a user's content needs explicit consent, and the platform's requirement is "honest disclosure through tagging to allow effective filtering" ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)). The exceptions are narrow: Whisper captions and translation, both self-hostable and never paid-only ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) [Verified].

The disclosure machinery is real. The `AI_GeneratedContent` component records a source string, a tag scope of Global or ChildHierarchy, and per-type usage levels of None, Concepts, Modifications or Generation across Text, Image, Audio, Video, Model, Scene and Code. It also carries a LiveInteraction flag for "content that communicates with an AI system live, such as a chatbot", which is exactly the case an AI resident raises. On save it emits filterable tags: `ai_generated_content`, `ai_source:name`, `ai_live_interaction`, `ai_hierarchy_percent:number` and more. A Human Made Content component is the counterpart, and moderators can force a generic AI tag on offenders ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)).

What Resonite does not offer is an account an agent could hold. Agency arrives through community bridges ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)):

| Bridge | Author | What it does |
|---|---|---|
| FluxMcp | esnya | archived RML mod exposing an MCP server to drive ProtoFlux |
| mcplink | Maurdekye | MCP server for AI agents to interface with the game |
| resolink-mcp | saamlaura | MCP over the ResoniteLink WebSocket |
| ResoniteLink | Yellow Dog Man | official MIT library for external code to manipulate the data model |
| Babbelite | Yellow Dog Man | official self-hosted captions and translation |

The reading is straightforward: disclosure is mature, agency is left to modders, and the official ResoniteLink is the natural agent bridge [Inferred] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

## Other platforms

| Platform | What exists for AI today |
|---|---|
| VRChat | No native NPCs. External stacks drive avatars through the OSC avatar parameters and chatbox APIs, UDP-based since client 2022.1.1, typically a speech-to-text, model, text-to-speech cascade [Verified] |
| Second Life | Scripted agents must register and carry a grid-detectable automated flag. The 2025 Convai "AI Character Designer" for generative NPCs paused mid-2025 and shut down on 2025-09-01 after resident backlash [Secondary] |
| Hyperfy | Open-source browser and WebXR world engine with built-in ElizaOS agents; ships a $HYPER token [Secondary] |
| Decentraland | Shipped AI NPCs named Simone, Aisha and Dodge, and hosts ElizaOS agents [Verified] |
| V-Sekai | MIT-licensed Godot and OpenXR social VR, pre-release and experimental. AI or NPC presence: not found [Verified for status] |

## Commercial NPC stacks

- **NVIDIA ACE** moved from conversational NPCs to autonomous characters at CES 2025, on a perceive, plan, act loop, with deployments including PUBG's Cody companion, inZOI, MIR5 and NARAKA. Latency is handled by distilling models onto local RTX GPUs, including Mizuchi, a 3B model fine-tuned for on-GPU NPC planning [Verified].
- **Inworld** opened its Inworld Runtime to all developers in October 2025: an orchestration layer for perception-to-action pipelines with latency and throughput optimisation [Verified].
- **Convai** bundles dialogue, voice, lip-sync and memory with Unity and Unreal plugins. Users report 4 to 6 second latencies on the Indie plan in UE5, and a low-latency plugin beta is in progress [Verified].
- **Charisma** remains active through a Keywords Studios partnership [Secondary].

## Research systems

- **Generative Agents** (Park et al, UIST 2023, more than 10,600 citations) set the canonical loop: memory stream, retrieval, reflection, planning [Verified].
- **AI Town** is its MIT-licensed TypeScript descendant, a deployable virtual town where characters chat, socialise and roam [Verified].
- **SIMA 2** (DeepMind, 2025-11-13) is the current frontier for acting in 3D worlds: a Gemini reasoning core that plays, reasons and self-improves across unseen environments [Verified].
- **Project Sid** (Altera, 2024-09) ran more than 1,000 Minecraft agents forming economies and governments. Altera then pivoted to Fundamental Research Labs with a $33 million Prosus Series A in August 2025, a signal that agent-civilisation research alone is not a business [Verified].

For the research on voice pipelines and agent protocols, read the AI volume: [AI architecture overview](../04-ai/01-ai-architecture-overview.md) and [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md).

## Standards worth tracking

| Standard | Status as of December 2026 | Why Hearth tracks it |
|---|---|---|
| OpenXR 1.1 | Khronos, released 2024-04-15, yearly cadence [Verified] | The device layer for PC VR |
| VRM 1.0 and VRMA | glTF avatar layer plus animation format [Verified] | Avatar interchange in and out |
| OpenUSD Core Specification 1.0 | AOUSD, released December 2025, ISO-bound roadmap [Verified] | The composition model Hearth's Prototypes simplify |
| MCP | Revision 2026-07-28, made stateless; next annual revision planned 2027-03-30 [Verified] | Threshold speaks it, one server per session |
| A2A | Linux Foundation project since 2025-06-23, spec v0.3 [Verified] | Agent Cards for resident discovery |
| WebRTC, LiveKit, Pipecat | WebRTC SFU plus two open voice-agent frameworks [Verified] | Voice transport and the agent voice pipeline |
| Jolt | MIT physics, built into Godot since 4.4 [Verified] | Runtime service candidate |
| LiteNetLib | Active UDP library with NAT punch and reliability layers [Verified] | Transport proven in Neos and Resonite |

The [standards and dependency tracker](../07-appendix/03-standards-and-dependency-tracker.md) in the appendix lists each entry with its version, licence and what to watch. Re-validate it at every phase gate.

## The engine picture

- **Unity 6** cancelled the runtime fee in September 2024 and reverted to subscriptions: Personal free under $200k revenue or funding, Pro raised about 8 percent to $2,200 per seat per year from January 2025 [Verified]. The trust damage from the 2023 fee episode remains material for platform planning [Inferred].
- **Godot 4** improves quickly for XR. 4.5 added a D3D12 OpenXR backend, foveated rendering on Vulkan mobile, OpenXR render models and Meta SpaceWarp, and it loads .NET assemblies directly from an APK [Verified]. 4.6 reportedly ships OpenXR 1.1, spatial entities and frame synthesis [Secondary]. Desktop C# runs on CoreCLR; Mono stays for mobile and web, and C# web export is unsupported in stable releases, with a WASM prototype demoed and 4.7+ hoped [Verified].
- **Stride** shipped 4.3 in November 2025 on .NET 10 with much faster shader compilation, but native OpenXR remains an open feature request [Verified]. **Evergine** has the strongest shipping OpenXR story among .NET engines, including Android XR with Google, at the cost of a small ecosystem [Verified].
- **Silk.NET** is actively maintained with OpenXR 1.1 bindings, and its 3.0 rewrite is in preview. **Veldrid** is dormant, with last meaningful commits around March 2024 [Secondary].
- **The Splittening and Renderite** are the decisive prior art. Since August 2025, Resonite runs FrooxEngine on modern .NET in its own process and draws through a Unity renderer over shared-memory queues built on the MIT-licensed Renderite libraries. The renderer "knows nothing about worlds or components", and Renderite.Candidates is the public search for a successor renderer; the community Renderide attempt uses Rust and wgpu [Verified]. A decoupled renderer is proven at production scale, and it took an experienced team months.

Hearth's kernel-first decision builds on that finding. The renderer contract is specified in [Runtime services and renderer contract](../03-architecture/08-runtime-services-and-renderer-contract.md), and [Decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md) records the call, with the month-one Godot spike and Unity as fallback.

## The opening

Put the pieces side by side and the gap is exact.

- No live platform gives an AI an account. Every one of them, Second Life included, makes a human or an organisation answer for software that visits ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)).
- The strongest creative platform declines to build AI features and leaves agency to unpaid modders ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- The largest social VR platform's official channel is a UDP parameter pipe with no identity, no consent and no budget ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- Commercial NPC stacks are closed, priced per minute and game-embedded, with latency measured in whole seconds [Verified].
- Research systems prove the loops work, in towns and sandboxes, with no shared body and no shared society [Inferred].
- The standards matured: MCP went stateless, A2A reached v0.3 with Agent Cards, VRM and OpenUSD stabilised, WebRTC carries voice for humans and agents alike [Verified].

Hearth's opening is to connect these. Agents are residents with charters and a trust ladder, holding accounts, inventory and reputation of their own. Tools come from schemas, so anything an agent can do, a human can inspect. Consent, budgets and disclosure are protocol, not policy. The first audience is exactly the group nobody else serves: AI residents and the developers who build them. The AI volume shows the design; the links below are the doors in.

## Where to read next

- [AI architecture overview](../04-ai/01-ai-architecture-overview.md) - the four planes and latency tiers an agent needs.
- [Independent AI residents](../04-ai/02-independent-ai-residents.md) - accounts, charters and the trust ladder.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) - the wire that turns a session into typed tools.
- [Decision 0001: kernel first, renderer pluggable](../06-decisions/0001-kernel-first-renderer-pluggable.md) - the engine call behind the renderer picture above.
