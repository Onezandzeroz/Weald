---
title: "Native modelling: Chisel, built on Sculta"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Native modelling: Chisel, built on Sculta

**Chisel** (codename) is Hearth's modelling service. An agent or a person describes a solid in text, Chisel turns the text into a checked mesh, and the mesh becomes an ordinary asset inside a Prototype. It is built on [Sculta](https://github.com/wrong-nebula/sculta), a pure-Rust modelling engine for AI agents, and it is a kernel service like any other: a schema, a budget, typed errors, and Threshold tools derived from the schema. Nothing about it looks bolted on, because nothing is.

You asked for AI to sculpt and build worlds natively. This document explains what that means in Hearth, where the engine lives, how people edit shapes in VR, how agents build with them, and what Sculta does not do.

## What Sculta is

Sculta calls itself "a 1.2 MB pure-Rust 3D modeling engine for AI agents, an independent alternative to headless Blender" ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified]. Its language, Sculta-Pipe, writes modelling as a pipeline:

```
flange = box(4, 2, 0.4)
  | cut(cyl(0.5, 1, at=[2, 1, 0]))
  | bevel(top_rim, 0.05)
```

Each step runs on a solid. Named edges such as `top_rim` replace numeric indices. After every edit the engine checks the result: watertight, no non-manifold edges, consistent winding, no degenerate faces, positive volume. In strict mode a failed step is rolled back and the error comes back with a code and, where the engine can find one, a suggested fix ([report 08]) [Verified].

Facts that matter for embedding, all [Verified] in [report 08](../07-appendix/research-reports/08-sculta-study.md):

| Fact | Detail |
|---|---|
| Footprint | About 19 ms to evaluate and export a canonical part, 2.16 MB peak memory, binaries of 6 to 9 MB or 3 MB as WebAssembly. No GPU. The figures are the maintainers' own. |
| Dependencies | Four crates: serde, serde_json, thiserror, smallvec. No geometry kernel from a third party. |
| FFI seam | The WebAssembly crate exposes a plain C ABI: `sculta_session_new`, `sculta_eval`, `sculta_export`, with allocate and deallocate calls. It was written by hand, without wasm-bindgen. |
| Concurrency | The HTTP server crate runs many workers over per-request scenes. The MCP server uses one scene at a time. |
| Limits | 4,096 statements per evaluation, 1,024 on the server and WebAssembly builds. Import caps of 32 MB and 200,000 faces. |
| Licence | MIT since v0.6.0 on 28 December 2026. Earlier releases were GPL-3.0. |

## What "sculpt" means here

Sculta models **solids from procedures**. Boxes, cylinders, gears, threads, text, extrusions, lofts, sweeps and booleans, then bevels, shells, patterns and bends. It also has smooth-blend booleans, subdivision surfaces, lattice and curve deformation, and a remesher, so soft forms are reachable. It does not have sculpt brushes, and its own reference draws the line: hand rigging, animation, sculpting, texture painting and final rendering to other tools ([report 08]) [Verified].

So in Hearth, an agent "sculpts" by writing and revising shape text against hard success signals. A person in VR sculpts by moving handles that change the numbers in that text. Free-hand clay is a separate native tool that Hearth plans for a later phase, and this document does not pretend otherwise.

## Where it lives

```mermaid
flowchart TB
    V["Sculta crates, vendored at a pinned commit, MIT"] --> A["chisel-abi: a thin C ABI, one session per evaluation"]
    A --> N["Hearth.Runtime.Geometry: the .NET adapter"]
    N --> I["IGeometryEngine: the kernel interface"]
    I --> K["Shape component in the entity model"]
    I --> T["Threshold tools for agents"]
    K --> S["Mesh asset in the content-addressed store"]
```

Three layers separate upstream code from Hearth.

1. **Vendored upstream.** The Sculta crates are copied into Hearth's repository at a pinned commit, v0.6.0 or later, and built from source in CI. Nothing is downloaded from a third party at build time.
2. **`chisel-abi`.** A thin Rust crate with a C ABI over the upstream core: open a session, evaluate a script, export a mesh, render a preview, ask for a spec excerpt. One session per evaluation. Sessions never share a mutable scene, which is the pattern the upstream server uses.
3. **The .NET adapter.** `Hearth.Runtime.Geometry` implements `IGeometryEngine` and loads the native library. The kernel never sees a Rust type.

```csharp
public interface IGeometryEngine
{
    // Evaluates a script with parameters. Never runs on the frame thread.
    ShapeResult Evaluate(ShapeScript script, IReadOnlyDictionary<string, double> parameters, ShapeBudget budget);
    // A software-rendered image for people and for agents that reason over pictures.
    PreviewImage Render(MeshAsset mesh, PreviewView view, int sizePixels);
    byte[] Export(MeshAsset mesh, MeshFormat format);   // glb, stl, obj, usda, step
    LanguageExcerpt Spec(string topic);                 // progressive disclosure for agents
}

public sealed record ShapeResult(
    MeshAsset Mesh,                 // positions, normals, UVs, indices, ready for the store
    ShapeReport Report,             // volume, bounding box, face count, defects
    IReadOnlyList<ShapeDiagnostic> Diagnostics);   // code, message, suggested fix
```

The native library ships per platform from CI (win-x64, linux-x64, linux-arm64) with SHA-256 checksums. The WebAssembly build is the fallback for contexts that want a second isolation boundary. Which one is the default is a Phase 0 measurement, not a preference.

## Shapes live in Kindling

A shape is a block inside a Prototype. The script is text. The parameters are Kindling values.

```
prototype Flange {
  param width: Length = 40 mm
  param holeDiameter: Length = 5 mm

  shape Plate {
    sculta """
      units("mm")
      box(width, 24, 4)
        | cut(cyl(holeDiameter / 2, 10, at=[-12, 0, 0]))
        | cut(cyl(holeDiameter / 2, 10, at=[ 12, 0, 0]))
        | bevel(top_rim, 0.4)
    """
  }

  entity Solid {
    mesh: shape Plate
    material: Steel
    collider: ConvexHull
  }
}
```

The compiler checks that every name the script uses is a declared parameter. Lengths and angles convert into the script's units. The block prints back in canonical form, so it round-trips like everything else in Kindling and appears in diffs.

## From shape to Prototype

The script is the source. The mesh is derived.

| Step | What happens |
|---|---|
| Evaluate | Chisel evaluates the script with the current parameter values, off the frame thread. |
| Hash | The result is keyed by script hash, parameter values and engine version. A hit skips evaluation. |
| Store | The mesh enters the content-addressed store as a glTF asset with normals, UVs and PBR parameters. |
| Reference | The entity's `mesh` relation points at the asset. The Prototype keeps the script. |
| React | A parameter changes, the core marks the shape dirty, and only that shape re-evaluates. |

Sculta emits UVs through analytic unwraps and LSCM, and PBR material parameters. It does not paint textures. Textures come from Hearth's asset pipeline and bind to the Prototype's material as usual.

Scenes of several parts map onto Prototypes with parts. Data-driven shapes such as `heightfield()` and `load_csv()` produce terrain and patterns. `text3d` produces signage. Queries such as `clearance`, `swing_clear` and `assert` let an agent check its own work: a door that clears 0.9 m passes, and the tool result says so.

## Building in VR

A person selects an entity with a Shape component and gets the same inspector as for any component.

- **Parameters as handles.** Drag a handle and the parameter changes. The mesh regenerates when the drag settles.
- **The script is always there.** Expand the block to read or type in it. Explain mode summarises it in plain language.
- **Measure and check.** A measure tool shows volume and extents. A check button runs lint and lists thin walls, gaps and overlaps.
- **Budgets are visible.** Evaluation time and face count sit beside the shape, like an Ember's fuel.

## Building as an agent

Threshold derives a tool group from the Shape schema. Scopes: `perceive.shape` and `create.shape`.

| Tool | Returns |
|---|---|
| `shape.spec(topic)` | An excerpt of the language: patterns, deform, curves, UVs, limits. Small, on purpose. |
| `shape.lint(script)` | Typed diagnostics with codes and suggested fixes |
| `shape.eval(script, params)` | A mesh asset, a report of about one hundred tokens (volume, extents, faces, defects) and a preview id |
| `shape.preview(assetId, view)` | A PNG rendered in software, no GPU |
| `shape.export(assetId, format)` | glb, stl, obj, usda or step bytes |
| `prototype.fromShape(name, script, params)` | A Prototype in the caller's draft layer |

Three properties make the loop work for a model.

- **Errors are made to be acted on.** Sculta returns codes such as `SCULTA_BOOLEAN_APPROXIMATE` and suggested corrected lines, and it only suggests a fix that verified on a sandboxed copy ([report 08]) [Verified]. Hearth passes them through as typed errors.
- **The report is short.** Upstream's own measurements show that an `inspect` of a part costs about 82% fewer tokens than alternatives ([report 08]) [Verified]. A model reads a hundred tokens and knows whether the part is right.
- **The grammar exists.** Sculta publishes a GBNF grammar. The inference gateway can hand it to a provider that supports constrained decoding, so a model cannot even produce a syntax error.

Upstream reports that twelve models passed 95.5% of tasks within three tries against 79.1% for Blender's Python API, on 3.5 times fewer tokens ([report 08]) [Verified as a claim]. The harness is public. Nobody outside the project has audited the numbers, and the task set has six items. Phase 0 reproduces a subset before Hearth quotes the figure anywhere.

## Forge and Chisel

Forge's [build loop](../04-ai/07-forge-worldbuilding-copilot.md) gains a geometry stage. Draft a script, lint it, evaluate it, read the report, look at the preview, fix what the diagnostics name, then place the Prototype in the scene. Multi-step plans build rooms: walls from boxes, stairs from patterns, furniture from macros, each step landing in the draft layer for a person to promote.

## Budgets

| Budget | Default | On breach |
|---|---|---|
| Statements per evaluation | 1,024 | Rejected before evaluation |
| Faces per shape for real-time use | 50,000. `decimate` exists for more. | Typed error, with the face count |
| Wall time, soft | 50 ms | Warning in the report |
| Wall time, hard | 2 s | Cancelled, typed error |
| Memory per evaluation | 32 MB | Cancelled |
| Calls per agent per minute | Rate limited by Threshold | `RateLimited` |

Evaluation never runs on the frame thread. Results arrive as events.

## Determinism and versions

Upstream enforces bit-identical replays with parity tests, with a documented variance of one unit in the last place in platform math functions between native and WebAssembly builds ([report 08]) [Verified]. Hearth does not depend on that. A mesh is generated once, on the Keeper or on the authoring client, and distributed by hash. An engine upgrade regenerates derived meshes as a migration job and reports any that changed.

## The upstream relationship, with open eyes

| Fact | What Hearth does about it |
|---|---|
| The public repository is 27 days old on the day of this document, with ten releases in December 2026 [Verified] | Pin. Vendor. Never track head. |
| One maintainer wrote about 69% of the commits and all recent ones. Pull requests are disabled [Verified] | Hearth owns its FFI shim. Issues go upstream. The shim is small enough to carry alone. |
| Not published on crates.io, and no API stability promise [Verified] | The pinned commit is the API. A version bump is a reviewed change. |
| Releases before v0.6.0 are GPL-3.0 [Verified] | Only v0.6.0 and later enter the repository. CI checks the licence file. |
| A fake site, sculta.cc, distributed malware under the name [Verified] | Build from source only. Checksums on every artefact. |
| Open issues cluster around glTF export fidelity [Verified] | Phase 0 runs a round-trip test suite on the export path. |
| It models solids from procedures, not clay [Verified] | Say so. Plan free-hand sculpting as a separate native tool. |

If upstream stalls, the vendored MIT code keeps working. If it changes direction, `IGeometryEngine` lets another engine take the seat.

## The Phase 0 spike

1. Bind `chisel-abi` to the upstream core at a pinned commit and call it from .NET on Windows and Linux.
2. Reproduce a subset of the upstream benchmark with one model. Record pass rate and tokens.
3. Measure evaluation latency and memory across a corpus of props, from a mug to a staircase.
4. Run the export round-trip suite on glTF, USD and STEP.
5. Compare the native library against the WebAssembly build for isolation and speed.
6. Run fifty concurrent evaluations and confirm no shared state.

Exit: a headless test that turns a script into a stored mesh asset in under 100 ms on the reference PC, with a correct report.

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) for where shapes attach.
- [Behaviour system](03-behaviour-system.md) for Kindling and the reactive core that re-evaluates shapes.
- [Forge, the worldbuilding copilot](../04-ai/07-forge-worldbuilding-copilot.md) for the build loop.
- Decision [0007: native modelling on Sculta](../06-decisions/0007-native-modelling-on-sculta.md).
