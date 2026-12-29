---
title: "UI framework"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# UI framework

This document defines how interfaces work in Hearth: panels in VR, windows in Studio, dialogs on desktop, and the surfaces agents read and press. You get the component catalogue, the layout and styling model, the binding rules, the panel primitive solved once, dictation in every field, the accessibility tree that doubles as the agent API, and the rendering path. The goal is narrow and firm: nobody assembles rectangles by hand, ever.

## Why rectangles failed

Neos built UI from UIX primitives on slots. A study of one local install found UIX.RectTransform on 118 cached records, UIX.Text on 30, UIX.Image on 28, UIX.TextField on 7 and UIX.ScrollRect on 5: real builders hand-assembled every panel from rectangles ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]). The [vision document](../02-vision/01-vision-and-principles.md) records the complaint in one line: UI meant assembling RectTransforms by hand. The cost lands twice. Every panel is geometry you place and events you relay node by node, and the result is opaque to anything that is not a human looking at it. A screen reader has nothing to read. An agent has nothing to press.

Hearth replaces the primitives with a catalogue, layout hints, bindings and a semantic tree.

## Panels are Prototypes

Every panel is a Prototype whose body is a tree of UI components. It has parameters, events, affordances, a content hash and versions like any other Prototype. An inventory window, a nameplate, a world settings sheet and Forge's diff viewer are all Prototypes. That means they instance, they track or pin versions, they carry overrides, and Threshold derives tool schemas from their declared events and affordances.

## The component catalogue

| Component | What it does |
|---|---|
| Panel | The surface itself: flat or curved, with attachment and input routing |
| Text | A styled run of text, bound to a signal |
| Button | Pressable, with a pressed event and a disabled state |
| Slider | A value in a range with steps and a filled track |
| Toggle | A Bool with on and off visuals |
| Dropdown | A choice from a list, opening a local popover |
| List | A scrollable collection bound to a replicated collection, items drawn from an item Prototype |
| Grid | Fixed cells with column and row hints |
| TextField | Text entry with validation and a commit event |
| ScrollView | Clipping and scrolling for any child, driven by ray, poke, wheel or hand |
| Tabs | Named pages with a selected index |
| Radial | A menu laid out in a circle around a point, the VR-native picker |
| ProgressBar | A filled bar bound to a 0 to 1 signal |
| ColorPicker | Hue, saturation and value editing with hex entry |

The catalogue stays small on purpose. Coverage comes from composition, and every control is a Prototype you can fork when it does not fit.

## Layout

One small layout model covers real panels: stack, grid, wrap, spacer and fixed. Each element carries size hints: minimum, preferred, maximum and a flex weight. Layout computes in the kernel during the reactive pass, and its output is an ordinary transform the renderer draws. Anchors and pivots exist under the hood: the kernel expresses alignment through them internally, and the inspector exposes them for the rare case the hints cannot express. The first-run experience teaches hints, and hints cover daily work [Hearth design].

## Styling, themes and localisation

Controls read style properties: colour, font, size, spacing, corner radius, elevation. A panel declares a style scope, and controls inherit unset properties from it. A theme is a variant set over style properties, so a warm, cool or high-contrast theme ships as one variant selection instead of a hundred duplicated panels ([02-entity-schema-and-prototypes.md](02-entity-schema-and-prototypes.md)). Localisation is data: Neos shipped 25 per-language JSON dictionaries in its Locale folder ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]), and Hearth keeps the pattern. Strings are referenced by key, a missing key falls back to the base language, and the editor marks the gap visibly.

## Binding, not scripting

UI values bind to signals and state through the same reactive core Embers use. A ProgressBar's value is an input bound to an expression, exactly as a door's rotation is. Controls raise events, and handlers consume them. There are no per-widget script objects and no update functions to write.

```
prototype StatusPanel {
  param title: String = "Status"
  input level: Float = 0
  event dismissed

  panel {
    layout: stack { direction: down, padding: 12, spacing: 8 }
    text { content: param title, style: heading }
    progress { value: input level }
    button "Dismiss" { on pressed -> emit dismissed }
  }
}
```

The grammar lands in specs/kindling with the rest. The idea does not depend on the keywords: a panel body is data, bindings are declarations, and events are the only exit.

## The panel primitive, solved once

Every VR UI effort rediscovers the same six problems: curvature, attachment, input routing, scrolling, legibility and depth ordering. Meta's Interaction SDK solves them as curved and flat canvases with pointable ray and poke interaction, and the mechanism is worth copying exactly because its interaction and layout are components independent of the visual backend ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]). VRChat's world UI shows the cost of leaving the problems unsolved: uGUI plus render and event cameras plus manual event wiring per canvas ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]). Hearth ships one panel primitive:

- **Surface:** flat or curved, with curvature as a parameter.
- **Attachment:** world, hand, torso or head. Hand attachment includes smoothing, so text does not swim.
- **Input:** ray from controller or gaze, poke with a finger, touch, and the desktop mouse, all through one hit test.
- **Scroll:** one implementation driven by every input kind.
- **Legibility:** MSDF text stays sharp at distance, and a panel may scale its text by its expected reading distance.
- **Layers and depth:** a panel declares a render layer and a depth offset, so overlapping surfaces composite deterministically. Bleed-through is fixed by a layer assignment in the editor, never by a material hack.

## Dictation in every field

Every text field accepts dictation: the chat, the Kindling editor, naming and search, any field in any panel. [Murmur](11-speech-input-with-murmur.md) transcribes on your own machine. In VR you hold a grip or pinch, and a native panel shows the live text. On desktop it is a key inside the Hearth window; Hearth is not a system-wide dictation tool, and it never touches the operating-system clipboard or paste. The transcript enters the same input path as typing, so validation, commit events and undo behave exactly as they do for a keyboard.

Talk mode is the same hold aimed at a resident: talk to the agent you look at, and the transcript goes to that agent as chat. The session vocabulary feeds word correction, so resident names, Prototype names and Kindling keywords come out right without a dictionary anyone has to maintain. The accessibility tree announces the live transcript, so a screen reader follows your words as they form.

## The accessibility tree is the agent API

Every control publishes a semantic node: role, name, value, states and the actions it accepts. The nodes form a tree per panel, versioned with the panel's content.

One tree serves both humans and agents for three reasons. First, drift: a separate agent-only description of every panel would diverge from what humans see, the same way a second scene graph diverges. Second, one front door: the Threshold tool ui.activate and the Threshold event ui.update resolve against the same nodes a screen reader reads, and they enter the same validation path as a hand's press ([Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md)). Third, honesty: an agent gets exactly the controls a human gets, no more. Its presses land in the chronicle, and panel content is marked untrusted for it at the same boundary ([Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md)).

```mermaid
flowchart TB
    P["Prototype: StatusPanel"] --> B["Panel body: UI component tree"]
    B --> C["Controls bound to signals and state"]
    C --> S["Semantic nodes: role, name, value, states, actions"]
    S --> H["Assistive technology for humans"]
    S --> T["Threshold: ui.activate tool and ui.update event"]
    S --> E["Studio inspector and the later web client"]
    C --> R["Render packets to the renderer"]
```

## Agents as UI authors

Kindling grows a UI dialect, so a panel body prints and parses like any Ember. Forge generates a panel as text, and validation, preview and diff come free from the machinery logic already uses. This applies to UI the lesson ProtoGraph proved for logic: models write declarative structures well ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Inferred] as applied here). An agent resident building a shop kiosk emits Kindling, and the review a human performs is a readable diff.

## Widgets

Any panel can leave the world and become a widget: pinned to the home screen, to a hand, to a forearm or in front of the view. A widget declares its preferred sizes and the aspect ratios it accepts, and it snaps to the nearest fit when it is placed. A home screen edit mode moves, resizes and saves layouts, any setting can be turned into a widget, and a reset button restores the default layout.

This answers Resonite's facets, which let users compose their own dash from panels ([report 10](../07-appendix/research-reports/10-resonite-feature-inventory.md), [Verified]). Resonite cannot edit facets in desktop mode and needs a command line argument to reset a broken dash. Widgets are ordinary panels on the same accessibility tree, so an agent can read and drive a resident's home screen when the resident allows it [Hearth design]. The home screen itself is described in [The resident experience and platform services](../05-product/05-resident-experience-and-platform-services.md).

## Rendering

The UI tree is retained in the kernel like any entity subtree. The renderer receives render packets through the presentation contract, batches by material and layer, and redraws dirty regions only: a value change touches one bar and one draw. Text runs through MSDF everywhere, a choice Neos had already made with Msdfgen.NET ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]). The same tree draws in the Godot backend, in Studio as 2D views, and later in the web client, because each consumes the model through its own projection and none holds a scene copy.

## Authoring in VR

You grab a panel from the catalogue and place it. Direct manipulation edits the tree: grab a row to move it, squeeze to duplicate, point at a property to bind it. The inspector shows bindings as text with an edit button, and an outline panel gives you the deep tree when a panel nests far. Layout needs no hand tuning on the happy path: hints do the work, and the auto-layout service the graph projection uses can arrange a messy panel on demand.

A Shape component extends the same inspector. Its parameters show as handles you drag in 3D, and the script text is there and editable. Explain mode summarises the script in plain language. A measure tool reads volume and extents, a check button runs lint, and the evaluation cost, wall time and face count, sits beside the shape. [Native modelling: Chisel](10-modelling-with-chisel.md) documents the full loop.

## Where to read next

- [Behaviour system](03-behaviour-system.md) - the reactive core and Kindling that UI binds into.
- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) - Prototypes, variants and overrides under every panel.
- [Threshold agent protocol](../04-ai/03-threshold-agent-protocol.md) - ui.activate, ui.update and the scopes around them.
- [Forge: worldbuilding copilot](../04-ai/07-forge-worldbuilding-copilot.md) - agents authoring panels as Kindling text.
