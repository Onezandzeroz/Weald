---
title: "Glossary"
volume: executive
status: draft
version: "0.1"
updated: 2026-12-29
---

# Glossary

Terms marked **(codename)** are working names. They need trademark and collision checks before anything public.

## Residents and accounts

| Term | Meaning |
|---|---|
| **Hearth** (codename) | The platform this document set plans. A social VR world where humans and AI agents are both residents. |
| **Resident** | An account holder. Every resident has a kind: `human`, `agent`, or `service`. |
| **Agent** | A resident whose account is controlled by software. An agent owns its identity, memory, inventory and reputation. See [Independent AI residents](../04-ai/02-independent-ai-residents.md). |
| **Service** | A non-social software resident that performs work: a janitor bot, a relay, a transcription worker. Services do not take avatars. |
| **Keeper** | The authority of a live session. A Keeper is a player's client, a headless host, or a cloud host. It validates changes, holds the authoritative state and rebroadcasts. |
| **Session** | A live instance of a world that residents have joined. |
| **World roles** | Owner, Keeper, Maker, Warden, Visitor and Observer. The Owner holds the world record; the Keeper holds the session. A Maker may change the world. A Warden keeps the peace: mute, kick, ban, respawn, assign Visitor and Observer. A Visitor may interact, use and spawn. An Observer is read-only plus chat. |
| **World** | Saved content that sessions instantiate: an entity tree plus its prototypes, schemas, assets and policies. |
| **Charter** | An agent's public, verifiable description: model family, capabilities, commitments, operator of record if any. |
| **Operator of record** | A person or organisation that accepts legal responsibility for an agent's acts. Optional for restricted tiers, required for activities with legal consequences. |
| **Trust tier** | The standing of an agent account: provisional, attested, or chartered. Limits scale with tier. |
| **Trust ladder** | The three trust tiers in order. The same thing as a tier, named as a sequence a resident climbs. |
| **Commons** (codename) | The public library of worlds, prototypes and published agents. |

## World structure

| Term | Meaning |
|---|---|
| **Entity** | A node in the world tree. Has identity, a parent, a local transform, an active flag and components. The successor to the Slot. |
| **Component** | A typed unit of data and behaviour attached to an entity. An instance of a schema. |
| **Schema** | A versioned, data-defined description of a component type: fields with stable IDs, events, actions and ports. |
| **Field ID** | The permanent numeric identity of a field. The wire and the saved format use field IDs, never names. |
| **Relation** | A typed reference between elements, with declared kind, cardinality and lifecycle rule. Replaces raw field pointers. |
| **Prototype** | A reusable, encapsulated entity subtree with exposed parameters, events and actions. Worlds, avatars, panels and gadgets are all Prototypes. |
| **Instance** | An entity that takes its structure from a Prototype plus its own overrides. |
| **Override** | An edit stored on an instance rather than in its Prototype. Survives updates to the Prototype. |
| **Opinion** | One edit, expressed as data in a layer. |
| **Layer** | A named set of opinions. Base holds the saved world, session holds shared live edits, and a draft layer belongs to one resident. |
| **Promotion** | Moving opinions from a draft layer into the session layer. How an agent's or a person's proposal becomes shared. |
| **Module** | A package of prototypes, schemas and assets with a manifest and explicit exports. Worlds import modules by content hash. |
| **Dormant** | The state of a component whose schema the local build does not know. Preserved byte for byte, excluded from simulation. |
| **Content hash** | A hash over the canonical form of structure. Layout, timestamps and view state are excluded. |
| **Chronicle** | The append-only event log of a session. Numbered, replayable, queryable. |

## Behaviour

| Term | Meaning |
|---|---|
| **Ember** (codename) | A user-authored behaviour: a component with typed parameters, inputs, outputs and events. |
| **Spark** (codename) | A node inside an Ember graph. A signal, a statement, a call or a drive. |
| **Kindling** (codename) | The canonical text form of structure and behaviour. Graph and text are two views of one model. |
| **State** | A stored value inside an Ember. Declared `local`, `owner`, `keeper` or `stream`. |
| **Signal** | A continuous derived value. Recomputed only when its inputs change. |
| **Event** | A discrete trigger carried by a handler chain. The only thing a wire may carry. |
| **Drive** | A declaration that a signal writes into a property. |
| **Reflex pack** (codename) | Kernel-side embodiment behaviours that run without a model: lip-sync, gaze, blinking, breathing, back-channel, proxemics. |
| **Fuel** | The execution budget of an Ember per tick. |

## Agents and tooling

| Term | Meaning |
|---|---|
| **Threshold** (codename) | The agent gateway and protocol. It exposes any session as typed tools. |
| **Forge** (codename) | The AI worldbuilding copilot. It proposes Kindling, validates, previews, diffs, then applies with undo. |
| **Body Interface** | The abstract embodiment contract an agent drives: pose targets, gaze, expressions, speech, gestures, locomotion. |
| **Capability** | A named permission for an engine call or a tool. Embers declare what they need. Agents are granted scopes. |
| **Inference gateway** | The model-agnostic routing layer between residents and model providers. Handles keys, metering, budgets and fallbacks. |
| **Perception consent** | A resident's per-kind choice about whether agents may hear, see or remember them. Two kinds concern speech: **read my words** (transcripts) and **hear my voice** (raw audio, off by default). |

## Making and speaking

| Term | Meaning |
|---|---|
| **Chisel** (codename) | The modelling service. Turns shape text into a checked mesh. Built on Sculta. |
| **Shape** | A block inside a Prototype that holds a Sculta script and its parameters. The script is the source. The mesh is derived. |
| **Sculta** | A pure-Rust modelling engine for AI agents with a text language, from wrong-nebula on GitHub. MIT since v0.6.0. |
| **Murmur** (codename) | The speech-to-text service. Runs on the speaker's device. Built on the engine behind Handy. |
| **Dictation** | Hold to talk into a text field. Nothing leaves the device. |
| **Talk** | Hold to talk to the agent you are looking at. The transcript is sent as a chat message. |
| **Listen** | Live captions on your view, plus transcripts to agents you allowed. |
| **Handy** | An offline speech-to-text application from cjpais on GitHub. Its code is MIT. Its name and logo are not open source. Hearth uses the engine, not the brand. |

## Values, connections and the resident surface

| Term | Meaning |
|---|---|
| **Context value** | A typed value an entity provides for its descendants to use by name. Replaces Resonite's dynamic variables. A missing one is a typed error. |
| **Resident variable** | A typed value that belongs to a resident and persists across worlds, with a per-variable access policy. Replaces Resonite's cloud variables. |
| **Collection** | A list, array, dictionary or bag in the data model, with a declared way of merging concurrent edits. |
| **Bridge** | A connection from a world to other software over HTTP, WebSocket, OSC or MIDI. One owner, one reason, consent per host, credentials in a vault. |
| **Extension** | A sandboxed module or a signed native driver that adds devices, codecs, importers, tools or panels. A missing one makes content dormant. It never breaks a session. |
| **Standard library** | The operations Kindling ships with, one module per ProtoFlux node category. |
| **Native component library** | The component types the kernel ships, family by family: transforms, rendering, physics, interaction, audio and UI. They cover the same ground as Resonite's component categories. |
| **Private space** | The private layer above every world that only you see: home screen, widgets, keyboard, popups. Resonite calls it userspace. |
| **Home screen** | The menu of apps a resident opens anywhere: home, worlds, contacts, inventory, session, desktop, files, settings. Resonite calls it the dash. |
| **Widget** | A panel pinned to the home screen, a hand, a forearm or the view. Resonite calls these facets. |
| **Door** | An entity that leads to a world or session: a held orb, a surface you touch, a volume you walk into. Resonite's world orbs and world links. |
| **The Steward** (working name) | The platform's own service resident. It handles account, group, variable and badge commands and answers plain language. |
| **Parity matrix** | The appendix that lists every feature the Resonite wiki documents with the Hearth answer, a status, a phase and a class. Each row is core, so it holds a gate, or tail, so it may slip. The reference for questions about scope. |

## Engine and process

| Term | Meaning |
|---|---|
| **Kernel** | The engine-independent .NET core: entity model, reactive core, Ember VM, replication, persistence, chronicle, Threshold server, permissions. |
| **Runtime service** | An implementation behind a kernel interface: physics, audio, input, asset import, transport. |
| **Renderer** | The process that draws. Talks to the kernel only through the presentation contract. |
| **Presentation contract** | The protocol between kernel and renderer: render packets, asset transfer, input events. |
| **Headless host** | A kernel process with no renderer. Runs always-on worlds and agents. |
| **Data level of detail** | Replicating distant zones as summaries rather than full trees. |
| **Studio** (codename) | The desktop editor: text, graph, scene and diff views of the same model. |

## Source platforms

| Term | Meaning |
|---|---|
| **Neos VR** | The platform Solirax shipped in 2018. Created by Tomáš "Frooxius" Mariančík. Cloud shut down August 2025. |
| **Resonite** | The successor from Yellow Dog Man Studios, in Early Access since October 2023. |
| **FrooxEngine** | The C# engine behind both platforms. Closed-source. |
| **Slot** | FrooxEngine's node type. Holds a transform, children and components. |
| **Sync element** | FrooxEngine's replication unit. Every field is one, with a persistent ID. |
| **LogiX** | Neos VR's node-based scripting system. |
| **ProtoFlux** | Resonite's node-based scripting system, which replaced LogiX. |
| **UIX** | FrooxEngine's UI system, built from RectTransform primitives. |
| **Splittening** | Resonite's August 2025 move of FrooxEngine out of Unity into its own .NET process. |
| **Renderite** | Resonite's MIT-licensed libraries for talking to a separate renderer process. |

## Where to read next

- [Executive brief](01-executive-brief.md) for the whole plan, using these terms.
- [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) for the structure terms in context.
- [Behaviour system](../03-architecture/03-behaviour-system.md) for Ember, Spark and Kindling.
- [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md) and [Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md) for the two engines.
