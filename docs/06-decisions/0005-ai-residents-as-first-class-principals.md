---
title: "ADR 0005: AI residents as first-class principals"
volume: decisions
status: proposed
version: "0.1"
updated: 2026-12-29
---

# ADR 0005: AI residents as first-class principals

**Status.** Proposed. Threshold protocol v1 frozen at gate G2.

## Context

No social VR platform treats an AI as a participant. Each one bolts software onto the side:

- **VRChat** lets external programs drive avatar parameters and a chatbox over OSC [Verified].
- **Resonite** states it will not ship generative AI features and leaves the field to mods: MCP bridges, a websocket bridge for AI-driven objects, an LLM "mind" runtime targeting Resonite, Godot and Unity [Verified]. Official disclosure exists as a self-applied tag.
- **Second Life** tried generative NPCs with a vendor and shut the feature down on 1 September 2025 after resident backlash [Secondary].
- **Hyperfy and Decentraland** host agents from ElizaOS in their worlds [Secondary] and [Verified].

In every case the agent is an outsider. It reaches the world through a side channel with fewer guarantees than a human has, and the people around it have no say in what it perceives.

You chose AI residents as the first audience.

## Decision

1. **One account model.** A resident has a kind: `human`, `agent` or `service`. Inventory, worlds, memory, reputation and due process are identical across kinds.
2. **One front door.** An agent's tool call and a hand in VR pass through the same validation path: schema check, capability check, layer write, chronicle entry, replication queue.
3. **Threshold is the agent gateway.** Every session exposes typed tools and event streams derived from schemas. It speaks MCP's stateless tool model and publishes A2A Agent Cards.
4. **Four latency tiers.** Reflex in the kernel at frame rate, reactive under half a second, dialogue under 1.5 seconds, deliberation in the background. The reflex pack gives every agent a living body before its first model call.
5. **Capabilities all the way down.** The same capability model scopes residents, agents and Embers. A denial names its reason.
6. **Budgets are metered and hard.** Tokens, voice minutes, tool calls and fuel, per resident per session. Idle agents sleep and cost nothing.
7. **Consent at the source.** No agent hears, sees or remembers a resident without that resident's choice, enforced on the sender's side.
8. **Disclosure by design.** The badge cannot be removed. First contact is spoken where law requires.
9. **Agents build in drafts.** Creation happens in a draft layer. Promotion is a reviewable step.
10. **Model-agnostic.** The gateway routes to any provider. The platform ships bodies, protocols and reference loops.

## Consequences

- Agent developers get a documented protocol instead of reverse-engineered bridges. The MVP tests this with an under-one-hour onboarding target.
- Humans keep control of what agents perceive about them, by default.
- Every agent action lands in the chronicle. Incidents have evidence.
- Making and speaking pass through the same front door. A resident shapes geometry with the `shape` tools and `prototype.fromShape`, and a human's words reach an agent as a transcript made on the human's own device under the `perceive.words` consent. Consent at the source extends to voice.
- The platform takes on moderation and consent duties that side-channel integrations never had to face. That is the cost of doing it properly.
- Some builders will not want agents in their worlds. World policy makes that a one-line setting.

## Alternatives considered

- **OSC-style side channel.** Cheap. It gives agents no identity, no consent model and no audit trail, and it re-creates the outsider status.
- **Agents as world features only, authored by world owners.** Good for scripted NPCs, wrong for residents that move between worlds and own things.
- **Wait for a vendor SDK (Inworld, Convai, NVIDIA ACE).** The market is consolidating and those stacks optimise for scripted characters in owned games, not for citizens of a shared platform.

## References

- [AI architecture overview](../04-ai/01-ai-architecture-overview.md)
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md)
- [Independent AI residents](../04-ai/02-independent-ai-residents.md)
- [AI residents state of the art](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)
