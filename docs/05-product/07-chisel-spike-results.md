---
title: "Chisel spike results"
volume: product
status: draft
version: "0.1"
updated: 2026-12-29
---

# Chisel spike: Sculta v0.6.0 on this machine

Status: spike report, Phase 0. Numbers are from this machine only.

**Machine:** Intel Core i7-10875H (Family 6 Model 165), 8 cores / 16 logical, Windows 11
(10.0.26100), 32 GB. **Sculta:** v0.6.0, the Windows x86_64 release.

## Provenance

The Windows release was downloaded once and verified before anything was run.

| Item | Value |
|---|---|
| Asset | `sculta-windows-x86_64.zip` |
| Size | 7,278,409 bytes |
| SHA-256 (published on the release) | `0467e5962d864999de5ab58f8b05f6f985e385308d80cd35a3e6652e7548efba` |
| SHA-256 (measured locally) | `0467e5962d864999de5ab58f8b05f6f985e385308d80cd35a3e6652e7548efba` |

The match is what allowed the archive to be extracted and run. The archive holds two
executables and nothing else: `sculta.exe` (the command line) and `sculta-mcp.exe` (an MCP server
over stdio). There is no C ABI library in the Windows release; an in-process binding needs the
Rust crate, which is why the design vendors the source at a pinned commit.

## What was driven, and how

A three-line mug: a shelled cylinder for the body, a torus cut by a box for the handle.

```
body = cyl(r=0.040, h=0.095, segs=48) | shell(t=0.004, open_top=true)
handle = torus(R=0.028, r=0.006, segs=32) | rot(90, 0, 0) | move(0.046, 0, 0.0475) | intersect(box(0.02, 0.02, 0.06, at=(0.046, 0, 0.0475)))
mug = body | add(handle)
```

Three paths were exercised, each from a worker process with `--no-fs --strict`, so the engine
could touch no file:

1. **CLI, one process per call** (`sculta eval --json`): the simplest sidecar.
2. **MCP over stdio, one long-lived process** (`sculta-mcp.exe`, JSON-RPC 2.0, protocol
   2024-11-05, tools `eval`, `inspect`, `tx`, `export`): the shape the design prefers for an
   agent runtime inside a host.
3. **Grammar export** (`sculta spec --gbnf`) and **critique lint** (`sculta lint --critique`).

## Results

| Measurement | Median | p95 | Runs |
|---|---:|---:|---:|
| Evaluation, as Sculta reports it (`elapsed_ms`) | 5.77 ms | 6.72 ms | 50 |
| CLI end to end: process spawn, evaluate, parse JSON | 14.82 ms | 16.99 ms | 50 |
| MCP `initialize` handshake | 3.7 to 5.8 ms | | 2 |
| MCP `eval` with a unique script per call | 3.28 ms | 4.45 ms | 30 |
| of which Sculta's own evaluation | 2.96 ms | | 30 |
| MCP `eval` with an identical script (cache hit) | 0.43 ms | 0.60 ms | 20 |

The shape budgets in the Chisel design are 50 ms soft and 2 s hard. This mug is far inside them
on every path. The spike does not measure a large model; the design's own limits (1,024
statements, 50,000 faces per part) are what a real budget test must exercise.

### What the engine checks, and reports

Every part comes back with a typed geometry report. For the mug: `watertight: true`,
`consistent_winding: true`, `non_manifold_edges: 0`, `boundary_edges: 0`, `degenerate_faces: 0`,
`genus: 0`, Euler characteristic 4, 710 faces, signed volume 1.098 × 10⁻⁴ m³. The body alone is
tagged by region (`cavity`, `bottom`, `side`, `top`), which is what a Threshold tool would show an
agent.

### Two findings beyond timing

- **Errors are typed with a line number and a fix.** The first draft used `rot(rx=90)`. The answer
  was `line 3: | rot(): unknown keyword argument 'rx' (accepts positional arguments only)`. The
  exit code was still 0; the failure is in the JSON (`"ok": false`). A worker must read the body,
  not trust the code.
- **The critique lint caught a real flaw in the mug.** `lint --critique` returned
  `FLOATING_SHELL` on the `mug` part: "2 disconnected shells in one part (overlap/union or split
  into named parts)". The handle touches the body but does not fuse with it. That is exactly the
  class of mistake the lint exists for, found on the first thing it was shown.

### Caching is by content

An identical script evaluated again costs 0.43 ms over MCP, because the server answers from
cache. This lines up with the behaviour design's "compiled code is cached by Ember content hash":
a `shape` block whose parameters have not changed re-evaluates for free. A benchmark that does not
vary the script measures the cache, not the engine; the numbers above vary one radius per call.

### The grammar is exportable as GBNF

`sculta spec --gbnf` writes a 3,034-byte grammar in the format llama.cpp, XGrammar and vLLM
accept for constrained decoding. A model writing a `shape` block can therefore be constrained to
valid Sculta-Pipe syntax before the evaluator ever checks names, arguments or geometry. The two
layers compose: grammar-constrained syntax, then the engine's typed semantic checks.

## What this settles for Hearth

- The sidecar design is sound and cheap: a few milliseconds per evaluation, far under budget.
- A long-lived MCP process is about four and a half times cheaper per call than spawning the
  CLI, and is the right shape for an agent runtime that shares a host.
- The MCP `eval` tool takes `code`, not `script`, and caches by content.
- The in-process binding (the Rust crate) is still the right end state for the kernel's own
  service; this spike shows the sidecar is a fine bridge until then.
- A worker must treat the JSON body as the result, since a failing evaluation can exit 0.

## Not done here

- The real in-process binding, which needs Rust and the crate.
- A budget test at the design limits.
- Feeding the engine's output into the render path as an asset (Chisel's mesh becomes a
  content-addressed asset; that path is a Phase 1 row).
