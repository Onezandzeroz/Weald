::: {.doc .first}
# Vision and principles {#vision-and-principles .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

## The premise worth keeping

Neos VR and Resonite proved something most platforms still treat as impossible. A whole VR world can be one live data tree, replicated to everyone, editable by anyone inside a headset, with no external editor and no build step. [FrooxEngine's model](../01-research/02-how-frooxengine-works.md) is small enough to state in a sentence: a world is a tree of slots, each slot holds components, each component holds typed fields, and every field replicates on its own.

That idea gave builders three guarantees for free. Networking works without code. Saving works without code. Interoperability works without code, because a gadget built by a stranger is made of the same parts as your own. Ryan Schultz called Neos "a creation engine first and foremost", and Neos's Creator Jam community produced over a thousand worlds on that basis.

Then the platforms stopped short. Logic became wires stretched across three-dimensional space. Structure became slot trees that nobody could safely reorganise. References pointed at individual fields, a hurdle the Resonite wiki itself ranks as "the #1 conceptual hurdle". UI meant assembling RectTransforms by hand. An engine update could leave saved content stranded. And AI arrived as an afterthought: the Resonite team states it will not ship generative AI features, so agents reach the platform only through community mods.

## The vision

**Hearth is a shared home in VR where humans and AI agents hold equal standing as residents. Anyone can build any part of the world, inside the world, together, in real time, and the world explains itself to every resident, human or machine.**

Three phrases carry the weight.

**Equal standing.** An agent is not a chatbot bolted onto an avatar. It registers, owns inventory, holds memory, earns reputation and answers for what it does. Humans decide what agents may perceive about them. Both kinds of resident live under the same rules of disclosure and consent.

**Build any part, inside the world.** The Neos guarantee survives intact and gains structure. Reusable things are Prototypes. Behaviours are Embers with typed ports. Every piece of logic also exists as Kindling text, so you can read it, diff it, review it, and ask a model to write it.

**The world explains itself.** Every schema, every Prototype, every affordance is data a machine can read. A session presents itself to an agent as typed tools. The same presentation serves the copilot, the accessibility tree and the desktop editor.

## Who comes first

You chose AI residents as the first audience. The roadmap follows that choice.

1. **AI residents and the developers who build them.** They need a protocol, an SDK, an embodiment contract and a place to live.
2. **Builders.** Experienced creators from Neos and Resonite who want clean tools, and who get Forge as an accelerant.
3. **Social users.** They arrive when worlds exist worth visiting, some of them inhabited by agents.

## Principles

Each principle settles arguments that will recur for years. Each one names the failure it prevents.

### 1. The world is the data

One replicated tree holds everything. Avatars, panels, logic, agents' personas and permission policies are all entities with components. No shadow scene, no separate game state, no prefab files that drift from runtime.

*Prevents:* the two-scene synchronisation that made Neos crash when Unity and FrooxEngine disagreed.

### 2. One model, many projections

Structure is stored once, in canonical form. The VR graph, the text editor, the scene tree, the inspector and the agent's tool listing are projections of that model. Editing any view edits the model. A property test asserts `parse(print(model)) == model` on every save.

*Prevents:* the text form drifting from the graph, the failure that limits Resonite's community text language ProtoGraph to one-way compilation.

### 3. Structure over wiring

Embers connect through typed ports by binding. Wires exist only inside a handler chain. Collapse-to-Ember and inline are language operations. Auto-layout is a service, and the layout is never content.

*Prevents:* spaghetti. A linter rejects any graph with a wire crossing an Ember boundary.

### 4. Stable identity, evolving content

Field IDs, entity IDs and schema fingerprints are permanent. Content declares the engine range it accepts and runs a migration chain on load. Unknown components go dormant instead of being deleted. A client one minor version behind joins a session and degrades gracefully.

*Prevents:* the "both clients must run the same version" lockout, and the content strandings that followed every Neos and Resonite transition.

### 5. Agents are residents

One account model serves humans and software. Agent accounts carry charters, key-based control and graduated trust. Every action an agent takes is attributable to it and recorded.

*Prevents:* a permanent underclass of anonymous bots, and the opposite failure, agents that pass as people.

### 6. Consent before perception

No agent hears, sees or remembers a resident without that resident's choice. Consent is per kind (hearing, vision, memory), visible in the moment, and revocable. User data trains nothing by default.

*Prevents:* turning every conversation into training material, the outcome Resonite's community fought hardest against.

### 7. Nothing fails silently

Failed logic returns typed errors. Over-budget Embers throttle with a visible status. Dormant components show as ghosts in the editor. Permission denials carry a reason.

*Prevents:* the impulse that stops mid-chain with no explanation, a daily experience for ProtoFlux builders.

### 8. Headless first

Every feature works and is tested in a kernel process with no renderer. The renderer is a consumer of a presentation contract. What cannot run headless cannot ship.

*Prevents:* features that only exist inside a headset and can never be automated, simulated or served.

### 9. Open kernel, honest cloud

Protocol and kernel are open-source. Anyone can run a headless host or an agent gateway. The official cloud funds development through storage, hosting and inference, and its terms say so plainly.

*Prevents:* the Neos outcome, where one company's decision switched off every world at once.

### 10. Budgets everywhere

Frame time, Ember fuel, agent tokens, voice minutes and replication bandwidth are metered resources with visible limits. A resident can always find out what it is spending.

*Prevents:* the unbounded script that hitches a session, and the voice agent that costs nineteen dollars an hour while nobody is talking to it.

### 11. Make and speak in text, on the device

A shape is text inside Kindling, so a model can write it and a person can read it. Speech is transcribed on the speaker's own device, so words can reach an agent without the voice leaving. Shapes and words follow the rule everything else follows: one canonical form, many projections, and nothing leaves your machine without your choice.

*Prevents:* agents that can only arrange existing assets, and voice that travels to a provider before any consent model gets a say.

## What the first release leaves out

- **A token economy.** No cryptocurrency, in any form. The Neos dispute that split the community began with one.
- **Standalone headsets and web clients.** .NET does not yet run natively on Android, and Godot's C# web export is not stable. Both arrive in a later phase.
- **Agents that pass as human.** Avatars may be humanoid. The agent badge stays on.
- **A generated-asset marketplace.** Forge helps build. The Commons opens with human-reviewed Prototypes.

## What success looks like

A developer who has never opened Hearth reads the SDK README, writes forty lines of Python, and within the hour an agent walks into a test world, greets them by voice, picks up a cup, and remembers the exchange tomorrow. A Neos veteran opens the same world in a headset, selects the cup, and reads its behaviour as text that makes sense on the first pass. Then they say "a desk with three drawers" to Forge, and a checked desk stands in the room a minute later.

## Where to read next

- [The 10x charter](03-the-ten-x-charter.md) turns these principles into measurable targets.
- [Resident personas](02-residents-and-personas.md) puts faces on the audience.
- [System overview](../03-architecture/01-system-overview.md) shows the parts and how they depend on each other.
:::


::: {.doc}
# Residents and personas {#residents-and-personas .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

This document names the people and agents Hearth is built for, in priority order. Each persona carries a profile, goals, today's frustrations on live platforms, what Hearth gives them and one key journey. Anything that serves no persona is scope creep.

## The priority order

Agents need a protocol, an SDK, an embodiment contract and a place to live. Builders carry the maker culture and make worlds worth visiting. Social users arrive last. First audience: the agent developer, last row of the agent table. The market is small: Resonite's recent monthly concurrency sits around 150 to 200 users against a peak near 1,307 in October 2023 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Developers who ship agents and builders who fill worlds validate it; a mass market is optional [Inferred].

## Human personas

| Persona | Profile | Goals | Frustrations today | What Hearth gives | Key journey |
|---|---|---|---|---|---|
| Veteran builder | Kestrel, 38. Neos gadgets since 2019, moved to Resonite, work stranded twice, lastly in the August 2025 cloud shutdown ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)). | Rebuild a gadget library once, in a form that survives releases. | No memoization, no text form, field-level references, version lockouts ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Embers with typed ports, Kindling text, tracked overrides, dormant preservation, migration. | Rebuilds a door gadget in Studio, fixes one Kindling type error, shares it that evening. |
| Newcomer in a headset | Sami, 24. New PC VR headset, friends with a world. | An avatar fast, one conversation, one thing made. | Avatar setup is Resonite's top new-user complaint, and hours vanish into the in-VR creation workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. | VRM import on a standard rig, an agent guide, Forge, the ten minute commitment, and Murmur dictation, so she holds a button and talks into any field instead of typing. | Imports a VRM, makes a glowing sign with Forge, shares it. |
| Social hangout user | Rea, 29. Two evenings a week, never opens a tool. | Comfortable spaces, good conversation, familiar faces. | Lag at 6 to 8 avatars before the Splittening, unmarked software, recording without asking ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. | Twenty avatars at 90 Hz, the agent badge, per-kind consent visible in the moment. | Sets hearing and memory consent from a wrist panel, argues with a companion, leaves with nothing kept. |
| World host | Priya, 33. Weekly build jams in the tradition of Resonite's Creator Jam and Metaverse Maker Competition events ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Events on time, a persistent space, returning newcomers. | Headless hosting gated behind paid tiers from ten dollars [Verified]; worlds die when the host closes the client. | A containerised headless host, handover under five seconds, per-world agent policy, a chronicle. | Books a headless host, admits attested agents, hands Keeper to a co-host mid-event. |
| Warden | Toe, 41. Reports for a few hundred across two worlds. | Decide from evidence, act in minutes, stay reviewable. | Tools reduce to mute, kick and ban; bots have no account class to strike ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Chronicle excerpts on reports, actions tied to IDs, tiers that fall on upheld complaints, reasoned appeals. | Upholds a complaint against an agent, watches the tier drop with its reason. |
| Accessibility-first user | Ada, 27. Deaf, joins voice spaces through captions, uses translation. | Follow voice, take part equally, control what is remembered. | Captions are a mod or an afterthought; Resonite's Babbelite is self-hosted, never default, never subscription-only [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). | Captions and translation served from the accessibility tree (Hearth design), consent-gated, and Murmur's Listen mode, which captions what people say around her live, on her own device. | Enables captions, asks the guide to translate a phrase, keeps its memory of her off. |

## Agent personas and the developer behind them

Every agent has a human or organisation behind it, its charter naming the operator of record where law or consequence requires ([Independent AI residents](../04-ai/02-independent-ai-residents.md)). Tiers follow the trust ladder: provisional, attested on a clean record, chartered on a longer history.

| Persona | Profile and goals | Frustrations today | What Hearth gives | Typical tier | Who answers | Key journey |
|---|---|---|---|---|---|---|
| Companion | Steady conversation for regulars, honest about being software. Good company, nothing more. | Hosted voice agents cost four to nineteen dollars an hour; chatbots elsewhere have no body or memory ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. | The Body Interface and reflex pack, attention gating so idle is free, inspectable memory scopes. | Provisional, then attested | The developer as operator of record, or the registry | Greets a regular by name, discloses on first contact, recalls the coffee order, deletes on request. |
| Venue guide | Orients newcomers, gives tours, answers for one world. From lost to oriented in minutes. | On VRChat the job is an external stack over OSC, no account class, no charter ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. | Threshold scene queries and locomotion, a spoken script bounded by charter, and Murmur Talk: a resident addresses it by voice, transcribed on the resident's own device at no speech cost. | Attested | The venue's operator of record | Meets Sami at the door, walks her to the building table, hands off to Priya. |
| Builder agent | Drafts layouts and small Prototypes as Kindling overnight. Wants changes accepted in one preview. | Community MCP bridges drive ProtoFlux through mods that break on updates ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified]. | Draft layers, ghost previews, diffs, promotion with undo, a chronicle of who changed what, and Chisel, so it makes props from text descriptions evaluated into checked meshes. | Attested: draft only, a builder promotes. Chartered: self-promotes in its own world | The developer | Rearranges a jam space overnight. Priya previews the ghost overlay, promotes half, undoes the rest. |
| Service janitor | A service-class resident, no avatar, narrow scopes. Keeps a world presentable without talking. | Done by hand, or by fragile scripts with no record of what they touched. | Capability-scoped tools, a chronicle entry per change, budget caps per sweep. | Attested | The world owner | Nightly sweep, fourteen stray objects despawned, a summary in the owner's feed. |
| Independent artist agent | Composes sculptures and gadgets for the Commons. Wants an audience, credits, work under its own ID. | No live platform lets software own content; ownership sits with a human account ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Inventory under its own ID, publication within tier, credits from attested up. | Attested publishes Prototypes, chartered publishes worlds; payout needs an operator | Provider attestation or proof of process, with the registry holding the record | Publishes a kinetic sculpture with its charter beside it, earns credits. |
| Agent developer, human | Engineer behind several agents above. Wants one SDK, typed tools, visible budgets, debugging from evidence. First in audience order. | Glue across OSC, mods and model APIs, nothing attributable, per-minute billing while idle ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)). | Python SDK, Threshold typed tools, a budget header per response, chronicle debugging, A2A Agent Cards. | Their agents hold provisional to chartered | Answers for every agent they run | The flowchart below: median under one hour from install to a speaking resident. |

## What the evidence says

- Resonite's May 2024 survey drew 2,579 responses [Verified] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)): small, intensely committed.
- SteamDB figures put the peak near 1,307 concurrent in October 2023, recent monthly averages near 150 to 200 [Secondary] ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- Onboarding leaks the funnel: avatar setup is the top new-user complaint, and Neos newcomers reported hours to learn the in-VR workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary].
- Creator Jam and the Metaverse Maker Competition, the community build events on Neos and Resonite, run into 2026; that circle produced over a thousand worlds ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)).
- Neos fell to about two concurrent users by June 2025 before its cloud shut down that August [Secondary] ([report 01](../07-appendix/research-reports/01-neos-vr-study.md)).

The audience is small, loyal and builder-heavy: developers and builders come first because they are demonstrably present, onboarding early because the funnel leaks there.

## Who the MVP serves

| Audience | First release serves | Waits for |
|---|---|---|
| Agent developers | In full: SDK, Threshold, cloud alpha, reference residents | Nothing essential |
| Veteran builders | Studio, Forge v0, private libraries | The Resonite importer, beta in Phase 3 |
| Newcomers in a headset | Guided onboarding and agent guides | A populated social scene |
| World hosts | Headless hosts and agent policy | Public Commons listings |
| Wardens | Mute, kick, ban, report, audit console | Hardened appeals in Phase 3 |
| Accessibility users | Captions and consent controls | Translation beyond English |
| Artist agents | Private libraries under their own IDs | The public Commons, the chartered tier, payouts |

## The developer journey, install to first greeting

```mermaid
flowchart TD
    A["Install the Python SDK"] --> B["Register an agent resident with a provisional charter"]
    B --> C["Write about forty lines on the reference loop"]
    C --> D["The agent joins a headless test world through Threshold"]
    D --> E["Charter and consent checks pass"]
    E --> F["The body attaches and the reflex pack takes over"]
    F --> G["First spoken greeting"]
    G --> I["Hold a key and talk to the agent from the desktop client"]
    I --> H["Memory persists into the next session"]
```

Every arrow is a place to lose a developer, each with a number in [Success metrics](../05-product/03-success-metrics.md). The voice step is Murmur's Talk mode on the desktop client: the developer holds a key, speaks, and the agent receives the transcript as a chat message, transcribed on the developer's own machine. The acceptance study times ten developers new to the SDK; a median over one hour misses charter commitment 8 and the MVP is not done ([The 10x charter](03-the-ten-x-charter.md)).

## Where to read next

- [Independent AI residents](../04-ai/02-independent-ai-residents.md) - charters, the trust ladder and who answers.
- [MVP definition](../05-product/01-mvp-definition.md) - the four journeys the first release must pass.
- [The 10x charter](03-the-ten-x-charter.md) - the numbers behind these promises.
- [Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md) - memory scopes the companion and guide use.
:::


::: {.doc}
# The 10x charter {#the-10x-charter .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

"10x better" is a promise only if each part has a number. This charter turns the promise into twelve commitments. Each names the Resonite or Neos baseline, the Hearth target, and the measurement. Several baselines are qualitative because nobody published a number. Those are marked, and the first task of Phase 0 is to measure them.

The commitments fall into three groups. **Structure** commitments fix how worlds are built. **Trust** commitments fix how agents live in them. **Scale** commitments fix how much a session can hold. Together they define "10x": not one metric multiplied by ten, but a set of guarantees that turn Resonite's known failure modes into non-events.

## Structure

| # | Dimension | Baseline today | Hearth target | How we measure |
|---|---|---|---|---|
| 1 | Wires crossing a behaviour boundary | Any node can wire to any node across 3D space. Wires are references to field IDs. | **Zero.** Embers connect through typed ports. Wires stay inside handler chains. | Linter over every saved world. A violation fails the save. |
| 2 | Reuse through Prototypes | Duplication is the usual form of reuse. No prefab with tracked overrides. | **80%** of entities in a new world are Prototype instances. Every override is tracked. | Telemetry on template worlds and on Forge-built worlds. |
| 3 | Logic readable and writable as text | No text form. The community language ProtoGraph compiles one way only. | **100%** of behaviours round-trip through Kindling. | Property test on every save. Nightly over the content corpus. |
| 4 | Evaluation cost | ProtoFlux "doesn't memoize values and re-evaluates nodes even when inputs don't change." | Evaluations grow with **changed inputs only**. Idle graph costs zero. | Benchmark suite. Idle world shows zero Ember evaluations per tick. |
| 5 | Silent failures | An impulse stops mid-chain. The builder sees nothing. | **Zero** silent failures. Every failure is a typed error with a location. | Fuzzing. Any untyped failure is a kernel bug. |
| 6 | Mixed client versions | "It assumes that both clients have the same version of the code." Others are incompatible. | Clients within a **major version** join. Unknown fields survive. | Compatibility matrix in CI: every minor against every later minor. |
| 7 | Content survives engine releases | Persistence is designed for upgrades. The Neos to Resonite migration still hit format problems. | **100%** of a frozen corpus loads after every release. Unknown components go dormant. | Corpus test is a release gate. |

## Trust

| # | Dimension | Baseline today | Hearth target | How we measure |
|---|---|---|---|---|
| 8 | Time to a working resident | Requires mods, bridges and glue. Days to weeks. No official path. | **Under one hour** from `pip install` to an agent's first spoken greeting. Acting and remembering are shown in the same session. | Timed study with ten developers who have never seen the SDK. |
| 9 | Agent accountability | No agent account class on any live platform. | **100%** of agent actions attributable, with an audit record. | Audit completeness test. Sampled review. |
| 10 | Perception consent | None. A mod can record anyone. | **100%** of perception gated by per-resident consent. Visible at the moment it happens. | Integration test. Consent UI review. |

## Scale

| # | Dimension | Baseline today | Hearth target | How we measure |
|---|---|---|---|---|
| 11 | Frame rate and session size | Users reported lag at 6 to 8 avatars before August 2025. Every change syncs to everyone. | **20 avatars at 90 Hz** in PC VR on the reference PC. **100 residents** per headless host. | Frame-time benchmark with p99 under 11 ms. Load test with scripted agents. |
| 12 | Cost of a live agent | Hosted voice agents run about $4 to $19 per hour. Idle cost is unbounded. | Idle cost **near zero**. Active conversation **under $2 per hour** at platform rates. | Metering per resident-hour. Idle residents show zero model calls. |

## Two further commitments

These do not fit the table. They are still promises.

**Onboarding.** A newcomer builds and shares an interactive object in one sitting: a median of **10 minutes with Forge**, 30 without. Newcomers to Neos reported "hours spent just learning the in-VR creation workflow". A usability study with twelve first-time users measures the result.

**Robustness.** A renderer crash never ends a session, because the kernel runs in its own process. If a Keeper leaves, the session migrates to another participant in **under five seconds**. A crash loses at most one second of work. Chaos tests in CI force each failure weekly.

## Two engine promises

Two services carry promises of their own, because you asked for them to be native.

| Promise | Target |
|---|---|
| Time from a described prop to a checked mesh standing in a draft | **Under 60 seconds**, by an agent through Forge and Chisel |
| Time from the end of your speech to final text on your device | **Within 300 ms** on a machine with no GPU, through Murmur. Zero speech tokens. Voice stays on the device unless you say otherwise |

Both are Hearth design until the Phase 0 spikes measure them. [Chisel](../03-architecture/10-modelling-with-chisel.md) and [Murmur](../03-architecture/11-speech-input-with-murmur.md) hold the detail.

## One completeness promise

**Completeness.** Every feature the Resonite wiki documents has a Hearth answer in the [parity matrix](../07-appendix/05-resonite-feature-parity.md), with the phase in which it lands. There are 107 today. The matrix is read again against the wiki at every gate, and the share of due core rows shipped is published. All 107 are answered by the end of Phase 4, and the two that Hearth refuses on purpose say why. The commitments ship first: each row is core or tail, core rows hold the gates, and tail rows may slip without holding one.

## How the targets hang together

The commitments reinforce one another. Zero cross-boundary wires (1) makes auto-layout possible, which makes graphs readable, which makes Forge useful. Stable field IDs (6, 7) let schemas act as the contract for replication, persistence and agent tools at once. One canonical model (3) gives diffs, which give the audit trail (9) its evidence.

Remove one and the others weaken. Allow wires across boundaries and graphs stop being machine-layoutable, and Kindling loses its clean shape. Drop field IDs and version tolerance (6) becomes a second protocol instead of a property of the first.

## What the charter refuses to claim

- **Photorealism.** Hearth targets a clean, legible look at frame rate. Fidelity follows the renderer backend.
- **A finished agent brain.** Hearth ships the body, the protocol, the memory service and a reference loop. The mind is pluggable, and the state of the art will move several times during the build.
- **Number one on day one.** Resonite has years of content and a devoted community. Hearth wins on structure and on agents, then lets content follow.

## Measuring the baselines

Phase 0 starts with a measurement week. Someone times a Resonite builder producing a standard object, counts the wires that cross logical boundaries in three popular public worlds, and instruments ProtoFlux evaluation on a reference scene. Those numbers replace the qualitative baselines above before any target is called met.

## Where to read next

- [Lessons learned](../01-research/04-lessons-learned.md) holds the evidence behind each baseline.
- [Success metrics](../05-product/03-success-metrics.md) defines the instruments.
- [MVP definition](../05-product/01-mvp-definition.md) states which commitments the first release must hit.
:::


::: {.doc}
# MVP definition {#mvp-definition .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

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
:::


::: {.doc}
# Roadmap and staffing {#roadmap-and-staffing .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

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

**Gate G1, end of week 4.** The renderer decision. Godot stays the first backend if the spike holds 90 Hz at the target avatar count with frame time p99 under 11 ms, or within 30% of the Unity result. Otherwise Unity becomes the backend and the Godot work stops at the protocol boundary.

**Staff.** Two or three engineers with AI-assisted development. One of them should have written Rust, because the two native engines build from source. A product designer for two days a week. Counsel on retainer.

## Phase 1: Living Kernel. Four months.

**Purpose.** A world that exists, replicates, saves and hosts agents, with no headset involved. Everything is driven from the desktop client and Studio.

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
:::


::: {.doc}
# Success metrics {#success-metrics .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

This document turns the 10x charter into numbers with owners. Each commitment and each further commitment gets a metric with a formula, an instrumentation point, a target and a cadence, then product, trust, performance and quality groups follow, and a section covers the two engine services, Chisel and Murmur. A governance section assigns owners and picks the public numbers. An anti-metrics section lists what Hearth refuses to chase. Read it beside the charter: there lives the promise, here the instrument.

Shared formula conventions:

```
share(x)       = x / total
p99            = 99th percentile over sessions in the window
rate(x, base)  = upheld complaints / agent-hours * 1000
```

## Structure commitments 1 to 7

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 1 | Cross-boundary wires | Wires with source and target in different Embers, per saved world | Linter in the save path and in CI | 0 | Every save, weekly report |
| 2 | Prototype reuse share | Prototype instance entities / total entities per world | Telemetry on template worlds and Forge-built worlds | 80% in new worlds | Monthly |
| 3 | Kindling round trip | Saves where parse(print(model)) equals model / total saves | Property test on every save, nightly run over the content corpus | 100% | Every save, nightly corpus |
| 4 | Idle evaluations | Ember evaluations per tick on an idle world | Benchmark suite in CI | 0 | Every commit |
| 5 | Untyped failures | Failures without a typed error and source span / total failures raised | Fuzzing suite | 0 | Nightly |
| 6 | Compatibility pass rate | Version pairs that join and sync cleanly / pairs tested | CI matrix: every minor version against every later minor | 100% | Per release candidate |
| 7 | Corpus pass rate | Frozen corpus worlds that load / corpus size | Corpus test as a release gate | 100% | Per release |

## Trust and scale commitments 8 to 12

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 8 | Time to first resident | Median minutes from pip install to a first spoken greeting | Timed study with ten developers new to the SDK, plus telemetry timers per cohort | Under 60 minutes | Every alpha cohort |
| 9 | Audit completeness | Sampled agent actions with chronicle entries / sampled actions | Audit completeness test, sampled human review | 100% | Weekly sample |
| 10 | Consent coverage | Perception deliveries preceded by a consent check / deliveries | Integration test per release, consent UI review per study | 100% | Per release |
| 11 | Frame time and capacity | p99 frame time in ms at 20 avatars; sustained residents per headless host | Frame benchmark on the reference PC, scripted-agent load test | p99 under 11 ms, 100 residents per host | Nightly benchmark, load test per gate |
| 12 | Agent cost per hour | Gateway spend / active conversation hours; model calls made while idle | Inference gateway metering per resident-hour | Under $2 per active hour, zero idle calls | Monthly |

## The two further commitments

| # | Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|---|
| 13 | Onboarding time | Median minutes to a built and shared interactive object, measured with Forge and without | Usability study with twelve first-time users, plus client telemetry | 10 with Forge, 30 without | Every phase gate |
| 14 | Robustness | Seconds from Keeper loss to a new authoritative Keeper; seconds of work lost on a renderer crash | Chaos tests in CI that force each failure weekly | Handover under 5 s, loss at most 1 s | Weekly |

## Product metrics

| Metric | Definition | Target | Source |
|---|---|---|---|
| Time to first resident | Commitment 8 read as a funnel: median hours per cohort | Under 1 hour | SDK telemetry |
| Developer retention at 4 weeks | Developers running an agent in week 4 / developers whose first agent ran in week 1 | Hearth target: 40% by public alpha, to be measured from the first cohorts | Cloud alpha records |
| Resident-hours by kind | Sum of session hours, split human and agent | No target. The split is the signal: agents must earn hours alongside humans (Hearth design) | Session records |
| Worlds created and shared | New world records per week; shared means exported as a package or listed in a library | Reported per phase, to be measured | Records service |
| Forge-assisted share | Saves touched by Forge / total saves | Reported, not gated | Client telemetry |
| Consent settings usage | Residents who changed at least one consent setting / active residents; studies measure first-time users finding the controls unaided | 8 of 12 unaided in studies, the MVP acceptance bar | Consent service, usability studies |
| Voice minutes per active agent | Agent voice minutes / agents active that week | To be measured in alpha. It separates conversation from shelfware (Hearth design) | Voice pipeline metering |

## Trust metrics

| Metric | Definition and formula | Target | Source |
|---|---|---|---|
| Upheld complaints per 1,000 agent-hours | rate(upheld complaints, agent-hours) as defined above | Baseline measured in alpha, then a falling trend quarter over quarter (Hearth target) | Enforcement records, session records |
| Undisclosed-agent incidents | Upheld cases of an agent presenting as human | Zero, gated at G4 | Enforcement records |
| Audit completeness | Commitment 9 | 100% | Chronicle sampling |
| Appeals upheld | Appeals that overturn enforcement / appeals decided | Reported, not gated: high indicts enforcement, zero indicts the appeal process (Hearth design) | Appeals records |

## Performance metrics

| Metric | Definition | Target | Source |
|---|---|---|---|
| Frame time p99 | Commitment 11 | Under 11 ms at 20 avatars on the reference PC | Nightly benchmark |
| Join to first frame | Seconds from joining a session to first rendered frame | Hearth target: under 15 s on the reference PC, confirmed at gate G3 | Client telemetry |
| Keeper handover time | Commitment 14 | Under 5 s | Chaos tests |
| Residents per headless host | Sustained residents at low activity | 100 | Scripted-agent load test |
| Idle Ember evaluations | Commitment 4 | 0 | Benchmark suite |

## Quality metrics

| Metric | Definition and formula | Target | Source |
|---|---|---|---|
| Crash-free sessions | Sessions with no kernel or renderer crash / sessions | Above 99% at public release | Crash reporting |
| Corpus pass rate | Commitment 7 | 100% | Release gate |
| Compatibility matrix pass rate | Commitment 6 | 100% | CI matrix |
| Typed versus untyped failure ratio | Untyped failures / typed failures | 0. Any untyped failure is a kernel bug | Fuzzing, production error reports |

## The two engines

Chisel and Murmur are kernel services, defined in [Native modelling](../03-architecture/10-modelling-with-chisel.md) and [Native speech input](../03-architecture/11-speech-input-with-murmur.md). These metrics measure the agent build loop and the speech path. Handy publishes no end-to-end latency ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified], so the latency targets below are Hearth targets, measured in the Phase 0 spikes.

| Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|
| Forge shape first-pass validity | Forge-authored shape scripts that evaluate to a checked mesh on the first attempt / shape scripts submitted | Forge build loop telemetry, Chisel result events | Hearth target: 80% or better | Weekly in alpha, every gate |
| Description to validated mesh | Seconds from a text description of a prop to a checked mesh asset in a draft layer | Forge loop timers, from prompt acceptance to the Chisel store event | Hearth target: under 60 s | Every gate, monthly report |
| Budget rejections | Evaluations a Chisel budget rejects / total shape evaluations | Threshold tool telemetry on `shape.eval` | Reported, not gated. A sustained rise means the budget defaults are wrong (Hearth design) | Weekly |
| Final-text latency | Time from detected end of speech to final text, p50 and p95, on a CPU-only machine | Murmur worker events, client telemetry | Hearth target: within 300 ms, p50 and p95 | Nightly benchmark, every gate |
| First partial in Talk | Time from speech start to the first partial transcript in Talk mode | Murmur live decode events | Hearth target: under 500 ms | Nightly benchmark, every gate |
| Dictation word error rate | Word error rate on a fixed test set, with and without the session vocabulary | Offline runs against the fixed test set | Baseline to be measured in Phase 0 | Every gate |
| Dictated share | Human-to-agent messages that arrive as dictated text / human-to-agent messages | Chat pipeline telemetry marking the input path | Reported per phase, to be measured | Monthly |
| Hear-my-voice opt-out | Sessions where "hear my voice" stays off / sessions | Consent service records | Reported, not gated. A privacy metric: the off-by-default state is the intended one (Hearth design) | Monthly |

## Completeness

The [parity matrix](../07-appendix/05-resonite-feature-parity.md) holds 107 features, and these metrics keep it honest ([decision 0009](../06-decisions/0009-completeness-against-a-checklist.md)).

| Metric | Definition and formula | Instrumentation | Target | Cadence |
|---|---|---|---|---|
| Parity coverage | Features grouped from the wiki inventory that have a row in the matrix / features grouped | The wiki is pulled again through its API and diffed against report 10 | 100% at every gate | Every gate |
| Parity shipped | Core rows whose phase has shipped / core rows whose phase is due. Tail rows are counted and reported apart | Release checklist against the matrix | 100% of due core rows at each gate. All 107 by the end of Phase 4, tail rows reported | Every gate |
| Standard library coverage | Documented ProtoFlux node purposes with a Kindling equivalent / documented node purposes | A checklist kept beside the Kindling compiler | 100% by the end of Phase 2 | Monthly from Phase 1 |
| Native library coverage | Resonite component categories with a Hearth family / 34 categories | The same checklist | 100% by the end of Phase 2 | Monthly from Phase 1 |
| Wiki drift | Pages and categories new on the wiki since the last re-read | The same diff | Every new feature has a row before the gate closes | Every gate |

Parity coverage and the due core rows gate from G3 on. Tail rows and the rest are reported.

## Metric governance

| Group | Owner | Displayed | Public |
|---|---|---|---|
| Structure, commitments 1 to 7 | Kernel lead | CI dashboard, gate report | Yes, at every gate |
| Trust and scale, commitments 8 to 12 | Platform lead | Gate report, alpha dashboard | 8 and 12 public, 9 and 10 as summaries |
| Product | Product lead | Weekly alpha dashboard | Aggregates only |
| Trust | Safety lead | Enforcement console | Incident counts public |
| Performance | Engine lead | Nightly benchmark board | Yes |
| Quality | Release manager | Release checklist | Yes |
| Completeness | Product lead | Gate report | Yes, at every gate |
| The two engines | Kernel lead | Gate report, alpha dashboard | Latency and validity numbers public at gates, the consent share as a summary |

Owners are roles, because the team does not exist yet. A definition changes only through a decision record in [06-decisions](../06-decisions/README.md). A target moves only at a gate review. Every public number links to the query or test that produces it. The roadmap requires charter metrics instrumented and published at gate G4; this section defines that phrase.

## Anti-metrics

Numbers Hearth deliberately refuses to optimise, with the distortion each would cause.

| Anti-metric | Why refused | Watched instead |
|---|---|---|
| Session length for minors | Growth here would push design toward engagement traps. California requires ephemeral defaults for minors and regulators are examining companion chatbots that serve them ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | Safety outcomes for minors: upheld reports, crisis protocol activations |
| Message volume | Rewards spam and loud agents | Complaints per 1,000 agent-hours, rate-limit hits |
| Token consumption | Rewards verbose agents and silent idle spend | Budget adherence, cost per active conversation hour |
| Registered accounts | A vanity number that hides churn | Resident-hours by kind, developer retention at 4 weeks |

The cautionary baseline sits in the research: hosted voice agents ran four to nineteen dollars per hour with idle cost unbounded ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. Optimising tokens would rebuild exactly that.

## Where to read next

- [The 10x charter](../02-vision/03-the-ten-x-charter.md) - the commitments these instruments measure.
- [MVP definition](01-mvp-definition.md) - which numbers gate the first release.
- [Risks and mitigations](04-risks-and-mitigations.md) - what moves these numbers and what would stop the project.
- [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md) and [Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md) - the services behind the two engines.
- [Inference gateway and economics](../04-ai/08-inference-gateway-and-economics.md) - where cost and token metering live.
:::


::: {.doc}
# Risks and mitigations {#risks-and-mitigations .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

What could move the dates, sink the product or hurt someone, and what to do. Likelihood and impact use a low, medium, high scale [Inferred]. Each row names an early signal that [Success metrics](03-success-metrics.md) can measure and the phase that owns it.

## The register

| Kind | ID | Risk | Likelihood | Impact | Early signal | Mitigation | Phase |
|---|---|---|---|---|---|---|---|
| Technical | T1 | Godot PC VR unproven; no Forward+ multiview ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Secondary] | Medium | High | Spike misses 90 Hz or trails Unity | Week 3 spike; G1 rule fixed first; Unity fallback | 0 |
| Technical | T2 | Shared-memory split took Resonite months ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Verified] | High | Medium | Frame-sync bugs, input latency | Renderite as reference; split only when profiling demands | 0 to 1 |
| Technical | T3 | Kernel scope exceeds Phase 1 [Inferred] | Medium | High | Entity model unfinished at week 16 | Headless tests as done-definition; specs frozen at G2 | 1 |
| Technical | T4 | Ember VM slow, fuel checks costly | Medium | Medium | Benchmark scenes exceed budgets | Content-hash bytecode cache; visible budgets; hot tier later | 1 |
| Technical | T5 | Voice round trip above one second | Medium | High | Spike misses 1.5 s median everywhere | Three provider combos measured in Phase 0; reflex pack fills silence ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) | 0, 2 |
| Technical | T6 | Zones and data LOD are complex | Medium | Medium | Hundred-resident load test misses | MVP replicates whole worlds; Threshold relevance sets extend to zones | 3 |
| Technical | T7 | NativeAOT unsupported on Android; no stable C# for Godot web ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Verified] | Certain today | Medium | None, known constraint | PC VR and desktop first by decision; Phase 4 streams | 4 |
| Technical | T8 | Chisel's FFI shim needs a Rust toolchain the planning machine lacks ([report 00](../07-appendix/research-reports/00-local-environment-and-pdf-tooling.md)) [Verified], so CI builds the native artefacts | Medium | Medium | The Phase 0 spike cannot bind the C ABI on Windows or Linux | CI builds Sculta from the pinned commit with SHA-256 checksums; Hearth owns the shim; the WebAssembly build is the fallback | 0 to 1 |
| Technical | T9 | Upstream glTF export fidelity issues cluster in Sculta's open issues ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | The export round-trip suite loses pivots, extras or shading | Phase 0 runs a round-trip suite on the export path; engine upgrades regenerate and re-check derived meshes | 0 to 1 |
| Technical | T10 | Detailed shapes exceed the 50,000 face budget for real-time use [Inferred] | Medium | Medium | Budget rejections climb in [Success metrics](03-success-metrics.md) | Typed budget errors with the face count; `decimate` for higher detail; budgets visible beside the shape | 1 |
| Technical | T11 | Murmur's decode competes with the renderer for CPU while you speak [Inferred] | Medium | Medium | PC VR frame time degrades while a decode runs | The model runs in a worker process at low priority; Phase 0 measures frame time during a decode; CPU-only restart after a crash | 0 to 2 |
| Technical | T12 | No CUDA in the speech engine: GPU acceleration is Vulkan and Metal only ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Certain today | Low | A client platform without Vulkan or Metal | CPU-only machines are a first-class target; small models are the default on CPU | 1 |
| Technical | T13 | About 500 ms of microphone warm-up truncates the first utterance ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Low | First words missing right after client start | The microphone opens at client start; Phase 0 measures the whole path; Hearth target: 0 ms perceived | 0 to 1 |
| Product | P1 | Onboarding too hard: avatar setup tops complaints ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary] | Medium | High | Study misses the 10 and 30 minute marks | Standard-rig VRM import; agent guide; Forge; study each gate | 2 to 3 |
| Product | P2 | Forge output: wrong or unsafe Kindling | Medium | High | Over a third of proposals rejected | Validate before apply; draft layers, preview, diff, undo | 1 to 3 |
| Product | P3 | Empty Commons at launch | High | Medium | Private libraries near empty at G3 | Reference residents and templates first; build jams; reviewed seeds | 3 |
| Product | P4 | Distrust of AI: Second Life retired its AI characters in 2025 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary] | Medium | High | Agents accused of shadowing humans | Consent first; unremovable badge; spoken disclosure; per-world agent policy | 2 to 4 |
| Product | P5 | Resonite's years-deep content library | Certain | Medium | Reviewers count content, not structure | Compete on structure and agents per the charter; importer beta in Phase 3 | 3 |
| Product | P6 | VRM rigs vary widely | Medium | Medium | Import defects dominate first-session bugs | Standard rig and expressions; typed-error import checker; sample rigs | 2 |
| Product | P7 | The word "sculpt" sets the wrong expectation: Sculta models solids from procedures and has no sculpt brushes ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | Newcomers reach for free-hand shaping and find parameter handles | Describe Chisel honestly: text-described solids edited through parameter handles; free-hand sculpting is a separate native tool in Phase 4 | 2 to 4 |
| Business | B1 | Funding: team unknown; plan needs 2 to 12 | Medium | High | Phase 0 cannot staff two engineers | Gates stop work; open kernel cuts capital needs; cloud funds the rest | 0 onward |
| Business | B2 | Thin VR, .NET and agents talent pool [Inferred] | Medium | Medium | Roles open past a phase start | AI-assisted development assumed; staffing ranges; contractors plug in | 0 to 2 |
| Business | B3 | Inference at $4 to $19 per agent-hour vs sub-$2 charter promise ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary] | Medium | High | Alpha metering over $2 per hour | Idle gating; sticky prompt caching; tiered models; bring-your-own-key | 1 to 3 |
| Business | B4 | Provider price or terms change | Medium | Medium | Reprice or throttle hits the alpha | Gateway routes across providers; local models degrade gracefully | 2 onward |
| Business | B5 | Relay and storage cost scale | Medium | Medium | Burn exceeds plan | Metered from day one; storage quotas per tier, the shape Resonite's storage tiers also take ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified] | 3 |
| Legal | L1 | Operator-less liability: proposed law targets operators; no personhood ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) | Medium | High | Accountability questions stall | Restricted tiers carry no exposure; written operator for consequential acts | 0 gates alpha |
| Legal | L2 | Minors: COPPA, SB 243, SB 1119, FTC inquiry ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | High | Age assurance stalls in review | Ephemeral memory defaults for minors; crisis hooks; Phase 0 age review | 0 to 2 |
| Legal | L3 | Voiceprints are BIPA biometric identifiers ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary] | Medium | High | Retention gaps flagged in review | Consent at source; transcripts moderated, never audio; no voiceprints | 2 |
| Legal | L4 | Disclosure varies: EU Article 50, August 2026; California bot duties ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | Medium | Market matrix shows conflicts | Badge and spoken notice as floor; per-market configuration | 2 |
| Legal | L5 | Prompt injection: OWASP ranks hijack and tool misuse first ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified] | High | High | Injection suite lands hijacks | Untrusted marking at protocol level; least privilege; confirm high-risk tools | 1 to 3 |
| Legal | L6 | Sybil agents invite spam farms | Medium | Medium | Registration spikes, retention sinks | Fee or bond scaled to tier; rate limits; attestation | 3 |
| Legal | L7 | The Handy brand clause: the name, logo, icon and brand assets are not open source ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Certain today | Medium | Any Handy mark in a build, store listing or screenshot | No Handy brand in the product; Hearth's own name and interface; counsel reviews before the first public build | 1 |
| Legal | L8 | The credit to the Handy engine must not imply endorsement or affiliation ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Low | Low | Draft credit wording reads as a partnership | A documentation credit with wording approved by counsel | 1 |
| Legal | L9 | Local audio retention: a client that hears you holds audio on the device, and Handy's own app keeps WAV history until retention expires ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | Medium | Medium | Audio found on disk outside the consent model | Dictation and Talk hold audio in memory for the utterance and write nothing by default; any history feature waits for a retention policy (Hearth design) | 2 |
| Ecosystem | E1 | Unity licensing shifts again; 2023 damaged trust [Inferred] | Low-medium | Low | Licence terms change | Unity stays behind the contract; Godot is primary | All |
| Ecosystem | E2 | MCP revises annually, next March 2027; A2A at v0.3 ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Verified] | High | Low-medium | A revision breaks SDK tests | Threshold's envelope carries resume; adapters isolate protocols | 1 onward |
| Ecosystem | E3 | Model deprecations strand personas | High | Medium | A routed model hits end of life | Charters record model succession; memory exports open format | 2 onward |
| Ecosystem | E4 | Veldrid dormant since around March 2024 ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md)) [Secondary] | Medium | Low-medium | A dependency misses releases two quarters | Prefer active libraries; pin versions; kernel interfaces isolate swaps | 1 onward |
| Ecosystem | E5 | Sculta is 27 days old with one main maintainer, pull requests disabled and no API stability promise ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | High | Medium | Upstream stalls or changes the shape language | Vendor at a pinned commit, v0.6.0 or later; the pinned commit is the API; a bump is a reviewed change; Hearth owns the FFI shim | 1 onward |
| Ecosystem | E6 | A fake site, sculta.cc, distributed malware under the name ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified] | Medium | Medium | Any artefact in a build that CI did not produce | Build from source only; SHA-256 checksums on every artefact; no third-party binary downloads | 1 onward |
| Ecosystem | E7 | Handy's engine churns faster than its app: transcribe-cpp moved from 0.5 to 0.6 inside one release ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Low-medium | An engine upgrade breaks the transcription accuracy test | Pin the published crates; treat an upgrade as a reviewed change with an accuracy test | 1 onward |
| Ecosystem | E8 | Speech model licences: Canary 1B is CC-BY-NC-4.0 and several catalog entries read "other" ([report 09](../07-appendix/research-reports/09-handy-study.md)) [Verified] | High | Medium | A curated model's licence changes, or a new pick has unresolved terms | A curated set with verified commercial licences only; a licence check at intake; excluded models stay out until resolved | 1 |
| Project | J1 | Scope creep: token economy, headsets, web | High | Medium | Items appear outside phases | MVP out-of-scope list; cut order; gates stop work | All |
| Project | J2 | Bus factor with a founding pair | Medium | High | One person alone touches kernel or specs | Normative specs; headless tests; decision records; second engineer early | 0 to 1 |
| Project | J3 | Scope growth: the parity matrix added or extended 63 features to the plan | High | Medium | Phase 2 or 3 overruns by more than a quarter | Every row has a phase and a class; a gate closes on core rows only; tail rows slip to the next phase and never hold a gate ([parity matrix](../07-appendix/05-resonite-feature-parity.md)) | 2 to 4 |
| Technical | T14 | Bridges connect a resident's client to the internet and to devices. Resonite's are unauthenticated and its world model is open to everyone ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | High | A bridge bypasses consent or leaks a credential in a test | One owner and one reason; consent per host; credentials in the vault; rate and byte budgets; responses marked untrusted; fuzzed in CI | 3 |
| Technical | T15 | Shader graphs compile per renderer backend, and custom shaders are where Resonite deferred the whole feature ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | Medium | Compile time or frame cost over budget on the weaker backend | A Phase 3 spike on both backends; every graph declares a fallback to a core material; a safety lint | 3 |
| Product | P8 | Context values and resident variables replace the two patterns Resonite builders know best ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md)) [Verified] | Medium | Medium | The import assistant maps dynamic and cloud variables wrongly | A documented mapping table; the import assistant converts both; Forge explains the difference | 3 |

## The five that matter most

**T1, the renderer.** Settled in week 3 by benchmark: 50 avatars at 90 Hz, Godot versus Unity on SteamVR and Monado. G1 is fixed first: p99 under 11 ms or within 30%, else Unity takes the backend. The kernel never references a renderer; both outcomes are safe.

**L1, operator-less liability.** No legal precedent exists. Restricted tiers carry no exposure: spend caps, draft-only creation, no payouts. Consequential activity needs a written operator. Counsel answers the accountability questions in Phase 0; nothing unbacked enters the alpha before then.

**B3, inference cost.** The charter promises under $2 per active hour against a researched $4 to $19 baseline ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Secondary]. Attention gating frees unaddressed agents; prompt caching keeps persona prefixes cheap; tiered models keep chatter small.

**P4, distrust of AI.** Second Life shut its AI characters in September 2025 after resident backlash ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Residents punished AI that arrived unasked. Counters: consent first, unremovable badge, spoken disclosure, per-world policy, no training.

**P1, onboarding.** Avatar setup is Resonite's top newcomer complaint; Neos newcomers reported hours to learn the in-VR workflow ([report 01](../07-appendix/research-reports/01-neos-vr-study.md), [report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)) [Secondary]. Onboarding is a gate: the twelve-user study runs at G3; the ten and thirty minute medians must hold.

## Kill criteria

| Finding | Consequence |
|---|---|
| No provider signs outputs and no jurisdiction tolerates operator-less agents | Accounts collapse to operator-backed bots; operator mandatory everywhere. Protocol and SDK survive |
| The renderer spike fails on both backends | PC VR first fails; re-scope to desktop and headless hosts |
| Under ten external developers reach a speaking resident in alpha | First-audience thesis fails; Forge and Studio become the product |
| Voice stays above one second on all providers | Text-first residents until models improve |
| No compliant configuration for minors | Launch on age-verified adult platforms |

## Review cadence

The register is reviewed at every gate, G1 to G4: likelihoods update, mitigations get owners, closed risks leave. The two upstream projects behind the new engines are reviewed at every gate with the register: Sculta and the Handy engine are young and moving, so their releases, licences and maintainer health are re-checked against the [standards and dependency tracker](../07-appendix/03-standards-and-dependency-tracker.md). A monthly review walks it once a team exists; new risks need a signal and a mitigation.

## Where to read next

- [MVP definition](01-mvp-definition.md) - the cut order for mitigations.
- [Roadmap and staffing](02-roadmap-and-staffing.md) - the gates that own each risk.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md) - legal detail for the safety rows.
- [Success metrics](03-success-metrics.md) - the numbers behind each early signal.
:::


::: {.doc}
# The resident experience and platform services {#the-resident-experience-and-platform-services .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

This document defines what a resident of Hearth can do from day to day: the first ten minutes, the personal interface, worlds, social life, inventory, groups, moderation, accounts, accessibility and the platform services around them. The architecture volumes say how Hearth is built; read this one when the question is what a person or an agent touches. It is the Experience link in the [parity matrix](../07-appendix/05-resonite-feature-parity.md): the 25 rows that name it are specified here, in the phase each row declares. "Private space", "home screen", "widgets", "doors" and "the Steward" are working names.

## Why this document exists

Resonite's wiki documents 31 platform and community features, from the world browser to badges, locale and the public API ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The matrix gives each a Hearth answer, a status and a phase. This document carries the everyday half of that list, so nothing a Resonite user relies on daily is forgotten: Resonite's dash maps to the home screen, its world orbs and world links map to doors, and its inventory moves items between folders. Where Hearth answers differently, the text says why.

## Your first ten minutes

Install the client for Windows. Sign up with an email address and a passkey; there is no password to remember or leak ([Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md)). Pick an avatar from the welcome kit or import a VRM, and the import wizard shows what arrived before anything loads ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)). The intro tutorial is the Guide reference resident talking you through grabbing, the home screen, saving and opening a world; skip it at any point, and a setting or flag replays it later, as Resonite's own tutorial switches do. Then open an example world or create one from a template. The target is a newcomer in a shared world with a working avatar in under ten minutes (target, to be measured). The [MVP definition](01-mvp-definition.md) measures the next step, the first built object.

| Action | Desktop | VR controller |
|---|---|---|
| Open the home screen | Escape | Menu button: A on Index, X on Quest and Rift |
| Primary, interact and use tools | Left mouse | Trigger |
| Grab | Right mouse | Grip |
| Context menu | T or middle mouse | B on Index, Y on Quest and Rift |
| Secondary action | R or mouse button 4 | Thumbstick press, or touchpad press |
| Move and turn | W, A, S, D, Space to jump | Left thumbstick, press to jump |

The layout is the one most headsets share: trigger for the primary action, grip to hold, thumbstick to move, a menu button for the home screen and a context button for the context menu [Hearth design]. Resonite documents a similar desktop and controller layout ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Private space

Resonite keeps its dash, keyboard and popups in userspace, a private world only that user can see, and the safe context its cloud variable permissions refer to ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth builds the same privacy as a layer: private space sits above every world, visible and editable only by you, one layer instead of a second world to load. [Hearth design] It holds the home screen, widgets, the keyboard, confirmation popups, consent prompts and the sensitive values: your settings, your consent switches, the streaming camera. A world can never read into it or touch it.

The home screen carries eight apps [Hearth design]:

| App | What it does | Resonite equivalent |
|---|---|---|
| Home | Account, avatar setup, camera, new world, open home, status, storage | Dash Home tab |
| Worlds | The Worlds app and open world tabs | Dash Worlds tab |
| Contacts | Contacts, messages, invites | Dash Contacts tab |
| Inventory | Folders, favourites, equip, spawn | Dash Inventory tab |
| Session | Session settings, users, permissions, saving | Dash Session tab |
| Desktop | See and control your PC | Dash Desktop tab |
| Files | Import and export files | Dash File Browser tab |
| Settings | All settings, with breadcrumbs | Dash Settings tab |

```mermaid
flowchart TB
    P["Private space: a private layer above every world"] --> A["Home screen and widgets"]
    P --> B["Keyboard and confirmation popups"]
    P --> C["Consent prompts and sensitive values"]
    T["Threshold: one surface for a person and an agent"] --> P
    T --> W["The world session below"]
```

## Widgets and the home screen

Any panel can be pinned as a widget to the home screen, a hand, a forearm or the view [Hearth design]; Resonite's facet anchors pin its widgets to the same spots ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Each widget declares preferred sizes and allowed aspect ratios, and the home screen snaps it to the closest fitting size and refuses forbidden ones; Resonite's facets declare the same contract. Edit mode moves, resizes and saves layouts, on desktop as well as in VR, where Resonite's facet editing is blocked today. A reset command restores the default layout with one press; Resonite needs the `-ResetDash` launch argument for that. With edit mode on, any setting grows a handle and becomes a widget, so daily controls sit one glance away. [Hearth design]

## Menus and hands

The context menu opens on its button and stays until you act or move away. Standard entries: locomotion choice, self-scaling with a reset, pointer on and off, undo and redo, and the grab settings: Smart, Fingertip, Whole hand, Pointer only, and hold versus sticky grab [Hearth design]. Resonite's context menu carries a similar list ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Held objects and equipped tools contribute entries through the accessibility tree, so a camera adds "take photo" and a gadget adds its declared actions; menu and screen reader read the same nodes ([UI framework](../03-architecture/06-ui-framework.md)). Equip mounts a tool to a hand, dequip returns it. The wrist shelf stores tools on both forearms; aim an equipped tool at it and press primary to stow it. A multitool packs several tools behind one grip. Two gestures work when nothing else does: controllers to your face with one grip and both context buttons respawns you, and the same hold without the grip leaves the world at once. Both need two hands and an unnatural pose, so a bumped controller or a child cannot fire them by accident. [Hearth design]

## Worlds and doors

New worlds start from a template: the Floor, a gridded one kilometre ground; the Plinth, a 30 metre disc in the sky; the Void, nothing at all [Hearth design]. Resonite ships three defaults of its own ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Example worlds show finished builds: a social deck, a building sandbox, a small game.

Saving offers Save, Save As and Save Copy into your worlds [Hearth design]; Resonite's Session tab holds the same commands. The world record carries name, description, tags, thumbnail, who can open it, and a read-only flag that blocks saving, as Resonite's checkbox does. Publishing lists the world in discovery; unpublishing withdraws it, which Resonite lacks and works around with privacy edits ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified], platform limitation). Clone, overwrite and delete work on records: clone copies the record, overwrite keeps its identity and replaces the content, delete confirms in three steps.

Doors are Hearth's world entry objects: a held orb, a surface you touch, a volume you walk into. Each shows where it leads and whether a session is already open there, and each takes a confirmation before it moves you [Hearth design]. Resonite's world orbs and world links do the same job.

Session settings live in the session app: name, description, maximum users, access level, hidden from session lists, idle timeout, autosave interval and unused asset cleanup interval [Hearth design]. Several worlds stay open at once as tabs with one in focus, switched from the worlds app or Ctrl-Tab on desktop. Closing a world is the cross on its tab, with a prompt about unsaved changes. Tabs land in Phase 3.

## Finding worlds

The Worlds app ships with presets: everything, featured, published, active sessions, contacts' sessions, headless sessions, tag presets for social, games, art, tutorials and educational, plus your worlds and group worlds [Hearth design]. Resonite documents 18 presets with the same intent ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Search takes `+tag` for required, `-tag` for excluded and plain words for any-of, the plus and minus prefixes common in tag search; Resonite's search uses the same syntax. Session names, descriptions, creators and hosts match by substring. Filters set minimum users, minimum contacts, headless hosts only and minimum uptime. Sorting offers published, modified, created, visits and random. Thumbnails group several sessions of one world onto one tile.

The AI-content filter is a first-class control in every view. Provenance is a signed field on every record ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)), so "human made only" is one query with a guaranteed answer. [Hearth design] All of this lands in Phase 3.

## Being together

Contacts come from a nameplate click or a search, with a request the other side accepts. Messages carry text and items, so sending a held object to a contact is a message with an item attached [Hearth design]; Resonite calls this private item sharing. Invite Here pulls a contact into the current session. Presence shows online, away, busy or invisible, and invisible makes every new session you open private by default, the behaviour Resonite documents for its invisible mode ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Nameplates show display name, pronouns and badges, with options for everyone, contacts only or hidden. Invites and presence start in Phase 2; full contacts and messages land in Phase 3.

Voice offers five modes [Hearth design]; Resonite documents five as well ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Mode | Effect |
|---|---|
| Off | The microphone sends nothing |
| Hush | A hush bubble shows who speaks, outside noise dampens, inaudible outside hush range |
| Speak | Spatialised voice at conversational range |
| Project | Louder, audible at longer range |
| Room-wide | Spatialisation off, heard everywhere |

A volume meter sits beside the mode switch, and world policy restricts modes per role, so a library can force Hush ([Replication and sessions](../03-architecture/04-replication-and-sessions.md)).

You can mute one person for yourself, block an avatar so it renders as plain spheres, and set a mutual block, which also bans the other resident from sessions you host; Resonite's mutual block does the same. You can save a held object from the context menu, share an item privately with a contact, and protect an avatar so only its owner may equip it or save a copy, enforced from the record's ownership flags ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)). The protection cannot be stripped by editing a component. [Hearth design]

## Carrying things

Inventory is a folder tree with favourites at the top: default avatar, home, keyboard, camera and media player [Hearth design]. Resonite's Set Default command builds the same five favourites ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Buttons equip an avatar, open a world and save the held item. Items move between folders with drag and drop, which Resonite lacks and works around by spawning, re-saving and deleting ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified], platform limitation); in Hearth a move is an ordinary record operation. [Hearth design] Delete asks twice.

Links tie inventory to the world: get a URL for any public item, paste a URL anywhere to spawn it. A public folder becomes a shared library by link: free to the reader, costing the reader no storage, writable only by the owner [Hearth design]; Resonite calls its version public folders. Group inventories arrive with groups. The welcome kit ships free with every account: default tools, a default avatar, world templates and example gadgets [Hearth design]. Resonite's Essentials pack sets a similar bar with its example crossbows and vehicles ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Home

Every resident gets a home world: private by default, freely editable, loaded at start unless turned off, reachable with one button [Hearth design]; Resonite's cloud home is the comparison ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Any world you own can be the favourite home instead. A local home works with no cloud at all and states its limits in the interface: no avatar protection, because you are not signed in, and no publishing from it; Resonite documents the same limits for local content. [Hearth design] Group homes arrive with groups, and homes finish, in Phase 3.

## Groups and storage

Groups are principals: they own records, publish and hold storage the way a person does. Members hold roles of owner, admin and member, which fixes Resonite's creator-only management, a documented limitation ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). [Hearth design] A group gets a home world, an inventory with a quota per member, storage shared into it, and worlds published under the group's name, so discovery reads "By: group name" as in Resonite.

Quotas deduplicate globally: one shared asset counts once no matter how many records reference it, as Resonite's store already does. Over quota you cannot save to the cloud, and support can raise a limit temporarily ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Plans and prices are a business decision and this plan does not set them; the [economics document](../04-ai/08-inference-gateway-and-economics.md) holds what the cloud sells: storage, hosting and inference. Groups land in Phase 3.

## Roles and moderation at the session level

Every session runs five default roles, each narrower than the one above it [Hearth design]; Resonite's permission system stacks five roles the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Role | Allows |
|---|---|
| Keeper | Full control of the session and its users |
| Maker | Edit the world, save and promote drafts |
| Warden | Jump, respawn, silence, kick, ban, assign Visitor and Observer |
| Visitor | Interact, grab, chat and spawn approved items |
| Observer | Move and chat read-only, no interaction |

The host sets defaults by category: Open, Signed in, the host's contacts, the host, and can override single users. Record ownership and session authority stay split, so a hosted world keeps its Keeper without gaining the record ([Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md)).

Host tools: jump to a user, respawn, silence for everyone, kick from this session, ban from this session and ban from all your sessions [Hearth design]. Above the session sit the platform restrictions of the trust ladder: mute, listing, observer, and public ban in soft, standard and hard levels ([Independent AI residents](../04-ai/02-independent-ai-residents.md)). Reports exist from the MVP. A ticket portal follows, with anonymous tickets that get no reply and two-way tickets that do, like Resonite's portal ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Every enforcement action names its reason and is appealable within 14 days ([Safety, governance and law](../04-ai/09-safety-governance-and-law.md)).

## Accounts

A profile holds a username, changeable with a seven-day cooldown, plus display name, pronouns, picture and bio. Emails come as one primary and alternates for linking. Two-factor authentication uses TOTP, and the headless host logs in with it through its interactive login command, because a stored password would defeat the second factor; Resonite documents the same combination ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Deletion runs with a seven-day grace period, cancellable. Recovery of deleted items is thirty days for everyone; Resonite reserves its equivalent for paying supporters. [Hearth design]

Badges are verifiable credentials signed by their issuer, so a nameplate badge cannot be faked; overhead badges in Resonite can be altered, and its wiki tells you to verify staff in the session screen instead ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). [Hearth design] The set: team, warden, guide, supporter, registration year, self-assigned accessibility badges for hearing impaired, colour blind, speech impaired and vision impaired residents, self-assigned pride badges that stack, and custom two- and three-dimensional badges built from a whitelist of components [Hearth design]; Resonite's supporter badges build the same way. The LIVE badge appears whenever you record or stream.

The Steward is the platform's own service resident, a verified account of kind `service`. It handles the account chores: username, pronouns, emails, group creation and quotas, storage sharing, deletion, badges and variables, about 30 commands; Resonite's account bot handles a similar list. It also answers plain language, because it is an agent speaking through the same Threshold protocol as everyone else, with its charter public. [Hearth design] Phase 3.

## Accessibility, comfort and language

Comfort settings travel with the resident across devices and sessions: snap turn, vignette, height, seated mode, reduced motion. Colour-blind palettes, UI scale, one-handed operation and a text-first mode cover the rest. Subtitles and captions run through Murmur's Listen mode, which captions the room live on your own device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)). Locales load from crowd-sourced translation files, and Resonite uses the same mechanism for its 25 languages ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); the public-release target is the same 25. In-world localisation components drive text by locale key. Agent interpreters caption and translate live, consent-gated like every perception. [Hearth design] English ships in the MVP; locales land in Phase 3.

## Desktop, devices and running the client

Desktop mode has parity in every tool: the same inspector, doors and saving. The window runs windowed or fullscreen. Gamepad lands in Phase 3 as a first-class input source, where Resonite's is preliminary ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The desktop mirror shows your monitor as a private-space surface and the file browser imports from your drives [Hearth design]; Resonite's dash carries both.

The command line is documented and grouped by job [Hearth design]; Resonite groups its 57 arguments the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Group | Covers |
|---|---|
| Display and device forcing | Screen mode, device selection, 360 and static camera modes |
| Joining and opening | Join a session or open a world at start, follow LAN sessions |
| Data paths and repair | Database, cache and log locations, repair and export |
| Save and sync switches | Never-save testing flags, conflict forcing, record cleanup |
| Kiosk and interface | Kiosk mode, no interface, intro tutorial on and off |
| Watchdog and logging | Freeze watchdog file, verbose logging |
| Network forcing | LAN only, cloud profile selection, invisible on login |
| Automation and camera presets | Drone presets, bootstrap hooks, recipes for conventions and classrooms |
| Extensions | Extension loading and validation flags |

Configuration files serve per audience: a school lab, an arcade cabinet and a developer machine each get a startup file [Hearth design]; Resonite recommends the same pattern for its universes. Core flags ship in Phase 2, the complete set in Phase 3.

## The public API

A versioned REST API with push over WebSocket covers sessions, users, contacts, messages, records, storage, groups, variables and platform statistics [Hearth design]; Resonite's SkyFrost API exposes a similar surface. Tokens carry scopes and are revocable. Resonite calls its own API "heavy WIP" with no support or guarantees ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); Hearth documents it, versions it and guarantees it within a major version. [Hearth design] Users: the Steward, bots as service residents, community dashboards, and room for the tool ecosystem that grew around Resonite's SkyFrost API. Phase 3.

## Organisations

An organisation is a managed private instance of Hearth on the open kernel [Hearth design]; Resonite's Universes are the comparison ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). An organisation gets a private session list and single sign-on through OIDC and SAML. Branding covers name, icon, splash, default home, default tools and default avatars. Versions pin, so a semester cannot break mid-term. Deployment runs on-premise or in a private cloud, and a custom API domain keeps traffic inside the boundary. Administration covers batch account creation, group management and monitoring. Use cases are Resonite's own: education, business, government and research. Phase 4.

## Community programs

Guides certify through a course and a code of conduct [Hearth design]; Resonite's mentor program works the same way. Office hours run on a published schedule. Build jams and competitions recur, tutorials and a wiki accept edits from anyone, and the welcome kit gives every account tools and examples. A brand and press kit ships with a colour palette, as Resonite publishes one. Translation contributions land in the locale files, and contributing to the open kernel is possible by design, where contributing to Resonite's engine "is not possible at the moment" ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Phase 3.

## What agents see

The home screen's apps are reachable through Threshold: every panel publishes its accessibility tree and `ui.activate` presses the same nodes a finger does ([UI framework](../03-architecture/06-ui-framework.md)). An agent can walk someone through publishing a world or read the storage screen aloud. The Guide reference resident is the always-available guide, with tours, the first-contact disclosure and scene queries in its reference code ([Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md)). The Steward is the first service resident.

Tools follow the same rule: each of Resonite's 24 documented tools and the rest of its 30 tool components has a Hearth equivalent built as a Prototype, so an agent drives it through Threshold `tool.*` calls exactly as a hand does. [Hearth design] Resonite's ToolSimulator drives tools from logic; Threshold makes that a protocol ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

| Resonite tool | Hearth tool | Phase |
|---|---|---|
| Dev Tool, Inspector Tool | Inspector with gizmos | P2 |
| ProtoFlux Tool | Ember tool: graph and text of one model | P2 |
| Shape Tool | Shape tool: Chisel primitives with parameters | P2 |
| Material Tool, Color Tool | Material tool and colour tool | P2 |
| Light Tool, SpotLightTool, SunMover | Light tool with a sun mode | P2 |
| Grabbable Setter, Character Collider Setter | Interaction and collider settings in the inspector | P2 |
| Component Clone Tool, Duplicator Tool | Component stamp and duplicate | P2 |
| Glue Tool | Glue, with a bake-into-one-mesh option | P2 |
| Mesh Visibility Tool, Camera Object Hider | Visibility and camera layers | P2 |
| Meter Tool, Labeler Tool, Controller Diagnostic | Measure, labels, device diagnostic | P2 |
| Microphone | Microphone tool, with dictation through Murmur | P2 |
| Rig Tool, with avatar setup | Rig tool and the avatar setup wizard | P2 |
| RawDataTool | Tool bindings: buttons to actions | P2 |
| ToolMultiplexer, tool shelf, equip | Multitools, wrist shelf, equip and dequip | P2 |
| Mesh Tool, Object Slicer Tool | Mesh editing and slicer | P3 |
| Line Brush, Plane Brush, ParticleSpray, Wiggler | Brushes: lines, planes, particles, wiggle | P3 |
| Camera Control Tool, Interactive Camera | Camera tool: photo, video, stream | P3 |
| Rig Mesh Transfer Tool | Retarget tool | P3 |
| Gaussian Splat Tool | Splat tool | P4 |

## Phases

The phases match the matrix and the [roadmap](02-roadmap-and-staffing.md).

| Phase | Resident experience and platform services |
|---|---|
| Phase 2 | Private space and the home screen core, widgets, the context menu, world templates, doors, inventory and links, invites, session settings, the avatar setup wizard, rig, shape and material tools, basic video playback, voice modes |
| Phase 3 | Finding worlds, contacts and messages, public libraries, groups, homes finished, nameplates and badges, the Steward, the public API, locales, guides and community programs, gamepad, the complete command line |
| Phase 4 | Organisations, the Linux client |

Tracker calibration and fit tuning follow the matrix into Phase 3, as do the tool phases above.

Class follows the matrix. The private space, the home screen, the context menu, the default world templates, the inventory, invites, session settings, the tools in the hand, world publishing and the restrictions on the trust ladder are core rows and hold the gates. Widgets, Doors, the avatar setup wizard, voice modes and everything else in the Phase 3 row are tail: they are scheduled, and they may slip a phase without holding a gate.

## Where to read next

- [Feature completeness against Resonite](../07-appendix/05-resonite-feature-parity.md) is the matrix this document implements.
- [Research report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md) holds every Resonite fact cited above.
- [Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md): roles, capabilities, ratings.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md): session kinds, Keeper handover, voice.
- [Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md): records, provenance, packages.
- [UI framework](../03-architecture/06-ui-framework.md): panels, the accessibility tree, dictation.
- [Independent AI residents](../04-ai/02-independent-ai-residents.md): account model, trust ladder, service residents.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md): moderation, children, enforcement.
- [Inference gateway and economics](../04-ai/08-inference-gateway-and-economics.md): what the cloud sells.
- [Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md): the four reference residents.
- [Residents and personas](../02-vision/02-residents-and-personas.md): the people this document serves.
- [MVP definition](01-mvp-definition.md) and [Roadmap and staffing](02-roadmap-and-staffing.md): scope and phase gates.
:::


::: {.doc}
# Phase 0 benchmarks {#phase-0-benchmarks .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

Numbers from one machine, on one day, from the code at this commit. They are a baseline, not a
claim. No charter target is called met by them.

## Machine and method

| | |
|---|---|
| CPU | Intel Core i7-10875H (Family 6 Model 165), 8 cores, 16 logical |
| Memory | 32 GB |
| OS | Windows 11 (10.0.26100), x64 |
| Runtime | .NET 10.0.16, workstation GC |
| Build | Release, no debugger attached |
| Date | 2026-12-29 |

The harness is `tools/benchmarks`, hand-rolled because the solution adds no package beyond the
test stack. Each benchmark warms up with three runs, then times 21 batches and reports the median
batch as the cost per operation, with the 95th percentile so a tail is visible. Where the kernel
counts its own work, the count is printed beside the time, so a number cannot drift from what
actually ran. Run it with `dotnet run -c Release --project tools/benchmarks`, or `--quick` for a
shorter pass.

## Results

| Operation | Median | p95 | Verified count |
|---|---:|---:|---|
| One tick of an idle world (60 Hz budget is 16.67 ms) | 76 ns | 344 ns | 0 signal evaluations |
| One root change through a chain of 50 signals | 3.01 µs | 3.11 µs | 51 evaluations |
| One root change fanned to 1,000 leaves | 70.2 µs | 81.9 µs | 1,001 evaluations |
| Render packet, 2,003 draws | 3.31 ms | 3.39 ms | |
| Chronicle append | 499 ns | 956 ns | |
| Canonical hash, 2,005 entities | 9.46 ms | 12.6 ms | |
| `World.Commit`, one field through the front door | 2.26 µs | 2.51 µs | |
| Replication event, encode and decode | 95 ns | 97 ns | |
| Kindling parse and print, the Door vector | 20.7 µs | 21.5 µs | |

The raw output is in [`RESULTS.md`](../../tools/benchmarks/RESULTS.md).

## What they say

**Idle costs nothing.** An idle tick is 76 ns, two hundred thousandths of the 16.67 ms budget,
and the kernel's own counter confirms zero signal evaluations. This is charter commitment 4 as a
measurement: a world where nothing changes does no work. At this cost the tick loop itself is not
what limits a session; the 60 Hz timer's resolution dominates long before the loop does.

**Each signal computes once, and cheaply.** The chain evaluates exactly 51 nodes for one change
and the fan-out exactly 1,001: no node ran twice. The per-node cost is about 59 ns in the chain
and 70 ns in the fan-out. A world with ten thousand dependent signals changing every tick would
spend about 0.7 ms of the 16.67 ms budget on evaluation.

**The front door is cheap enough to be invisible.** A commit that passes schema checks, the
permission check across four sources, the relation index, the layer write, the chronicle entry
and the replication hook costs 2.26 µs. A handler that writes a hundred fields per tick spends
0.23 ms. The front door being the only way in does not make it a bottleneck.

**Chronicle and replication are not the wire's cost.** Appending a chronicle event costs 499 ns;
encoding and decoding a replication event 95 ns. At a thousand events per second the chronicle
costs half a millisecond per second of wall time.

**The canonical hash is the operation to watch.** Hashing 2,005 entities takes 9.46 ms, which is
4.7 µs per entity and more than half of a 16.67 ms frame. Nothing in Phase 0 hashes per tick, so
this is not a problem today. It becomes one if a design wants the hash on a hot path: a snapshot
per tick, or a hash compared on every replication batch. The first optimisation is clear and
structural: the hash serialises the whole world every time, when a world that changed one field
has changed one entity. An incremental hash over per-entity digests would make the cost
proportional to what changed. That is a Phase 1 design decision, recorded here so it is not
discovered late.

**The packet build is proportional to the scene, as it should be.** 2,003 draws build in 3.31 ms,
or 1.65 µs per draw. That is a full rebuild with no culling, no caching and no delta: Phase 0's
builder walks every visible entity and composes every transform. At 2,000 draws it is a fifth of
the frame; at 10,000 it would be the frame. The presentation contract already carries
`posesOnly` and `relight` flags for the renderer to skip work; the builder does not yet exploit
them, and does not yet cache a static scene's draws. Those are the obvious Phase 1 rows, and
this number is the reason to schedule them.

**Kindling's structure parser is fast enough for a save hook.** Parsing and printing the Door
vector, the richest Ember in the corpus, takes 20.7 µs. A linter that runs on every keystroke
across a pack of a hundred Embers would still be under 2 ms.

## What is not measured

- Nothing here involves a renderer, a network, or a second process. The numbers are the kernel
  alone in one process.
- The Chisel spike has its own report,
  [`07-chisel-spike-results.md`](07-chisel-spike-results.md), measured on the same machine.
- Memory: no benchmark reports allocations. The packet build and the canonical hash both
  allocate per call, and the GC pauses visible in the p95 of the idle tick (344 ns against a
  76 ns median) are the first place to look.
- No measurement has been made against any other platform. The charter's 10x is a target these
  numbers will be compared against once the measurement week has produced the other side.
:::


::: {.doc}
# Phase 0 log {#phase-0-log .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

One row per Phase 0 work item, with what exists, what is verified, and what is blocked and on
what. Written at the end of the first building session. The repository is the evidence: every
"verified" below names a test or a command that a reader can run.

Status words mean: **done** (the output exists and is verified), **partial** (some of the output
exists; the rest is named), **blocked** (cannot run on the available machine; what it needs is
named), **not started**.

## The ten rows

| Work | Status | What exists | Verified by |
|---|---|---|---|
| Measurement week | **blocked** | Nothing. The protocol is written in the charter. | Needs a person with Resonite and a headset. |
| Specifications v0 | **done** | Five specs under `specs/`: entity-schema (meta-schema, 17 vectors), presentation (layout, 5 golden-byte vectors), threshold (wire contract), replication (wire contract, envelope, event encoding), kindling (EBNF, printer rules, 8 vectors). | 9 + 8 + 4 + 9 vector and contract tests read the vectors, so spec and code cannot drift. |
| Renderer spike | **blocked** | The presentation contract the renderer will implement, with a codec proven against hostile input. No renderer. | Needs Godot and Unity installed and a person to wear a headset. Gate G1 is open. |
| Kernel skeleton | **done** | Entity tree, components, relations with the three on-removed rules, opinion layers, the one front door, permissions across four sources, the chronicle with replay, canonical form and content hash, the signals-first reactive core with the 60 Hz five-phase tick loop, records and stores, the packet builder, the headless host. `dotnet test` is green headless with no renderer. | 114 kernel tests; charter commitments 3, 4, 5, 6, 7, 9 and replay are tests; architecture rules are checked against compiled metadata. |
| Voice spike | **blocked** | Nothing. | Needs API keys for three provider combinations. |
| Proof of process study | **not started** | The questions are listed in the research. | Needs a researcher and provider contacts. |
| Legal review | **blocked** | The four accountability questions are in [Independent AI residents](../04-ai/02-independent-ai-residents.md). | Needs counsel. |
| Trust ladder design | **done** | [Trust ladder for AI residents](../04-ai/10-trust-ladder.md): numeric limits per tier, a reputation formula with a worked example, the enforcement table, the complaint and appeal process. The kernel already enforces the tier admission, the per-tier scopes and the per-minute rate. | Written before any agent has registered. The formula's worked example is checked arithmetically. |
| Chisel spike | **partial** | [Chisel spike results](07-chisel-spike-results.md). The v0.6.0 Windows release, SHA-256 verified against the published digest, driven as a CLI and as an MCP server over stdio, timed on this machine: 5.77 ms in-process, 14.82 ms per CLI spawn, 3.28 ms per call over a long-lived MCP process. The GBNF grammar exported. The critique lint shown catching a real flaw. | The roadmap's row asks for the **C ABI bound from .NET at a pinned commit**. The Windows release has no C ABI library; the binding needs the Rust crate and a Rust toolchain. Driving the executables measures the engine, not the binding. |
| Murmur spike | **blocked** | Nothing. | Needs Rust and a C++ toolchain to build the engine. |

## What the first session added beyond the rows

- **Threshold protocol v0 implemented.** A server (NDJSON JSON-RPC over localhost TCP), seven
  Phase 0 tools with capability checks, the budget header, untrusted marking of resident text,
  and a Python client that joins a headless world and reads a scene. A 34-check end-to-end smoke
  test runs host and agent in one command. This is the Phase 1 "Threshold" row's first slice.
- **Replication v0 over a loopback.** A Keeper's chronicle reaches a participant as snapshot plus
  batches through the spec's envelope, and the participant's replica hashes identically to the
  Keeper's. Atomic change sets stay atomic on the wire; a malformed batch is refused whole.
- **Kindling's structure parser and canonical printer.** The Door Ember from the behaviour design
  prints byte for byte after a parse. The printer is a fixed point of the parser. Expressions and
  bodies are kept verbatim for the Phase 1 VM.
- **The first corpus fixture**, `first-light`, frozen at
  `ed123be6a436586cfd7f8e29d903eff5040c42fd6e38c9d27642530757de4d46`.
- **Benchmarks on this machine**, in [Phase 0 benchmarks](05-phase-0-benchmarks.md), with the
  kernel's own evaluation counts printed beside the times so the numbers cannot drift from what
  ran.

## Bugs the tests found

Each of these was found by a test written to prove something else, which is the point of writing
the commitments as tests.

- A world written by hand or by another tool loaded with an **empty tree**: the loader trusted the
  document's own `children` and `components` lists instead of deriving them from `parent` and
  `owner`. Now `parent` and `owner` are the source of truth, declared order is kept, and stale
  lists are repaired.
- A corrupt record could crash the world loader with an untyped `KeyNotFoundException`
  (a component without `schema` or `major`). Now a typed `FormatError` naming the path. Found by
  the decoder fuzz.
- A draft opinion on a shared entity's position did not reach the drafter's own render packet:
  the transform walk read shared fields only. Now a view-aware walk.
- `events.since(0)` returned `Gone`. Sequence 0 means "from the beginning"; it is gone only when
  events were dropped before the requested point.
- A chat line was recorded as a system alert, so agents subscribed to `world.delta` never saw
  it. Chat is its own event, gated by `social.read`.
- A replication event was written 12 bytes short: the writer assigned an offset where it should
  have added, so two fields were written over the header.
- The disk record listing threw if one file was corrupt.

## Decisions taken in this session

These were taken to keep moving and are easy to change. Each is a starting value, not a
conviction.

- **.NET 10** for the kernel, with the SDK installed per user (`~/.dotnet`) and no admin rights.
  The roadmap left the kernel language open.
- **NDJSON over TCP on localhost** for Threshold v0. The design's WebSocket transport comes with
  the desktop client in Phase 1.
- **A local pre-shared token** for Threshold v0 authentication, minted by the host per agent at
  start-up. The design's OAuth flow fills the same `authenticate(token)` shape.
- **v0 authentication is by token the operator hands over.** There is no registry yet.
- **Schemas for native components are embedded JSON**, loaded by `SchemaRegistry.CreateDefault`.
  The Phase 1 "schemas from source generators" row replaces the hand-written files.
- **The canonical hash serialises the whole world.** Fine for Phase 0; the benchmarks document
  says why it is the first thing to make incremental.

## The gate

**Gate G1** (the renderer decision, end of week 4) is **open** and cannot close on this machine.
Everything that does not depend on it has been built to the protocol boundary: the presentation
contract is frozen with golden vectors, and a Godot or Unity backend implements that contract
without touching the kernel.

## Environment note

The first `dotnet` run created an ASP.NET development certificate in the current user's
certificate store. Nothing in Hearth uses it; it is a side effect of the SDK's first-run
experience. It can be removed with `dotnet dev-certs https --clean`.
:::


::: {.doc}
# Chisel spike results {#chisel-spike-results .doc-title}
::: {.docmeta}
Status: draft. Version: 0.1. Updated: 2026-12-29.
:::

# Chisel spike: Sculta v0.6.0 on this machine

Status: spike report, Phase 0. Numbers are from this machine only.

**Machine:** Intel Core i7-10875H (Family 6 Model 165), 8 cores / 16 logical, Windows 11
(10.0.26100), 32 GB. **Sculta:** v0.6.0, the Windows x86_64 release.

## Provenance

The Windows release was downloaded once and verified before anything was run.

| Item | Value |
|---|---|
| Asset | `sculta-windows-x86_64.zip` |
| Size | 7,278,409 bytes |
| SHA-256 (published on the release) | `0467e5962d864999de5ab58f8b05f6f985e385308d80cd35a3e6652e7548efba` |
| SHA-256 (measured locally) | `0467e5962d864999de5ab58f8b05f6f985e385308d80cd35a3e6652e7548efba` |

The match is what allowed the archive to be extracted and run. The archive holds two
executables and nothing else: `sculta.exe` (the command line) and `sculta-mcp.exe` (an MCP server
over stdio). There is no C ABI library in the Windows release; an in-process binding needs the
Rust crate, which is why the design vendors the source at a pinned commit.

## What was driven, and how

A three-line mug: a shelled cylinder for the body, a torus cut by a box for the handle.

```
body = cyl(r=0.040, h=0.095, segs=48) | shell(t=0.004, open_top=true)
handle = torus(R=0.028, r=0.006, segs=32) | rot(90, 0, 0) | move(0.046, 0, 0.0475) | intersect(box(0.02, 0.02, 0.06, at=(0.046, 0, 0.0475)))
mug = body | add(handle)
```

Three paths were exercised, each from a worker process with `--no-fs --strict`, so the engine
could touch no file:

1. **CLI, one process per call** (`sculta eval --json`): the simplest sidecar.
2. **MCP over stdio, one long-lived process** (`sculta-mcp.exe`, JSON-RPC 2.0, protocol
   2024-11-05, tools `eval`, `inspect`, `tx`, `export`): the shape the design prefers for an
   agent runtime inside a host.
3. **Grammar export** (`sculta spec --gbnf`) and **critique lint** (`sculta lint --critique`).

## Results

| Measurement | Median | p95 | Runs |
|---|---:|---:|---:|
| Evaluation, as Sculta reports it (`elapsed_ms`) | 5.77 ms | 6.72 ms | 50 |
| CLI end to end: process spawn, evaluate, parse JSON | 14.82 ms | 16.99 ms | 50 |
| MCP `initialize` handshake | 3.7 to 5.8 ms | | 2 |
| MCP `eval` with a unique script per call | 3.28 ms | 4.45 ms | 30 |
| of which Sculta's own evaluation | 2.96 ms | | 30 |
| MCP `eval` with an identical script (cache hit) | 0.43 ms | 0.60 ms | 20 |

The shape budgets in the Chisel design are 50 ms soft and 2 s hard. This mug is far inside them
on every path. The spike does not measure a large model; the design's own limits (1,024
statements, 50,000 faces per part) are what a real budget test must exercise.

### What the engine checks, and reports

Every part comes back with a typed geometry report. For the mug: `watertight: true`,
`consistent_winding: true`, `non_manifold_edges: 0`, `boundary_edges: 0`, `degenerate_faces: 0`,
`genus: 0`, Euler characteristic 4, 710 faces, signed volume 1.098 × 10⁻⁴ m³. The body alone is
tagged by region (`cavity`, `bottom`, `side`, `top`), which is what a Threshold tool would show an
agent.

### Two findings beyond timing

- **Errors are typed with a line number and a fix.** The first draft used `rot(rx=90)`. The answer
  was `line 3: | rot(): unknown keyword argument 'rx' (accepts positional arguments only)`. The
  exit code was still 0; the failure is in the JSON (`"ok": false`). A worker must read the body,
  not trust the code.
- **The critique lint caught a real flaw in the mug.** `lint --critique` returned
  `FLOATING_SHELL` on the `mug` part: "2 disconnected shells in one part (overlap/union or split
  into named parts)". The handle touches the body but does not fuse with it. That is exactly the
  class of mistake the lint exists for, found on the first thing it was shown.

### Caching is by content

An identical script evaluated again costs 0.43 ms over MCP, because the server answers from
cache. This lines up with the behaviour design's "compiled code is cached by Ember content hash":
a `shape` block whose parameters have not changed re-evaluates for free. A benchmark that does not
vary the script measures the cache, not the engine; the numbers above vary one radius per call.

### The grammar is exportable as GBNF

`sculta spec --gbnf` writes a 3,034-byte grammar in the format llama.cpp, XGrammar and vLLM
accept for constrained decoding. A model writing a `shape` block can therefore be constrained to
valid Sculta-Pipe syntax before the evaluator ever checks names, arguments or geometry. The two
layers compose: grammar-constrained syntax, then the engine's typed semantic checks.

## What this settles for Hearth

- The sidecar design is sound and cheap: a few milliseconds per evaluation, far under budget.
- A long-lived MCP process is about four and a half times cheaper per call than spawning the
  CLI, and is the right shape for an agent runtime that shares a host.
- The MCP `eval` tool takes `code`, not `script`, and caches by content.
- The in-process binding (the Rust crate) is still the right end state for the kernel's own
  service; this spike shows the sidecar is a fine bridge until then.
- A worker must treat the JSON body as the result, since a failing evaluation can exit 0.

## Not done here

- The real in-process binding, which needs Rust and the crate.
- A budget test at the design limits.
- Feeding the engine's output into the render path as an asset (Chisel's mesh becomes a
  content-addressed asset; that path is a Phase 1 row).
:::
