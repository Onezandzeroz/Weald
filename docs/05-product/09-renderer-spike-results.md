---
title: "Renderer spike: results"
volume: product
status: draft
version: "0.2"
updated: 2026-12-31
---

# Renderer spike: results

Numbers from one laptop and one headset, on two days, recorded by the
[measurement protocol](08-renderer-spike-protocol.md): the desktop half of gate G1 at commit
`91c428f`, and a first headset run at commit `af817b4`, taken at SteamVR's defaults rather than
at the protocol's reference setting. They are a statement about this machine. No charter target is
called met by them.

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

The headset half is under *Headset results*: passed at 20 above the reference setting,
unsettled at 50. A desktop pass is necessary and not sufficient.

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

## Headset results

Recorded on 2026-12-31 with a Valve Index on SteamVR 2.19.7 through OpenXR, the headset on the
desk and not worn, the view held at the standing pose. Three runs at each of 20 and 50 avatars;
each 35 seconds, the first 15 discarded, 20 measured. Six runs. The evidence is under
`renderer/spike-godot/results/2026-12-31-headset/`.

**These were taken at SteamVR's defaults, not at the protocol's reference setting.** The runtime
paced the loop at 120 Hz and asked for 2016 by 2240 pixels per eye. The reference setting is 90 Hz
at 1440 by 1600 per eye. The defaults leave a quarter less time per frame and twice the pixels.

The worst of three runs at each count, as the protocol requires:

| Avatars | Late frames per run, 20 s | Worst | Frame interval p99 | Max | Rule | Result |
|---:|---|---:|---:|---:|---|---|
| 20 | 0, 0, 0 | 0 | 8.57 ms | 9.03 ms | zero late frames | **pass, at the harder setting** |
| 50 | 1, 0, 23 | 23 | 12.14 ms | 16.97 ms | zero late frames | **miss, at the harder setting** |

At 20 avatars every run held 120 Hz for its whole measured window: 2,402 frames in 20 seconds,
the interval at 8.33 ms in every two-second block, the contract boundary at 0.70 ms a frame, the
processor at 3.9 to 4.2 GHz. The charter's commitment 11 asks 20 avatars at 90 Hz; here they hold
at 120 Hz with twice the pixels. That is the headset half of commitment 11, passed above what it
asks.

At 50 avatars the loop held 8.33 ms almost throughout, and dropped frames in one burst. In the
third run, from frame 2212 to 2277, half a second, every phase of the contract's work ran about
twice as long as usual: the build 1.27 ms against 0.63, the apply 1.2 against 0.5. All 23 late
frames of that run fall inside that burst, and nowhere else. The first run had one late frame, the
second none. A 50-avatar frame at this setting costs close to the whole 8.33 ms, and half a
second of disturbance is enough to miss. **GPU time is not readable on the headset path**, so
which half of the frame is at the limit is inference: the stereo frame has twice the pixels of the
desktop proxy, whose GPU took 3.90 ms at 50 avatars, which puts a stereo frame near the budget.

So the gate's headset half stands like this: **passed at 20 avatars above the reference setting;
unsettled at 50.** A miss at the defaults says nothing about the reference setting, which has not
been run on the headset. That run needs SteamVR set to 90 Hz and 100 percent and takes four
minutes.

The processor ran at 3.7 to 4.2 GHz in these runs, against 2.8 to 3.1 GHz in the uncapped desktop
ones: the compositor lets it rest between frames. The desktop proxy's CPU times are therefore
pessimistic for a paced client, and its GPU times optimistic.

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

**A stereo viewport refuses a plain camera.** The first headset run drew nothing: with a
single-view camera every frame logged "the current camera doesn't match the view count of the
viewport", and the process then sat in its quit until it was killed. The pinned view is now the
headset's own tracked camera with its pose replaced. Ending a run with the runtime's hard exit was
no better: it fail-fasts when finalizers run under an engine being torn down, and the dialog
reached the user's screen once.

## What this settles for Hearth

- Godot 4.8, driven only by packets across the presentation contract, draws 50 skinned, animated
  avatars at the headset's pixel count on this laptop with frame p99 at 8.31 ms, mono. The
  renderer-agnostic contract costs 46 µs per avatar per frame on this CPU.
- On the Index through SteamVR, the same scene holds 20 avatars at 120 Hz with twice the panel's
  pixels, without a late frame in three runs of 20 seconds. The charter's commitment 11 holds on
  this headset above what it asks.
- At 50 avatars the gate is unsettled on the headset: at SteamVR's defaults the scene sits on the
  edge of the frame and drops frames in bursts; the reference setting has not been run.
- The decode is the dearest phase at 0.70 ms: the pose record is a class with two arrays, so
  2,750 poses allocate about 8,000 objects a frame on each side of the codec. A pose stream of
  pooled structs would cut that; it is a candidate for the contract's next minor version, to be
  decided in Phase 1 with the renderer's real needs known.
- The charter's "reference PC" is undefined. These numbers describe this laptop and this headset.

## Not done here

- The headset run at the reference setting, 90 Hz at 100 percent: the one that decides G1 at 50
  avatars. It needs two SteamVR settings changed and four minutes.
- The subjective pass with the headset worn, after the numbers pass.
- Monado, which is not installed.
- The Unity comparison, which the roadmap runs only if Godot misses the absolute target.
