---
title: "The resident experience and platform services"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# The resident experience and platform services

This document defines what a resident of Hearth can do from day to day: the first ten minutes, the personal interface, worlds, social life, inventory, groups, moderation, accounts, accessibility and the platform services around them. The architecture volumes say how Hearth is built; read this one when the question is what a person or an agent touches. It is the Experience link in the [parity matrix](../07-appendix/05-resonite-feature-parity.md): the 25 rows that name it are specified here, in the phase each row declares. "Private space", "home screen", "widgets", "doors" and "the Steward" are working names.

## Why this document exists

Resonite's wiki documents 31 platform and community features, from the world browser to badges, locale and the public API ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The matrix gives each a Hearth answer, a status and a phase. This document carries the everyday half of that list, so nothing a Resonite user relies on daily is forgotten: Resonite's dash maps to the home screen, its world orbs and world links map to doors, and its inventory moves items between folders. Where Hearth answers differently, the text says why.

## Your first ten minutes

Install the client for Windows. Sign up with an email address and a passkey; there is no password to remember or leak ([Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md)). Pick an avatar from the welcome kit or import a VRM, and the import wizard shows what arrived before anything loads ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)). The intro tutorial is the Guide reference resident talking you through grabbing, the home screen, saving and opening a world; skip it at any point, and a setting or flag replays it later, as Resonite's own tutorial switches do. Then open an example world or create one from a template. The target is a newcomer in a shared world with a working avatar in under ten minutes (target, to be measured). The [MVP definition](01-mvp-definition.md) measures the next step, the first built object.

| Action | Desktop | VR controller |
|---|---|---|
| Open the home screen | Escape | Menu button: A on Index, X on Quest and Rift |
| Primary, interact and use tools | Left mouse | Trigger |
| Grab | Right mouse | Grip |
| Context menu | T or middle mouse | B on Index, Y on Quest and Rift |
| Secondary action | R or mouse button 4 | Thumbstick press, or touchpad press |
| Move and turn | W, A, S, D, Space to jump | Left thumbstick, press to jump |

The layout is the one most headsets share: trigger for the primary action, grip to hold, thumbstick to move, a menu button for the home screen and a context button for the context menu [Hearth design]. Resonite documents a similar desktop and controller layout ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Private space

Resonite keeps its dash, keyboard and popups in userspace, a private world only that user can see, and the safe context its cloud variable permissions refer to ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Hearth builds the same privacy as a layer: private space sits above every world, visible and editable only by you, one layer instead of a second world to load. [Hearth design] It holds the home screen, widgets, the keyboard, confirmation popups, consent prompts and the sensitive values: your settings, your consent switches, the streaming camera. A world can never read into it or touch it.

The home screen carries eight apps [Hearth design]:

| App | What it does | Resonite equivalent |
|---|---|---|
| Home | Account, avatar setup, camera, new world, open home, status, storage | Dash Home tab |
| Worlds | The Worlds app and open world tabs | Dash Worlds tab |
| Contacts | Contacts, messages, invites | Dash Contacts tab |
| Inventory | Folders, favourites, equip, spawn | Dash Inventory tab |
| Session | Session settings, users, permissions, saving | Dash Session tab |
| Desktop | See and control your PC | Dash Desktop tab |
| Files | Import and export files | Dash File Browser tab |
| Settings | All settings, with breadcrumbs | Dash Settings tab |

```mermaid
flowchart TB
    P["Private space: a private layer above every world"] --> A["Home screen and widgets"]
    P --> B["Keyboard and confirmation popups"]
    P --> C["Consent prompts and sensitive values"]
    T["Threshold: one surface for a person and an agent"] --> P
    T --> W["The world session below"]
```

## Widgets and the home screen

Any panel can be pinned as a widget to the home screen, a hand, a forearm or the view [Hearth design]; Resonite's facet anchors pin its widgets to the same spots ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Each widget declares preferred sizes and allowed aspect ratios, and the home screen snaps it to the closest fitting size and refuses forbidden ones; Resonite's facets declare the same contract. Edit mode moves, resizes and saves layouts, on desktop as well as in VR, where Resonite's facet editing is blocked today. A reset command restores the default layout with one press; Resonite needs the `-ResetDash` launch argument for that. With edit mode on, any setting grows a handle and becomes a widget, so daily controls sit one glance away. [Hearth design]

## Menus and hands

The context menu opens on its button and stays until you act or move away. Standard entries: locomotion choice, self-scaling with a reset, pointer on and off, undo and redo, and the grab settings: Smart, Fingertip, Whole hand, Pointer only, and hold versus sticky grab [Hearth design]. Resonite's context menu carries a similar list ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Held objects and equipped tools contribute entries through the accessibility tree, so a camera adds "take photo" and a gadget adds its declared actions; menu and screen reader read the same nodes ([UI framework](../03-architecture/06-ui-framework.md)). Equip mounts a tool to a hand, dequip returns it. The wrist shelf stores tools on both forearms; aim an equipped tool at it and press primary to stow it. A multitool packs several tools behind one grip. Two gestures work when nothing else does: controllers to your face with one grip and both context buttons respawns you, and the same hold without the grip leaves the world at once. Both need two hands and an unnatural pose, so a bumped controller or a child cannot fire them by accident. [Hearth design]

## Worlds and doors

New worlds start from a template: the Floor, a gridded one kilometre ground; the Plinth, a 30 metre disc in the sky; the Void, nothing at all [Hearth design]. Resonite ships three defaults of its own ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Example worlds show finished builds: a social deck, a building sandbox, a small game.

Saving offers Save, Save As and Save Copy into your worlds [Hearth design]; Resonite's Session tab holds the same commands. The world record carries name, description, tags, thumbnail, who can open it, and a read-only flag that blocks saving, as Resonite's checkbox does. Publishing lists the world in discovery; unpublishing withdraws it, which Resonite lacks and works around with privacy edits ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified], platform limitation). Clone, overwrite and delete work on records: clone copies the record, overwrite keeps its identity and replaces the content, delete confirms in three steps.

Doors are Hearth's world entry objects: a held orb, a surface you touch, a volume you walk into. Each shows where it leads and whether a session is already open there, and each takes a confirmation before it moves you [Hearth design]. Resonite's world orbs and world links do the same job.

Session settings live in the session app: name, description, maximum users, access level, hidden from session lists, idle timeout, autosave interval and unused asset cleanup interval [Hearth design]. Several worlds stay open at once as tabs with one in focus, switched from the worlds app or Ctrl-Tab on desktop. Closing a world is the cross on its tab, with a prompt about unsaved changes. Tabs land in Phase 3.

## Finding worlds

The Worlds app ships with presets: everything, featured, published, active sessions, contacts' sessions, headless sessions, tag presets for social, games, art, tutorials and educational, plus your worlds and group worlds [Hearth design]. Resonite documents 18 presets with the same intent ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

Search takes `+tag` for required, `-tag` for excluded and plain words for any-of, the plus and minus prefixes common in tag search; Resonite's search uses the same syntax. Session names, descriptions, creators and hosts match by substring. Filters set minimum users, minimum contacts, headless hosts only and minimum uptime. Sorting offers published, modified, created, visits and random. Thumbnails group several sessions of one world onto one tile.

The AI-content filter is a first-class control in every view. Provenance is a signed field on every record ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)), so "human made only" is one query with a guaranteed answer. [Hearth design] All of this lands in Phase 3.

## Being together

Contacts come from a nameplate click or a search, with a request the other side accepts. Messages carry text and items, so sending a held object to a contact is a message with an item attached [Hearth design]; Resonite calls this private item sharing. Invite Here pulls a contact into the current session. Presence shows online, away, busy or invisible, and invisible makes every new session you open private by default, the behaviour Resonite documents for its invisible mode ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Nameplates show display name, pronouns and badges, with options for everyone, contacts only or hidden. Invites and presence start in Phase 2; full contacts and messages land in Phase 3.

Voice offers five modes [Hearth design]; Resonite documents five as well ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Mode | Effect |
|---|---|
| Off | The microphone sends nothing |
| Hush | A hush bubble shows who speaks, outside noise dampens, inaudible outside hush range |
| Speak | Spatialised voice at conversational range |
| Project | Louder, audible at longer range |
| Room-wide | Spatialisation off, heard everywhere |

A volume meter sits beside the mode switch, and world policy restricts modes per role, so a library can force Hush ([Replication and sessions](../03-architecture/04-replication-and-sessions.md)).

You can mute one person for yourself, block an avatar so it renders as plain spheres, and set a mutual block, which also bans the other resident from sessions you host; Resonite's mutual block does the same. You can save a held object from the context menu, share an item privately with a contact, and protect an avatar so only its owner may equip it or save a copy, enforced from the record's ownership flags ([Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md)). The protection cannot be stripped by editing a component. [Hearth design]

## Carrying things

Inventory is a folder tree with favourites at the top: default avatar, home, keyboard, camera and media player [Hearth design]. Resonite's Set Default command builds the same five favourites ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Buttons equip an avatar, open a world and save the held item. Items move between folders with drag and drop, which Resonite lacks and works around by spawning, re-saving and deleting ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified], platform limitation); in Hearth a move is an ordinary record operation. [Hearth design] Delete asks twice.

Links tie inventory to the world: get a URL for any public item, paste a URL anywhere to spawn it. A public folder becomes a shared library by link: free to the reader, costing the reader no storage, writable only by the owner [Hearth design]; Resonite calls its version public folders. Group inventories arrive with groups. The welcome kit ships free with every account: default tools, a default avatar, world templates and example gadgets [Hearth design]. Resonite's Essentials pack sets a similar bar with its example crossbows and vehicles ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

## Home

Every resident gets a home world: private by default, freely editable, loaded at start unless turned off, reachable with one button [Hearth design]; Resonite's cloud home is the comparison ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Any world you own can be the favourite home instead. A local home works with no cloud at all and states its limits in the interface: no avatar protection, because you are not signed in, and no publishing from it; Resonite documents the same limits for local content. [Hearth design] Group homes arrive with groups, and homes finish, in Phase 3.

## Groups and storage

Groups are principals: they own records, publish and hold storage the way a person does. Members hold roles of owner, admin and member, which fixes Resonite's creator-only management, a documented limitation ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). [Hearth design] A group gets a home world, an inventory with a quota per member, storage shared into it, and worlds published under the group's name, so discovery reads "By: group name" as in Resonite.

Quotas deduplicate globally: one shared asset counts once no matter how many records reference it, as Resonite's store already does. Over quota you cannot save to the cloud, and support can raise a limit temporarily ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Plans and prices are a business decision and this plan does not set them; the [economics document](../04-ai/08-inference-gateway-and-economics.md) holds what the cloud sells: storage, hosting and inference. Groups land in Phase 3.

## Roles and moderation at the session level

Every session runs five default roles, each narrower than the one above it [Hearth design]; Resonite's permission system stacks five roles the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Role | Allows |
|---|---|
| Keeper | Full control of the session and its users |
| Maker | Edit the world, save and promote drafts |
| Warden | Jump, respawn, silence, kick, ban, assign Visitor and Observer |
| Visitor | Interact, grab, chat and spawn approved items |
| Observer | Move and chat read-only, no interaction |

The host sets defaults by category: Open, Signed in, the host's contacts, the host, and can override single users. Record ownership and session authority stay split, so a hosted world keeps its Keeper without gaining the record ([Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md)).

Host tools: jump to a user, respawn, silence for everyone, kick from this session, ban from this session and ban from all your sessions [Hearth design]. Above the session sit the platform restrictions of the trust ladder: mute, listing, observer, and public ban in soft, standard and hard levels ([Independent AI residents](../04-ai/02-independent-ai-residents.md)). Reports exist from the MVP. A ticket portal follows, with anonymous tickets that get no reply and two-way tickets that do, like Resonite's portal ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Every enforcement action names its reason and is appealable within 14 days ([Safety, governance and law](../04-ai/09-safety-governance-and-law.md)).

## Accounts

A profile holds a username, changeable with a seven-day cooldown, plus display name, pronouns, picture and bio. Emails come as one primary and alternates for linking. Two-factor authentication uses TOTP, and the headless host logs in with it through its interactive login command, because a stored password would defeat the second factor; Resonite documents the same combination ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Deletion runs with a seven-day grace period, cancellable. Recovery of deleted items is thirty days for everyone; Resonite reserves its equivalent for paying supporters. [Hearth design]

Badges are verifiable credentials signed by their issuer, so a nameplate badge cannot be faked; overhead badges in Resonite can be altered, and its wiki tells you to verify staff in the session screen instead ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). [Hearth design] The set: team, warden, guide, supporter, registration year, self-assigned accessibility badges for hearing impaired, colour blind, speech impaired and vision impaired residents, self-assigned pride badges that stack, and custom two- and three-dimensional badges built from a whitelist of components [Hearth design]; Resonite's supporter badges build the same way. The LIVE badge appears whenever you record or stream.

The Steward is the platform's own service resident, a verified account of kind `service`. It handles the account chores: username, pronouns, emails, group creation and quotas, storage sharing, deletion, badges and variables, about 30 commands; Resonite's account bot handles a similar list. It also answers plain language, because it is an agent speaking through the same Threshold protocol as everyone else, with its charter public. [Hearth design] Phase 3.

## Accessibility, comfort and language

Comfort settings travel with the resident across devices and sessions: snap turn, vignette, height, seated mode, reduced motion. Colour-blind palettes, UI scale, one-handed operation and a text-first mode cover the rest. Subtitles and captions run through Murmur's Listen mode, which captions the room live on your own device ([Native speech input: Murmur](../03-architecture/11-speech-input-with-murmur.md)). Locales load from crowd-sourced translation files, and Resonite uses the same mechanism for its 25 languages ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); the public-release target is the same 25. In-world localisation components drive text by locale key. Agent interpreters caption and translate live, consent-gated like every perception. [Hearth design] English ships in the MVP; locales land in Phase 3.

## Desktop, devices and running the client

Desktop mode has parity in every tool: the same inspector, doors and saving. The window runs windowed or fullscreen. Gamepad lands in Phase 3 as a first-class input source, where Resonite's is preliminary ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). The desktop mirror shows your monitor as a private-space surface and the file browser imports from your drives [Hearth design]; Resonite's dash carries both.

The command line is documented and grouped by job [Hearth design]; Resonite groups its 57 arguments the same way ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]):

| Group | Covers |
|---|---|
| Display and device forcing | Screen mode, device selection, 360 and static camera modes |
| Joining and opening | Join a session or open a world at start, follow LAN sessions |
| Data paths and repair | Database, cache and log locations, repair and export |
| Save and sync switches | Never-save testing flags, conflict forcing, record cleanup |
| Kiosk and interface | Kiosk mode, no interface, intro tutorial on and off |
| Watchdog and logging | Freeze watchdog file, verbose logging |
| Network forcing | LAN only, cloud profile selection, invisible on login |
| Automation and camera presets | Drone presets, bootstrap hooks, recipes for conventions and classrooms |
| Extensions | Extension loading and validation flags |

Configuration files serve per audience: a school lab, an arcade cabinet and a developer machine each get a startup file [Hearth design]; Resonite recommends the same pattern for its universes. Core flags ship in Phase 2, the complete set in Phase 3.

## The public API

A versioned REST API with push over WebSocket covers sessions, users, contacts, messages, records, storage, groups, variables and platform statistics [Hearth design]; Resonite's SkyFrost API exposes a similar surface. Tokens carry scopes and are revocable. Resonite calls its own API "heavy WIP" with no support or guarantees ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]); Hearth documents it, versions it and guarantees it within a major version. [Hearth design] Users: the Steward, bots as service residents, community dashboards, and room for the tool ecosystem that grew around Resonite's SkyFrost API. Phase 3.

## Organisations

An organisation is a managed private instance of Hearth on the open kernel [Hearth design]; Resonite's Universes are the comparison ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). An organisation gets a private session list and single sign-on through OIDC and SAML. Branding covers name, icon, splash, default home, default tools and default avatars. Versions pin, so a semester cannot break mid-term. Deployment runs on-premise or in a private cloud, and a custom API domain keeps traffic inside the boundary. Administration covers batch account creation, group management and monitoring. Use cases are Resonite's own: education, business, government and research. Phase 4.

## Community programs

Guides certify through a course and a code of conduct [Hearth design]; Resonite's mentor program works the same way. Office hours run on a published schedule. Build jams and competitions recur, tutorials and a wiki accept edits from anyone, and the welcome kit gives every account tools and examples. A brand and press kit ships with a colour palette, as Resonite publishes one. Translation contributions land in the locale files, and contributing to the open kernel is possible by design, where contributing to Resonite's engine "is not possible at the moment" ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Phase 3.

## What agents see

The home screen's apps are reachable through Threshold: every panel publishes its accessibility tree and `ui.activate` presses the same nodes a finger does ([UI framework](../03-architecture/06-ui-framework.md)). An agent can walk someone through publishing a world or read the storage screen aloud. The Guide reference resident is the always-available guide, with tours, the first-contact disclosure and scene queries in its reference code ([Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md)). The Steward is the first service resident.

Tools follow the same rule: each of Resonite's 24 documented tools and the rest of its 30 tool components has a Hearth equivalent built as a Prototype, so an agent drives it through Threshold `tool.*` calls exactly as a hand does. [Hearth design] Resonite's ToolSimulator drives tools from logic; Threshold makes that a protocol ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]).

| Resonite tool | Hearth tool | Phase |
|---|---|---|
| Dev Tool, Inspector Tool | Inspector with gizmos | P2 |
| ProtoFlux Tool | Ember tool: graph and text of one model | P2 |
| Shape Tool | Shape tool: Chisel primitives with parameters | P2 |
| Material Tool, Color Tool | Material tool and colour tool | P2 |
| Light Tool, SpotLightTool, SunMover | Light tool with a sun mode | P2 |
| Grabbable Setter, Character Collider Setter | Interaction and collider settings in the inspector | P2 |
| Component Clone Tool, Duplicator Tool | Component stamp and duplicate | P2 |
| Glue Tool | Glue, with a bake-into-one-mesh option | P2 |
| Mesh Visibility Tool, Camera Object Hider | Visibility and camera layers | P2 |
| Meter Tool, Labeler Tool, Controller Diagnostic | Measure, labels, device diagnostic | P2 |
| Microphone | Microphone tool, with dictation through Murmur | P2 |
| Rig Tool, with avatar setup | Rig tool and the avatar setup wizard | P2 |
| RawDataTool | Tool bindings: buttons to actions | P2 |
| ToolMultiplexer, tool shelf, equip | Multitools, wrist shelf, equip and dequip | P2 |
| Mesh Tool, Object Slicer Tool | Mesh editing and slicer | P3 |
| Line Brush, Plane Brush, ParticleSpray, Wiggler | Brushes: lines, planes, particles, wiggle | P3 |
| Camera Control Tool, Interactive Camera | Camera tool: photo, video, stream | P3 |
| Rig Mesh Transfer Tool | Retarget tool | P3 |
| Gaussian Splat Tool | Splat tool | P4 |

## Phases

The phases match the matrix and the [roadmap](02-roadmap-and-staffing.md).

| Phase | Resident experience and platform services |
|---|---|
| Phase 2 | Private space and the home screen core, widgets, the context menu, world templates, doors, inventory and links, invites, session settings, the avatar setup wizard, rig, shape and material tools, basic video playback, voice modes |
| Phase 3 | Finding worlds, contacts and messages, public libraries, groups, homes finished, nameplates and badges, the Steward, the public API, locales, guides and community programs, gamepad, the complete command line |
| Phase 4 | Organisations, the Linux client |

Tracker calibration and fit tuning follow the matrix into Phase 3, as do the tool phases above.

Class follows the matrix. The private space, the home screen, the context menu, the default world templates, the inventory, invites, session settings, the tools in the hand, world publishing and the restrictions on the trust ladder are core rows and hold the gates. Widgets, Doors, the avatar setup wizard, voice modes and everything else in the Phase 3 row are tail: they are scheduled, and they may slip a phase without holding a gate.

## Where to read next

- [Feature completeness against Resonite](../07-appendix/05-resonite-feature-parity.md) is the matrix this document implements.
- [Research report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md) holds every Resonite fact cited above.
- [Identity, permissions and security](../03-architecture/09-identity-permissions-and-security.md): roles, capabilities, ratings.
- [Replication and sessions](../03-architecture/04-replication-and-sessions.md): session kinds, Keeper handover, voice.
- [Persistence, records and assets](../03-architecture/05-persistence-records-and-assets.md): records, provenance, packages.
- [UI framework](../03-architecture/06-ui-framework.md): panels, the accessibility tree, dictation.
- [Independent AI residents](../04-ai/02-independent-ai-residents.md): account model, trust ladder, service residents.
- [Safety, governance and law](../04-ai/09-safety-governance-and-law.md): moderation, children, enforcement.
- [Inference gateway and economics](../04-ai/08-inference-gateway-and-economics.md): what the cloud sells.
- [Agent runtime and memory](../04-ai/05-agent-runtime-and-memory.md): the four reference residents.
- [Residents and personas](../02-vision/02-residents-and-personas.md): the people this document serves.
- [MVP definition](01-mvp-definition.md) and [Roadmap and staffing](02-roadmap-and-staffing.md): scope and phase gates.
