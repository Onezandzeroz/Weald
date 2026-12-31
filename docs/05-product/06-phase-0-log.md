---
title: "Phase 0 log"
volume: product
status: draft
version: "0.2"
updated: 2026-12-31
---

# Phase 0 log

One row per Phase 0 work item, with what exists, what is verified, and what is blocked and on
what. Written at the end of the first building session and closed on 2026-12-31, when gate G1 was
decided. The repository is the evidence: every
"verified" below names a test or a command that a reader can run.

Status words mean: **done** (the output exists and is verified), **partial** (some of the output
exists; the rest is named), **ready** (everything it needs is in reach; the next step is named),
**blocked** (cannot run on the available machine; what it needs is named), **deferred** (put off
by decision; what it needs is named for when it resumes), **not started**.

## The ten rows

| Work | Status | What exists | Verified by |
|---|---|---|---|
| Measurement week | **blocked** | Nothing yet. I write the protocol. | Needs a person with Resonite. Its purpose is to learn what to beat, not to prove a claim: the 10x is a standard the work is held to. |
| Specifications v0 | **done** | Five specs under `specs/`: entity-schema (meta-schema, 17 vectors), presentation (layout, 5 golden-byte vectors), threshold (wire contract), replication (wire contract, envelope, event encoding), kindling (EBNF, printer rules, 8 vectors). | 9 + 8 + 4 + 9 vector and contract tests read the vectors, so spec and code cannot drift. |
| Renderer spike | **done** | [The protocol](08-renderer-spike-protocol.md) (v1.3) and [the results](09-renderer-spike-results.md). Godot 4.8 .NET draws 50 skinned, animated avatars from packets the kernel builds and the real codec encodes and decodes every frame, at the reference setting: 90 Hz, 2016 by 2240 per eye, 4032 by 2240 on the desktop. At 20 avatars, the charter's count, both halves pass with margin: desktop frame p99 7.89 ms, and 43,216 frames on the Index without a late one. At 50, the roadmap's count, the worst run misses on both halves: desktop p99 11.33 ms, two percent over; 24 late frames in one headset run of three. The contract boundary costs 39 to 56 µs per avatar per frame, and the frame log clears it of the tail. | G1 closed on 2026-12-31 with Godot as the first backend ([decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)). Carried into Phase 1: the attribution of a stall at 50 avatars, a frame budget rule with slack, and the Unity comparison against real avatars. |
| Kernel skeleton | **done** | Entity tree, components, relations with the three on-removed rules, opinion layers, the one front door, permissions across four sources, the chronicle with replay, canonical form and content hash, the signals-first reactive core with the 60 Hz five-phase tick loop, records and stores, the packet builder, the headless host. `dotnet test` is green headless with no renderer. | 114 kernel tests; charter commitments 3, 4, 5, 6, 7, 9 and replay are tests; architecture rules are checked against compiled metadata. |
| Voice spike | **deferred** | Nothing. | By decision: speech-to-text is not needed now; API keys come later. |
| Proof of process study | **not started** | The questions are listed in the research. | Needs a researcher and provider contacts. |
| Legal review | **deferred** | The four accountability questions are in [Independent AI residents](../04-ai/02-independent-ai-residents.md). | By decision: the platform stays open and decentralized to join, without legal work at this stage; disclaimers come later. The consent flags and the audit trail stay in the design so nothing is foreclosed. |
| Trust ladder design | **done** | [Trust ladder for AI residents](../04-ai/10-trust-ladder.md): numeric limits per tier, a reputation formula with a worked example, the enforcement table, the complaint and appeal process. The kernel already enforces the tier admission, the per-tier scopes and the per-minute rate. | Written before any agent has registered. The formula's worked example is checked arithmetically. |
| Chisel spike | **partial** | [Chisel spike results](07-chisel-spike-results.md). The v0.6.0 Windows release, SHA-256 verified against the published digest, driven as a CLI and as an MCP server over stdio, timed on this machine: 5.77 ms in-process, 14.82 ms per CLI spawn, 3.28 ms per call over a long-lived MCP process. The GBNF grammar exported. The critique lint shown catching a real flaw. | The roadmap's row asks for the **C ABI bound from .NET at a pinned commit**. The Windows release has no C ABI library; the binding needs the Rust crate and a Rust toolchain. Driving the executables measures the engine, not the binding. |
| Murmur spike | **deferred** | Nothing. | Deferred with the voice spike. Needs Rust and a C++ toolchain when it resumes. |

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

One bug no test found, because it was in the spike rather than the kernel: **the avatars were
static meshes**. A mesh instance created in code points at no skeleton, so every avatar was drawn
in its rest pose beside an idle skeleton, and the first recorded matrix timed the wrong scene.
Two shots from one run were byte-identical while the view's own motion showed up. The spike now
sets the path, checks at startup that each body resolves to its skeleton, and the recording
refuses a run whose two shots match. The account is in [the protocol](08-renderer-spike-protocol.md).

## Decisions taken in this session

These were taken to keep moving and are easy to change. Each is a starting value, not a
conviction.

- **.NET 10** for the kernel, with the SDK installed per user (`~/.dotnet`) and no admin rights.
  The roadmap left the kernel language open. Superseded on 2026-12-31 by a machine-wide install
  of the same SDK.
- **NDJSON over TCP on localhost** for Threshold v0. The design's WebSocket transport comes with
  the desktop client in Phase 1.
- **A local pre-shared token** for Threshold v0 authentication, minted by the host per agent at
  start-up. The design's OAuth flow fills the same `authenticate(token)` shape.
- **v0 authentication is by token the operator hands over.** There is no registry yet.
- **Schemas for native components are embedded JSON**, loaded by `SchemaRegistry.CreateDefault`.
  The Phase 1 "schemas from source generators" row replaces the hand-written files.
- **The canonical hash serialises the whole world.** Fine for Phase 0; the benchmarks document
  says why it is the first thing to make incremental.

## Decisions the user made after the first session

Also 2026-12-29.

- **The 10x is a mindset, not a claim.** It is the standard the work is held to. Nothing is
  hedged against it; measuring Resonite later is to learn what to beat.
- **Godot: the .NET build only.** The kernel is .NET and the backend will be C# against the
  presentation contract. Unity stays the fallback and is not installed until Godot's absolute
  result is known.
- **The Index stays on the desk** until it is crucial. The spike's numbers are captured without
  it being worn; one subjective pass follows the numbers.
- **Speech-to-text is not needed now.** API keys and the voice spike come later, and Murmur with
  them.
- **Legal work waits.** The platform stays open and decentralized to join; disclaimers come
  later. The consent flags and the audit trail stay in the design.

## The gate

## Decisions the user made on 2026-12-31

- **Godot stays.** G1 is closed on the spike's numbers, and the Unity comparison is held for
  Phase 1, against real avatars.
- **The reference PC** is a desktop with a graphics card of the GeForce RTX 3060 class or better
  ([charter](../02-vision/03-the-ten-x-charter.md)). Development continues on the RTX 2070-class
  laptop, and its numbers are labelled as the laptop's.
- **The .NET 10 SDK is installed machine-wide**, so the per-user copy under `~/.dotnet` is no
  longer needed.
- **SteamVR is back on its automatic settings**, from the custom 90 Hz and 100 percent that the
  reference run needed.
- **Phase 1 starts.**

## The gate

**Gate G1** (the renderer decision, end of week 4) is **closed, on 2026-12-31, with Godot as the
first backend** ([decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)). Both
halves were recorded at the reference setting, 90 Hz at 100 percent
([results](09-renderer-spike-results.md)). At 20 avatars, the charter's count, Godot passes with
margin on both: frame p99 7.89 ms on the desktop, and no late frame in 43,216 on the Index. At 50
avatars, the spike's count, the worst of three runs misses on both: p99 11.33 ms on the desktop,
two percent over, and 24 late frames in one headset run, a third of a second at half rate. Two runs
in three pass on each half. The roadmap's letter sends a miss to the Unity comparison. The user
decided to hold that comparison for Phase 1, against real avatars, and to carry two things in
with it: a frame budget rule with slack, and the attribution of a rare stall at 50 avatars.

**Phase 0 closes with rows open**, each by an earlier decision of the user's, and none of them a
prerequisite of Phase 1's first rows: the measurement week, which needs a person with Resonite;
the voice and Murmur spikes, which wait for keys and a Rust toolchain; the proof of process study
and the legal review, which wait; and the C ABI half of the Chisel spike, which needs Rust. The
reference PC has not been bought: the gate's numbers are the development laptop's, and development
stays on it.

## Environment note

The first `dotnet` run created an ASP.NET development certificate in the current user's
certificate store. Nothing in Hearth uses it; it is a side effect of the SDK's first-run
experience. It can be removed with `dotnet dev-certs https --clean`.
