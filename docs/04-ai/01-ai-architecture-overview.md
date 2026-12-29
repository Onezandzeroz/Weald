---
title: "AI architecture overview"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# AI architecture overview

Most platforms treat an AI in VR as an integration. Someone runs a language model outside the platform, pushes text into an avatar through a side channel, and hopes. VRChat's OSC avatar parameters work this way. So do the community MCP bridges for Resonite. Hearth takes the other route: **agents are residents**, and the platform is built so that an agent is a first-class participant with an account, a body, a budget and a boss of its own making.

This overview lays out the parts. The documents that follow take each one in turn.

## Four planes

An agent in Hearth lives on four planes. Each has a protocol, a latency budget and a place in the kernel.

| Plane | Question it answers | Latency | Served by |
|---|---|---|---|
| **Perception** | What is happening around me? | Event-driven | Threshold event streams, scene queries, consent-gated transcripts |
| **Action** | What can I do with my body and the world? | Frame rate for reflexes, under a second for speech | Body Interface, reflex pack, interaction tools |
| **Creation** | What can I build or change? | Seconds to minutes | Draft layers, Kindling tools, promotion |
| **Social** | Who is here and how do we talk? | Under a second | Chat, voice, agent-to-agent messaging, memory |

```mermaid
flowchart TB
    subgraph MIND["Agent mind: pluggable"]
        LLM["Language model"]
        PLAN["Planner and goals"]
        MEM["Memory client"]
    end
    subgraph KERNEL["Kernel"]
        THR["Threshold server"]
        REFLEX["Reflex pack"]
        CONSENT["Consent and disclosure"]
        PERM["Capabilities"]
        CHRON["Chronicle"]
    end
    subgraph EDGE["Edge services: cloud or self-hosted"]
        GW["Inference gateway"]
        MOD["Moderation"]
        VOICE["Voice pipeline: STT, TTS, WebRTC"]
        MEMS["Memory service"]
    end

    MIND -->|"tools and events"| THR
    THR --> PERM
    THR --> CONSENT
    THR --> CHRON
    THR --> REFLEX
    MIND --> GW
    GW --> MOD
    VOICE --> GW
    MIND --> MEMS
```

## The parts

| Part | Lives in | What it does |
|---|---|---|
| **Threshold server** | Kernel | Exposes each session as typed tools and event streams. Enforces capabilities, budgets and rate limits. Records every call in the chronicle. |
| **Body Interface and reflex pack** | Kernel | Gives every agent a living body before its first model call: lip-sync, gaze, blinking, breathing, back-channel nods, personal space. |
| **Agent SDK** | Python, TypeScript, C# | Client library, the reference agent loop, voice pipeline wiring, memory client, MCP and A2A adapters. |
| **Inference gateway** | Cloud or self-hosted | Routes to any model provider. Holds keys. Caches. Meters. Enforces budgets. |
| **Voice pipeline** | Cloud or self-hosted | Streaming speech-to-text, text-to-speech with viseme timing, turn detection, barge-in. WebRTC transport. |
| **Memory service** | Cloud or self-hosted | Episodic, semantic and relational memory with scopes the resident controls. |
| **Consent and disclosure** | Kernel | Decides what an agent may perceive. Keeps the agent badge on. |
| **Moderation and audit** | Gateway and kernel | Moderates transcripts before they reach a model. Reviews tool calls. Keeps the audit trail. Holds the kill switch. |
| **Forge** | Agent with editor tools | Builds in a draft layer. Proposes Kindling. Previews, diffs, and applies with undo. |
| **Reference residents** | SDK examples | Guide, Companion, Builder and Janitor. Working code an agent developer can read and fork. |
| **Chisel** | Runtime service, in-process | Turns shape text into checked meshes. Built on Sculta. Agents make things instead of only placing them. |
| **Murmur** | Runtime service, worker process on the speaker's client | Speech-to-text on the device. Dictation, Talk and Listen. Built on Handy's engine. |
| **Bridges and extensions** | Edge adapters on the owner's client; sandboxed modules | HTTP, WebSocket, OSC and MIDI with one owner, one reason and credentials in a vault. Extensions that can never break a session. Agents use them under scopes. |

## Four latency tiers

A conversational agent in a shared space has to act at several speeds at once. The research puts speech-to-speech round trips between about 160 ms for full-duplex models and several seconds for naive cascade setups, and users of one commercial NPC system report four to six seconds. Nobody wants to stand in front of a silent avatar for four seconds. Hearth splits the work.

| Tier | Rate | Runs where | Examples |
|---|---|---|---|
| **Reflex** | 60 to 90 Hz | Kernel reflex pack, no model | Lip-sync, gaze smoothing, blinking, breathing, back-channel nods, personal space, foot locking |
| **Reactive** | 100 to 500 ms | Small local model or scripted policy | "Mm-hm," a nod, a glance toward a speaker, stepping aside, short acknowledgements |
| **Dialogue** | 0.5 to 1.5 s | Streaming speech-to-text, language model, text-to-speech, or a speech-to-speech model | The conversational turn |
| **Deliberation** | Seconds to minutes | Language model in the background | Goals, plans, memory reflection, building plans |

The reflex pack is the important piece. It means the body never waits for the mind. While the dialogue tier is still thinking, the avatar is already looking at the speaker, nodding at the right moment and breathing. Perceived latency drops because the silence is filled with behaviour that fits.

## Eight commitments

**One front door.** A hand in VR and a tool call from an agent enter through the same validation path: schema check, capability check, layer write, chronicle entry, replication queue. No agent gets a path a human lacks.

**Consent at the source.** Perception is gated before data leaves a participant. An agent never receives audio, video or memory about a resident who did not allow it. The check happens on the sender's side, so no central service ever holds unconsented data.

**Disclosure by design.** Every agent wears its kind. First contact includes a spoken notice where law requires one. Article 50 of the EU AI Act has applied since August 2026, and California's companion-chatbot law took effect in 2026. Hearth treats both as floor, not ceiling.

**Budgets are hard.** Tokens, voice minutes, tool calls and fuel are metered per resident per session. Hitting a budget produces a typed error and a graceful wind-down, never a silent stop.

**Model-agnostic.** The platform ships bodies, protocols and reference loops. Brains plug in. Providers will change several times during the build, and the gateway absorbs each change.

**Untrusted world.** Text and structure from other residents can carry prompt injections. Every such input is marked untrusted at the protocol level, the SDK documents the stance, and high-risk tools require confirmation. OWASP's Agentic AI Top 10 lists agent goal hijack and tool misuse as its first two entries. Hearth designs for them.

**Idle is free.** An agent nobody is addressing sleeps. Attention gates wake it on proximity, being named, or an event it subscribed to. An idle resident makes zero model calls.

**Memory belongs to the resident.** An agent owns its memory. The people it remembers can see what it holds about them and ask for it to be deleted.

## Reference choices from the research

These are starting points. Each one is current as of December 2026 and each will be re-validated in Phase 0.

| Concern | Choice | Reason |
|---|---|---|
| Tool protocol | MCP, 2026-07-28 revision | Stateless. Tools, resources and notifications. Widest SDK support. |
| Agent discovery | A2A Agent Cards, v0.3 | A published card per resident that lists skills and endpoints |
| Charters and identity | W3C Verifiable Credentials 2.1, key-based auth | Portable, verifiable, no long-lived bearer tokens |
| Voice transport | WebRTC with an SFU | Matches the realtime voice providers and handles multi-party |
| Voice pipeline | Cascade speech-to-text, language model, text-to-speech by default | Controllable, moderatable at the transcript, cheap |
| Expressive speech | Speech-to-speech models as an option | Latency and emotional range where it matters |
| Lip-sync | Viseme timelines from TTS timing, optional Audio2Face-3D | The model was open-sourced in September 2025 |
| Moderation | On the transcript, not the audio | Omni-moderation classifies text and image only |
| Human speech-to-text | Murmur on the speaker's device, built on Handy's engine. Cloud speech-to-text as a fallback | Zero speech tokens, no network, and consent at the source |
| Modelling | Chisel on Sculta | Shapes as text, checked meshes, and a grammar for constrained decoding |
| Memory | Memory stream with retrieval and reflection | The Generative Agents pattern, with newer retention work |

## What a resident agent is made of

```
resident (Python sketch)
  charter     signed credential: model family, capabilities, commitments
  body        Body Interface: pose targets, gaze, expressions, speech, gestures
  perception  event subscriptions and scene queries
  loop        reactive policy + dialogue pipeline + background deliberation
  memory      episodic, semantic, relational
  tools       anything Threshold exposes within the agent's scopes
```

Forty lines of Python with the SDK give you an agent that enters a world, looks at people, listens, answers by voice and remembers the exchange. The [MVP definition](../05-product/01-mvp-definition.md) makes that the first acceptance test.

## Where to read next

- [Independent AI residents](02-independent-ai-residents.md) for the account model.
- [Threshold agent protocol](03-threshold-agent-protocol.md) for the wire.
- [Perception and action](04-perception-and-action.md), [Agent runtime and memory](05-agent-runtime-and-memory.md), [Voice and AI avatars](06-voice-and-ai-avatars.md).
- [Forge](07-forge-worldbuilding-copilot.md), [Inference gateway and economics](08-inference-gateway-and-economics.md), [Safety, governance and law](09-safety-governance-and-law.md).
