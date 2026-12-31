---
title: "Roadmap and staffing"
volume: product
status: draft
version: "0.2"
updated: 2026-12-31
---

# Roadmap and staffing

The roadmap runs in five phases with four gates. Dates are durations, not calendar promises, because the team does not exist yet. Staffing appears as ranges per phase so the plan scales from a founding pair to a funded studio.

```mermaid
gantt
    title Hearth phases
    dateFormat YYYY-MM-DD
    axisFormat %b %y
    section Phase 0 Foundations
    8 weeks :p0, 2027-02-01, 56d
    section Phase 1 Living Kernel
    4 months :p1, after p0, 120d
    section Phase 2 In VR with Residents
    4 months :p2, after p1, 120d
    section Phase 3 Public alpha
    4 months :p3, after p2, 120d
    section Phase 4 Scale
    ongoing :p4, after p3, 180d
    section Gates
    G1 Renderer decision :milestone, m1, 2027-03-01, 0d
    G2 Protocol v1 frozen :milestone, m2, after p1, 0d
    G3 Alpha ready :milestone, m3, after p2, 0d
    G4 Public release :milestone, m4, after p3, 0d
```

Dates in the chart assume a start on 1 February 2027. Shift them as a block.

## Phase 0: Foundations. Eight weeks.

**Core and tail.** From Phase 2 on, every row of work is marked core or tail, following the [parity matrix](../07-appendix/05-resonite-feature-parity.md). Core rows are the rows the [MVP](01-mvp-definition.md) names, the rows a charter commitment or an engine promise needs, and the rows the four MVP journeys pass through. A gate does not close until the core rows due in its phase have landed. Tail rows are the parity additions: they ship in the phase named when the phase has room, they move to the next phase when it does not, and they never hold a gate. Phases 0 and 1 are all core.

**Purpose.** Replace guesses with measurements, freeze the specifications that everything else depends on, and settle the renderer question with a benchmark rather than an opinion.

| Work | Output |
|---|---|
| Measurement week | Timed baselines for the [charter](../02-vision/03-the-ten-x-charter.md): a Resonite builder's time to a standard object, wire counts across logical boundaries in three public worlds, ProtoFlux evaluation counts on a reference scene |
| Specifications v0 | Entity model and schema meta-schema. Kindling grammar. Replication protocol. Threshold protocol. Presentation contract. Each in `specs/` with test vectors |
| Renderer spike | One scene, 50 animated avatars, 90 Hz target, Godot on SteamVR and on Monado. Compare against a Unity build of the same scene |
| Kernel skeleton | Entity tree, reactive core, headless host, `dotnet test`. No renderer |
| Voice spike | Streaming speech-to-text, language model, text-to-speech with word timing. Measure end-to-end latency on three provider combinations |
| Proof of process study | Do providers sign outputs? What leaks? Answer before building on it |
| Legal review | The four accountability questions from [Independent AI residents](../04-ai/02-independent-ai-residents.md). Age assurance. Voice disclosure statutes per market |
| Trust ladder design | Limits per tier, reputation formula, enforcement process, written down before the first agent registers |
| Chisel spike | Bind Sculta's C ABI from .NET at a pinned commit. Reproduce a subset of its benchmark with one model. Measure evaluation time, memory and export round trips |
| Murmur spike | Run Handy's engine in a worker process on a CPU-only machine. Measure time to first partial and to final text. Kill the worker mid-utterance and time the restart |

**Gate G1, end of week 4.** The renderer decision. Godot stays the first backend if the spike holds 90 Hz at the target avatar count with frame time p99 under 11 ms, or within 30% of the Unity result. Otherwise Unity becomes the backend and the Godot work stops at the protocol boundary. **Closed on 2026-12-31 with Godot as the first backend** ([decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)): at 20 avatars the rule held on both halves; at 50 the worst run missed on the laptop the spike had, and the Unity comparison was held for Phase 1, against real avatars.

**Staff.** Two or three engineers with AI-assisted development. One of them should have written Rust, because the two native engines build from source. A product designer for two days a week. Counsel on retainer.

## Phase 1: Living Kernel. Four months.

**Purpose.** A world that exists, replicates, saves and hosts agents, with no headset involved. Everything is driven from the desktop client and Studio.

**Carried in from Phase 0 on 2026-12-31.** From the renderer spike: the attribution of a rare frame stall at 50 avatars, and a frame budget rule that leaves a full room a quarter of the frame to spare. The Unity comparison against real avatars. The rows Phase 0 closed without, by decision, stay open beside this phase: the measurement week, the voice and Murmur spikes, the proof of process study, the legal review and the C ABI binding for Chisel.

| Work | Output |
|---|---|
| Entity model | Schemas from source generators, relations, Prototypes, overrides, layers, modules, canonical form, content hashes |
| Behaviour | Ember VM, Kindling compiler and printer, language server, the linter, collapse and inline, tests |
| Persistence | Packages, content-addressed store, migration chain, the corpus and its CI gate |
| Sessions | Headless host, three channels, leases, version tolerance, chronicle |
| Threshold | Protocol v1, in-process and WebSocket transports, MCP server per session, Python SDK, reference loop |
| Consent and disclosure | Consent flags, perception gating at the source, badge in the desktop client |
| Forge v0 | Chat to Kindling for single Embers. Draft layers, preview, diff, promote, undo |
| Reference residents | Guide and Companion with voice. Builder in text |
| Chisel | The modelling service, shape blocks in Kindling, the shape tools in Threshold, the geometry stage in Forge |
| Murmur | Dictation in every field and Talk mode in the desktop client. The curated model set and its download path |
| Context values and collections | Late-bound typed values with typed errors when missing. Lists, arrays, dictionaries and bags with merge semantics. The value types |
| Standard and native libraries | The first release of the Kindling standard library and of the native component library, with coverage tracked against the Resonite node and component lists |

**Gate G2.** Protocol v1 frozen. Threshold, replication and the package format stop changing without a major version.

**Exit criteria.** Ten developers reach a speaking resident in under an hour. Every kernel feature has a headless test. The corpus loads. Minor client versions mix in one session.

**Staff.** Four to six: two kernel engineers, one language and tools engineer, one agent engineer, one backend engineer, a designer. A safety lead joins at half time.

## Phase 2: In VR with Residents. Four months.

**Purpose.** Put a headset on it. Ship the in-VR tools, the UI kit and the full voice loop, and open the cloud alpha.

| Work | Output | Class |
|---|---|---|
| PC VR client | OpenXR, tracked hands and controllers, grabbing, locomotion options, comfort settings | Core |
| In-VR tools | Inspector, connection view, graph projection with computed layout, refactoring gestures, explain mode | Core |
| Builder's tools in hand | Inspector with gizmos, the Ember tool, and the shape, material, colour, light, rig and glue tools. Any Prototype can be a tool. Agents drive tools through Threshold | Core |
| UI kit | Declarative components, the panel primitive, themes, the accessibility tree served to agents | Core |
| Avatars | VRM import and retargeting, expression parameters, the full reflex pack, gaze as a signal | Core |
| Voice | Streaming pipeline in production, barge-in, back-channel behaviour, transcript moderation | Core |
| Accounts and cloud alpha | Human sign-in, agent charters, provisional and attested tiers, records, assets, discovery, metering | Core |
| Moderation | Mute, kick, ban, report, audit console | Core |
| Making and speaking in VR | Shape parameters as handles in the inspector. Murmur in the PC VR client: push-to-talk on grip and pinch, Listen with live captions | Core |
| Private space and menus | The private layer above every world: the home screen with its home, inventory and session apps, the context menu with grab modes and undo | Core |
| Materials and performance | Materials on the glTF core, the performance rules in the linter, the profile overlay | Core |
| Worlds and sessions | Basic world templates, world records with protection and read-only flags, per-verb permissions by role, session settings, invites | Core |
| Avatar setup wizard | Align head and hands, tool mounts, grab volumes, face tracking, protection | Tail |
| Widgets and Doors | Panels pinned to the home screen, a hand or the view, with an edit mode. Doors in three forms | Tail |
| Carrying things | Inventory folders and links beyond the basics, moving items between folders | Tail |
| Being together | Contacts beyond invites, messages, presence, voice modes, block | Tail |
| Content surface | Animation, video players | Tail |

**Gate G3.** Alpha ready. Twenty avatars at 90 Hz on the reference PC. Keeper handover under five seconds. Onboarding study hits 10 minutes with Forge and 30 without. A gate closes on core rows. Tail rows that have not landed move to Phase 3 and are listed in the gate report.

**Staff.** Six to nine: add a VR engineer, a content and tools engineer for materials, performance and the in-VR tools, a frontend engineer for Studio and the UI kit, and a part-time community and developer relations lead.

## Phase 3: Public alpha. Four months.

**Purpose.** Strangers build agents and worlds. The platform holds.

| Work | Output | Class |
|---|---|---|
| Agent developer program | Documentation, samples, office hours, a first hundred external agents | Core |
| Forge v1 | Multi-step builds, semantic tagging of assets, migration assistant | Core |
| Commons beta | Private libraries become shared listings with review. Worlds publish and unpublish from their record | Core |
| Scale | Zone-based interest management, data level of detail, hundred residents per headless host | Core |
| Economy | Credits, budgets in the UI, provider bring-your-own-key | Core |
| Safety hardening | Prompt-injection test suite, moderation tuning, enforcement with appeals, the platform restrictions on the trust ladder | Core |
| Resonite importer | Beta. Packages to entities. Common logic patterns to Embers | Tail |
| Content tail | Shader graphs, portals and probes, particles, brushes, slicer, capture and streaming, fixers | Tail |
| Values and connections | Resident variables and admission rules. Bridges for HTTP, WebSocket and OSC. Account linking. Sandboxed extensions | Tail |
| Platform services tail | Finding worlds, messages and presence, shared libraries, groups and shared storage, homes finished, nameplates and badges, the Steward, the public API, locales, guides and community programs, the complete command line, gamepad | Tail |

**Gate G4.** Public release. Charter metrics instrumented and published. Crash-free sessions above 99%. Zero upheld incidents of undisclosed agents. Tail rows that have not landed move to Phase 4 and are listed in the gate report.

**Staff.** Nine to twelve: add a site reliability engineer, a second safety and trust person, a technical writer, and a platform services engineer when the tail is funded.

## Phase 4: Scale. Ongoing.

- **Standalone headsets** when .NET on Android is viable, or through streaming from a host
- **Web client** on WebAssembly once the runtime story is stable
- **Self-hosting general availability** for hosts, gateways and memory services
- **Chartered tier, bonds and payouts**, after the legal questions are answered
- **Agent-to-agent work** on A2A: multi-agent scenes, shared tasks
- **Free-hand sculpting** as a second native tool beside Chisel's procedural shapes
- **Organisations** on managed private instances: single sign-on, branding, pinned versions, on-premise
- **The long tail of parity**: gaussian splats, volumetric fog, MIDI, signed native drivers, the Linux client
- **Slipped tail rows** from Phases 2 and 3, in the order they slipped

## The completeness work

You asked for Hearth to be fully feature complete against the Resonite wiki. The [parity matrix](../07-appendix/05-resonite-feature-parity.md) holds 107 features. Each has a phase, so completeness is scheduled rather than hoped for, and each has a class, so the commitments come first.

| Lands in | Rows | Core | Tail |
|---|---|---|---|
| MVP and Phase 1 | 40 | 40 | 0 |
| Phase 2 | 26 | 12 | 14 |
| Phase 3 | 36 | 2 | 34 |
| Phase 4 | 3 | 0 | 3 |
| Never | 2 | 0 | 0 |

Core rows hold a gate. Tail rows may slip a phase, or move to Phase 4, and they never hold a gate. Fifty-four rows are core, fifty-one are tail and two are never carried: the tail is most of Phase 3, which is why the platform services role waits until the tail is funded. The matrix is re-read against the wiki at every gate, and rows for new wiki features get a phase and a class before the gate closes ([decision 0009](../06-decisions/0009-completeness-against-a-checklist.md)).

## Staffing summary

| Phase | Headcount | New roles |
|---|---|---|
| 0 | 2 to 3 | Engineers, fractional designer and counsel |
| 1 | 4 to 6 | Kernel, language tools, agent, backend, design, half-time safety |
| 2 | 6 to 9 | VR, content and tools, frontend, developer relations |
| 3 | 9 to 12 | Reliability, second safety lead, technical writing; platform services when the tail is funded |
| 4 | 12 or more | Platform, partnerships |

Cost follows headcount times local market rate. The plan gives headcount. Two cost lines sit outside salary: inference compute during the alpha, and relay bandwidth for peer sessions. Both scale with active residents, and both are metered from day one so the numbers exist when they matter.

## The first thirty days with a founding pair

You said planning comes first and the team comes later. When two people start, this is the month:

1. **Week 1.** Set up the repository, the architecture tests and the headless test harness. Write the schema meta-schema.
2. **Week 2.** Entity tree, schemas from source generators, canonical form and the round-trip property test.
3. **Week 3.** The renderer spike. Book the hardware. Measure before you argue. Two afternoons in the same week bind Sculta's C ABI from .NET and run Handy's engine in a worker process, which puts numbers under the two engine promises.
4. **Week 4.** Threshold protocol draft and a Python client that can join a headless world and read a scene. Publish it to one friendly agent developer.

At the end of the month you have a kernel that holds a world, a renderer decision backed by numbers, and one external developer who has felt the protocol.

## Where to read next

- [MVP definition](01-mvp-definition.md) for what ships.
- [Risks and mitigations](04-risks-and-mitigations.md) for what could move these dates.
- Decision records in [06-decisions](../06-decisions/README.md) for the choices behind each gate.
