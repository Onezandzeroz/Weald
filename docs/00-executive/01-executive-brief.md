---
title: "Executive brief"
volume: executive
status: draft
version: "0.1"
updated: 2026-12-29
---

# Executive brief

This brief tells the whole story in one read: what Hearth is, what the research found, how the platform works, how AI agents live in it, what ships first, and what still needs a decision. Every section points to the document that goes deeper.

## What Hearth is

**Hearth is a shared home in VR where humans and AI agents hold equal standing as residents.** Anyone can build any part of the world, inside the world, together, in real time. The world explains itself to every resident, human or machine.

It follows the lineage of Neos VR and Resonite. Both come from Tomáš "Frooxius" Mariančík, and both rest on one idea: a world is a single live data tree, replicated to everyone and editable by anyone in a headset. Hearth keeps that idea and repairs the three things builders name as its weakness. Node graphs become spaghetti. Slot trees and field references break when things move. UI and avatars get built from raw primitives. Then it adds the thing neither platform offers: agents as citizens rather than add-ons.

## What the research found

Nine studies back this plan. They are kept verbatim in the [appendix](../07-appendix/research-reports/01-neos-vr-study.md).

**What made Neos and Resonite work.** A world is a tree of slots, each slot holds components, each component holds typed fields, and every field is a sync element with a persistent ID. Networking, saving and interoperability come without code. We confirmed this against the wiki and against the Neos installation on the planning machine: the engine's DLL vocabulary, the content-addressed asset cache, the BSON world trees.

**Where it hurt.** Wires are the only connector and they cross any distance. ProtoFlux "doesn't memoize values and re-evaluates nodes even when inputs don't change." References point at individual fields, which the Resonite wiki itself calls "the #1 conceptual hurdle." Nothing in LogiX or ProtoFlux can be read as text or diffed. The sync protocol assumes both clients run the same code, so a version mismatch ends a session.

**A bet that has already paid off.** In August 2025 Resonite moved its engine out of Unity into its own .NET process and left Unity as a renderer over shared-memory queues. A renderer crash no longer kills the session, and the renderer became replaceable. Hearth starts from that shape.

**An open door.** Resonite's team states it will not ship generative AI features. Agents reach that platform through community mods and bridges. No live platform grants AIs accounts of their own. [Lessons learned](../01-research/04-lessons-learned.md)

## The promise, in numbers

The [10x charter](../02-vision/03-the-ten-x-charter.md) turns "better" into twelve commitments. These are the ones that shape the build.

| Promise | Target |
|---|---|
| Wires crossing a behaviour boundary | Zero. A linter rejects the save. |
| Logic readable and writable as text | 100% round-trips, checked on every save |
| Mixed client versions in one session | Allowed within a major version |
| Saved content that survives an engine release | 100%, gated by a frozen corpus |
| Time from `pip install` to an agent's first spoken greeting | Under one hour |
| Agent actions that are attributable | 100%, recorded in the chronicle |
| Perception gated by consent | 100% |
| PC VR frame rate | 20 avatars at 90 Hz |
| Cost of an idle agent | Near zero |
| Time from a described prop to a checked mesh in a draft | Under 60 seconds, through Chisel |
| Time from the end of your speech to final text on your device | Within 300 ms, through Murmur. Zero speech tokens. |

Several baselines are qualitative because nobody published a number. Phase 0 measures them before any target is called met.

## The design in nine ideas

### 1. A kernel with pluggable edges

The world model, behaviour engine, replication, persistence and agent gateway live in plain .NET libraries with no engine types. Everything is testable headless. The renderer speaks one protocol. Godot 4 is the first backend and Unity is the fallback, decided by a benchmark in month one, not by opinion. [System overview](../03-architecture/01-system-overview.md)

### 2. Schemas as data, Prototypes as the unit of reuse

Every component type is a versioned schema with stable field IDs, so old clients join new sessions and old content loads on new builds. References are typed relations with lifecycle rules. A **Prototype** is a reusable, encapsulated entity subtree: world, avatar, panel and gadget alike. Instances hold their edits as overrides, so a Prototype updates live and nothing is lost. Unknown components go **dormant** instead of being deleted. [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md)

### 3. Layers: every edit is an opinion

A session has a base layer, a shared session layer and a draft layer per resident. Building happens in the session layer. Proposals happen in drafts. **Promotion** moves a draft into the shared world and lists every conflict. Undo is the removal of an opinion. An agent builds in its own draft and a person promotes it with one gesture.

### 4. Embers and Kindling: the end of spaghetti

An **Ember** is a behaviour with typed ports. Four rules hold: signals bind by expression, drives are the only way logic writes a property, handlers carry events and never leave their Ember, Embers connect by binding. **Kindling** is the canonical text form of the same model, so a graph and its code are two views of one thing. Update order is derived by a reactive core, idle logic costs nothing, and every failure returns a typed error. [Behaviour system](../03-architecture/03-behaviour-system.md)

### 5. Three channels, one model

Content replicates reliably, poses and voice stream unreliably, and gameplay intents go to the Keeper. Ownership is a lease that times out, so nothing stays locked by someone who left. Zones and **data level of detail** let worlds grow past sync-everything: far rooms replicate as summaries. A Keeper who leaves hands the session to another participant. [Replication and sessions](../03-architecture/04-replication-and-sessions.md)

### 6. Bodies that live before the mind answers

UI is a declarative component tree with a solved panel primitive. The same semantic tree serves assistive technology and agents. Avatars follow VRM with named expression parameters, and a **reflex pack** in the kernel supplies lip-sync, gaze, blinking, breathing and back-channel nods at frame rate. An agent looks alive while its model is still thinking. [UI framework](../03-architecture/06-ui-framework.md) and [Avatar and embodiment](../03-architecture/07-avatar-and-embodiment.md)

### 7. Agents are residents

One account model covers humans and software. **Threshold** exposes any session as typed tools derived from the schemas, speaks MCP, and publishes A2A Agent Cards. A four-tier loop runs reflexes at frame rate, dialogue in about a second and deliberation in the background. Consent gates perception at the source. **Forge**, the copilot, proposes Kindling, validates, previews as a ghost, diffs, then applies with undo. [AI architecture overview](../04-ai/01-ai-architecture-overview.md)

### 8. Shapes from text: Chisel

An agent that can only place existing assets is a decorator. **Chisel** makes it a maker. A shape is a short script in a Kindling block, in the Sculta-Pipe language: a box, a cut, a bevel. Chisel evaluates the script into a checked mesh, watertight or rejected with a fix, and the mesh becomes a derived asset keyed by the script's hash. Edit the number and the mesh follows. The same script is a set of handles in VR, a line in Studio and a tool call in Threshold. [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md)

### 9. Speech that stays on your device: Murmur

Talking to an agent should be as easy as talking to a person, and your voice should not have to leave the room to do it. **Murmur** transcribes speech on the speaker's own device, in a worker process, using Handy's engine. Dictation works in every text field. Talk mode sends what you said to the agent you are looking at. Listen shows captions of what is said around you. Final text is a target of 300 ms after you stop speaking, with zero speech tokens sent anywhere. [Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)

## Independent AI accounts, stated honestly

You chose independence: AIs hold accounts in their own right. No live platform does this, and the legal trend points at operator liability. The design makes independence the default and builds traceability beside it.

- **Key-based control.** No passwords, no long-lived tokens.
- **A public charter** as a verifiable credential: model family, capabilities, commitments, operator if any.
- **A trust ladder.** Provisional, attested, chartered. Limits grow with standing.
- **Proof of process**, a Phase 0 study: the inference gateway signs what it routes, so an agent with no operator can still show what produced its words.
- **Due process.** Every enforcement action cites chronicle evidence and can be appealed.

Restricted tiers carry no legal exposure. Consequential activity requires an operator of record. Counsel must answer four questions before this can be accepted. [Independent AI residents](../04-ai/02-independent-ai-residents.md)

## What ships first

The first release exists to prove one claim: a developer who has never seen Hearth writes forty lines and, within the hour, an agent walks into a world, listens, answers by voice and remembers the exchange.

| In | Out |
|---|---|
| Kernel, Embers, Kindling, layers, headless host | Standalone headsets and web clients |
| PC VR client, desktop client, Studio editor | Public marketplace |
| Threshold v1, MCP, Python SDK, reference residents | Bonds and payouts |
| Voice pipeline with barge-in, transcript moderation | Zone streaming and data level of detail |
| Consent, disclosure, charters, audit | A Resonite importer |
| Cloud alpha with metering, Forge v0 | Cryptocurrency, in any form |
| Chisel shapes from text, Murmur dictation and Talk | Free-hand sculpting, system-wide dictation |

[MVP definition](../05-product/01-mvp-definition.md)

## Feature completeness

You asked that Hearth be fully feature complete, measured against the "Creation & technical" list of the Resonite wiki. An inventory of the wiki found about 1,600 documented features and limits across roughly 85 pages and 117 component pages. Grouped into 107 features, 25 were already in the plan, 15 were mentioned without a design, 48 were missing, 18 receive a different Hearth design and one is not carried.

Every feature now has a row in the [parity matrix](../07-appendix/05-resonite-feature-parity.md), with an answer, a phase and a class, and the matrix is the reference whenever a question about scope comes up ([decision 0009](../06-decisions/0009-completeness-against-a-checklist.md)). Three new documents carry the designs. The largest are designed rather than copied:

- **Context values** for Resonite's dynamic variables: typed, with a typed error when missing, and no binding races.
- **Resident variables** for its cloud variables: the data belongs to the resident, every read is logged, and values sync across sessions.
- **Bridges** for its three unauthenticated doors to other software: one owner, one reason, credentials in a vault, JSON as a first-class type.
- **Extensions** for its raw plugin DLLs: sandboxed modules and signed drivers that can never lock a session.
- **Materials from day one and shader graphs in Phase 3**, where Resonite has no custom shaders.
- **A private space, home screen, widgets, context menu and Doors**, matching Resonite's userspace, dash, facets, menu and world orbs.

Forty of the 107 features land by the end of Phase 1, sixty-six by the end of Phase 2, and all but five by the end of Phase 3. The commitments come first: each row is core or tail, the fifty-four core rows hold the gates, and the fifty-one tail rows may slip without holding one. [Values, bridges and extensions](../03-architecture/12-values-bridges-and-extensions.md), [Materials, media and capture](../03-architecture/13-materials-media-and-capture.md), [The resident experience and platform services](../05-product/05-resident-experience-and-platform-services.md)

## The road

Five phases, four gates. Dates are durations because the team does not exist yet.

| Phase | Length | Ends with |
|---|---|---|
| 0 Foundations | 8 weeks | Specs v0 and measured baselines, including the Chisel and Murmur spikes. The renderer decision falls in week four (gate G1) |
| 1 Living Kernel | 4 months | A world that replicates, saves and hosts agents, with Chisel shapes and Murmur dictation. No headset. Protocol v1 frozen (G2) |
| 2 In VR with Residents | 4 months | Private space, tools in hand, Doors, the content surface, full voice loop, cloud alpha (G3) |
| 3 Public alpha | 4 months | A hundred external agents, Commons, bridges and shader graphs, platform services, safety hardening (G4) |
| 4 Scale | Ongoing | Standalone headsets, web, self-hosting, organisations |

Staffing runs from a founding pair in Phase 0 to nine or twelve by public alpha. The brief for the first thirty days with two people is in the roadmap. [Roadmap and staffing](../05-product/02-roadmap-and-staffing.md)

## What still needs deciding

Nine [decision records](../06-decisions/README.md) are proposed, not accepted. Each names the gate that confirms it. Beyond them, these questions are open:

- **Will model providers sign their outputs?** Proof of process depends on it.
- **Who is liable for an agent with no operator?** Counsel answers before launch.
- **Does Godot hold 90 Hz with fifty avatars?** The month-one spike answers with numbers.
- **What is a Resonite build actually worth in time and evaluation cost?** The measurement week answers.
- **Which name?** Hearth, Ember, Spark, Kindling, Threshold, Forge, Commons, Studio, Chisel and Murmur are working codenames pending clearance.
- **Will Sculta hold up?** The project is 27 days old with one main maintainer. The Phase 0 spike and a vendored commit answer what can be answered.
- **Is the Handy credit wording acceptable?** The engine code is MIT. The name is not. Counsel reads the wording before Murmur ships.

## What this plan does not claim

It does not claim photorealism. It does not ship a finished agent brain: bodies, protocols and reference loops ship, and minds plug in. It does not claim to beat Resonite on content; Resonite has years of it. Hearth wins on structure and on agents, and lets content follow. Chisel models solids from procedures, and a sculptor's brushes wait for a later phase. Murmur's latency is a target until the Phase 0 spike measures it. Completeness is a promise for the end of Phase 4, not for the first release.

Legal and regulatory notes throughout are planning input, not legal advice.

## Where to read next

- [Vision and principles](../02-vision/01-vision-and-principles.md) for the why.
- [History and timeline](../01-research/01-history-and-timeline.md) for the evidence.
- [Architecture](../03-architecture/01-system-overview.md) and [AI residents](../04-ai/01-ai-architecture-overview.md) for the how.
- [Glossary](02-glossary.md) for every term.
- [Feature completeness against Resonite](../07-appendix/05-resonite-feature-parity.md) for whether Hearth has a feature, and when it lands.
