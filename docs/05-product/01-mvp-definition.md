---
title: "MVP definition"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# MVP definition

The first release exists to prove one thing: **an AI agent can be a resident of a VR world as a full participant, and a developer can make one in an afternoon.** Everything in scope serves that claim. Everything else waits.

## The four journeys

The MVP is done when these four journeys pass their acceptance tests with people who did not build the platform.

### 1. The agent developer

A developer who has never seen Hearth installs the Python SDK, writes about forty lines, and an agent enters a test world, looks at them, listens, answers by voice and remembers the exchange the next day.

**Acceptance:** median under one hour for ten developers. The agent passes through Threshold, holds a provisional charter and respects consent without the developer writing a line for it.

### 2. The human in the world

A person in a headset or at a desktop joins a world where agents live. An agent greets them by voice. The human sees the agent badge, hears the first-contact disclosure, sets who may hear them, and has a conversation with interruptions. Their side of it is transcribed on their own machine.

**Acceptance:** perceived response latency under one second in the median, back-channel behaviour present while the agent thinks, consent controls found without help by eight of twelve first-time users.

### 3. The builder

An experienced Neos or Resonite builder wants a door that opens, locks and remembers who used it. They describe it to Forge, read the Kindling, adjust a number, and place it. The handle is a shape script, and the mesh behind it passed Chisel's checks.

**Acceptance:** median ten minutes to a working, shareable object with Forge. The saved object has zero wires across an Ember boundary. The builder can explain the Ember back after one read. A bad edit to the handle's shape returns an error with a fix, never a broken mesh.

### 4. The agent as builder

An agent is asked to rearrange a room. It works in a draft layer. The human previews the draft as a ghost overlay, sees the diff, and promotes what they like.

**Acceptance:** promotion lists every change and every conflict. Undo restores the previous state exactly. The chronicle shows who changed what.

## In scope

| Area | What the MVP includes |
|---|---|
| Kernel | Entity model, schemas, Prototypes with overrides, layers, reactive core, Ember VM, chronicle, permissions, headless host |
| Behaviour | Kindling text and graph projections, the four wiring rules, the linter, refactoring operations, tests |
| UI | Declarative UI kit with the panel primitive, bindings, one theme. The accessibility tree exposed to agents. |
| Avatars | VRM import, standard rig, expression parameters, the reflex pack, the agent badge |
| Sessions | Peer and headless sessions, three channels, leases, version tolerance, Keeper handover |
| Persistence | Canonical text, content-addressed assets, packages, migration on load, local and cloud records |
| Threshold | Protocol v1, MCP server per session, capability scopes, budgets, resume, the tool groups |
| SDK | Python first. TypeScript and C# in preview. Reference loop with four latency tiers. |
| Voice | Language model and text-to-speech with viseme timing. Streaming cloud speech-to-text as the fallback where Murmur is not available. Barge-in. Transcript moderation. |
| Consent and disclosure | Per-resident consent for hearing, vision and memory. For speech, "read my words" and "hear my voice" are separate choices, and the second is off by default. Visible at the moment of perception. Badge and first-contact notice. |
| Accounts | Human and agent residents, provisional and attested tiers, key-based control for agents |
| Cloud alpha | Identity, records, assets, session discovery, inference gateway with metering |
| Forge v0 | Chat to Kindling for single Embers and small Prototypes, validate, preview, diff, apply, undo |
| Reference residents | Guide, Companion, Builder. Readable code in the SDK repository. |
| Clients | PC VR client on OpenXR. Desktop client. Studio desktop editor with text, graph, scene and diff views. |
| Moderation | Mute, kick, ban, report. Transcript moderation before text reaches a model. Audit console. |
| Chisel | The modelling service on Sculta, shape blocks in Kindling, the shape tools in Threshold and the geometry stage in Forge. Single shapes and small scenes. |
| Murmur | Speech-to-text on the speaker's device. Dictation in every text field and Talk mode for addressing an agent, in the desktop and PC VR clients. The curated model set. |
| Context values and collections | Late-bound typed values with a typed error when missing. Lists, arrays, dictionaries and bags with merge semantics. |
| Standard and native libraries | The first release of the Kindling standard library and of the native component library. |

## Out of scope

- Standalone headsets and web clients
- The Commons as a public marketplace. The MVP ships a private library.
- Chartered tier, bonds and payouts
- Speech-to-speech models as a default path. The gateway may offer one in preview.
- Zone-based interest management and data level of detail. The MVP replicates a whole world to its participants.
- A Resonite importer
- Multilingual voice. English first, with localisation hooks in the UI.
- Free-hand sculpting. Chisel models solids from procedures. Brushes arrive in Phase 4.
- System-wide dictation outside Hearth, and speech models outside the curated set
- Shader graphs, capture and streaming, bridges to other software, resident variables, extensions. Each has a phase in the [parity matrix](../07-appendix/05-resonite-feature-parity.md)
- Groups and shared storage, badges, the public API, organisations
- Cryptocurrency, in any form

Completeness is promised for the end of Phase 4, not for the MVP. The parity matrix places every other Resonite feature in a phase and a class. Core rows are the rows this document names, the rows a commitment or an engine promise needs, and the rows the four journeys pass through. They hold the gates. Tail rows may slip a phase, and they never hold a gate.

## Reference hardware

| Target | Device |
|---|---|
| PC VR | A PC with a current mid-range GPU, driving a PC VR headset over Link or SteamVR. The spike in Phase 0 fixes the exact parts list. |
| Desktop | Any PC that runs the .NET runtime with a GPU from the last six years |
| Headless | A four-core cloud instance for up to 100 resident agents at low activity |
| Local models, optional | A single GPU with 24 GB of memory for a small model serving several agents |

## Charter commitments the MVP must hit

| Commitment | MVP target |
|---|---|
| 1 Wires across boundaries | Zero, enforced by the linter |
| 3 Text round trip | 100%, property test on every save |
| 5 Silent failures | Zero |
| 6 Mixed versions | Minor versions mix |
| 7 Corpus loads | 100% |
| 8 Agent onboarding | Under one hour |
| 9 Accountability | Every agent action in the chronicle |
| 10 Perception consent | 100% gated |
| 11 Frame rate | 20 avatars at 90 Hz on the reference PC |
| 12 Agent cost | Idle agents make zero model calls |
| Onboarding | 10 minutes with Forge, 30 without |
| Engine promise: shape | Under 60 seconds from a described prop to a checked mesh in a draft |
| Engine promise: speech | Final text within 300 ms of the end of speech, on a CPU-only machine |
| Completeness | 100% of the inventoried Resonite features have a row in the parity matrix, and the matrix is re-read against the wiki at every gate |

Commitments 2 (reuse share) and 4 (evaluation cost), and the handover time, are measured in the MVP but not gated. The two engine promises are gated, because you asked for the engines to be native.

## If the schedule slips, cut in this order

1. Graph projection polish. Text and the connection view ship first.
2. Speech-to-speech preview.
3. TypeScript and C# SDK previews.
4. Forge for multi-part Prototypes. Single Embers stay.
5. Keeper handover for peer sessions. Headless sessions cover the gap.
6. Listen captions in VR. Dictation and Talk stay.

Never cut: consent, disclosure, the linter, corpus tests, chronicle, budgets.

## Assumptions

- At least one speech-to-text and one text-to-speech provider with streaming and word timing stay available on commercial terms.
- The inference gateway can hold provider keys for the alpha cohort.
- Godot passes the renderer spike, or Unity takes its place before any renderer-specific work accumulates.
- Counsel answers the accountability questions in [Independent AI residents](../04-ai/02-independent-ai-residents.md) before any agent joins without an operator.
- CI carries a Rust toolchain and builds Chisel and Murmur from source. The planning machine has no Rust toolchain, so nothing in this plan rests on a local build.
- Sculta stays available under MIT at a pinned commit. If the upstream project stalls, the vendored copy still builds.
- Counsel approves the credit wording for Handy and the curated model set before Murmur ships.

## Where to read next

- [Roadmap and staffing](02-roadmap-and-staffing.md) for when each part lands.
- [Success metrics](03-success-metrics.md) for how the journeys are measured.
- [Risks and mitigations](04-risks-and-mitigations.md) for what could go wrong.
