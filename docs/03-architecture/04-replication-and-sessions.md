---
title: "Replication and sessions"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Replication and sessions

FrooxEngine's replication has one model and one channel: every field change is queued, batched and confirmed by the host, and the protocol "assumes that both clients have the same version of the code." It works and it is simple, and it caps what a session can hold. Hearth keeps the owner-writes idea, because collaborative building needs it, and splits replication into three channels with explicit authority.

## Roles and session kinds

| Role | Holds | Typical process |
|---|---|---|
| **Keeper** | Authoritative state, the chronicle, validation | A player's client, a headless host, or a cloud host |
| **Participant** | A local replica, its own draft layer, its leases | PC VR client, desktop client, agent runtime |
| **Observer** | Read-only replica and chronicle access | Recorder, Warden console, analytics |

| Kind | Keeper is | Used for |
|---|---|---|
| Peer | The player who started the world | Casual hangouts, building with friends |
| Headless | A self-hosted kernel process | Always-on communities, resident agents |
| Cloud | The official fleet | Public worlds, events |

All three speak one protocol. A session can move between kinds: a peer session can be handed to a headless host without the participants noticing.

**Tabs.** A resident can hold several sessions open at once and move focus between them the way browser tabs work. One session is in focus and receives input and full audio. The others stay open, quiet and low-rate, on their own connections. Resonite users have this and rely on it ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). It lands in Phase 3, after Keeper handover and data level of detail, because it multiplies the stream budget of one client [Hearth design].

## Three channels

```mermaid
flowchart TB
    subgraph K["Keeper"]
        V["Validator"]
        S["Authoritative state"]
        CH["Chronicle"]
    end
    C1["Content channel: reliable, ordered per entity"]
    C2["Stream channel: unreliable, sequenced"]
    C3["Intent channel: requests to the Keeper"]
    P["Participant"]

    P -->|"opinions, owner writes, intents"| V
    V --> S
    S --> CH
    S -->|"deltas, snapshots"| C1
    C1 --> P
    P -->|"pose, voice, stream states"| C2
    C2 --> K
```

| Channel | Carries | Guarantees | Conflict rule |
|---|---|---|---|
| **Content** | Entity tree opinions, `owner` and `keeper` state, schema publications | Reliable. Ordered per entity. Acknowledged. | Per-field version. Policy per field: `lww`, `keeper`, `append`, or `sequence`. |
| **Stream** | Poses, voice, `stream` states | Unreliable. Sequenced. Throttled by the sender. | Latest wins. Interpolated on arrival. |
| **Intent** | Grab, throw, use, score changes | Reliable. Processed in arrival order. | The Keeper simulates and decides. |

The split matters for cost. In Resonite a hand's position is a field change like any other. In Hearth it is a stream sample, and it never occupies the reliable channel.

## Owner writes, with leases

Every replicated field has an **owner**: the principal whose writes are accepted. Ownership is a **lease** with a time to live, renewed by heartbeat.

- **Transfer** is explicit. The current owner offers, the receiver accepts, the Keeper records the change in the chronicle.
- **Timeout** releases the lease to the session. The world's orphan policy decides what happens next: freeze the object, release it to the nearest eligible resident, or return it to a pool.
- **Visibility** is total. The inspector shows the lease holder beside every replicated field.

Neos builders know the failure this prevents. A user grabs a value, leaves the session, and the value stays locked with nobody to release it. Leases end that.

## Layers on the wire

[Layers](02-entity-schema-and-prototypes.md) replicate with their opinions.

| Layer | Replicated to | Notes |
|---|---|---|
| Base | Nobody. Identified by content hash. | Participants already have the record or fetch it. |
| Session | All participants | The shared live state. |
| Draft | Its owner, plus anyone granted preview | Previewers see the draft as a ghost overlay. |

**Promotion** is a server-side move of opinions from a draft into the session layer. The Keeper applies strength rules, lists each conflict with a reason, and logs the promotion in the chronicle. An agent that built in a draft gets back a precise report of what was accepted.

## Version tolerance

The handshake exchanges protocol version, schema fingerprints and capability flags.

**Native components** follow field-ID discipline. A client that lacks a field preserves it and writes it back. A client that lacks a whole schema marks the component dormant.

**User content carries its own schemas.** Embers and Prototypes are self-describing data. A participant that arrives with an Ember the Keeper has never seen publishes its schema, the Keeper validates it against the meta-schema, and the Ember runs. The VM is sandboxed and fuel-bounded, so a new schema is data, not code. Version tolerance for user content is therefore total, and only native components depend on matching builds.

**Rule:** within a major version, clients join. Beyond it, the session lists the minimum build and refuses with a clear message.

## Interest management and data level of detail

Resonite replicates a whole world to everyone. Hearth partitions the world into **zones**: explicit rooms where the author drew them, automatic spatial cells elsewhere.

Each participant has a **relevance set**: its own zone, neighbouring zones, and anything it explicitly subscribed to.

| Distance | What replicates | What the renderer draws | What an agent is told |
|---|---|---|---|
| In relevance | Full structure and state | Everything | Full tool schemas |
| Outside relevance | A **summary**: counts per Prototype, bounding boxes, the semantic description | Impostors or nothing | "Café to the north: 3 residents, 12 seats, 1 agent" |

This is **data level of detail**. Far rooms cost a few hundred bytes instead of a tree. As a resident approaches, full data streams in ahead of them. As they leave, it is dropped and the summary returns. A builder's editor can pin any zone to full detail.

Consequences:

- **Worlds scale** past the sync-everything ceiling. A hundred rooms with ten residents each is a normal target.
- **Joins are fast.** A participant loads the nearest zone first and sees the world in seconds.
- **Agents still reason about far rooms.** The summary comes from the Prototype's declared semantics, so an agent can give directions without holding the geometry.

## Late join

1. **Handshake and hello.** Versions, capabilities, identity.
2. **Relevance snapshot.** The Keeper sends the full state of the relevance set with its chronicle sequence number.
3. **Replay.** Events after the snapshot stream in order.
4. **Assets.** Content-addressed fetches run in parallel: local cache first, then peers in the session, then the asset store. Fetches resume after interruption and deduplicate by hash.
5. **Progressive fill.** Remaining zones arrive as summaries.

## Keeper handover

A peer session ends in Resonite when the host leaves. Hearth hands the session over.

1. **Elect.** World policy sets the order: the participant with the best capacity and latency, excluding observers.
2. **Transfer.** The old Keeper sends a snapshot and the chronicle, gracefully on departure. After a crash, the new Keeper takes the most recent replica and asks participants to resend unacknowledged deltas.
3. **Reconnect.** Participants attach to the new Keeper. Stream channels re-negotiate.

Target: under five seconds, with no loss beyond deltas that are resent. Headless and cloud sessions never need a handover.

## Transport

| Need | Choice | Why |
|---|---|---|
| Realtime game traffic | UDP transport in the LiteNetLib family, NAT punch-through, relay fallback | Proven in Neos and Resonite. Actively maintained. |
| Agents and web clients | QUIC or WebSocket over TLS | Traversal-friendly. Rate-limitable. |
| Voice and low-latency agent streams | WebRTC data channels and an SFU for multi-party | Matches LiveKit and the realtime voice providers. |
| Relays | Official nodes plus self-hosted community nodes | Keeps peer sessions working without opening ports. |
| Getting through home routers | UPnP and NAT-PMP where the router offers them, IPv6, and a NAT diagnostic in the network settings | Resonite supports neither port mapping nor IPv6 punch-through and documents the resulting relay load ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). |

The relay list is public and the client picks by capacity and ping. A resident may pin one, which Resonite does not allow ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]) [Hearth design]. While a session's traffic passes through a relay, the client shows a "relayed" indicator during the join, so a resident always knows when a third node carries their connection [Hearth design].

## Voice

Voice is a stream, and words are content. Opus encodes the audio that human listeners hear, each listener mixes it for its own position, and each audio source carries consent flags. An agent's audio input is the set of sources whose owners allowed agents to hear them, and that is off by default. Words take a cheaper road. Murmur transcribes each speaker on their own device, and the transcript travels on the content channel as an ordinary chat message when the speaker allows agents to read their words. An agent follows a whole conversation without a byte of voice leaving anyone's machine. See [Native speech input: Murmur](11-speech-input-with-murmur.md) and [Perception and action](../04-ai/04-perception-and-action.md).

**Voice modes.** A speaker picks one of five modes: Off, Hush, Speak, Project and Room-wide [Hearth design]. Off silences the outgoing stream. Hush dampens the voice outside a hush bubble around the speaker and hides the speaker from listeners beyond it. Speak carries the voice at its natural range. Project raises range and volume. Room-wide turns spatialisation off, so everyone hears the speaker at one level wherever they stand. Resonite ships a matching five-mode set of its own: mute, whisper, normal, shout and broadcast ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The mode is a setting on the resident's audio source, it follows the reflex tier because it must change within a frame, and a world policy may withhold modes per role [Hearth design].

## The chronicle over the wire

The Keeper owns the chronicle. Participants receive events for their relevance set and may request ranges. A session's retention policy decides whether the chronicle survives the session. Agents depend on it for catch-up, and Studio depends on it for replay.

## Hardening

- Every message is validated against its schema before it touches state. Untrusted input rules apply as they do for any user-supplied data.
- Rate limits apply per principal and per channel.
- The Keeper is trusted for authority, not for safety. A client treats everything it receives as hostile input: asset decoders are hardened, the Ember VM is sandboxed, and text from other residents is marked untrusted for agents.

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) for layers and the chronicle.
- [Persistence, records and assets](05-persistence-records-and-assets.md) for what happens at save time.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) for how agents use these channels.
