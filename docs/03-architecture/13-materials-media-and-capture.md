---
title: "Materials, media and capture"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Materials, media and capture

This document defines the content surface of Hearth: the material model and its shader graphs, textures, scene geometry, light and sky, animation, the audio graph, media, capture and streaming, desktop and device modes, and the performance rules the linter enforces. Read it before building anything that draws, plays or records. The [feature completeness matrix](../07-appendix/05-resonite-feature-parity.md) sends every row labelled Media here.

## Why this document exists

The plan said one sentence about presentation: fidelity follows the renderer backend. Everything a builder touches daily went undesigned: materials, textures, lights, particles, cameras, audio, and the rules that keep them fast.

Resonite's docs show the gap. It supports no custom shaders and plans node-based shaders only after replacing its renderer ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Three material types form its documented practical set: PBS metallic, PBS specular and one toon type ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Its 48 optimization rules are prose a builder applies by hand ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Hearth can offer a shader graph because the renderer is pluggable through the presentation contract ([decision 0001](../06-decisions/0001-kernel-first-renderer-pluggable.md)) and the kernel holds no shader code [Hearth design]. A graph is data in the entity model; compilation runs inside the renderer process. Core materials use it from the first release, and authoring new graphs lands in Phase 3, as the next section states.

## One material model, three backends

A material is a Prototype [Hearth design]. Its body holds a shader graph, which is data, and its parameters, which are exposed fields. An instance overrides parameters like any Prototype field, so one rust material tints a thousand props ([Entities](02-entity-schema-and-prototypes.md)).

The graph compiles once per backend, inside the renderer process, through the presentation contract ([Runtime](08-runtime-services-and-renderer-contract.md)). The kernel never compiles shaders. The compile cache is keyed by graph hash and backend version. Godot is the first backend, Unity the fallback.

| Material type | Purpose | Notes |
|---|---|---|
| PBR metallic-roughness | The core, the glTF 2.0 shading model | Every import lands here |
| Specular-glossiness | Import path for content authored that way | Converts to the core graph [Hearth design] |
| Unlit | Emissive surfaces, screens, sprites | No lighting input |
| Toon | Stylised shading | A core variant with ramp inputs |
| Sky | Procedural and 360 skies | Drives reflections |
| Sprite | Sliced 2D images | With sprite slicing |
| Fur, volumetric | Later types | Phase 4 [Hearth design] |

Resonite documents PBS Metallic, PBS Specular and XiexeToonMaterial as the choices for imported avatars ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The core library covers the same ground and opens the door Resonite keeps shut.

A material is a holdable item: you aim the held item at a mesh and it applies there [Hearth design]. Resonite ships the same idea as material orbs ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The material tool edits a held or extracted material and converts one type to another in place, keeping texture assignments ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Resonite documents material stacking, rendering materials on top of one another, as a workaround while custom shaders are missing ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The matrix marks it Not carried: layered blending lives in the graph, and one draw call does what stacking did in several [Hearth design].

## Shader graphs

A shader graph is written as data [Hearth design]. Nodes cover math, texture sampling, and the vertex and fragment stages. The graph lives in a `shader` block inside the material Prototype, prints as canonical Kindling text, and round-trips like every other block ([Behaviour](03-behaviour-system.md)). Its content hash identifies it and its schema is versioned like any schema, so an old graph migrates ([Entities](02-entity-schema-and-prototypes.md)).

Safety rules bound what a graph can do [Hearth design]:

| Rule | Limit | Why |
|---|---|---|
| Operation budget per graph | 512 operations at first [target, to be measured] | A runaway graph hangs compile. The lint rejects it at save |
| Flash cap | 3 full-screen flashes per second | Photosensitivity, matched to the WCAG flash limit |
| Texture size limit | 8,192 pixels per side [target, to be measured] | Bounds VRAM and compile time |

Every custom graph must declare a fallback to a core material [Hearth design]. A weak backend, a missing extension or a compile failure draws that fallback, so content never vanishes. An unknown graph goes dormant under the entity model's dormancy rule and crashes nothing ([Entities](02-entity-schema-and-prototypes.md)).

Custom shaders are Phase 3. The Phase 3 spike measures compile time and frame cost on both backends, Godot and Unity, against the core materials as a baseline. The measurements fix the final operation budget [target, to be measured].

```mermaid
flowchart TB
    G["Shader graph as Kindling data"] --> L["Linter checks budget, flash cap and texture limits"]
    L -->|"pass"| H["Content hash and schema version"]
    L -->|"fail"| E["Typed error at save"]
    H --> C["Renderer process compiles per backend"]
    C --> B1["Godot backend"]
    C --> B2["Unity backend"]
    B1 --> K["Compile cache keyed by graph hash and backend version"]
    B2 --> K
    K --> D["Draws through the presentation contract"]
    G --> F["Declared fallback core material"]
    F --> D
```

## Textures and assets

| Texture kind | Format or source | Phase |
|---|---|---|
| 2D colour, normal, masks | KTX2 and Basis Universal, from WebP, PNG, JPEG and HDR imports | MVP |
| Pixel art | Import option that skips block compression | MVP |
| 3D textures and cubemaps | KTX2. A fixer builds cubemaps from six textures | P3 |
| Sprites | A sliced region of a 2D texture, declared as data | P3 |
| Render targets | GPU buffers any texture slot accepts | P3 |
| Video textures | Decoder output feeding display and audio | P2 |
| Desktop capture | A view of the resident's own monitor | P3 |

Source images convert once to KTX2 with block compression applied on import ([Persistence](05-persistence-records-and-assets.md)). The pixel art exception matches the one Resonite documents, colour profiles are sRGB and linear with the shader declaring the preference, and two lines of Resonite's texture guidance become linter rules: 2048 for avatars, dimensions in multiples of four ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Mips generate on import and the renderer streams them by distance [Hearth design]. Atlases and channel packing run as fixers.

Resonite builders load heavy meshes and textures on demand by flipping a component's URL between an asset and null ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]), and their platform plans "cascading asset dependencies" as the official fix ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth designs the dependency graph into the asset pipeline: a Prototype marks parts optional, the runtime fetches on demand by hash, and no builder touches a URL ([Persistence](05-persistence-records-and-assets.md)) [Hearth design]. The desktop capture texture exists only in the private space, the same restriction Resonite places on its equivalent component ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Geometry and scene content

| Content | Hearth answer | Phase |
|---|---|---|
| Static and skinned meshes | Native rendering components through the presentation contract | MVP |
| World text | MSDF atlas text from the asset pipeline, crisp at any distance | MVP, P2 |
| Level of detail groups | A group component with per-distance swaps | MVP, P2 |
| Modular kits with snapping | Snapping as a native interaction, kits as Prototypes | P2 |
| GPU particles, trails, point clouds | Render buffers in the native library | P3 |
| Portals and mirrors | A portal surface with a cost budget and a per-resident opt-in | P3 |
| Slicing | A slicer tool and a slicing component | P3 |
| Gaussian splats | Import and render, then a tool | P4 |

Terrain comes in three forms: objects and kits placed in world, displacement meshes driven by a height texture, and imported meshes. Resonite's world tutorial documents the same three routes ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth adds a native source for the first route: Chisel produces procedural terrain as checked meshes, under the same budgets as any shape ([Chisel](10-modelling-with-chisel.md)) [Hearth design].

Glue joins items or bakes meshes into one, because draw call cost dominates polygon cost on modern GPUs; Resonite's glue tool does the same job ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth's glue carries a bake-into-one-mesh option [Hearth design].

## Light and sky

The light types are directional, point and spot, the kinds the render packet carries ([Runtime](08-runtime-services-and-renderer-contract.md)). Light cost follows the pixels lit, so a short-range or occluded light is cheap, and a shadow-casting point light renders the scene six times; Resonite documents the same cost model ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The linter turns that model into rules and flags each shadow-casting point light, suggesting a spot or directional instead [Hearth design].

Ambient light and baked reflection probes are the default. Resonite documents 128x128 as the baked default, with the main cost in cubemap VRAM, and a real-time probe costs about as much as six cameras ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth allows real-time probes on a timer and warns through the linter on faster settings [Hearth design].

Sky comes in two forms: a procedural sky with an editable sun, and a 360 sky texture. The sky drives world reflections, as Resonite's skybox component does. The light tool has a sun mode: aim where the sun should be and the directional light follows [Hearth design]; Resonite's skybox and SunMover support the same gestures ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Animation

Clips use VRMA, so a clip survives the platform move ([Avatar](07-avatar-and-embodiment.md)). Blend trees and state machines are a Kindling dialect: same ports, same fuel, same typed errors, evaluated by the reactive core [Hearth design]. Resonite lists a state machine context as a future ProtoFlux context ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Tweens are components for short motions, as Resonite's Tween shows ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Spring bones run on the VRMC_springBone model, simulated in the kernel, grabbable and distance-culled first ([Avatar](07-avatar-and-embodiment.md)). Resonite's DynamicBoneChain documents 29 rows of parameters for the same job ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); the VRM extension covers the same ground with a standard schema. Node constraints use VRMC_node_constraint. The evaluation order is kernel law and follows the VRM spec: LookAt, then Expressions, then Constraints, then SpringBone ([Avatar](07-avatar-and-embodiment.md)). Visemes come from the reflex pack, not from an animation clip ([Avatar](07-avatar-and-embodiment.md)).

## Audio beyond voice

The audio graph is kernel data: sources, effects and buses are components in the world tree, evaluated by the reactive core and mixed per listener on each client, so a hundred listeners cost a hundred cheap mixes ([Runtime](08-runtime-services-and-renderer-contract.md)). The audio graph ships these components [Hearth design]; Resonite's audio components document the same ground ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Component | What it does |
|---|---|
| Source | Plays a clip, stream, video track or microphone |
| Effect | Filters in the graph: reverb, EQ, blend wrappers |
| Reverb zone | Area reverb with a per-listener blend weight |
| Bus | Collects sources, with a volume per type: music, voice, effects, environment |
| Listener | Hears the world and can act as a virtual microphone |
| Device selector | Picks devices, with a volume per device |

A one-shot player shares a single playback state, so every client hears the same clip at the same point [Hearth design]; Resonite's clip player behaves the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). For synchronised playback across a session the Keeper drives the clock [Hearth design]: the position replicates on the keeper sync class and stays within one 60 Hz tick [target, to be measured].

A DSP dialect for Kindling lands in Phase 3 [Hearth design]. Resonite lists an audio DSP context as planned ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Spatial audio arrives later through the same interface: Steam Audio ships an embeddable C API and plugs in as another mixer backend ([Runtime](08-runtime-services-and-renderer-contract.md)).

## Media

Video players handle files, URLs and live streams. Decoding runs through FFmpeg bindings behind the asset importer's safety rules: bounded decode time and memory, hostile input treated as hostile ([Runtime](08-runtime-services-and-renderer-contract.md)) [Hearth design]. A video is one component that is both a texture and an audio source [Hearth design]; Resonite's video texture provider uses the same shape ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Subtitles are timed text tracks on the player, rendered as text and readable by agents [Hearth design].

Playback synchronises across a session with the Keeper clock, the rule the audio one-shots follow. Screen sharing between residents rides the video path: one resident's screen becomes a video texture for the others, gated by the screen verb in the world's capability set ([Identity](09-identity-permissions-and-security.md)).

The desktop mirror is a capture texture of your own monitor, and it exists only in the private space; others see your desktop only through the screen share path above [Hearth design].

## Capture and streaming

The camera tool covers photo, video and stream. Finger capture takes a photo with a gesture [Hearth design]; Resonite's photo capture manager provides the same behaviour ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Video recording writes a record. The streaming camera outputs RTMP [Hearth design]. OBS control goes through obs-websocket, the protocol Resonite's camera panel uses ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]), shipped as a sandboxed extension [Hearth design]. Twitch chat arrives through a bridge, with per-host consent and credentials in the vault ([Values](12-values-bridges-and-extensions.md)).

Presentation modes cover exhibits and classrooms. Kiosk mode hides the private space shell and disables visitor teleport; Resonite's kiosk argument does the same. Static and 360 camera modes render non-interactive views, and drone presets move a camera along named paths: biggest group, timelapse, stay behind, stay in front; Resonite documents the same modes ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Consent follows the capability model ([Identity](09-identity-permissions-and-security.md)):

- A camera capability per role decides who may photograph or record whom, because consent needs an enforcement point [Hearth design]. Resonite's per-verb permission components, including camera permissions, work the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).
- A LIVE badge is attached by the kernel the way the agent badge is attached at body.attach, so no avatar edit can strip it [Hearth design]. Resonite shows a LIVE badge while recording ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).
- A recording carries its provenance block plus the list of residents present and their consent state at capture time [Hearth design].
- Photos are records with metadata: time, world, photographer, licence [Hearth design].

## Desktop, devices and modes

Every tool has desktop parity, because a tool is a Prototype with a tool interface and the desktop maps its buttons to keys [Hearth design]. The keyboard and mouse map:

| Input | Action |
|---|---|
| W A S D | Move |
| Mouse | Look |
| Left click | Primary use |
| Right click | Secondary use |
| F | Grab |
| Tab | Context menu |
| Ctrl Z | Undo |
| F5 | Third person view |
| F8 | Toggle VR and desktop |
| Alt Enter | Window and fullscreen |

F5 for third person view, F8 to toggle VR and desktop and Alt Enter for window and fullscreen sit out of the way of the movement and typing keys; every binding is remappable [Hearth design]. Resonite documents the same three ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Windowed and fullscreen run at any resolution, and desktop mode is a peer of VR mode with full creation.

The gamepad lands in Phase 3 as an input source [Hearth design]; Resonite documents preliminary gamepad support ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Device drivers for trackers, hand tracking, eye and face tracking, and haptics vests arrive through the extension tiers: signed native drivers for hardware, sandboxed modules for the rest ([Values](12-values-bridges-and-extensions.md)). Downstream code sees one thing only, the kernel pose set of head, hands, eyes and tracker points ([Avatar](07-avatar-and-embodiment.md)). A new headset is a driver, never a change to the renderer contract or the avatar system.

## Performance rules the linter enforces

The linter turns common optimization rules into checks with costs attached; Resonite documents the same rules as prose a builder applies by hand ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Rule | Cost it avoids | What the linter does |
|---|---|---|
| More than about 1,000 draw calls in view | Per-draw CPU cost dominates | Warns and offers the bake fixer |
| Any nonzero blendshape recomputes the whole mesh | Whole-mesh recompute per frame regardless of shape count | Flags meshes where unaffected parts are unseparated and non-driven shapes are unbaked |
| Collider ranking: sphere and box first, mesh colliders last | Raycast and collision cost, worst with mesh colliders | Warns when a convex hull can replace a mesh collider |
| Light cost follows pixels lit | Fragment cost scales with lit area | Reports long-range lights as costly |
| Shadow-casting point lights | Six extra scene renders per light | Flags each one, suggests spot or directional |
| Mirrors and portals cost two extra passes, one per eye | Whole extra render passes | Requires a cost budget, a per-resident opt-in and resolution options |
| Real-time probes cost about six cameras | Probe refresh cost | Requires a timer setting, warns on faster rates |
| Transparent materials cost more than opaque | Forward-pass sorting and overdraw | Counts transparent draws in the report |
| Static copies instance for free | Memory and draw cost | Suggests instancing and baking procedural assets |
| Frustum culling covers rendering only | CPU work for logic and physics outside the view | Requires culling zones for logic and physics in large worlds |
| Idle logic costs nothing | Per-tick evaluation | Reports evaluations per tick, and an idle Ember shows zero |

The last rule is Hearth's own: signals evaluate once per change, so an idle graph costs zero ([Behaviour](03-behaviour-system.md)). The linter serves the charter budget of 20 avatars at 90 Hz with frame p99 under 11 ms ([charter](../02-vision/03-the-ten-x-charter.md)).

The profile overlay carries the numbers [Hearth design]: frame time against that budget, per-system timings for physics, audio, evaluation and rendering, a value graph recorder, and a scene hierarchy feed. Resonite scatters the same instruments across debug facets and mods ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); Hearth ships them in the client [Hearth design].

Slot count is not a metric in Hearth. Frooxius put it plainly: "slot count isn't really good performance metric. It can be very misleading... kinda like measuring performance of a car by how many screws it has." ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Budgets count entities, evaluations and draw calls, and zones with data level of detail carry scale ([Replication](04-replication-and-sessions.md)).

## Fixers

A fixer is a batch operation with a preview and a single undo step [Hearth design]. Resonite's six wizards handle the same jobs ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Fixer | What it does |
|---|---|
| Bake meshes | Merges static groups and enables instancing |
| Separate blendshape parts | Splits mesh parts unaffected by driven shapes |
| Build atlases | Combines small textures into one atlas and rewires UVs |
| Pack and unpack channels | Moves masks into fewer textures and back |
| Replace light sources | Swaps light types and settings across a world |
| Replace text styles | Swaps fonts, sizes and colours across a world |
| Create cubemap | Builds a cubemap from six textures |

Fixers run in Studio, from the linter's apply-fix action, and as Threshold tools for Forge and agents [Hearth design]. Every fixer lands in a draft layer with a diff before promotion, so a batch change is reviewable ([Entities](02-entity-schema-and-prototypes.md)).

## What agents see

Agents drive the content surface through Threshold ([Threshold](../04-ai/03-threshold-agent-protocol.md)):

- `tool.*` calls drive the camera, light, brush and material tools exactly as a hand does [Hearth design]. A tool is a Prototype with typed actions, and the call path is the same validation path a hand gesture takes. Resonite's ToolSimulator drives tools programmatically; Threshold makes that the protocol ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).
- Lint results arrive with costs attached: draw calls, evaluations, milliseconds, so an agent reasons about a trade-off instead of guessing [Hearth design].
- Fixers appear as tools, with the preview diff in the result [Hearth design].
- `media.*` calls control playback: play, pause, seek and volume on any source the agent's scopes allow [Hearth design].

The two groups extend the Threshold tool table [Hearth design]. Scopes follow the world:group:name grammar: `act.tool` covers driving a tool in hand, and `interact.media` covers playback control [Hearth design].

## Phases

| Phase | Lands in this document |
|---|---|
| MVP | Core rendering components: static and skinned meshes, world text, cameras, lights, sky, LOD groups. The audio graph and its core components. Asset import with the KTX2 texture path. Spring bones |
| Phase 2 | Materials and the material tool. World template content: kits, spawn sets, glue with bake. Animation: VRMA clips, blend trees, state machines, tweens. Video players. Performance rules and the profile overlay. Light and measure tools |
| Phase 3 | Shader graphs. Portals and probes. Particles, trails and point clouds. Slicer and brushes. Camera and streaming. Desktop mirror and capture textures. Kiosk and camera modes. Fixers. The DSP dialect. Gamepad |
| Phase 4 | Gaussian splats. Volumetric fog. 360 projection materials |

Each row matches the parity matrix rows that send the feature here; details the matrix does not name ride the owning row's phase [Hearth design].

Class follows the [parity matrix](../07-appendix/05-resonite-feature-parity.md). Core rendering components, materials, the performance rules and the profile overlay, the tools in the hand and the three default world templates are core rows and hold the gates. Animation and video players are tail, and everything from Phase 3 on is tail: it is scheduled, and it may slip a phase without holding a gate.

## Where to read next

- [Runtime services and the renderer contract](08-runtime-services-and-renderer-contract.md) - the edges this surface sits on.
- [Avatar and embodiment](07-avatar-and-embodiment.md) - rig, spring bones, pose set.
- [Persistence, records and assets](05-persistence-records-and-assets.md) - asset pipeline and dependency graph.
- [Behaviour system](03-behaviour-system.md) - Kindling, dialects and the reactive core.
- [Native modelling: Chisel](10-modelling-with-chisel.md) - procedural geometry and its budgets.
- [Identity, permissions and security](09-identity-permissions-and-security.md) - capabilities and consent.
- [Values, bridges and extensions](12-values-bridges-and-extensions.md) - extension tiers and the Twitch bridge.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) - the tool groups agents use.
- [Feature completeness against Resonite](../07-appendix/05-resonite-feature-parity.md) - the matrix this document answers.
- [Research report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md) - every Resonite row cited above.
- [Vision and principles](../02-vision/01-vision-and-principles.md) - the principles behind the linter.
