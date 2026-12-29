---
title: "Resonite feature inventory: every feature the wiki documents"
volume: appendix
status: draft
version: "0.1"
updated: 2026-12-29
---

# Resonite feature inventory: every feature the wiki documents

This report is the evidence base for the [feature parity matrix](../05-resonite-feature-parity.md). It lists the features Resonite documents on its wiki, row by row, so that a question about what Hearth needs can be answered against a list rather than a memory.

## Method

The starting point was the wiki Main Page (https://wiki.resonite.com/Main_Page), read on 2026-12-29, and its section "Creation & technical" first. Every page that section links to was pulled as raw wikitext through the MediaWiki API (`api.php`, `action=raw`), together with the pages behind the other Main Page sections and the redirect targets. The wiki's own category trees were pulled the same way: 33 component categories, 35 ProtoFlux node categories and 3 type categories, about 1,670 named members. Where a page was too thin to say what a feature does, 117 component pages and a handful of node pages were pulled as well.

Four readers each took one part and wrote a table per page: one row per distinct feature, tool, requirement, limit or constraint, with the page as the source. "Verified" here means read on the wiki page named in the section heading. Nothing was added from memory of using Resonite.

## What is in each part

| Part | Covers | Rows |
|---|---|---|
| A | Core creation: tips and pitfalls, optimization, slot count, dynamic asset loading, networking, infrastructure, rig requirements, avatar creation, gestures, dynamic bones, materials, textures, the avatar system, modular content, custom shaders, the data model, value and reference types, ProtoFlux, context, impulses, dynamic impulses, components, button events | 355 |
| B | Complex features: dynamic variables, cloud variables, collections, plugins, connecting other applications, OAuth, Universes, OSC, WebSocket, HTTP; tools and community tools; UIX, Facets, Dash menu, context menu, userspace; three representative components | about 313 |
| C | Worlds, sessions, the world browser and orb, world creation, the permission system, headless servers, command line arguments, the roadmap, the public API, inventory, public folders, the account bot, badges, groups, homes, subscription tiers, locale, moderation, mentors, team, branding, basic controls, installation, avatar import, the FAQ | about 554 |
| D | The engine capability map built from every component category (165 capability classes), the 117 component pages that were read, the ProtoFlux node categories, and the FrooxEngine and Architecture Overview pages | about 345 |

## Caveats a reader should hold

- The wiki is incomplete. Its component categories hold about 600 pages, of which 247 sit in "Hidden" and 117 in "Uncategorized". Four categories are empty (Input, Locomotion, Misc, UI) although the capabilities exist. Part D sampled Hidden to spot missing capabilities and did not read it page by page.
- Several pages carry stub markers, and the wiki says so itself. Where a page is thin, the part says "thin on the wiki" instead of guessing.
- Resonite's own documentation marks many working practices as unsupported or at risk. They are recorded because they show what users need, not because Hearth should copy them.
- Limits, prices and version numbers are those the wiki stated on 2026-12-29 and will drift.

## Where to read next

- [Feature parity matrix](../05-resonite-feature-parity.md) turns this inventory into Hearth decisions.
- [Resonite study and landscape](02-resonite-study-and-landscape.md) and [primary-source extracts](07-primary-source-extracts.md) cover the engine's architecture in depth.

## Part A: Core Creation. Resonite feature inventory from wiki.resonite.com

All facts below come from the raw wikitext of the listed pages. Row counts per table follow the table.

### Tips & tricks (https://wiki.resonite.com/Tips_%26_tricks)

Page carries a Stub template.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Open Inspector for Referenced Component | In an inspector, click the small vertical arrow left of a reference (or grab the blue reference and press secondary) to open an inspector for the referenced component. | documented |
| 2 | Quickly create inputs or displays (ProtoFlux tool) | While connecting with the ProtoFlux tool, press Secondary to spawn an Input (value input), Display (value output), Call (pulse input) or Pulse Display (pulse output) node of the right type. | documented |
| 3 | Write to Globals Directly from the destination | Press Grip on the white text near the bottom of a node to obtain DataModelStore<T>, Store<T> or Local<T> without manually spawning those nodes. | documented |
| 4 | Faster dynamic impulse calling | Reference the exact Slot of a Dynamic Impulse Receiver node as the target of a Dynamic Impulse Trigger to drastically improve call performance; set the receiver Tag to null so the trigger needs no Tag input; the receiver node slot can be renamed. | documented |

Rows: 4

### Things to avoid (https://wiki.resonite.com/Things_to_avoid)

Page states its items are NOT against the Guidelines, but avoiding them is recommended.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Working around unsupported or not yet implemented features | Hacking unimplemented features through internal systems and properties "will very likely break, without guaranteed prior warning and official implementation". The team prioritizes long term content compatibility for official features. | documented (unsupported pattern) |
| 2 | Planned feature voting (GitHub issues) | Feature requests and votes go on https://github.com/Yellow-Dog-Man/Resonite-Issues; closed issues should not be recreated with hacks. | documented |
| 3 | Behavior of bugs | Do not rely on buggy behavior; when a bug is fixed, content depending on it may break and will not necessarily be preserved. | documented |
| 4 | Avoid relying on Slot names or structure you do not own | Slot names, structure and ordering of things you do not control may change at any time and break ProtoFlux or components. | documented |
| 5 | User Root structure caution | Items may be added or removed from the User Root with updates (example: new slots for "Freeform Camera"); avoid Find Child By Name and repeated Get Parent / Get Child chains. | documented |
| 6 | User Root Nodes / User Nodes | Recommended ProtoFlux node categories for locating a user's slot instead of name searching. | documented |
| 7 | Avatar structure caution | Do not assume avatar hierarchy; head and hands avatars have no "Avatar Root". Use the Avatar Nodes category. | documented |
| 8 | Other people's worlds etiquette | Do not place items in the world root (guns, rockets), assume standard hierarchy, install custom culling or locomotion modules, call Dynamic Impulses to the Root Slot, or place Dynamic Variables in the Root Slot or World Variable Space; clean up temporary items. | documented |
| 9 | Local User Space node | When using Set Parent with a Root Slot parent, supply a "Local User Space" node instead so items stay parented to world management systems rather than littering the root. | documented |
| 10 | Slot obfuscation / "Encryption" | Renaming, moving, scaling slots or applying ProtoFlux to hide a creation is easy to break by anyone with Builder permissions; it does not protect content. | documented |
| 11 | Simple Avatar Protection | Component:SimpleAvatarProtection is the recommended way to protect avatars; also avoid granting Builder and avoid spawning items in untrusted sessions. | documented |
| 12 | Hard Permissions | Roadmap item (GitHub #1103) to protect assets, items and ProtoFlux within a World. | planned |
| 13 | Object ID / Licenses | Roadmap item (GitHub #626) to protect assets, avatars, items and worlds from being saved. | planned |
| 14 | Disabling key Avatar Components | Do not disable the components avatars need to function; report a GitHub issue instead. | documented |
| 15 | Disabling Raycasts on your Avatar | Disabling avatar raycast response breaks standard tools and systems (knockback guns, explosions, scale tools); consent violations are a Guidelines and Moderation matter. | documented |
| 16 | Forcing auto-disabled Components to be enabled | Do not drive the enabled field to true when a component auto-disables itself; it signals a broken setup. | documented |
| 17 | Underscore-prefixed component properties | Properties within components that start with _ may be changed or removed at any time and should be avoided. | documented (unstable API) |
| 18 | Reference IDs / "Ref Hacking" | Using Type:RefID to bypass feature gaps: Reference IDs may change at any time, some uses are security issues, and ref hacking itself is not against the Guidelines; prefer dedicated nodes (Allocating User, typed references, casts). | documented (unsupported pattern) |
| 19 | Allocating User node | Dedicated ProtoFlux node to obtain the allocating user instead of ref hacking. | documented |
| 20 | Depending on the order of Components | Component order is stored in an unordered collection and is non-deterministic; creations depending on component order may break at any time. | documented |
| 21 | ProtoFlux impulse chains for ordering | Use ProtoFlux impulses when order of operations matters; impulse chains have dependable order, components do not. | documented |
| 22 | ToString on complex data types | The output of ToString on non-primitive types (Users, Slots, IFields, Sync, SyncRef, data types) may change at any time; string comparison on it is brittle. Use User Root nodes, Slot nodes and Type nodes. | documented |
| 23 | Fire On True / Fire On False / Fire While True | Flow-category nodes that fire impulses when values change; fine when the best tool, but often replaced by better alternatives; give the UpdatingUser input a user value when used. | documented |
| 24 | Button Events (ProtoFlux node) | Dedicated node for button impulses (Pressed, Pressing, Released etc.); more efficient than IsPressed plus Fire On True. | documented |
| 25 | Common UI > Button Interactions components | ButtonValueCycle, ButtonValueShift, ButtonValueSet, ButtonToggle components replace simple ProtoFlux actions on button presses. | documented |
| 26 | IsPressed for visuals | Using the IsPressed bool to drive visuals (for example button color) is reasonable. | documented |
| 27 | RawDataTool (Component) | Makes grabbable items equippable so users can build custom tools, weapons and gadgets driven by controller buttons. | documented |
| 28 | RawDataTool Events (ProtoFlux) | Dedicated event node for RawDataTool button presses; more efficient than Fire On True on the Primary/Secondary bool fields. | documented |
| 29 | Combining multiple nodes into the same slot ("Mono-Packing") | Packing ProtoFlux into one slot with a plugin cuts slot count but makes it hard to edit and blocks future engine optimization; "We do not recommend doing this for any reason." | documented (not recommended) |
| 30 | Nested Nodes | Planned ProtoFlux enhancement that would reduce slot count without mono-packing. | planned |
| 31 | Relying on inspector text | String matching on inspector UI text (for example Ref Editor) is fragile; inspectors are due for rework (collections, hard permissions, The UI Update, component access). | documented |
| 32 | Component access | Planned feature to let ProtoFlux use fields directly rather than via string matching. | planned |
| 33 | Material "Stacking" | Adding multiple material slots to one Mesh Renderer to stack materials may break at a later date; use multiple Mesh Renderers instead; does not affect meshes that legitimately have multiple material slots. | documented (at risk) |
| 34 | Sauce renderer | A now irrelevant renderer that would likely have been incompatible with Material Stacking; backwards compatibility of material stacking with the new renderer is under discussion but not confirmed. | documented (removed renderer) |
| 35 | Switching DB URLs for Shaders | Swapping URLs on Component:StaticShader assets will break, particularly when custom shaders land with the upcoming graphics engine replacement. | documented (at risk) |
| 36 | Using .7zbson/json/bson files | Editing exported JSON/Binary JSON asset files directly "may break at any time" and "is not a supported feature"; older Resonite versions may still open such files. | documented (unsupported) |
| 37 | ResonitePackage | The supported format for sharing content made on Resonite; avoids the problems of raw JSON/BSON files. | documented |
| 38 | Keyboard component "Cloud Spawning" | Combining keyboard components to spawn cloud items by URL is not supported long term and may break; true Cloud Spawning is a feature Resonite plans to support. | documented (unsupported pattern; real feature planned) |
| 39 | Long/complex inventory folder names | Long folder names or ASCII art cause display, navigation and future search/indexing issues; emojis and a few RTF color tags are acceptable in moderation. | documented |

Rows: 39

### Optimization guidelines (https://wiki.resonite.com/Optimization_guidelines)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Direct3D 11 renderer (Unity) | Resonite currently renders with Direct3D 11 inside Unity; the D3D11 spec informs the low-level pipeline. | documented (current renderer) |
| 2 | Texture asset size vs VRAM size | Asset size matters for cloud storage and (with DirectLoad enabled) transfer size; VRAM size drives performance and should be kept low. | documented |
| 3 | 2048x2048 ("2k") avatar texture guideline | For avatars, a 2k texture is usually enough; larger textures for noisy normal maps, splat maps or atlasing. | documented |
| 4 | Block compression on import | Importing textures applies an appropriate block compression method by default; exception is low-resolution color-critical textures such as pixel art, which has a dedicated import option. | documented |
| 5 | NPOT asset variant bug (GitHub Issue 5314) | Textures with non-power-of-two aspect ratios always load at full size regardless of the user's relative/maximum texture size settings; NPOT sizes are not slower on modern GPUs; keep dimensions multiples of 4 for block compression. | documented (bug tracked) |
| 6 | Texture atlasing | Combine many small textures into one large texture; conventional materials expose TextureScale and TextureOffset fields for shader-level atlasing. | documented |
| 7 | UVAtlasAnimator (Component) | Component to change TextureScale/TextureOffset easily for rectangular atlases of uniform sprite sizes. | documented |
| 8 | Blendshape cost model | Any nonzero blendshape recalculates every vertex every frame regardless of count (1 nonzero blendshape costs about as much as several); bake non-driven blendshapes and separate unaffected mesh parts. | documented |
| 9 | SkinnedMeshRenderer optimization buttons | "Separate parts of mesh unaffected by blendshapes" and "Bake non-driven blendshapes" buttons, plus bake-by-index and split-blendshape-across-axis functions. | documented |
| 10 | High-density blendshape separation | Separating parts with many blendshapes (such as face tracking heads) improves mesh load time and reduces framerate loss. | documented |
| 11 | Fur material | Component:FurMaterial is much more expensive than most materials. | documented (performance cost) |
| 12 | Xiexe toon material | Component:XiexeToonMaterial is much more expensive than most materials and creates an extra draw call itself. | documented (performance cost) |
| 13 | Opaque / Cutout blend modes | Use deferred rendering and handle dynamic lights better; preferred where possible. | documented |
| 14 | Alpha / Transparent / Additive / Multiply blend modes | Treated as transparent materials on the forward rendering pipeline; generally more expensive with less consistent dynamic lights. | documented (performance cost) |
| 15 | Procedural asset baking | Procedural meshes and textures stay with the item and are not instanced across copies; baking to static assets allows instancing with a single memory copy. | documented |
| 16 | Lots of renderers (>1000) | More than about 1000 MeshRenderers in view degrades performance since each is at least one draw call; bake with the BakeMeshes ProtoFlux node. | documented |
| 17 | GPU mesh instancing | Copies of the same static mesh/material combination instance automatically on most shaders; breaks down at tens of thousands of instances; SkinnedMeshRenderers are never instanced and material property blocks prevent instancing. | documented |
| 18 | Mirrors and cameras | Additional rendering passes; mirrors and portals need two extra passes (one per eye) and cost more than cameras; tune near/far clips and use selective/exclusive render lists. | documented (performance cost) |
| 19 | ValueUserOverride for mirrors/cameras | Localize mirrors and cameras with Component:ValueUserOverride so users can opt in. | documented |
| 20 | Mirror/camera resolution options | Worlds and items should offer resolution options for mirrors and cameras. | documented |
| 21 | Baked reflection probes | Cheap; default resolution 128x128; main cost is cube map VRAM. | documented |
| 22 | Realtime reflection probes | Extremely expensive, comparable to six cameras; OnChanges probes whose change sources update frequently behave like realtime probes; use a timer (example setup with Panner1D _speed and ValueField<int> ChangesSources) to update every few seconds. | documented (performance cost) |
| 23 | Light cost model | Light cost is proportional to pixels lit; the current Unity renderer can glitch so whole light volumes get calculated; short range or occluded lights are cheaper. | documented |
| 24 | Shadow-casting lights | Much more expensive than non-shadow lights; shadow casting meshes render once or more per shadow-casting light. | documented (performance cost) |
| 25 | Point lights with shadows | Render the surrounding scene six times; keep shadows on spot or directional lights. | documented (performance cost) |
| 26 | ShadowCastMode | Enum on MeshRenderer and SkinnedMeshRenderer controlling shadow casting; 'Off' disables shadows, 'ShadowOnly' renders a low-detail shadow proxy mesh instead of a detailed one. | documented |
| 27 | Bepuphysics | Resonite uses the Bepu physics engine; collider count and type dominate physics cost with hundreds or thousands of colliders. | documented |
| 28 | Collider performance ranking | SphereCollider and BoxCollider are best, other shapes follow, MeshCollider is worst; ConvexHullCollider often replaces MeshCollider. | documented |
| 29 | ProtoFlux overall guidance | Less ProtoFlux is not always better; make calculations do less work; choose components or flux per job. | documented |
| 30 | Destroying a user root slot | Should not be done except in extreme cases; forces everyone to reload that avatar and destroys unsaved work; send users to spawn with SetHeadPosition to (0, -1000000, 0) instead. | documented |
| 31 | Writes vs drives | Impulse chains and writes give explicit evaluation flow; drive chains evaluate implicitly and give less control over re-evaluation. | documented |
| 32 | Write node evaluation bug | Triggering any write node also evaluates all other write inputs on the same ProtoFlux graph. | documented (bug) |
| 33 | Write network traffic | Writing to a field incurs network traffic at the end of the update; multiple writes in one update send only the last value; drive a field or a self-driven ValueCopy with writeback to localize writes. | documented |
| 34 | Dynamic impulse scope minimization | Dynamic Impulse Triggers recursively scan all children of the target slot on every pulse; minimize scope (down to the direct receiving node for hot flux). | documented |
| 35 | ContinuouslyChanging nodes | Nodes with this attribute force listeners to re-evaluate the whole input chain every update; heavy nodes (BodyNodeSlot, FindChildByName) in such chains are a "silent killer"; cache results into a Store or DataModelStore. | documented |
| 36 | Lazily computing ProtoFlux nodes | MultiOR, Conditional and FindChildByName evaluate only the inputs they need; place expensive calculations where they are less likely to be evaluated. | documented |
| 37 | Measuring ProtoFlux runtime | Measure impulse chain runtime with Utc Now plus a variable stored before and after; does not measure indirect effects like network load; drive measurement is possible but not recommended. | documented |
| 38 | Slot count myth | Slot count does not inherently determine performance; worlds with 30k slots can be less laggy than avatars with 2k slots; a 10 slot object can be very laggy. | documented |
| 39 | ProtoFlux vs components myth | No notable general performance difference between driving values with ProtoFlux or components; differences are case by case. | documented |
| 40 | Baking static objects | Usually better to bake objects that never move relative to each other; modern GPUs render tens of millions of polygons; draw call cost dominates polygon cost. | documented |
| 41 | Culling | Built-in frustum culling covers rendering only, not CPU work like ProtoFlux or components; large complex worlds should add world-based culling; culling must not interfere with well made creations. | documented |
| 42 | Debug facet profiling | The dash menu Debug facet shows engine timings; the Worlds and Focused World tabs show the time of every part of the world update cycle. | documented |
| 43 | ResoniteMetricsCounter (mod) | Third-party mod giving timings for slot hierarchies, ProtoFlux chains and components; has patching overhead; misses template-created drives and looping async tasks. | documented (third-party mod) |
| 44 | dotnet-trace | In-depth function-level tracing of FrooxEngine; most accurate but cannot single out slot hierarchies or components. | documented |
| 45 | SteamVR Display Performance Graph | GPU frame time graph, also viewable in-headset via the developer settings "Advanced Settings" toggle. | documented |
| 46 | fpsVR | Paid SteamVR tool for CPU/GPU timings and VRAM/RAM usage inside VR. | documented (third-party, paid) |
| 47 | Linux metrics script + GET String | A local web address exposing CPU/VRAM/RAM/GPU metrics can be polled from ProtoFlux with the GET String node. | documented |
| 48 | GPU profilers (Nvidia Nsight, Radeon GPU Profiler) | Frame captures show per-object render cost; hard to parse; Renderdoc is not recommended due to inaccurate timings. | documented |

Rows: 48

### Slot count (https://wiki.resonite.com/Slot_count)

Reachable locally only via redirect from "Slot Count".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Slot count as a performance metric | Frooxius: "slot count isn't really good performance metric. It can be very misleading... kinda like measuring performance of a car by how many screws it has." | documented |
| 2 | Baseline slot cost | At baseline, slot count does not affect world performance; a high-slot item does not make a world worse in a vacuum. | documented |
| 3 | Iteration cost threshold | Slowdowns appear when functions iterate over all slots and components; effects usually felt after 10000 to 100000+ slots depending on component density and action; iteration hits heap memory repeatedly and is cache unfriendly. | documented |
| 4 | Duplicating or destroying slots | An iterating operation whose cost grows with slot count. | documented |
| 5 | Compute Bounding Box | ProtoFlux node computing a slot's bounding box; used for gizmo rendering; cost grows with slot count. | documented |
| 6 | BodyNodeSlot fallback | If the bone is not found in the user's Component:BipedRig, BodyNodeSlot iterates every component on the user's root. | documented |
| 7 | Dev Tool selection | Selecting items with the Dev Tool iterates the slots (not components) of the entire world root; less pronounced than other iteration costs. | documented |
| 8 | ContinuouslyChanging amplification | Iterating ProtoFlux becomes especially bad when its output feeds a ContinuouslyChanging chain. | documented |
| 9 | Element count: initial synchronization | The more slots, components and other elements a world has, the longer initial world synchronization takes. | documented |
| 10 | Element count: item spawn and load | Initial spawning and loading of an item scales with its element count. | documented |
| 11 | ProtoFlux rebuild on spawn | Objects with lots of ProtoFlux take time to rebuild on spawn; slowdown comes mostly from the components, not the slots (one node per slot convention). | documented |
| 12 | Avatar hitching on load | Caused by many blendshapes on a high-poly mesh (per-blendshape recompute) and possibly RAM/VRAM paging during allocation. | documented |
| 13 | General avatar lag | Frequently changed blendshapes on high-triangle meshes recompute the whole mesh; many bones and vertices make IK compute many slot transforms and mesh deformations; rarely slot count alone. | documented |
| 14 | Slow raycasts | Caused by many heavy colliders, mainly convex hull and mesh colliders. | documented |

Rows: 14

### Dynamic texture and mesh loading (https://wiki.resonite.com/Dynamic_texture_and_mesh_loading)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Dynamic load/unload of meshes and textures | Technique to reduce resource usage by toggling the Uri of mesh/texture components between a cloud asset and null, for example optional clothing. | documented |
| 2 | Cascading Asset Dependencies (GitHub issue 2737) | Planned official feature that will make this manual technique obsolete. | planned (obsoletes the technique) |
| 3 | BooleanValueDriver<Uri> | Component under Transformations > Drivers; drives the Uri field of a mesh or Texture2D component so toggling its state swaps the asset link or nulls it (zero memory use). | documented |
| 4 | resdb:// vs localdb:// check | Asset URIs starting with resdb:// are synced to the Resonite cloud; localdb:// means the asset is still local and must not be spawned out yet. | documented |
| 5 | Asset sync caution | Wait for assets to fully sync before spawning them from inventory; delete and retry if still localdb://. | documented |
| 6 | Parking assets on slots | Nulled mesh/texture components left in the world "Assets" get deleted by asset cleanup; move them onto an organizational slot (drag and drop works for textures). | documented |
| 7 | ValueMultiDriver<Bool> | Component under Relations that streamlines toggling many BooleanValueDrivers at once. | documented |

Rows: 7

### Networking information (https://wiki.resonite.com/Networking_information)

Reachable locally only via redirect from "Networking Information".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | HTTP & WebSocket cloud traffic | Messages, profile and inventory data are retrieved from the cloud over HTTP(S) and WebSockets. | documented |
| 2 | api.resonite.com | Host for most HTTPS traffic; also hosts the Microsoft managed SignalR WebSocket for real time updates. | documented |
| 3 | Asset blob hosts | Assets at assets.resonite.com and skyfrost-archive.resonite.com/assets; asset variants at variants.resonite.com and skyfrost-archive.resonite.com/variants; thumbnails at thumbnails.resonite.com and skyfrost-archive.resonite.com/thumbnails. | documented |
| 4 | Session protocols | Sessions connect with LNL (LiteNetLib), QUIC, or Steam Networking Sockets, depending on client and host settings. | documented |
| 5 | LNL (LiteNetLib) | UDP based; the host picks any free port; after hole punching or relay the connection can be any IP or port. | documented |
| 6 | QUIC | Added in build 2026.8.5.1103; hoped to replace LNL as the primary session transport; shows promise for asset and session loading/syncing. | experimental |
| 7 | Prefer QUIC setting | Enable QUIC in Settings > Network; currently missing NAT punch-through and many metrics; tracked in GitHub issue #5485 (listed as 5458 in the page). | experimental |
| 8 | Steam Networking Sockets | Valve's networking protocol, also called "Steam Networking Sockets", "Steam Network", "SNS". | documented |
| 9 | Direct IP connections | Connect with lnl://<IPv4>:<port>, lnl://[<IPv6>]:<port> (address in brackets) or lnl://<domain>:<port> via an OpenWorld ProtoFlux node or pasted URI; a port is currently required; most useful for headless sessions. | documented |
| 10 | UDP hole punching (LNL NAT punchthrough) | Establishes bidirectional connections through NAT via Resonite's punchthrough servers; Strict (Type 3) NAT defeats it. | documented |
| 11 | NAT type test tool | https://networktest.razortune.com/, a Resonite-specific NAT test hosted by community member Rucio. | documented (community tool) |
| 12 | Strict NAT causes | Router NAT settings (want 1:1 or static NAT) or ISP CGNAT (detect by comparing router WAN address with ipinfo.io). | documented |
| 13 | Punchthrough server bugs | The punchthrough server occasionally responds slowly and the client moves on to the next protocol; punchthrough servers support IPv4 only, so IPv6-only networks (common in Japan) cannot punch through (GitHub issue #143). | documented (known bugs) |
| 14 | LNL relays | uswest1.resonite.com (US West, Hillsboro OR), au1.resonite.com (Oceania, Sydney), japan1.resonite.com (Asia Pacific, Tokyo), europe.resonite.com (Europe, Helsinki); relays route all traffic as a third point, adding ping and overload risk. | documented |
| 15 | Relay status endpoints | Status at https://status.yellowdogman.com and raw relay list at https://api.resonite.com/networknodes. | documented |
| 16 | Automatic relay selection | Clients fetch the relay list from api.resonite.com/networknodes and pick a relay from capacity and ping; relay ports depend on relay OS and availability; users cannot pick a specific relay. | documented |
| 17 | Headless server recommendations | Promote direct connections: set the forcePort option for the world in the headless config file and port forward; use IPv6 where available; escape CGNAT; provide in-world connect buttons for users. | documented |
| 18 | Recommended router configuration | Configure moderate (Type-2) NAT; each vendor differs; ask in the #questions-help Discord forum. | documented |
| 19 | pfSense / OPNsense configuration | Set Outbound NAT mode to "Hybrid Outbound NAT rule generation" and enable Static Port on a mapping so LNL punchthrough works; step by step for both routers. | documented |
| 20 | LNL Relay indicator | The text "LNL Relay" under the "Loading..." message when joining a world means a direct connection failed and the relay was used. | documented |
| 21 | uPNP/NAT-PMP and port forwarding | "Resonite does not currently offer support for port forwarding or uPNP/NAT-PMP." | documented (not supported) |

Rows: 21

### Infrastructure (https://wiki.resonite.com/Infrastructure)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Network Nodes | Servers around the world running LNL Bridge and Relay services used to connect to Resonite Sessions; located in Australia, Japan, Finland, and US West Coast. | documented |
| 2 | Azure Managed Infrastructure | The majority of the Resonite Cloud runs on Azure: Cosmos DB, VMs, Table Storage, API Service, Redis, and Signal R. | documented |
| 3 | Asset Variant System workers | Asset variant processing runs on more traditional infrastructure outside Azure. | documented |
| 4 | Traditional infrastructure systems | Email and the Support & Moderation Desk run on traditional infrastructure. | documented |
| 5 | Infrastructure help policy | Resonite does not need or accept infrastructure help: no additional servers, asset variant workers, networking nodes, or infrastructure/SRE staff. | documented |
| 6 | Infrastructure bug reporting | Infrastructure problems go through the regular GitHub bug reporting process. | documented |

Rows: 6

### Humanoid rig requirements for IK (https://wiki.resonite.com/Humanoid_rig_requirements_for_IK)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Supported humanoid avatar formats | FBX, GLTF and Blender rigged models import; models that work on other VR platforms should work out of the box. | documented |
| 2 | Unsupported model formats | Unity proprietary formats (.unitypackage, .asset, .mesh, .prefab) and VRM (.vrm) files are not supported for import. | documented (not supported) |
| 3 | Segment definition | A Segment is a single bone within a rig; a finger with 3 bones has 3 segments. | documented |
| 4 | A-pose / T-pose requirement | The model should be posed in an A-pose or T-pose. | documented |
| 5 | Forward axis requirement | The model's forward direction should be along the positive Z axis; a flipped Z axis can be detected but "might contain bugs"; validate with the Force T-pose advanced import option (crossed hands: rotate 180 degrees on Z; one hand in front: rotate 90 degrees). | documented |
| 6 | <NoIK> bone tag | Adding <NoIK> (case insensitive, anywhere in the bone name) excludes that bone from IK while its children stay included; intended for twist, clothing and hair bones. | documented |
| 7 | Bone name heuristics | Import uses pattern matching and heuristics; bone names are case insensitive, tolerate surrounding data ("cheese_hips") and spaces ("upper arm"). | documented |
| 8 | Central spine chain | Required chain Hips -> Spine -> Chest -> Neck -> Head; hips alternatives: hips, pelvis, root (invalid: hip, Hip); chest alternatives: chest, upper chest, ribcage, spine1, spine2; head alternative: head (invalid: skull); the hips root bone should face upwards. | documented |
| 9 | Upper Chest handling | Rigs with an extra Upper Chest (Spine2) segment have the middle Spine bone ignored for IK, which can cause issues for full body setups; editing the armature to dissolve the bone is preferred. | documented |
| 10 | Arm chain | Shoulder -> Upper Arm -> Lower Arm -> Hand attached to the Chest bone; alternatives: shoulder/clavicle/collar/collarbone; upperarm/arm/bicep (invalid for upper arm: forearm); fore arm/forearm/elbow for lower arm; hand/wrist/palm; side marked with L or R letters, case insensitive. | documented |
| 11 | Finger segment requirements | Each finger must have at least 2 segments and supports up to 4: Metacarpal, Proximal, Intermediate, Distal; at least 3 fingers are needed to identify a hand; an identifiable thumb is required. | documented |
| 12 | Five finger geometric detection | With 5 fingers, Resonite uses geometric detection to work out which bones belong to which finger. | documented |
| 13 | Rig component finger weighting | Finger bones may need vertex weights to be counted in the Component:Rig that BipedRig uses for detection; undetected bones can be added to the Rig list manually and found with the BipedRig "Detect Hands" button, then applied with HandPoser "Assign from rig". | documented |
| 14 | Finger naming scheme | Per finger: <fingername>1 -> <fingername>2 -> <fingername>3 -> <fingername>4 for Thumb, Index, Middle, Ring, Pinky; alternatives: point (index), little (pinky). | documented |
| 15 | Finger name detection tokens | Accepted name tokens per finger, for example thumb/th/thm/thmb, index/point/in/ind, middle/mid/mi, ring/ri/rin, pinky/little/pi/pin/pnk (from the quoted detection code). | documented |
| 16 | Leg chain | Upper Leg -> Lower Leg -> Foot -> Toes attached to the Hip bone; alternatives: upper leg/upleg/thigh/upperleg/hipL/hipR; leg/calf/knee/shin; foot/ankle; toe/toes/ball/toebase; sides marked L or R. | documented |
| 17 | Digitigrade legs | "Resonite does not support Digitigrade legs natively"; community workaround uses CopyGlobalTransform to copy a dummy plantigrade leg's motion onto non-IK digitigrade legs (clear the _posDrive field, set Source to the plantigrade bone). | documented (not natively supported) |
| 18 | Eye bones | Automatic eye movement and headset Eye Tracking need eye bones named LeftEye / Left Eye / Eye.L / Eye_L and RightEye / Right Eye / Eye.R / Eye_R (case insensitive). | documented |
| 19 | Jaw bone | Jaw bone animation is possible; name the bone "Jaw" (case insensitive); less common because viseme blendshapes are usually used instead. | documented |
| 20 | Visemes | Visemes are not part of the rig or bones and are covered on their own page. | documented (separate page) |
| 21 | Mixamo rigs | Mixamo generated rigs work well without any changes. | documented |

Rows: 21

### Tutorial:Avatar creation (https://wiki.resonite.com/Tutorial:Avatar_creation)

Reachable locally only via redirect from "Avatar creation".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Avatar Creator | In-game tool that turns an already imported humanoid model into a wearable avatar; spawns from Dash Menu > Home as a headset visual, two hand visuals and a UI panel; places head and hand proxies so tracking maps onto the model. | documented |
| 2 | Creator prerequisites | Needs an imported humanoid model in the world, a logged-in account (to save to Inventory), and Builder permissions in the world (or your own world). | documented |
| 3 | Symmetric pose setup | Leave the imported model in its T-pose or A-pose; symmetry lets the creator place both hands automatically; use Undo from the context menu if the model was moved. | documented |
| 4 | Head alignment tools | Align Head Forward, Align Head Up, Align Head Right, Center Head Position buttons, then Try Align Hands which uses the headset as the line of symmetry. | documented |
| 5 | Use Symmetry toggle | Uncheck for asymmetric models and place each hand individually; aligning hands on the index finger is ideal for most avatars. | documented |
| 6 | Tool anchors | Show Tool Anchors reveals the points where tools attach (index fingertip recommended) plus Grab Spheres (palm volumes defining grab range) and Tool Shelves (wrist/hand tool storage). | documented |
| 7 | Setup Volume Meter toggle | Adds a volume meter component to the head proxy that animates your whisper bubble (see Voice modes). | documented |
| 8 | Setup Face Tracking toggle | Wires up face tracking inputs if the avatar supports them and Resonite can identify them. | documented |
| 9 | Protect Avatar toggle | Adds Component:SimpleAvatarProtection to the avatar root and to every slot with a Mesh Renderer, so only the creating user can equip the avatar; does not work when logged out or in the Local Home. | documented |
| 10 | Create button and save warning | Pressing Create builds the avatar; save it to Inventory before equipping anything else, because equipping another avatar discards unsaved changes. | documented |
| 11 | Head Proxy adjustment | Fix geometry over the eyes by moving the Head Proxy's Target slot back along its Z axis; pulling too far back stretches the spine and lifts the feet. | documented |
| 12 | RenderTransformOverride first-person hiding | Attach Component:RenderTransformOverride to an offending slot, add the SkinnedMeshRenderer to its list and set ScaleOverride to (1, 1, 0.01); the mesh becomes invisible to the wearer but still renders in mirrors, cameras and for other users. | documented |
| 13 | AvatarUserViewHeadOverride | Component automatically added by the Avatar Creator on the head bone; setting its ScaleOverride to (1, 1, 0.01) instantly hides head meshes from the wearer's view. | documented |
| 14 | Near clip caution | Using Component:AvatarRenderSettings near clip to hide face geometry is generally not recommended because it clips anything within the distance, including your own hands and menus. | documented |
| 15 | Emergency unblinding | Use Controls emergency shortcuts to respawn, switch to desktop mode (F8) and third person camera (F5), or have another user adjust the head proxy or render override. | documented |
| 16 | Material orbs at import | Checking Spawn Material Orbs in the import dialog spawns a physical orb per material near the model; the simplest editing path. | documented |
| 17 | Material Tool extraction | Equip the Material Tool empty, aim at a mesh and press secondary to extract the material into an orb; does not work well on avatars with multiple materials and skinned meshes. | documented |
| 18 | Scene Inspector material editing | Open the avatar in the Scene Inspector, find mesh renderers and edit material fields via spawned inspectors. | documented |
| 19 | Texture import | Drag PNG or WEBP files from the desktop onto the window or import through the File Browser; each texture lands as a 2D plane that can be dropped into material slots. | documented |
| 20 | Material channels | Materials expose named fields per channel: Albedo, Normal Map, Metallic, Emissive and more depending on material type; imported materials may default to a gray Albedo Color, which must be set to white to avoid washed out textures. | documented |
| 21 | PBS Metallic (Component) | Default material for most imported avatars; standard physically based metallic-roughness workflow. | documented |
| 22 | PBS Specular (Component) | Alternative for content authored in the specular-glossiness workflow. | documented |
| 23 | XiexeToonMaterial (Component) | Alternative for a stylized toon-shaded look. | documented |
| 24 | Material type conversion | The Material Tool context menu converts a material to another type without losing texture assignments and replaces every instance on the avatar. | documented |
| 25 | DefaultUserScale (Component) | Sets the scale an avatar spawns at and the scale Reset Scale returns to; without it, equipping keeps your current scale and Reset Scale snaps to 1.0; useful for avatars meant at non-default size (example 0.5). | documented |
| 26 | Post-creation tutorial links | Pointers to custom context menus, 2D viseme textures, clothing, the Booper, Component:DynamicBoneChain for hair/tails/ears/clothes physics, and digitigrade legs via the rig requirements page. | documented |

Rows: 26

### Gestures (https://wiki.resonite.com/Gestures)

Page carries a Stub template and example circuits are missing.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Keyboard driven expressions | Any keyboard key can control facial expressions via ProtoFlux: plug a Type:Key enum into Key Pressed / Key Released, Fire On True / Fire On False with Get Active User Self, and combine into a Data Model Boolean Toggle. | documented |
| 2 | Boolean to value conversion | Use Conditional (Switches) or Zero One nodes to turn the pressed-state boolean into numbers that drive facial expressions, shapekeys, materials or bone positions. | documented |
| 3 | Controller input nodes | Standard Controller, Index Controller and Touch Controller ProtoFlux nodes (Devices/Controllers category) provide button booleans and float2 joystick/touchpad data to drive shapekeys and expressions with boolean logic and math nodes. | documented |
| 4 | Body gesture based expressions | Limb rotation or pointing direction can drive shapekeys and actions using vector math and transform nodes; useful for one-controller users or users without hands. | documented |
| 5 | Facial tracker support | "Resonite itself and various community modifications supports almost every facial tracker on the market"; Resonite hooks into the tracker's native driver software automatically and works out of the box. | documented |
| 6 | Face and Eye Tracking setup pages | Hardware/software setup and avatar setup are covered on Face and Eye Tracking (Setup) and Face and Eye Tracking (Avatar). | documented (separate pages) |

Rows: 6

### Component:DynamicBoneChain (https://wiki.resonite.com/Component:DynamicBoneChain)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Dynamic Bone Chain | Adds rigidbody physics to the bones of a rigged model or avatar; based on a simplified FABRIK solver, custom physics, and ties into Bepu physics for collisions; in-house solution despite the Unity-derived name. | documented |
| 2 | Bone twisting and constraints | "Currently not supported but a future update is planned to add these capabilities." | planned |
| 3 | Inertia | How much bones resist being moved from rest when the object translates; 0 keeps bones at global position, 1 keeps the chain's original shape. | documented |
| 4 | InertiaForce | How much bones accelerate when the object translates; 0 no effect, positive accelerates with movement, negative against it. | documented |
| 5 | Damping | How quickly bones decelerate; 0 lets bones oscillate indefinitely. | documented |
| 6 | Elasticity | How quickly bones accelerate back toward their starting rotation; high values can overshoot and oscillate. | documented |
| 7 | Stiffness | Each bone can rotate up to (1 - stiffness) * 180 degrees from rest; 1 fully constrains the bone. | documented |
| 8 | SimulateTerminalBones | Whether to simulate the last bone in the chain; turn off for end bones that control nothing. | documented |
| 9 | BaseBoneRadius | Default size of the interaction sphere for bones. | documented |
| 10 | Player collision toggles | DynamicPlayerCollision, CollideWithOwnBody, CollideWithHead, CollideWithBody, CollideWithLeftHand, CollideWithRightHand control which player parts the chain collides with; HandCollisionVibration sets touch vibration. | documented |
| 11 | Gravity and GravitySpace | Constant gravity-like force applied in a chosen coordinate space. | documented |
| 12 | UseUserGravityDirection | Uses the active user's character controller gravity direction for the chain. | documented |
| 13 | LocalForce | Constant force applied in the chain's local space. | documented |
| 14 | Stretch controls | GlobalStretch (rest stretch), MaxStretchRatio, CurrentStretchRatio (raw output), StretchRestoreSpeed (dissipation of extra stretch). | documented |
| 15 | UseLocalUserSpace | Makes the chain respond only to movements generated from the user slot's local position changing. | documented |
| 16 | SimulationSpace | Coordinate space whose movement affects the chain; setting LocalSpace to the avatar root (and unticking UseLocalUserSpace) fixes the "wind-tunnel" streaming look. | documented |
| 17 | StaticColliders | SyncRefList of IDynamicBoneCollider components the chain uses. | documented |
| 18 | VisualizeColliders / VisualizeBones | Debug visualization of colliding bone colliders, and of bones, their colliders and connections. | documented |
| 19 | Grabbing fields | IsGrabbable (requires DynamicPlayerCollision), ActiveUserRootOnly, AllowSteal, GrabPriority, IgnoreGrabOnFirstBone, GrabRadiusTolerance, GrabReleaseDistance, GrabSlipping, GrabTerminalBones, GrabVibration, IgnoreOwnLeftHand, IgnoreOwnRightHand. | documented |
| 20 | Effector fields | EffectorTarget (slot the chain tries to position a bone at, used for grabbing), EffectorBoneIndex (which bone is positioned; later bones stop acting grabbed), EffectorBoneOffset (grab offset for smoother grabbing, set automatically), _activeGrabber (current Grabber). | documented |
| 21 | Bones list | SyncList of nested Bone entries; each Bone has BoneSlot, OrigPosition, OrigRotation, RadiusModifier, GrabOverride, Collide, _posDrive, _rotDrive, and an OnSetupFromSlot delegate that fills rest pose and drives. | documented |
| 22 | Setup delegates | SetupFromChildren (set up bones from children, skipping driven ones), SetupFromAllChildren (including breaking existing drive links), SetupFromAllRigChildren (uses a parent Rig component's slots), ReplaceSmoothTransforms, AddCollidersFromHierarchy, AlwaysGrabLastBone, CleanSmoothTransforms. | documented |
| 23 | Usage workflow | Attach the component to the chosen root bone in the armature and click Setup From Children to add the root bone and all children to the chain. | documented |
| 24 | Grabbable troubleshooting | A chain that will not grab needs Collide and DynamicPlayerCollision set on bones. | documented |
| 25 | Wiggler combination | Add Component:Wiggler at a tail's base before the chain to make tails sway. | documented |
| 26 | Grab detection nodes | ProtoFlux OnGrabbableGrabbed and IsGrabbableGrabbed detect a grab in progress on the chain. | documented |
| 27 | DynamicBonePlayerColliders | Component to disable interactions with other dynamic bone colliders (example: only your hands push someone's dynamic bones, not your head and body). | documented |
| 28 | GripSlipping note | Tip says enabling GripSlipping allows easier pulling and holding of ears (named GrabSlipping in the field list). | documented (minor name inconsistency) |
| 29 | Dynamic bone chain parameters page | Community presets for ears and tails with parameter descriptions. | documented (separate page) |

Rows: 29

### Material (https://wiki.resonite.com/Material)

Reachable locally only via redirect from "Materials". Page carries a Stub template.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Material asset type | Asset used for rendering visuals; the material type and properties determine an object's look and how it interacts with scene lighting. | documented |
| 2 | Material orbs | Physical object representation of materials; applied with the Material Tool or the inspector; purely visual and not required for the material to function. | documented |
| 3 | Material as shader-driven component | Each material acts like a component, is driven by an underlying shader, contains a unique shader and a list of modifiable properties. | documented |
| 4 | Custom shaders | "Resonite currently does not support custom shaders"; planned for after the rendering engine is replaced with a custom solution. | documented (not supported; planned) |
| 5 | Material Stacking | Combining multiple mesh renderers with materials as an interim effect technique while custom shaders are unavailable. | documented |
| 6 | Unity URP shading model documentation | Until a custom renderer exists, Unity's Universal Render Pipeline shading model docs are the recommended reference. | documented |
| 7 | Color Splat Materials docs | Page explaining how color splat materials work and how to use them. | documented (separate page) |
| 8 | Channel Packing docs | General information on channel packing within materials. | documented (separate page) |
| 9 | Create New material wizard | New materials are created via the Create New menu of a Dev Tool or Material Tool, or by attaching the material component directly to a slot in the inspector; the wizard has a Main page and a Filters page. | documented |
| 10 | Material type list | Full list of material types lives in Category:Materials on the wiki. | documented (separate page) |

Rows: 10

### Texture2D (https://wiki.resonite.com/Texture2D)

Page carries a Stub template.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Texture2D | Object containing a texture; images used by materials to supply albedo, metallics, roughness, normals, height and more. | documented |
| 2 | Texture slots | Materials contain one or more texture slots; textures are placed by holding the plane and clicking the slot in a material. | documented |
| 3 | Texture planes | Imported textures appear as preview planes; the plane can be deleted after placement without consequence. | documented |
| 4 | Power of two sizes | Texture width and height are typically equal powers of two (example 2048x2048 = 2^11 x 2^11), though other resolutions are possible. | documented |
| 5 | Bit depth | Texture bit depth is 8 or 16 bits; higher bit depth is used for types needing color precision such as height and normal maps. | documented |
| 6 | Color profiles | Textures support sRGB and Linear color profiles; shaders set a preferred default per texture (example: ColorSplat splat maps default to Linear) and the profile changes blending falloff. | documented |

Rows: 6

### Avatar System (https://wiki.resonite.com/Avatar_System)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | No built-in avatar concept | Resonite itself has no concept of a user avatar; the avatar system is a conventional but highly flexible set of components, and you can build your own or omit avatars entirely. | documented |
| 2 | Unified slot hierarchy | Worlds are hierarchies of slots with components; avatars are part of the same hierarchy with no solid distinction from other scene objects. | documented |
| 3 | User Joined / User Left events | World impulses called when any user joins or leaves the session, including the local user joining implicitly; a joined user has no avatar, no voice, no controls and cannot interact with the world until the world gives them those. | documented |
| 4 | SimpleUserSpawn | Component that listens for join events and creates new objects in the world hierarchy for newly joined users. | documented |
| 5 | CommonAvatarBuilder | Component paired with SimpleUserSpawn that attaches input reading, microphone samples and visuals (3D models, particle systems) to the created avatar objects. | documented |
| 6 | Construction location choice | Whether the avatar is constructed on the host, on the joining client, or on another client (for example a Headless) is up to the world; Resonite replicates whatever you construct to all clients. | documented |
| 7 | Common Avatar System | Built-in avatar subsystem used by official worlds; automatically constructs typical avatars with tools and loads the user's currently active avatar object from the cloud. | documented |
| 8 | Avatar creation from arbitrary objects | The Common Avatar System includes components to build avatars from imported models, drawings and shapes made in-engine, with behaviors added via ProtoFlux. | documented |

Rows: 8

### Making Modular Content (https://wiki.resonite.com/Making_Modular_Content)

Page carries an under construction warning.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Modular Content / Dynamically Loaded Content (DLC) | Features installed into an existing world, item or avatar from a separately spawned item; improves performance and keeps heavy or undesirable assets off objects and out of worlds. | documented |
| 2 | Modular content use cases | Adult content or adult rooms, large arsenals (guns, fidget toys), and seasonal clothing are the listed examples. | documented |
| 3 | Attachment methods | Put an object under the item hierarchy via a snapper; via a button running code to find the target; or inject elements via dynamic variables or find-by-name; combinations allowed. | documented |
| 4 | Exponential combination growth | Each added feature set doubles the number of possible feature combinations of an object, so many versions can be made without exponential workload. | documented |
| 5 | DLC download behavior | Assets of a spawned object start downloading instantly and continue even if the object is deleted on its first frame; deleting does not cancel the download. | documented |
| 6 | Modular content conditions | The assets exist on a separate object, are spawned later from inventory in a suitable session, and attach to the avatar or object dynamically. | documented |
| 7 | Cloud spawning prohibition | "Adding a button to your non-adult avatar that spawns the adult DLC through cloud spawning is not allowed"; moderation-approved systems are described under Adult Content, Common Section. | documented (policy) |
| 8 | Dynamic Variable Method | Define variables on the avatar root following the Avatar Standard naming; a DynamicReferenceVariable component (type Slot, example name "Avatar/BodyNode.LeftLowerArm.Bone") marks the target; a DynamicReferenceVariableDriver on the module drives the target field with a Default value (a Hider slot) when the variable is absent. | documented |
| 9 | Parent driving transform preservation | When a dynamic reference driver changes a slot's Parent value, the slot keeps its local transform, so it stays visually in place. | documented |
| 10 | Managing Grabbable Items (Avatar Standard) | Setup that keeps slots of a modular item from deleting themselves on save; required for the ring example. | documented (Avatar Standard section) |
| 11 | Override pattern | Make a driver for a variable that does not exist yet and use its Default as the default state; a later content module defines the variable and overrides the default look or behavior (hide meshes, change materials, disable flux, turn off attachments). | documented |
| 12 | Skinned mesh clothes pattern | Drive every bone with DynamicReferenceVariableDriver<Slot> and every blendshape with DynamicValueVariableDriver<Float>; an "Avatar/IsAttached" boolean switches between attached and placeholder visuals; snappers plus a boolean toggle drive each piece's Grabbable Enabled field so clothes can be pulled off. | documented |
| 13 | Attaching systems by parent driving | Driving a slot's Parent value moves a system from the module to the exact position it held on the original object without resetting transforms; modules can also read values from the avatar for customization. | documented |
| 14 | Heuristics Method | Section for attaching content by hierarchy heuristics. | stub (empty on the page) |
| 15 | Reading Variables With ProtoFlux Method | Section for reading variables with ProtoFlux. | stub (empty on the page) |
| 16 | Running Code On Spawn Method | Section for running code on spawn. | stub (empty on the page) |
| 17 | Dynamic variable naming standard | Referenced standard for naming dynamic variables consistently. | documented (separate page) |

Rows: 17

### Custom shaders (https://wiki.resonite.com/Custom_shaders)

Reachable locally only via redirect from "Custom Shaders".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Custom shader support | "Resonite currently does not support any form of Custom Shaders", including Poiyomi's Shader, any Unity based shader, and other custom shaders. | documented (not supported) |
| 2 | Renderer instability reason | The rendering system is not stable; Resonite is moving away from Unity toward a new renderer (GitHub discussion 5831), so graphical decisions are in limbo. | documented |
| 3 | Unity shader policy | Because Resonite is leaving Unity, Unity custom shaders will never be supported. | documented (permanently unsupported) |
| 4 | Safety concerns | Crashing shaders and malicious shaders (flashing, loud, disruptive) are reasons custom shader support is restricted. | documented |
| 5 | Backwards compatibility requirement | Any custom shader system must preserve Resonite's backwards compatibility commitment, where items made years ago still work. | documented |
| 6 | ProtoFlux node-based shader system | The plan is to combine the new renderer and ProtoFlux so shaders are created and managed as ProtoFlux node graphs; tracked in GitHub issue #632. | planned |
| 7 | Alternatives to custom shaders | Existing shaders combined with material stacking (rendering materials on top of one another) and driving material parameters with ProtoFlux approximate popular custom shader effects such as animated textures. | documented |

Rows: 7

### Data model (https://wiki.resonite.com/Data_model)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Data model | The declaration, structure and handling of types, data and data changes in FrooxEngine; provides change detection, value synchronization, unified structure and serialization. | documented |
| 2 | IWorldElement interface | Interface every data-model managed element implements; assigns a RefID, a possible parent element, and persistence; every element is therefore a reference type. | documented |
| 3 | Sync elements | Values or objects that can be written, linked, and send/receive change events; type names starting with Sync derive from them (fields and collections); changes propagate to the parent hierarchy and queue synchronization at the end of the update loop; RawOutput<T> is an exception. | documented |
| 4 | Linkage (links) | Gives one source (a driver) exclusive control of a sync element; linked fields show cyan in inspectors and still send data model events. | documented |
| 5 | Linkage (drives) | Driven fields show purple, act like links but their value is not synchronized over the network, enabling per-user values and local calculations. | documented |
| 6 | Workers | Containers for sync elements and other workers that perform one engine task: slots, components, component subclasses, streams; local constructs whose existence is synchronized through sync collections. | documented |
| 7 | Data model events | Changes to an element or worker propagate to parents and references; ProtoFlux Changeable Source receives these events while an Input node does not, which is why listener nodes update from one and not the other. | documented |
| 8 | World update loop | The heart of the data model; includes the UpdateManager for dirty sync elements and the LinkManager for all linkage in a world. | documented |
| 9 | Strict exclusivity | All clients in a session must agree on the data model; plugins marked as a core assembly type cause incompatible sessions with users who lack the plugin. | documented |

Rows: 9

### Value type (https://wiki.resonite.com/Value_type)

Reachable locally only via redirect from "Value types".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Value type (FrooxEngine) | Fields holding a value type store the value directly rather than a reference; in the Scene Inspector these fields are directly editable; a ValueField component can only be created for value types, so the type name can be typed to test membership. | documented |
| 2 | Coder<T> | Complicated autogenerated class that manages which types are value types in FrooxEngine; the wiki defers to Category:Value types for the authoritative list. | documented |
| 3 | Value types (ProtoFlux definition) | A ProtoFlux value type is anything satisfying C#'s unmanaged type constraint: the primitive set (sbyte, byte, short, ushort, int, uint, long, ulong, char, float, double, decimal, bool), any enum, or a non-nullable struct containing only value types (examples float3, DateTime, TangentPointFloat). | documented |
| 4 | Nullable exclusion | Nullable types such as int? are excluded from ProtoFlux value types and count as object types. | documented |
| 5 | String discrepancy | A string is a value type in FrooxEngine but an object type in ProtoFlux, so it is stored with ValueField<string> but written with ObjectWrite<string>; nullable types behave the same way. | documented |
| 6 | Category:Value types membership | The wiki category lists 55 value types, including Bool, Byte, Char, Color, ColorX, DateTime, Decimal, Double/Float/Int/Long/UInt/ULong families with 2/3/4 component and matrix (2x2, 3x3, 4x4) and quaternion (DoubleQ, FloatQ) variants, Half, Rect, RefID, String, TimeSpan, Uri, BoundingBox, Dummy, and Bobool3ol. | documented (55 types listed) |

Rows: 6

### Reference type (https://wiki.resonite.com/Reference_type)

Reachable locally only via redirect from "Reference types".

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Reference type | Type existing in one place in memory and passed around by RefID rather than by value, usually through a SyncRef<T> field. | documented |
| 2 | Reference type properties | Defined internally as a class, interface, delegate or record; referred to by reference IDs; implements IWorldElement so it can be cast to and from it. | documented |
| 3 | Reference type examples | Slots, users, components and fields are reference types; types defined as structs are not, for example Rect. | documented |
| 4 | ProtoFlux Object analogue | The ProtoFlux equivalent is the object type, but they are not equivalent because ProtoFlux does not inherently know the data model; a slot is an Object Ref in the data model but an Object in ProtoFlux, and a string is a value in the data model but an Object Field in ProtoFlux (Data Model Store vs Local). | documented |
| 5 | Category:Reference types membership | The wiki category lists 11 reference types: ConflictingSyncElement, IField`1, IValue`1, IWorldElement, SyncElement, SyncField`1, SyncRefList`1, SyncRef`1, SyncType, Sync`1, User. | documented (11 types listed) |

Rows: 5

### ProtoFlux (https://wiki.resonite.com/ProtoFlux)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | ProtoFlux | Node based scripting language manipulated in 3D space with the ProtoFlux Tool; supports real-time collaboration and immediate feedback, from simple interactions to complex games and systems. | documented |
| 2 | ProtoFlux Tool | Tool spawned from the Tools folder of the Resonite Essentials inventory folder; opens the node browser from the context menu; double click to select a node, double click again to spawn it; tap Secondary while pointing at a node to quick select it. | documented |
| 3 | Node lists on the wiki | Category:ProtoFlux mirrors the in-game browser and Category:ProtoFlux:All is an alphabetical list of all nodes. | documented |
| 4 | Wiring and cutting | Connect nodes by holding Primary (trigger or left click) on a connection point, dragging the wire and releasing on another connection point; cut wires by intersecting the red line from the tool tip while holding Primary. | documented |
| 5 | Field interfacing (Source) | Grab a field name (example "Position") with the ProtoFlux Tool and open the context menu to spawn a Source node that reads or writes that property. | documented |
| 6 | Field interfacing (Drive) | Spawn a Drive node to continuously and locally write a value to the held field. | documented |
| 7 | Field interfacing (Reference) | Spawn a Reference node to get a reference to the field's value, needed by nodes such as Tween Value. | documented |
| 8 | Packing ProtoFlux | Hold Secondary to select a group of nodes (light blue selection, moves as one), make an empty slot, grab the slot so its name is above the tool and choose Pack Into; packed flux still works, hides its visuals and gains some optimizations. | documented |
| 9 | Unpacking ProtoFlux | Grab the packed slot with the ProtoFlux Tool equipped and choose the unpack option in the context menu. | documented |
| 10 | Data Model Store | Generic variable whose value syncs to all users on write; most simple scripts can use only these, but overuse impacts performance. | documented |
| 11 | Store | Variable similar to standard variables in most languages; not synced over the network, which removes sync overhead but risks desync. | documented |
| 12 | Local | Variable instanced per execution chain; concurrent executions each get a unique instance that is discarded when that execution ends. | documented |
| 13 | Optimizing Protoflux page | Dedicated page for ProtoFlux performance tuning. | documented (separate page) |
| 14 | Open source core | Parts of ProtoFlux are open sourced, currently limited to the core library/VM at github.com/Yellow-Dog-Man/ProtoFlux. | documented |

Rows: 14

### Context (https://wiki.resonite.com/Context)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Context concept | The context of a node group determines how control flow is handled, which concepts the ProtoFlux is aware of, and how it interacts with FrooxEngine. | documented |
| 2 | ExecutionContext | The one baseline context; mirrors imperative programming; establishes impulses, async control flow, and writes to ProtoFlux value stores (Local, Store); all ProtoFlux currently runs under it. | documented |
| 3 | FrooxEngineContext | Extension of ExecutionContext aware of FrooxEngine; allows drives and writes to IField fields and knows the local user, IWorldElements, the world and the session. | documented |
| 4 | Future contexts | A state machine context, an audio DSP context and a shader context are expected in the future. | planned |

Rows: 4

### Impulses (https://wiki.resonite.com/Impulses)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Impulses (calls) | Discrete actions in the ExecutionContext; action nodes have a Call input (*) and a Next output to continue the chain, like imperative programming. | documented |
| 2 | Input pull model | On receiving an impulse, an action node evaluates all its non-impulse inputs, which pull their own inputs recursively until the source value is reached. | documented |
| 3 | Local runtime default | Impulses run locally by default; actions touching the data model (writing a non-driven synced field, managing slots, setting non-driven dynamic variables) get synced across users. | documented |
| 4 | LocalUser node | Evaluates to the user executing the context; the value can be written and read later. | documented |
| 5 | Call Input creation | Drag out an impulse input and press secondary to create a Call Input entry point. | documented |
| 6 | Event impulse sources | Impulse chains can start from events: dynamic impulses, button events, fire on events (Fire On True etc.), and world/item events (Category:ProtoFlux:Flow:Events). | documented |
| 7 | Impulse context carrying | An impulse is attached to a specific ExecutionContext instance; locals and action node outputs travel with it, are inaccessible outside that context, are kept passing through the same node group, and are lost when execution disconnects to a different node group. | documented |
| 8 | Non-async impulse flow | Runs entirely within one engine update, halting the engine until done; only the state difference between start and end of the update syncs, so intermediate changes (duplicate then remove slots) send nothing. | documented |
| 9 | Async impulse flow | Required for actions that can take multiple updates, otherwise the chain raises an exception and refuses to execute; ProtoFlux's coroutine mechanism; preserves locals and outputs across updates. | documented |
| 10 | Delay node | Explicitly suspends an async chain and shares the same context across its OnTriggered and Next chains. | documented |
| 11 | Play One Shot And Wait | Implicitly waits for an action to complete before resuming execution. | documented |
| 12 | Start Async Task | Starts an async chain from a normal chain by branching a new ExecutionContext at OnTriggered; values are duplicated into the new context and the two contexts no longer affect each other, unlike other async nodes which share context. | documented |
| 13 | Async for heavy processing | Spread heavy processing across frames with async flow to prevent a massive framerate hitch at the cost of taking slightly longer. | documented |

Rows: 13

### Dynamic impulses (https://wiki.resonite.com/Dynamic_impulses)

Page carries a Stub template.

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Dynamic impulses | Let impulses travel to other ProtoFlux programs anywhere in the world so large programs can be built from simple pieces; an implementation of multicast function calls similar in spirit to C# multicast delegates. | documented |
| 2 | Dynamic Impulse Receiver | Takes a string tag and optionally a typed value; fires only when a trigger with a matching tag and datatype pulses it; a receiver with no type only fires from typeless triggers. | documented |
| 3 | Dynamic Impulse Trigger | Takes a target slot, a tag, and optionally a value; pulses every matching receiver under the target hierarchy; frequent pulsing is ill-advised because the whole hierarchy is scanned on every pulse. | documented |
| 4 | TargetHierarchy parenting note | The slot receiving the impulse must be parented under the TargetHierarchy slot, which can be achieved by packing the ProtoFlux at least once. | documented |
| 5 | With Data variants | Dynamic Impulse Trigger With Data and Dynamic Impulse Receiver With Data carry a single value or reference from trigger to receiver. | documented |
| 6 | Button component trigger variants | Component versions trigger ProtoFlux like the nodes: ButtonDynamicImpulseTrigger, ButtonDynamicImpulseTriggerWithReference<T>, ButtonDynamicImpulseTriggerWithValue<T>, plus alt versions for sending data. | documented |
| 7 | Instant ordered execution | Dynamic impulses are instant; context of the triggering impulse (such as a collision collider) is available to receivers; with several receivers they run in order and never simultaneously; an infinite loop eventually breaks the involved nodes. | documented |
| 8 | ASync Dynamic Impulse Trigger | When pulsed, awaits each ASync Dynamic Impulse Receiver it finds in depth first order; the Next output fires only after every receiver has finished; no cross-talk: async receivers respond only to async triggers and sync receivers only to sync triggers. | documented |
| 9 | Tag matching examples | Triggers reach all receivers with the matching tag; receivers fire one after another (execution order currently based on hierarchy). | documented |
| 10 | Type overloading | Receivers fire only for the exact type; subtypes cannot trigger supertypes (a string cannot trigger an object receiver). | documented |
| 11 | Value payload behavior | The trigger's value input is evaluated once as the payload; changes to the input afterward are not reflected; the payload is available only while the receiver's OnTriggered chain executes. | documented |

Rows: 11

### Component (https://wiki.resonite.com/Component)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Component | Something attached to a Slot to add functionality; without components slots would be points in a void; components are behind almost every feature in Resonite. | documented |
| 2 | Component categories | Components are organized in categories that match the game; the full list is Category:Components. | documented |
| 3 | Fields (IField) | Components contain IField fields storing data for configuration, internal operation and output. | documented |
| 4 | persistent field | Built-in Bool field on every component; when false the component is not saved, for example to the Inventory. | documented |
| 5 | UpdateOrder field | Built-in Int field controlling the component's update order relative to all other components in the world; has no effect on components that do not use the common updating system. | documented |
| 6 | Enabled field | Built-in Bool field; disabled components should generally do nothing, but not all components respect this property. | documented |
| 7 | Scene Inspector manipulation | Create, destroy and edit components and their fields; grabbing a component by the header and moving it to another inspector offers move or duplicate to the new slot; many components expose custom inspector buttons. | documented |
| 8 | ProtoFlux component interaction limits | ProtoFlux can destroy (DestroyComponent) or duplicate (DuplicateComponent) referenced components, but cannot access fields without a direct reference, cannot create components on a slot, and cannot list components without a reference to the Components WorkerBag (GitHub issue 57). | documented (limited) |
| 9 | Ref Hacking access warning | Accessing component fields through Ref Hacking is highly advised against because it is unsupported and can break at any time. | documented (unsupported) |

Rows: 9

### Button events (https://wiki.resonite.com/Button_events)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Button events system | Generalized event system for buttons: sender components trigger corresponding receiver components on a single target slot, usually the same slot; events do not traverse hierarchies the way dynamic impulses do. | documented |
| 2 | Hover event types | Hover Enter, Hover Stay, Hover Leave; receivers implement IButtonHoverReceiver. | documented |
| 3 | Press event types | Pressed, Pressing, Released; receivers implement IButtonPressReceiver. | documented |
| 4 | Execution order warning | The order of multiple button event receivers on the same slot is not defined because component order is not defined; use ProtoFlux when order matters. | documented |
| 5 | Button event data | Each event carries Source (Component), Global Press Point (Float3), Local Press Point (Float2), and Normalized Press Point (Float2). | documented |
| 6 | Button (Component) | Sender supporting both hover and press events. | documented |
| 7 | ButtonHoverEventRelay (Component) | Relays hover events only, to a specifiable slot instead of its own. | documented |
| 8 | ButtonPressEventRelay (Component) | Relays press events only, to a specifiable slot instead of its own. | documented |
| 9 | LegacyButton (Component) | Press-event sender that only supports Pressed and Released, not Pressing. | documented (legacy naming) |
| 10 | PhysicalButton (Component) | Press-event sender. | documented |
| 11 | TouchButton (Component) | Press-event sender. | documented |
| 12 | Hover and press receivers | Components receiving both event categories: ButtonAudioClipPlayer, ButtonDynamicImpulseTrigger, ButtonDynamicImpulseTriggerWithReference<T>, ButtonDynamicImpulseTriggerWithValue<T>, ButtonLoopSet, ButtonPlaybackAction, ContextMenuItem, ContextMenuItemSource (proxies all events it receives via IButton), WorldThumbnailItem. | documented |
| 13 | Hover-only receivers | ButtonHoverEventRelay, ButtonHoverRelay, Perspective360Panner. | documented |
| 14 | Press-only receivers | AudioStreamSpawner, AvatarCreatorSpawner, ButtonActionTrigger, ButtonAudioDeviceSet, ButtonClipboardCopyText, ButtonDelegateRelay<T>, ButtonDestroy, ButtonEditColorX, ButtonEnumShift<T>, ButtonOpenHome, ButtonParentUnderUser, ButtonPlaybackSeeker, ButtonReferenceCycle<T>, ButtonReferenceSet<T>, ButtonRefRelay<T>, ButtonRelay<T>, ButtonRelay, ButtonStringAppend, ButtonStringErase, ButtonToggle, ButtonUserProfileIconSet, ButtonValueCycle<T>, ButtonValueSet<T>, ButtonValueShift<T>, ButtonWorldLink, ContactLink, ContextMenuSubmenu, DataPreset, FileSystemItem, FullBodyCalibratorSpawner, GenericModalDialogSpawner<T>, GenericUserspaceDialogSpawner<T>, Hyperlink, InspectorMemberActions, InteractiveCameraSpawner, InventoryItemUI, RadiantDashButton, SlotRecord, Checkbox, Expander, Radio, TextField, VirtualCloseKey, VirtualKey, VirtualModifierKey, VirtualMultiKey, VirtualShift, WorldCloseAction. | documented |
| 15 | Button Events (ProtoFlux node) | Lets ProtoFlux respond to button events; recommended over polling IsPressed with Fire On True. | documented |

Rows: 15

### Pages that were missing, redirects, or unclear

Redirects found among the provided files; every target was present locally, so no online fetches were needed:

- pages/Slot_Count.wiki is a #REDIRECT to Slot count (pages2/Slot_count.wiki).
- pages/Networking_Information.wiki is a #REDIRECT to Networking information (pages2/Networking_information.wiki).
- pages/Avatar_creation.wiki is a #REDIRECT to Tutorial:Avatar creation (pages2/Tutorial_Avatar_creation.wiki).
- pages2/Materials.wiki is a #REDIRECT to Material (pages/Material.wiki).
- pages/Custom_Shaders.wiki is a #REDIRECT to Custom shaders (pages2/Custom_shaders.wiki).
- pages/Value_types.wiki is a #REDIRECT to Value type (pages2/Value_type.wiki).
- pages/Reference_types.wiki is a #REDIRECT to Reference type (pages2/Reference_type.wiki).

Missing or unclear items:

- Tips & tricks: the Asset Tips section exists but contains no content; the General Tips section is also empty. The page carries a Stub template.
- Gestures: example circuits are missing (Stub templates), and the page only covers facial expressions, not hand/body gesture recognition as a named feature set.
- Making Modular Content: three method sections (Heuristics Method, Reading Variables With ProtoFlux Method, Running Code On Spawn Method) are empty stubs; the page carries an under construction warning.
- Material, Texture2D, Component:DynamicBoneChain, Dynamic impulses are Stub pages; their content is shorter than typical wiki pages but everything present was captured.
- Dynamic impulses page cites "GitHub Issue #5485" for QUIC progress in Networking information while the link text says issue 5458; the numbers conflict on the wiki page itself.
- Optimization guidelines QUIC/additional pages it links to (Texture compression, Culling, Optimizing Protoflux, Linkage, ContinuouslyChanging) are outside this part A page set and were not read.
- The members summary file contains no type_ line with members for delegate types (category count 0), so no delegate types are listed on the wiki categories.

Total feature rows in this file: 4 + 39 + 48 + 14 + 7 + 21 + 6 + 21 + 26 + 6 + 29 + 10 + 6 + 8 + 17 + 7 + 9 + 6 + 5 + 14 + 4 + 13 + 11 + 9 + 15 = 355.


---

## Part B: complex features, tools, UI (Resonite wiki inventory)

All facts come from the Resonite wiki raw wikitext downloaded from https://wiki.resonite.com. Pages marked "(fetched)" were downloaded separately because the page in the set was a stub or redirect. Quotes are short phrases from the wiki.

### Dynamic variables
Page: Dynamic variables, https://wiki.resonite.com/Dynamic_variables

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Dynamic variables (dynvars) | Stores arbitrary, scoped data under slot hierarchies with arbitrary names, "akin to that of an associative array". Used for "global" values that can be changed on an object. | documented |
| 2 | DynamicVariableSpace (variable space) | Component added to a slot; the slot and all its children become part of the named variable space. | documented |
| 3 | Multiple spaces per slot | A slot can be part of multiple spaces at once. Spaces are not nested with respect to parent spaces, so unique space names are advised. | documented |
| 4 | DynamicValueVariable | Component that stores a variable of any value type (int, string, float3, etc.) in a space. | documented |
| 5 | DynamicReferenceVariable | Component that stores a variable of any reference type (Slot, User, etc.). | documented |
| 6 | DynamicTypeVariable | Component that stores a variable of the Type type. | documented |
| 7 | DynamicField | "Transforms" an existing IField (value type field) on a component into a dynamic variable by dragging the field into TargetField. | documented |
| 8 | DynamicReference | Same as DynamicField but for reference type fields. | documented |
| 9 | DynamicTypeField | Same as DynamicField but for fields of the Type type. | documented |
| 10 | Naming restrictions | Names must not contain symbols, punctuation, or whitespace, except period, underscore, space, and hyphen. Variables with the same name in one space coexist if their types differ; same type means they sync together. | documented |
| 11 | Binding | A variable component traverses up the slot hierarchy to find a space to bind to, and rebinds every time any part of the component changes. Unbound variables are not accessible outside the component, "essentially reducing to a glorified ValueField". | documented |
| 12 | Direct vs indirect binding | VariableName binds indirectly to the first space without OnlyDirectBinding; VariableSpaceName/VariableName binds directly to the first space matching that name. Direct binding "is preferred for clarity". | documented |
| 13 | OnlyDirectBinding | Space flag that rejects indirect binding, which "can prevent misbindings and catch errors earlier". | documented |
| 14 | Binding delay warning | Newly created reference variables, deleted variables, renamed variables or spaces, duplicated slots, and reparenting under a new space may not bind instantly and need a Delay Updates of 2 or more updates (GitHub issues 1394, 2717, 1690). | documented (known issues) |
| 15 | Read Dynamic Variable (ProtoFlux node) | Reads a dynamic variable from any Source slot by path; marked ContinuouslyChanging. Required when the name is only known at runtime or the space is outside the node's own hierarchy. | documented |
| 16 | Dynamic Variable Input (ProtoFlux node) | Uses a Global for the path and binds to spaces in the slot hierarchy it exists in; preferred and "more efficient" than Read Dynamic Variable for constant names in the same space. | documented |
| 17 | Write Dynamic Variable / Write Or Create Dynamic Variable (ProtoFlux nodes) | Recommended write paths. The first writes existing variables, the second creates the variable if it does not exist. Direct field writes incur a 1 frame propagation delay, so they are not recommended. | documented |
| 18 | DynamicValueVariableDriver / DynamicReferenceVariableDriver | Components that drive target fields from the value of a dynamic variable; "recommended over traditional methods of driving by virtue of its flexibility and compactness". | documented |
| 19 | Driving caution | All instances of the same variable in a space must be driven by the same value, otherwise "clients will fight over which value is the 'true' value" causing inconsistent behavior and network traffic. | documented |
| 20 | Default space: World | Exists under the Root of any created world, marked OnlyDirectBinding. Used by BeatLink and the Redprint manager. | documented |
| 21 | Default space: User | Exists under every user's User Root Slot, marked OnlyDirectBinding. Lets outside objects read and write standardized avatar variables. | documented |
| 22 | Default space: Dash | Exists under the slot containing the UserspaceRadiantDash component in userspace. | documented |
| 23 | Namespace best practice | Periods pseudo-isolate systems, e.g. User/Avatar.Systems.Grabbable.Enabled, User/Avatar.Blendshapes.Blep.MaxClamp. | documented |
| 24 | Related systems | Dynamic Impulses are the analogous concept for impulses; Cloud Variables are variables stored on the cloud and accessible everywhere. | documented |

### Cloud variables
Page: Cloud variables, https://wiki.resonite.com/Cloud_variables

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Cloud variables | Variables that persist across worlds; synced "between sessions, worlds and even your Resonite dash". Addressed by path and user/group ownership instead of hierarchy. | documented |
| 2 | Definitions | A definition is the schema: path/name, data type, permissions, default value. Default value format comes from the To String node output with spaces removed (e.g. ColorX "[1;1.23;0;1;sRGB]"). | documented |
| 3 | Values | The actual value per user; each definition holds one value per owner ID (user or, for group definitions, group). | documented |
| 4 | Group registration benefits | Definitions registered against a group get higher limits and additional permission capabilities. | documented |
| 5 | Omitted-setting defaults | Read/write permissions default to variable_owner, list permission defaults to definition_owner, and an unspecified default value is the C# default for the type. | documented |
| 6 | Caching and latency | "Variable definitions are heavily cached and will typically take several minutes to update." Reads and writes are buffered, batched, and cached. | documented |
| 7 | Cross-session sync limitation | Cloud variables are not synchronized in real time across sessions on different hosts; sessions on the same host/user sync in real time. The plan is full real-time sync "by integrating SignalR into the Resonite cloud infrastructure". | documented (limitation, fix planned) |
| 8 | Definition limits | A user can own up to 256 unique definitions; a group can own 8192. Values per definition are unlimited. Cloud variables "do not take up any storage". | documented |
| 9 | ProtoFlux rate limit | Read/write triggered by an impulse happens immediately, "up to 30 times a minute". Safe-context restrictions still apply to where nodes may read or write. | documented |
| 10 | Component update schedule | Cloud variable components refresh on a schedule: reads every 5 minutes, writes buffered and sent every 30 seconds; the most recent value wins if changes are faster. | documented |
| 11 | Supported data types | bool, bool2-4; float, float2-4, float2x2/3x3/4x4; int, int2-4; long, long2-4; double, double2-4, double2x2/3x3/4x4; uint, uint2-4; ulong, ulong2-4; short, ushort; byte, sbyte; floatq; doubleq; color; datetime; timespan; decimal; enum; string; uri. "Reference data types are not supported as references only work within one defined world/session." | documented |
| 12 | String length limit | Format string:<max_length>. Default length 256 characters, maximum 8192, applies to user and group variables. | documented |
| 13 | Enum support | Enum types sync by defining the variable as string, then using components/nodes with the DataType set to the enum (e.g. CloudValueField<ShadowType>). | documented |
| 14 | Changing data types | Allowed, "however already stored values are not affected". | documented |
| 15 | Action permissions | read, write, list, and all. Multiple actions can be set comma-separated. | documented |
| 16 | Permission: anyone | Anyone can read/write values everywhere. Recommended for reading public variables, not for writes. "Cannot be used with write permissions on User owned definitions." | documented |
| 17 | Permission: definition_owner_only(_unsafe) | Only the definer can read/write their own singular value. The non-unsafe variant works in userspace/safe contexts only; unsafe works everywhere. Not usable for list. | documented |
| 18 | Permission: variable_owner(_unsafe) | Each value owner can read/write their own value only; the definition owner cannot read/write other people's values. Safe-context or everywhere variant. Not usable for list. | documented |
| 19 | Permission: definition_owner_only_contacts(_unsafe) | User definitions only: definer can read/write values for accepted contacts. Safe-context or everywhere variant. | documented |
| 20 | Permission: variable_owner_only_contacts(_unsafe) | User definitions only: contacts of the definer can read/write their own value. Safe-context or everywhere variant. | documented |
| 21 | Permission: definition_owner(_unsafe) | Group definitions only: only the group that defined the variable can read/write it. | documented |
| 22 | List permission restriction | list only accepts anyone (group definitions only), definition_owner, or definition_owner_unsafe. | documented |
| 23 | Safe contexts | In worlds anyone can observe or manipulate what you do (unsafe). In userspace "no one can see or modify what you're doing" (safe). | documented |
| 24 | Creation commands | /createUserVar, /setUserVarType, /setUserVarDefaultValue, /setUserVarPerms, one-line /createUserVar with type, default, and read/write/list perms; group equivalents (/createGroupVar etc.) sent to the Resonite Bot contact. | documented |
| 25 | Reading commands | /getUserVar, /getUserVarValue, /listUserVars (requires list permission), /getGroupVar, /getGroupVarValue, /listGroupVars. | documented |
| 26 | Writing commands | /setUserVarValue, /setGroupVarValue; complex values quoted, float3 as [1; 0; 1], colors as [1;0;0;1]. | documented |
| 27 | Deleting definitions | /deleteUserVar and /deleteGroupVar delete the definition and all values. Deletion takes "around 30 minutes" to fully execute. /deleteGroupVar is "Currently broken" (GitHub issue #537). | documented (bug) |
| 28 | Cloud variable components | ActiveUserCloudField, ActiveUserCloudValueVariable, CloudValueField, CloudValueVariable, CloudValueVariableDriver: bind cloud variables to fields, with OwnerId overrides (ActiveUser variants use the local user). | documented |
| 29 | Cloud variable ProtoFlux nodes | Write Cloud Variable and Read Cloud Variable: write/read the variable for a specified owner on impulse. | documented |
| 30 | Headless roles via cloud variable | "roleCloudVariable" config parameter names a string cloud variable that assigns session roles per user; definition_owner permission strongly recommended so users cannot override their roles. Not available in the in-game UI. | documented |
| 31 | allowUserCloudVariable | Bool cloud variable; true allows a user to join regardless of MaxUsers and even if the session is private (with a link). "This option take precedence over all other checks." Equivalent to sending an invite. | documented |
| 32 | denyUserCloudVariable | Bool cloud variable; true denies a user access, also taking "precedence over all other checks". | documented |
| 33 | requiredUserJoinCloudVariable | Bool cloud variable checked at join; does NOT bypass other checks (a full session still rejects). With requiredUserJoinCloudVariableDenyMessage, a single custom denial message is sent. The pair cannot be combined with other access controls. Aimed at registration-gated events. | documented |
| 34 | Default favorites variables | G-Resonite.Favorites.* store a Uri each for the user's favorite audio player, audio stream controller, avatar, camera, home, keyboard, nameplate, notice display, progress bar, text display, url display, video player, and world loading indicator. | documented |
| 35 | Cloud home variables | G-Resonite.CloudHome.*: FeaturedPanel.BackgroundImage, AvatarPanel.AvatarWorldList, FeaturedPanel.WorldCredit/WorldLink/WorldName, HasVisited. | documented |
| 36 | User settings variables | G-Resonite.UserSettings.*: Accessibility.ReducedMotion, Color.Enabled/Primary/Secondary/Tertiary, ColorPicker.LastOpenedTab and Swatch1-6. | documented |
| 37 | Legacy variables | G-Resonite.cloud_home.current, common_avatar.current, interactive_camera.current, virtual_keyboard.current, CustomUserColor: superseded by Favorites/UserSettings variables. | documented (superseded) |
| 38 | Test variables | G-Resonite.test.*: predefined variables of many types (byte, color, float family, int, enum, strings of 8/256/8192 chars, permission demos) for users to test with. | documented |
| 39 | Page completeness | The page carries two stub markers; limits "are subject to change". | documented (page marked as stub) |

### Collections
Page: Collections, https://wiki.resonite.com/Collections

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Collections | C#'s name for arrays, lists, dictionaries and bags. "Full collection support is as yet to be implemented." Many types became generally accessible in ProtoFlux in version 2026.8.26.1047 ("Collections Part 1"). | documented (partially implemented) |
| 2 | Sync* types | Types starting with Sync interact with and are synchronized over the network as part of the data model. | documented |
| 3 | IReadOnlyList / IReadOnlyCollection | Read-only collection interfaces that access data from elsewhere and cannot be modified through this interface. | documented |
| 4 | Dummy type | A filler type for node search fields that can then be overloaded to the wanted generic type. | documented |
| 5 | List | Indexed collection (index 0 to Count-1) of any data type; items can be added/removed (GetAt, InsertAt). Each element is a Sync object that can be referenced, sourced, or driven, which costs per-item overhead; "Arrays are the preferred option when working with value types". ISyncList merges concurrent writes from multiple users when values do not conflict. | documented |
| 6 | SyncArray (Array) | Stores only DataModel value types. Individual values have no identity: they cannot be referenced, sourced, or driven, which makes them memory efficient. Grows by doubling and copying. Conflict handling is atomic: on concurrent writes only one whole version propagates. Used by RawMesh and LineGraphMesh. | documented |
| 7 | Dictionary | Unique key/value pairs; keys can be references or values, one null key allowed (not Nullable keys). Accessed with GetKey, iterated with ForEach and UnpackKeyValuePair. SyncDictionary implementation is limited to value-type keys; int/uint keys allow sparse storage (e.g. index 10000 without allocating 10000 slots). Add/remove conflicts: only one user's addition/removal set is accepted at a time (last editor wins); values conflict individually. | documented |
| 8 | Bag | Unordered collection allowing duplicates. SyncBag is internally a dictionary keyed by RefID, so duplicates stay unique. WorkerBag backs every slot's component list. | documented |
| 9 | Value storage components | Component:ValueList, ValueArray, ValueDictionary store values in a Values field. | documented |
| 10 | Reference storage components | Component:ReferenceList and ReferenceDictionary store references in a References field. | documented |
| 11 | Type storage components | Component:TypeList and TypeDictionary store types in a Types field. | documented |
| 12 | Multiplexers | ValueMultiplexer, ReferenceMultiplexer, AssetMultiplexer hold a list and drive their Target with the item at Index. | documented |
| 13 | Collections without storage components | SyncAssetList (AssetMultiplexer, FontChain), SyncDelegateList (CharacterEventTrigger triggers), SyncRelayList (LODGroup Renderers), AutoSyncRefList (Camera SelectiveRender/ExcludeRender), SyncList (Animator Fields), SyncDictionary (LocaleStringDriver arguments), SyncBag (ValueUserOverride), WorkerBag (every slot). | documented |
| 14 | Generic node search | Correct node variants are found by typing generic type names (e.g. GetObjectWithValueKey<SyncRefDictionary<BodyNode,Slot>,BodyNode,Slot>); the hover output of the FluxTool names the collection type. | documented |
| 15 | Dictionary add variants | AddValueWithObjectKey, AddObjectWithObjectKey, AddObjectWithValueKey, AddValueWithValueKey cover the four value/reference key-and-value combinations. | documented |
| 16 | ProtoFlux collection nodes added in 2026.8.26.1047 | ForEach, ForEachWithIndex, AsyncForEach, AsyncForEachWithIndex, Add, Contains (element/key), GetAt/GetKey, SetAt/SetKey, IndexOf, InsertAt, Remove/RemoveKey, RemoveAt, Count, Clear, IsReadOnly, UnpackKeyValuePair; SplitString/JoinString work on string collections; Users and RaycastAll output collections; EnumValues returns a read-only list. | documented |
| 17 | Later additions | 2026.8.27.1059: ValueList, ValueArray, ValueDictionary, ReferenceDictionary components, RemoveAll; 2026.9.8.1049: CharsToString via IEnumerable<char>, TypeList and TypeDictionary components. | documented |
| 18 | ProtoFlux allocation limitation | You cannot create/allocate new collections in the network-synced data model store directly with ProtoFlux. Workarounds: Write with Local/Store for context-local use, or pre-allocate with components. | documented (limitation) |
| 19 | Inspector editing | "Editing collections directly through the inspector is still largely unimplemented." | documented (limitation) |
| 20 | Types not yet exposed | SyncDictionary (GitHub #7025; SyncRefDictionary is accessible), structs and classes/components (GitHub #7055), bags (GitHub #7008). | documented (limitation) |

### Plugins
Page: Plugins, https://wiki.resonite.com/Plugins

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Plugins | "A plugin is a compiled Assembly / DLL written in C# that can be loaded into Resonite at runtime with a launch argument." In-session programming otherwise requires ProtoFlux. | documented |
| 2 | -LoadAssembly <path> | Command line argument that loads additional assemblies/DLLs at launch. | documented |
| 3 | Data model compatibility rule | "If you use plugins that modify the Data model, other players will not be able to join sessions you host with them active, unless they have the same version of each applicable plugin." | documented (compatibility limit) |
| 4 | Distribution | "There is no built-in distribution system. You are in charge of distribution." | documented (limitation) |
| 5 | Build stability | Plugins "may break in between builds of Resonite and therefore require frequent updates". | documented (limitation) |
| 6 | Plugin guidelines | Plugins must not enable bypassing the Guidelines (asset theft, harassment) and should follow "Do No Harm". | documented |
| 7 | Recommended plugin uses | Third party hardware or devices (though WebSockets, OSC, or HTTP requests may suffice), research/science applications, and automation such as batch processing of assets or data. Everything else should use ProtoFlux or components. | documented |
| 8 | Open source plugins listed | Project Obsidian, ResoniteModLoader, ResoniteBeyond2eDriver (BigScreen Beyond 2e eye/face tracking driver). | documented |

### Connecting Resonite to other applications
Page: Connecting Resonite to other applications, https://wiki.resonite.com/Connecting_Resonite_to_other_applications

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | HTTP integration | ProtoFlux:GET String and ProtoFlux:POST String talk to "any HTTP capable webserver, API or system". | documented |
| 2 | WebSocket integration | ProtoFlux WebSocket capabilities for real-time communication with any WebSocket capable server. | documented |
| 3 | OSC integration | Listed on the same page as the third supported protocol. See the OSC section below. | documented |
| 4 | No JSON or collection parsing | "Resonite does not support JSON or Collections/Arrays so you will have to handle parsing these yourself within ProtoFlux." (The Collections page adds general collection support from 2026.8.26.1047; this page's wording predates or ignores that.) | documented (page-level statement) |
| 5 | Other protocols over WebSockets | Users tunnel other protocols inside WebSocket messages; examples given are DMX and MIDI. | documented |
| 6 | WebSocket / HTTP proxy | WebSocket or HTTP used as a proxy to reach devices; user examples: heart rate sensors, calendars, "complex APIs that needed simplifying". | documented |
| 7 | Plugins | Full C# implementation control; users without the same plugins cannot join your sessions. | documented |
| 8 | No authentication | As of version 2024.4.26.1258, "HTTP requests and websockets cannot be authenticated. (Userinfo in URIs like https://user:password@host/ will be ignored!)". | documented (security limit) |
| 9 | Open world model | "Without a permission system the World Model is open to everyone. With enough effort any user can read local values and trigger ProtoFlux of another." Payments, passwords, or personal information are not recommended. | documented (security limit) |
| 10 | Host access consent | Users can block or allow specific domain names and servers. Builders must use the Is Host Access Allowed and Request Host Access nodes to check and request access, "specify a logical reason", and fail gracefully with a clear message when blocked. | documented |
| 11 | Request ownership | Connections are made from a user: "a single user is in charge of running that request". Builders must ensure the correct user runs requests and not more than one user. | documented |
| 12 | Protocol choice guidance | "Only use WebSockets if you need real time communication"; HTTP is advised for plain request/response because WebSockets add overhead for servers and clients. | documented |

### OAuth
Page: OAuth, https://wiki.resonite.com/OAuth

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Resonite OAuth | Open standard (RFC 6749) letting other internet applications access your Resonite account details without your password, with a "consent based" grant step. | documented ("very early stages") |
| 2 | Application registration | Only by manual approval: email business@yellowdogman.com with your name, reason, application name, and an OAuth callback/redirect URL. "We're unable to accept all requests"; case by case. | documented |
| 3 | In-Resonite use not possible | "There are currently no Resonite Components, Protoflux nodes or other in-Resonite elements that support OAuth." ProtoFlux cannot handle it manually because of the redirection URL requirement. | documented |
| 4 | Outbound only | Resonite OAuth lets other services connect to your Resonite account, not the other way around; it cannot log you into Google/Facebook/Dropbox. | documented |
| 5 | Authorization Code flow | User authenticates with your app, is redirected to Resonite's authorize endpoint, logs in, grants consent, and is redirected back with an authorization code exchanged for an access token on your server. Requires a webserver. | documented |
| 6 | Endpoints | Flow text names https://auth.resonite.com/connect/authorize; the endpoints list names https://account.resonite.com/connect/authorize and https://account.resonite.com/connect/token; header Authorization: Bearer [token]. The page itself is inconsistent about the authorize host. | documented (internal discrepancy) |
| 7 | Scopes | profile (username, profile image etc.), email (email in profile response), offline_access (access while offline, needed to "remember" logins). | documented |
| 8 | Profile endpoint | GET https://account.resonite.com/api/user/profile with the bearer token returns "a standard Resonite User Profile in JSON Format"; requires the profile scope. The only documented endpoint; "these endpoints may increase in the future". | documented |
| 9 | Future scenarios | Event registration, third party account management utilities, profile/inventory management from outside. "None of these applications exist, these are just examples." | documented (planned) |

### Universes
Page: Universes, https://wiki.resonite.com/Universes

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Universes | Separate your Resonite sessions from the regular population: users outside your universe cannot see your sessions, and members cannot see other universes or the regular session list. | documented ("primarily a Business/Commercial feature"; regular users usually cannot use it) |
| 2 | Use cases | Education, business and government, research. | documented |
| 3 | Tiers | Universe, Universe Plus (private universe + branding), Universe Pro (enterprise). Pricing is custom ($$ to $$$$$ symbols only, via contact form). | documented |
| 4 | Private sessions | Available on all tiers including regular Resonite. | documented |
| 5 | Headless access | Regular Resonite needs a subscription; included in all universe tiers. | documented |
| 6 | SAML login | Available on all tiers including regular Resonite. | documented |
| 7 | Customized home world, default tools, default avatars | Available from Universe Plus; not on regular Resonite or base Universe. | documented |
| 8 | Customized default settings | Planned for all universe tiers; not available yet. | planned |
| 9 | Customized & branded executable | Executable name, icon, splash screen branding from Universe Plus. | documented |
| 10 | Public universe assets and cross universe asset sharing | Available on regular Resonite, Universe, Universe Plus; not available on Universe Pro. | documented |
| 11 | Private universe sessions | Available from the Universe tier. | documented |
| 12 | Cross universe session joining | Planned for regular Resonite, Universe, and Universe Plus; not available on Pro. | planned |
| 13 | On premise / private cloud | Universe Pro only. | documented |
| 14 | Batch account creation, group management, account monitoring | Universe Pro only; planned for Universe Plus. | documented / planned |
| 15 | Asset / world / item access control | Planned for Universe, Universe Plus, and Universe Pro. | planned |
| 16 | Join private sessions from browser | Planned for all tiers. | planned |
| 17 | Pinned versions | Available from Universe Plus; planned elsewhere. | documented / planned |
| 18 | UI customization set (Plus and above) | Executable name/icon/splash; default facet layouts for signed-in and anonymous users; indicator designs for world loading, model import, and "any other UI that supports Entity Interfaces" (world loading progress, audio player, audio stream, video player, progress bar, nameplate, color dialog, notice display, text display, hyperlink display, document); world browser layout and filters (e.g. remove/add filters); default home (cloud home off, local home customized). | documented |
| 19 | Universe properties | Name (customizable, subject to branding guidelines), ID (fixed, generated by the team), primary group (usually created at setup using the universe name). | documented |
| 20 | Branding asset requirements | EXE icon PNG 256x256; splash screen PNG 16:9, 1080p or larger recommended, transparent background; an SVG template is provided. | documented |
| 21 | Joining a universe | Set "universeId" in a Startup Config File; recommended to combine -EngineConfig command line argument with per-audience config files and desktop shortcuts. | documented |

### OSC
Page: OSC, https://wiki.resonite.com/OSC

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | OSC (Open Sound Control) | Content format for software/hardware data exchange; Resonite transfers packets over UDP. In Resonite it is used for haptics, face and eye tracking, and macro pads/shortcut pads. | documented |
| 2 | Third-party requirement | OSC requires third-party applications outside Resonite to send/receive data; the wiki warns they "can potentially contain malware". | documented |
| 3 | Receiving prerequisites | An open port on the computer running Resonite, its IP address, and a sending device/application. Resonite "will take ownership of the given port number"; pick an unused port. | documented |
| 4 | Sending prerequisites | An OSC server reachable by Resonite on the internet or LAN. | documented |
| 5 | Component:OSC Receiver | Receives OSC data into Resonite. | documented |
| 6 | Component:OSC Sender | Sends OSC data out of Resonite. | documented |
| 7 | Component:OSC Value | Exposes an OSC value as a regular component field. | documented |
| 8 | Component:OSC Field | Stores an OSC value in another component's value field. | documented |
| 9 | Supported OSC data types | Float, Double, Int, Long, String, Color, ColorX (automatically converted to sRGB), DateTime, Byte. "Many OSC applications send data purely as floats." | documented |
| 10 | Multi-argument values | One path can carry multiple values like a vector; the ArgumentIndex member selects which one (example: /osc/rotation indexes 0/1/2 for pitch/yaw/roll). Message structure is up to the sender, so applications may send data differently. | documented |
| 11 | Compatible input tools | OSC Controller (phone sliders/buttons), Sensors2OSC (Android sensor data), Basic-OSC-Example (simple C# tester), ofxOscMidi (MIDI to OSC and OSC to MIDI). | documented |
| 12 | Compatible output devices | GigglePuck, a haptic device that vibrates in response to interactions. | documented |
| 13 | WebSocket alternative | The page notes Resonite also supports WebSocket, "both raw and via ResoniteLink", as an alternative for OSC. | documented |

### WebSocket
Page: WebSocket, https://wiki.resonite.com/WebSocket (local file was the "Websockets" redirect)
Supplemented with: Component:WebsocketClient, https://wiki.resonite.com/Component:WebsocketClient (fetched)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | WebSocket protocol support | Two-way communication channels over TCP with event-driven responses, so the client does not have to poll the server. "Resonite offers WebSocket support through ProtoFlux." | documented |
| 2 | Websocket Connect (ProtoFlux node) | Connects a WebSocket. | documented |
| 3 | Websocket Connection Events (ProtoFlux node) | Node for connection events. | documented |
| 4 | Websocket Text Message Sender (ProtoFlux node) | Sends text messages over the connection. | documented |
| 5 | Websocket Text Message Receiver (ProtoFlux node) | Receives text messages from the connection. | documented |
| 6 | Component:WebsocketClient | Stores connection state for the ProtoFlux nodes; "it only exists to store state, and does not function on its own". Fields: URL (ws:// or wss://), HandlingUser, AccessReason, ConnectRetryInterval, read-only IsConnected. | documented |
| 7 | HandlingUser choice | The user responsible for establishing the connection and transmitting data. Recommended assignment order: avatar wearer, a specifically defined expected user, the spawner, the interacting user, the session host. Do not pick a user who does not expect the connection; they may deny it. | documented |
| 8 | AccessReason | A descriptive string explaining why the connection request should be granted; should name the object attempting the connection so the user knows what is asking. | documented |
| 9 | Keepalive timeout | "The websocket times out and disconnects if the remote server does not send any traffic (including heartbeat messages) at least every 60 seconds"; servers must configure a keepalive interval for long-running connections. | documented (constraint) |
| 10 | Consent and auth limits | From the Connecting page: WebSocket connections need per-host user consent and cannot be authenticated. | documented |
| 11 | Troubleshooting page | Troubleshooting:Websockets exists for connection problems. | documented |

### HTTP
Page: HTTP, https://wiki.resonite.com/HTTP (stub)
Supplemented with: ProtoFlux:GETString and ProtoFlux:POSTString, https://wiki.resonite.com/ProtoFlux:GETString and https://wiki.resonite.com/ProtoFlux:POSTString (fetched; "GET String"/"POST String" redirect there)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | GET String (ProtoFlux node) | Sends an HTTP GET on trigger and decodes the response using the charset in the Content-Type header, defaulting to UTF-8. Inputs: async trigger and URL (Uri). Outputs: OnSent, OnResponse, OnError, OnDenied, StatusCode, Content (string). | documented |
| 2 | POST String (ProtoFlux node) | Same as GET String plus a String body and a MediaType input that "defaults to 'application/json'". | documented |
| 3 | No authorization | On both nodes: "Authorization - i.e. via BasicAuth - is currently not supported." | documented (security limit) |
| 4 | Text only | "This is not suitable for binary-transmission, as this node decodes the whole response as a human-readable string." | documented (constraint) |
| 5 | Consent outputs | OnDenied fires when the user processing the request denied the access prompt or denied the host in their settings; StatusCode is available during OnResponse, OnError, and OnDenied. | documented |
| 6 | Non-text fetching | For images and other resources use Asset Providers, for example Component:StaticTexture2D, rather than the string nodes. | documented |
| 7 | No JSON support | The Connecting page states JSON must be parsed by hand in ProtoFlux. | documented |

### Tools
Page: Tools, https://wiki.resonite.com/Tools

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Tools concept | "A tool can be really any object within Resonite that you use to achieve some goal." Official tools live in Resonite Essentials > Tools. | documented |
| 2 | Dev Tool | Inspect objects in the world and interact with their gizmos. | documented |
| 3 | ProtoFlux Tool | Create and edit ProtoFlux scripting to add advanced functionality. | documented |
| 4 | Material Tool | Extract, edit, and apply materials to meshes in the world. | documented |
| 5 | Component Clone Tool | Store components in a tool to be copied onto new slots as needed. | documented |
| 6 | Glue Tool | Glue items together under a common Grabbable parent or bake multiple meshes into a single mesh. | documented |
| 7 | Grabbable Setter Tool | Set and manipulate Grabbable properties of objects. | documented |
| 8 | Character Collider Setter Tool | Set and manipulate Collider properties of objects. | documented |
| 9 | Color Tool | Change color of objects. | documented |
| 10 | Camera Object Hider Tool | Hide specific objects from cameras. | documented |
| 11 | Mesh Visibility Tool | Change visibility of meshes. | documented |
| 12 | Object Slicer Tool | Create slicers to cut objects. | documented |
| 13 | Gaussian Splat Tool | Edit gaussian splats. | documented |
| 14 | Rig Mesh Transfer Tool | Transfer meshes between different armatures. | documented |
| 15 | Mesh Tool | Copy and edit meshes of objects. | documented |
| 16 | Rig Tool | Make armatures, auto weight-paint meshes, and set up IK solvers. | documented |
| 17 | Light Tool | Place light sources into the world. | documented |
| 18 | Microphone | Record your voice to create audio clips. | documented |
| 19 | Shape Tool | Create primitive shapes such as cubes and spheres. | documented |
| 20 | Geometry Line Brush | Draw strokes in 3D space. | documented |
| 21 | Mesh Plane Brush Tool | A mesh brush "that you can draw holes into the mesh you draw". | documented |
| 22 | Meter Tool | Measure distances in the world. | documented |
| 23 | Labeler Tool | Apply labels to objects. | documented |
| 24 | Controller Diagnostic Tool | Show diagnostic information for controllers. | documented |
| 25 | Equipping | Grab a tool, then context menu "Equip" (or grab with the laser and draw it fully in by holding back on that hand's joystick); the tool stays mounted to the hand. Dequip via the context menu. | documented |
| 26 | Tool context actions | While equipped, the context menu gains tool-specific actions, and the primary and secondary action buttons may gain new functions. | documented |
| 27 | Tool shelf | A plate on both wrists of most avatars; tools stored there for quick access by aiming an equipped tool at the shelf and hitting primary, or by physically placing the tool. | documented |
| 28 | Tool simulation (Component:ToolSimulator) | Tools "can be used not just by users but by programmatically using the ToolSimulator", so user items can drive tools like the Geometry Line Brush or a material tool without anyone equipping them. | documented |
| 29 | MultiTools | Tools combining "the features of two or more tools into a single, convenient, multi-purpose tool"; an official MultiTool combining all common tools is in Essentials > Tools > Misc. Built with Component:ToolMultiplexer. Community multitools "may be error-prone". | documented |
| 30 | Respack (custom tool) | Sets up avatars to work as a customizable avatar template within a Resonite Package. | documented |
| 31 | Module Snapping Tool (custom tool) | Snap together modular components. | documented |
| 32 | Procedural Vines Tool (custom tool) | Plants vines that grow out from a surface and appear to hang off edges. | documented |
| 33 | Asset Painter Tool (custom tool) | Places objects like a brush, with a template pool you can add to or remove from. | documented |
| 34 | Dynamic Reflection Probe System (custom tool) | Creates reflection probes using spherical harmonic global lighting, locally changed per user based on spatial variables. | documented |
| 35 | Slot Management Wizard (custom tool) | Wizard for duplicating and replacing slots within a designated parent slot, with renaming, for updating many objects at once (e.g. versioning). | documented |
| 36 | The Sun Gun (custom tool) | Controls the sun orientation and light intensity of the Dawn Skybox. | documented |
| 37 | Snapping ProtoFlux Tool (custom tool) | Modified ProtoFlux tool that snap-aligns nodes on an invisible global grid, with a node eraser, custom snap plane, and multi-select moving. | documented |

### Community tools
Page: Community tools, https://wiki.resonite.com/Community_tools (local file was the "Community_Tools" redirect)
Supplemented with: List of community tools, https://wiki.resonite.com/List_of_community_tools (fetched)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Community tools concept | Community members build custom tools "to make certain tasks easier", from ProtoFlux navigation and organisation to world optimisation. | documented |
| 2 | Sharing via public folders | Tools are shared through public folders; the Resonite Essentials public folder holds "a handful of useful community tools". | documented |
| 3 | ProtoFlux print systems | Redprint ("pack, unpack, and organize ProtoFlux code"), LightPrint ("a lightweight print system"), plus CubePrint, OpenPrint, Moduprint, and Ukilop's Searcher. | documented |
| 4 | ProtoGraph | A ProtoFlux-related tool by Papaltine and Kittysquirrel (listed without usage description). | documented |
| 5 | World creation tools | Dawn Modular Set, Dusk Modular Set, Snapping Tool, CJ Avatar Culling system, CJ Janitor Bot cleaning system. | documented |
| 6 | Avatar systems | Scar's Avatar Poser, Shrike's HUD system, Shrike's Avatar Protections. | documented |
| 7 | Accessibility tools | Mute Helper, Speech-to-Text. | documented |
| 8 | Miscellaneous | RedX Inventory Searcher, Mirracle Dash Mirror, Ring of the Neolander, Resonite Communities Events Calendar, FluxShot (screenshots Developer UI and ProtoFlux). | documented |
| 9 | Transportation | Swap Teleporter, AoR Transport Rings System, AoR Stargate System. | documented |

### Examples
Page: Examples, https://wiki.resonite.com/Examples

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Example gadgets | "templates and objects that the community can be used as examples to learn how to create things", kept in Resonite Essentials under Gadgets. | documented |
| 2 | Blow Dryer | Pushes around dynamic bones. | documented |
| 3 | Dawn Crossbow | Functional crossbow that can be primed and fired; uses the latest Projectile System template example. | documented |
| 4 | Dawn Bow | Functional bow that can be drawn and fired; uses the Projectile System template example. | documented |
| 5 | Flying Top Launcher | Pull-string or primary-action toy that spins and launches a top that bounces and glows. | documented |
| 6 | Vehicle physics templates | Example template systems for vehicles. | documented |
| 7 | Projectile system templates | Example templates for projectile handling, referenced by the bow and crossbow. | documented |

### UIX
Page: UIX, https://wiki.resonite.com/UIX

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | UIX | "Resonite's system for building flat panels, such as menus, signs and control panels." The Dash Menu and Scene Inspector are made with it; no programming knowledge needed; works "in a similar way" to Unity UI. | documented |
| 2 | Panel structure | A panel is a group of slots, each holding components that give it a job; child slots render inside their parent on the panel. | documented |
| 3 | UIXCanvasBlank / UIXCanvasSample | Create New wizard templates: a blank panel and a finished sample panel to take apart. | documented |
| 4 | Component:Canvas | The start of every panel; its Size sets the panel size in pixels; all other UIX slots live inside it. | documented |
| 5 | Component:NestedCanvas | "Makes a second canvas work as part of another one." | documented |
| 6 | Component:RectTransform | Defines which part of its parent a slot fills, using AnchorMin (lower left) and AnchorMax (upper right) corners from 0 to 1, plus OffsetMin/OffsetMax pixel shifts. Other UIX components usually add it automatically. RectTransformComputedProperties exposes the final computed size and position. | documented |
| 7 | Component:HorizontalLayout | Places child slots side by side in a row, reflowing when children are added, removed, or reordered. | documented |
| 8 | Component:VerticalLayout | Stacks child slots in a column with the same reflow behavior. | documented |
| 9 | Component:GridLayout | Fills equal-size cells in rows and columns. | documented |
| 10 | Component:OverlappingLayout | Stacks children on top of each other in the same space. | documented |
| 11 | Component:ArcLayout | Places children in a ring "for round menus". | documented |
| 12 | OrderOffset | Slot property ordering layout placement, lowest first; a lower number moves a slot to the front. Duplicating a panel re-lays it out from scratch if it looks wrong. | documented |
| 13 | Component:LayoutElement | Tells the layout how wide or tall this slot should be (e.g. MinHeight). | documented |
| 14 | Component:IgnoreLayout | Leaves a slot out of the layout so it can be placed manually. | documented |
| 15 | Component:ArcSegmentLayout | Places the icon and label on one piece of an ArcLayout. | documented |
| 16 | Component:Image | Fills its area with a color or picture (via SpriteProvider); a material can change the look. | documented |
| 17 | Component:Text | Shows words, with alignment and size settings. | documented |
| 18 | Component:Mask | Hides the parts of slots inside it that go outside its own graphic; used with ScrollRect for scroll windows. | documented |
| 19 | Component:Button | Changes color when pointed at or pressed and tells other components about it; checkbox, text field, and radio components require a Button on the same slot. | documented |
| 20 | Component:Checkbox | Turns something on or off with each press. | documented |
| 21 | Component:Slider | Changes a value when its handle is dragged. | documented |
| 22 | Component:TextField | Lets people type text. | documented |
| 23 | Component:ValueRadio / Component:ReferenceRadio | Lets people pick one choice from a group. | documented |
| 24 | Component:ScrollRect | Makes long content scrollable behind a Mask; dragging with the laser or the mouse wheel on desktop scrolls. | documented |
| 25 | Component:ContentSizeFitter | Sizes a slot to its content (e.g. VerticalFit=MinSize for scroll lists). | documented |
| 26 | Component:AxisMultiViewportPanner | Utility that "moves between several pages in the same area, like tabs or a slideshow". | documented |
| 27 | ProtoFlux integration | ButtonEvents runs when someone points at or presses a Button; the ProtoFlux UI category nodes react to typing in a TextField. | documented |
| 28 | Facets relationship | Facets are small UIX panels added to the dash. | documented |
| 29 | Naming | UIX is named after the Radiant Cut in gem cutting, matching Facets and crystal naming themes. | documented |

### Facets
Page: Facets, https://wiki.resonite.com/Facets
Supplemented with: Component:Facet, https://wiki.resonite.com/Component:Facet (fetched)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Facets | "A modular system made from UIX allowing the user to customize the user interface of the Dash Menu", including facet anchors. | documented |
| 2 | Desktop Mode limitation | "Facets are currently not editable in Desktop Mode"; tracked in GitHub issue #628. | documented (platform-limited) |
| 3 | UI Edit Mode | Required to move, remove, and place facets. Toggled in Settings (User Interface), by a controller gesture (hold dash button one side, double tap the other), by community facets, or with the 3D Dash On Screen mod's F4 key. | documented |
| 4 | Installing facets | Spawn from inventory via a "Spawn Facet" button; the facet lives in user space and follows your position; drag it across the dash or anchor grid; the grid shows red or green for invalid or valid size. | documented |
| 5 | Resizing facets | Aim with the laser, squeeze grip, and use the trigger to draw the wanted size on the grid; release grip to place. | documented |
| 6 | Facet management | Facets can be duplicated, deleted, or saved back to inventory from the context menu while held. A facet in world space will not attach to the dash; save it to inventory first. | documented |
| 7 | Default facets | The dash ships with facets on the home, worlds, settings, and migration tabs; also found in the Resonite Essentials public folder. | documented |
| 8 | Facets from settings | With UI Edit Mode on, grab the six dots beside any setting to turn that setting into a placeable facet. | documented |
| 9 | Facet anchors | Added in Beta 2024.5.28.94. Snap facets to hands, forearms, or in front of the view as quick shortcuts; anchors are in user space and only seen by you; toggled with a chosen controller's dash button. | documented |
| 10 | Anchor pause behavior | Facets on anchors are "paused/disabled when the anchors are closed", which can break updates or be used as a quick toggle. | documented |
| 11 | Creating facets | Dev Tool > Create New > Object > Facet. The root has a Facet component and a Grabbable component, the background is provided, and a "REPLACE THIS" image slot marks where custom UIX goes. | documented |
| 12 | Component:Facet placement fields | MinWidth/MaxWidth/MinHeight/MaxHeight bound the facet size; PreferredSizes lists sizes the facet prefers; when dropped on the dash the facet snaps to the closest fitting PreferredSizes entry; AllowedAspectRatios rejects disallowed ratios (guide turns red); LastPlacedSize reports the last placed size; IsStandalone marks a facet not placed anywhere; Canvas holds the visuals. | documented |
| 13 | Related components | AvatarFacetAnchor, FacetAnchorsSettings, UserspaceFacetAnchor, UserspaceFacetAnchorsManager. | documented |

### Dash menu
Page: Dash menu, https://wiki.resonite.com/Dash_menu (local file was the "Dash" redirect)

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Dash Menu (Dashboard) | "Where many essential menus for interacting with Resonite can be found, it only exists in the Userspace." Opened with the controller menu button or Esc in screen mode. Also answers to synonyms Wrap Around Menu, Dash board, DashMenu, Dash, Private Menu. | documented |
| 2 | Top bar facets | Always visible: voice mode facet (change voice mode, visualize mic audio), clock facet (local time), FPS facet (frame rate graph), sync status facet (cloud sync activity), and a leave world facet (blocked in your local home). | documented |
| 3 | Bottom bar | Always visible row of icons selecting the dashboard tabs. | documented |
| 4 | Home tab | Login/Register, Avatar Creator, Camera/Streaming, Stream Audio, Create New World, Open Home, online status (Online/Away/Busy/Invisible), nameplate options (all/non-contacts/hide, custom or default), clipboard paste, Seated Mode, Freeform Dash, 2FA setup, Debug dialog, storage usage, cloud status (Good/Slow/Down/No Internet), online user counters (VR and desktop), and application version. | documented |
| 5 | Worlds tab | The world browser: grid of session and world previews, left filters, top search bar, forward/back pagination. | documented |
| 6 | Contacts tab | Contacts list with search, finding new contacts, seeing contacts' sessions, and direct messaging. | documented |
| 7 | Inventory tab | Browse, save, and spawn objects and avatars in personal or group inventories; buttons for Share (create a physical link item) and Unshare on own folders, Get URL, Delete (with confirmation), Save Avatar, Create Folder, breadcrumbs. | documented |
| 8 | Session tab: Settings | Rename the session, description, maximum users, mobile friendly flag, get session or world orbs, copy session/world/record URLs, world saving (Save Changes, Save As, Save Copy), edit mode, join access levels (Private invite only, LAN, Contacts, Contacts+, Registered Users, Anyone, custom join verifier), auto kick AFK with max AFK minutes, hide from session lists, autosave with interval, and unused asset cleanup with interval. | documented |
| 9 | Session tab: Users | Per-user controls: local volume slider, local mute, jump (teleport to user), respawn, silence (global mute), kick, and ban. Buttons grey out without the required session permissions. | documented |
| 10 | Session tab: Permissions | View and adjust permission roles (Admin, Builder, Moderator, Guest, Spectator) per user, set defaults for anonymous (Spectator), visitor (Guest), contact (Builder), and host (Admin), count overrides, and clear user overrides. | documented |
| 11 | Desktop tab | See and control your computer's desktop from inside the dash. Menu includes menu corner choice, follow cursor, legacy input, Windows key press, on-screen keyboard, and share screen (video streaming controls). | documented (does not currently work on Linux) |
| 12 | File Browser tab | Browse the drives of the local computer to import or export files; import with importer, import as file, create folder/export file, refresh. | documented |
| 13 | Settings tab | Change Resonite's settings, organized with breadcrumbs. | documented |
| 14 | Migration tab | Merges other Resonite accounts into the current one; also used for migrating from prior platforms such as the Durian beta test. | documented |
| 15 | Exit tab | Exit & Save Homes or Exit & Discard Homes, supporter shout-outs, and an exit message ("Thank you for using Resonite!" or a randomly selected subscriber message). | documented |
| 16 | Dash customization | Done with UI Edit Mode, typically by arranging facets. | documented |

### Context menu
Page: Context menu, https://wiki.resonite.com/Context_menu

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Context Menu (Radial Menu) | Core UI whose options change depending on equipped tools, held objects, and other context. Opened with the context menu button; stays open until an action closes it or the hand moves a certain distance away. | documented |
| 2 | Locomotion submenu | Switch between the world's supplied locomotion modules. | documented |
| 3 | Scaling toggle and Reset Scale | Enables self scaling to change user scale; Reset Scale returns to the default user scale. | documented |
| 4 | Laser toggle | Enables or disables the laser projected from the user's tool anchor. | documented |
| 5 | Undo / Redo | Undoes or redoes the player's most recent undoable or redoable action. | documented |
| 6 | Grabbing submenu (VR only) | Grab modes: Auto (palm down for Palm, sideways for Precision), Precision (single item between thumb and index), Palm (everything in the palm), Laser Only (no physical grab). | documented (VR only) |
| 7 | Hold to Hold / Sticky grab | Toggles between holding grip to keep holding an item and grip toggling a grab on and off. | documented (VR only) |
| 8 | Custom context menu items | Created with Component:ContextMenuItemSource and added to the user's menu with Component:RootContextMenuItem; a full tutorial exists (Tutorial:Context Menu). | documented |

### Userspace
Page: Userspace, https://wiki.resonite.com/Userspace

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Userspace (Private UI) | The separate world where a user's dash menu and keyboard reside; "only accessible to that user and can't be seen or interacted with from the regular world". | documented |
| 2 | Userspace contents | Besides the dash and keyboard, it holds confirmation popups such as host access requests, the values of settings, and the streaming camera. This is also the "safe context" that cloud variable permissions refer to. | documented |
| 3 | Facet hosting | Users spawn facets here to customize their dash safely; one facet can open an inspector inside userspace for deeper customization. | documented |
| 4 | Facet component limits | Any slot can take a Facet component, but not everything works in userspace: the ProtoFlux Tool "will not work, even when unpacked". | documented (constraint) |
| 5 | Userspace inspectors | Community tools and facets offer custom inspectors for userspace slots and assets. "Usually not recommended": breaking userspace may require the -ResetDash command line argument or clearing the database. | documented |

### Component:Grabbable
Page: Component:Grabbable, https://wiki.resonite.com/Component:Grabbable

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | Grabbable | "Allows you to grab any slot it is attached to, provided it has some type of Collider." | documented |
| 2 | ReparentOnRelease | On release, reparents the slot to _lastParent instead of root. | documented |
| 3 | PreserveUserSpace | Reparents the slot to Local User Space on release when the last parent was user space. | documented |
| 4 | DestroyOnRelease | Destroys the slot on release. | documented |
| 5 | GrabPriority / GrabPriorityWhenGrabbed | Integer priority for grabbing; the WhenGrabbed variant optionally changes priority while held, for steal behavior by another player. | documented |
| 6 | CustomCanGrabCheck | A SyncDelegate (GrabCheck) for custom grab logic. "Not Usable inside Resonite"; requires a mod to interact with Sync Delegates. | documented (platform-limited) |
| 7 | EditModeOnly | Makes the grabbable effective only in Edit Mode. | documented |
| 8 | AllowSteal | Other users can grab the held slot, "like a flag in capture the flag". | documented |
| 9 | DropOnDisable | Drops the object when the component is disabled. | documented |
| 10 | ActiveUserFilter | Changes grabbability based on who is the active user. Replaces the legacy __legacyActiveUserRootOnly field ("Legacy do not use"). | documented |
| 11 | OnlyUsers | A SyncList of UserRef entries allowed to grab this slot. | documented |
| 12 | Scalable | Whether the grabber can scale the object; the object's scale can be driven if Scalable is false. | documented |
| 13 | Receivable | Allows the object to be received (receiving grabber behavior). | documented |
| 14 | AllowOnlyPhysicalGrab | Only physical grabs allowed; "remote grabs are not allowed". | documented |
| 15 | Release behavior order | Evaluated in order: ReparentOnRelease parents to _lastParent; PreserveUserSpace with user-space last parent parents to Local User Space; an IGrabbable above within MaxDepth parents to Local User Space; otherwise parent to root. | documented |
| 16 | SearchBlock interaction | Use Component:SearchBlock to stop some colliders of a grabbable item from affecting grabbing (e.g. only the handle of a sign is grabbable). | documented |

### Component:UserRoot
Page: Component:UserRoot, https://wiki.resonite.com/Component:UserRoot

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | UserRoot | Component on the top slot of a user; it references the user's AvatarRenderSettings, ScreenController, and any current AvatarUserRootOverrideAssigners. Usually found via the ProtoFlux User Root Slot node. | documented |
| 2 | RenderSettings field | The user's render settings, usually part of an avatar. | documented |
| 3 | ScreenController field | The screen controller the user is using to control the game. | documented |
| 4 | OverrideRoot / OverrideView / OverrideEars | Slots currently overriding, locally for rendering, the user's root position, view position, and ears position (for audio rendering). | documented |
| 5 | UserNode enum | Anchor selection for operations: None, Root, GroundProjectedHead (head projected to the ground with hit normal), Head, Hips, Feet (between feet), View. | documented |

### Component:AvatarRoot
Page: Component:AvatarRoot, https://wiki.resonite.com/Component:AvatarRoot

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|-------------------------------|--------------|--------------|
| 1 | AvatarRoot | Component involved in avatar equipping: generated by the Avatar Creator dialog, handles the click-to-equip context menu when clicking avatars, and "appears to effectively equip to the Root bodynode". For mix and match body parts see Equipping Multiple Avatars. | documented (page marked as stub; thin on the wiki) |
| 2 | Scale field | The local scale applied to the slot when equipped by a user. | documented |
| 3 | _originalParent field | The slot the avatar was parented to before equipping. | documented |
| 4 | OnEquipConfirm / OnEquipHeldAvatar | Sync delegate triggers (ButtonEventHandler) that run when the user confirms equipping the avatar, normally or while holding it. | documented |

## ProtoFlux node categories

Counts come from the wiki category member list. The "All" category holds 496 nodes and is the union of the others, so it is listed last for reference. Representative node names are taken verbatim from the category list.

| Category | Count | Representative nodes |
|----------|-------|----------------------|
| Actions | 5 | Decrement, Increment, TweenValue, Write, WriteLatch |
| Assets | 15 | AttachAudioClip, AttachMesh, BakeMeshes, GetTexture2DPixel, SampleTexture2DUV |
| Audio | 3 | ConstructZitaParameters, PlayOneShot, PlayOneShotAndWait |
| Avatars | 8 | EquipAvatar, FingerPose, DefaultUserScale, NearestUserHead, AnchorLocomotionData |
| Casts | 1 | ValueCast |
| Collections | 19 | Add (Collection), GetAt, GetKey, InsertAt, RemoveAll, Count |
| Colors | 38 | ColorFromHexCode, ColorAlphaBlend, ColorHue, BlackBodyColor, ApplyHDRGammaColorX |
| Components | 6 | DestroyComponent, DuplicateComponent, GetComponentEnabled, SetComponentEnabled, Users |
| Core | 29 | CallInput, AsyncCallInput, Constant, Box, FieldHook, Display |
| Debug | 8 | DebugAxes, DebugBox, DebugLine, DebugText, EstimatedMasterClockError |
| Devices | 1 | GeneralHeadset |
| Enums | 7 | EnumToNumber, NumberToEnum, EnumValues, NextValue, ShiftEnum |
| Experimental | 2 | TestFeatureUpgrade, WriteTextToFile |
| Flow | 33 | Delay, FireOnChange, DynamicImpulseTrigger, DynamicImpulseReceiverWithData, AsyncForEach |
| Interaction | 7 | ButtonEvents, TouchableEvents, CloseContextMenu, IsContextMenuOpen, OnConsumableConsuming |
| Locomotion | 5 | InstallLocomotionModules, SwitchLocomotionModule, GetLocomotionArchetype, FootstepEvents |
| Math | 37 | Clamp01, Floor/FloortoInt, Exp, Factorial, GreatestCommonDivisor, IsBetween |
| Media | 20 | Play, Pause, PlayAndWait, ClipLength, SetNormalizedPosition, PlaybackDrive |
| Network | 9 | GETString, POSTString, RequestHostAccess, IsHostAccessAllowed, EscapeUriDataString, StringtoAbsoluteURI |
| Operators | 36 | Add, Div, Equals, GreaterThan, Conditional, Distance, Approximately |
| Physics | 19 | ApplyCharacterImpulse, CharacterGravity, CharacterLinearVelocity, AsCharacterController, FindCharacterControllerFromSlot |
| References | 3 | ReferenceID, ReferenceTarget, AllocatingUser |
| Rendering | 5 | BakeReflectionProbe(s), RenderToTextureAsset, FlashHighlightHierarchy, SampleColorX |
| Security | 4 | AllowJoin, DenyJoin, AssignRole, VerifyJoinRequest |
| Slots | 20 | CreateSlot, DestroySlot, DuplicateSlot, GetParentSlot, GetObjectRoot, ChildrenCount |
| Strings | 31 | ConcatenateMultiString, Contains, EndsWith, CompareStrings, CharsToString, EscapeString |
| Time | 27 | DeltaTime, ElapsedTime, FromUnixMilliseconds, AddDateTimeTimeSpan, IsBetweenDateTime |
| Tools | 11 | EquipTool, DequipTool, ToolEvents, IsToolEquipped, RawDataToolEvents |
| Transform | 14 | SetGlobalPosition, SetGlobalTransform, LocalTransform, GlobalTransform, SetLocalPosition |
| Undo | 9 | BeginUndoBatch, EndUndoBatch, CreateFieldUndoStep, CreateTransformUndoStep, UndoableDestroy |
| Users | 17 | LocalUser, HostUser, GetUserFromComponent, SetUserScale, UserFromUsername, LocalUserSpace |
| Utility | 11 | Multiplex, Demultiplex, DelayValue, GetType, PickRandomValue, NotifyModified |
| Variables | 5 | Store, Local, DataModelStore, DataModelUserRefStore, DataModelBooleanToggle |
| World | 8 | OpenWorld, FocusWorld, UserJoined, UserLeft, UserSpawn, WorldFocused, WorldSaved |
| All (union) | 496 | Total distinct nodes listed on the wiki under ProtoFlux:All |

Notes a reader can draw from the categories: a ProtoFlux-equivalent scripting language needs impulse-based flow control with async operations and dynamic impulses; first-class typed variables with data model and local stores; dynamic variable read/write by path; collection operations; string, math, color, time, and transform libraries; scene graph manipulation (slots, components, assets); undo batch support; user/session/role management; and network access gated by host-access consent nodes.

## In-VR tools (from the category list)

Every component in the wiki category "Components:Tools" (count 30):

1. Component:CameraControlTool
2. Component:CharacterColliderSetterTool
3. Component:ColorTool
4. Component:ComponentCloneTool
5. Component:ControllerDiagnosticTool
6. Component:DevTool
7. Component:DuplicatorTool
8. Component:GaussianSplatTool
9. Component:GlueTool
10. Component:GrabbableSetterTool
11. Component:InspectorTool
12. Component:InteractiveCameraObjectExcludeTool
13. Component:LabelerTool
14. Component:LightTool
15. Component:MaterialTool
16. Component:MeshTool
17. Component:MeshVisibilityToggleTool
18. Component:MeterTool
19. Component:MicrophoneTool
20. Component:ObjectSlicerTool
21. Component:ParticleSpray
22. Component:ProtoFluxTool
23. Component:RawDataTool
24. Component:RigMeshTransferTool
25. Component:RigTool
26. Component:ShapeTool
27. Component:SpotLightTool
28. Component:SunMover
29. Component:ToolMultiplexer
30. Component:WigglerApplier

Related tool-adjacent components seen in other category lines: Component:ToolSimulator (Utility, drives tools programmatically), Component:Laser (Utility).

## Pages that were missing, redirects, or unclear

- Websockets (https://wiki.resonite.com/Websockets): local file contained only "#redirect [[WebSocket]]". The target WebSocket page was used.
- Community_Tools (https://wiki.resonite.com/Community_Tools): local file contained only "#REDIRECT [[Community tools]]". The target Community tools page was used.
- Dash (https://wiki.resonite.com/Dash): local file contained only "#redirect [[Dash menu]]". The target Dash menu page was used.
- ProtoFlux:GET String and ProtoFlux:POST String redirect to ProtoFlux:GETString and ProtoFlux:POSTString; those targets were fetched online.
- Component:WebsocketClient, Component:Facet, and List of community tools were fetched online because the WebSocket, Facets, and Community tools pages were too thin to describe the feature on their own. They are saved in C:\Users\Jesst\AppData\Local\Temp\hearth-wiki-extra-b\.
- HTTP (https://wiki.resonite.com/HTTP): stub, 13 lines. Supplemented with the GETString/POSTString node pages and the Connecting Resonite to other applications page.
- WebSocket (https://wiki.resonite.com/WebSocket): thin list page with no behavioral detail of its own; supplemented with Component:WebsocketClient and the Connecting page.
- Component:AvatarRoot (https://wiki.resonite.com/Component:AvatarRoot): marked as a stub on the wiki; thin on the wiki. Its equip behavior is described only briefly, with a pointer to "Equipping Multiple Avatars" for details.
- Userspace (https://wiki.resonite.com/Userspace): marked as a stub on the wiki, but its content is sufficient for the inventory above.
- Cloud variables (https://wiki.resonite.com/Cloud_variables): carries stub markers; the wiki itself says "Current limits, permissions, and other aspects are subject to change".
- Universes (https://wiki.resonite.com/Universes): no concrete prices are given, only $$ to $$$$$. The feature table is labeled "a work in progress and subject to change". Several capabilities are marked Planned, not available.
- OAuth (https://wiki.resonite.com/OAuth): the page states the feature is "in the very early stages" and gives two different authorize hostnames (auth.resonite.com in the flow description, account.resonite.com in the endpoint list). Both are reported above as written.
- Connecting Resonite to other applications (https://wiki.resonite.com/Connecting_Resonite_to_other_applications): states Resonite "does not support JSON or Collections/Arrays", while the Collections page documents general collection support from version 2026.8.26.1047. Both statements are recorded above; the connecting page appears not to have been updated.
- Tools (https://wiki.resonite.com/Tools): includes a "Ranking" section (S to F grades of tools by Frooxius/Cyro). It is trivia, not a feature, and was not inventoried.
- No dedicated wiki page was found in this set for a plugin marketplace or any signed/verified plugin distribution channel; the Plugins page explicitly says there is no built-in distribution system.


---

## Part C: Worlds, Sessions, Platform, Accounts, Community (Resonite wiki inventory)

Source: downloaded raw wikitext from https://wiki.resonite.com (folders hearth-wiki-raw/pages and hearth-wiki-raw/pages2). Every fact below comes from the listed wiki pages.

---

### Worlds (disambiguation)
URL: https://wiki.resonite.com/Worlds

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | World | "A [[World]], the playable environments in Resonite". | documented |
| 2 | World browser | The browser in your Dash that lists worlds. | documented |
| 3 | Session | "A [[Session]], a running instance of a [[World]]". | documented |

---

### World
URL: https://wiki.resonite.com/World

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | World | A playable environment, equivalent to a level or map. Made of a single Slot (the Root slot) plus metadata such as name and owner. | documented |
| 2 | Hidden neighboring slots and configuration files | Hidden slots and config files sit next to the root slot; visible only with a mod or Ref Hacking. | documented |
| 3 | Create New World button (Dash) | Creates a new world from the Dash Menu; the user picks a world type and is dropped into it. | documented |
| 4 | Save As.. (Session tab, Settings page) | Saves a world by spawning a World Orb with a "Save to Inventory" option; the world itself is stored in the "My Worlds" category of the Dash Worlds tab. | documented |
| 5 | World Publisher | Publishes worlds; see Submitting Worlds. | documented |
| 6 | Grab Smuggling | A technique to transfer items across worlds. | documented |
| 7 | Crash dump asset recovery | When a world crashes the world is dumped to a cache file containing its assets; the log file records "dumped to:" and the .brson or .lz4bson files can be re-imported (paste, drag into the window, or file browser). | documented |

---

### Session
URL: https://wiki.resonite.com/Session

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Session | An instance of a world that users join to socialize and work together. | documented |
| 2 | Player-hosted sessions | "When someone is creating a new session, their computer automatically becomes the host". | documented |
| 3 | Single-host rule | A session has exactly one host; if the host quits, the session closes and disconnects everyone. | documented |
| 4 | Headless hosting | A headless server can provide persistent sessions. | documented |
| 5 | Access level: Anyone | No restrictions on joining. | documented |
| 6 | Access level: Registered | Logged-in users may join. | documented |
| 7 | Access level: Contacts+ | Contacts of any user in the world may join. | documented |
| 8 | Access level: Contacts | Contacts of the host may join. | documented |
| 9 | Access level: LAN | Only people on the same network as the host may join. | documented |
| 10 | Access level: Private (invite only) | Only people explicitly invited by the host may join. | documented |
| 11 | Hidden session ("Don't show in session lists") | The session does not appear in the World tab, shows as "hidden" in the Contacts tab, and can only be joined via invites or session links. | documented |
| 12 | Cleanup Unused Assets / Cleanup interval | Controls automated cleanup of assets in the world. | documented |
| 13 | Session configuration by Admins | Admins configure the session via the Dash Menu. | documented |

---

### World browser
URL: https://wiki.resonite.com/World_browser

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | World browser | The main way to access worlds: sessions you are in first (with a red X to close), then worlds with online sessions sorted by joined users; multiple sessions of one world are grouped into one tile. | documented |
| 2 | Published world listing defaults | World-only filters show published worlds, 60 per page, newest published first. | documented |
| 3 | Tag-based search bar | Search works on world tags: `+tag` required, `-tag` excluded, plain words mean "at least one of". Sessions also match name, description, world creator and session host by substring. | documented |
| 4 | Preset: Everything | All accessible sessions and published worlds; sessions first. | documented |
| 5 | Preset: Featured | Worlds featured by the Resonite Team; featured worlds show a yellow star in all views. | documented |
| 6 | Preset: MMC | Worlds submitted to the most recent Metaverse Maker Competition, 200 at a time in random order. | documented |
| 7 | Preset: Published Worlds | All published worlds, sessions not shown first. | documented |
| 8 | Preset: Active Sessions | Accessible sessions with at least one user. | documented |
| 9 | Preset: Contacts Sessions | Accessible sessions with at least one of your contacts. | documented |
| 10 | Preset: Headless Sessions | Accessible sessions hosted by the headless server software. | documented |
| 11 | Preset: Social | Sessions and worlds tagged 'social'. | documented |
| 12 | Preset: Avatar | Sessions and worlds tagged 'avatar', worlds sorted by most visits. | documented |
| 13 | Preset: Games | Sessions and worlds tagged 'game'. | documented |
| 14 | Preset: Art | Sessions and worlds tagged 'art'. | documented |
| 15 | Preset: Tutorials | Sessions and worlds tagged 'tutorial'; applies no sort. | documented |
| 16 | Preset: Educational | Sessions and worlds tagged 'educational'. | documented |
| 17 | Preset: Shuffle | Worlds in random order. | documented |
| 18 | Preset: My Worlds | All worlds saved to your Resonite account. | documented |
| 19 | Preset: Group Worlds | Your worlds, worlds saved to your groups, and worlds saved locally to your computer. | documented |
| 20 | Data Sources filter | Custom filter sources: Opened Worlds, Active Sessions, Published Worlds, Local Worlds. | documented |
| 21 | Base Search filter | Adds extra terms to the search box. | documented |
| 22 | By Owner filter | Filter worlds by owner username/user ID ("Owner is User") or group ID ("Owner is Group"). | documented |
| 23 | Submitted to Group filter | Worlds must be submitted to a group to be publicly searchable (default G-Resonite via the World Submitter); supports "Only Featured" and "My Worlds". | documented |
| 24 | Use Global Filters (Generative AI Content Filtering) | Applies your Generative AI Content Filtering settings to the world list. | documented |
| 25 | Session filtering options | Minimum Users, Minimum Contacts, Only Headless Hosts, Incompatible Sessions (other Resonite versions), Maximum Access Level, Minimum Uptime (e.g. "1h30m"). | documented |
| 26 | Sorting options | Published Date, Modification Date, Creation Date, Total Visits, Last Visit (per computer), Random. | documented |

---

### World orb
URL: https://wiki.resonite.com/World_orb

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | World orb | An item representing a world as a reference: name on top, world preview inside, creator (user or group) below. Can be saved as an item with its own resrec link. | documented |
| 2 | Rim color states | Clear (opened before, not focused), Yellow (newly created, ready), Orange (open, you not focused), Purple (open world hosted by a user), Pink (session orb hosting an instance), Cyan (joining/focused back from joining), Red (error). | documented |
| 3 | Start Session | Context menu option that opens the world at its last known access level. | documented |
| 4 | Start Custom Session | Opens a menu of session settings before starting the world. | documented |
| 5 | Double-click quick start | Double-click with the laser (or touch twice) starts a session. | documented |
| 6 | Clone World | Splits the orb into two; the copy takes storage space and a My Worlds entry but does not duplicate running instances. | documented |
| 7 | Delete World | Three-step confirmed deletion that removes the world from inventory and storage. | documented |
| 8 | Overwrite with (World Name) | Drag one orb onto another to overwrite; "Overwriting a world preserves the world record." | documented |
| 9 | Edit Metadata | Edit world name, description, tags, and who can open the world; server updates take a few minutes. A "Read Only" checkbox blocks saving/edits (used for MMC judging). Also editable from My Worlds and partly from the Session tab while editing. | documented |
| 10 | Publishing via World Publisher | Place the orb in the World Publisher (Resonite Essentials folder) and press submit to send the world to Resonite servers. | documented |
| 11 | No unpublish | "There is currently no way to 'Unpublish' a world"; workarounds are setting "Who can open this world?" to "Only Me" or deleting the world. | platform limitation, documented |

---

### Tutorial:World creation basics
URL: https://wiki.resonite.com/Tutorial:World_creation_basics

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | In-game collaborative world building | Worlds are built in-game; "as many of your friends as you like can build together in the same world with the same tools". | documented |
| 2 | Default world: Grid | A 1km square quad mesh ground with a grid texture and 0 thickness collider; spawn at [0,0,0]. | documented |
| 3 | Default world: Platform | A flat 0.2 x 30m cylinder with matching collider floating in space; spawn at [0,0,0]. | documented |
| 4 | Default world: Blank | No ground, user floats; closest to starting from nothing. | documented |
| 5 | CommonSpawnArea + Locomotion Modules (Slot) | Core requirements included in default worlds: spawn area and locomotion modules. | documented |
| 6 | Skybox component | Puts the viewer inside a spherical bubble with a 360 degree texture; also drives world reflections. | documented |
| 7 | ProceduralSkyMaterial | Basic editable sky with a sun (color and detail editable in the inspector). | documented |
| 8 | Static 360 skybox texture | Any 360 degree texture can be applied via the Material Tool; updates reflections but not sun angle. | documented |
| 9 | Light Tool 'Sun' mode | Aim where the sun should be in the sky to set light angle. | documented |
| 10 | Dawn Sky | Advanced skybox on the Cloud Home with night/day, adjustable sun, backgrounds and flying creatures; higher performance cost, tunable by removing elements. Sun position uses The Sun Gun. | "An installable version is planned"; documented |
| 11 | Terrain via objects/3D meshes | Spawn rocks, mountains, shapes; fully in-game. Uses Grabbable Setter Tool, Character Collider Setter Tool, Dev Tool gizmos, Shape Tool. | documented |
| 12 | Terrain via displacement mesh | GridMesh with a greyscale DisplacementTexture, DisplacementMagnitude, Points, Size; walkable with MeshCollider (Type:Static, CharacterCollider:True); can be baked for load performance; cannot make holes/overhangs. | documented |
| 13 | Terrain via imported 3D mesh | Traditional method with external modeling tools paired with a MeshCollider; Terrain Lab MMC22 world is an in-game editor with quirks ("not very optimized"). | documented |
| 14 | Displacement Material terrain (visual only) | High performance visual terrain nobody walks on (e.g. ground below a walkway), via displacement map material. | documented |
| 15 | Material Tool / Color Splat Materials | Simple terrain texturing; Color Splat Materials for mesh terrain texturing. | documented |
| 16 | Dawn Modular / Dusk Modular building sets | Snappable building sets used in nearly all Official Worlds; Dawn is CC-BY, Dusk is CC0 and compatible; used with the Module Snapping Tool. | documented |
| 17 | Kitbasher | A world tool to build a house, with importation tools and prefabricated items. | documented |
| 18 | Spawn point moving, indoor/outdoor lighting, gravity systems | Advanced topics listed for world setup (moving spawn, switching world lighting off for dark interiors, gravity systems). | documented |
| 19 | Public folder asset sources | Curated world-building resources: Metaverse Academia Public, Creator Jam (CC-BY), Resonite Assets (CC-BY 4.0), Team Lagom Public. | documented |
| 20 | RedX / UniPocket asset search | Third-party search tools over public folders; RedX has web and in-game facet versions ("use the 'fork' version"); UniPocket is Japanese. Wiki warns licenses may be unknown. | third-party, documented |
| 21 | World Creation Hub | Hub page linking advanced world creation topics. | documented |
| 22 | Scene Inspector editing | "everything about a world can be edited via the Scene Inspector" except a few hidden elements. | documented |

---

### Permission system
URL: https://wiki.resonite.com/Permission_system

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Role: Admin | "Full administrative capabilities of the world and its users." | documented |
| 2 | Role: Builder | "Full editing permissions of the world." | documented |
| 3 | Role: Moderator | "Ability to kick, silence, respawn, and change the role of users." | documented |
| 4 | Role: Guest | "Ability to interact with the world and spawn items." | documented |
| 5 | Role: Spectator | Base-level permissions: use an avatar, move around, chat. | documented |
| 6 | Role stacking | "Each role includes the capabilities of the last." | documented |
| 7 | Jump | Teleports you to the user's position (Dash Session Menu, Users tab). | documented |
| 8 | Respawn | Completely resets a user and their avatar as if they had just joined. | documented |
| 9 | Silence | Mutes the user for everyone in the session. | documented |
| 10 | Kick | Disconnects the user from the session, temporarily removing them. | documented |
| 11 | Ban | Kicks the user and disallows them from joining again. | documented |
| 12 | Per-user role assignment and default roles | Users with permission can change other users' roles and the default role for new players, per category (anonymous, registered, host's contacts, host) via the "Permissions" tab. | documented |
| 13 | Default Roles slot in every world | New worlds ship with a default permission set under a slot named Roles, organized by role, using Permissions-category components. | documented |
| 14 | ProtoFlux permission query | "As of March 2026, there's no official way to check a player's permissions within ProtoFlux"; some permissions can be inferred from side effects (e.g. GrabbablePermissions on Developer-tagged slots with the CanBeGrabbed node). | platform limitation, documented |

---

### Headless server software
URL: https://wiki.resonite.com/Headless_server_software

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Headless Server Software | A version of Resonite "that lacks a graphical user interface", for running worlds where rendering is not needed; used for events and large communities. | Requires Discoverer supporter tier or above |
| 2 | Platform support | Runs on Windows and Linux. | documented |
| 3 | Self-hosting | Headless servers are hosted by the user; "we do not host them for you". | documented |
| 4 | Hosted sessions by Resonite | "In the future, Resonite does intend to explore offering hosted sessions that are operated and hosted by Resonite." | planned |
| 5 | Setup guide | Headless Server Software/Setup, first-time setup. | documented (subpage not in local set) |
| 6 | Managing Worlds guide | World management with a headless. | documented (subpage not in local set) |
| 7 | Docker setup | Creating a headless using Docker. | documented (subpage not in local set) |
| 8 | Configuration File | Headless configuration files. | documented (subpage not in local set) |
| 9 | Commands | Headless console commands. | documented (subpage not in local set) |
| 10 | Troubleshooting guide | Guide for headless issues. | documented (subpage not in local set) |
| 11 | Loading a specific world | Guide for loading a specific world at start. | documented (subpage not in local set) |
| 12 | ARM machines support | Guide to run the headless on ARM-based machines. | documented |
| 13 | .NET migrations | Guides for migrating the headless to .NET 10, .NET 9, and .NET 8. | documented |
| 14 | Terminology | Headless Server Software = Headless Server = Headless Client = Headless. | documented |

---

### Command line arguments
URL: https://wiki.resonite.com/Command_line_arguments

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Hardware forcing: `none` | Auto-detect hardware. | documented |
| 2 | `-Screen` | Forces screen (desktop) mode. | documented |
| 3 | `-Device SteamVR` | Forces SteamVR. | documented |
| 4 | `-Device WindowsMR` | Forces Windows Mixed Reality. | documented |
| 5 | `-Device Oculus` | Forces Oculus Rift and Touch controllers. | documented |
| 6 | `-Device OculusQuest` | Forces Oculus Quest and Touch controllers. | documented |
| 7 | `-Device Screen360` | Screen mode with 360 degree projection. | documented |
| 8 | `-Device StaticCamera` | Non-interactive camera mode. | documented |
| 9 | `-Device StaticCamera360` | Non-interactive camera mode with 360 degree equirectangular rendering. | documented |
| 10 | `-LegacySteamVRInput` | Forces legacy SteamVR input; workaround for devices with missing/bad hand skeletal models (e.g. Quest via Virtual Desktop). | documented |
| 11 | `-ForceSRAnipal` | Forces SRAnipal SDK for HTC eye and lip tracking even without a Vive Pro Eye. | documented |
| 12 | `-ForceBabble` | Forces the Babble driver for Project Babble face tracking even if Babble is not running. | documented |
| 13 | `-ForceSteamLink` | Force-enables the SteamLink even without a supported headset. | documented |
| 14 | OWO haptic vest integration (`-EnableOWO`) | Would enable the OWO Game haptic vest with an IP address. | disabled/commented out in the wiki source; "doesn't work in resonite" until issue #186 resolves |
| 15 | `-Join Auto` | Automatically joins and follows active LAN sessions on start, switching to the session with the most users. | documented |
| 16 | `-Join <URL or IP:Port>` | Joins a session at the provided URI on start (Resonite-session / lnl). | documented |
| 17 | `-Open <resrec URL>` | Opens a world at the provided resrec URL on start. | documented |
| 18 | `-Scratchspace <port>` | Starts a scratchspace world on the given port. | "Scratchspaces are a legacy feature. This argument will likely be removed in the future" (deprecated) |
| 19 | `-AnnounceHomeOnLAN` | Starts with Home and userspace accessible from LAN by default. | documented |
| 20 | `-Bootstrap <class>` | Runs a custom bootstrap function in the provided class. | documented |
| 21 | Drone camera presets: `-CameraBiggestGroup`, `-CameraTimelapse`, `-CameraStayBehind`, `-CameraStayInFront` | Initialize the static camera with a drone script using a movement preset. | documented |
| 22 | `-UseResoniteCamera` | Spawns the static camera as the Resonite Camera with zoom controls, preview and other functions. | documented |
| 23 | `-DataPath <dir>` | Path to the database directory. | documented (data-loss warning to read Relocate Resonite Folders first) |
| 24 | `-CachePath <dir>` | Path to the cache directory. | documented |
| 25 | `-LogsPath <dir>` | Redirects log files to a custom directory. | documented |
| 26 | `-RepairDatabase` | Helps resolve database issues (see Database repair). | documented |
| 27 | `-ResetDash` | Resets the dash layout to the default configuration. | documented |
| 28 | `-DeleteUnsyncedCloudRecords` | Deletes local un-synced files/items and re-downloads cloud copies. | dangerous, data-loss warning |
| 29 | `-ForceSyncConflictingCloudRecords` | Forces conflicting local files/items to upload, overwriting the cloud copy. | dangerous, data-loss warning |
| 30 | `-NeverSaveAnything` | Prevents any and all records from syncing; useful for testing alpha builds. | dangerous, "CAN CAUSE DATA LOSS" |
| 31 | `-NeverSaveSettings` | Prevents settings from being saved and synced (testing/prerelease). | documented |
| 32 | `-NeverSaveDash` | Prevents dashboard changes from being saved and synced. | documented |
| 33 | `-Watchdog <file>` | Periodically writes the current time to a file so an external process can restart on freeze. | documented |
| 34 | `-Verbose` | More detailed logs during engine initialization (plugin developers, debugging). | documented |
| 35 | `-CloudProfile <profile>` | Selects cloud API servers for debugging: Production, Staging, StagingCloudflare, Local. | documented |
| 36 | `-ValidateTypes` | Checks and logs whether all loaded DataModel types pass validation tests. | documented |
| 37 | `-EngineConfig <file>` | Specifies a custom startup config file. | documented |
| 38 | `-AttachRenderer` | Attaches to an existing running renderer (mainly Renderite in Unity Editor) for debugging and profiling. | documented |
| 39 | `-Renderer <path>` | Uses an alternate renderer executable instead of the default one. | documented |
| 40 | `-Kiosk` | Runs Kiosk mode: hides userspace items (logo, world switcher) and disables teleporting for guests by default. Useful for standalone experiences. | documented |
| 41 | `-NoUI` | Hides the Userspace UI. | documented |
| 42 | `-SkipIntroTutorial` | Prevents the intro tutorial from starting. | documented |
| 43 | `-Forceintrotutorial` | Forces the intro tutorial to run every time. | documented |
| 44 | `-ForceLANOnly` | Ensures sessions are announced only on LAN and are not accessible from the internet. | documented |
| 45 | `-Invisible` | Forces online status to invisible on login regardless of settings. | documented |
| 46 | `-DisablePlatformInterfaces` | Disables all platform interfaces (Discord/Steam rich presence, clipboard manager); "stops Resonite from advertising itself to the host system completely". | documented |
| 47 | `-ForceNoVoice` | CommonAvatarBuilder sets up avatars without voice; useful for local presentations. | documented |
| 48 | `-LoadAssembly <path>` | Loads an extra CLR assembly into the process; commonly used for modding. | documented |
| 49 | `-CubemapResolution <n>` | Forces the 360 equirectangular rendering cubemap resolution. | documented |
| 50 | `-DoNotAutoLoadHome` | Does not auto-load the cloud home on start (also a per-user Settings favorites option). | documented |
| 51 | `-ForceReticleAboveHorizon` | Disallows looking below the horizon in desktop first person by default. | documented |
| 52 | `-GeneratePrecache` | Caches cloud records additionally to (install folder)/RuntimeData/PreCache. | documented |
| 53 | `-ExportDatabaseAll <path>` | Exports everything in the local database, including user and group records saved on the machine. | documented |
| 54 | `-ExportDatabaseMachine <path>` | Exports records owned by the local machine, such as local worlds and settings. | documented |
| 55 | `-ForceAprilFools` | Forces April Fools mode regardless of date. | documented |
| 56 | Steam launch options / standalone usage | Arguments can be set via Steam launch options or the standalone build; custom protocol (URL) launching documented separately. | documented |
| 57 | Example recipes: Single world experience, Automatically join a session | Ready-made argument setups for conventions/exhibitions and classrooms/meetings. | documented |

---

### Roadmap
URL: https://wiki.resonite.com/Roadmap

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Formal roadmap | The team has "haven't come up with a formal roadmap yet" and plans to create a proper one soon. | planned |
| 2 | Tech Tree | A public view of what is planned and being worked on, maintained by ProbablePrime. | documented |
| 3 | Settings System / UI Rework | Major feature from the November 2023 announcement; tracked on a GitHub project; completed before the May 2024 survey. | shipped (per page narrative) |
| 4 | New in-house IK System | Major feature from the November 2023 announcement. | planned/in progress (listed as upcoming) |
| 5 | Performance Optimization | Chosen as the next main focus by the May 2024 community survey. | planned/in progress |
| 6 | Prime's Work Board | Public GitHub board of ProbablePrime's work. | documented |
| 7 | Froox's fun "feel good" issues | Public GitHub board of Frooxius's fun work and plans. | documented |
| 8 | Settings rework backlog | GitHub project tracking most settings-system issues. | documented |
| 9 | Community help board | Board listing community-led features and fixes; contributors can join an issue. | documented |
| 10 | Jae's Tasks | Board listing what J4 is working on. | documented |
| 11 | Session rules dialog | Listed under "Other features" with a GitHub discussion. | planned |
| 12 | Shader Consolidation | GitHub milestone. | planned |
| 13 | Shader Update 2 | GitHub milestone. | planned |
| 14 | Sauce (external project) | Related external project to follow. | external, documented |

---

### API
URL: https://wiki.resonite.com/API

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Resonite API ("SkyFrost") | Public endpoints the client uses for cloud features. | "heavy WIP", "no support or guarantees" |
| 2 | API domain | https://api.resonite.com/. | documented |
| 3 | Universe Pro enterprise API URL | "A [[Universes|Universe]] Pro for enterprises allows a different URL for the API." | enterprise feature |
| 4 | Token authentication | `Authorization: res <user-id>:<token>` header; user IDs start with U- and are random for new accounts. | documented |
| 5 | POST /userSessions (create token) | Login with username/password, secretMachineId (random UUIDv4), rememberMe: token valid 30 days if true, 24 hours if false. | documented |
| 6 | UID header | A sha256 hash identifying the hardware, unique and stable per device; can be any random sha256. | documented |
| 7 | TOTP header | 6-8 digit 2FA code, required only when 2FA is enabled on the account. | documented |
| 8 | DELETE /userSessions/{userId}/{token} (revoking a token) | Invalidates a token (e.g. after a leak). | documented |
| 9 | SignalR hub | WebSocket-based server push at https://api.resonite.com/hub (wss://api.resonite.com/hub) with the same authorization header. | documented |
| 10 | SignalR server functions | SendMessage, MarkMessagesRead, BroadcastStatus, UpdateContact, ListenOnContact, ListenOnKey, RequestStatus, InitializeStatus, BroadcastSession, BroadcastSessionEnded. | documented |
| 11 | SignalR server events | MessageSent, ReceiveMessage, MessagesRead, ReceiveSessionUpdate, RemoveSession, ReceiveStatusUpdate (list may be incomplete). | documented |
| 12 | GET /sessions/{sessionId} | Returns a publicly accessible session object; no auth. | documented |
| 13 | GET /sessions (list) | Public session list filtered by compatibilityHash, name, universeId, hostName, hostId, minActiveUsers, includeEmptyHeadless. compatibilityHash must match between client and server to join. | documented |
| 14 | GET /users/requestlostpassword | Password reset email request. | documented |
| 15 | GET /users/{userId} | User object; more data when authenticated as that user; `byUsername` parameter. | documented |
| 16 | GET /users?name={partialUsername} | Search users by partial username. | documented |
| 17 | GET /users/{userId}/contacts | Contacts list with contact request states ('contactStatus', 'isAccepted'). | requires auth, own user only |
| 18 | GET /users/{userId}/exitMessages | Exit messages defined by the user. | requires auth, own user only |
| 19 | GET /users/{userId}/funding/patreon | Patreon funding information. | requires auth, own user only |
| 20 | GET /users/{userId}/memberships | Groups the user is part of. | requires auth, own user only |
| 21 | GET /users/{userId}/migrations | List of requested account migrations. | requires auth, own user only |
| 22 | GET /users/{userId}/storage | Current storage usage. | requires auth, own user only |
| 23 | GET /users/{userId}/messages | Message list; parameters maxItems, user, unread, fromTime (ISO8601). | requires auth, own user only |
| 24 | GET /platform | Platform information. | documented |
| 25 | GET /testing/ping, GET /testing/healthcheck | Connectivity checks returning 200. | documented |
| 26 | GET /exitMessage | Returns a random exit message. | documented |
| 27 | GET /stats/cloudStats | Cloud processing info: asset metadata, variant, upload, migration jobs. | documented |
| 28 | GET /stats/onlineStats | Online user and session counts by access level, visibility, user status, head output device, active session visibility. | documented |
| 29 | GET /stats/fundingStats | Supporter counts by method (Stripe/Patreon), tier, currency. | documented |
| 30 | GET /supporters/credits/{tier} | Supporter lists by shoutout tier: basic, prominent, spoken, sponsor. | documented |
| 31 | GET /users/{userId}/records/{recordId} and /records/root/{path} | Record info by resrec record ID (R-) or path; also works with /groups/{groupId}. | documented |
| 32 | GET /users/{userId}/records?path={path} | Lists records in a directory; empty path returns all records including worlds, profile pictures, message items. | documented |
| 33 | POST /records/pagedSearch | World search: recordType (must be 'world'), count, offset, private, byOwner, ownerType, submittedTo, onlyFeatured, requiredTags, optionalTags, excludedTags, minDate, maxDate, sortBy (CreationDate, LastUpdateDate, FirstPublishTime, TotalVisits, Name, Random), sortDirection. | documented |
| 34 | GET /groups/{groupId} | Group name and owner ID. | documented |
| 35 | GET /groups/{groupId}/members | Group member list. | requires auth; member or admin (page itself asks for clarification) |
| 36 | GET /assets/{hash} | Asset hash info: byte size and whether the asset is "free" (does not use cloud storage); per-user variant GET /users/{userId}/assets/{hash}. | documented |
| 37 | GET /assets/{hash}/variants | Lists asset variants. | documented |
| 38 | Asset metadata endpoints | Metadata for bitmap (Texture2D), cubemap, volume (Texture3D), mesh, shader, gaussianSplat, via GET or batch POST. | documented |
| 39 | Assets domain | https://assets.resonite.com/{hash} serves the content of Resonite Database Links (resdb). | documented |
| 40 | Third-party API projects | Listed reference apps and libraries (Cyberia, niteNexus, ReCon, ResoNet, XYVR, ResoApiTool, Resonitex; libraries mvcontacts-bot, ResoNet-Lib, resonite-fetch-worlds, resonitepy, resonite_rs). | third-party, documented |

---

### Office hours
URL: https://wiki.resonite.com/Office_hours

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Office hours | Recurring team events on the Resonite Discord and Twitch for questions, feedback, and engagement; questions come via #office-hours threads or Twitch chat. | documented |
| 2 | Prime Time (ProbablePrime) | Documentation and tutorial questions; every Tuesday; notes and recordings on Prime's website; Prime maintains the Tech Tree during these. | documented |
| 3 | The Resonance: Froox and Cyro office hours | In-depth technical questions; Sundays after Moderation; recordings and transcripts on The Resonance page. | documented |
| 4 | Moderation & Mentors with Veer and the Mod Leads | Moderation and mentor questions; Sundays; formerly Discord, now Twitch, recordings on the Resonite YouTube channel. | documented |
| 5 | Art Team Office Hours "Workshop Wednesday" | Questions about the art team and creation; every Wednesday; recordings on YouTube. | documented |
| 6 | The Purple Hour | Questions about CI/CD and automation; monthly, usually the third Tuesday; recordings on Jae's CopyParty instance. | documented |

---

### The Resonance
URL: https://wiki.resonite.com/The_Resonance

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | The Resonance | Weekly Q&A podcast and office hours event hosted by Frooxius, co-hosted by Cyro; Sundays around 2:30PM PST; episodes are 1-2 hours. | documented |
| 2 | Live streaming and uploads | Streams live on the Resonite Twitch channel, later uploaded to the Resonite YouTube channel; noteworthy questions get clips. | documented |
| 3 | Episode archive and transcripts | Table of episodes 1-43 (Nov 2024 to Feb 2026) with YouTube recordings and wiki transcript pages. | documented |

---

### Inventory
URL: https://wiki.resonite.com/Inventory

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Inventory tab | Dash Menu tab to save and browse objects (tools, avatars, decorations); also manages favorites such as default avatar and home world. | documented |
| 2 | Folder hierarchy | Works like a filesystem; folders contain folders and items; double-click spawns/enters, single-click selects. | documented |
| 3 | Equip Avatar button | Equips the selected avatar instantly, destroying the old avatar. | documented |
| 4 | Open World button | Opens a saved world orb with default settings. | documented |
| 5 | Spawn Facet button | Spawns the selected Facet into userspace for placing in the Dash; cannot be done from a public folder (must be own inventory or Resonite Essentials). | documented |
| 6 | Set Default Avatar / Set Default Home | Pins an avatar as spawn default or a world as Cloud Home; similar buttons exist for keyboards, cameras, and media players. | documented |
| 7 | Show Accessible Inventories ("Inventories") | Lists inventories you can access, specifically shared groups; "Personal" returns to your own. | documented |
| 8 | Share Folder | Spawns a physical link to the folder and marks contents public (see Public Folders). | documented |
| 9 | Make Private ("Unshare") | Makes shared folders or items private again. | documented |
| 10 | Get Item URL | Copies the item's resrec URL; others can paste a public item's URL in-game to spawn it. | documented |
| 11 | Delete Item/Folder | Destroys the selection after a double-press. | documented |
| 12 | Save Current Avatar | Saves the worn avatar to the current folder. | documented |
| 13 | Create Folder / Save Held Item | Creates a folder, or saves the held item into the current folder. | documented |
| 14 | Save via Context Menu | Hold an item, open the context menu, "Save to Inventory". | documented |
| 15 | Cloud storage quota | "All accounts start with 1 gigabyte (GB) of storage space"; increased by subscribing. | documented |
| 16 | Asset deduplication | "Duplicates of a saved item will only increment the necessary storage amount needed for the updated parts". | documented |
| 17 | Resonite Essentials exemption | The team-maintained Essentials folder on every account does not count toward storage. | documented |
| 18 | Shared folder exemption | Other users' shared folders do not count toward your storage; if unshared, access to the contents is lost. | documented |
| 19 | Essentials contents | Folders for assets (3D models, textures, materials, Dawn modular set), avatars, facets, tools, and more; includes default tools and the World Publisher. | documented |
| 20 | No moving items between folders | "Currently, you are unable to move items between folders"; workaround is spawn, re-save to the new folder, delete the old copy. | platform limitation, documented |

---

### Public folders
URL: https://wiki.resonite.com/Public_folders

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Public folder | A folder shared with other users; contents are accessible to anyone with the folder, do not count toward their storage, and only the owner can save new items. | documented |
| 2 | Public folder link object | The link is a physical object you can save like any item. | documented |
| 3 | Make Public button | Shares any of your inventory folders. | documented |
| 4 | InventoryLink component | Public folder links "can be freely customized or even created from scratch with the InventoryLink component". | documented |
| 5 | Discovery model | Public folders are not publicly listed; access requires being handed the folder, getting a text link, or finding it inside another folder/directory system. | documented |
| 6 | Wiki list of public folders | Community-maintained directory of folder links. | documented |
| 7 | The Starter Pack | A "mega folder" of tools, information, and objects for new users (resrec link on page). | documented |
| 8 | Meta Meme folders | Community folders of memes, listed separately. | documented |
| 9 | Importing a folder link/URL | Paste a folder URL via the dash "Paste from clipboard" button or Ctrl-V to spawn a folder link. | documented |
| 10 | Resonite Essentials submissions | Community content can be included in Essentials through a submission process "currently being updated". | process in flux |
| 11 | Public folder search engines (RedX, Resdex) | External engines that crawl public folders so items can be found by name. | third-party, documented |
| 12 | Group folders for multi-writer storage | For folders multiple people can save into, use a group instead. | documented |

---

### Resonite bot
URL: https://wiki.resonite.com/Resonite_bot

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Resonite bot | Automated contact named "Resonite", run by the team; sends update notices and supporter thank-you messages; receives chat commands. | documented |
| 2 | /changeUsername | Changes displayed username, not the User ID; 7-day cooldown. | documented |
| 3 | /setPronouns | Sets pronouns shown on the default nameplate. | documented |
| 4 | /setPrimaryEmail | Changes the account's primary email. | documented |
| 5 | /addAlternateEmail | Adds an additional email, typically for Patreon linking. | documented |
| 6 | /requestAccountDeletion | Requests account deletion; completes after 7 days with cancellable warnings to account and email. | documented |
| 7 | /createGroup | Creates a group; requires an active supporter benefit (minimum Trailblazer tier). | supporter-gated |
| 8 | /getGroupInfo | Lists group members and metadata. | documented |
| 9 | /addMember | Adds a user to a group with a per-member storage quota in GB (-1 for unlimited). | documented |
| 10 | /removeMember | Removes a user from a group. | documented |
| 11 | /setMemberQuota | Changes a member's allowed group storage. | documented |
| 12 | /getGroupSpace | Shows how much storage the group uses. | documented |
| 13 | /shareStorageWithGroup | Shares your storage with a group. | requires Trailblazer tier or above |
| 14 | /changeGroupName | Renames a group. | documented |
| 15 | /requestRecordUsageJSON | Emails a JSON of all records using storage; "contains nearly the entire contents of your account". | documented |
| 16 | /requestRecordUsageReport | Emails a storage report; raw sums overcount because shared and "free" assets are counted per record. | documented |
| 17 | /shareStorageWithUser | Shares your storage with a user. | requires Builder tier or above |
| 18 | /getSharedStorage | Lists users and groups you share storage with, with amounts. | documented |
| 19 | /deleteRecord <record ID> | Deletes any record by ID, no confirmation, irreversible; recommended only for message-item records. | documented |
| 20 | /echo, /serverInfo, /makebaby | Test echo, server info, and a secret command. | documented |
| 21 | /ask <question> | Ask command (see Ask Command page). | documented |
| 22 | /addExitMessage, /listExitMessages | Submit or list custom exit messages. | requires applicable subscription tier |
| 23 | Cloud variable commands | Bot commands for cloud variables (see Cloud Variables page). | documented |
| 24 | Supporter-specific commands | Custom badges, headless server access code, shareable storage, exit messages. | supporter-gated |
| 25 | /requestDeleteRecovery | Recovers deleted items/worlds; emailed ZIP of record files to re-import; supporter-only (Stripe/Patreon); 30-day maximum window; "a LAST RESORT EMERGENCY OPTION", not guaranteed. | supporter-gated |
| 26 | Accessibility badges: /addHearingImpaired, /addColorBlind, /addVisuallyImpaired, /addMute (+ remove variants) | Self-assigned disability awareness badges. | documented |
| 27 | /addPotato, /removePotato | Self-assigned "old computer" potato badge. | documented |
| 28 | Pride badges: /addpridebadge <name>, /removepridebadge <name> | 30 pride flags available (Aegosexual ... TwoSpirit, StraightAlly); "possible to stack multiple pride flags". | as of Beta 2025.6.2.228 |
| 29 | 2FA setup | "Setup 2FA" button on the dash home; TOTP app needed. | documented |
| 30 | /enableLogin2FA, /disableLogin2FA | Opts in or out of requiring a 2FA code at login. | documented |

---

### Badges
URL: https://wiki.resonite.com/Badges

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Nameplate badges | Icons shown above a user's nameplate. | documented |
| 2 | Badge authenticity check | Overhead badges can be faked; verify Mentor/Moderator/Team status via the Session screen in the dash, where badges "cannot be edited". Impersonation violates the Usage Guidelines. | documented |
| 3 | Host badge (yellow star) | Marks the host user of the current session. | documented |
| 4 | Supporter badge | For Patreon or Subscription supporters. | documented |
| 5 | Yearly registration badges (2018 Spark, 2019 Flame, 2020 Bonfire, 2021 Firework, 2022 Snowflake, 2023 Dawn Spire) | Awarded by registration year. | documented |
| 6 | Baguette (Bread Day) badge | Shown on the anniversary of registration; migrated accounts get a second Bread Day. | documented |
| 7 | Durian Tester badge | For Durian beta testers. | documented |
| 8 | Live badge | Displayed automatically when Resonite detects you are live/streaming. | documented |
| 9 | Team badge | Resonite Team members (resonite logo). | documented |
| 10 | Moderator badge (blue shield) | Moderation team members. | documented |
| 11 | Mentor badge (green light bulb) | Volunteer Mentors. | documented |
| 12 | HTC Ambassador badge | Volunteers in HTC's Ambassador Program. | documented |
| 13 | Potato badge | Self-assigned; old or "Potato" computers. | documented |
| 14 | Disability awareness badges | Hearing Impaired, Color Blind, Speech Impaired, Vision Impaired; self-assigned via bot commands. | documented |
| 15 | Pride badges | 30 pride flags, self-assigned, stackable. | as of Beta 2025.6.2.228 |
| 16 | Competition badges (MMC) | Given for platform-wide competitions such as the Metaverse Maker Competition. | documented |
| 17 | Event badges | Given for virtual conventions and events: VBLFC 2021, VFE 2022, VKet 2024, VR JMOF 2025, Festa 3/4 (Ambassador and Participant), UniFesta Idea, UniFesta2024, LBE Competition 2025. | documented |
| 18 | Platform-specific badges | Linux, Headless (headless server mode), Mobile (Android) badges shown by the user's OS/runtime. | documented |
| 19 | Mysterious Fruit badges | Orange, Blueberry, Mango from a past April Fools; "The April Fools fruits were removed in update 2025.4.1.438". | removed |
| 20 | Volunteering badges | E.g. Translator badge for Multi Language UI contributors. | documented |
| 21 | Retired badges | A section of badges no longer given. | retired |
| 22 | Custom 2D badge (Picture / Icon Badge) | Supporter perk from Discoverer+: custom 2D image badge above the name, set with /set2DBadge, cleared with /clear2Dbadge. | supporter-gated |
| 23 | Custom 3D badge | Supporter perk from Trailblazer+: 3D object badge, set with /set3DBadge, cleared with /clear3Dbadge. | supporter-gated |
| 24 | Custom badge component whitelist | Only StaticTexture2D, StaticMesh, StaticShader, MeshRenderer, Spinner, Wiggler, Panner1D-4D, and Materials allowed; "components that aren't whitelisted are deleted" on upload; no ProtoFlux or external references. | documented |
| 25 | Injected badges | Users can inject custom badges with tools like the User Badge Manager; impersonating staff with badges is against the rules. | documented |
| 26 | Groups do not get badges | Confirmed in the FAQ section. | documented |

---

### Groups
URL: https://wiki.resonite.com/Groups

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Groups | Collects people together for collaborative projects; multiple groups per user allowed. | documented |
| 2 | Group Home World | A world per group matching user cloud home functionality; members can open and hang out. | documented |
| 3 | Group Inventory Folder | Shared folder where members save and share items; accessed via the "Inventories" button; a game restart may be needed after joining. Only members can access; public folders can be created from it. | documented |
| 4 | Group world publishing | A world published by a group shows in the world browser as "By:<Group Name>". | documented |
| 5 | Group creation gating | "Groups can currently only be created by Resonite Supporters"; minimum Trailblazer tier; "a couple higher tiers allow all the way up to three" groups. | supporter-gated |
| 6 | Creator-only management | "Only the group creator can manage a group"; no admin delegation to other members. | platform limitation, documented |
| 7 | Group storage model | Groups are created without storage; the creator or members with Shareable storage must share storage with the group (legacy groups excepted). | documented |
| 8 | Group badges | Groups do not get badges. | documented |

---

### Homes
URL: https://wiki.resonite.com/Homes

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Cloud Home | Default synced home ("the floating building in the sky"); loads on login; available on any computer after login; freely editable. | documented |
| 2 | Cloud Home template | By default you load into the team-maintained Cloud Home template; changeable via Favorite Home. | documented |
| 3 | Disable auto-load home | "Load cloud home on startup" setting (Settings -> Profile) or the -DoNotAutoLoadHome launch argument. | documented |
| 4 | Open Home button | Dash button that opens your home at any time (unless the favorite home was changed). | documented |
| 5 | Local Home | Built-in world not connected to the cloud; "stored only on your local machine"; usable as local storage for items and worlds. | documented |
| 6 | Local Home data-loss risks | Items saved there risk loss from database deletion, lost computer, damaged drive, OS reinstall, or corruption. | documented |
| 7 | Local Home: no avatar protection | In the Local Home you are not logged in, so the Avatar Creator's "Protect Avatar" option cannot be selected. | platform limitation, documented |
| 8 | Local Home: publishing blocked | World submissions from the Local Home stay stuck on "Publishing...". | platform limitation, documented |
| 9 | Focus Local Home via ProtoFlux | Use URL `resrec:///M-<Machine ID>/R-Home` with the Focus World node; requires having saved the local home once. | has known bug (issue #475) |
| 10 | Group Home | Extra home for group members; editable and openable by any member; created from a template via resrec:///<Group ID>/R-Home, editing a world orb, or Ctrl+V. | marked stub; creation method "currently non-functional" (issue #1144) |
| 11 | Saving homes | Saved by the Session Menu "Save Changes" button or "Exit and Save Homes" in the Exit Menu. | documented |
| 12 | Favorite Home | Any saved world can be set as your default home via the "Favorite Home" button on its world orb in inventory. | documented |
| 13 | Delete Home | Failproof deletion by messaging ` /deleterecord R-Home` to the Resonite contact. | documented |

---

### Supporting Resonite
URL: https://wiki.resonite.com/Supporting_Resonite

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Volunteering | Support via translation, becoming a Mentor, wiki editing, bug reporting, and contributing to open-source components. | documented |
| 2 | Open source status | Contributing to FrooxEngine itself "is not possible at the moment". | platform limitation, documented |
| 3 | Subscription (Stripe) | Preferred financial support "due to lower fees"; gives on-platform perks. | documented |
| 4 | Patreon | Gives on-platform perks. | documented |
| 5 | Merchandise | Sellfy store; "does not give any on-platform perks". | documented |
| 6 | /getbenefits | Bot command showing your current perks. | documented |
| 7 | Tier: Wanderer ($1/mo, $10/yr) | 5GB storage. Yearly option website-only. | documented |
| 8 | Tier: Explorer ($5/mo) | 25GB storage. | documented |
| 9 | Tier: Discoverer ($10/mo) | 50GB storage, Headless server software access, custom 2D badge. | documented |
| 10 | Tier: Pathfinder ($15/mo) | 75GB storage, headless, 2D badge, 1 exit message/month. | documented |
| 11 | Tier: Trailblazer ($20/mo) | 100GB storage, headless, 2D badge, 1 3D badge, group creation, shareable storage (group only), 1 exit message/month. | documented |
| 12 | Tier: Pioneer ($40/mo) | 200GB storage, headless, 2D badge, 1 3D badge, groups, shareable storage (group only), 1 exit message/month. | documented |
| 13 | Tier: Builder ($75/mo) | 500GB storage, headless, 2 exit messages, 2 3D badges, shareable storage with users and groups. | documented |
| 14 | Tier: Crafter ($150/mo) | 1TB storage, headless, 2 exit messages, 3 3D badges, shareable storage users and groups. | documented |
| 15 | Tier: Artisan ($300/mo) | 2TB storage, headless, 3 exit messages, 3 3D badges, shareable storage users and groups. | documented |
| 16 | Base storage | All registered accounts get 1GB; supporter tiers add an allotment on top. | documented |
| 17 | Headless perk | `/headlessCode` bot command returns a key to unlock the headless beta branch on Steam. | supporter-gated |
| 18 | Exit messages perk | From Pathfinder: submit short (2-3 sentence) public-appropriate messages shown at random on shutdown; monthly quota per tier; team can deny or remove messages. | supporter-gated |
| 19 | Shareable storage perk | Trailblazer+: share with a group; Builder+: share with a user; groups pool storage from multiple sharers. | supporter-gated |
| 20 | Groups perk | From Trailblazer: create groups (shared inventory, shared world ownership, collaboration). | supporter-gated |

---

### Locale
URL: https://wiki.resonite.com/Locale

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Multi-language UI | "Resonite supports multiple languages through the use of crowd-sourced translation files" (JSON, updated with the game). | documented |
| 2 | Locale selection | Default follows the system language; asked on first startup; change under Settings -> User Interface -> Locale -> Select Locale. | documented |
| 3 | Manual locale file replacement | Possible for testing translations before a build ships. | documented |
| 4 | Supported languages (25) | Czech, German, British English, English, Esperanto, Spanish, Estonian, Finnish, French, Hungarian, Icelandic, Japanese, Korean, Dutch, Norwegian, Polish, Portuguese (Brazil), Russian, Swedish, Thai, Turkish, Simple Chinese (zh-cn), Traditional Chinese (zh-tw), Ukrainian, Mongolian. Files hosted on github.com/Yellow-Dog-Man/Locale. | documented |
| 5 | Translation contribution | Contributions follow the readme on the Locale GitHub. | documented |

---

### List of public folders
URL: https://wiki.resonite.com/List_of_public_folders

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Community directory of public folders | Wiki page listing useful public folders; pasting a link into the game (dash "Paste from clipboard" or Ctrl-V) imports the folder. | "This page is still in development" |
| 2 | Resonite Essentials restore link | resrec:///G-Resonite/Inventory/Resonite%20Essentials restores the default folder. | documented |
| 3 | Starter Pack entry | Starter Pack folder link for new users. | documented |
| 4 | Meta meme folders index | Points to the separate list of meta meme folders. | documented |
| 5 | Folder listing rules | Listed folders must abide by the Resonite guidelines and contain no adult content; removal by edit or contacting a wiki editor. | documented |
| 6 | Folder link index (164 links) | Sortable table of ~164 resrec folder links from users and groups. | documented |

---

### List of groups
URL: https://wiki.resonite.com/List_of_groups

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Notable groups index | Lists 22 notable groups, e.g. Abnormally Rendered, Ancients of Resonite, Bright Spark, Contacts Plus, Creator Jam, Crystalline Shard, Fur Earthers, The Grand Oasis, HardLight, Metaverse Academia, The Neolanders, The Open Sourcerers, ResoFrancophone, Resonite Down Under, Resonite Furs Europe, Resonite Polska, Resonux, The Science Team, Team Lagom, Team Inverse, USFN, Voxel Bone Cloud. Each is individually managed by its group admins. | documented |

---

### Tutorials
URL: https://wiki.resonite.com/Tutorials

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Tutorial index | Wiki page indexing tutorials across: Resonite basics (controls, Patreon linking, email change, bug reporting videos), official tools, asset workflow, cloud features (submitting worlds, world paths, cloud variables, cloud spawning), avatars, building objects/environments, components, ProtoFlux, UIX, headless server, modding/plugins. | "might be somewhat out of date" |
| 2 | Networking and connections tutorials | How To Use Network Requests, Websockets, OSC, Twitch setup, streaming into Resonite. | documented |
| 3 | Community tutorial channels | YouTube channels of Jatsy, ProbablePrime, Flux; Japanese tutorial resources. | documented |

---

### Moderation
URL: https://wiki.resonite.com/Moderation

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | User Guidelines | All users must read and abide by the published guidelines; private sessions get exceptions when the organizer, participants, and legal guardians agree on less strict rules. | documented |
| 2 | Mute Users (regular user) | Stops only you from hearing the user's voice; Users tab of the Session section. | documented |
| 3 | Block Avatars | Hides a user's equipped avatar, replaced with simple spheres; from the user's contacts page. | documented |
| 4 | Mutual Block | Both users cannot see or hear each other; "will also ban them from your hosted sessions; they will be immediately kicked". | documented |
| 5 | Kick a User (session owner) | Immediately removes a user from the session; they can rejoin if session settings allow. | documented |
| 6 | Ban a User (session owner) | Removes the user and blocks rejoining this session until the ban is revoked. | documented |
| 7 | Ban a User from all of your sessions | Session-wide ban across every session you host, from the Contacts page; revocable in the Debug menu bans tab. | documented |
| 8 | Silence a User for all users | Host mutes a user for the whole session. | documented |
| 9 | Moderation Ticket Portal | Reports go to https://moderation.resonite.com/. | documented |
| 10 | Ticket types | Regular (needs email or Resonite/Discord username, two-way) and Anonymous (no response possible). | documented |
| 11 | Ticket topics | Report Player - Broken Guideline, Ban Appeal, Account Issues (signup/login/migration/recovery), Patreon, Report a Security issue, Rewards, Staff/Mentor/Moderator Complaint (readable only by Moderation Leads), General Inquiry. | documented |
| 12 | Ticket system workflow | Tickets visible to all moderators with per-ticket assignment; moderation Discord has a live ticket feed and per-ticket channels; tickets are archived after closure; canned acknowledgment within a day; decisions typically made as a group to prevent bias. | documented |
| 13 | Moderation Leads | Veer, Canadian Git, Dante. | documented |
| 14 | Moderator roster by region | Table of moderators by NA East / NA Central-West / Europe / Asia-Pacific. | table empty in the current wikitext |
| 15 | Moderator badge verification | Blue shield badge; verify via the session tab because nameplate badges can be altered. | documented |
| 16 | Mute Ban | User is silenced by default when entering a world; other users with silence ability can override. | documented, takes immediate effect |
| 17 | Listing Ban | Hides a user (e.g. offensive username) from the general public. | documented |
| 18 | Spectator Ban | Forces Spectator role in other users' worlds, blocks wearing the favorited avatar unless manually equipped; red username in the session screen. Cannot be combined with a Mute Ban. | documented |
| 19 | Public Ban | Blocks joining public or contacts(+) sessions; levels: Soft (can invite and be invited), Standard (cannot be invited, can invite), Hard (cannot invite or be invited). | documented |
| 20 | Account ban | Only certain Resonite Team members can ban an account; "usually only reserved for spam and scam bots, or users utilizing Resonite for illegal activities". | documented |
| 21 | Ban review and appeals | All bans reviewed by moderation leadership; first infractions short with escalation; appeals via a Moderation Ticket. | documented |
| 22 | Asset ownership lookup | Certain team members can look up the owner of an asset or inventory item in disputes. | documented |

---

### Mentors
URL: https://wiki.resonite.com/Mentors

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Mentor program | Volunteer program run by Mentor Leads, overseen by the Resonite Trust and Safety team; volunteers help and educate users, especially new players. | documented |
| 2 | Mentor identification | Unique green name color and green light bulb badge in-game. | documented |
| 3 | Finding a Mentor | Via the Resonite Discord #questions-help forum channel, or by naming your session to request help. | documented |
| 4 | Mentor Leads | Seven named leads oversee the program; listed on the public Mentor Matrix document. | documented |
| 5 | Mentor requirements | Must be over 18; proficiency with DevToolTip and Inspector; ability to create an avatar; willingness to teach. | documented |
| 6 | Mentor perks | Badge and nameplate color, Volunteer Team Discord access, Mentor Public Shared folder of tools/resources. | documented |
| 7 | Mentor Certification System | Compulsory onboarding/probation system for new mentors. | documented |
| 8 | Mentor Certification Centre | In-game world (resrec link) with quizzes and a training area; the application link there auto-fills fields such as your user ID. | documented |
| 9 | Mentor Program Application | Public application form (open to new applicants). | documented |
| 10 | Mentor Code of Conduct | Rules: follow guidelines, respect users, avoid bias/conflict, do not abuse the role, avoid disruptive tools, act polite, stay open to feedback; violations can lead to warning or removal; complaints via the Moderation Portal. | documented |
| 11 | No inactivity removal | Mentors are not removed for inactivity; status can change to "On Leave"; removal only for misconduct or guideline breaches. | documented |
| 12 | Unsustainable new user influx policy | Applications may pause if trainees exceed trainers or if the player base triples in a month; goal is at least one mentor per session during influxes. | documented |

---

### Resonite team
URL: https://wiki.resonite.com/Resonite_team

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Development team | Builds Resonite, maintains features, fixes bugs. | documented |
| 2 | Core development | Members "have access to Resonite systems, engine, and cloud infrastructure" (Frooxius Lead Engineer, ProbablePrime Technical Program Manager, Cyro Engineer known for Linux support and audio systems incl. ZitaReverb, Gawdl3y Engineer for cloud infrastructure and website, J4 Engineer for CI/CD and automation). | documented |
| 3 | Art team | Includes an Audio Designer (LacyBean) and others (Aegis_Wolf, Nexulan, RueShejn, Ryuvi, Theofilus). | documented |
| 4 | Marketing roles | Decoy and Rustybot (Marketing). | documented |
| 5 | Business team | Frooxius (Director), BobTheGood (Finance and B2B), CanadianGit (B2B), ProbablePrime (B2B / Policies), Veer, Dante, RetrowaveHyena (Project Manager). | documented |
| 6 | Community team | Nexulan (Community Director): runs official events, supports new communities, gathers feedback. | documented |
| 7 | Trust and safety team | Veer (Head of Trust & Safety), Dante (Support & Moderation Lead), CanadianGit (Moderation Lead); plus the volunteer Moderation team. | documented |
| 8 | Contacting the team | Via the Contact Us page. | documented |

---

### Branding
URL: https://wiki.resonite.com/Branding

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Press kit | Downloadable zip of up-to-date logos and fonts; latest version on the website. | documented |
| 2 | Branding Guidelines | Separate guideline page for using the branding kit. | documented |
| 3 | Brand color palette | Named colors in five groups: Neutrals (Dark #11151d, Mid #2b2f35, Mid-Light #86888b, Light #e1e1e0), Hero, Mid, Sub, Dark variants of Yellow, Green, Red, Purple, Cyan, Orange. | documented |
| 4 | PlatformColorPalette component | In-game component giving quick access to the brand colors; colors apply to things such as text via Text Formatting. | documented |

---

### Wiki contributions & translations
URL: https://wiki.resonite.com/Wiki_contributions_%26_translations

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Open community wiki | "Everyone regardless of their status in Resonite can edit the wiki"; account creation plus email verification required. | documented |
| 2 | Editing guidelines | Edit directly (no drafts process), progressive enhancement, style and formatting rules, categories, citations, accessibility (alt text), stub lists (Category:Stubs, ProtoFluxStubs, ComponentStubs). | documented |
| 3 | Component and node documentation effort | Wiki tracks documentation gaps for ProtoFlux nodes and Components with dedicated templates. | documented |
| 4 | Translations | Wiki page translation via Help:Translating. | documented |

---

### Basic controls
URL: https://wiki.resonite.com/Basic_controls

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Desktop controls | Escape opens/closes the Dash; Left Mouse or Y = Primary (interact/UI/tool); Right Mouse = Grab; T or Middle Mouse = Context Menu; R or Mouse Button 4 = Secondary; WASD = move; Space = jump (walk/run) or move up (fly and noclip). | documented |
| 2 | Valve Index controller mapping | A button dash, Trigger primary (toggles laser), Grip grab, B context menu, Touchpad secondary, Thumbstick move/rotate (press to jump). | documented |
| 3 | Quest / Rift S / CV1 / Cosmos / WMR Type 2 mapping | X button dash, Trigger primary, Grip grab, Y context menu, Thumbstick move/rotate (press jump/secondary). | documented |
| 4 | Vive Wand mapping | Menu button context menu (hold left to open/close dash), Trigger primary, Grip grab, Touchpad secondary and movement (center press jump). | documented |
| 5 | WMR Type 1 mapping | Menu context menu/dash, Trigger primary, Grip grab, Touchpad secondary/jump, Thumbstick move/rotate. | documented |
| 6 | Valve Steam Frame mapping | Menu opens dash, Trigger primary, Grip grab, X/Right D-pad context menu, Thumbstick move/rotate (press jump/secondary). | controller marked "Interim" |
| 7 | Supported controller gallery | Control diagrams for Desktop, Index, Vive, WMR (two types), Rift CV1, Rift S, Quest 2, Cosmos, Steam Frame. | documented |

---

### Installing Resonite
URL: https://wiki.resonite.com/Installing_Resonite

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Steam distribution | Resonite is distributed through Steam (app 2519830). | "plans to offer Resonite through various distribution channels" are future/planned |
| 2 | Windows install | Standard Steam install. | documented |
| 3 | Linux install | Playable on Steam; "not yet feature-complete compared to the Windows version"; known issues: test-card logo at launch (still starts), desktop mirror and clipboard functionality may not work; see Linux VR Setup. | platform-limited |
| 4 | Alpha branches | Steam alpha branches for public testing. | documented |

---

### Avatar Importing Guide
URL: https://wiki.resonite.com/Avatar_Importing_Guide

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | .resonitepackage import | Drag-and-drop the package into the window or use the File Browser (not in the Local Home). | documented |
| 2 | UnitySDK | Resonite Unity SDK for importing Unity assets and initial avatar setup, including converting some shaders; "being developed". | in development |
| 3 | .blend direct import | Blender files import directly if Blender is installed. | documented |
| 4 | .glb/.gltf export path | Recommended Blender export path for finer control; shape keys need "Use Sparse Accessor if Better" unchecked; Draco mesh compression is not supported (issue #155). | documented |
| 5 | .fbx import | Direct import but not recommended: variants differ by version/export options; Blender leaf-bones can affect finger positioning. | documented |
| 6 | .unitypackage handling | Not directly importable; extract assets (web or offline extractors listed) then import, or use the UnitySDK. | documented |
| 7 | .vrm import | Use the community ResoPon VRM converter, or rename to .glb and import (works only with 0.x VRM versions due to compression, issue #7). | documented |
| 8 | Meter scale | Resonite uses meters; the importer can scale to average human height ("Auto Humanoid Height"). | documented |
| 9 | Texture guidance | .webp recommended (faster, smaller than PNG); in-Resonite texture edits re-save as WEBP; 2048x2048 suggested; resize before import to save cloud storage. | documented |
| 10 | Animated texture atlas | Panner2D, AtlasInfo, UVAtlasAnimator components support atlas-based animated textures. | documented |
| 11 | Model import dialog options | 3D Model; Regular/Avatar; Auto Humanoid Height; Advanced Settings: Scale, Material and Prefer Specular (PBS Specular recommended, XiexeToon alternative), Spawn Material Orbs. | documented |
| 12 | Clothing import | Same as avatar import but via the Advanced button with "Setup IK" unticked, producing a rigged mesh to attach later. | documented |
| 13 | Builder permission requirement | Importing requires Builder permission in the current world and cannot be done in the Local Home. | documented |

---

### Guide for visiting users
URL: https://wiki.resonite.com/Guide_for_visiting_users

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Player-hosted model | "Resonite isn't the host, you are." Creating an instance makes your computer the server; leaving or crashing kicks everyone; headless servers are the community workaround. | documented |
| 2 | Multiple simultaneous worlds | Joining a world does not disconnect the current one; worlds switch like browser tabs in the World browser (Ctrl+Tab on desktop). | documented |
| 3 | Age policy | Terms of service require all players 16 or older; adult content only in private or hidden sessions with all participants 18+ and consenting. | documented |
| 4 | Staff accessibility | Users can talk to staff directly during Office Hours, on Discord, or in-world. | documented |
| 5 | Mentors as welcome committee | Certified volunteers with green lightbulb badges help new players. | documented |
| 6 | Platform comparison guides | Subpages: Guide for VRChat users, RecRoom users, Second Life users, Minecraft users, NeosVR users. | documented |

---

### Frequently Asked Questions
URL: https://wiki.resonite.com/Frequently_Asked_Questions

| # | Feature (as the wiki names it) | What it does | Status notes |
|---|---|---|---|
| 1 | Platform support | Windows and Linux; "all of the major headsets, including SteamVR/OpenVR, Oculus, and Windows Mixed Reality (via SteamVR)". | documented |
| 2 | Tracker support | "up to 64" SteamVR trackers; 8 for Full Body Tracking (feet, knees, hip, chest, elbows); extra trackers can track objects. | documented |
| 3 | Leap Motion finger tracking | Supported peripheral for finger tracking. | documented |
| 4 | Eye/Face tracking | Supported "via a number of methods including OSC". | documented |
| 5 | etee controllers | Supported controller. | documented |
| 6 | Haptics | "supports a wide selection of Haptics". | documented |
| 7 | Hardware dev kit program | Hardware developers can request integration via a Feature Request or contact form. | documented |
| 8 | Hardware requirements | Quad-core CPU (i5-4590 / FX-8350 or newer), 8GB RAM recommended (16-32GB better), GTX 1060 / RX 570 class VR GPU. | documented |
| 9 | Windowed mode | Alt+Enter toggles a window; command line arguments set window state and resolution (`-screen-fullscreen 0 -screen-width 1280 -screen-height 720`). | documented |
| 10 | Desktop (screen) mode | Runs without VR by default; toggle from VR with F8. | "screen mode is under active development" |
| 11 | Gamepad support | "preliminary support for gamepads": moving, turning, jumping, context menu. | preliminary |
| 12 | Open source status | FrooxEngine core is not open source; Renderite IPC interface, Unity.Renderer, and UnityShaders are MIT licensed; "some experiments down this path are in progress". | partial open source |
| 13 | Modded clients | Modding allowed per the Mod and Plugin Policy page. | documented |
| 14 | Engine architecture | Custom FrooxEngine (since ~2015, ~500k lines), runs on .NET 9/10 after "The Splittening"; Unity is only the renderer, with plans to replace it (discussion #5831). | renderer replacement planned |
| 15 | Rules / Guidelines | Public User Guidelines; "Be excellent to each other." | documented |
| 16 | Adult content policy | "Yes, but only in private sessions." | documented |
| 17 | Reporting users | Moderation website reports; self-resolution via permissions and muting preferred first. | documented |
| 18 | Permissions system for protection | Worlds ship with creator-set permissions; session hosts can assign permission levels per user. | documented |
| 19 | Staff identification | Team: rainbow or yellow name + logo badge; Moderators: blue name + blue shield; Mentors: green name + green bulb; verifiable in the session menu. | documented |
| 20 | Tutorials | Wiki Tutorials plus community help. | documented |
| 21 | Basic VR control scheme | Joystick locomotion, trigger primary, joystick/touchpad click secondary (jump, tool use), grip grab, context menu for context-sensitive actions, undo/redo, locomotion modes. | documented |
| 22 | Default avatar access | Avatars folder inside Resonite Essentials contains the default avatar; more via public folders and worlds. | documented |
| 23 | Avatar Creator | Turns any object into an avatar; in the Dash Home section; align HMD and hand spheres, optionally hips and feet for full-body tracking. | documented |
| 24 | Avatar quick-equip | Select in inventory then "Equip avatar"; world-placed avatars equip by clicking. | documented |
| 25 | Finding users | Active sessions listed at the top of the Worlds tab; "Active Sessions" preset filters to occupied sessions. | documented |
| 26 | World exploration / Featured preset | World Browser in the Dash Worlds section; Featured preset showcases team-picked worlds; tag search and themed presets. | documented |
| 27 | Invite Here | Contacts button on the dash: select a friend and press Invite Here to invite them to your session. | documented |
| 28 | Session visibility control | Session menu settings set privacy "anywhere in the range from Anyone to Nobody/Invited Users". | documented |
| 29 | Invisible status default | "While your status is set to Invisible, all sessions you create will be set to private by default." | documented |
| 30 | Multi-session navigation | Sessions stay open until closed or removed (e.g. AFK kick); active sessions listed first with a yellow border; switch with Focus; close with the X or the dash close world button. | documented |
| 31 | Voice modes: Mute, Whisper, Normal, Shout, Broadcast | Voice facet on the dash: Mute toggles silence; Whisper bubbles dampen outside noise and hide you from outside listeners; Normal is spatialized; Shout increases volume and range; Broadcast disables spatialization (heard anywhere). | documented |
| 32 | Noclip escape | Context menu locomotion button lets you pick an available locomotion mode such as Noclip to escape being stuck. | documented |
| 33 | Undo | Context menu Undo button reverts actions like moving objects. | documented |
| 34 | Emergency respawn gesture | Hold controllers to your face, hold one grip and both context menu buttons, wait for vibration. | documented |
| 35 | Emergency disconnect gesture | Hold controllers to your face and both context menu buttons to leave a world immediately. | documented |
| 36 | Add Contact | Click a nameplate and press Add Contact, or search in the Contacts page. | documented |
| 37 | UI privacy | Others cannot see your UI by default; context menus and interaction lasers can be publicly visible. | documented |
| 38 | Saving objects to inventory | Grab an object and press save in the context menu or inventory; cannot save into public folders such as Essentials; some worlds/objects have permissions that prevent saving. | documented |
| 39 | Inventory organization | New folders via the green plus button; rearranging requires spawn, re-save, delete (streamlined in a future UI update). | documented |
| 40 | Public folders (orange) | Publicly listed user folders; create with the envelope icon; copy link via context menu; unpublish with the purple hand icon; "not intended for use in sharing sensitive data". | documented |
| 41 | Private item sharing | Let a contact save a copy, or send items via the messaging system (green plus in the Contacts UI). | documented |
| 42 | Asset import methods | Drag-and-drop, copy-paste of assets or links, Paste Content From Clipboard in the session menu, and the in-dash File Browser; importer UI appears for many assets. | documented |
| 43 | Supported asset kinds | "Models, textures, sounds, fonts, LUTs, and more". | documented |
| 44 | Protect Avatar | Avatar Creator option that "prevent[s] other users from equipping or saving a copy of your avatar". | documented |
| 45 | Missing textures fix | Material Tool and DevTool re-assign textures via the Material Inspector. | documented |
| 46 | Rig requirements | General bone naming convention and hierarchy; other-platform rigs generally compatible; full list on the rig requirements page. | documented |
| 47 | Custom shaders | "Custom shaders are not supported at this time, as there is no way to compile JIT shaders at runtime"; effects achievable with ProtoFlux and components instead. | platform limitation |
| 48 | DynamicBoneChain | Physics for hair/tails: attach the component, Setup From Children; adjustable elasticity, gravity, IsGrabbable; bones can be brushed by hand. | documented |
| 49 | Default avatar favorite | Purple heart button favorites an avatar as default. | documented |
| 50 | Home world change | Set Home button on a saved world orb; only worlds you created or saved copies of. | documented |
| 51 | Avatar fit tuning | VRIK ArmLengthMlp per arm; VRIKAvatar HeightCompensation, also reachable through the Full Body Calibrator. | documented |
| 52 | Full Body Calibrator | Dash Home tool: set real height, confirm trackers, Start Tracker Calibration, then avatar calibration; needed once per tracker placement. | documented |
| 53 | FBT fitting guidance | Height compensation slider (~0.92-0.95 start), lower hip targets, raise foot targets to fix sinking. | documented |
| 54 | SDK stance | "Resonite does not have a native SDK"; workflow is in-game; a UnitySDK is in development. | documented |
| 55 | ProtoFlux | Node-based visual scripting language powering gadgets, toys, and game mechanics. | documented |
| 56 | Streaming with Mirror To Display | Camera/Streaming tool option mirrors to your display; "a LIVE badge will appear over you head to notify other users that you are recording"; Camera Control panel offers camera manipulation. | documented |
| 57 | OBS integration | Camera control panel OBS buttons use obs-websocket to remotely launch and start recording/streaming. | documented |
| 58 | Twitch chat integration | Type a channel name to view Twitch chat in-game; pin it to yourself or make it publicly visible. | documented |
| 59 | Tools | Creation tools: brushes, DevTool, Material Tool, ProtoFlux Tool, Grabbable Setter Tool, Character Collider Setter Tool; found in Essential Tools folder. | documented |
| 60 | Locomotion Modules | Worlds define available locomotion; creators can modify or remove modes; speed, jump height, and climbing vary per world. | documented |
| 61 | Storage over pledge pause | Over-quota accounts cannot save to cloud; support tickets can temporarily raise the limit. | documented |
| 62 | Patreon linking | Automatic within six hours if emails match; otherwise /setPrimaryEmail or /setAlternateEmail; perks assign within six hours of charging. | documented |
| 63 | 2FA | Setup via the tools facet "Setup 2FA"; /enableLogin2FA and /disableLogin2FA; "Remember Me" skips code entry and its token invalidates on each login; secret and recovery codes must be kept or access is permanently lost. | documented |
| 64 | Headless 2FA | Headless clients support 2FA login; auto-login in the config file does not work with 2FA, only the dynamic "login" command. | documented |
| 65 | Account deletion | Via the Resonite Bot (see /requestAccountDeletion). | documented |
| 66 | Bug reporting | GitHub issue tracker (Yellow-Dog-Man/Resonite-Issues) with logs; security issues via the Security policy. | documented |
| 67 | Sync errors | Sync problems handled by the Sync Errors guide; database issues by Relocate Resonite Folders / Database repair. | documented |
| 68 | OS support limits | Windows 7 unsupported (past End of Life); Windows 10 N needs the Media Feature Pack. | platform-limited |
| 69 | Oculus/SteamVR runtime forcing | Run through the Oculus runtime or force SteamVR via launcher options or the -SteamVR / -RiftTouch command line arguments. | documented |
| 70 | VLAN networking issue | Misconfigured VLANs can log you out or break contacts; fix network gear config to pass only the intended VLAN. | documented |
| 71 | No cryptocurrency or NFTs | "No" to cryptocurrency, NFTs, and future NFT/crypto plans. | documented |

---

## Components that imply features

Capability classes inferred from component names in the category member lists (comp_ lines of the members summary). Status "inferred from component names" unless noted.

| # | Capability class (from components) | Components it covers | Status notes |
|---|---|---|---|
| 1 | Cloud-linked objects: contact links, inventory links, group home orb management, cloud storage space indicator, login management, world submission | Cloud category: ContactLink, HomeGroupOrbManager, InventoryLink, LegacyCloudStorageSpaceIndicator, OneTimeVideoPlayerTrigger, PatreonSkyController, UserLoginManager, WorldSubmitter | inferred from component names; "Legacy" prefix on the storage indicator suggests a superseded UI |
| 2 | Permission gating of world objects and interactions | Permissions category (11): AvatarObjectPermissions, CameraPermissions, GrabbablePermissions, InteractionHandlerPermissions, LocomotionPermissions, ResoniteLinkPermissions, ScreenViewPermissions, TouchablePermissions, UserPermissions, VoicePermission, WorldPermissions | inferred from component names; the Permission system page confirms these drive the default Roles slot |
| 3 | User tracking streams: eye tracking, finger pose, mouth tracking, transform streaming, user audio streaming | Users category: EyeTrackingStreamManager, FingerPoseStreamManager, MouthTrackingStreamManager, TransformStreamDriver, UserAudioStream, InteractionHandlerStreamDriver | inferred from component names |
| 4 | User presence and spawning infrastructure: spawn areas/arcs, away indicators, join audio indicators, tracked device placement, tracker control, user info/root | Users category: CommonSpawnArea, SimpleAwayIndicator, SimpleUserSpawn, SpawnArc, TrackedDevicePositioner, TrackerController, UserInfo, UserJoinAudioIndicator, UserRoot | inferred from component names |
| 5 | Userspace audio device volume control | Userspace category: AudioDeviceVolume | inferred from component names |
| 6 | World linking and session status: world links, world orbs, session info, focused world status, session/world capture thumbnails, world close actions, cross-world physics and touch links | World category: CharacterColliderWorldLink, FocusedWorldStatus, SessionCaptureThumbnailSource, SessionInfoSource, TouchWorldLink, WorldCaptureThumbnailSource, WorldCloseAction, WorldLink, WorldOrb, WorldTextureThumbnailSource | inferred from component names; world orb and world link concepts confirmed on World orb page |
| 7 | Object lifecycle on user events and spawners | Transform category: DestroyOnUserLeave, DestroyWithoutChildren, ObjectRoot, RandomObjectSpawner | inferred from component names |
| 8 | Voice and audio modifiers for grabbed users and random playback | Media category: ChildParentAudioClipPlayer, GrabbableUserVoiceModifier, RandomAudioClipPlayer | inferred from component names |
| 9 | Audio engine: clip players (single, multi, lerping), listener, output, reverb zones, Zita reverb, filter blending | Audio category: AudioClipPlayer, AudioFilterBlendWrapper, AudioListener, AudioOutput, AudioReverbZone, AudioZitaReverb, LerpingMultiClipPlayer, MultiAudioClipPlayer | inferred from component names; AudioZitaReverb confirmed on Resonite team page (Cyro audio systems) |
| 10 | Localization system: locale drivers, current locale info, locale author credits | Localization category: CurrentLocaleInfo, LocaleActiveDriver, LocaleAuthorsInfo, LocaleStringDriver | inferred from component names; confirmed by Locale page |
| 11 | Record metadata: comments and licenses on records | Metadata category: Comment, License | inferred from component names |
| 12 | External network integrations: Twitch interface and WebSocket client | Network category: TwitchInterface, WebsocketClient | inferred from component names; Twitch chat confirmed on FAQ page |
| 13 | Developer/debug tooling: distance visualizers, debug feeds, hand offset compensation, locomotion simulator, scene hierarchy feed, users debug, world debug, dev mode controller, fake Vive tracker, sine wave test source, footstep visualizer | Debug category (27): DebugBoxDistance, DebugConeDistance, DebugFeed, DebugFieldAdapter, DebugHands, DebugHandOffsetCompensation, DebugHapticPoint, DebugLinePoint, DebugLocomotionSimulator, DebugSceneHierarchyFeed, DebugSettingListener, DebugSphereRaycast, DebugSphereSectorDistance, DebugTangentSpace, DebugTestMeshThroughput, DebugTextureIssue, DebugTransform, DebugUsers, DebugVector, DebugWorld, DevModeController, FootstepEventDebugVisualizer, RectTransformComputedProperties, SubmeshDebug, TestFakeViveTracker, TestSineWaveSource, DebugFieldAdapterTest | inferred from component names |
| 14 | In-game wizards: asset optimization, cubemap creation, texture packing/unpacking, world light sources, world text renderer | Wizards category: AssetOptimizationWizard, CubemapCreator, TexturePackingWizard, TextureUnpackingWizard, WorldLightSourcesWizard, WorldTextRendererWizard | inferred from component names |
| 15 | Interaction system: grabbers, interaction handlers and lasers, pointer control, touchables | Uncategorized: Grabber, InteractionHandler, InteractionHandlerRelay, InteractionLaser, PointerInteractionController | inferred from component names |
| 16 | Input simulation and haptics: hand simulator, head simulator, haptic manager, vibration device relay | Uncategorized: HandSimulator, HeadSimulator, HapticManager, VibrationDeviceRelay | inferred from component names |
| 17 | Capture and streaming support: photo capture manager, external camera separation point | Uncategorized: PhotoCaptureManager, ExternalCameraSeparationPoint | inferred from component names; camera/streaming tools confirmed on FAQ page |
| 18 | Full-body IK and avatar rigging | Uncategorized: VRIK, VRIKAvatar, UserPoseController | inferred from component names; VRIK and HeightCompensation confirmed on FAQ page; new in-house IK system on the Roadmap |
| 19 | Screen and desktop mode controllers | Uncategorized: ScreenController, ScreenModeController, OverlayManager, GridContainerScreen, BoxInterface, CylinderInterface, SphereInterface | inferred from component names |
| 20 | In-game settings system: settings dialog, setting sync, type group volume sliders, audio output device settings | Uncategorized: SettingsDialog, SettingSync, SettingValueActionProxy, AudioTypeGroupVolumeSlider, AudioOutputDeviceSettings | inferred from component names; settings rework confirmed on Roadmap |
| 21 | Undo system | Uncategorized: UndoManager, UndoListRoot | inferred from component names; undo confirmed on FAQ page |
| 22 | Asset import dialogs: image, model, video; VHACD convex decomposition dialog | Uncategorized: ImageImportDialog, ModelImportDialog, VideoImportDialog, VHACD Dialog | inferred from component names; importer UI confirmed on FAQ page |
| 23 | World building helpers: glue, item shelf, slicing volume and plane slicer, repulsion tree, snap node, spawn or destroy, gizmos (light, material, mesh, sphere collider, text, ico sphere) | Uncategorized: Glue, GlueVisualizer, ItemShelf, SlicingVolumeVisualizer, VolumePlaneSlicer, RepulsionTreeItem, RepulsionTreeSimulator, SnapNode, SpawnOrDestroy, LightGizmo, MaterialGizmo, MeshGizmo, MeshRendererGizmo, SphereColliderGizmo, TextGizmo, IcoSphereMeshGizmo | inferred from component names |
| 24 | User state indicators: talk visualizer, boolean user override, local variable sync | Uncategorized: TalkVisualizer, BooleanUserOverride, LocalVariableSync | inferred from component names |
| 25 | Legacy content compatibility adapters (Neos import era) | Uncategorized: LegacyAdapter plus Legacy*Adapter/Converter components (AlignmentSizing, AnimationType, CircleSegmentMesh, Direction, Distribution, Gravity, LightsModule, RangeMapper, RendererSwitcher, Rotation3D, Rotation, TrailsRibbon, Transform) | inferred from component names |
| 26 | Type conversion drivers | Uncategorized: Convertible*Driver for Bool, Byte, Char, Decimal, Double, Float, Int, Long, Sbyte, Short, Uint, Ulong, Ushort | inferred from component names |
| 27 | Session and world UI: world close dialog, world configuration permissions, world load progress, world orb saver | Uncategorized: WorldCloseDialog, WorldConfigurationPermissions, WorldLoadProgress, WorldOrbSaver | inferred from component names |
| 28 | Userspace shell: userspace root, facet anchors, laser priority, pointer | Uncategorized: Userspace, UserspaceFacetAnchor, UserspaceLaserPriority, UserspacePointer | inferred from component names |
| 29 | Miscellaneous creation utilities: reference drives and tags, set value/reference/type, field drives, consumables, app version driver, time diagnosis, reference tag, value tag, transfer grabbable, update transform, glowing sphere toggle, UV adapter, slot component receiver | Uncategorized: FieldDriveReceiver, ReferenceDriveReceiver, ReferenceTag, ValueTag, SetAssetReference, SetReference, SetType, SetValue, Consumable, AppVersionDriver, TimeDiagnosis, TransferGrabbable, UpdateTransform, GlowingSphereToggle, UV Vertical Adapter, SlotComponentReceiver, RadiantDashButton, LabelContentDriver | inferred from component names |

---

## Pages that were missing, redirects, or unclear

- Worlds (https://wiki.resonite.com/Worlds) is a disambiguation page, as expected; it was read locally and needs no fetch.
- Resonite_Bot.wiki in pages/ was a `#REDIRECT [[Resonite bot]]`; the target page was present locally at pages2/Resonite_bot.wiki and was used. No online fetch was needed for any page in this set.
- Tutorial:World creation basics carries an "under construction" notice; its Buildings "Basics" section is empty and Color Splat Materials is flagged as needing content. Some descriptions there are thin.
- Permission system is marked {{stub}} on the wiki.
- Group Home creation is documented as "currently non-functional" (GitHub issue #1144); the Homes page is also tagged a stub.
- The Moderation page's moderator roster table is empty in the wikitext (no moderator names listed, only leads).
- The Roadmap page states no formal roadmap exists; items listed are announcements, GitHub boards, and discussions rather than a status-tracked roadmap.
- Headless subpages (Setup, Managing Worlds, Docker, Configuration File, Commands, Troubleshooting, Loading a specific world, ARM, .NET migrations) are referenced but were not part of this page set; only their existence is recorded here.
- The FAQ mentions `-RiftTouch` and `-SteamVR` command line arguments that do not appear on the Command line arguments page; both are recorded from the FAQ only.
- The OWO haptic vest argument (`-EnableOWO`) exists in the Command line arguments wikitext only as a commented-out block pending Resonite-Issues #186; treat it as non-functional.
- FAQ "How can I help improve Resonite?" states there is currently no procedure for accessing early builds, which conflicts loosely with Installing_Resonite's "Alpha Branches" note (public testing branches); both statements are recorded as written on their pages.


---

## Part D: FrooxEngine component and ProtoFlux capability inventory

Source: Resonite wiki (https://wiki.resonite.com). Category member lists come from the downloaded category summary; component descriptions come from the component pages listed in the "Components looked up" section; engine facts come from the FrooxEngine and Architecture Overview pages.

Category counts observed in the summary (34 component categories): Assets 19, Audio 8, Cloud 8, Common UI 1, Data 14, Debug 27, Generators 1, Hidden 247, Input 0, Interaction 1, Localization 4, Locomotion 0, Media 3, Metadata 2, Misc 0, Network 2, Permissions 11, Physics 1, ProtoFlux 3, Radiant UI 3, Relations 3, Rendering 29, Tools 30, Transform 4, UI 0, UIX 3, Uncategorized 117, Users 15, Userspace 1, Utility 36, Wizards 6, World 10, ComponentStubs 28. The total wiki component inventory is roughly 600 pages, of which 247 sit in Hidden.

### Component capability map

One row per capability class. "Verified how" says whether a component page was read (with the page URL) or the capability is inferred from component names in the category list.

| Category | Capability class | Components that stand for it | Verified how |
|---|---|---|---|
| Assets | Texture asset holding (2D, 3D, cubemap) | StaticTexture2D, StaticTexture3D, StaticCubemap | inferred from component name |
| Assets | Mesh, audio, font, shader, document, binary, gaussian splat asset holding | StaticMesh, StaticAudioClip, StaticFont, StaticShader, StaticDocument, StaticBinary, StaticGaussianSplat | inferred from component name |
| Assets | Animation asset holding | StaticAnimationProvider | inferred from component name |
| Assets | Localization data holding | StaticLocaleProvider | inferred from component name |
| Assets | Render texture (GPU target usable as texture) | RenderTextureProvider | component page read: https://wiki.resonite.com/Component:RenderTextureProvider |
| Assets | Live view of a desktop monitor as a texture, userspace only | DesktopTextureProvider | component page read: https://wiki.resonite.com/Component:DesktopTextureProvider |
| Assets | Sprite slicing of a 2D texture | SpriteProvider, ItemTextureThumbnailSource | component page read: https://wiki.resonite.com/Component:SpriteProvider |
| Assets | Video playback that is both a texture and an audio source | VideoTextureProvider | component page read: https://wiki.resonite.com/Component:VideoTextureProvider |
| Assets | Pre-load a saved object (record) as an asset before spawning it | StaticSavedObjectProvider | component page read: https://wiki.resonite.com/Component:StaticSavedObjectProvider |
| Assets | Placeholder texture | NullTextureProvider | inferred from component name |
| Audio | Single clip playback with play, stop, pause controls and a shared playback state | AudioClipPlayer | component page read: https://wiki.resonite.com/Component:AudioClipPlayer |
| Audio | Multi-clip and crossfading playback | MultiAudioClipPlayer, LerpingMultiClipPlayer | component page read: https://wiki.resonite.com/Component:MultiAudioClipPlayer |
| Audio | Spatial sound output from any audio source | AudioOutput | component page read: https://wiki.resonite.com/Component:AudioOutput |
| Audio | Listener that hears world audio and can act as a virtual microphone | AudioListener | component page read: https://wiki.resonite.com/Component:AudioListener |
| Audio | Reverb zones with per-listener blend weights | AudioReverbZone, AudioZitaReverb, AudioFilterBlendWrapper | component page read: https://wiki.resonite.com/Component:AudioZitaReverb |
| Audio | Playback of clips on child add or remove | ChildParentAudioClipPlayer (Media) | component page read: https://wiki.resonite.com/Component:ChildParentAudioClipPlayer |
| Audio | Random clip selection | RandomAudioClipPlayer (Media) | inferred from component name |
| Audio | Per-type volume control (for example separate music and voice volume) | AudioTypeGroupVolumeSlider (Uncategorized), AudioDeviceVolume (Userspace) | component page read: https://wiki.resonite.com/Component:AudioDeviceVolume |
| Audio | Voice modification attached to a grabbable (marked deprecated on its page) | GrabbableUserVoiceModifier (Media) | component page read: https://wiki.resonite.com/Component:GrabbableUserVoiceModifier |
| Cloud | Open a user's contact page by clicking an object | ContactLink | component page read: https://wiki.resonite.com/Component:ContactLink |
| Cloud | Item that acts as an inventory folder when saved | InventoryLink | component page read: https://wiki.resonite.com/Component:InventoryLink |
| Cloud | Publish a world to a group or listing | WorldSubmitter | component page read: https://wiki.resonite.com/Component:WorldSubmitter |
| Cloud | Manage a dictionary of world orbs for a group home | HomeGroupOrbManager | component page read: https://wiki.resonite.com/Component:HomeGroupOrbManager |
| Cloud | Login flow | UserLoginManager | inferred from component name |
| Cloud | Cloud storage quota display | LegacyCloudStorageSpaceIndicator | inferred from component name |
| Cloud | Gate a video to play once | OneTimeVideoPlayerTrigger | inferred from component name |
| Cloud | Show supporter names in the sky (legacy) | PatreonSkyController | component page read: https://wiki.resonite.com/Component:PatreonSkyController |
| Common UI | Generic 2D container | GenericUIContainer | inferred from component name |
| Data | Typed value storage: field, list, array, dictionary | ValueField, ValueList, ValueArray, ValueDictionary | component page read: https://wiki.resonite.com/Component:ValueArray |
| Data | Typed reference storage: field, list, dictionary keyed by unique keys | ReferenceField, ReferenceList, ReferenceDictionary | component page read: https://wiki.resonite.com/Component:ReferenceDictionary |
| Data | Type storage: field, list, dictionary | TypeField, TypeList, TypeDictionary | component page read: https://wiki.resonite.com/Component:TypeDictionary |
| Data | Delegate storage | DelegateTag | component page read: https://wiki.resonite.com/Component:DelegateTag |
| Data | Side metadata for photos, audio and files | PhotoMetadata, AudioMetadata, FileMetadata | inferred from component name |
| Debug | Visualize shapes and distances (box, cone, sphere, sector, line, vector, tangent space) | DebugBoxDistance, DebugConeDistance, DebugSphereRaycast, DebugSphereSectorDistance, DebugLinePoint, DebugVector, DebugTangentSpace, DebugTransform | inferred from component names |
| Debug | Live data feeds of engine state | DebugFeed, DebugSceneHierarchyFeed, DebugUsers, DebugWorld, DebugSettingListener | inferred from component names |
| Debug | Tracking and hand debug (fake vive tracker, hand offsets) | DebugHands, DebugHandOffsetCompensation, TestFakeViveTracker | inferred from component names |
| Debug | Simulate locomotion and test throughput | DebugLocomotionSimulator, TestSineWaveSource, DebugTestMeshThroughput, DebugTextureIssue | inferred from component names |
| Debug | Toggle developer mode and visualize computed values | DevModeController, RectTransformComputedProperties, SubmeshDebug, FootstepEventDebugVisualizer, DebugFieldAdapter, DebugFieldAdapterTest, DebugHapticPoint | inferred from component names |
| Generators | Procedural maze generation with baking | MazeGenerator | component page read: https://wiki.resonite.com/Component:MazeGenerator |
| Hidden | In-editor editors for every member type (bool, color, enum, quaternion, slider, list, delegate, nullable, primitive, texture ref) | BooleanMemberEditor, ColorMemberEditor, EnumMemberEditor, QuaternionMemberEditor, SliderMemberEditor, ListEditor, DelegateEditor, NullableMemberEditor, PrimitiveMemberEditor, TextureRefEditor, FieldEditor, RefEditor, BlendshapeWeightListEditor | inferred from component names |
| Hidden | Settings dialogs and sync for every engine subsystem (audio in and out, rendering, textures, locomotion, grabbing, VR, tracking smoothing, laser, dash, locale, privacy, network, platform integrations) | AudioVolumeSettings, AudioInputDeviceSettings, AudioPerformanceSettings, RenderingQualitySettings, TextureQualitySettings, LocomotionSettings, GrabbingSettings, GeneralVRSettings, TrackingSmoothingSettings, LaserSettings, DashSettings, LocaleSettings, MediaPrivacySettings, MessagingPrivacySettings, RealtimeNetworkingSettings, SteamIntegrationSettings, DiscordIntegrationSettings, TwitchInterfaceSettings, and about 40 more | inferred from component names |
| Hidden | Gizmo system for translating, rotating and scaling objects, plus gizmo-to-target wiring and snap points | AxisTranslationGizmo, PlaneTranslationGizmo, VolumeTranslationGizmo, RotationGizmo, AxisRotationGizmo, ScaleGizmo, BoxGizmo, ConeGizmo, SphereGizmo, SlotGizmo, VectorGizmo, GizmoLink, PointAnchor | component page read: https://wiki.resonite.com/Component:GizmoLink and https://wiki.resonite.com/Component:PointAnchor |
| Hidden | Inspector panels for slots, components, workers and users | InspectorPanel, SlotInspector, WorkerInspector, UserInspector, SceneInspector, InspectorMemberActions | inferred from component names |
| Hidden | Dash, facets and userspace screens | RadiantDash, RadiantDashScreen, UserspaceRadiantDash, UserspaceScreensManager, UserspaceFacetAnchorsManager, RadiantDashProjectionMapper | inferred from component names |
| Hidden | System dialogs (login, two factor, new world, export, import folder, file browser, host access, hyperlink open, migration, session control, twitch chat, world switcher) | LoginDialog, LoginScreen, TOTP Dialog, TwoFactorCodeDialog, NewWorldDialog, ExportDialog, FolderImportDialog, FileBrowser, HostAccessDialog, HyperlinkOpenDialog, MigrationDialog, SessionControlDialog, TwitchChatDialog, WorldSwitcher, WorldCloseScreen | inferred from component names |
| Hidden | Session and user moderation from inside the engine | SessionPermissionController, SessionUserController, UserRestrictionsSettings, OnlineStatusSettings | inferred from component names |
| Hidden | Sky rendering | ColorSky, ProceduralSky, LoadingSphereThumbnail | inferred from component names |
| Hidden | Full body IK, calibration and tracking compensation | BipedIK, FullBodyCalibrator, FullBodyCalibratorDialog, FullBodyTrackingSettings, TrackingOffsetCompensator, DebugTrackingAligner, ScaledFingerSegment | inferred from component names |
| Hidden | In-game interactive camera rig (positioning, smoothing, OBS output, photos, post processing) | InteractiveCameraControl plus nine InteractiveCamera* settings components, InteractiveCameraUserControl, InteractiveCameraUserItem, InteractiveCameraOBS | component page read: https://wiki.resonite.com/Component:InteractiveCameraControl |
| Hidden | Desktop mode (window, controller, render and view settings) | DesktopScreen, DesktopController, DesktopRenderSettings, DesktopViewSettings | component page read: https://wiki.resonite.com/Component:DesktopScreen |
| Hidden | ProtoFlux editor visuals and proxies (node visuals, wires, arrows, input, output, impulse, operation, reference proxies) | ProtoFluxNodeVisual, ProtoFluxWireManager, ProtofluxArrowManager, ProtoFluxInputProxy, ProtoFluxOutputProxy, ProtoFluxImpulseProxy, ProtoFluxOperationProxy, ProtoFluxReferenceProxy, ProtoFluxGlobalRefProxy, and list managers | inferred from component names |
| Hidden | Legacy compatibility adapters for old Neos content (canvas, panels, labels, materials, particle and trail adapters, settings) | LegacyCanvasPanel, LegacyPanel, LegacyLabel, LegacyCircleSegmentMaterial, LegacyTubeSpiralMeshAdapter, LegacyLightsModuleAdapter, LegacyTrailsRibbonAdapter, LegacyAnimationTypeAdapter, LegacySegmentCircleMenuController, LegacySessionOrbsController, LegacySettingsData, and about 15 more | inferred from component names |
| Hidden | One-way value driving from ProtoFlux outputs and automatic tweens | Driver, Tween | component page read: https://wiki.resonite.com/Component:Driver and https://wiki.resonite.com/Component:Tween |
| Hidden | Sync values between world space and userspace | WorldValueSync | component page read: https://wiki.resonite.com/Component:WorldValueSync |
| Hidden | Inventory browsing and item display | InventoryBrowser, InventoryItem, InventoryItemUI, FileSystemItem, BagEditor, BagEditorItem, SlotRecord, SavedReferenceTable, SaveProxy | inferred from component names |
| Hidden | World building conveniences (world grab mover, object orb, grid containers, sync playback editor, font data and atlas, material import, avatar builder) | WorldGrabMover, ObjectOrb, GridContainerPreset, GridContainerAnimatedEditVisual, SyncPlaybackEditor, FontDataManager, FontAtlasTexture, FontMaterial, FlatLitToonMaterial, DebugAvatarBuilder | inferred from component names |
| Hidden | Renderer support buffers (point clouds, trails, mesh buffers, local lights) | LocalPointRenderBufferProvider, LocalTrailRenderBufferProvider, MeshRenderBufferRenderer, LocalLightsBufferRenderer, RenderTextureProxyProvider | inferred from component names |
| Interaction | Define how a tool sits in the hand when equipped | GripPoseReference | component page read: https://wiki.resonite.com/Component:GripPoseReference |
| Localization | Current locale info, locale-driven strings, locale authors display | CurrentLocaleInfo, LocaleActiveDriver, LocaleStringDriver, LocaleAuthorsInfo | inferred from component names |
| Media | Play audio when immediate children are added or removed | ChildParentAudioClipPlayer | component page read: https://wiki.resonite.com/Component:ChildParentAudioClipPlayer |
| Metadata | In-world comments and license statements | Comment, License | inferred from component names |
| Network | Twitch chat and API event integration per channel | TwitchInterface | component page read: https://wiki.resonite.com/Component:TwitchInterface |
| Network | WebSocket client that stores state for ProtoFlux websocket nodes | WebsocketClient | component page read: https://wiki.resonite.com/Component:WebsocketClient |
| Permissions | Per-role control of world actions | WorldPermissions, UserPermissions | component page read: https://wiki.resonite.com/Component:WorldPermissions and https://wiki.resonite.com/Component:UserPermissions |
| Permissions | Restrict voice modes per role | VoicePermission | component page read: https://wiki.resonite.com/Component:VoicePermission |
| Permissions | Restrict which avatars users may equip, by tag | AvatarObjectPermissions | component page read: https://wiki.resonite.com/Component:AvatarObjectPermissions |
| Permissions | Control external read and write access to the running world (ResoniteLink) | ResoniteLinkPermissions | component page read: https://wiki.resonite.com/Component:ResoniteLinkPermissions |
| Permissions | Restrict specific interactions per role: grabbing, touching, interaction handlers, locomotion, camera use, screen views | GrabbablePermissions, TouchablePermissions, InteractionHandlerPermissions, LocomotionPermissions, CameraPermissions, ScreenViewPermissions | inferred from component names |
| Physics | Character movement physics (walking, climbing, vehicles) driven by a simulating user | CharacterController | component page read: https://wiki.resonite.com/Component:CharacterController |
| ProtoFlux | Global values, references and delegates shared with ProtoFlux | GlobalValue, GlobalReference, GlobalDelegate | component page read: https://wiki.resonite.com/Component:GlobalValue |
| Radiant UI | Facets: user made apps with placement sizes, aspect ratios and canvas content | Facet | component page read: https://wiki.resonite.com/Component:Facet |
| Radiant UI | Cross sync values between userspace dash state and facets | RadiantDashStateSync | component page read: https://wiki.resonite.com/Component:RadiantDashStateSync |
| Relations | One-way driving of values and references from other values (data binding) | ValueDriver, ValueMultiDriver, ReferenceMultiDriver | inferred from component names |
| Rendering | Mesh rendering, static and skinned | MeshRenderer, SkinnedMeshRenderer | inferred from component names |
| Rendering | Text rendering in the world | TextRenderer | component page read: https://wiki.resonite.com/Component:TextRenderer |
| Rendering | Cameras with perspective or orthographic projection, near and far clipping | Camera | component page read: https://wiki.resonite.com/Component:Camera |
| Rendering | Portals and mirrors: a flat surface shows another viewpoint | CameraPortal | component page read: https://wiki.resonite.com/Component:CameraPortal |
| Rendering | Lights and baked ambient lighting (spherical harmonic level 2), reflection probes | Light, AmbientLightSH2, ReflectionProbe, ReflectionProbeSH2 | component page read: https://wiki.resonite.com/Component:AmbientLightSH2 and https://wiki.resonite.com/Component:ReflectionProbe |
| Rendering | Skybox | Skybox | inferred from component name |
| Rendering | Animation playback driving a list of fields from an AnimJ clip | Animator | component page read: https://wiki.resonite.com/Component:Animator |
| Rendering | Animation track (page states it is unused and a placeholder) | AnimationTrack | component page read: https://wiki.resonite.com/Component:AnimationTrack |
| Rendering | Rig definition: biped body nodes and generic rig bones | BipedRig, Rig | component page read: https://wiki.resonite.com/Component:BipedRig and https://wiki.resonite.com/Component:Rig |
| Rendering | Lip sync: drive viseme weights from a voice analysis source | DirectVisemeDriver, DynamicVisemeDriver | component page read: https://wiki.resonite.com/Component:DirectVisemeDriver |
| Rendering | Level of detail grouping | LODGroup | inferred from component name |
| Rendering | Slicing of volumetric and PBS materials | GenericSlicer | component page read: https://wiki.resonite.com/Component:GenericSlicer |
| Rendering | Sprite atlas metadata for atlas animation | AtlasInfo | component page read: https://wiki.resonite.com/Component:AtlasInfo |
| Rendering | Gaussian splat rendering | GaussianSplatRenderer | inferred from component name |
| Rendering | Hide or overlay layers | HiddenLayer, OverlayLayer | inferred from component names |
| Rendering | Per-user material and transform overrides | RenderMaterialOverride, RenderTransformOverride | inferred from component names |
| Rendering | Show any 2D texture in the desktop window or in new windows | BlitToDisplay | component page read: https://wiki.resonite.com/Component:BlitToDisplay |
| Rendering | Explicit bounds source for systems that need bounds | Bounds | component page read: https://wiki.resonite.com/Component:Bounds |
| Rendering | Sample colors from a real-time texture | RealtimeTextureColorSampler | inferred from component name |
| Rendering | Debug rendering of PhotonDust particle buffers (billboards, trails) | BillboardRenderBufferRenderer, TrailsRenderBufferRenderer | component page read: https://wiki.resonite.com/Component:BillboardRenderBufferRenderer |
| Tools | Shape and object creation | ShapeTool | inferred from component name |
| Tools | Material and color editing | MaterialTool, ColorTool | inferred from component names |
| Tools | Mesh operations (mesh editing, rig mesh transfer, slicer, visibility toggle, gaussian splat capture) | MeshTool, RigMeshTransferTool, ObjectSlicerTool, MeshVisibilityToggleTool, GaussianSplatTool | inferred from component names |
| Tools | Rig setup | RigTool | inferred from component name |
| Tools | Lighting setup and sun position control | LightTool, SpotLightTool, SunMover | inferred from component names |
| Tools | ProtoFlux editing tool and inspector tools | ProtoFluxTool, InspectorTool, DevTool | inferred from component names |
| Tools | Set grabbable and character collider behavior on objects | GrabbableSetterTool, CharacterColliderSetterTool | inferred from component names |
| Tools | Label, measure, microphone, camera control, duplication, cloning, glue, diagnostics, particle spray, wiggle physics, tool multiplexing, interactive camera exclusion | LabelerTool, MeterTool, MicrophoneTool, CameraControlTool, DuplicatorTool, ComponentCloneTool, GlueTool, ControllerDiagnosticTool, ParticleSpray, WigglerApplier, ToolMultiplexer, InteractiveCameraObjectExcludeTool | inferred from component names |
| Transform | Spawn objects at random points | RandomObjectSpawner | inferred from component name |
| Transform | Destroy objects on user leave or without children | DestroyOnUserLeave, DestroyWithoutChildren | inferred from component names |
| Transform | Mark an object root | ObjectRoot | inferred from component name |
| UIX | 2D canvas layout system with nesting and rectangles | Canvas, NestedCanvas, RectTransform | inferred from component names |
| Uncategorized | Grabbing: grab points on users, grabbable transfer, glued joints and their visualizer | Grabber, TransferGrabbable, Glue, GlueVisualizer | component page read: https://wiki.resonite.com/Component:Grabber and https://wiki.resonite.com/Component:Glue |
| Uncategorized | User interaction: hand interaction handling, lasers, relays, pointer interaction | InteractionHandler, InteractionLaser, InteractionHandlerRelay, PointerInteractionController, UserspacePointer, UserspaceLaserPriority | component page read: https://wiki.resonite.com/Component:InteractionHandler |
| Uncategorized | Avatar inverse kinematics | VRIK, VRIKAvatar, IKDraggableOffset | component page read: https://wiki.resonite.com/Component:VRIK |
| Uncategorized | Locomotion module management and hand and head simulation | LocomotionController, HandSimulator, HeadSimulator | component page read: https://wiki.resonite.com/Component:LocomotionController and https://wiki.resonite.com/Component:HandSimulator |
| Uncategorized | Haptics management and vibration device relay | HapticManager, VibrationDeviceRelay | component page read: https://wiki.resonite.com/Component:HapticManager |
| Uncategorized | Finger-triggered photo capture | PhotoCaptureManager | component page read: https://wiki.resonite.com/Component:PhotoCaptureManager |
| Uncategorized | Screens and overlays (screen controllers, edit mode overlays) | ScreenController, ScreenModeController, OverlayManager | component page read: https://wiki.resonite.com/Component:OverlayManager |
| Uncategorized | Undo and redo system with typed undo steps | UndoManager, UndoListRoot, SpawnOrDestroy, SetValue, SetReference, SetType, SetAssetReference | component page read: https://wiki.resonite.com/Component:UndoManager, https://wiki.resonite.com/Component:SetValue and https://wiki.resonite.com/Component:SpawnOrDestroy |
| Uncategorized | Settings sync between components and engine settings | SettingSync, SettingValueSync, SettingValueActionProxy, SettingsDialog, LocalVariableSync | component page read: https://wiki.resonite.com/Component:SettingSync |
| Uncategorized | Typed tagging of objects with references or values | ReferenceTag, ValueTag | component page read: https://wiki.resonite.com/Component:ReferenceTag |
| Uncategorized | Control user pose and camera views | UserPoseController, ViewReferenceController | component page read: https://wiki.resonite.com/Component:UserPoseController and https://wiki.resonite.com/Component:ViewReferenceController |
| Uncategorized | Permissions for changing world configuration values | WorldConfigurationPermissions | component page read: https://wiki.resonite.com/Component:WorldConfigurationPermissions |
| Uncategorized | World loading and saving UI (progress, close dialog, orb saver) | WorldLoadProgress, WorldCloseDialog, WorldOrbSaver | inferred from component names |
| Uncategorized | Type conversion drivers for every numeric type (14 components) | ConvertibleBoolDriver, ConvertibleByteDriver, ConvertibleCharDriver, ConvertibleDecimalDriver, ConvertibleDoubleDriver, ConvertibleFloatDriver, ConvertibleIntDriver, ConvertibleLongDriver, ConvertibleSbyteDriver, ConvertibleShortDriver, ConvertibleUintDriver, ConvertibleUlongDriver, ConvertibleUshortDriver, BooleanUserOverride | inferred from component names |
| Uncategorized | Legacy Unity import adapters (about 20 components mapping old Neos components to new systems) | LegacyAdapter, LegacyAlignmentSizingAdapter, LegacyDirectionAdapter, LegacyDirectionConverter, LegacyDistributionAdapter, LegacyGravityAdapter, LegacyRangeMapper, LegacyRendererSwitcher, LegacyRotation3DAdapter, LegacyRotationAdapter, LegacyTransformConverter, LegacyCircleSegmentMesh, UV Vertical Adapter, LegacyColorAsLinearAdapter, LegacyLinearFloatColorFieldAdapter | inferred from component names |
| Uncategorized | Physics helpers: repulsion trees | RepulsionTreeItem, RepulsionTreeSimulator | inferred from component names |
| Uncategorized | Line rendering between two points | LineSegment | inferred from component name |
| Uncategorized | Light helpers and light orbs | LightOrb, LightGizmo | inferred from component names |
| Uncategorized | Collider and mesh gizmos | SphereColliderGizmo, MeshGizmo, MeshRendererGizmo, MaterialGizmo, TextGizmo, IcoSphereMeshGizmo, SphereMeshGizmo | inferred from component names |
| Uncategorized | Import dialogs for models, images and videos | ModelImportDialog, ImageImportDialog, VideoImportDialog | inferred from component names |
| Uncategorized | Item containers and shelves | GridContainerScreen, ItemShelf | inferred from component names |
| Uncategorized | Interaction volume interfaces (box, cylinder, sphere) | BoxInterface, CylinderInterface, SphereInterface | inferred from component names |
| Uncategorized | Speech visualization, snapping, toggles, timing diagnosis, transform update, external camera separation, slicing volume visualization, component receiving, spawn or destroy helpers, grip pose editor, version driver, platform info | TalkVisualizer, SnapNode, GlowingSphereToggle, TimeDiagnosis, UpdateTransform, ExternalCameraSeparationPoint, SlicingVolumeVisualizer, SlotComponentReceiver, GripPoseReferenceEditor, AppVersionDriver, PlatformInfo, LabelContentDriver, FieldDriveReceiver, ReferenceDriveReceiver, ScreenModeController | inferred from component names |
| Users | Spawn point definition: simple points, point-generator areas, weighted arcs | SimpleUserSpawn, CommonSpawnArea, SpawnArc | component page read: https://wiki.resonite.com/Component:SimpleUserSpawn, https://wiki.resonite.com/Component:CommonSpawnArea and https://wiki.resonite.com/Component:SpawnArc |
| Users | Position slots from tracked devices (headset, hands, trackers) and react to device changes | TrackedDevicePositioner, TrackerController | component page read: https://wiki.resonite.com/Component:TrackedDevicePositioner and https://wiki.resonite.com/Component:TrackerController |
| Users | Drive avatar parts from high-rate user streams (transform, eyes, fingers, mouth, interaction handler) | TransformStreamDriver, EyeTrackingStreamManager, FingerPoseStreamManager, MouthTrackingStreamManager, InteractionHandlerStreamDriver | component page read: https://wiki.resonite.com/Component:TransformStreamDriver and https://wiki.resonite.com/Component:EyeTrackingStreamManager |
| Users | Broadcast a local audio device as a user audio stream | UserAudioStream | component page read: https://wiki.resonite.com/Component:UserAudioStream |
| Users | Per-user data stored under the user root (housing, spawn info) | UserInfo, UserRoot | component page read: https://wiki.resonite.com/Component:UserInfo and https://wiki.resonite.com/Component:UserRoot |
| Users | Presence indicators (away status, join sound) | SimpleAwayIndicator, UserJoinAudioIndicator | inferred from component names |
| Userspace | Per audio device volume control in dash space | AudioDeviceVolume | component page read: https://wiki.resonite.com/Component:AudioDeviceVolume |
| Utility | World time and authority clocks, app version reporting | AuthorityTimeBase, AppVersion, AppVersionDriver | component page read: https://wiki.resonite.com/Component:AuthorityTimeBase |
| Utility | In-game avatar creation rig | AvatarCreator | component page read: https://wiki.resonite.com/Component:AvatarCreator |
| Utility | Save control: block children from saving, duplicate or save slots externally | ChildrenSaveBlocker, ExternalSlotDuplicator, ExternalSlotSaver | component page read: https://wiki.resonite.com/Component:ChildrenSaveBlocker |
| Utility | Third person free camera | DroneCamera | component page read: https://wiki.resonite.com/Component:DroneCamera |
| Utility | Visuals and behavior for imported file objects | FileVisual | component page read: https://wiki.resonite.com/Component:FileVisual |
| Utility | Simple raycasting laser pointer | Laser | component page read: https://wiki.resonite.com/Component:Laser |
| Utility | Random impulse or event generation with min and max delays | RandomEventGenerator | component page read: https://wiki.resonite.com/Component:RandomEventGenerator |
| Utility | Data feeds that list settings and other engine data | SettingsDataFeed | component page read: https://wiki.resonite.com/Component:SettingsDataFeed |
| Utility | Graph of a value over time | ValueGraphRecorder | component page read: https://wiki.resonite.com/Component:ValueGraphRecorder |
| Utility | Cloud-synced, auto-saving workspaces that store a whole hierarchy per user with a path | Workspace | component page read: https://wiki.resonite.com/Component:Workspace |
| Utility | Fade between multiple textures (works with lerped PBS materials) | MultiTextureFader | component page read: https://wiki.resonite.com/Component:MultiTextureFader |
| Utility | Delete or clean finished one-shot playables | StoppedPlayableCleaner | component page read: https://wiki.resonite.com/Component:StoppedPlayableCleaner |
| Utility | Formatted text drivers (value, quantity, multi value, date time, countdown) | ValueTextFormatDriver, QuantityTextFormatDriver, MultiValueTextFormatDriver, CurrentDateTimeTextDriver, TextCountdownClock | inferred from component names |
| Utility | Platform information and per-platform color palettes | PlatformInfo, PlatformColorPalette | inferred from component names |
| Utility | Local user live status, voice mode sync, audio setting sync, user tracking space sync, UI edit mode sync | LocalUserLiveStatus, VoiceModeSync, AudioSettingSync, UserTrackingSpaceSync, UserInterfaceEditModeSync | inferred from component names |
| Utility | Hyperlinks, performance metrics display, tool simulation, multiplexers, callback arguments, tool helpers | Hyperlink, PerformanceMetrics, ToolSimulator, ValueMultiplexer, ReferenceMultiplexer, CallbackRefArgument, CallbackValueArgument | inferred from component names |
| Wizards | Batch asset optimization with a wizard dialog | AssetOptimizationWizard | component page read: https://wiki.resonite.com/Component:AssetOptimizationWizard |
| Wizards | Build a cubemap from six textures | CubemapCreator | component page read: https://wiki.resonite.com/Component:CubemapCreator |
| Wizards | Pack textures into fewer channels and unpack them again | TexturePackingWizard, TextureUnpackingWizard | component page read: https://wiki.resonite.com/Component:TexturePackingWizard and https://wiki.resonite.com/Component:TextureUnpackingWizard |
| Wizards | Batch replace world light sources and world text renderers | WorldLightSourcesWizard, WorldTextRendererWizard | component page read: https://wiki.resonite.com/Component:WorldLightSourcesWizard and https://wiki.resonite.com/Component:WorldTextRendererWizard |
| World | Jump to or pre-load other worlds: standard links, touch-triggered links, collision-triggered links | WorldLink, TouchWorldLink, CharacterColliderWorldLink | component page read: https://wiki.resonite.com/Component:WorldLink, https://wiki.resonite.com/Component:TouchWorldLink and https://wiki.resonite.com/Component:CharacterColliderWorldLink |
| World | Grabbable orb that opens a world when thrown or used | WorldOrb | component page read: https://wiki.resonite.com/Component:WorldOrb |
| World | Read session and world status by session id | SessionInfoSource, FocusedWorldStatus | component page read: https://wiki.resonite.com/Component:SessionInfoSource |
| World | Thumbnail sources for sessions, worlds and textures | SessionCaptureThumbnailSource, WorldCaptureThumbnailSource, WorldTextureThumbnailSource | inferred from component names |
| World | Close the current world | WorldCloseAction | inferred from component name |
| ComponentStubs | Volumetric and experimental rendering: color depth grids and point clouds, point cluster meshes, volumetric fog boxes, 360 projection materials | ColorDepthGrid, ColorDepthPointCloud, PointClusterMesh, FogBoxVolumeMaterial, Projection360Material | component page read: https://wiki.resonite.com/Component:PointClusterMesh, https://wiki.resonite.com/Component:FogBoxVolumeMaterial and https://wiki.resonite.com/Component:Projection360Material |
| ComponentStubs | Scale object system: position and scale slots relative to a manager | ScaleObject, ScaleObjectCreator, ScaleObjectManager | component page read: https://wiki.resonite.com/Component:ScaleObject |
| ComponentStubs | Consumable items fed to the mouth | Consumable | component page read: https://wiki.resonite.com/Component:Consumable |
| ComponentStubs | Particle sub-emitters on birth, death and lifetime events | ParticleBirthSubEmitter, ParticleDeathSubEmitter, ParticleLifetimeSubEmitter | component page read: https://wiki.resonite.com/Component:ParticleBirthSubEmitter |
| ComponentStubs | Lerped PBS metallic and specular materials | PBS DistanceLerpMetallic, PBS DistanceLerpSpecular | inferred from component names (referenced by the MultiTextureFader page) |
| ComponentStubs | Gradient-driven values, velocity pivots, finger segments, gradient variables, static camera devices, UV adapters | ValueGradientDriver, PivotFromVelocityMagnitude, ScaledFingerSegment, SphereGradientVectorVariable, StaticCameraDevice, UV Vertical Adapter | component page read: https://wiki.resonite.com/Component:StaticCameraDevice; others inferred from component names |
| Interaction (wider system) | Consumables and touchables are interaction capabilities documented through ProtoFlux events | Consumable (consumed stages), TouchableEvents node family | component page read: https://wiki.resonite.com/Component:Consumable |

### Components looked up

All component pages fetched from the wiki during this task (117 pages). Each row summarizes what the page says the component does.

| Component | What it does | URL |
|---|---|---|
| AmbientLightSH2 | Creates global colored ambient light sampled from a level 2 spherical harmonic colorX | https://wiki.resonite.com/Component:AmbientLightSH2 |
| AnimationTrack | Page states this is an unused placeholder for future content; its methods go unused | https://wiki.resonite.com/Component:AnimationTrack |
| Animator | Plays an AnimJ animation and drives a list of fields from the sampled clip values; generated by GLTF and FBX importers | https://wiki.resonite.com/Component:Animator |
| AssetOptimizationWizard | Drives the Asset Optimization Wizard dialog | https://wiki.resonite.com/Component:AssetOptimizationWizard |
| AtlasInfo | Gives an atlas animator the frame layout of a sprite sheet image | https://wiki.resonite.com/Component:AtlasInfo |
| AudioClipPlayer | Plays an audio clip with a sync playback object and play, stop, pause delegates | https://wiki.resonite.com/Component:AudioClipPlayer |
| AudioDeviceVolume | Manages the volume of an audio input or output device, dash space only | https://wiki.resonite.com/Component:AudioDeviceVolume |
| AudioFilterBlendWrapper | Wraps audio filters and blends them, so reverb zones can share one filter with per-listener weights | https://wiki.resonite.com/Component:AudioFilterBlendWrapper |
| AudioListener | Hears world audio and relays it; can act as a virtual microphone source for an AudioOutput | https://wiki.resonite.com/Component:AudioListener |
| AudioOutput | Outputs sound from any IAudioSource, including streams, clip players and voices | https://wiki.resonite.com/Component:AudioOutput |
| AudioZitaReverb | Applies Zita reverb echo parameters to clips or to listeners in an area | https://wiki.resonite.com/Component:AudioZitaReverb |
| AuthorityTimeBase | Outputs world time (as double) multiplied by a base speed minus an offset | https://wiki.resonite.com/Component:AuthorityTimeBase |
| AvatarCreator | Drives the in-game avatar creator object | https://wiki.resonite.com/Component:AvatarCreator |
| AvatarObjectPermissions | Restricts which avatars users may equip, matched by tags on the avatar | https://wiki.resonite.com/Component:AvatarObjectPermissions |
| BillboardRenderBufferRenderer | Debug component that shows the states of PhotonDust buffers during simulation | https://wiki.resonite.com/Component:BillboardRenderBufferRenderer |
| BipedRig | Lets ProtoFlux and other systems read parts of a humanoid avatar by body node | https://wiki.resonite.com/Component:BipedRig |
| BlitToDisplay | Shows any 2D texture, including render textures, in the game window or in new windows | https://wiki.resonite.com/Component:BlitToDisplay |
| Bounds | Bounds source implementing IBounds for legacy radio UI and bounds consumers | https://wiki.resonite.com/Component:Bounds |
| Camera | Represents a camera centered on its slot; perspective or orthographic, clipping and buffering options | https://wiki.resonite.com/Component:Camera |
| CameraPortal | Makes a flat surface show another viewpoint (mirrors, portals, bigger-on-the-inside spaces) | https://wiki.resonite.com/Component:CameraPortal |
| CharacterColliderWorldLink | Triggers a world link when a user collides with a collider or enters a trigger zone | https://wiki.resonite.com/Component:CharacterColliderWorldLink |
| CharacterController | Simulates user movement physics (walking, climbing, vehicles); activated by assigning a simulating user | https://wiki.resonite.com/Component:CharacterController |
| ChildParentAudioClipPlayer | Plays clips when immediate children are added or removed | https://wiki.resonite.com/Component:ChildParentAudioClipPlayer |
| ChildrenSaveBlocker | Excludes the slot's children when the slot is saved as part of an item | https://wiki.resonite.com/Component:ChildrenSaveBlocker |
| ColorDepthGrid | Stub page: "The Color Depth Grid component." No usage documentation | https://wiki.resonite.com/Component:ColorDepthGrid |
| CommonSpawnArea | Spawns users at points from a point generator component, with floor ray and other-user distance checks | https://wiki.resonite.com/Component:CommonSpawnArea |
| ComponentSelector | Calls a delegate when a component is attached; documented under Complex Types in Components | https://wiki.resonite.com/Component:ComponentSelector |
| Consumable | Lets users consume an item by bringing it to the avatar's mouth; has feeding and holding rules | https://wiki.resonite.com/Component:Consumable |
| ContactLink | Clicking the object opens the contacts menu on the user defined by UserId | https://wiki.resonite.com/Component:ContactLink |
| CubemapCreator | Builds a cubemap texture from six texture inputs | https://wiki.resonite.com/Component:CubemapCreator |
| DelegateTag | Stores a delegate of a given type on a slot | https://wiki.resonite.com/Component:DelegateTag |
| DesktopScreen | Implements the behavior of the desktop tab on the dash menu | https://wiki.resonite.com/Component:DesktopScreen |
| DesktopTextureProvider | A texture (userspace only) that shows any monitor of the user's machine | https://wiki.resonite.com/Component:DesktopTextureProvider |
| DirectVisemeDriver | Drives a list of visemes from a viseme analyzer source with modifiers | https://wiki.resonite.com/Component:DirectVisemeDriver |
| Driver | Drives a value field from a ProtoFlux output | https://wiki.resonite.com/Component:Driver |
| DroneCamera | Third person free camera for desktop, configurable through command line arguments | https://wiki.resonite.com/Component:DroneCamera |
| EyeTrackingStreamManager | Drives an avatar's left and right eyes from eye tracking value streams | https://wiki.resonite.com/Component:EyeTrackingStreamManager |
| Facet | Drives user made facets: allowed and preferred placement sizes, aspect ratios, and the facet canvas | https://wiki.resonite.com/Component:Facet |
| FileVisual | Creates and interfaces with a file object spawned from inventory or raw import | https://wiki.resonite.com/Component:FileVisual |
| FogBoxVolumeMaterial | Cube shaped volumetric fog material for meshes such as Texture3D | https://wiki.resonite.com/Component:FogBoxVolumeMaterial |
| GenericSlicer | Drives and handles slicing of materials such as volumes and PBS Slice | https://wiki.resonite.com/Component:GenericSlicer |
| GizmoLink | Handles interaction and connection between every gizmo and its target | https://wiki.resonite.com/Component:GizmoLink |
| GlobalValue | A global value shared with ProtoFlux; without ProtoFlux a ValueField is preferred | https://wiki.resonite.com/Component:GlobalValue |
| Glue | Joint component generated by the GlueTool when dragging with the tool equipped | https://wiki.resonite.com/Component:Glue |
| Grabber | Sits in a user's hierarchy and lets the user grab objects | https://wiki.resonite.com/Component:Grabber |
| GrabbableUserVoiceModifier | Modifies the voice AudioOutput of the user; page notes it is deprecated by the voice switching system | https://wiki.resonite.com/Component:GrabbableUserVoiceModifier |
| GripPoseReference | Placed under tools to define how they are positioned when equipped | https://wiki.resonite.com/Component:GripPoseReference |
| HandSimulator | Controls hand transforms when they are overridden or interacting with something | https://wiki.resonite.com/Component:HandSimulator |
| HapticManager | Part of the engine's haptics system | https://wiki.resonite.com/Component:HapticManager |
| HomeGroupOrbManager | Holds a dictionary of world orbs managed for a group home | https://wiki.resonite.com/Component:HomeGroupOrbManager |
| InteractionHandler | Controls user interactions: grabbing, tooltips and general hand controls | https://wiki.resonite.com/Component:InteractionHandler |
| InteractiveCameraControl | Drives the in-game interactive camera; page defers to the Camera page for usage | https://wiki.resonite.com/Component:InteractiveCameraControl |
| InventoryLink | Overrides saving so an item acts as an inventory folder | https://wiki.resonite.com/Component:InventoryLink |
| Laser | Creates a simple red laser that raycasts the environment | https://wiki.resonite.com/Component:Laser |
| LocomotionController | On user roots, feeds user input to locomotion modules and switches between them, disabling them when restrained | https://wiki.resonite.com/Component:LocomotionController |
| MazeGenerator | Generates prototyping mazes that can be baked | https://wiki.resonite.com/Component:MazeGenerator |
| MultiAudioClipPlayer | Plays multiple audio clips with volume balancing | https://wiki.resonite.com/Component:MultiAudioClipPlayer |
| MultiTextureFader | Lerps multiple textures, used with PBSLerpMetallic and PBSLerpSpecular | https://wiki.resonite.com/Component:MultiTextureFader |
| OverlayManager | Handles the edit mode overlay on userspace dash screens | https://wiki.resonite.com/Component:OverlayManager |
| ParticleBirthSubEmitter | PhotonDust sub emitter that spawns particles on a particle's birth | https://wiki.resonite.com/Component:ParticleBirthSubEmitter |
| PatreonSkyController | Formerly showed supporter names in the sky of directory worlds | https://wiki.resonite.com/Component:PatreonSkyController |
| PhotoCaptureManager | Manages the finger photo capture ability and its settings | https://wiki.resonite.com/Component:PhotoCaptureManager |
| PointAnchor | Snap target that the dev tool snaps moved objects to | https://wiki.resonite.com/Component:PointAnchor |
| PointClusterMesh | Generates a randomized cluster of points for display with an unlit billboard material | https://wiki.resonite.com/Component:PointClusterMesh |
| Projection360Material | Material for 360 degree projections (field table only) | https://wiki.resonite.com/Component:Projection360Material |
| RandomEventGenerator | Generates random events with a minimum and maximum delay between them | https://wiki.resonite.com/Component:RandomEventGenerator |
| ReferenceDictionary | Stores references of one type under unique keys | https://wiki.resonite.com/Component:ReferenceDictionary |
| ReferenceTag | Stores a reference of a type on a slot for tagging and lookup | https://wiki.resonite.com/Component:ReferenceTag |
| ReflectionProbe | Point in space that gives reflective surfaces in a box around it a different reflection map than the skybox | https://wiki.resonite.com/Component:ReflectionProbe |
| RenderTextureProvider | A render texture usable by any component that accepts one | https://wiki.resonite.com/Component:RenderTextureProvider |
| ResoniteLinkPermissions | Lists the users that ResoniteLink read and write restrictions apply to | https://wiki.resonite.com/Component:ResoniteLinkPermissions |
| Rig | Marks which bones are rig bones for components such as dynamic bone chains | https://wiki.resonite.com/Component:Rig |
| ScaleObject | Positions and scales a slot relative to a ScaleObjectManager | https://wiki.resonite.com/Component:ScaleObject |
| SessionInfoSource | Exposes session information for an input session id | https://wiki.resonite.com/Component:SessionInfoSource |
| SetValue | Sets a value as part of the undo system | https://wiki.resonite.com/Component:SetValue |
| SettingSync | Alternative version of SettingValueSync`2, syncing engine settings to fields | https://wiki.resonite.com/Component:SettingSync |
| SettingsDataFeed | Data feed that lists settings and their categories | https://wiki.resonite.com/Component:SettingsDataFeed |
| SimpleUserSpawn | Defines a simple spawn point for users | https://wiki.resonite.com/Component:SimpleUserSpawn |
| SpawnArc | Spawns users along a circle arc with an optional selection weight | https://wiki.resonite.com/Component:SpawnArc |
| SpawnOrDestroy | Spawns and destroys objects as part of the undo system | https://wiki.resonite.com/Component:SpawnOrDestroy |
| SpriteProvider | Defines a slice of a Texture2D as a sprite for other components | https://wiki.resonite.com/Component:SpriteProvider |
| StaticCameraDevice | Stub page: "The Static Camera Device component." No usage documentation | https://wiki.resonite.com/Component:StaticCameraDevice |
| StaticSavedObjectProvider | Loads a saved object (.brson, .lz4bson, .7zbson) as an asset; mainly pre-downloads its assets before spawning | https://wiki.resonite.com/Component:StaticSavedObjectProvider |
| StoppedPlayableCleaner | Deletes or cleans one-shot playables once they finish | https://wiki.resonite.com/Component:StoppedPlayableCleaner |
| TexturePackingWizard | Packs several textures into the channels of fewer textures | https://wiki.resonite.com/Component:TexturePackingWizard |
| TextureUnpackingWizard | Unpacks channels of a packed texture into separate textures | https://wiki.resonite.com/Component:TextureUnpackingWizard |
| TextRenderer | Shows text in the world, basic or outline styles | https://wiki.resonite.com/Component:TextRenderer |
| TouchWorldLink | Sends the touching user to the linked world on touch | https://wiki.resonite.com/Component:TouchWorldLink |
| TrackedDevicePositioner | Gets position and rotation of tracked devices (headset, hands, full body trackers) from the input system | https://wiki.resonite.com/Component:TrackedDevicePositioner |
| TrackerController | Internal component that fires sync delegates when a tracked device is added to a user | https://wiki.resonite.com/Component:TrackerController |
| TransformStreamDriver | Moves a slot from a user's position, rotation and scale streams | https://wiki.resonite.com/Component:TransformStreamDriver |
| TwitchInterface | Communicates with the Twitch API for a channel through a user and raises events | https://wiki.resonite.com/Component:TwitchInterface |
| Tween | Automatically generated tween used to align objects when grabbed and clicked | https://wiki.resonite.com/Component:Tween |
| TypeDictionary | Stores types under unique keys | https://wiki.resonite.com/Component:TypeDictionary |
| UndoManager | Tracks all user actions in the world so users can undo; ProtoFlux undo nodes create batches and steps for it | https://wiki.resonite.com/Component:UndoManager |
| UserAudioStream | Writes audio from a user's audio device to a specified stream | https://wiki.resonite.com/Component:UserAudioStream |
| UserInfo | Keeps data about a physically spawned player, stored under the user root slot | https://wiki.resonite.com/Component:UserInfo |
| UserPermissions | Controls permissions of users in a world for selected roles | https://wiki.resonite.com/Component:UserPermissions |
| UserPoseController | Controls the posing of a user | https://wiki.resonite.com/Component:UserPoseController |
| UserRoot | Component on the top slot of every user; references avatar render settings and screen controller | https://wiki.resonite.com/Component:UserRoot |
| VRIK | Configures inverse kinematics on an avatar | https://wiki.resonite.com/Component:VRIK |
| ValueArray | Stores an array of values of one type | https://wiki.resonite.com/Component:ValueArray |
| ValueGraphRecorder | Draws a graph of a value over time with a fixed history length | https://wiki.resonite.com/Component:ValueGraphRecorder |
| VideoTextureProvider | Plays video; implements both ITexture2D and IAudioSource so it feeds display and sound | https://wiki.resonite.com/Component:VideoTextureProvider |
| ViewReferenceController | View controller type component mainly used in desktop mode | https://wiki.resonite.com/Component:ViewReferenceController |
| VoicePermission | Changes the allowed voice modes for users with selected roles | https://wiki.resonite.com/Component:VoicePermission |
| WebsocketClient | Stores state for the WebSocket ProtoFlux nodes; does not function alone | https://wiki.resonite.com/Component:WebsocketClient |
| Workspace | Containerized, cloud synced, auto-saving workspace per user path; stores a whole hierarchy | https://wiki.resonite.com/Component:Workspace |
| WorldConfigurationPermissions | Controls which roles may change world configuration values such as max user count and world name | https://wiki.resonite.com/Component:WorldConfigurationPermissions |
| WorldLightSourcesWizard | Batch processes light sources in a world (see World Light Sources Wizard) | https://wiki.resonite.com/Component:WorldLightSourcesWizard |
| WorldLink | Sets world information to jump to or pre-load other worlds | https://wiki.resonite.com/Component:WorldLink |
| WorldOrb | Grabbable orb that opens a world when thrown or used | https://wiki.resonite.com/Component:WorldOrb |
| WorldPermissions | Controls actions the selected roles can do in the world | https://wiki.resonite.com/Component:WorldPermissions |
| WorldSubmitter | Submits a world to a group or listing; holds group id and orb grab area geometry | https://wiki.resonite.com/Component:WorldSubmitter |
| WorldTextRendererWizard | Batch replaces text renderer materials, fonts and colors across a world | https://wiki.resonite.com/Component:WorldTextRendererWizard |
| WorldValueSync | Syncs values from world space to user space | https://wiki.resonite.com/Component:WorldValueSync |

116 component pages were fetched in batches, plus Component:Animator fetched first, for 117 component pages read.

### ProtoFlux node categories

One row per category from the summary, with member counts and representative node names. The "All" category is a flat index and includes non-node pages (user pages, modules, examples), so its count overcounts real nodes.

| Category | Count | Representative nodes |
|---|---|---|
| All | 496 | Flat index of every ProtoFlux page, including user pages and modules, so the real node count is lower |
| Actions | 5 | Increment, Decrement, Write, WriteLatch, TweenValue |
| Assets | 15 | AttachMesh, AttachTexture2D, AttachAudioClip, GetTexture2DPixel, SampleObjectAnimationTrack, BakeMeshes |
| Audio | 3 | PlayOneShot, PlayOneShotAndWait, ConstructZitaParameters |
| Avatars | 8 | EquipAvatar, FingerPose, AnchorLocomotionData, DefaultUserScale, NearestUserHand |
| Casts | 1 | ValueCast |
| Collections | 19 | Add (Collection), RemoveAt, GetAt, SetAt, AddKey, ContainsKey, Count |
| Colors | 38 | ColorToHSV, HSLToColorX, ColorAlphaBlend, ComposeColorX, DecomposeColorX, ConvertColorProfile, WavelengthColorX |
| Components | 6 | GetComponentEnabled, SetComponentEnabled, DestroyComponent, DuplicateComponent, GetUserFromComponent |
| Core | 29 | CallInput, ImpulseDisplay, FieldHook, ValueFieldDrive, ReferenceDrive, Relay, Constant, Unbox, WriteToGlobal |
| Debug | 8 | DebugBox, DebugLine, DebugSphere, DebugText, DebugTriangle, EstimatedMasterClockError |
| Devices | 1 | GeneralHeadset |
| Enums | 7 | EnumToNumber, NumberToEnum, ShiftEnum, EnumValues |
| Experimental | 2 | TestFeatureUpgrade, WriteTextToFile |
| Flow | 33 | If, For, While, ForEach, Delay, Sequence, DynamicImpulseTrigger, DynamicImpulseReceiver, FireOnChange, SecondsTimer, OncePerFrame, AsyncForEach |
| Interaction | 7 | ButtonEvents, TouchableEvents, OnConsumableConsuming, IsContextMenuOpen, CloseContextMenu |
| Locomotion | 5 | SwitchLocomotionModule, GetActiveLocomotionModule, InstallLocomotionModules, FootstepEvents |
| Math | 37 | Sqrt, Pow, Log, Remap, Clamp01, PingPong, Sigmoid, GreatestCommonDivisor, NthRoot |
| Media | 20 | Play, Pause, Stop, PlayAndWait, SetSpeed, SetPosition, PlaybackState, ClipLength, SetLoop |
| Network | 9 | GETString, POSTString, StringtoAbsoluteURI, RequestHostAccess, IsHostAccessAllowed, EscapeUriDataString |
| Operators | 36 | Add, Sub, Mul, Div, Equals, GreaterThan, IsNaN, NullCoalesce, Mask, ValueMod, Distance |
| Physics | 19 | Raycaster, RaycastOne, RaycastAll, UnpackRaycastHit, ApplyCharacterImpulse, SetCharacterVelocity, IsCharacterOnGround |
| References | 3 | ReferenceID, ReferenceTarget, AllocatingUser |
| Rendering | 5 | BakeReflectionProbe, RenderToTextureAsset, SampleColorX, FlashHighlightHierarchy |
| Security | 4 | AllowJoin, DenyJoin, VerifyJoinRequest, AssignRole |
| Slots | 20 | CreateSlot, DestroySlot, DuplicateSlot, SetParent, GetParentSlot, ChildrenCount, IndexOfChild, SlotChildrenEvents |
| Strings | 31 | JoinString, SplitString, Substring, ReplaceSubstring, FormatString, StringLength, CompareStrings, StripRTFTags |
| Time | 27 | DeltaTime, Stopwatch, UTCNow, ToUnixSeconds, FromUnixSeconds, ConstructDateTime, FormatTimespan, WorldTimeFloat |
| Tools | 11 | EquipTool, DequipTool, GetTool, HasTool, ToolEvents, RawDataToolEvents, IsToolInUse |
| Transform | 14 | SetGlobalTransform, SetLocalPosition, GlobalTransform, LocalTransform, SetTRS, SetGlobalRotation |
| Undo | 9 | BeginUndoBatch, EndUndoBatch, CreateFieldUndoStep, CreateSpawnUndoStep, UndoableDestroy |
| Users | 17 | LocalUser, HostUser, Users, UserFromUsername, GetUserFromComponent, SetUserScale, UserJoined related events live in World |
| Utility | 11 | Multiplex, Demultiplex, PickRandomValue, GetType, NiceTypeName, NotifyModified, TypeColor, DelayValue |
| Variables | 5 | Store, Local, DataModelStore, DataModelBooleanToggle, DataModelUserRefStore |
| World | 8 | OpenWorld, FocusWorld, UserJoined, UserLeft, UserSpawn, WorldFocused, WorldSaved |

What a comparable scripting system must provide, based on these categories: impulses and events (flow control, async, delays, timers, per-frame updates), data model read and write (fields, references, drives, dynamic variables), collections with key and index access, full math and geometry (vectors, quaternions, matrices, bounding boxes, easing), string and color manipulation, date and time handling including world clocks, scene graph queries and mutation (slots, components, tagging, raycasts), playback control for media, user and session introspection (users, roles, join events, permissions), networking primitives (HTTP GET and POST, websockets, host access), asset access and sampling, undo integration, world management (open, focus, save), and debug visualization. Impulses come in sync and async variants and can carry data (DynamicImpulseTriggerWithData).

### Engine overview pages

Features described on the FrooxEngine page (https://wiki.resonite.com/FrooxEngine) and the Architecture Overview page (https://wiki.resonite.com/Architecture_Overview).

| Area | Feature | Source page |
|---|---|---|
| Process architecture | Two programs: FrooxEngine on .NET 11 in Renderite.Host.exe runs all game logic; a separate Unity renderer process (Renderite.Renderer.exe) draws and sends input back each frame. They talk over shared memory queues from the Renderite libraries. The renderer knows nothing about worlds or components; it only receives meshes, textures, materials and positions | FrooxEngine |
| Renderer decoupling | When an engine update takes too long, the renderer keeps drawing the last state it has | FrooxEngine |
| Headless server | The same engine runs without any graphics, skipping the renderer entirely | FrooxEngine |
| Runtime stack | C# on .NET 11, Unity renderer, BepuPhysics2 physics, LNL plus Steam networking plus QUIC transport, SkyFrost cloud, LiteDB local storage | FrooxEngine |
| World structure | A world is a tree of slots with components on them. Avatars, tools, menus and the dash are built the same way, so everything can be inspected and changed in game with the scene inspector. No editor is required; building happens while the world runs | FrooxEngine |
| Data model parts | World, Slot, Component, Sync member (SyncElement), User; components and slots are Workers; every element has a 64-bit RefID identical for all users, which references use | FrooxEngine |
| Sync primitives | Programming primitives equal to variables, references, arrays, dictionaries and trees, but designed for automatic network replication and persistence. The engine itself is built from them | Architecture Overview |
| Synchronization | The host holds the authoritative world copy. A client applies changes at once and sends delta batches to the host, which forwards and confirms them. Conflicts are settled by version numbers on the host | FrooxEngine |
| Streams | Fast changing data such as body tracking and voice goes over streams that are not confirmed and may skip values | FrooxEngine |
| Control messages | Joining, authentication and asset transfers between users use control messages | FrooxEngine |
| Transport and relay | Connections go over LNL, Steam networking or QUIC. A NAT punch-through server connects clients without public IPs; a packet relay server is the fallback. When direct connection fails, network nodes relay traffic | FrooxEngine and Architecture Overview |
| Update loop | All open worlds update one after another on an update thread with a fixed stage order of 21 stages: RefreshBegin, UpdatingStreams, PhysicsSync, PhysicsMoved, PhysicsUpdate, RunningStartups, WorldEvents, RunningEvents, RenderReadbacks, Input, Coroutines, Updates, ProtoFluxRebuild, ProtoFluxEvents, ProtoFluxUpdates, ProtoFluxContinuousChanges, ProtoFluxDiscreteChangesPre, Changes, Destructions, ProtoFluxDiscreteChangesPost, PhysicsSchleduleRefine, MovedSlots, UserPose, AudioSystem, ParticleSystems, MaterialUpdate, RenderUpdate, ValidatingPermissions, Finished | FrooxEngine |
| Background work | Slow work (importing files, decoding images, saving worlds) runs on background threads through the WorkProcessor; a CoroutineManager runs engine-wide coroutines | FrooxEngine |
| Engine systems | The Engine object owns one instance of each: WorldManager (opens, focuses, updates, closes worlds), NetworkManager, SessionAnnouncer, RenderSystem, InputInterface, AudioSystem, AssetManager (loads, caches, unloads assets), LocalDB (records, cached assets, local variables, local home), SkyFrostInterface (sign-in, contacts, messages, records), RecordManager, SecurityManager (allowed hosts and ports), WorkProcessor, CoroutineManager, PlatformInterface (Steam and OS connectors), MultimediaServiceManager (MediaMTX media server for streaming), BootstrapperManager (launcher, process start, clipboard), PerformanceStats, ISystemInfo | FrooxEngine |
| Persistence format | Worlds and items save as records: a single file per world called a Resonite record (resrec), referenced by URL like any asset, with compressed BSON metadata. Persistence uses a different binary serialization mode than real-time sync, designed for forwards and backwards compatibility; old content auto-upgrades on load | FrooxEngine and Architecture Overview |
| Saving and hosting model | Any part of a world can be saved as an item or a world and spawned again as it was. Each open world is a separate session; the user who opens a persisted world becomes its host. Multiple users can open multiple instances from the same record, each hosting their own session. Only users with write rights can overwrite the persisted copy; others can save their own copy if the world permits it | FrooxEngine and Architecture Overview |
| Asset storage and dedup | Assets upload to the cloud when saving; the same texture referenced by multiple worlds counts once against quota and uploads once | Architecture Overview |
| Asset gathering protocol | Assets load from http(s), ftp, the Resonite asset database (resdb://), or local:// URLs generated at import that transfer entirely inside the session. On cloud save, local:// assets upload and URLs are rewritten to resdb:// so anyone can download them | Architecture Overview |
| Record access control | The API server refuses record information unless the requester is signed in and owns the record. Publishing marks the record public and can list it in a public hub | Architecture Overview |
| Export | Resonite packages export a record plus required assets as one self-contained zip, the recommended way to share content outside the platform | Architecture Overview |
| Userspace | A private world only the local user sees; holds the dash, keyboard and notifications, and sits on top of the current world | FrooxEngine |
| Cloud platform | SkyFrost API for sign-in, contacts, messages, records; cloud variables; inventories; asset variant system | FrooxEngine |
| Scripting | ProtoFlux visual language with its own runtime libraries (ProtoFlux.Core and ProtoFlux nodes); dynamic impulses; dynamic variables; data feeds; undo system | FrooxEngine |
| Particles | PhotonDust particle system as its own library | FrooxEngine |
| Physics | BepuPhysics2 for physics and colliders | FrooxEngine |
| Asset formats | MeshX meshes, AnimX animations, 3DTEX textures, FRSPLT gaussian splats, BRSON records, ResonitePackage archives, texture compression formats; 3D model import via AssimpNet | FrooxEngine |
| Interop and extensibility | ResoniteLink lets external editors such as the Unity SDK build in a running world; plugins and mods extend the engine; command line arguments, config.json and log files for operation; headless server software | FrooxEngine |
| Rendering history | Until "the Splittening" the engine ran inside Unity on Mono with connector classes copying every change; the split into its own process fixed crash coupling and speed, and makes the renderer replaceable | FrooxEngine |

### Gaps and caveats

- Empty categories on the wiki: Components:Input (0), Components:Locomotion (0), Components:Misc (0), Components:UI (0). The wiki's own category scheme is incomplete here. Input and locomotion capabilities exist in the engine but their components are catalogued elsewhere (mostly Uncategorized and Hidden, for example LocomotionController, HandSimulator, InteractionHandler), and the FrooxEngine index points locomotion at separate "Locomotion Modules (Slot)" pages.
- Components:Hidden holds 247 components, about 40 percent of the catalog. It contains much of the real UI: member editors, settings dialogs, gizmos, inspectors, dash internals, ProtoFlux editor visuals. I sampled it only to spot missing capabilities; I did not read its pages one by one.
- Components:Uncategorized holds 117 components, including load-bearing systems (grabbing, VRIK, locomotion controller, undo, haptics, locomotion). Capability classes for it are inferred from names for most members; I read 17 of its pages.
- The ProtoFlux "All" category (496) includes non-node pages (user pages, modules, an example page, a "Flight Data Recorder" page), so the true node count is somewhat lower. The sum of the individual topic categories is about 400.
- Several component pages are stubs: ColorDepthGrid, StaticCameraDevice, TexturePackingWizard and TextureUnpackingWizard have minimal text. ComponentStubs (28 members) exists as a category for under-documented components, and it overlaps with real categories (Consumable and the texture wizards appear both there and in their functional categories). Some entries are Type: pages rather than components (LocomotionAnimationGaitParameters, LocomotionAnimationGlobalParameters), and one is a translated page variant (ValueGradientDriver/en, ValueGradientDriver/ja), so the stub count overstates distinct components slightly.
- Component:AnimationTrack's own page says it is unused and a placeholder. Do not count it as a live capability.
- Component:GrabbableUserVoiceModifier's page marks it deprecated by the voice switching system.
- Some component pages defer to other pages for their description (WorldSubmitter, WorldLightSourcesWizard, WorldTextRendererWizard, CubemapCreator, InteractiveCameraControl say "See X"). I recorded what their field tables and the target names show, but did not fetch those target pages within the lookup budget.
- Physics: the wiki's Components:Physics category holds only CharacterController. The wider collider and rigid body system (BepuPhysics2, Collider pages, joints) is documented outside the component categories, so a capability list built only from category names would undercount physics.
- Relations has only 3 components, but the full driving system also includes FieldDrive, DriveRef, LinkTarget, Driver (Hidden) and the ValueMultiDriver family, spread across categories and type pages.
- The Radiant UI category contains a Tutorial page (Tutorial:Context Menu) among its members, so its component count is effectively 2, not 3.
- Type categories seen in the summary but not inventoried here: Reference types (11 members including Sync`1, SyncRef`1, SyncList`1, User) and Value types (55 members covering the full numeric, vector, matrix, quaternion, color, string, date time and URI range). Delegate types (0) is empty. These describe the sync data model surface that ProtoFlux and components operate on.
- Components mentioned in the summary that share names across categories (Consumable, LocalPointRenderBufferProvider, LocalTrailRenderBufferProvider, ScaledFingerSegment, TexturePackingWizard, TextureUnpackingWizard, UV Vertical Adapter, ViveHandTrackingSettings) were counted once each.
- Lookup budget: 117 component pages read in total, under the cap of about 120. Categories not covered by any page read: Debug, Common UI (single evident member), Transform, Metadata (two evident members), plus the bulk of Hidden, Uncategorized, Tools, Audio and Data members beyond the sampled ones.
