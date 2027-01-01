---
title: "Renderer spike: results"
volume: product
status: draft
version: "0.4"
updated: 2026-12-31
---

# Renderer spike: results

Numbers from one laptop and one headset, recorded on 2026-12-30 and 2026-12-31 under the
[measurement protocol](08-renderer-spike-protocol.md) at version 1.3. The gate's numbers are the
desktop matrix at the reference pixel count and the headset runs at the reference setting, 90 Hz
at 100 percent. They are a statement about this machine. No charter target is called met by them.

**In short.** The charter's count passes and the roadmap's count sits on the edge. At 20 avatars
both halves hold with margin: a desktop frame interval of p99 7.89 ms in the worst run, and on the
headset no late frame in 43,216 across the samples. At 50 avatars the desktop's three runs have p99 9.62, 9.82 and 11.33 ms,
the worst two percent over the 11.1 ms line. On the headset two runs of three held 90 Hz and the
third dropped to half rate for a third of a second: 24 late frames in 1,777, 1.4 percent of them.
A longer sample then held 50 avatars at 90 Hz for three minutes without a late frame.
So at 50 the worst run misses under the roadmap's percentile rule and under the protocol's stricter
one, on both halves, and two runs in three pass on each. The decision was taken on 2026-12-31: Godot
stays, and 50 avatars on this laptop is recorded as a miss. *The rule, and the decision* holds
both readings.

## Provenance

| | |
|---|---|
| CPU | Intel Core i7-10875H, 8 cores, nominal 2304 MHz. Sustained 2.4 to 2.6 GHz under the desktop load, where nothing paces the loop; 2.9 to 3.5 GHz under the paced headset load |
| Memory | 32 GB |
| GPU | NVIDIA GeForce RTX 2070 Super (laptop) |
| OS | Windows 11 (10.0.26100), x64 |
| Engine | Godot 4.8 stable, mono build (`6b1d9928d`), Vulkan 1.4.357, Forward+ |
| Runtime | .NET 10, the kernel inside the Godot process. SteamVR 2.19.7 for the headset runs, through OpenXR |
| Scene | 50 skinned avatars of 24,606 triangles on a 55-bone rig, every bone moving every frame; the corpus room; one shadowed sun and one point light; MSAA 4x at 4032 by 2240, both eyes of a Valve Index at SteamVR's 100 percent; vsync off on the desktop |
| Per frame | 53 draws, 1 light, 2,750 bone poses, 137 KB encoded and decoded through the contract codec |
| Method | Desktop: twelve runs, three at each of 0, 10, 20 and 50 avatars, each 30 seconds with the first 15 discarded as warm-up, the CPU clock sampled every second. Headset: three runs at each of 20 and 50 avatars, each 35 seconds with 20 measured, two witness shots each |
| Evidence | `renderer/spike-godot/results/`: `2026-12-31-desktop/` for the desktop at the reference pixels, `2026-12-31-headset-90hz/` for the headset at the reference setting, `2026-12-31-headset-90hz-long/` for its longer sample, `2026-12-31-headset/` for the run at SteamVR's defaults, and a directory per diagnostic. Per run its setup line, summary, per-frame CSV, clock and shots; `runs.json` holds each set |

## Desktop results at the reference pixels

The worst of three runs at each count, as the protocol requires. The p50 is the median of the
three runs' medians; the p99 and the maximum are the worst run's.

| Avatars | Frame interval p50 | p99 | max | Late frames | GPU time p50 | p99 | CPU clock p50 | Draw calls | Primitives |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 3.28 ms | 4.31 ms | 16.36 ms | 0 | 2.62 ms | 3.41 ms | 2560 MHz | 15 | 170 |
| 10 | 5.11 ms | 8.26 ms | 11.35 ms | 0 | 4.22 ms | 7.19 ms | 2388 MHz | 65 | 1,230,470 |
| 20 | 5.25 ms | 7.89 ms | 11.43 ms | 0 | 4.45 ms | 6.10 ms | 2440 MHz | 115 | 2,460,770 |
| 50 | 6.73 ms | 11.33 ms | 13.50 ms | 0 | 5.64 ms | 9.85 ms | 2449 MHz | 265 | 6,151,670 |

At 50 avatars the three runs do not agree, and the disagreement is the finding. Their medians are
6.58, 6.73 and 7.57 ms and their p99 9.62, 9.82 and 11.33 ms. The third ran at a lower clock,
2,392 MHz at median with a maximum of 2,728, where the first two reached 3,156 and 2,702: it came
last in the matrix, when the laptop was at its hottest. In it, 27 frames of 1,932 went over
11.11 ms and most of those had GPU times of 7 to 10 ms. In the first two runs 5 frames of about
2,200 went over, with ordinary GPU times of 5.9 to 6.8 ms: a hiccup on the CPU side, roughly one
every three seconds, which a frame with more slack absorbs. At 20 avatars one frame of 8,177 went
over, by 0.3 ms.

**The frame is the GPU's at this pixel count.** The empty room costs 2.4 to 2.6 ms of GPU time
for a 9 million pixel frame, and 50 avatars add 3.0 to 3.9 ms more. The GPU's p99 at 50, 7.09 to
9.85 ms, is most of the interval's p99. At the half-pixel setting of the first matrix the GPU
finished well before the next frame began and the frame was the CPU's.

The contract boundary's share, medians at 50 avatars: the kernel's build 0.81 ms, the encode
0.61 ms, the decode 0.88 ms, the apply 0.62 ms. Together 2.92 ms, against 0.10 ms for the empty
room: 56 µs per avatar per frame, and 56 to 59 at every count. The remainder of the interval's
slope, 13 µs per avatar, is the engine's own work: skeleton updates and draw submission.

### The first matrix rendered half the pixels

The first desktop matrix, of 2026-12-30, reported a p99 of 8.31 ms at 50 avatars, "with a
quarter of the budget to spare". It had rendered the Index panel's 2880 by 1600. SteamVR's 100
percent for an Index is 2016 by 2240 per eye, 1.4 times the panel on each axis, and both eyes are
9.0 million pixels against the 4.6 million drawn. At the true pixel count the empty room costs
1.4 ms more and the 50-avatar frame 2.0 ms more at median and 3.0 ms more at p99. The first
matrix is kept under `2026-12-30-desktop/` and is not the gate's.

### The gate's desktop half

| Check | Rule | Result |
|---|---|---|
| Charter 11, 20 avatars | interval p99 under 11.1 ms, zero late frames | **p99 7.89 ms, 0 late. Pass, with 29 percent to spare** |
| G1, 50 avatars | the same | **p99 9.62, 9.82 and 11.33 ms. Two runs pass and the worst is 2 percent over. On the edge** |

### Per-avatar cost

The slope of the median interval from 0 to 50 avatars is 69 µs per avatar per frame, 56 of it the
contract boundary and 13 the engine. The avatar design infers a budget of 0.5 ms of CPU per
avatar per tick with all reflexes running
([avatars](../03-architecture/07-avatar-and-embodiment.md)); the measured cost of contract and
engine together for a mannequin is a seventh of that, which leaves the rest for reflexes. That is
consistent with the inference and does not confirm it: nothing here simulates a spring bone.

The cost per avatar depends on the clock, and the clock depends on the load. The same contract
work costs 46 µs per avatar at the 2.8 to 3.1 GHz of the half-pixel runs, 56 µs at the 2.4 to
2.6 GHz of the reference-pixel runs, where the GPU takes more of the power budget, and 39 µs at
the 3.3 to 3.5 GHz of the paced headset runs. As a figure of the code, not the machine: about
0.14 ms per avatar per GHz.

## Headset results at the reference setting

Recorded on 2026-12-31 with a Valve Index on SteamVR 2.19.7 through OpenXR: 90 Hz, 2016 by 2240
per eye, the headset on the desk and not worn, the view held at the standing pose. Three runs at
each of 20 and 50 avatars, each 35 seconds with the first 15 discarded and 20 measured, two
witness shots each. The evidence is under `renderer/spike-godot/results/2026-12-31-headset-90hz/`.

The worst of three runs at each count, as the protocol requires:

| Avatars | Late frames per run, 20 s | Worst | Frame interval p99 | Max | Contract work p50 | CPU clock p50 | Rule | Result |
|---:|---|---:|---:|---:|---:|---:|---|---|
| 20 | 0, 0, 0 | 0 | 11.44 ms | 12.83 ms | 1.03 ms | 2934 MHz | zero late frames | **pass** |
| 50 | 0, 24, 0 | 24 | 22.16 ms | 22.33 ms | 2.50 ms | 2856 MHz | zero late frames | **miss** |

At 20 avatars every run held 90 Hz for its whole window: 1,801 frames in 20 seconds, the interval at
11.11 ms in every two-second block, the worst interval 12.83 ms, well under the 16.67 ms at which a
frame is late. With the day's other samples that is 43,216 frames at 20 avatars without a late one.
The charter's commitment 11 asks 20 avatars at 90 Hz; on this headset they hold it.

At 50 avatars two runs did the same. The second held 90 Hz for its first measured 0.8 seconds, then
presented every frame two periods late for 23 frames, a third of a second at 45 Hz, from 0.82 to
1.12 seconds, and once more at 1.52 seconds: 1,777 frames in its 20 seconds. In those frames the
contract's work was its usual 2.5 to 4 ms and the garbage collector ran not at all. In every
50-avatar run the collector made about 190 gen0 and 100 gen1 collections in 20 seconds, and the
frames they fell in had the intervals of all the others. So the stretch is neither the contract's
work nor the collector's. What is left, the engine, the runtime and the GPU, is not timed on this
path. That it happens at 50 and never at 20 fits a frame near the GPU's budget, which a small
slowdown tips over; the mono proxy puts the GPU at 4.5 ms for 20 avatars and at 6 to 10 ms for 50.
That last step is inference.

The processor ran at 2.83 to 2.94 GHz in these runs, against 3.3 to 3.5 GHz in the first samples of
the day, which were taken on a cooler machine. The later a sample in the day, the lower the clock.

**A paced frame's interval is the refresh period, not its cost.** The interval is 11.11 ms at
median in every run, at 20 avatars as at 50, because the compositor releases a frame per period
whether the frame took 2 ms or 10. The p99 and the maximum are pacing jitter; the cost shows only
when a frame misses its slot. So the roadmap's "frame time p99 under 11 ms" is measured by the
unpaced desktop proxy, and on the headset it is read as the share of frames presented on time.

**GPU time is not readable on the headset path.** The engine's timer queries report nothing for
the stereo render, so a headset run has its pacing and its CPU phases.

### A longer sample

Twenty seconds hold 1,801 frames, too few to size a rate of one frame in five thousand. The
same runner took three runs of 60 measured seconds at each count, kept apart from the matrix under
`2026-12-31-headset-90hz-long/`. It is a diagnostic, not the protocol's matrix.

| Avatars | Late frames per run, 60 s | Worst | Interval max (worst) | CPU clock p50 |
|---:|---|---:|---:|---:|
| 20 | 0, 0, 0 | 0 | 12.46 ms | 2878 MHz |
| 50 | 0, 0, 0 | 0 | 12.23 ms | 2868 MHz |

In it no run dropped a frame: 16,204 at 20 avatars and 16,203 at 50, three minutes at each count,
the worst interval 12.46 ms. The processor ran at 2.8 to 2.9 GHz, lower than in any shorter run: the
later in the day and the longer the run, the lower the clock, and 50 avatars held 90 Hz through it.
The collector made 571 gen0 and 306 gen1 collections in each minute at 50, and the frames they fell
in had the intervals of all the others.

The four samples of the day, late frames per run:

| Sample | Length | 20 avatars | 50 avatars |
|---|---|---|---|
| First matrix, bone probe only | 3 runs of 20 s | 0, 0, 0 | 0, 0, 1 |
| First long sample, bone probe only | 3 runs of 60 s | 0, 0, 0 | 0, 3, 0 |
| **The matrix, with shots** | 3 runs of 20 s | 0, 0, 0 | 0, 24, 0 |
| The long sample, with shots | 3 runs of 60 s | 0, 0, 0 | 0, 0, 0 |

At 20 avatars, twelve runs and 43,216 frames at 90 Hz without a late one. At 50, twelve runs and
43,178 frames with 28 late, all of them in three runs: one frame in one, three in another, and a
third of a second at half rate in the third; then three runs of a minute with none. A rate that
shows in one run of three and then vanishes for three minutes has not been sized by anything here.

### The samples before the witness

The first samples at the reference setting proved their motion by the bone probe alone, before a
headset run carried shots, and are kept under `2026-12-31-headset-90hz-first/` and
`2026-12-31-headset-90hz-long-first/`. They are not the gate's. Their late frames are of the same
kinds as the matrix's. In the first matrix 50 avatars had one, frame 1,787 of the third run,
29.87 ms, with the contract's work at 2.83 ms against a 2.02 ms median and below the 3.89 and
4.18 ms maxima of two runs that dropped nothing. In the first long sample one run dropped three,
at 0.6, 3.4 and 6.2 seconds of its measured window, one of them 125 ms, and nothing in its
remaining fifty-three.

### At SteamVR's defaults: 120 Hz

The first headset run of the day was taken at SteamVR's defaults: 120 Hz with the same 2016 by
2240 per eye, a quarter less time for the same pixels. It is kept under `2026-12-31-headset/`.
At 20 avatars three runs held 120 Hz for their whole windows, 2,402 frames in 20 seconds each, with
no late frame: the charter's count, at a harder setting than the reference one. At 50 avatars the
loop held 8.33 ms almost throughout and dropped frames in one burst per bad run, 1, 0 and 23 late;
in the third run every phase of the contract's work ran about twice as long as usual for half a
second, and all 23 late frames fall inside it. A pass there covers the reference setting; a miss
there settles nothing about it, which is why the reference setting was run on its own.

## Phase 1, slice 2: from the spike

Three things were carried out of this spike into Phase 1. Their code is in the repository as of
2027-01-01; their numbers are taken on a quiet machine, and the ones not yet taken say so.

**The codec makes nothing per pose.** The spike above sent a full packet every frame and read it
back as a record per draw and per pose, with two arrays each, on both sides of the contract. The
gate's own frame logs give the old path's cost: 2.9 ms of contract work a frame at 50 avatars
(build 0.81, encode 0.61, decode 0.87, apply 0.63 ms), and the tail runs' collection columns show
860 KB allocated a frame, with 359 to 442 gen0 and 192 to 236 gen1 collections in a run of about
4,000 frames. The contract already had a flag for the case: a client that has the scene sends only
what moved. The spike now sends the full packet once and poses-only frames after, read into a
buffer it keeps, and the feed writes them from one it keeps too. A headless run of 340 measured
frames at 50 avatars, 2,750 poses each, spends 1.1 ms on the contract a frame (build 0.16, encode
0.27, decode 0.31, apply 0.34 ms), allocates 0.8 KB a frame, which is the engine's own, and
collects nothing. On the old path the contract cost 39 to 56 µs per avatar per frame; on the new,
in the matrix below, 27.

**The frame budget rule has a first form.** `hearth lint <world>` prices a scene's render packet
with what this spike measured: the room's fixed 2.5 ms at 9 million pixels, a triangle in a pass
at 0.5 ns, a draw at 1.5 µs and a pose at 0.11 µs, against three quarters of the frame. It is
calibrated on the recorded frame above: 6,151,670 primitives for 5.645 ms, which the model puts at
5.58 ms. A mesh it cannot price is named and the verdict says so; a world folder carries its
meshes' triangles in `meshes.json`, and an importer will write it. Both corpus worlds lint within
the budget. The rule does not yet price lights, transparency, particles or the engine's skeleton
update, and its numbers are this laptop's.

**The stall has its timeline, not yet its answer.** The frame log now carries the engine's process
and physics steps for the frame before and the wall clock each frame began at, and
`stall_timeline.py` prints every frame over a threshold with where its time went: the contract's
work, the engine's two steps, the GPU's render, or outside the engine's frame, in the wait for the
compositor, the driver or the system. The script reads a run's summary and looks only at its measured
window, where the start-up and the early screenshot are behind it.

A first attempt at the matrix under version 1.4, on 2027-01-01, ran with the processor held at
802 MHz, a flat line from the first second of the warm-up to the last, and is kept under
`2027-01-01-desktop-802mhz/` as a diagnostic. The laptop was plugged in with a battery worn to
about 4 percent of its capacity and taking no charge; the power scheme was the same "Turbo" with
the processor at its full state, so the cap was not Windows's. A firmware reset cleared it, with
the battery unchanged, so it was a stuck state of the embedded controller and not a throttle the
battery's level asked for. What a third of the clock did to this scene:

| Avatars | Interval p50 | Interval p99, worst of three | GPU p99 | Contract a frame | Clock |
|---:|---:|---:|---:|---:|---:|
| 0 | 2.66 ms | 20.80 ms | 3.92 ms | 0.01 ms | 802 MHz |
| 10 | 4.35 ms | 10.46 ms | 4.95 ms | 1.0 ms | 802 MHz |
| 20 | 6.07 ms | 9.71 ms | 5.39 ms | 1.9 ms | 802 MHz |
| 50 | 11.83 ms | 19.46 ms | 4.74 ms | 4.9 ms | 802 MHz |

On that machine the frame is the processor's. At 50 avatars the engine's own process step, which
holds its skeleton update, takes 14 to 19 ms a frame against 4.9 ms for the contract, and the GPU's
median is 3.5 ms where the gate's runs measured 5.6 to 6.2. No stall of the gate's size appeared:
the longest frame in any measured window was 25 ms. Fifty-four measured frames across the twelve
runs went over 20 ms. Forty-nine of them are in one run on an empty scene whose process step ran
at 16.7 ms for the whole window against 4 ms in its two siblings, which is what another process
holding a capped processor looks like; the other five, at 10, 20 and 50 avatars, put 83 to 96
percent of their excess time outside the engine's frame, in the wait between frames.

**The matrix under 1.4.** Recorded on 2027-01-01 after the firmware reset, as the only work on
the machine, and kept under `2027-01-01-desktop/`. It ran on a faster machine than the gate's:
the processor's median was 3,286 MHz at 50 avatars, where the gate's runs read 2,603, with a
minimum of 2,797 against 2,066. Every count passed its warm-up and its two-shot check. Worst of
three where it is a percentile or a maximum, the median otherwise:

| Avatars | Interval p50 | Interval p99, worst of three | Worst frame | GPU p99 | Contract a frame | Engine's process step | Clock p50 |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 2.49 ms | 2.97 ms | 3.21 ms | 2.41 ms | 0.003 ms | 2.8 ms | 4,396 MHz |
| 10 | 4.03 ms | 4.70 ms | 5.14 ms | 3.83 ms | 0.26 ms | 4.2 ms | 3,496 MHz |
| 20 | 5.09 ms | 5.51 ms | 5.70 ms | 4.45 ms | 0.53 ms | 5.4 ms | 3,424 MHz |
| 50 | 6.33 ms | 6.76 ms | 9.86 ms | 5.70 ms | 1.36 ms | 6.6 ms | 3,286 MHz |

Three things it shows, and one it does not.

*The contract costs 27 µs per avatar per frame.* At 50 avatars the four phases sum to 1.36 ms
(build 0.21, encode 0.35, decode 0.38, apply 0.42) against 2.9 ms in the gate's runs, and 26 µs
per avatar at 20. The build is a quarter of the gate's 0.81 ms because the draw list is no longer
rebuilt every frame; the decode fell from 0.87 ms with nothing allocated per pose; the encode and
the apply moved about as the clock did. Nothing is allocated a frame, against 860 KB, and there is
one collection a run, against some four hundred.

*No stall appeared.* Across 44,987 measured frames, at the count the gate's stall chose, no frame
was longer than 9.86 ms, and none passed 16.7 ms, the protocol's line for a late frame.

*At 50 avatars the roadmap's rule passes on all three runs on this laptop*, p99 6.74 to 6.76 ms
against a line of 11, where the gate's worst of three was 11.33. The gate's record stands as it
was taken, under 1.3 on the old path; this is the same scene and the same laptop under 1.4, cooler
after the reset and on the new path, and the two moved together. A hotter day may read otherwise.

*It does not attribute the stall.* The 80 to 125 ms stall was seen four times in a day, at 50
avatars only, on the old path and a hot machine, and never with the timeline in the log. Tonight
the path and the machine's state changed together and the stall did not come, so the cause cannot
be read out of this matrix; what it gives is a bound. The old path is still in the repository's
history, so the spike could run it again for a comparison on one machine state, but a thing that
happened four times in a day would want hours of runs to be caught, and the path it happened on
is gone. My recommendation is to take the bound and keep the timeline in the log: if a stall
returns under 1.4, its frames are placed the day it does. The headset half was not re-taken; it
needs SteamVR and the headset on the desk, and is the operator's to give.

## Where the tail comes from

**The collector is not it.** The pose record is a class with two arrays, so 50 avatars allocate
863 KB per frame on the two sides of the codec, 349 KB for 20: about 21 KB per avatar per frame.
In 20 measured seconds on the headset that brought about 190 gen0 and 100 gen1 collections at 50
avatars, and 77 and 2 at 20; in a minute, 571 and 306. No run that carries the columns had a gen2 collection.
In every run, on the headset and on the desktop, the frames a collection fell in have the intervals
of all the others: at 50 avatars on the headset their p99 is 11.7 ms or under, against the 22 ms
of the bad stretch, in which the collector did not run. The decode stays the dearest phase, and
pooled structs for the pose stream would cut it. That is a saving for Phase 1, and not the tail.

**A rare long stall, at 50 avatars only.** Besides the half-rate stretch, four runs of the day had
a frame of 80 to 125 ms: 81 and 92 ms in two desktop runs taken two hours after the matrix, 99 ms
in one with MSAA 2x, and 125 ms in a headset run. Each came with the contract's work at its usual
size, and on the desktop with the GPU's time unchanged. None came at 20 avatars, in 43,216 frames on the headset or in
any desktop run. In both desktop stalls a gen1 collection fell in the stalled frame or the one
after, which is too often for chance and is not a mechanism: the other hundred-odd collections of
each run cost nothing, and in the headset stretch the collector did not run. What is left is the
engine's own work between the packet and the draw, the runtime, the driver and the system, none of
which the frame log times. I have not traced it. A timeline of the engine's frame, around a stall,
is the first item to carry into Phase 1.

**The day's heat moves the desktop.** The tail diagnostic repeated 50 avatars on the desktop two
hours after the matrix, with the collection columns in the frame log. The GPU times were the
same, 5.5 to 6.0 ms at median. The intervals were not: p99 12.58, 15.65 and 12.47 ms, with the
processor at 2.2 to 2.7 GHz and dipping to 1,770, against p99 9.62 to 11.33 ms and 2.4 to 2.6 GHz
in the matrix. In the worst of them the whole run was slow, a median of 11.03 ms against 6.6 and
7.1 in its neighbours, with every phase of the contract's work about twice its usual time and a
normal clock reading. A 15-second warm-up outlasts the burst clock and not the heat of an hour's
running. The matrix's numbers stand as the gate's, taken as the protocol says; these say what the
same frame costs on this laptop at the end of a long session, and the direction is not in 50's
favour. They are kept under `2026-12-31-desktop-tail/`.

**MSAA is not where the GPU's time goes at 50.** With the frame log's GPU time to compare by,
three runs each at MSAA 4x, 2x and off gave 5.5 to 6.2, 5.2 to 5.5 and 3.6 to 4.9 ms at median,
and at p99 6.4 to 9.9, 5.2 to 6.3 and 4.4 to 4.9 ms. The avatars' geometry costs 3.6 to 4.9 ms
before any antialiasing: 1.2 million triangles a frame with their shadow pass. Turning MSAA down
would not buy this frame back on this GPU; fewer triangles per avatar at a distance would. They
are kept under `2026-12-31-desktop-msaa2/` and `2026-12-31-desktop-msaa0/`, and their intervals,
taken at the end of the day, are not compared with anything.

## The rule, and the decision

The roadmap's rule is a percentile: Godot stays the first backend if the spike "holds 90 Hz at
the target avatar count with frame time p99 under 11 ms, or within 30 percent of the Unity
result". The protocol added two things the roadmap does not say, the worst of three runs and zero
late frames on the headset. Both were fixed before any run was recorded, and neither is changed
now that the result is in.

| Count | Desktop, worst of three | Headset, worst of three | By the roadmap's words | By the protocol's |
|---:|---|---|---|---|
| 20, the charter's | p99 7.89 ms, 0 late | 0 late in 5,404 | pass | **pass** |
| 50, the roadmap's | p99 11.33 ms | 24 late in 1,777 | the worst run misses; two of three pass | **miss** |

At 20 avatars both halves hold with margin. At 50 the worst run misses under either reading, on
both halves, and two runs in three pass on each. The result sits on the edge, and it moves with
the machine's heat and with a stall that is not yet attributed.

**What I recommend: keep Godot, close G1, and record 50 avatars on this laptop as a miss.** The
roadmap's letter says that a miss sends the spike to the Unity comparison. This is a departure
from that letter, and here is the case for it.

- The spike was to show that a renderer driven only by packets across the contract can hold a
  frame. The contract's own cost is measured, 39 to 56 µs per avatar per frame, and the frame
  log clears it of the tail: the late frames have the contract's work at its usual size. What is
  at the limit is the GPU's budget for 50 avatars of 1.2 million triangles at 9 million pixels on
  a 2020 laptop, and that is a matter of the scene and the machine, which a change of engine does
  not touch unless the engine draws it much leaner.
- The Unity comparison would find out whether it does. It needs Unity installed and signed into,
  and the kernel cannot run inside Unity's runtime, so the kernel would go out of process first:
  days of work, on a mannequin. The renderer is the replaceable part by [decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)'s
  design, so the comparison costs less and says more in Phase 1, against real avatars, when a
  wrong choice could still be undone at the contract boundary.
- Closing G1 carries three things into Phase 1, none of them a renderer's: a budget rule that
  leaves a full room a quarter of the frame to spare, which this scene does not have at 50 on a
  GPU of this class; the attribution of the long stall; and the charter's "reference PC", which
  was undefined until the decision below.

What would change this: if the roadmap's clause is to hold to the letter, the Unity comparison
  runs next and the gate waits for it. That is a decision about the rule, not about the numbers,
  and it is yours.

**Decided, 2026-12-31.** Godot stays the first backend and G1 is closed
([decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)). The Unity comparison is
held for Phase 1, against real avatars. The reference PC is defined in the charter: a desktop
with a graphics card of the GeForce RTX 3060 class or better, a class above this laptop's mobile
chip, not twice it. The stall's attribution and the budget rule go into Phase 1's plan.

## What the recording taught about recording

**The avatars were static meshes until the two-shot rule.** A mesh instance created in code
points at no skeleton. Every run before the rule, including a first recorded matrix, timed the
wrong scene; the pictures were believed to show a walk because a rest pose with legs apart looks
like a stride. The protocol's last section has the account. The rule now refuses a run whose two
shots match, and the spike checks at startup that each body resolves to its skeleton.

**A headset run's window was a frozen picture.** In XR mode the engine presents to the compositor
alone, and the Godot window keeps a frame from start-up. The headset runs looked stalled on the
desktop, and were asked about, on the day they were first taken at the reference setting. The
runs were sound, but their motion was proven by a probe on one bone and their picture was nowhere
on the desktop. A headset run now takes two shots from a witness viewport that shares its scene,
the runner refuses the run if they match, and the window is minimised.

**The panel's pixels are not what the runtime asks for.** The first desktop matrix and the first
headset runs were described against the Index panel, 1440 by 1600 per eye, and the desktop proxy
rendered 2880 by 1600. SteamVR's 100 percent is 2016 by 2240 per eye, and its Auto, at the
defaults, resolved to the same. The desktop matrix was recorded again at 4032 by 2240.

**The laptop has more than one clock.** The same CPU work took 2.07 ms in one block of frames and
3.44 ms in another, with the GPU unchanged, in two-second runs. In sustained runs the processor
settles at 2.4 to 3.1 GHz against bursts near 5 GHz, lower the more pixels the GPU draws, and
lower again in a 60-second run than a 20-second one. The two-second runs flattered the result by
up to 1.66 times on the CPU and 1.4 times on the GPU. Every number in this document is from the
sustained state, and every run's evidence names its clock.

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
  avatars at the headset's pixel count on this laptop at a frame interval of p99 9.6 to 11.3 ms
  in mono, and 20 at p99 7.9 ms.
- The renderer-agnostic contract costs 39 to 56 µs per avatar per frame on this CPU, by its
  clock, and its decode is the dearest phase.
- On the Index through SteamVR at the reference setting, 20 avatars held 90 Hz through 43,216
  frames without a late one, and 50 through all but 28 of 43,178, a third of a second at half
  rate in the worst run. The charter's commitment 11 holds on this headset, for this scene.
- The charter's "reference PC" is defined in the charter since 2026-12-31. These numbers still
  describe this laptop and this headset, and have not been taken on it.

## Not done here

- The subjective pass with the headset worn, after the numbers.
- Monado, which is not installed.
- The Unity comparison, which the roadmap's letter calls for on a miss and which is held for
  Phase 1, against real avatars.
- The attribution of the long stall at 50 avatars, which the frame log of this version does not
  reach. It is a Phase 1 row; under version 1.4 it is bounded, below, and not attributed.
- Real avatars. The mannequin has no toon shader, outlines, layered clothing, spring bones or
  blendshapes, so the per-avatar number is a floor.
