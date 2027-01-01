---
title: "Renderer spike: measurement protocol"
volume: product
status: draft
version: "1.4"
updated: 2027-01-01
---

# Renderer spike: measurement protocol

The rule for gate G1 is fixed here, before any run is recorded, so a result cannot bend the rule.
The risk register says "G1 rule fixed first" ([risks](04-risks-and-mitigations.md)); this is that.
Version 1.1 added two rules that the first recorded matrix forced: a run measures a machine's
sustained state, and a run must show that its avatars moved. Version 1.2 records what a headset
run measures with, the runtime's refresh rate and eye size, and names the reference setting.
Version 1.3 changes no rule of pass or fail. It gives a headset run the two-shot rule through a
witness viewport, says how the roadmap's percentile rule is read on a paced headset loop, and
records a longer headset sample as a diagnostic outside the matrix. Version 1.4 changes no
rule either; it is the protocol Phase 1 records with. After the first packet the spike sends
poses-only frames, as a client does when only poses move, so the contract boundary costs what a
delta costs and nothing is made per pose. The frame log carries the engine's process and physics
steps and the wall clock, which is the timeline that places a stall, and `stall_timeline.py` reads
it. The gate's numbers were recorded under 1.3 and are not re-read.

## The question

[Decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md) keeps Godot as the first
renderer backend if the spike holds 90 Hz at the target avatar count with frame time p99 under
11 ms, or lands within 30 percent of a Unity build of the same scene. The charter's commitment 11
names 20 avatars at 90 Hz on the reference PC ([charter](../02-vision/03-the-ten-x-charter.md));
the roadmap's spike scene is 50 animated avatars ([roadmap](02-roadmap-and-staffing.md)). The
avatar design leaves the per-avatar budget "to be fixed by the Phase 0 benchmark"
([avatars](../03-architecture/07-avatar-and-embodiment.md)). So the spike answers three things:

1. Does Godot, driven only by packets across the presentation contract, hold 90 Hz with 50 avatars?
2. Does it hold 90 Hz with the charter's 20?
3. What does one avatar cost, and where does the cost go?

**The reference PC was undefined when these numbers were taken.** The charter measures "on the
reference PC" and, until 2026-12-31, did not say which; it now does
([charter](../02-vision/03-the-ten-x-charter.md)). Every number here is from the one machine
available, a 2020 laptop named in the results' provenance. They are a statement about that
laptop, not about the reference PC, and they have not been taken on it.

## The scene

Fixed for every recorded run. Any change to it is a new version of this protocol.

| | |
|---|---|
| World | The corpus room [First Light](../../corpus/worlds/first-light/README.md), its floor widened to 28 by 20 metres and its table moved to the viewer's side, both through session changes on the kernel |
| Avatars | 50 entities in 10 columns and 5 rows, 1.1 metres apart and 1.3 metres deep, the first row 2.5 metres from the viewer, every one inside the view |
| Avatar mesh | One skinned mesh of 55 bones on a VRM 1.0 humanoid rig, 24,606 triangles and 13,090 vertices, four weights per vertex, GPU skinning, no textures |
| Motion | A walk cycle that moves every bone of every avatar every frame |
| Lighting | One directional light with shadows and the room's one point light |
| Rendering | Godot 4.8, Forward+, MSAA 4x, stereo at what the runtime asks at 100 percent: 2016 by 2240 per eye on SteamVR |
| Per frame | The kernel draws the world (53 draws, 1 light), adds 2,750 bone poses, encodes 137 KB with the contract codec; the renderer decodes it and applies it |

## What is measured

**Frame interval.** The wall-clock time from the start of one frame to the start of the next. On
a desktop run nothing paces the loop, so the interval is what the frame costs. In a headset the
compositor paces the loop: the interval is the refresh period while the application keeps up, and
a multiple of it once it has fallen behind.

**Late frame.** A frame whose interval exceeds one and a half refresh periods, 16.7 ms at 90 Hz.
The compositor shows the previous frame again in its place. Late frames are counted over the
measured window.

**GPU time.** What the engine's timer queries report for the GPU's render of each frame.

**Phases.** Main-thread time for the kernel's build, the encode, the decode and the apply, each
frame. Their sum is what the contract boundary costs.

**The engine's frame.** What Godot reports for its process step and its physics step on the frame
before, and the wall clock each frame began at. With the interval and the phases they make a
timeline: the contract's work, the engine's two steps, the GPU's render, and what is left, which
was spent outside the engine's frame, in the wait for the compositor, the driver or the system.
`stall_timeline.py` prints it for every frame over a threshold and says where a slow frame's time
went. The process step holds every node's work, the spike's included, and the engine's own
skeleton update after the poses are set.

**CPU clock.** The fastest logical processor's clock, sampled once a second through the run, as a
percentage of the nominal rate. It is kept with every run.

**The sustained state.** The first matrix recorded under version 1.0 ran each configuration for
two seconds. The same CPU work took 2.07 ms in one block of frames and 3.44 ms in another, with
GPU time unchanged: the laptop's processor runs its first seconds at a burst clock that sustained
load cannot hold, then steps down, in more than one regime. A run measured in the burst flatters
the result by up to 1.66 times. So a run loads the machine for a warm-up before it measures, and
the warm-up is in seconds, not frames.

## How

A desktop run renders the scene at the reference pixel count, 4032 by 2240, into a window on the
laptop panel, with vsync off, so that the frame interval is the cost. That is both eyes of a
Valve Index at what SteamVR asks for 100 percent. It is a proxy: mono, with one view's draw calls.
Each run is 30 seconds: the first 15 are warm-up and discarded, the last 15 are measured.
`renderer/spike-godot/run_protocol.py` runs the matrix. The first matrix, of 2026-12-30, rendered
the panel's 2880 by 1600 instead, half the pixels, and was recorded again.

```
Godot --xr-mode off --path renderer/spike-godot --resolution 1920x1080 ++ --seconds=30 --warmup-seconds=15 \
      --avatars=50 --frames-out=<csv> --shot=<early.png>@60 --shot=<late.png>
```

A headset run renders through OpenXR on SteamVR with the Index on the desk, not worn. The view
is the headset's own tracked camera with its pose replaced at the standing pose each frame, so
the crowd fills it whatever way the headset lies; a stereo viewport refuses any other camera.
Stereo, the real compositor, the real pacing. `renderer/spike-godot/run_headset.py` runs it.
The run's own frames go to the compositor and cannot be read back, and Godot's desktop window
shows nothing in this mode, so it is minimised. A second, mono viewport shares the run's scene
and draws it from the standing pose at the two shot frames and at no other time: the witness.

```
Godot --xr-mode on --path renderer/spike-godot ++ --xr --pin --seconds=35 --warmup-seconds=15 --avatars=50
```

**A long sample is a diagnostic, not the matrix.** Twenty seconds hold 1,801 frames at 90 Hz: a
count that drops one frame in three such runs has a rate that twenty seconds cannot size. When the
matrix shows a few late frames and no burst, the same runner takes a longer sample,
`run_headset.py --measured 60 --out <a directory of its own>`, and it is kept apart from the
matrix's evidence and named as what it is.

**A headset run takes what the runtime gives it and records both.** The engine does not report
the refresh rate, so the run reads it off the pacing of its own warm-up frames: the compositor
releases one frame per refresh period, and their median interval is that period. The eye size
comes from the runtime. A late frame is one and a half periods at that rate.

**The reference setting is 90 Hz at 100 percent.** At 100 percent SteamVR asks for 2016 by 2240
per eye, which is 1.4 times the Index's panel on each axis, not the panel's 1440 by 1600. SteamVR's
defaults on this machine were 120 Hz with the resolution on Auto, which resolved to the same 2016
by 2240: the same pixels, with a quarter less time per frame. That is a harder setting. A pass
there covers the reference setting. A miss there settles nothing about the reference setting,
which must then be run on its own.

The project enables OpenXR, so a run says which it wants: `--xr-mode off` for the desktop, `on` for
the headset. Without a runtime, a headset run reports that and exits; it cannot block on a dialog.

Each configuration runs three times. A run's evidence is its setup line with the run's exact
parameters, its summary of percentiles as JSON, its per-frame CSV and its CPU clock per second.
Desktop runs add two shots; headset runs add two witness shots. All are kept under
`renderer/spike-godot/results/`, named by date, setting and configuration. The laptop is
otherwise idle.

**The shots are taken outside the measured window.** Reading a frame back to the CPU stalls the
loop for a fifth of a second. The first matrix put a shot at frame 150, inside the measurement,
and every configuration showed one late frame of 166 to 260 milliseconds, the empty room included.
The early shot is now taken in the warm-up and the late one after the last measured frame.

**A run must show that its avatars moved.** Two shots from one run must differ, and the runner
refuses the run if they match. On the desktop they are frames of the run's own viewport. On the
headset they come from the witness, which draws the same nodes the headset draws, and the count
of frames in which the probe bone took a new pose is kept beside them. The rule exists because it
failed once: see *Runs before this version*.

## Pass and fail

| Check | Rule | Evidence |
|---|---|---|
| **G1, 50 avatars** | Headset at the reference setting: zero late frames over 20 measured seconds, in every run; and desktop: frame interval p99 under 11.1 ms with zero late frames | The worst of three runs in each |
| **Charter 11, 20 avatars** | The same rule at 20 avatars | The worst of three runs in each |
| **Per-avatar cost** | The slope of the median desktop frame interval against avatar count at 0, 10, 20 and 50 | Three runs at each count |
| **Unity comparison** | Run only if Godot misses G1: the same scene in Unity, within 30 percent | Not in this protocol's runs |

The worst of three runs is reported, not the median, because a frame rate is a promise about the
tail. The CPU clock beside each run says which state the machine was in. A desktop pass is
necessary and not sufficient: it shows the cost and cannot show the pacing. A headset pass needs
the headset run.

**Two rules, and which one decides.** The roadmap's rule is a percentile: "frame time p99 under
11 ms". The rule fixed here for the headset is stricter, zero late frames, so that a pass leaves
no argument. On a paced headset loop the interval is the refresh period, 11.11 ms at 90 Hz,
whether a frame costs 2 ms or 10; so the roadmap's "frame time" is measured directly only by the
unpaced desktop proxy, and on the headset it is read as the share of frames presented on time,
99 percent of them at p99. Where the two rules disagree, the result is reported against both and
the rule is not changed after the fact; which one the gate is decided by is the gate's decision
to record.

## What this cannot show

- The avatar is a mannequin: no toon shader, no outlines, no layered clothing, no spring bones, no
  blendshapes. It measures geometry, skinning and draw overhead. Real avatars cost more on the GPU
  than this, and the per-avatar number is a floor.
- The kernel is in the Godot process. The codec is measured; a transport is not.
- Fifty avatars fill one view from 2.5 to 9 metres with no culling by distance or relevance. This
  is the worst case for a single view, not a typical one.
- **GPU time is not available on the headset.** The engine's timer queries report nothing for the
  stereo path, so a headset run has its pacing and its CPU phases, and no GPU number. Where a
  headset frame goes wrong, the GPU can only be inferred.
- **The witness is not the headset's picture.** It draws the run's nodes through the engine's
  ordinary mono path; the stereo images the compositor receives are the engine's own to make. That
  the headset's picture moves is seen only in the headset or in the runtime's mirror.
- A desktop run is mono and unpaced. A headset run draws the scene twice. And because the
  compositor lets the processor rest between frames, a paced client runs at a higher clock than the
  uncapped proxy: 3.7 to 4.2 GHz against 2.8 to 3.1 in the sustained desktop runs. The proxy's
  CPU times are therefore pessimistic for a client at 90 Hz and its GPU times optimistic.
- Monado is not installed, so SteamVR is the only runtime measured.
- With the headset on the desk, SteamVR presented normally on 2026-12-31; the runs were not
  paused for the headset being unworn. Should a run ever be, its measured time falls short and
  the runner refuses it.

## Runs before this version

No number from before the two-shot rule stands.

While the spike was built, on 2026-12-30, exploratory desktop runs reported an interval p50 of
3.2 ms and p99 of 4.9 ms at 50 avatars, and the first recorded matrix reported a p99 of 6.24 ms.
All of them measured static meshes. A mesh instance created in code points at no skeleton: its
skeleton path is empty, not its parent, which is what imported scenes carry in their files. Every
avatar was drawn in its rest pose beside an idle skeleton, and the pictures were believed to show
animation because a rest pose with legs apart looks like a stride. The fault was found by taking
two shots from one run and finding them byte-identical while the view's own motion showed up.
The spike now sets the path, checks at startup that each body resolves to its skeleton, and
carries the two-shot rule.

**A headset run's window was a frozen picture.** The first headset runs, at SteamVR's defaults
and the first sample at the reference setting, proved their motion by the bone probe alone, and
their Godot window showed a crowd that never moved. In XR mode the engine presents to the
compositor alone; the window keeps a frame from start-up. It was taken for a stalled run, on
2026-12-31, and asked about. The runs were sound, and their picture was never in the window. From
version 1.3 the window is minimised, and every headset run carries two witness shots that the
runner compares. The samples taken before it are kept, named `-first`, and are not the gate's.
