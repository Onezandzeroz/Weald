# Replication protocol, version 0

Status: normative for Phase 0. The design reasoning is in
[`docs/03-architecture/04-replication-and-sessions.md`](../../docs/03-architecture/04-replication-and-sessions.md);
this document is the wire contract.

Replication moves one session between processes: the Keeper's authoritative state to every
participant, and each participant's opinions and intents back. It is built so that a session can
move between a peer, a headless host and the cloud without participants noticing.

## Roles

| Role | Holds | Sends | Receives |
|---|---|---|---|
| Keeper | Authoritative state, the chronicle, validation | Deltas, snapshots, acks | Opinions, stream samples, intents |
| Participant | A replica, its own draft, its leases | Opinions, stream samples, intents | Deltas, snapshots, acks |
| Observer | A read-only replica | Nothing but range requests | Deltas, snapshots, ranges |

## Three channels

| Channel | Carries | Guarantees | Conflict rule |
|---|---|---|---|
| Content | Chronicle events: entity tree changes, owner and lease changes, schema publications | Reliable. Ordered by sequence. Acknowledged. | Per-field version. Policy per field: `lww`, `keeper`, `append`, `sequence`. |
| Stream | Poses, voice, stream states | Unreliable. Sequenced. Throttled by the sender. | Latest wins. Interpolated on arrival. |
| Intent | Grab, throw, use, score changes | Reliable. Arrival order. | The Keeper simulates and decides. |

The split is for cost. A hand's position is a stream sample and never occupies the content
channel. Phase 0 defines the envelope and the content channel; stream and intent share the
envelope and are marked by channel id so a v0 implementation can refuse them explicitly.

## Envelope

Every frame on every channel begins with the same header. Little-endian, packed.

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 1 | `version` | `0` for this protocol. A reader refuses any other major version. |
| 1 | 1 | `channel` | `0` content, `1` stream, `2` intent, `3` control. |
| 2 | 1 | `kind` | Frame kind, see below. |
| 3 | 1 | `flags` | Bit 0 `compressed`. Other bits reserved and zero. |
| 4 | 8 | `sequence` | The Keeper's chronicle sequence for content frames; the sender's frame counter otherwise. |
| 12 | 8 | `ack` | The highest sequence the sender has applied, or 0. |
| 20 | 8 | `tick` | The Keeper's tick when the frame was built. |
| 28 | 4 | `length` | Payload length in bytes. |
| 32 | | | header |

A payload longer than 16 MiB is refused without being read.

### Frame kinds

| Channel | Kind | Name | Payload |
|---:|---:|---|---|
| control | 0 | `hello` | JSON: `{"protocol":0,"role":"participant","build":"hearth 0.1.0","schemas":{"core.entity":"<fingerprint>",...},"capabilities":["drafts"]}` |
| control | 1 | `welcome` | JSON: `{"protocol":0,"accepted":true,"minBuild":"0.1.0","tick":600,"chronicle":{"first":1,"last":412},"schemas":{...}}` |
| control | 2 | `refused` | JSON: `{"code":"EngineRangeRejected","message":"...","minBuild":"0.1.0"}` |
| control | 3 | `snapshot` | The canonical world JSON of the relevance set, followed by nothing: a snapshot is one frame in v0. |
| control | 4 | `rangeRequest` | JSON: `{"after":400,"through":450}` |
| control | 5 | `rangeReply` | A batch frame (kind 8) with the requested events, `sequence` set to `through`. |
| content | 8 | `batch` | Chronicle events, each encoded as below, concatenated. |
| stream | 16 | `stream` | Undefined in v0. A v0 reader refuses it with `NotImplementedYet` rather than guessing. |
| intent | 24 | `intent` | Undefined in v0. Refused the same way. |

### Chronicle event encoding

Inside a `batch` payload, each event is:

| Offset | Size | Field |
|---:|---:|---|
| 0 | 8 | `sequence` |
| 8 | 8 | `tick` |
| 16 | 16 | `actor` |
| 32 | 4 | `layer` |
| 36 | 1 | `kind` (`setField` 0, `addEntity` 1, `removeEntity` 2, `addComponent` 3, `removeComponent` 4, `notice` 5) |
| 37 | 16 | `target` |
| 53 | 4 | `fieldId` |
| 57 | 2 | `beforeLength`, then `beforeLength` bytes of canonical value JSON (0 for none) |
| | 2 | `afterLength`, then `afterLength` bytes |
| | 2 | `noteLength`, then `noteLength` bytes of UTF-8 (0 for none) |

A value longer than 65,535 bytes does not fit an event and is sent by the asset path instead.

## Handshake

1. The participant sends `hello` with its protocol version, role, build, the schema fingerprints
   it holds and its capability flags.
2. The Keeper checks the major version. A different major is `refused` with `EngineRangeRejected`
   and `minBuild`.
3. The Keeper compares schema fingerprints. A native schema the participant lacks or holds at a
   different major is listed in `welcome.schemas`; the participant marks those components dormant.
   A schema the participant holds that the Keeper lacks is published by the participant on the
   content channel and validated by the Keeper against the meta-schema before it is applied.
4. The Keeper sends `welcome` with its tick, the chronicle range it retains and its schemas.
5. The Keeper sends a `snapshot` of the participant's relevance set. In v0 the relevance set is
   the whole world.
6. Events after the snapshot's sequence arrive as `batch` frames, in order.

A participant that reconnects sends `hello` with its last applied sequence as `ack`; the Keeper
answers with `welcome` and replays from there rather than sending a snapshot, as long as the
sequence is still retained. Otherwise it is `Gone` and a snapshot follows.

## Rules

- **The Keeper decides.** A participant's opinion is a request. The Keeper runs it through the
  front door: schema check, permission check, layer write, chronicle entry. Only the chronicled
  result replicates.
- **Everything received is hostile.** A reader checks every length against the bytes present
  before it reads, refuses an unknown version, and never partially applies a frame.
- **Drafts stay with their owner.** A draft opinion replicates only to its owner's other devices
  and to previewers the owner has granted. It is never on the content channel to others.
- **The base layer is not replicated.** It is identified by content hash. Participants already
  have the record or fetch it.
- **Stream samples never touch the chronicle.** They are not state; they are the latest pose.

## Loopback

`Hearth.Replication.Loopback` is an in-process transport that delivers frames between a Keeper
and any number of participants with no network. It exists so the whole protocol is tested
without sockets, and so an agent runtime inside a host can be a participant of its own host.

## Versioning

Additive changes (a frame kind, a capability flag, a field at the end of a payload) are minor
and readers ignore what they do not know. A changed meaning, a removed kind or a changed encoding
is major and bumps `version`.
