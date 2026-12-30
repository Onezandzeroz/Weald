---
title: "Renderer spike: desktop results"
volume: product
status: draft
version: "0.1"
updated: 2026-12-30
---

# Renderer spike: desktop results

Numbers from one laptop, on one day, from the code at commit `91c428f`, recorded by the
[measurement protocol](08-renderer-spike-protocol.md) at version 1.1. They are the desktop half of
gate G1. The headset half has not been run. No charter target is called met by them.

## Provenance

| | |
|---|---|
| CPU | Intel Core i7-10875H, 8 cores, nominal 2304 MHz; sustained 2.8 to 3.1 GHz under this load |
| Memory | 32 GB |
| GPU | NVIDIA GeForce RTX 2070 Super (laptop) |
| OS | Windows 11 (10.0.26100), x64 |
| Engine | Godot 4.8 stable, mono build (`6b1d9928d`), Vulkan 1.4.357, Forward+ |
| Runtime | .NET 10, the kernel inside the Godot process |
| Scene | 50 skinned avatars of 24,606 triangles on a 55-bone rig, every bone moving every frame; the corpus room; one shadowed sun and one point light; MSAA 4x at 2880 by 1600, both eyes of a Valve Index; vsync off |
| Per frame | 53 draws, 1 light, 2,750 bone poses, 137 KB encoded and decoded through the contract codec |
| Method | Twelve runs: three at each of 0, 10, 20 and 50 avatars; each 30 seconds, the first 15 discarded as warm-up; the CPU clock sampled every second |
| Evidence | `renderer/spike-godot/results/2026-12-30-desktop/`: per run its setup line, summary, per-frame CSV, clock and two shots; `runs.json` holds all twelve |

## Results

The worst of three runs at each count, as the protocol requires.

| Avatars | Frame interval p50 | p99 | max | Late frames | GPU time p99 | CPU clock p50 | Draw calls | Primitives |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 1.85 ms | 2.81 ms | 4.85 ms | 0 | 1.63 ms | 2816 MHz | 15 | 170 |
| 10 | 2.96 ms | 3.34 ms | 4.63 ms | 0 | 2.32 ms | 3066 MHz | 65 | 1,230,470 |
| 20 | 3.51 ms | 4.57 ms | 7.48 ms | 0 | 3.19 ms | 2848 MHz | 115 | 2,460,770 |
| 50 | 4.69 ms | 8.31 ms | 11.65 ms | 0 | 4.30 ms | 3090 MHz | 265 | 6,151,670 |

From 10 avatars up, three runs at one count agree on the median within 0.03 ms. The empty room's
three spread over 0.28 ms, its frame being short enough for the engine's fixed work to show its
variance. Nothing before the sustained-state rule was reproducible at all.

The contract boundary's share, medians at 50 avatars: the kernel's build 0.65 ms, the encode
0.51 ms, the decode 0.70 ms, the apply 0.57 ms. Together 2.42 ms, against 0.10 ms for the empty
room: 46 µs per avatar per frame, and 41 to 46 at every count. The remainder of the frame
interval's slope, 11 µs per avatar, is the engine's own work in mono: skeleton updates and draw
submission.

The GPU's share: 3.90 ms at 50 avatars, against about 1.2 ms for the empty room, which is the
MSAA resolve of a 4.6 million pixel frame. The desktop frame is bound by the CPU: the GPU finishes
before the next frame begins.

### The gate's desktop half

| Check | Rule | Result |
|---|---|---|
| G1, 50 avatars | interval p99 under 11.1 ms, zero late frames | **p99 8.31 ms, 0 late. Pass, with a quarter of the budget to spare** |
| Charter 11, 20 avatars | the same | **p99 4.57 ms, 0 late. Pass, with more than half to spare** |

The headset half of both is open. A desktop pass is necessary and not sufficient.

### Per-avatar cost

The slope of the median interval from 0 to 50 avatars is 57 µs per avatar per frame. The avatar
design infers a budget of 0.5 ms of CPU per avatar per tick with all reflexes running
([avatars](../03-architecture/07-avatar-and-embodiment.md)); the measured cost of contract and
engine together for a mannequin is a ninth of that, which leaves the rest for reflexes. That is
consistent with the inference and does not confirm it: nothing here simulates a spring bone.

The cost per avatar is not constant. The first ten cost 111 µs each, the next ten 55 µs, the last
thirty 39 µs. The contract boundary scales linearly, so the bend is in the engine's or the GPU's
share, and I have not traced it. One candidate is visible in the table: the processor ran at
2816 MHz for the empty room and 3090 MHz with the full crowd, so the baseline was measured at a
lower clock than the slope.

## What the recording taught about recording

**The avatars were static meshes until the two-shot rule.** A mesh instance created in code
points at no skeleton. Every run before the rule, including a first recorded matrix, timed the
wrong scene; the pictures were believed to show a walk because a rest pose with legs apart looks
like a stride. The protocol's last section has the account. The rule now refuses a run whose two
shots match, and the spike checks at startup that each body resolves to its skeleton.

**The laptop has more than one clock.** The same CPU work took 2.07 ms in one block of frames and
3.44 ms in another, with the GPU unchanged, in two-second runs. In sustained runs the processor
settles at 2.8 to 3.1 GHz against bursts near 5 GHz, and the GPU with it: 3.90 ms at 50 avatars
sustained against 2.78 ms in a burst. The two-second runs flattered the result by up to 1.66 times
on the CPU and 1.4 times on the GPU. Every number in this document is from the sustained state,
and every run's evidence names its clock.

**A screenshot costs a fifth of a second.** Reading a frame back to the CPU stalls the loop. The
first matrix took one at frame 150, inside the measurement, and every configuration, the empty
room included, showed one late frame of 166 to 260 ms. Shots are now taken in the warm-up and
after the last measured frame.

## What this settles for Hearth

- Godot 4.8, driven only by packets across the presentation contract, draws 50 skinned, animated
  avatars at the headset's pixel count on this laptop with frame p99 at 8.31 ms, mono. The
  renderer-agnostic contract costs 46 µs per avatar per frame on this CPU.
- The decode is the dearest phase at 0.70 ms: the pose record is a class with two arrays, so
  2,750 poses allocate about 8,000 objects a frame on each side of the codec. A pose stream of
  pooled structs would cut that; it is a candidate for the contract's next minor version, to be
  decided in Phase 1 with the renderer's real needs known.
- The charter's "reference PC" is undefined. These numbers describe this laptop.

## Not done here

- The headset run on the Index through SteamVR: the gate's other half. The spike has the path
  (`--xr --pin`); it needs the headset plugged in and SteamVR running.
- The subjective pass with the headset worn, after the numbers pass.
- Monado, which is not installed.
- The Unity comparison, which the roadmap runs only if Godot misses the absolute target.
