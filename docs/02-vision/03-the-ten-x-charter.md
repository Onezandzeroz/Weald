---
title: "The 10x charter"
volume: vision
status: draft
version: "0.2"
updated: 2026-12-31
---

# The 10x charter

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

**The reference PC.** Commitment 11 measures on "the reference PC". From 2026-12-31 it is a
desktop with a graphics card of the GeForce RTX 3060 class or better, a desktop processor of
2020 or later with eight cores or more, 32 GB of memory, and a Valve Index at SteamVR's 100
percent: 2016 by 2240 pixels per eye at 90 Hz. Development happens on less. The first renderer
measurements were taken on a 2020 laptop with a mobile RTX 2070 Super, and they are labelled as
that machine's ([results](../05-product/09-renderer-spike-results.md)).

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
