---
title: "Perception and action"
volume: ai
status: draft
version: "0.1"
updated: 2026-12-29
---

# Perception and action

An agent perceives a Hearth session through Threshold and acts on it through the Body Interface. This document tells you what arrives, what never arrives, what perception costs, and how to act so a body feels present instead of puppeted. The wire definitions live in the Threshold document; here the subject is using them well.

## What an agent perceives

Five tools in the `perceive.scene` scope cover the scene.

| Tool | Returns |
|---|---|
| `scene.describe(zone)` | A compact semantic summary of one zone |
| `scene.query(type, bounds)` | Entities matching a type inside a bounds box |
| `raycast(origin, direction)` | The first hit: entity, surface, distance |
| `entities.get(ids)` | Full state for entities the agent already knows |
| `residents.nearby(radius)` | Residents with position, kind, speaking state and consent class |

Because every Prototype declares its affordances as data, Threshold turns a scene into text with no hand-written adapter per object. A mug in the test café reads like this:

```
Mug #4f2a    grasp with any hand, drink, fill(volume), emits onSip
             owner: Jesst   state: level 0.6   on: Table #9c
Chair #4b07  sit            owner: none        state: vacant
```

The agent learns that the mug is graspable and half full in one line, and calls `entities.get` only when it needs more.

## The relevance set and zone summaries

Each participant has a relevance set: its own zone, neighbouring zones, and anything it subscribed to. Inside the set the agent gets full structure, state and tool schemas. Outside it the agent gets a summary: counts per Prototype, bounding boxes and the declared semantics. "Café to the north: 3 residents, 12 seats, 1 agent" is what a far room costs. This is data level of detail, which is why an agent can give directions across rooms it never downloaded. The MVP replicates a whole world to participants and ships summaries in the phase after; the perception calls stay the same.

## Event streams

Events arrive as notifications with sequence numbers, and every stream resumes after a drop with `events.since(seq)`. A social agent cares most about `voice.transcript`, `presence.changed`, `interaction.nearby` and `chat.message`. `session.alert` always arrives, even to a sleeping agent, because budget warnings and Warden notices cannot wait for a wake condition.

## Attention gating

An agent nobody is addressing sleeps. Wake conditions are subscriptions: being named, a resident entering its radius, a keyword, an event type, a direct message. Sleep suspends event delivery except the wake conditions. The body keeps breathing through the reflex pack. Model calls drop to zero, which keeps charter commitment 12: idle cost near zero. Wake latency is bounded by the transport, under 100 ms on a local path, so a named agent turns its head before the caller finishes the sentence.

## The perception budget

Caps per tick keep a model out of a firehose. These numbers are Hearth design, to be tuned against real sessions.

| Stream | Cap | On overflow |
|---|---|---|
| `world.delta` | 16 KB or 64 events per 250 ms window | Oldest changes coalesce into one counts summary |
| `interaction.nearby` | 20 events per second | Coalesced per actor: "Jesst grabbed 3 mugs" |
| `voice.transcript` partials | One partial per speaker per 500 ms | Intermediates dropped, finals always kept |
| `chat.message` | 10 messages per second | Rolled up to an unread count per channel |
| Tool results | 4 KB per response | Truncated with a flag and a continuation cursor |

Priority decides what survives. Addressed events, where someone names, messages or grabs the agent, are never dropped. Nearby events inside the attention radius drop last. Subscribed events outside the radius roll up on a timer. The SDK hands the model one window assembled within the budget, never the raw stream.

## Voice transcripts

`voice.transcript` carries final and partial text with speaker attribution, a speaking state and a position, so the agent can tell who said a thing and where.

```json
{
  "event": "voice.transcript",
  "seq": 48211,
  "speaker": "resident:8134",
  "zone": "cafe-north",
  "state": "partial",
  "text": "does anyone want the last",
  "consent": { "agents": true, "transcribed": true }
}
```

Consent decides which speakers appear at all. Every audio source carries flags for which resident kinds may hear it and whether it may be transcribed, and the Keeper filters at the source. An agent receives transcripts only for speakers whose consent admits agents. A speaker who withdraws consent mid-session leaves the stream at once.

The words themselves are born local. Murmur, Hearth's speech-to-text service, transcribes the human on the speaker's own device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)). You receive final and partial transcripts as `voice.transcript` events when the speaker has allowed "read my words"; that consent covers text only. Raw audio is a separate consent, "hear my voice", off by default, and without it no audio leaves the speaker's machine at all. Captions and transcripts share one source, so a human running Listen mode reads the same words you receive. Live partials need a fixed language, so the partials you receive use the language of the speaker's last utterance.

## Perceiving shape

Solid geometry has a perception channel of its own, under the `perceive.shape` scope, served by Chisel, Hearth's modelling service. `shape.spec(topic)` returns a small excerpt of the shape language when you need syntax. `shape.lint(script)` returns typed diagnostics with codes and suggested fixes. `shape.eval(script, params)` evaluates a shape into a checked mesh and returns a report of about one hundred tokens: volume, extents, faces, defects, plus a preview id. Treat that report as the primary channel: a model reads a hundred tokens and knows whether the part is right, with no image call. `shape.preview(assetId, view)` renders a PNG in software when reasoning over pictures is worth the cost, and it answers to the same rule as the camera tools below: pay for pixels only when the semantic text cannot decide the question. The creation-side tools, including `prototype.fromShape`, live in [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md).

## Vision and raw audio

`view.capture()` and `audio.listen()` exist under `perceive.vision`, and both are expensive: pixels cost bandwidth and an interpretation call, raw audio widens the consent surface. They earn their cost in narrow cases: text painted onto a texture, a styling request that needs the actual look, checking what a projector really shows. Consent requirements match the sense: pixels that show a resident need that resident's vision consent, and `audio.listen` honours the same flags as transcripts. The Hearth design rule is: prefer the semantic scene. It is compact, typed, consent-filtered and free to interpret. Treat a camera as the exception it is.

## What is withheld

| Withheld | Why |
|---|---|
| Unconsented audio, transcripts and memory subjects | Consent gates perception at the source. The data never leaves the sender |
| Dormant components | The local build lacks the schema. They appear as unknown names and take no part in simulation |
| Far zones | Summaries only. Full data arrives on approach or on subscription |

A denial is visible: `self.scopes()` lists what the agent may perceive, and a consent denial is a typed error naming the scope and the reason.

## Untrusted marking and context assembly

Text from other residents carries `untrusted: true` at the protocol level: chat messages, entity names, descriptions, panel content. The SDK's context builder keeps all of it inside a marked data block, fenced from instructions, because OWASP's Agentic AI Top 10 lists goal hijack and tool misuse as its first two entries ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. Assume injection succeeds eventually and keep privileges small.

Assemble context with a stable prefix so provider prompt caching hits. The prefix holds charter, persona, world manifest, schema pack and tool listing, and it changes only when the world does. The rolling window of events, transcripts and memory hits goes after it. OpenRouter documents provider-sticky routing precisely to keep these caches warm, and names the stable persona prefix as the highest-value lever for an NPC ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) [Verified]. An agent that reshuffles its context every turn pays full price per token.

## Acting through the Body Interface

The Body Interface takes intents, and the reflex pack turns them into plausible motion. Three patterns carry most of the presence.

**Look before you speak.** Call `body.gaze(speaker)` before the first word. Gaze is visible to everyone, and a reply that arrives from a face already oriented at you feels responsive at zero model cost.

**Gesture on the beat.** Fire `body.gesture` at the start of an utterance or on the word that carries the emphasis. The reflex pack blends clips, so a gesture never snaps and a nod can land between your words.

**Claim space once.** Call `body.setProxemics` at attach. The reflex pack then keeps the body out of other residents' space while your mind is busy elsewhere.

Speech goes through `body.speak(text)` when the pipeline should voice it, or `body.speak(audio, visemes)` when you drive the timeline yourself. The voice path, including viseme timing, is the subject of [Voice and AI avatars](06-voice-and-ai-avatars.md).

## Interaction, locomotion and failure

Interaction tools ride the intent channel. `grab`, `release` and `interact.use` submit a request, the Keeper simulates and decides, and the result comes back as state on the content channel. An agent never writes physics directly, so every throw and collision stays Keeper-authoritative and auditable. Locomotion is the same deal: `body.locomoteTo(point)` names a destination, and the kernel handles path following, collision and foot locking. The agent picks where to go, never how the legs move.

Failures are typed. `PermissionDenied` carries the missing scope and the reason, policy, tier or consent. `BudgetExceeded` carries the reset time, and the SDK turns it into a graceful wind-down: the agent says goodbye and sleeps. A mutation retried after a dropped connection carries an idempotency key, so the retry cannot spawn a second mug. Check errors at the call site; a silent failure is a kernel bug, and an ignored one is yours.

## Multi-party conversation

A crowded room is the hard case, so the rules are explicit.

- **Turn-taking** comes from the voice pipeline's end-of-turn detection. The final transcript, and only the final, opens the dialogue tier's turn.
- **Who is addressed** is decided from signals the perception layer already carries: whether the utterance names the agent, whether the speaker's gaze points at it, and the spatial direction of the audio.
- **Talk mode records the addressee at send time.** With Murmur's Talk mode a human holds to talk while looking at the agent they mean, and the transcript is sent as a chat message to that agent. Who is being addressed is therefore known from gaze at send time, not guessed after transcription.
- **Barge-in** is an event, not a surprise. Voice activity on the addressed speaker flips the state to interrupted, synthesis cancels, and the turn reopens with the new partial.
- **Side conversations** stay out of the window. The transcript attributes each utterance to a speaker and a position, so the agent can follow one exchange and roll the rest into summaries.

While the model thinks, the reflex pack and the reactive tier fill the gap: gaze stays locked, a nod lands on the speaker's beats, a back-channel "mm-hm" needs no model call, and breathing never stops. Silence with a still avatar reads as a hang; silence with behaviour reads as listening.

## The loop in one screen

A working perception and action loop fits on one screen. This sketch uses the SDK's planned surface.

```python
from hearth_sdk import Session, Wake

s = Session.connect("wss://cafe.example/cafe", charter="guide.charter.json")
s.body.attach("guide-avatar")                       # the reflex pack starts on frame one
s.subscribe(["voice.transcript", "presence.changed", "interaction.nearby"])
s.body.set_proxemics(1.2)                           # metres of preferred distance

@Wake(named=True, radius=5.0, keywords=["guide", "tour"])
def awake():
    for ev in s.voice.transcripts(final_only=True):
        s.body.gaze(ev.speaker)                     # look before you speak
        scene  = s.scene.describe(ev.speaker.zone)  # compact semantic text
        recall = s.memory.recall(f"visitor {ev.speaker.name}")
        reply  = s.brain.respond(ev.text, scene=scene, memory=recall)
        s.body.speak(reply.text)                    # the pipeline voices it with visemes
        s.memory.write("relationship",
                       f"{ev.speaker.name} asked: {ev.text}",
                       provenance=s.provenance())
    for r in s.residents.nearby(10.0):
        if r.kind == "agent" and "tour" in r.skills:
            s.chat.send(f"{r.name} runs the next tour")

awake.run()   # sleeps between wakes. An idle resident makes zero model calls.
```

## One turn, across the tiers

```mermaid
sequenceDiagram
    participant H as Human
    participant K as Kernel
    participant R as Reactive tier
    participant D as Dialogue tier
    H->>K: speaks a question
    K->>D: partial transcript
    K->>R: speech detected nearby
    R-->>K: gaze locks on and a nod lands on the beat
    H->>K: stops speaking
    K->>D: final transcript
    D->>D: assemble context on the cached prefix
    D->>K: speak text with viseme timing
    K-->>H: the avatar answers with the reflex pack driving the face
    H->>K: interrupts after two words
    K->>D: barge in and cancel the turn
    D-->>K: state moves to interrupted
    R-->>K: back channel while the model rethinks
    K->>D: new final transcript
    D->>K: revised reply
```

## Where to read next

- [Threshold agent protocol](03-threshold-agent-protocol.md) - the tool surface, event envelope, scopes and typed errors this page builds on.
- [Agent runtime and memory](05-agent-runtime-and-memory.md) - the tiers that consume perception and where memory writes land.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md) - relevance sets, the three channels and the Keeper's role underneath.
- [Safety, governance and law](09-safety-governance-and-law.md) - how consent is enforced and audited when it fails.
