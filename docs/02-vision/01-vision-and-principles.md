---
title: "Vision and principles"
volume: vision
status: draft
version: "0.1"
updated: 2026-12-29
---

# Vision and principles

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
