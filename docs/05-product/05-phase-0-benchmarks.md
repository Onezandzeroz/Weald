---
title: "Phase 0 benchmarks"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# Phase 0 benchmarks

Numbers from one machine, on one day, from the code at this commit. They are a baseline, not a
claim. No charter target is called met by them.

## Machine and method

| | |
|---|---|
| CPU | Intel Core i7-10875H (Family 6 Model 165), 8 cores, 16 logical |
| Memory | 32 GB |
| OS | Windows 11 (10.0.26100), x64 |
| Runtime | .NET 10.0.16, workstation GC |
| Build | Release, no debugger attached |
| Date | 2026-12-29 |

The harness is `tools/benchmarks`, hand-rolled because the solution adds no package beyond the
test stack. Each benchmark warms up with three runs, then times 21 batches and reports the median
batch as the cost per operation, with the 95th percentile so a tail is visible. Where the kernel
counts its own work, the count is printed beside the time, so a number cannot drift from what
actually ran. Run it with `dotnet run -c Release --project tools/benchmarks`, or `--quick` for a
shorter pass.

## Results

| Operation | Median | p95 | Verified count |
|---|---:|---:|---|
| One tick of an idle world (60 Hz budget is 16.67 ms) | 76 ns | 344 ns | 0 signal evaluations |
| One root change through a chain of 50 signals | 3.01 µs | 3.11 µs | 51 evaluations |
| One root change fanned to 1,000 leaves | 70.2 µs | 81.9 µs | 1,001 evaluations |
| Render packet, 2,003 draws | 3.31 ms | 3.39 ms | |
| Chronicle append | 499 ns | 956 ns | |
| Canonical hash, 2,005 entities | 9.46 ms | 12.6 ms | |
| `World.Commit`, one field through the front door | 2.26 µs | 2.51 µs | |
| Replication event, encode and decode | 95 ns | 97 ns | |
| Kindling parse and print, the Door vector | 20.7 µs | 21.5 µs | |

The raw output is in [`RESULTS.md`](../../tools/benchmarks/RESULTS.md).

## What they say

**Idle costs nothing.** An idle tick is 76 ns, two hundred thousandths of the 16.67 ms budget,
and the kernel's own counter confirms zero signal evaluations. This is charter commitment 4 as a
measurement: a world where nothing changes does no work. At this cost the tick loop itself is not
what limits a session; the 60 Hz timer's resolution dominates long before the loop does.

**Each signal computes once, and cheaply.** The chain evaluates exactly 51 nodes for one change
and the fan-out exactly 1,001: no node ran twice. The per-node cost is about 59 ns in the chain
and 70 ns in the fan-out. A world with ten thousand dependent signals changing every tick would
spend about 0.7 ms of the 16.67 ms budget on evaluation.

**The front door is cheap enough to be invisible.** A commit that passes schema checks, the
permission check across four sources, the relation index, the layer write, the chronicle entry
and the replication hook costs 2.26 µs. A handler that writes a hundred fields per tick spends
0.23 ms. The front door being the only way in does not make it a bottleneck.

**Chronicle and replication are not the wire's cost.** Appending a chronicle event costs 499 ns;
encoding and decoding a replication event 95 ns. At a thousand events per second the chronicle
costs half a millisecond per second of wall time.

**The canonical hash is the operation to watch.** Hashing 2,005 entities takes 9.46 ms, which is
4.7 µs per entity and more than half of a 16.67 ms frame. Nothing in Phase 0 hashes per tick, so
this is not a problem today. It becomes one if a design wants the hash on a hot path: a snapshot
per tick, or a hash compared on every replication batch. The first optimisation is clear and
structural: the hash serialises the whole world every time, when a world that changed one field
has changed one entity. An incremental hash over per-entity digests would make the cost
proportional to what changed. That is a Phase 1 design decision, recorded here so it is not
discovered late.

**As built, Phase 1, slice 3 (2027-01-01).** The content hash is now a trie over per-entity
digests, kept as the world changes, so a change costs its own leaf and the nodes above it; the
[Phase 1 log](10-phase-1-log.md) has the numbers. The digest of the whole text is unchanged at
about 9.5 ms for 2,005 entities, and remains what a record costs when it is saved or loaded.

**The packet build is proportional to the scene, as it should be.** 2,003 draws build in 3.31 ms,
or 1.65 µs per draw. That is a full rebuild with no culling, no caching and no delta: Phase 0's
builder walks every visible entity and composes every transform. At 2,000 draws it is a fifth of
the frame; at 10,000 it would be the frame. The presentation contract already carries
`posesOnly` and `relight` flags for the renderer to skip work; the builder does not yet exploit
them, and does not yet cache a static scene's draws. Those are the obvious Phase 1 rows, and
this number is the reason to schedule them.

**Kindling's structure parser is fast enough for a save hook.** Parsing and printing the Door
vector, the richest Ember in the corpus, takes 20.7 µs. A linter that runs on every keystroke
across a pack of a hundred Embers would still be under 2 ms.

## What is not measured

- Nothing here involves a renderer, a network, or a second process. The numbers are the kernel
  alone in one process.
- The Chisel spike has its own report,
  [`07-chisel-spike-results.md`](07-chisel-spike-results.md), measured on the same machine.
- Memory: no benchmark reports allocations. The packet build and the canonical hash both
  allocate per call, and the GC pauses visible in the p95 of the idle tick (344 ns against a
  76 ns median) are the first place to look.
- No measurement has been made against any other platform. The charter's 10x is a target these
  numbers will be compared against once the measurement week has produced the other side.
