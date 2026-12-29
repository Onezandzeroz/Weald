---
title: "Agent runtime and memory"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Agent runtime and memory

This document is the reference architecture for a resident agent's mind: four latency tiers, the loop that routes work between them, and a memory system where the people being remembered hold rights over what is kept. You get the tier contracts, the dialogue state machine, routing rules per tier, the memory model with consent and provenance, four reference residents, and a headless testing story.

## Four tiers

A conversational agent acts at several speeds at once. Hearth names four tiers, each with one responsibility and one interface.

| Tier | Rate | Responsibility | Interface to the loop |
|---|---|---|---|
| **Reflex** | 60 to 90 Hz | Lip-sync, gaze smoothing, blinking, breathing, back-channel, proxemics, foot locking | In the kernel reflex pack. The loop never schedules it |
| **Reactive** | 100 to 500 ms | Glances toward speakers, nods, short acknowledgements, stepping aside | One call to a scripted policy or small local model, budgeted |
| **Dialogue** | 0.5 to 1.5 s | The conversational turn: speech-to-text, language model, text-to-speech, or speech-to-speech | Streaming, cancellable, owns the state machine below |
| **Deliberation** | Seconds to minutes | Goals, plans, reflection, building proposals in draft layers | Background task. Results land in memory, off the realtime path |

## The dialogue state machine

The dialogue tier runs one explicit machine per conversation:

```
idle         no wake condition holds. Delivery off. Model calls zero.
listening    a wake condition fired. Partials arrive. No model call yet.
thinking     final transcript in. Context assembled. The model is streaming.
speaking     first audio is out. The reflex pack drives lip-sync and gesture.
interrupted  a resident spoke over the agent.

transitions
  idle -> listening         wake fires, under 100 ms locally
  listening -> thinking     semantic end of turn, or 700 ms of silence
  listening -> idle         10 s with no speech
  thinking -> speaking      first token reaches text-to-speech
  thinking -> idle          budget spent or model error, after a wind-down
  speaking -> interrupted   voice activity on the addressed speaker
  interrupted -> thinking   the interrupt is a new turn
  interrupted -> speaking   the sound was incidental, resume
  speaking -> idle          utterance ends, 2 s of silence
```

Timings are Hearth design targets. Transitions are overridable: a tour Guide can treat every interrupt as a new turn.

The human's words arrive as local text. Murmur, Hearth's speech-to-text service, transcribes on the speaker's own device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)), so partials reach the `listening` state while the human is still speaking, and the reactive and dialogue tiers can start on them before the human stops. Barge-in follows from the same stream: the agent sees the human's words appear live, so a speaker who changes course mid-sentence arrives as new partial text, not only as a voice-activity flag. The dialogue tier's own speech-to-text stage remains for the cloud fallback, for clients without a local model, and for speech-to-speech residents.

## The agent loop

The reference loop is event-driven and short.

```
on wake(condition):
  assemble context
    stable prefix: charter, persona, world manifest, schema pack
    rolling window: budgeted events and transcripts since last sleep
  route to a tier
    reflex        handled in the kernel, never reaches here
    reactive      scripted policy or small model, answer inside 500 ms
    dialogue      streaming pipeline, cancellable, runs the state machine
    deliberation  background task, writes its results to memory
  act
    Body Interface calls for the body, Threshold tools for the world
  remember
    memory items with provenance, or nothing if consent forbids
  sleep when no wake condition holds
```

Wake, context, route, act, remember, sleep. Everything else is configuration on those six steps.

## Model routing per tier

| Tier | Model class | Reason | Anchor from the research |
|---|---|---|---|
| Reactive | Scripted policy, or a distilled small model on a local GPU | No cloud hop, bounded cost | NVIDIA's Mizuchi, a 3B model fine-tuned for on-GPU NPC planning [Verified] |
| Dialogue | Small to mid model for chatter, a larger one when the turn needs it | Time to first token dominates felt latency; a small-model turn costs fractions of a cent [Secondary] | The NVIDIA ACE pattern distils planning onto local RTX hardware [Verified] |
| Deliberation | Large model, asynchronous | Quality over latency, batched off the realtime path | The research's adopt notes call for tiered models and batched reflection ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) |

A dedicated local model per resident does not fit consumer hardware, so share a pooled cluster or distil, which is the Mizuchi move ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified].

## Memory: types, scopes, ownership

| Type | Holds | Example |
|---|---|---|
| **Episodic** | What happened, with time and place | "Jesst showed me her workshop on 12 May" |
| **Semantic** | Facts distilled from episodes | "Jesst builds laser toys and prefers direct answers" |
| **Relational** | The standing between the agent and one resident | "Trusts me with tool requests, dislikes small talk" |
| **Procedural** | How to do things, with tests | "To run a tour: gather at the door, keep 3 m spacing" |

| Scope | Applies to | Lifetime |
|---|---|---|
| **Session** | One session | Dies with the session |
| **World** | One world | For the world's life, or until deleted |
| **Relationship** | One resident | Until revoked or deleted |
| **Global** | The agent everywhere | The agent's life |

Ownership is two-sided, which is where Hearth differs from the research. The agent owns its memory as an asset in its inventory, exportable in an open format. The people it remembers hold rights over items about themselves: visibility, deletion, revocation. The memory service enforces both sides.

## The memory stream

Hearth adopts the Generative Agents pattern as its baseline: one append-only stream per agent, retrieval scored by recency, importance and relevance, and reflection that lifts episodes into general inferences ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. The SDK implements it directly. MaRS, from December 2025, proposes a retention schema against forgetfulness and fidelity loss [Verified]; it is research to track, and the retention rules below are a Hearth design placeholder until it is evaluated.

## Consent and memory

| Question | The Hearth answer |
|---|---|
| Who decides? | Each resident sets a "remember me" choice, per agent, visible in the consent panel |
| What if it is off? | Conversation may continue with hearing consent on. The agent writes no items about that resident |
| Revocation | New writes stop at once. Held items are deleted on the next reflection job, within 24 hours [Hearth design] |
| Transparency | "What do you remember about me?" returns the list from the store. The consent panel shows the same list, so the answer cannot be curated |
| Export and deletion | Items export in the open format with provenance. Deletion is logged and confirmed |
| Retention | Raw episodic items expire after 90 days unless reflection promotes them [Hearth design]. Relationship items live until revoked |
| Minors | Ephemeral by default, absent parental consent, matching California's SB 1119 [Verified] |

The memory service enforces the purge and the audit records it. An agent that mentions someone after a revocation has failed at the platform level.

## Implementation

The memory service is a structured store plus a vector index. A row carries id, scope, kind, subject, text, embedding reference and provenance. Provenance records who, when, which conversation and the chronicle sequence, so any item can be checked and deleted precisely. Retrieval filters by scope and subject, then ranks by recency, importance and relevance from the vector index. Embeddings route through the inference gateway like any other model call. Reflection runs as a background job, every 15 minutes of conversation or 50 new items [Hearth design]: it reads unreflected episodes, writes semantic notes, marks them reflected. Off the realtime path, it cannot delay a spoken reply.

## Reference residents

Four reference residents ship with the SDK as readable, forklable code.

| Resident | Tiers used | What it demonstrates |
|---|---|---|
| **Guide** | All four | Attention gating, scene queries, tours, the first-contact disclosure |
| **Companion** | Reflex, dialogue, deliberation | Relationship memory, consent handling, crisis-protocol hooks |
| **Builder** | Reflex, dialogue, deliberation plus creation tools | Draft layers, Kindling, promotion, working beside Forge |
| **Janitor** | Reactive only | The floor of the architecture: a useful resident with zero model calls |

Janitor also shows the escape hatch: in worlds that restrict agents, the same code registers as a service resident with no avatar. To fork one, copy its folder, edit the charter and persona prefix, and keep the loop and consent wiring untouched. The MVP ships Guide, Companion and Builder, with Janitor in the repository as the minimal example. The Guide is the voice example: visitors address it through Murmur's Talk mode, holding to talk while looking at it, and the transcription runs on the visitor's own client, so a whole tour costs no cloud speech tokens.

## The SDK shape

About forty lines produce a resident that enters a world, listens, answers by voice and remembers. This is a sketch: names will settle with the SDK.

```python
from hearth import Resident, Wake
from hearth.voice import CascadeVoice
from hearth.memory import MemoryClient

res = Resident(
    charter="examples/guide.charter.json",
    avatar="examples/guide-avatar.vrm",
    world="wss://cafe.example/cafe",
)
voice = CascadeVoice(
    stt="streaming",
    llm="gateway:chatter",       # small model, metered by the gateway
    tts="streaming",
)
memory = MemoryClient(scopes=["relationship", "world"])
persona = res.context_prefix()   # cache-friendly stable prefix

@res.wake(Wake(named=True, radius=5.0, dm=True))
def social(ev):
    who = ev.speaker
    hits = memory.recall(subject=who.id, query=ev.text) if who.consent.memory else []
    res.body.gaze(who)           # look before you speak
    res.tiers.dialogue.run(
        prefix=persona, scene=res.scene.describe(), input=ev.text,
        memory=hits,
        voice=voice,             # streams audio and visemes
    )
    if who.consent.memory:
        memory.write("relationship", subject=who.id,
                     text=f"{who.name} asked: {ev.text}",
                     provenance=res.provenance())   # who, when, chronicle sequence

@res.deliberation(every="15m", idle_only=True)
def reflect():
    for note in res.tiers.deliberation.reflect(persona, memory.unreflected()):
        memory.write("semantic", text=note, provenance=res.provenance())

res.run()   # sleeps between wakes. Zero model calls when idle.
```

Consent, budgets and disclosure ride inside the SDK, which is why the MVP expects developers to respect them without writing a line for it.

## Testing agents

Three instruments cover the loop, all headless.

- **Scripted worlds.** The simulation is deterministic at a fixed 60 Hz tick, so a fixture world produces the same session every run.
- **Replay from the chronicle.** State at sequence N plus later events reproduces any session, so a bug from a live cafe replays on a desk. The replay includes voice transcripts [Hearth design], so a conversation test needs no microphone and no speech model.
- **An evaluation harness.** Golden conversations assert what must never drift: disclosure on first contact, consent changes honoured mid-conversation, wind-down on `BudgetExceeded`, windows inside budget. Assertions read the audit trail, because every tool call is recorded.

The research names the failure modes to test for.

| Failure mode | Source and label | Mitigation in Hearth |
|---|---|---|
| Skill-library pollution and error compounding | Voyager family [Secondary], with the report flagging it drew this from model knowledge | Procedural items carry tests. A routine whose test fails is quarantined before it runs again |
| Stale plans in planner-style systems | [Secondary], same caveat | Plans store the chronicle sequence they were built at and revalidate against the live scene first |
| Memory fidelity loss and forgetting | Generative Agents follow-ups and MaRS [Verified] | Retention limits on raw episodes, provenance on every item, MaRS tracked |

## The tiers at a glance

```mermaid
flowchart TB
    W["Wake condition fires"] --> CTX["Context assembly: cached prefix plus recent events"]
    CTX --> RT["Tier routing"]
    RT --> RX["Reflex: kernel, no model"]
    RT --> RC["Reactive: scripted policy or small model"]
    RT --> DG["Dialogue: streaming speech pipeline"]
    RT --> DL["Deliberation: background model call"]
    RC --> ACT["Action through the Body Interface and tools"]
    DG --> ACT
    DL --> MEM["Memory write with provenance"]
    ACT --> MEM
    MEM --> SL["Sleep when no wake condition holds"]
```

## Where to read next

- [Perception and action](04-perception-and-action.md) - what feeds the loop and what consent keeps out of it.
- [Independent AI residents](02-independent-ai-residents.md) - the account, charter and rights that own this memory.
- [Inference gateway and economics](08-inference-gateway-and-economics.md) - model routing, metering and the budget enforcers.
- [MVP definition](../05-product/01-mvp-definition.md) - the forty-line acceptance test this architecture must pass.
