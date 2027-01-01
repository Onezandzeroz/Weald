---
title: "ADR 0007: native modelling on Sculta"
volume: decisions
status: proposed
version: "0.2"
updated: 2027-01-01
---

# ADR 0007: native modelling on Sculta

**Status.** Proposed. It was to be confirmed at gate G1 together with the renderer decision, after the Chisel spike. G1 closed on 2026-12-31 without the binding the roadmap's row asks for, the C ABI bound from .NET at a pinned commit, which needs the Rust crate and a toolchain not yet approved. The record stays proposed until Phase 1's Chisel slice (slice 10) verifies that binding; see the [Phase 1 log](../05-product/10-phase-1-log.md).

## Context

An agent that can only place existing assets cannot build a world. It can arrange, but it cannot make. The obvious route, driving Blender from a model, has a record: Blender's Python API is verbose, depends on integer indices that shift, fails silently on non-manifold meshes and needs a runtime of over a gigabyte ([report 08](../07-appendix/research-reports/08-sculta-study.md)) [Verified, the maintainers' account].

You asked for [Sculta](https://github.com/wrong-nebula/sculta) to be native so that AI can sculpt and build worlds inside Hearth. Sculta is "a 1.2 MB pure-Rust 3D modeling engine for AI agents" under MIT since v0.6.0. Its language writes modelling as pipes over solids. It checks every edit for watertightness and manifoldness, rolls failed steps back, and returns error codes with suggested fixes. A hand-written C ABI already exists in its WebAssembly crate. Four permissive dependencies, no GPU, about 19 ms per evaluation by the maintainers' own measurement ([report 08]) [Verified].

The same study found reasons for care. The public repository is 27 days old. One maintainer wrote about 69% of the commits and all of the recent ones, and pull requests are disabled. Nothing is published on crates.io and no API stability is promised. Releases before v0.6.0 are GPL-3.0. A fake site distributed malware under the name. Its headline benchmark is self-reported and unaudited. And it models solids from procedures, with no sculpt brushes ([report 08]) [Verified].

## Decision

1. **Modelling is a kernel service**, named Chisel as a working codename, built on Sculta. It implements `IGeometryEngine` behind a .NET adapter, like physics and audio.
2. **The script is the source.** A shape is a block inside a Prototype, written in Sculta-Pipe inside Kindling. Generated meshes are derived assets in the content-addressed store.
3. **Agents reach it through Threshold**, through tools derived from the Shape schema: spec, lint, evaluate, preview, export, and Prototype from shape. No private channel.
4. **People edit shapes in VR** through parameter handles, with the script always readable. Free-hand sculpting is a separate native tool for a later phase.
5. **Vendor at a pinned commit**, v0.6.0 or later. Build from source in CI. Publish per-platform binaries with checksums. CI rejects any GPL-era version.
6. **Hearth owns the FFI shim.** It is small, and it is the only Rust code Hearth maintains against upstream.
7. **Budgets apply.** Statement, face, time and memory limits per evaluation, off the frame thread.
8. **Quote no upstream number until Phase 0 reproduces it.**

## Consequences

- Agents can make things, not only place them. Forge gains a geometry stage, and a model gets a short report and actionable errors instead of a screenshot.
- Kindling gains a second language inside it. The compiler must check names and units across the boundary.
- Hearth carries a young dependency. The pinned commit is the API, and a bump is a reviewed change with a round-trip and latency test.
- Phase 0 gains a spike: bind the C ABI, reproduce a benchmark subset, measure latency and memory, run export round-trips, compare native against WebAssembly, and stress concurrent evaluations.
- The word "sculpt" is used honestly in every document. Sculta is procedural modelling of solids.

## Alternatives considered

- **Headless Blender.** Broad and mature, and hostile to agents by its own API's nature, with a runtime that does not fit a client.
- **OpenSCAD or CadQuery.** Capable languages. Neither has agent tooling, a constrained-decoding grammar or an auditable validation report built in.
- **Imported meshes only.** What every other social VR platform does. It caps agents at arrangement.
- **Build a solid modeller in house.** Years of geometry work to arrive behind a project that already ships.
- **Run the Sculta MCP server as a sidecar.** Workable, but it puts a foreign process between agents and the world. The kernel service keeps one front door.

## References

- [Native modelling: Chisel](../03-architecture/10-modelling-with-chisel.md)
- [Sculta engineering study](../07-appendix/research-reports/08-sculta-study.md)
- [Forge, the worldbuilding copilot](../04-ai/07-forge-worldbuilding-copilot.md)
