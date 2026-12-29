---
title: "Avatar and embodiment"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Avatar and embodiment

This document defines what a body is in Hearth: the rig standard avatars share, how human input drives one, how expression data flows, what the reflex pack adds without a model, and how an agent gets a living body through body.attach. You also get the comfort rules, the performance budget and the ownership model that decides who may drive which parameters.

## The body is a Prototype

An avatar is a Prototype with a rig. Its body holds rig entities, its parameters are the exposed expression settings, its events are gestures and states, and its affordances declare what others may do with it. Wearing an avatar is instancing it into your resident root, with your pose streams as the input. Neos structured its users the same way, each with a slot hierarchy holding the avatar, head, hands and locomotion modules ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). An agent's persona, its charter reference and memory scopes, stays a separate Prototype, so one agent can hold several bodies.

## The rig standard: VRM 1.0

Hearth bases its avatar rig on VRM 1.0 ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]). VRM is an open avatar layer over glTF 2.0, which fits the glTF-first asset pipeline. The required parts are Humanoid and Meta. The optional parts are FirstPerson, Expressions and LookAt, plus the companion extensions VRMC_springBone for physics hair and cloth and VRMC_node_constraint for bone constraints. The spec defines an evaluation order, and Hearth adopts it as kernel law: LookAt, then Expressions, then Constraints, then SpringBone ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]).

Animation interchange uses VRMA, the VRMC_vrm_animation format for cross-platform humanoid animation against the normalised skeleton ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]). This matters because VRChat does not use VRM at all and keeps its animation inside Unity ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]), so community animation tends to live in formats that die with their platform. A VRMA clip survives the move.

**Import and retargeting.** VRM imports directly: the glTF extension reader maps the model to Hearth entities and components. Non-VRM rigs, typically FBX files with mixed bone naming, go through the import wizard, which guesses the humanoid mapping against the standard bone set and shows the result on a mannequin before you commit [Hearth design].

## Input abstraction

The kernel defines a device-agnostic pose set: head pose, hand poses with finger curls, eye gaze, and hip, chest, knee and foot tracker points. Devices feed it as stream samples at declared rates, and everything downstream consumes the pose set, never raw hardware. Locomotion modules implement walking, flying and teleport on top of it. Comfort settings travel with the resident: turn style, vignette, height offset.

| Tier | Inputs | Notes |
|---|---|---|
| Base | Headset and controllers | Any OpenXR PC VR headset. The Resonite list of Rift, Quest over Link, Vive, Index and WMR is the honest floor ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]) |
| Hands | Tracked hand joints | OpenXR hand tracking where the headset provides it [Inferred] |
| Eyes | Eye gaze | Headsets with eye cameras. Gaze becomes a first-class signal below |
| Full body | Hip, knee and foot trackers | SlimeVR sets and a Quest used as trackers are the common community routes [Inferred] |

The platform family treats wide input as normal: the studied Neos install shipped bindings for SteamVR, Oculus, Bhaptics vests and even an EMOTIVE EPOC EEG headset ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]). Hearth supports the tiers above at first release and keeps the pose set open for the rest.

## Expression parameters

Expression parameters are named and typed values on the avatar Prototype, with standard mappings so content interoperates. The face targets are the ARKit 52 blendshape set, the de-facto face rig across platforms ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Secondary]; the ARKit-52 shape list is also what Audio2Face-3D streams, [report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]). The mouth targets are the 15-variant viseme set VRChat documents, the lingua franca for VR avatars ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]). Beyond the face, a declared emotion parameter carries named expressions with intensity: smile, frown, surprise, focus, the same vocabulary the Body Interface drives.

Gaze is a first-class signal. Your gaze target replicates on the stream channel like your hands, so other residents and agents can perceive where you look. Attention becomes social data: an agent can tell who the group is watching, and a speaker knows the room is with them. Gaze perception follows the scene consent rules like any other perception ([Perception and action](../04-ai/04-perception-and-action.md)).

## The reflex pack

The Body Interface is the abstract contract an agent drives: pose targets, gaze, expressions, speech, gestures, locomotion and proxemics ([Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md)). The reflex pack sits under it in the kernel and runs at frame rate with no model. It turns commands plus incoming speech into motion that reads as alive, and it adds what no agent thinks to ask for.

| Reflex | What it does | Key parameters | Why kernel-side, no model |
|---|---|---|---|
| Lip-sync | Drives mouth visemes from a TTS viseme timeline or audio amplitude | viseme set, smoothing, gain | Survives packet loss at frame rate. TTS timing data is cheap and everywhere ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md)) |
| Gaze smoothing and saccades | Blends gaze toward targets and adds micro-saccades | saccade interval, dwell time, smoothing constant | Natural gaze is continuous. A model call per glance is absurd |
| Blinking | Blinks at human rates, faster while speaking | base rate, speech rate bump, double-blink chance | Sub-cognitive reflex, cheaper than any policy |
| Breathing | Chest and shoulder motion, faster under locomotion | rate, depth, exertion link | Zero idle cost. Silence should never look dead |
| Posture shifts | Weight shifts and idle repositioning | interval range, amplitude | Small continuous motion defeats the statue effect |
| Back-channel nods | Nods and tilts while someone else speaks | intensity, gating on other speakers | Timing beats thought here. The reactive tier can trigger it too |
| Personal space | Keeps the body outside other residents' preferred radius | default radius, per-resident overrides | Comfort is deterministic geometry, and it must hold even for a misbehaving agent |
| Foot locking | Plants feet during turns and idle | lock angle, slide threshold | Prevents skating. Pure math on the pose set |

Three reasons fix this in the kernel. Latency: the reflex tier runs at 60 to 90 Hz with no round trip ([AI architecture overview](../04-ai/01-ai-architecture-overview.md)). Cost: idle residents make zero model calls, and reflexes keep the body alive at zero cost ([charter](../02-vision/03-the-ten-x-charter.md), commitment 12). Trust: reflexes run identically on every client regardless of what drives the body, so the living part of an agent's presence is platform behaviour, and the badge above it stays honest.

Premium paths exist above this floor. Audio2Face-3D, open-sourced in September 2025, streams 30 fps ARKit-52 plus tongue blendshapes from audio, and avatars that declare support can take it ([report 06](../07-appendix/research-reports/06-ai-residents-state-of-the-art.md), [Verified]). The reflex pack remains the baseline every body gets.

## Proxemics and comfort

Bodies collide softly with other residents. You cannot clip through a person, and the personal space reflex steers standing positions before contact happens. The default personal radius is 0.75 m, tunable per world and per resident [Hearth design]. Comfort settings ship per resident and default to the safe side: snap turn on, vignette on, no forced locomotion by other residents or agents, and hand-attached panels stabilise so text never swims across your view.

## Human and agent bodies

Same rig, same expression parameters, same reflex pack. A humanoid agent and a humanoid human wear bodies built from identical parts, which is what makes social perception work: gaze, expressions and lip-sync mean the same thing on both. The differences are who drives and what discloses. Every agent body carries the badge, attached by the kernel at body.attach time rather than by avatar content, so no Prototype edit can strip it. The first-contact spoken notice rides with it ([Independent AI residents](../04-ai/02-independent-ai-residents.md)).

## Performance

The charter commits to 20 avatars at 90 Hz on the reference PC with frame p99 under 11 ms ([charter](../02-vision/03-the-ten-x-charter.md)). The per-avatar budget that makes this tractable [Inferred, to be fixed by the Phase 0 benchmark]:

- Near avatars, full rig: under 0.5 ms CPU per avatar per tick, all reflexes running.
- Mid distance: spring bone simulation and blendshape evaluation stop first. Expressions and pose streams continue.
- Far: animation culling drops the rig to an impostor with pose-driven head and hand transforms.
- Beyond the relevance set, once zone streaming lands: a summary only.

Spring bones are the classic VR budget sink, and they cull by distance before anything else does. Voice and pose streams throttle with distance through the stream channel's declared rates ([Replication and sessions](04-replication-and-sessions.md)).

## Ownership of a body

Sync classes decide who writes ([Behaviour system](03-behaviour-system.md)). Your pose streams and expression writes are owner-writes on the stream and owner channels. Parameters an avatar exposes publicly can be driven by the world within the policy the avatar declares: a game may drive a colour parameter, and never your gaze. Leases govern the exceptions. Handing someone your reins is a lease transfer the chronicle records ([Replication and sessions](04-replication-and-sessions.md)).

An agent gets a body through body.attach(avatarPrototype) during Threshold's join sequence ([Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md)). The kernel instancies the Prototype, attaches the badge, starts the reflex pack from the first frame, and grants body calls according to the agent's act.body scope. From that moment the agent is as embodied as anyone else in the room. It breathes, it blinks, it stays out of your space, and it waits for its first model call to say something.

## Where to read next

- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) - the Body Interface calls and body.attach.
- [Voice and AI avatars](../04-ai/06-voice-and-ai-avatars.md) - the speech path that feeds lip-sync.
- [Replication and sessions](04-replication-and-sessions.md) - stream channels, leases and handover under the body.
- [AI architecture overview](../04-ai/01-ai-architecture-overview.md) - the four latency tiers the reflex pack serves.
