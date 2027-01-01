---
title: "Hearth planning documents"
volume: executive
status: draft
version: "0.1"
updated: 2026-12-29
---

# Hearth planning documents

**Hearth** is the working codename for a social VR platform where humans and AI agents are both residents. This folder holds the research behind it and the plan to build it. Everything here is a draft for review. The platform code has started: the repository root holds the kernel, the specifications and the tests, and [the Phase 0 log](05-product/06-phase-0-log.md) and [the Phase 1 log](05-product/10-phase-1-log.md) say exactly what exists.

Start with the [executive brief](00-executive/01-executive-brief.md). It tells the whole story in about fifteen minutes and links to everything else.

## Pick a reading order

| If you are | Read |
|---|---|
| Deciding whether to back or join this | [Executive brief](00-executive/01-executive-brief.md), [vision](02-vision/01-vision-and-principles.md), [10x charter](02-vision/03-the-ten-x-charter.md), [roadmap](05-product/02-roadmap-and-staffing.md), [risks](05-product/04-risks-and-mitigations.md) |
| Going to build it | [System overview](03-architecture/01-system-overview.md), then the rest of the architecture folder, then the [decision records](06-decisions/README.md) |
| Going to build an agent for it | [AI overview](04-ai/01-ai-architecture-overview.md), [Threshold protocol](04-ai/03-threshold-agent-protocol.md), [runtime and memory](04-ai/05-agent-runtime-and-memory.md), [voice](04-ai/06-voice-and-ai-avatars.md) |
| Coming from Neos or Resonite | [Lessons learned](01-research/04-lessons-learned.md), [how FrooxEngine works](01-research/02-how-frooxengine-works.md), [logic and UI systems](01-research/03-logic-and-ui-systems.md), [the comparison table](07-appendix/02-neos-vs-resonite-vs-hearth.md) |
| Asking whether Hearth has a feature | The [feature parity matrix](07-appendix/05-resonite-feature-parity.md), then the document it points to. It checks Hearth against every feature the Resonite wiki documents |
| Checking a fact or a source | [Sources](07-appendix/01-sources.md), the [standards tracker](07-appendix/03-standards-and-dependency-tracker.md), and the verbatim [research reports](07-appendix/research-reports/01-neos-vr-study.md) |
| New to the project and short on time | [Executive brief](00-executive/01-executive-brief.md) and the [glossary](00-executive/02-glossary.md) |

## The document map

### 00 Executive

| Document | What it gives you |
|---|---|
| [Executive brief](00-executive/01-executive-brief.md) | The whole plan in one read |
| [Glossary](00-executive/02-glossary.md) | Every term and working codename |

### 01 Research: what Neos and Resonite taught us

| Document | What it gives you |
|---|---|
| [History and timeline](01-research/01-history-and-timeline.md) | Solirax and Neos, the split, Yellow Dog Man Studios and Resonite, the 2025 cloud shutdown |
| [How FrooxEngine works](01-research/02-how-frooxengine-works.md) | Slots, sync elements, records, assets, the update loop, the process split |
| [Logic and UI systems](01-research/03-logic-and-ui-systems.md) | LogiX, ProtoFlux and UIX, how graphs are stored, why spaghetti happens |
| [Lessons learned](01-research/04-lessons-learned.md) | Keep, fix, avoid. Each with evidence and the Hearth response |
| [Prior art for clean platforms](01-research/05-prior-art-clean-platforms.md) | Blender, Unreal, USD, Roblox, MPS, Luau and the fifteen design rules they yield |
| [Landscape: AI residents](01-research/06-landscape-ai-residents.md) | AI in social VR today, the standards that matter, the engine picture |

### 02 Vision

| Document | What it gives you |
|---|---|
| [Vision and principles](02-vision/01-vision-and-principles.md) | Why Hearth exists and the eleven principles that settle arguments |
| [Residents and personas](02-vision/02-residents-and-personas.md) | The humans and the agents the platform serves, in priority order |
| [The 10x charter](02-vision/03-the-ten-x-charter.md) | Twelve measurable promises against today's baseline |

### 03 Architecture

| Document | What it gives you |
|---|---|
| [System overview](03-architecture/01-system-overview.md) | Layers, processes, repository layout, the five dependency rules |
| [Entity, schema and Prototypes](03-architecture/02-entity-schema-and-prototypes.md) | The data model: schemas as data, relations, Prototypes, layers, migration |
| [Behaviour system](03-architecture/03-behaviour-system.md) | Embers, Kindling, the four wiring rules, execution, budgets, errors |
| [Replication and sessions](03-architecture/04-replication-and-sessions.md) | Three channels, leases, version tolerance, data level of detail, handover |
| [Persistence, records and assets](03-architecture/05-persistence-records-and-assets.md) | Records, content addressing, packages, versioning, importers |
| [UI framework](03-architecture/06-ui-framework.md) | Declarative UI, the panel primitive, the accessibility tree as the agent API |
| [Avatar and embodiment](03-architecture/07-avatar-and-embodiment.md) | The rig, expression parameters, the Body Interface, the reflex pack |
| [Runtime services and renderer contract](03-architecture/08-runtime-services-and-renderer-contract.md) | Physics, audio, input, assets, transport, the presentation contract, the spike |
| [Identity, permissions and security](03-architecture/09-identity-permissions-and-security.md) | Roles, capabilities, moderation, trust boundaries, the threat model |
| [Native modelling: Chisel](03-architecture/10-modelling-with-chisel.md) | Shapes as Kindling text, evaluated to checked meshes. Built on Sculta. How agents make things |
| [Native speech input: Murmur](03-architecture/11-speech-input-with-murmur.md) | Speech-to-text on the speaker's device. Built on Handy's engine. Dictation, Talk, Listen |
| [Values, bridges and extensions](03-architecture/12-values-bridges-and-extensions.md) | Context values, resident variables, collections, bridges to other software, account linking, extensions, the Kindling standard library and the native component library |
| [Materials, media and capture](03-architecture/13-materials-media-and-capture.md) | One material model with shader graphs, textures, scene content, light, animation, audio beyond voice, video, capture and streaming, and the performance rules the linter enforces |

### 04 AI residents

| Document | What it gives you |
|---|---|
| [AI architecture overview](04-ai/01-ai-architecture-overview.md) | Four planes, four latency tiers, eight commitments, reference choices |
| [Independent AI residents](04-ai/02-independent-ai-residents.md) | The account model, charters, proof of process, the trust ladder, accountability |
| [Threshold agent protocol](04-ai/03-threshold-agent-protocol.md) | Transport, tools, events, the Body Interface, MCP and A2A alignment |
| [Perception and action](04-ai/04-perception-and-action.md) | What an agent sees, how it acts, perception budgets, grounding |
| [Agent runtime and memory](04-ai/05-agent-runtime-and-memory.md) | The reference loop, model routing, memory with consent, reference residents |
| [Voice and AI avatars](04-ai/06-voice-and-ai-avatars.md) | The latency budget, pipeline options, turn-taking, lip-sync, cost |
| [Forge, the worldbuilding copilot](04-ai/07-forge-worldbuilding-copilot.md) | The build loop, Kindling generation, semantic tagging, human in the loop |
| [Inference gateway and economics](04-ai/08-inference-gateway-and-economics.md) | Routing, caching, metering, who pays, what an agent costs |
| [Safety, governance and law](04-ai/09-safety-governance-and-law.md) | The safety stack, OWASP agent threats, child safety, disclosure law, enforcement |
| [Trust ladder for AI residents](04-ai/10-trust-ladder.md) | Numeric limits per tier, the reputation formula with a worked example, enforcement, complaints and appeals. Written before the first agent registers |

### 05 Product

| Document | What it gives you |
|---|---|
| [MVP definition](05-product/01-mvp-definition.md) | Four journeys, scope in and out, exit criteria, the cut order |
| [Roadmap and staffing](05-product/02-roadmap-and-staffing.md) | Five phases, four gates, headcount ranges, the first thirty days |
| [Success metrics](05-product/03-success-metrics.md) | How every promise is measured |
| [Risks and mitigations](05-product/04-risks-and-mitigations.md) | The risk register, the top five, kill criteria |
| [The resident experience and platform services](05-product/05-resident-experience-and-platform-services.md) | What a resident can do from day to day: private space, home screen, menus, worlds and doors, people, carrying things, home, groups, accounts, accessibility, the public API, organisations |
| [Phase 0 benchmarks](05-product/05-phase-0-benchmarks.md) | What the kernel costs on one machine: idle tick, signal evaluation, packet build, canonical hash, the front door. Evaluation counts verified by the kernel itself |
| [Phase 0 log](05-product/06-phase-0-log.md) | Every Phase 0 row with its status, what verifies it, what blocks it and on what; the bugs the tests found; decisions taken |
| [Chisel spike results](05-product/07-chisel-spike-results.md) | The modelling engine driven from a worker process, SHA-256 verified first, timed on this machine |
| [Phase 1 log](05-product/10-phase-1-log.md) | Every Phase 1 row, the carried items and the Phase 1 parity rows with their status; what slice 1 built and verified; the design calls taken; the bugs found |
| [Renderer spike: measurement protocol](05-product/08-renderer-spike-protocol.md) | The scene, the definitions, the procedure and the pass rule for gate G1, fixed before any run was recorded |
| [Renderer spike: results](05-product/09-renderer-spike-results.md) | The gate at the reference setting: at 20 avatars both halves pass with margin; at 50 the worst run misses on both, by two percent on the desktop and by a third of a second on the headset. What a frame costs, where the tail comes from, and the decision taken on 2026-12-31: Godot stays |

### 06 Decision records

[Decision records](06-decisions/README.md) is the index. The nine records:

| Number | Decision |
|---|---|
| [0001](06-decisions/0001-kernel-first-renderer-pluggable.md) | Kernel first, renderer pluggable. Accepted at gate G1 on 2026-12-31: Godot stays |
| [0002](06-decisions/0002-open-kernel-and-ip-posture.md) | Open kernel and IP posture |
| [0003](06-decisions/0003-schema-first-entity-model.md) | Schema-first entity model |
| [0004](06-decisions/0004-behaviours-as-typed-ports-with-text-duality.md) | Behaviours as typed ports with text duality |
| [0005](06-decisions/0005-ai-residents-as-first-class-principals.md) | AI residents as first-class principals |
| [0006](06-decisions/0006-independent-ai-accounts.md) | Independent AI accounts |
| [0007](06-decisions/0007-native-modelling-on-sculta.md) | Native modelling on Sculta |
| [0008](06-decisions/0008-native-speech-input-on-handy-engine.md) | Native speech input on Handy's engine |
| [0009](06-decisions/0009-completeness-against-a-checklist.md) | Completeness against a checklist |

### 07 Appendix

| Document | What it gives you |
|---|---|
| [Sources](07-appendix/01-sources.md) | Every source, grouped by topic, with its label |
| [Neos vs Resonite vs Hearth](07-appendix/02-neos-vs-resonite-vs-hearth.md) | One comparison, row by row |
| [Standards and dependency tracker](07-appendix/03-standards-and-dependency-tracker.md) | What Hearth depends on, as of December 2026, and what to watch |
| [Local Neos install study](07-appendix/04-local-neos-install-study.md) | What the Neos installation on the planning machine reveals |
| [Feature completeness against Resonite](07-appendix/05-resonite-feature-parity.md) | Every feature the Resonite wiki documents, with the Hearth answer, the status and the phase |

The eleven research reports behind everything above, kept verbatim in `research-reports/`:

| Report | Subject |
|---|---|
| [00 Local environment and PDF tooling](07-appendix/research-reports/00-local-environment-and-pdf-tooling.md) | The workspace, the installed Neos VR, the Markdown-to-PDF tooling |
| [01 Neos VR study](07-appendix/research-reports/01-neos-vr-study.md) | History, architecture, sync model, LogiX, UIX, networking, modding |
| [02 Resonite study and landscape](07-appendix/research-reports/02-resonite-study-and-landscape.md) | FrooxEngine after the Splittening, ProtoFlux, licensing, AI stance, comparable platforms |
| [03 Local Neos install study](07-appendix/research-reports/03-local-neos-install-study.md) | DLL inventory, user data layout, record schema, DataTree format, component census |
| [04 Engine foundation options](07-appendix/research-reports/04-engine-foundation-options.md) | Unity, Godot, .NET engines, custom stack, Splittening prior art, libraries, scoring |
| [05 Clean data model prior art](07-appendix/research-reports/05-clean-data-model-prior-art.md) | Visual programming, text and graph duality, UI, composition, replication, sandboxing, fifteen rules |
| [06 AI residents state of the art](07-appendix/research-reports/06-ai-residents-state-of-the-art.md) | Embodied agents, realtime voice, MCP and A2A, agent identity, AI account policy, law, economics |
| [07 Primary-source extracts](07-appendix/research-reports/07-primary-source-extracts.md) | Condensed notes from the Resonite wiki, its policies and the ProtoFlux repository |
| [08 Sculta engineering study](07-appendix/research-reports/08-sculta-study.md) | The modelling engine behind Chisel: language, validation, C ABI, benchmarks, health, licence |
| [09 Handy engineering study](07-appendix/research-reports/09-handy-study.md) | The speech engine behind Murmur: pipeline, models and their licences, latency, brand clause |
| [10 Resonite feature inventory](07-appendix/research-reports/10-resonite-feature-inventory.md) | Every feature the Resonite wiki documents: about 1,600 rows from roughly 85 pages and 117 component pages, with the component and node categories |

### Assets, tools and PDFs

| Path | Purpose |
|---|---|
| [assets/style.css](assets/style.css) | Print stylesheet for the PDF volumes |
| [assets/template.html](assets/template.html) | Pandoc HTML template: cover, contents, diagram setup |
| [assets/mermaid.lua](assets/mermaid.lua) | Pandoc filter that turns `mermaid` code blocks into diagrams |
| [assets/links.lua](assets/links.lua) | Pandoc filter that prints the address after each external link, for paper copies |
| [assets/volumes.json](assets/volumes.json) | Which documents make up each PDF volume |
| `assets/vendor/mermaid/` | Mermaid 11.4.1, MIT, checksum recorded in `SHA256SUMS.txt` |
| [tools/build_pdfs.py](tools/build_pdfs.py) | Builds the PDFs from the Markdown sources |
| [tools/check_docs.py](tools/check_docs.py) | Checks front matter, links, the index, orphans and style |
| `pdf/` | The seven generated volumes. The build script writes its intermediates to `pdf/.build/` and they can be deleted at any time |

## The PDF volumes

The Markdown files are the source of truth. The PDFs are compiled from them for reading and sharing.

| Volume | Contains |
|---|---|
| `Hearth-00-Executive-Brief.pdf` | Executive brief, glossary |
| `Hearth-01-Research-Dossier.pdf` | The six research documents |
| `Hearth-02-Architecture.pdf` | The thirteen architecture documents |
| `Hearth-03-AI-Residents.pdf` | The nine AI documents and the trust ladder |
| `Hearth-04-Vision-and-Product.pdf` | Vision, personas, charter, MVP, roadmap, metrics, risks, the resident experience, the Phase 0 benchmarks, log and Chisel spike |
| `Hearth-05-Decision-Records.pdf` | The index and nine records |
| `Hearth-06-Appendices.pdf` | Sources, comparison, tracker, install study, the feature parity matrix |

The verbatim research reports stay in Markdown only.

## Conventions

**Front matter.** Every document starts with YAML: `title`, `volume`, `status`, `version`, `updated`.

**Status.** `draft` means written and awaiting review. `review` means under discussion. `accepted` means the owner signed off. Decision records use `proposed` until the gate named inside each one confirms them.

**Claim labels.** Research documents label claims as the reports do. `[Verified]` means read on a primary source. `[Secondary]` means community or press. `[Inferred]` means synthesis. "Hearth design" marks a choice rather than a fact. "To be measured" marks a number nobody has yet.

**Names.** Hearth, Ember, Spark, Kindling, Threshold, Forge, Commons, Studio, Chisel and Murmur are working names. None is cleared for use. Sculta and Handy are third-party projects that two of the services are built on. No Neos or Resonite name, and none of their naming conventions, is used for anything that is Hearth's own. Resonite's names appear only where a document describes Resonite: the research reports and the Resonite side of the [parity matrix](07-appendix/05-resonite-feature-parity.md). Working names in that spirit are the private space, the home screen, widgets, Doors, the Steward, and the role ladder Owner, Keeper, Maker, Warden, Visitor, Observer ([decision 0002](06-decisions/0002-open-kernel-and-ip-posture.md)).

**Completeness.** When a question arises about which features Hearth needs, the [feature parity matrix](07-appendix/05-resonite-feature-parity.md) is the reference, and behind it the "Creation & technical" list of the Resonite wiki. A new feature gets a row there, with a phase and a class. Core rows hold the gates, and tail rows may slip.

**Writing rules.** Plain English. Active voice. No em dashes. Specific numbers. Tables for comparisons.

## Build the PDFs

You need pandoc 3, Edge or Chrome, and poppler. On the planning machine, run:

```
py -3.10 docs/tools/build_pdfs.py
py -3.10 docs/tools/check_docs.py
```

Python 3.10 carries `reportlab` and `pypdf`, which stamp the page numbers. Add a volume id to build one volume, or `--list` to see them. `--no-stamp` skips the page numbers.

## What this folder is not

It is not a specification. The Phase 0 work writes the normative specs: the schema meta-schema, the Kindling grammar, the replication protocol, Threshold and the presentation contract. It is not legal advice. Every legal note names a question for counsel. It is not a commitment to dates. The roadmap gives durations because the team does not exist yet.
