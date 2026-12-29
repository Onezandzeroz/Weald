---
title: "Primary-source extracts: Resonite wiki, policies, and ProtoFlux repository"
description: "Condensed notes taken directly from primary pages on 2026-12-29: engine page, data model flow, architecture overview, performance updates, ProtoFlux, impulses, open source, permissions, AI content tagging, AI policy"
type: research-report
status: condensed
research_date: 2026-12-29
source_licence: "Resonite Wiki content is CC BY-SA 4.0, copyright Yellow Dog Man Studios s.r.o. Policies at policies.resonite.com are copyright Yellow Dog Man Studios s.r.o."
---

These notes condense pages fetched on 2026-12-29. Wording is close to the source where it matters. Quote marks indicate source text. Everything else is a faithful paraphrase.

## FrooxEngine (wiki.resonite.com/FrooxEngine)

**Process architecture after the split.** Two processes cooperate.

- `Renderite.Host.exe`: FrooxEngine on .NET 11. It handles "all game logic: worlds, components, ProtoFlux, physics, audio, networking, cloud, saving."
- `Renderite.Renderer.exe`: Unity with the Renderite Unity renderer. It "draws what FrooxEngine tells it to" and sends controller, VR, keyboard and mouse input back "at the start of each frame."

FrooxEngine starts the renderer itself and talks to it "through shared memory queues from the Renderite libraries." "The renderer knows nothing about worlds or components." The headless server "skips the renderer entirely."

**Before the split.** "Until the Splittening, FrooxEngine ran inside Unity itself, on Unity's older Mono runtime." A scene script started the engine and "a set of connector classes copied every change from FrooxEngine's scene into Unity objects." A Unity crash took the engine down with it, and Mono made the engine slower.

**Update loop.** Worlds update one after another on a single update thread. Each update runs this fixed stage list:

1. RefreshBegin
2. UpdatingStreams
3. PhysicsSync, PhysicsMoved, PhysicsUpdate
4. RunningStartups (new components run startup code)
5. WorldEvents, RunningEvents
6. RenderReadbacks
7. Input
8. Coroutines
9. Updates (per-frame component updates)
10. ProtoFluxRebuild, ProtoFluxEvents, ProtoFluxUpdates, ProtoFluxContinuousChanges, ProtoFluxDiscreteChangesPre
11. Changes (components react to changed values)
12. Destructions
13. ProtoFluxDiscreteChangesPost
14. PhysicsSchleduleRefine
15. MovedSlots
16. UserPose
17. AudioSystem
18. ParticleSystems (PhotonDust)
19. MaterialUpdate
20. RenderUpdate (changes sent to the renderer)
21. ValidatingPermissions
22. Finished

Slow work (file import, image decode, world saving) runs on background threads. If an update overruns, "the renderer keeps drawing the last state it has."

**Synchronization.** "The host holds the authoritative copy of the world." Local changes apply immediately and are sent "in a delta batch"; the host forwards and confirms. For simultaneous edits, "the host decides which change wins using version numbers." Fast data (body tracking, voice) uses streams, "which are not confirmed and may skip values." Control messages handle joining, authentication and asset transfers. Transports: LNL, Steam networking, or QUIC, with relays through network nodes.

**Libraries.** Elements.Core (float3, colorX, MathX), Elements.Assets (MeshX, AnimX, 3DTEX), Elements.Data and Elements.Quantity, FrooxEngine.Store, ProtoFlux.Core and ProtoFlux nodes, PhotonDust, SkyFrost.Base (cloud API), Renderite.Shared (renderer messages and shared memory), ResoniteLink, BepuPhysics2, AssimpNet, LiteNetLib, LiteDB.

**Identity.** Every world element has "a 64-bit number that is the same for every user" (RefID) for cross-network references.

## Data model flow (wiki.resonite.com/Tutorial:Data_Model_Flow)

**The model.** "The world is the data, and changes propagate automatically across all users." A world is "a tree of Slots. Each Slot holds a list of Components. Each Component has typed Members (fields)." The page calls this "the entire architecture."

- World: one root slot tree, plus users and settings.
- Slot: position, rotation, scale, active flag, child slots, components.
- Component: typed members specific to its purpose.
- Member: a single typed value.

**Workers and sync elements.** A Worker is the "base class for anything that lives in the data model. Has a unique persistent ID." Slots, Components and Users are all Workers. A Sync Element is "the atomic unit of synchronization." Users are Workers too: each has a slot hierarchy under the world root marked by a UserRoot, holding "the user's avatar, head, hands, controllers, locomotion modules, audio streams, and a User dynamic variable space."

**Change propagation.**

1. "The local value updates immediately"
2. "A change event fires locally (drivers, ProtoFlux nodes react)"
3. "The change is queued for network replication"
4. "Remote clients receive and apply the change"
5. "Remote change events fire on those clients"

**Value versus reference types.** The page calls this "the most important distinction in Resonite's type system."

| Value types (structs) | Reference types (classes) |
|---|---|
| bool, int, long, float, double | Slot, User, Grabber |
| float2, float3, float4, floatQ | IButton, IGrabbable |
| colorX, enums, string, Uri | IAssetProvider<T> |

Gotcha: string and Uri are value types in FrooxEngine but object types in ProtoFlux. "Don't look for ValueWrite<string> in ProtoFlux, it doesn't exist."

**Data containers.** ValueField<T>, ReferenceField<T>, DynamicVariableSpace (a namespace scope), DynamicValueVariable<T> ("the workhorse of Resonite data binding"), DynamicReferenceVariable<T>, CloudValueVariable<T>, ActiveUserCloudValueVariable<T>.

**Drivers.** "Components that continuously drive (overwrite) a target field's value. The target shows a purple indicator when driven." ValueDriver<T>, ValueMultiDriver<T>, ValueCopy<T>. Naming trap: ValueDriver.ValueSource is a member field on the driver, while ValueSource<T> is a separate ProtoFlux node. "Same name, completely different things."

**ProtoFlux bridges.** GlobalReference<T> (a reference from ProtoFlux to a component field, "must be manually created when using the API"), GlobalValue<T>, ValueSource<T>, ObjectValueSource<T>, ValueWrite<T>, ObjectWrite<T>, StoredValue<T>, StoredObject<T>. The node member for a write is called Variable, "not 'Target'!"

**Interfaces.** IField<T> ("any typed field on any component"), IValue<T> ("a readable typed value"), IGlobalValueProxy<T>, IButton, IGrabbable, IAssetProvider<T>. Generics use assembly-qualified names such as `GlobalReference<[FrooxEngine]FrooxEngine.IValue<float>>`.

**Links versus drives.**

| Link (cyan) | Drive (purple) |
|---|---|
| Value synced to all users | Computed locally on each client |
| Saved with the world | Not saved, recomputed on load |
| Written by the writing client | Every client independently |
| Set by ValueCopy, ReferenceCopy | Set by ValueDriver, ValueMultiDriver, ProtoFlux drives |

Rule of thumb: "Use links when one client should compute and broadcast the result. Use drives when every client should compute independently."

**The wiring hurdle.** "The #1 conceptual hurdle: References point to fields (members), not components or slots. You're wiring field-to-field, not component-to-component." Every field has a unique internal ID. The small circles in the inspector are reference handles for drag and drop.

## Architecture overview (wiki.resonite.com/Architecture_Overview)

Resonite provides "real-time networking, persistence and interoperability as a solid guarantee without any extra work involved." Its foundations are programming primitives (variables, references, arrays, dictionaries, trees) that are "automatically replicated over network or persisted."

- A world is the hosting unit; each world runs as a session.
- The real-time protocol is a "highly efficient binary protocol" that saves processing, memory and bandwidth "at the cost of compatibility: it assumes that both clients have the same version of the code." Sessions on different versions are listed as incompatible.
- The user who starts a session becomes the host.
- A NAT punch-through server lets clients connect "even without a public IP and without opening ports"; a packet relay server is the fallback.
- Many users can start sessions from the same saved world. Users with write rights can save the instance over the persisted copy.
- Persistence uses a different binary mode from real-time sync, designed "for both forwards and backwards compatibility across Resonite versions." Older content is updated on load.
- Record metadata uses "compressed bson" (resrec).
- Access: by default the API server "will refuse to send any information about the record unless the user is signed in" and owns it.
- Assets come from http(s)/ftp URLs or `resdb://`. New imports get a `local://` URL, "transferred completely within the session itself." Saving to the cloud rewrites URLs to `resdb://`. The same texture in several worlds "only counts once against user's cloud quota."

## The performance updates (wiki.resonite.com/The_Performance_Updates)

Goal: separate FrooxEngine from Unity so it can run on .NET 9+, which "allows for easier switching to an alternate renderer in the future." Staged moves: PhotonDust (particles), Awwdio (audio), then process-based architecture over a "shared memory file." Unity keeps some input; its main role becomes rendering. The page does not use the term "Splittening" and carries no benchmarks.

## ProtoFlux (wiki.resonite.com/ProtoFlux)

"A node based scripting language that can be manipulated in 3D space using the ProtoFlux Tool." Marketing calls it "the most powerful visual programming language that our experienced team has designed to date."

- Grabbing a field offers three options: **Source** (read or write the field), **Drive** (continuously write locally), **Reference** (a value reference for nodes such as Tween Value).
- Packing: packed ProtoFlux "will still function like normal, but will no longer show its visuals and will apply some optimizations."
- Variable kinds: Data Model Store ("automatically synced to all users upon being written to"; "it can impact performance if overused"), Store (not synced, "could lead to desync"), Local (per execution).
- Development codename: "Spaghett". Renamed 17 April 2023.
- Core VM is open source (MIT). Most nodes are not.

## Impulses (wiki.resonite.com/Impulses)

Impulses "push a task execution along the impulse chain." Action nodes need an impulse on a Call input and continue through the Next output. Impulses are a "local runtime by default," but actions that touch the data model sync across users. Each impulse carries an ExecutionContext with locals; context "is lost across a disconnect to a different node group." Non-async chains "run entirely in one engine update, halting the engine until done," and only the net difference is synced. Async chains are coroutines. "Start Async Task" creates a branched context; afterward "neither context is able to affect the other."

## Open source (wiki.resonite.com/Open_Source)

MIT-licensed: Renderite ("core libraries that FrooxEngine uses to talk to a separate renderer process over interprocess communication"), Renderite.Unity.Renderer, ProtoFlux core VM, Renderite.Candidates ("collaboration space for choosing the next official renderer"), Resonite.UnitySDK, ResoniteLink, Babbelite, Elements.Core, Elements.Data, Elements.Quantity. "Most of FrooxEngine itself is not open source yet."

## Open sourcing Resonite (wiki.resonite.com/Open_Sourcing_Resonite)

"We do plan in the future to open source as much of Resonite that we can." Blockers: code review, design review, communication, forks. "Without all of these items cleared and established, open sourcing would slow down development rather than speeding it up." Legal is "not the primary reason." "Open sourcing Resonite does not require open sourcing Unity."

## Permission system (wiki.resonite.com/Permission_system)

| Role | Capabilities |
|---|---|
| Admin | Full administrative capabilities of the world and its users |
| Builder | Full editing permissions of the world |
| Moderator | Kick, silence, respawn, change users' roles |
| Guest | Interact with the world and spawn items |
| Spectator | Use an avatar, move around, chat |

Moderation actions: jump, respawn, silence, kick, ban. Default roles depend on join category: anonymous, registered, host's contacts, host. As of March 2026 there is no official ProtoFlux way to check a player's permissions.

## AI_GeneratedContent component (wiki.resonite.com/Component:AI_GeneratedContent)

Flags items or worlds made with generative AI. On save it applies tags with an `@` prefix so users can filter. "Misuse or non-use of this component may result in the world getting a generic AI tag from the moderation team."

Fields: Source (128 chars), TagScope (Global or ChildHierarchy), UsageDetails list. Each UsageDetail has ToolName, Description, Translation, LiveInteraction ("content communicates with an AI system live, such as a chatbot"), and per-type usage (Text, Image, Audio, Video, Model, Scene, Code) with a HighestUsageLevel of None, Concepts, Modifications or Generation.

Tags produced: `ai_generated_content`, `ai_source:name`, `ai_description:text`, `ai_translation`, `ai_live_interaction`, `ai_concept_type` / `ai_modified_type` / `ai_generated_type`, `ai_hierarchy_percent:number`. A companion Human Made Content component exists.

## Generative AI policy (policies.resonite.com/GenerativeAI.html)

- "User data will never be used to train generative AI models in an official capacity or sold to 3rd parties to train on."
- "If training is not already allowed by the content's license, an explicit and direct consent of the owner is required."
- "Training models using Resonite-specific data such as metrics, API responses and such is prohibited."
- "We are not going to be implementing any content generative AI features officially; we won't stop others from doing so."
- "We only require honest disclosure through tagging to allow effective filtering for other users."
- Exceptions for significant public good: Whisper captions and translation, both self-hostable and never paid-only.
- Local ML dependencies disclosed: RNNoise, OVRLipSync, OpenLipSync, Opus.

## ProtoFlux repository (github.com/Yellow-Dog-Man/ProtoFlux)

"a library providing core system for a visual scripting language called ProtoFlux." It is not the source for most nodes, not the FrooxEngine runtime (`FrooxEngineExecutionRuntime`), and not the binding generator. Open to "large contributions adding support for some form of JIT compilation" with a design doc first. "We will NOT accept any optimization PR's without some data showing that they are faster." MIT.

## Guide for Neos VR users (wiki.resonite.com/Guide_for_NeosVR_users)

"LogiX is gone." The Dash, home screen and settings were redone. "No cryptocurrency. Ever." After the performance updates, "FrooxEngine is now free from Unity's Runtime." A Unity SDK converts Unity assets into Resonite-native data.
