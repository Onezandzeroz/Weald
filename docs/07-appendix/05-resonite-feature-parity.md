---
title: "Feature completeness against Resonite"
volume: appendix
status: draft
version: "0.1"
updated: 2026-12-29
---

# Feature completeness against Resonite

You asked for two things. Hearth must be fully feature complete, and whenever a question arises about which features Hearth needs, the answer is to be found by comparison with the Resonite wiki's "Creation & technical" list (https://wiki.resonite.com/Main_Page#Creation_&_technical). This matrix is how the plan keeps that promise. It takes every feature the wiki documents and gives it a Hearth answer, a status and the phase in which it lands.

The evidence sits in the [feature inventory](research-reports/10-resonite-feature-inventory.md), research report 10, which holds about 1,600 rows read from roughly 85 wiki pages and 117 component pages on 2026-12-29. This matrix groups those rows into 107 features so that one table answers "does Hearth have X".

## How to read it

**Status** says how the feature entered the plan.

| Status | Meaning |
|---|---|
| Covered | The plan already designed it before this round |
| Extended | The plan had the idea. This round brings it up to Resonite's level |
| Added | New in this round |
| Different | Hearth answers with a deliberately different design, and says why |
| Not carried | Excluded on purpose, with the reason |

**Phase** says when it lands, using the [roadmap](../05-product/02-roadmap-and-staffing.md): MVP, or Phase 1 to 4. "None" means never.

**Class** says whether a row holds a gate. **Core** rows are the rows the [MVP](../05-product/01-mvp-definition.md) names, the rows a charter commitment or an engine promise needs, and the rows the four MVP journeys pass through. They ship first, and a gate does not close until the core rows due in its phase have landed. **Tail** rows are everything else: they may slip a phase, or move to Phase 4, and they never hold a gate. When part of a row holds a gate, its answer says which part. 54 rows are core, 51 are tail and 2 are never carried.

**Where** uses short labels. [Values](../03-architecture/12-values-bridges-and-extensions.md) is the document on values, bridges and extensions. [Media](../03-architecture/13-materials-media-and-capture.md) is the document on materials, media and capture. [Experience](../05-product/05-resident-experience-and-platform-services.md) is the document on the resident experience and platform services. The other labels name existing documents: [Entities](../03-architecture/02-entity-schema-and-prototypes.md), [Behaviour](../03-architecture/03-behaviour-system.md), [Replication](../03-architecture/04-replication-and-sessions.md), [Persistence](../03-architecture/05-persistence-records-and-assets.md), [UI](../03-architecture/06-ui-framework.md), [Avatar](../03-architecture/07-avatar-and-embodiment.md), [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md), [Identity](../03-architecture/09-identity-permissions-and-security.md), [Chisel](../03-architecture/10-modelling-with-chisel.md), [Murmur](../03-architecture/11-speech-input-with-murmur.md), [Threshold](../04-ai/03-threshold-agent-protocol.md), [Forge](../04-ai/07-forge-worldbuilding-copilot.md), [Residents](../04-ai/02-independent-ai-residents.md), [Safety](../04-ai/09-safety-governance-and-law.md), [Economics](../04-ai/08-inference-gateway-and-economics.md).

## What the comparison found

The plan was deep where you had asked it to be: kernel, behaviour, replication, agents, Chisel and Murmur. It was thin or silent on the everyday surface that Resonite documents. This round closes that gap with three new documents and a set of spine changes.

| Outcome | Count |
|---|---|
| Covered before this round | 25 |
| Extended in this round | 15 |
| Added in this round | 48 |
| Different by design | 18 |
| Not carried | 1 |

Class is a separate question. Of the 63 rows added or extended in this round, 38 are tail: they are scheduled, and they may slip without holding a gate. The other 25 are core because the MVP names them or a journey in a headset needs them.

The twelve largest additions, each designed the Hearth way rather than copied:

1. **Context values** replace Resonite's dynamic variables: typed, resolved by the reactive core, a typed error when missing, no binding races.
2. **Resident variables** replace Resonite's cloud variables: the data belongs to the resident, every read is logged, and values sync across sessions within two seconds.
3. **Bridges** replace Resonite's three unauthenticated doors to other software: HTTP, WebSocket, OSC and MIDI, with one owner, one reason, credentials in a vault and JSON as a first-class type.
4. **Extensions** replace Resonite's raw plugin DLLs: sandboxed modules and signed drivers that can never lock a session to matching versions.
5. **The Kindling standard library** covers the ground of Resonite's 34 ProtoFlux node categories, module by module.
6. **The native component library** covers Resonite's 34 component categories, family by family.
7. **Materials from day one and shader graphs in Phase 3**, where Resonite has no custom shaders and plans node shaders only after it replaces its renderer.
8. **A private space, home screen, widgets and context menu** replace Resonite's userspace, dash, facets and radial menu.
9. **Doors** replace Resonite's world orbs and world links: a held orb, a surface you touch, a volume you walk into.
10. **The tool set in hand**: a Prototype for each of Resonite's 24 documented tools and the rest of its 30 tool components, each one an agent can drive through Threshold.
11. **Homes, groups, shared storage, contacts, badges, plans and a public API**: the platform services a resident touches every day.
12. **Organisations** replace Resonite's Universes: managed private instances on the open kernel, with single sign-on, branding, pinned versions and on-premise hosting.

## Creation & technical: General

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| Tips and tricks (workflow shortcuts) | The node browser and quick-create gestures. Most shortcuts become unnecessary because Kindling is text | Extended | [Behaviour](../03-architecture/03-behaviour-system.md) | P2 | tail |
| Things to avoid (39 unsupported practices) | Each becomes a supported path or a linter error. Typed relations replace ref hacking. Context values replace name lookups. Schema IDs replace underscore fields. The reactive core replaces ordering by component order | Different | [Entities](../03-architecture/02-entity-schema-and-prototypes.md), [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Optimization guidelines (48 rules) | Linter rules with costs attached: draw calls, blendshape separation, collider ranking, light and mirror cost, culling, instancing. A profile overlay shows the numbers | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P2 | core |
| Slot count (a misleading metric) | Not a metric in Hearth. Budgets count entities, evaluations and draw calls. Zones and data level of detail carry scale | Different | [Replication](../03-architecture/04-replication-and-sessions.md) | MVP, P3 | core |
| Dynamic texture and mesh loading | Assets load on demand through a declared dependency graph. A Prototype marks parts optional. No URL swapping by hand | Added | [Persistence](../03-architecture/05-persistence-records-and-assets.md) | P3 | tail |
| Networking information (transports, relays, NAT) | LiteNetLib with punch-through and relays, QUIC for agents. The relay list is public and the user may pick one. UPnP and a NAT diagnostic ship | Extended | [Replication](../03-architecture/04-replication-and-sessions.md) | MVP, P3 | core |
| Infrastructure (cloud, relay network, variant workers) | Official cloud plus self-hosting. Community relay nodes. Asset variant workers are open | Covered | [Replication](../03-architecture/04-replication-and-sessions.md), [Persistence](../03-architecture/05-persistence-records-and-assets.md) | MVP | core |

## Creation & technical: Avatars, materials and textures

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| Humanoid rig requirements for IK (21 rules) | VRM 1.0 humanoid is the standard. A mapping wizard handles other rigs with the same heuristics: name alternatives, a no-IK tag, finger detection, forward-axis check. Digitigrade legs through constraints | Extended | [Avatar](../03-architecture/07-avatar-and-embodiment.md) | MVP, P3 | core |
| Avatar Creator (align head and hands, anchors, grab volumes, volume meter, face tracking) | An avatar setup wizard in the client with the same steps | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | tail |
| Full Body Calibrator and fit tuning | Tracker calibration in the client | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Gestures (expressions from keys, controllers, body pose) | Expression parameters are data. Any input drives them through Kindling. A gesture library Prototype ships | Extended | [Avatar](../03-architecture/07-avatar-and-embodiment.md) | P2 | tail |
| DynamicBoneChain (29 parameters, grab, colliders) | Spring bone chains on the VRMC_springBone model, simulated in the kernel, grabbable, distance-culled first | Covered | [Avatar](../03-architecture/07-avatar-and-embodiment.md) | MVP | core |
| Materials (PBS metallic and specular, toon, orbs, conversion) | glTF 2.0 PBR core plus a toon variant. A material is a Prototype. Holdable material items. Convert in place | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P2 | core |
| Custom shaders (unsupported, planned) | A shader graph as data, compiled per renderer backend, never JIT-compiled in the kernel. A safety budget rejects flashing and runaway shaders | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P3 | tail |
| Material stacking (workaround) | Not carried. Layer blending is a property of the material graph | Not carried | [Media](../03-architecture/13-materials-media-and-capture.md) | None | none |
| Textures (2D, 3D, cubemaps, sprites, render targets) | KTX2 and Basis Universal, WebP and PNG import, mips, sRGB and linear profiles, block compression on import, sprite slicing, render targets, cubemaps | Extended | [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md), [Media](../03-architecture/13-materials-media-and-capture.md) | MVP, P3 | core |
| Texture atlases and channel packing | Atlases and packing as a fixer, not a manual chore | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P3 | tail |
| Common avatar system (worlds construct avatars) | An avatar is a Prototype instanced into a resident root. A world may replace the whole body system | Covered | [Avatar](../03-architecture/07-avatar-and-embodiment.md) | MVP | core |
| Making modular content (the DLC pattern) | Prototypes with sockets and context values. Renames are refactors, so the documented binding races cannot happen | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P1 | core |
| Simple avatar protection | Ownership and licence flags on the record, enforced by the kernel. "Only I may equip or save" cannot be removed by a component edit | Different | [Persistence](../03-architecture/05-persistence-records-and-assets.md) | P2 | tail |

## Creation & technical: ProtoFlux, components and types

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| ProtoFlux node graphs edited in 3D | Embers with typed ports, four wiring rules, graph and text as one model | Covered | [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Context (execution contexts, planned DSP, shader and state machine contexts) | One execution model with named dialects: logic, audio DSP, shader and state machine. Each is sandboxed with fuel | Different | [Behaviour](../03-architecture/03-behaviour-system.md), [Media](../03-architecture/13-materials-media-and-capture.md) | MVP, P3 | core |
| Impulses (sync and async flow, locals per run) | Handlers run to completion in a tick. Async handlers suspend across ticks with fuel. Locals belong to the run | Covered | [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Dynamic impulses (tagged multicast calls with hierarchy scans) | Named events on typed ports. No hierarchy scan. Binding settles in the frame it happens | Different | [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Variable tiers (DataModelStore, Store, Local) | Sync classes per value: local, owner, keeper, stream | Covered | [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Packing ProtoFlux | Collapse to Ember and inline are language operations | Covered | [Behaviour](../03-architecture/03-behaviour-system.md) | MVP | core |
| Node library (34 categories, 473 documented node pages) | The Kindling standard library, one module per category, with the operation count tracked as a metric | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P1, P2 | core |
| ProtoFlux tool (node browser, wiring, quick inputs) | The graph projection with computed layout ships with the in-VR tools in Phase 2 and holds the gate. The node browser and quick-create gestures are tail | Covered | [Behaviour](../03-architecture/03-behaviour-system.md), [UI](../03-architecture/06-ui-framework.md) | P2 | tail |
| Component model (fields, persistent, enabled, UpdateOrder) | Schemas as data with stable field IDs. The reactive core derives update order. Unknown components go dormant | Covered | [Entities](../03-architecture/02-entity-schema-and-prototypes.md) | MVP | core |
| Component categories (about 600 components in 34 categories) | The native component library, family by family, with a count tracked against the Resonite list | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P1, P2 | core |
| Button events (hover and press senders and receivers) | Press and hover events as typed ports on panels and world buttons. Order is defined | Covered | [UI](../03-architecture/06-ui-framework.md) | MVP | core |
| Logic cannot create or list components (Resonite gap) | Kindling creates, lists and inspects components through schemas | Different | [Behaviour](../03-architecture/03-behaviour-system.md), [Threshold](../04-ai/03-threshold-agent-protocol.md) | MVP | core |
| Member editors for every field type | Generated inspectors from schemas, with editors per type | Covered | [UI](../03-architecture/06-ui-framework.md) | MVP | core |
| Wizards (6: asset optimization, cubemap, texture packing and unpacking, light and text batch) | Fixers: batch operations in Studio and in the linter's apply-fix, callable by agents | Added | [Media](../03-architecture/13-materials-media-and-capture.md), [Forge](../04-ai/07-forge-worldbuilding-copilot.md) | P3 | tail |
| Debug components (27) and profiling | Profile overlay, debug draw, scene hierarchy feed, value graph recorder | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P2 | core |
| Value types (55) and reference types (11) | Kindling value types cover the whole numeric, vector, matrix, quaternion, colour, string, date and URI range. References are typed relations | Extended | [Values](../03-architecture/12-values-bridges-and-extensions.md), [Entities](../03-architecture/02-entity-schema-and-prototypes.md) | MVP, P1 | core |
| Undo as a data model feature (typed steps, batches from logic) | Every edit is an opinion in a layer. Undo removes opinions. Logic groups edits into one step | Different | [Entities](../03-architecture/02-entity-schema-and-prototypes.md) | MVP | core |

## Complex features

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| Dynamic variables (24 rows, binding races documented) | Context values: typed, provided and used by name, resolved by the reactive core, a typed error when missing | Different | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P1 | core |
| Cloud variables (39 rows, 30 calls a minute, no cross-host sync) | Resident variables: owned by the resident, defined by schema, access policy per variable, cross-session sync within two seconds | Different | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| Cloud variables as headless admission control (roles, allow, deny, registration gates) | Admission rules: a session policy may consult resident variables and group membership | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md), [Identity](../03-architecture/09-identity-permissions-and-security.md) | P3 | tail |
| Collections (list, array, dictionary, bag, multiplexers) | Collections with declared merge semantics, editable in the inspector, allocatable from scripts. Both are Resonite limitations | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P1 | core |
| Plugins (raw C# DLLs, no sandbox, no distribution, version lock) | Extensions in three tiers: content, sandboxed modules, signed native drivers. A missing extension makes content dormant, never unwelcome | Different | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3, P4 | tail |
| Connecting to other applications (HTTP, WebSocket, OSC, per-host consent, no auth, no JSON) | Bridges: one owner, one reason, consent per host, credentials in the vault, JSON and binary first-class | Different | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| OSC (haptics, face and eye tracking, macro pads) | A bridge in both directions, on ports the user chooses, with the VRChat address space as the default profile so existing tools work | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| WebSocket (text only, 60 s keepalive) | A bridge with text and binary frames, reconnect and keepalive | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| HTTP (GET and POST of strings) | A bridge with every method, JSON and binary bodies, streaming responses and auth headers from the vault | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| MIDI, DMX and device protocols (tunnelled by users today) | MIDI as a native input source. DMX and the rest through bridges | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md), [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md) | P4 | tail |
| OAuth (manual approval, one endpoint, unusable in-world) | Account linking in both directions on OAuth 2.1 and OIDC, for humans and for agent operators | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md) | P3 | tail |
| Universes (private deployments, SAML, branding, pinned versions) | Organisations: managed private instances on the open kernel | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P4 | tail |

## Tools and workflow

Resonite documents 24 tools on its Tools page and lists 30 tool components. Each Hearth tool is a Prototype, so it can be edited, shared and driven by an agent.

| Resonite tool | Hearth tool | Phase |
|---|---|---|
| Dev Tool, Inspector Tool | Inspector with gizmos | P2 |
| ProtoFlux Tool | Ember tool: graph and text of the same model | P2 |
| Shape Tool | Shape tool: Chisel primitives with parameters | P2 |
| Material Tool, Color Tool | Material tool and colour tool | P2 |
| Light Tool, SpotLightTool, SunMover | Light tool with a sun mode | P2 |
| Grabbable Setter Tool, Character Collider Setter Tool | Interaction settings and collider settings in the inspector | P2 |
| Component Clone Tool, Duplicator Tool | Component stamp and duplicate | P2 |
| Glue Tool | Glue, with a bake-into-one-mesh option | P2 |
| Mesh Visibility Tool, Camera Object Hider Tool | Visibility and camera layers | P2 |
| Meter Tool, Labeler Tool, Controller Diagnostic Tool | Measure, labels, device diagnostic | P2 |
| Microphone | Microphone tool (clips, and dictation through Murmur) | P2 |
| Rig Tool, with avatar setup | Rig tool and the avatar setup wizard | P2 |
| RawDataTool | Tool bindings: buttons to actions | P2 |
| ToolMultiplexer, tool shelf, equip and dequip | Multitools, wrist shelf, equip | P2 |
| Mesh Tool, Object Slicer Tool | Mesh editing and slicer | P3 |
| Geometry Line Brush, Mesh Plane Brush, ParticleSpray, WigglerApplier | Brushes: lines, planes, particles, wiggle | P3 |
| Camera Control Tool, Interactive Camera | Camera tool: photo, video, stream | P3 |
| Rig Mesh Transfer Tool | Retarget tool | P3 |
| Gaussian Splat Tool | Splat tool | P4 |
| ToolSimulator (drive tools from logic) | Agents drive any tool through Threshold `tool.*` calls | P2 |

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| Tools concept (any object can be a tool) | Any Prototype with a tool interface. Mounted to the hand, stored on a wrist shelf | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| Community tools (print systems, avatar systems, teleporters) | Shared through the Commons. Most print-and-pack tools become unnecessary because Kindling is text | Different | [Forge](../04-ai/07-forge-worldbuilding-copilot.md) | P3 | tail |
| Examples (crossbow, bow, vehicles, projectiles) | An example library of reviewed Prototypes with the same range | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |

## Radiant UI and UIX

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| UIX (Canvas, RectTransform, 7 layouts, 12 controls) | Declarative UI kit with a solved panel primitive. Layouts are components | Covered | [UI](../03-architecture/06-ui-framework.md) | MVP | core |
| Facets (user-composable dash widgets with sizes and aspect ratios) | Widgets: any panel pins to the home screen, a hand, a forearm or the view. Declared sizes and aspect ratios | Added | [UI](../03-architecture/06-ui-framework.md) | P2 | tail |
| UI edit mode | Home screen editing: move, resize, save a layout | Added | [UI](../03-architecture/06-ui-framework.md) | P2 | tail |
| Dash menu (home, worlds, contacts, inventory, session, desktop, files, settings) | The home screen in the private space. Its home, inventory and session apps land in Phase 2 and hold the gate. The worlds, contacts, desktop, files and settings apps follow with their tail rows | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2, P3 | core |
| Context menu (locomotion, scaling, laser, undo, grab modes, custom items) | The context menu, with entries contributed by content through the accessibility tree | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| Userspace (private world for dash, keyboard and popups) | Private space: a private layer above every world, and the safe context for sensitive values | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| Virtual keyboard | Murmur dictation in every field, plus a keyboard panel | Covered | [Murmur](../03-architecture/11-speech-input-with-murmur.md), [UI](../03-architecture/06-ui-framework.md) | MVP | core |
| System dialogs (login, 2FA, host access, import, world switcher) | Login, 2FA, host access, import and world switcher dialogs as declarative panels, served from schemas | Covered | [UI](../03-architecture/06-ui-framework.md) | P2 | tail |

## Worlds, sessions and headless servers

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| Permission system (5 stacking roles, jump, respawn, silence, kick, ban) | World roles and capabilities. Five defaults in Hearth's names: Keeper, Maker, Warden, Visitor and Observer, plus host tools | Covered | [Identity](../03-architecture/09-identity-permissions-and-security.md) | MVP | core |
| No permission query in logic (Resonite gap since March 2026) | `role.of` and `can` are first-class in Kindling and in Threshold | Added | [Values](../03-architecture/12-values-bridges-and-extensions.md), [Threshold](../04-ai/03-threshold-agent-protocol.md) | P2 | core |
| Per-verb permission components (voice, avatar, camera, screen, grabbing, locomotion) | Capabilities per verb, world policy sets them per role | Extended | [Identity](../03-architecture/09-identity-permissions-and-security.md) | P2 | core |
| Headless server software (Windows, Linux, ARM, Docker, paywalled) | Headless host for everyone, in containers, on ARM. Not paywalled | Different | [Replication](../03-architecture/04-replication-and-sessions.md) | MVP | core |
| Hosted sessions run by the platform (planned in Resonite) | The official cloud runs headless hosts on demand | Covered | [Replication](../03-architecture/04-replication-and-sessions.md) | P3 | tail |
| Command line arguments (57 documented) | A documented command line for client and headless host, grouped by job. The core flags in Phase 2, the complete set in Phase 3 | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2, P3 | tail |
| World types (grid, platform, blank) | World templates: the Floor, the Plinth and the Void land in Phase 2 and hold the gate. Example worlds follow as tail | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| World orbs, world links, touch and collision links | Doors: a held orb, a surface you touch, a volume you walk into | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | tail |
| Several worlds open at once, switched like tabs | Tabs: a resident keeps several sessions open and moves focus between them | Added | [Replication](../03-architecture/04-replication-and-sessions.md) | P3 | tail |
| Access levels (Anyone, Registered, Contacts+, Contacts, LAN, Private) and hidden sessions | Six access levels: Open, Signed in, Contacts of anyone here, Host's contacts, Local network, By invitation, plus join rules with custom verifiers | Extended | [Identity](../03-architecture/09-identity-permissions-and-security.md) | MVP, P3 | core |
| Session settings (AFK kick, autosave, cleanup interval, max users) | Session settings in the session app: idle timeout, autosave, cleanup interval, maximum users | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| Compatibility hash must match to join | Version tolerance within a major version | Different | [Replication](../03-architecture/04-replication-and-sessions.md) | MVP | core |
| One host per session, the session dies with the host | Keeper handover in under five seconds, and headless hosts | Different | [Replication](../03-architecture/04-replication-and-sessions.md) | MVP | core |
| Crash dump asset recovery | The chronicle replays the last second. Drafts autosave | Covered | [Entities](../03-architecture/02-entity-schema-and-prototypes.md) | MVP | core |
| Kiosk mode, static and 360 cameras, drone presets | Presentation modes of the client | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P3 | tail |
| LAN-only mode, invisible status | Session policy and presence | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |

## Platform and community

| Resonite feature | Hearth answer | Status | Where | Phase | Class |
|---|---|---|---|---|---|
| World browser (18 presets, tag search, filters, sorting, featured) | The Worlds app and discovery, with presets, filters, tag search and sorting. The AI-content filter is first-class because provenance is a signed field | Extended | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| World publishing, My Worlds, group worlds, read-only worlds | Publishing through the Commons in Phase 3, which the public gate needs. The read-only flag lands with world records in Phase 2. Group ownership follows with groups, as tail | Extended | [Persistence](../03-architecture/05-persistence-records-and-assets.md), [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | core |
| Inventory (folders, favourites, share, get URL, delete) | An inventory in the private space, with links. Favourites, folders beyond the basics and moving items between folders are tail | Extended | [Persistence](../03-architecture/05-persistence-records-and-assets.md), [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2 | core |
| Public folders (shared by link, free to the reader) | Shared libraries by link. Free to the reader | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Groups, group inventory, per-member quotas | Groups as principals with roles, a group home and shared storage | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Storage quotas and nine paid tiers (1 GB to 2 TB) | Quotas with global deduplication. Plans are set by the business, not by this plan | Different | [Economics](../04-ai/08-inference-gateway-and-economics.md) | P3 | tail |
| Homes (cloud, local, group) and favourite home | A home world for every resident, private by default. A local home. A group home. Any world can be the favourite | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2, P3 | tail |
| Contacts, messages, invites, presence | Invites into a session land in Phase 2 with world records and hold the gate. Contacts, messages and presence are tail | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P2, P3 | tail |
| Voice modes (mute, whisper, normal, shout, broadcast) | Voice modes as a setting, with a hush bubble, restricted per role | Added | [Replication](../03-architecture/04-replication-and-sessions.md) | P2 | tail |
| Nameplates, pronouns, custom badges | Nameplates with pronouns and badges | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Mute, block avatar, mutual block | Mute in the MVP. Block and avatar hiding follow | Extended | [Identity](../03-architecture/09-identity-permissions-and-security.md) | MVP, P3 | core |
| Platform restrictions (mute, listing, spectator, public ban) | Restriction kinds on the trust ladder, with due process | Extended | [Residents](../04-ai/02-independent-ai-residents.md), [Safety](../04-ai/09-safety-governance-and-law.md) | P3 | core |
| Moderation ticket portal and appeals | Report in the MVP. A ticket portal with appeals follows | Extended | [Safety](../04-ai/09-safety-governance-and-law.md) | MVP, P3 | core |
| Account bot (30 chat commands) | The Steward, the platform's own service resident: the account chores, and an agent a person can talk to | Different | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Badges (team, moderator, mentor, supporter, accessibility, pride, custom) | Badges as verifiable credentials. Self-assigned accessibility badges. Custom badges from a whitelist of components | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| 2FA, deletion, recovery, username change | Key-based control, passkeys, deletion with a grace period | Covered | [Identity](../03-architecture/09-identity-permissions-and-security.md) | P2 | tail |
| Subscription tiers and perks | Plans sell storage, hosting and inference. Never a paywall on the headless host | Different | [Economics](../04-ai/08-inference-gateway-and-economics.md) | P3 | tail |
| Locale (25 languages, crowd-sourced) | UI localisation from crowd-sourced files. Target the same 25 at public release. Live captions and translation by agents | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md), [Murmur](../03-architecture/11-speech-input-with-murmur.md) | P3 | tail |
| Mentors, office hours, competitions, tutorials, wiki | Community programs: guides, office hours, build jams, tutorials and a wiki. The Guide reference resident is a guide who is always in | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Public API (SkyFrost) with push | A versioned REST and push API for everything the client does | Extended | [Threshold](../04-ai/03-threshold-agent-protocol.md), [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| ResoniteLink (external editors build in a running world) | Threshold is that link by design. Studio, agents and external editors share it | Covered | [Threshold](../04-ai/03-threshold-agent-protocol.md) | MVP | core |
| Desktop mode with full creation | Desktop client with parity in tools | Covered | [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md) | MVP | core |
| Gamepad (preliminary in Resonite) | Gamepad as an input source | Added | [Experience](../05-product/05-resident-experience-and-platform-services.md) | P3 | tail |
| Linux client | When the renderer backend supports it | Added | [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md) | P4 | tail |
| Trackers, Leap Motion, eye and face tracking, haptics | The pose set covers them. New drivers arrive as extensions | Covered | [Avatar](../03-architecture/07-avatar-and-embodiment.md) | MVP, P3 | core |
| Streaming and recording (camera, OBS, Twitch chat, LIVE badge) | Capture and streaming with consent gates and a LIVE badge | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P3 | tail |
| Desktop mirror tab | Desktop capture texture, private space only | Added | [Media](../03-architecture/13-materials-media-and-capture.md) | P3 | tail |
| File browser, import by drag, paste and URL | Covered by the import wizard | Covered | [Persistence](../03-architecture/05-persistence-records-and-assets.md) | MVP | core |
| Unity SDK, Blender, FBX, glTF and VRM import | glTF, VRM, FBX and Blender through the import wizard. Studio is the external editor | Covered | [Persistence](../03-architecture/05-persistence-records-and-assets.md), [Avatar](../03-architecture/07-avatar-and-embodiment.md) | MVP | core |
| Adult content in private sessions only | Ratings, gating and age assurance | Covered | [Identity](../03-architecture/09-identity-permissions-and-security.md), [Safety](../04-ai/09-safety-governance-and-law.md) | P3 | tail |
| No cryptocurrency | The same | Covered | [Economics](../04-ai/08-inference-gateway-and-economics.md) | None | none |

## Rendering and audio features behind the components

The component categories hide capabilities that no wiki page lists by name. Hearth covers most of them in the materials and media document. The last four rows are interaction features and live in [Runtime](../03-architecture/08-runtime-services-and-renderer-contract.md).

| Capability | Hearth answer | Phase |
|---|---|---|
| Static and skinned meshes, text, cameras, lights, skybox, LOD groups | Native rendering components through the presentation contract | MVP, P2 |
| Portals and mirrors (CameraPortal) | Portal surfaces with a cost budget and per-resident opt-in | P3 |
| Reflection probes, baked and real time, ambient light | Baked probes at first. Real-time probes on a timer | P3 |
| Particles (PhotonDust), trails, point clouds | GPU particles, trails and points in the native library | P3 |
| Gaussian splats | Import and render, then a tool | P4 |
| Volumetric fog, 360 projection materials | Volumetric fog and 360 projection materials | P4 |
| Terrain by objects, displacement meshes, imported meshes | Chisel and kits for objects. Displacement and imported meshes through the pipeline | P2, P3 |
| Modular building kits and the snapping tool | Snapping is a native interaction. Kits are Prototypes on the Commons | P2 |
| Animator, animation tracks, viseme drivers | VRMA clips, blend trees and state machines. Visemes from the reflex pack | P2 |
| Audio clips, outputs, listener, reverb zones, buses, device volumes | Audio graph components: sources, effects, buses, zones | P2, P3 |
| Video playback as texture and audio | Video players for files, URLs and live streams, with synchronised playback | P2 |
| Desktop and render textures | Capture textures, private space only | P3 |
| Slicing (GenericSlicer) | Slicer tool and component | P3 |
| Spawn points, areas and weighted arcs | Spawn set: points, areas and weights with floor and distance checks | P2 |
| Character controller (walking, climbing, vehicles) | Character controller with climbing, seats and vehicles | P2, P3 |
| Consumables | Consumable interaction | P3 |
| Scale object system | Self-scaling with anchors | P3 |

## What Resonite has planned

Resonite's own planned features are the ones a comparable platform must not lack.

| Resonite plans | Resonite status | Hearth answer |
|---|---|---|
| Node-based shader system | Planned after the renderer replacement | Shader graph, Phase 3 |
| In-house IK system | In progress | VRM humanoid retargeting in the kernel, MVP |
| Hard permissions and object IDs | Planned | Capabilities per verb and record-level ownership, MVP and P2 |
| Cascading asset dependencies | Planned | Dependency graph in the asset pipeline, P3 |
| Nested nodes | Planned | Embers nest by construction, MVP |
| Component access from logic | Planned | Schemas expose every field to Kindling, MVP |
| Cloud spawning | Planned | Doors, P2 |
| Real-time cloud variable sync (SignalR) | Planned | Resident variables sync within two seconds, P3 |
| Hosted sessions | "Intends to explore" | Official cloud hosts, P3 |
| Custom default settings, asset access control, cross-universe joining | Planned | Organisation settings and per-record access, P4 |

## Not carried

One item is excluded outright, and a handful of Resonite workarounds are replaced rather than copied.

- **Material stacking.** Layered looks are a property of the material graph.
- Replaced workarounds, each with its row above: ref hacking, editing raw record files, mono-packing, keyboard cloud spawning, component-order dependence, slot obfuscation as "protection", manual email approval for OAuth, the single-host session, the headless paywall.

## Keeping the matrix honest

[Decision record 0009](../06-decisions/0009-completeness-against-a-checklist.md) makes this matrix the authority on scope. At every gate, someone re-pulls the wiki through its API, diffs the page list against report 10, and gives every new feature a row before the gate closes. A gate closes on core rows only. Tail rows that have not landed move to the next phase and are listed in the gate report. The share of due core rows shipped is a gate from G3 onward, and tail rows are reported, both in [Success metrics](../05-product/03-success-metrics.md).

## Where to read next

- [Values, bridges and extensions](../03-architecture/12-values-bridges-and-extensions.md) designs the first group of additions.
- [Materials, media and capture](../03-architecture/13-materials-media-and-capture.md) designs the second.
- [The resident experience and platform services](../05-product/05-resident-experience-and-platform-services.md) designs the third.
- [Research report 10](research-reports/10-resonite-feature-inventory.md) holds every row that was read.
- [Neos vs Resonite vs Hearth](02-neos-vs-resonite-vs-hearth.md) compares the platforms on architecture.
