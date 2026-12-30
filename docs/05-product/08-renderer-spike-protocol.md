---
title: "Renderer spike: measurement protocol"
volume: product
status: draft
version: "1.0"
updated: 2026-12-30
---

# Renderer spike: measurement protocol

The rule for gate G1 is fixed here, before any run is recorded, so a result cannot bend the rule.
The risk register says "G1 rule fixed first" ([risks](04-risks-and-mitigations.md)); this is that.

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

## The scene

Fixed for every recorded run. Any change to it is a new version of this protocol.

| | |
|---|---|
| World | The corpus room [First Light](../../corpus/worlds/first-light/README.md), its floor widened to 28 by 20 metres and its table moved to the viewer's side, both through session changes on the kernel |
| Avatars | 50 entities in 10 columns and 5 rows, 1.1 metres apart and 1.3 metres deep, the first row 2.5 metres from the viewer, every one inside the view |
| Avatar mesh | One skinned mesh of 55 bones on a VRM 1.0 humanoid rig, 24,606 triangles and 13,090 vertices, four weights per vertex, GPU skinning, no textures |
| Motion | A walk cycle that moves every bone of every avatar every frame |
| Lighting | One directional light with shadows and the room's one point light |
| Rendering | Godot 4.8, Forward+, MSAA 4x, stereo at the headset's panel resolution |
| Per frame | The kernel draws the world (53 draws, 1 light), adds 2,750 bone poses, encodes 137 KB with the contract codec; the renderer decodes it and applies it |

## What is measured

**Frame interval.** The wall-clock time from the start of one frame to the start of the next. On
a desktop run nothing paces the loop, so the interval is what the frame costs. In a headset the
compositor paces the loop: the interval is the refresh period while the application keeps up, and
a multiple of it once it has fallen behind.

**Late frame.** A frame whose interval exceeds one and a half refresh periods, 16.7 ms at 90 Hz.
The compositor shows the previous frame again in its place. Late frames are counted over the
steady state.

**GPU time.** What the engine's timer queries report for the GPU's render of each frame.

**Phases.** Main-thread time for the kernel's build, the encode, the decode and the apply, each
frame. Their sum is what the contract boundary costs.

**Steady state.** The first 120 frames of a run are warm-up and are discarded: shaders compile
and the first packet is a full reload. A run measures at least 480 frames after that.

## How

A desktop run renders the scene at the headset's pixel count (2880 by 1600, both eyes of a Valve
Index) into a window on the laptop panel, with vsync off, so that the frame interval is the cost.
It is a proxy: mono, with one view's draw calls.

```
Godot --path renderer/spike-godot --resolution 1920x1080 ++ --frames=600 --warmup=120 \
      --avatars=50 --frames-out=<csv> --shot=<png>
```

A headset run renders through OpenXR on SteamVR with the Index on the desk, not worn, its view
pinned at the standing pose so the crowd fills it whatever way the headset lies. Stereo, the real
compositor, the real pacing. SteamVR's render resolution is set to 100 percent and recorded.

```
Godot --path renderer/spike-godot ++ --xr --pin --frames=1920 --warmup=120 \
      --avatars=50 --frames-out=<csv>
```

Each configuration runs three times. The spike prints a setup line with the run's exact parameters,
a summary of percentiles as JSON, the per-frame CSV and a shot. All four are kept under
`renderer/spike-godot/results/`, named by date and configuration. The laptop is otherwise idle.

## Pass and fail

| Check | Rule | Evidence |
|---|---|---|
| **G1, 50 avatars** | Headset: zero late frames in 1,800 measured frames (20 seconds at 90 Hz), and desktop: frame interval p99 under 11.1 ms with zero late frames | The worst of three runs in each |
| **Charter 11, 20 avatars** | The same rule at 20 avatars | The worst of three runs in each |
| **Per-avatar cost** | The slope of the median desktop frame interval against avatar count at 0, 10, 20 and 50 | Three runs at each count |
| **Unity comparison** | Run only if Godot misses G1: the same scene in Unity, within 30 percent | Not in this protocol's runs |

The worst of three runs is reported, not the median, because a frame rate is a promise about the
tail. A desktop pass is necessary and not sufficient: it shows the cost and cannot show the pacing.
A headset pass needs the headset run.

## What this cannot show

- The avatar is a mannequin: no toon shader, no outlines, no layered clothing, no spring bones, no
  blendshapes. It measures geometry, skinning and draw overhead. Real avatars cost more on the GPU
  than this, and the per-avatar number is a floor.
- The kernel is in the Godot process. The codec is measured; a transport is not.
- Fifty avatars fill one view from 2.5 to 9 metres with no culling by distance or relevance. This
  is the worst case for a single view, not a typical one.
- The Index runs at 90 Hz here. Its faster modes are not tested.
- Monado is not installed, so SteamVR is the only runtime measured.
- With the headset on the desk, SteamVR may pause an application it sees as not worn. If a run's
  frame count shows that, the headset is worn for the measured runs, with the user's agreement.

## Exploratory runs before this protocol

Two desktop runs were made on 2026-12-30 while the spike was being built, to find bugs and look at
the picture. The second measured an interval p50 of 3.2 ms and p99 of 4.9 ms at 50 avatars. They
are not recorded results and are superseded by the runs this protocol fixes.
