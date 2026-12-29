---
title: "Lessons learned"
volume: research
status: draft
version: "0.1"
updated: 2026-12-29
---

# Lessons learned

Every design decision in this document set should trace back to something that happened to Neos VR or Resonite. This document is the trace. It sorts the research into three tables, Keep, Fix and Avoid, each row carrying an evidence label and a link to the report or Hearth document behind it, and it closes with what the research could not establish. You get the arguments for every Hearth choice in one place, so you can challenge a decision by attacking its evidence. Labels follow the reports: [Verified] means the cited page was read, [Secondary] means community or press sources, [Inferred] means synthesis.

## Keep

What made Neos and Resonite worth imitating. Hearth preserves all of it.

| What | Evidence | Where it lives in Hearth |
|---|---|---|
| Everything is data | "A world is a tree of Slots. Each Slot holds a list of Components. Each Component has typed Members (fields)." The wiki calls this "the entire architecture" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | The entity tree in [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) |
| Building inside VR | The Scene Inspector exposes every slot, component and field live in-headset; Frooxius described it as "like being inside of Unity engine with your friends" [Verified for the tools, Secondary for the quote] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | The graph projection and connection view in the [behaviour system](../03-architecture/03-behaviour-system.md) |
| Networking, persistence and interoperability without code | "real-time networking, persistence and interoperability [are] a solid guarantee without any extra work involved" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Declared sync classes and packages in the same three architecture documents |
| Real-time collaboration | Multi-user node editing with shared cursors; Creator Jam collaboration "is commonplace", a "mad scientist lab" in the words of its founder [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | Layers, drafts and promotion in [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| Community events | Creator Jam, MMC and UniFesta produced over a thousand worlds through a gifting economy; Resonite carried "the same community or large core" forward [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | Funded as infrastructure in the [history](01-history-and-timeline.md) |
| The staged migration off Unity | PhotonDust, then Awwdio, then the process split; beta 2025.8.20.1298 shipped "massively improved framerate" without stranding content [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | The kernel-first split Hearth starts from in the [system overview](../03-architecture/01-system-overview.md) |

## Fix

Pain the platforms still carry, its root cause, and the Hearth answer. Each row links the document that owns the fix.

| Pain | Root cause | Hearth response | Where |
|---|---|---|---|
| Node spaghetti | Every value travels on a wire across 3D space; ProtoFlux's development codename was literally "Spaghett" [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | Embers with typed ports bind by declaration; wires exist only inside handler chains, and the linter fails any save that crosses a boundary | [Behaviour system](../03-architecture/03-behaviour-system.md) |
| Field-level references | "References point to fields (members), not components or slots", which the wiki ranks as "the #1 conceptual hurdle" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Relations are typed edges with declared kind, cardinality and lifecycle rule, backed by a reverse index | [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) |
| No memoization | ProtoFlux "doesn't memoize values and re-evaluates nodes even when inputs don't change" [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | A signals-first reactive core marks dirty inputs and evaluates only those; an idle graph costs zero | [Behaviour system](../03-architecture/03-behaviour-system.md) |
| No text form | Logic exists only as node graphs; the community language ProtoGraph compiles one way, from text to nodes [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | Kindling is the canonical text form; a property test asserts parse and print round-trip on every save | [Behaviour system](../03-architecture/03-behaviour-system.md) |
| UIX from raw primitives | Panels mean anchors, offsets and pixel math; bleed-through needs manual material fixes, layouts need "duplicate the canvas" workarounds, and the official tutorial is a stub [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | A declarative UI kit with a solved panel primitive, where curvature, attachment and input routing are data | [UI framework](../03-architecture/06-ui-framework.md) |
| Version lockout | The binary protocol "assumes that both clients have the same version of the code"; other sessions are "listed as incompatible" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Field IDs with protobuf discipline; unknown fields survive; clients within a major version join and degrade gracefully | [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| Content strandings | The Neos to Resonite migration hit format problems such as the "7zbson avatar import problem" [Secondary]; `neosdb://` asset URLs died with the cloud [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | A migration chain per schema version, a frozen corpus test as a release gate, and exportable records | [Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md) |
| Everything syncs to everyone | One sync model and one channel: every field change replicates to all participants; users reported lag at 6 to 8 avatars before August 2025 [Secondary] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | Three channels split by guarantee, zones with relevance sets, and data level of detail for far rooms | [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| Host leaves and the session ends | The starter is the host; a documented handover path: not found in the research [Verified absence] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Keeper handover in under five seconds, with headless and cloud session kinds that never need one | [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| Ownership stuck with absent users | Per-element control exists; finer ownership grants and a documented release path: not found [Verified absence] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | Ownership is a lease with a time to live, renewed by heartbeat, with a visible holder and an orphan policy | [Replication and sessions](../03-architecture/04-replication-and-sessions.md) |
| Silent failures | Non-async impulse chains "run entirely in one engine update, halting the engine until done", and a chain that stops simply stops; nothing reports it to the builder [Verified model, Inferred on the silence] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Typed errors with a code, a message and a source span; handlers can recover; failures land on the Ember's status and in the chronicle | [Behaviour system](../03-architecture/03-behaviour-system.md) |
| AI as an afterthought | Official stance: "We are not going to be implementing any content generative AI features officially; we won't stop others from doing so", so agents reach the platform only through mods such as FluxMcp and mcplink [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) | Threshold exposes any session as typed tools; agents hold independent accounts with charters and a trust ladder | [AI architecture overview](../04-ai/01-ai-architecture-overview.md) |
| Self-reported AI tags | The AI_GeneratedContent component depends on honest tagging: "Misuse or non-use of this component may result in the world getting a generic AI tag from the moderation team" [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | Disclosure by design: the agent badge is structural, consent is enforced by the kernel, and every agent action is in the chronicle | [Independent AI residents](../04-ai/02-independent-ai-residents.md) |

## Avoid

Business and governance mistakes. Each one is a fixed decision in Hearth, recorded rather than debated.

| Mistake | What happened | Hearth rule |
|---|---|---|
| Cryptocurrency | Valve forced the NCR token out of the Steam build after a temporary delisting; the community hardened against crypto and the dispute ended the team [Verified patch note, Secondary dispute] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | No cryptocurrency, in any form. Fixed. |
| One company's cloud as the only home for content | "Cloud Services Farewell" removed records, assets and listing at once; only local, LAN and VLAN play survived, and the Neos Archive project rescues what it can [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | The kernel and protocol are open source, anyone can run a host or a store, and the official cloud competes on service. Decision [0002: Open kernel and IP posture](../06-decisions/0002-open-kernel-and-ip-posture.md) |
| A creator and company split with no governance answer | An eighteen-month freeze, resignations on 24 April 2023, a closed Discord on 7 October 2023, and a community that had to start over without its accounts [Verified dates, Secondary narrative] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | Governance, licence and IP posture are written down before code exists, and the platform's name, protocol and formats are structured to survive an operator change |
| A multi-year feature freeze | The last Neos client patch shipped 10 November 2021; nothing followed for the life of the platform [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)) | Ship continuously. The corpus test gates every release, so shipping never strands content and freezing is never the safe choice |
| Documentation stubs for core systems | The UIX tutorial carries an official stub banner; no engine XML documentation ships beside the game DLLs; the local record database is encrypted with one readable collection name [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 03](../07-appendix/research-reports/03-local-neos-install-study.md)) | Specs are normative, schemas publish with the build, and records are documented and readable by the person who owns them |
| A protocol tied to code versions | Mismatched client versions are listed "incompatible" and cannot join at all [Verified] ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md)) | The wire speaks field IDs and schema fingerprints, so builds mix within a major version and the protocol evolves without breaking sessions |

## What the research could not establish

These gaps stay open. Each one is marked "not found" in the reports, and none of Hearth's targets depend on them.

- **Official user counts for Resonite.** Not found. SteamDB-derived figures, an all-time peak of about 1,307 concurrent players in October 2023 and recent monthly averages of 150 to 200, are [Secondary]; the May 2024 community survey had 2,579 responses [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- **Benchmarks for the Splittening.** Not found. The wiki page names no numbers; claims such as "massively improved framerate" are qualitative [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- **A FrooxEngine source licence.** Not found. The engine is closed and no view-only mirror exists [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- **macOS and Vision Pro support.** Not found in official sources; only a community DLL-patch project surfaces in search results [Secondary] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- **A trademark policy.** Not found on any official Resonite page [Verified absence] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- **Smaller gaps.** A paid "Neos+" subscription tier: not found. Opus codec use on the Neos-era primary pages: not found. A dedicated ChatGPT or LLM mod for Neos: not found. Verified 2026 Resonite version numbers: not found, though wiki activity through December 2026 is confirmed [Verified] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).

Where a baseline needs a number and the research has none, the [10x charter](../02-vision/03-the-ten-x-charter.md) marks it qualitative and sends Phase 0 to measure it.

## Where to read next

- [The 10x charter](../02-vision/03-the-ten-x-charter.md) - turns the Fix column into measured commitments.
- [Prior art: clean platforms](05-prior-art-clean-platforms.md) - the designs Hearth borrows mechanisms from.
- [MVP definition](../05-product/01-mvp-definition.md) - which fixes the first release must include.
