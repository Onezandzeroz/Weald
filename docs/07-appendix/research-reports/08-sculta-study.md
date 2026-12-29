---
title: "Sculta: engineering study"
description: "The wrong-nebula/sculta repository studied for embedding: language, validation, architecture, C ABI, MCP server, agent assets, benchmarks, project health, licence, security, alternatives"
type: research-report
status: verbatim
research_date: 2026-12-29
---

# Sculta (wrong-nebula/sculta) — Engineering Research Report

**Caveat on maturity.** The public repository is 27 days old: first commit "Initial open-source release: Forma v0.4 pure-Rust 3D modeling engine, CLI & MCP server" on **2026-12-02** [Verified, GitHub API first commit, no parents], latest commit **2026-12-29** [Verified]. Despite this, the repo shows 41.7k stars, 3.2k forks, 766 commits, 87 open issues [Verified, repo page], and the npm package `sculta-3d` shows ~98k weekly downloads [Verified, npm page]. All benchmark and verification claims below are **self-reported by the maintainers** unless noted; no third party has audited them.

## 1. Purpose and positioning; what "sculpt" means

In the maintainers' own words, Sculta is "a 1.2 MB pure-Rust 3D modeling engine for AI agents, an independent alternative to headless Blender"; `docs/explanation/why-sculta.md` argues desktop suites "optimize for opposite constraints" from agents — agents are headless, token-costly, and need structured geometric feedback, not a GPU viewport. It lists four bpy failure modes: fragile integer indices, verbose mode-switch boilerplate, silent non-manifold failures, and a >1 GB runtime [Verified, why-sculta.md + README].

"Sculpt" here is **not** organic clay sculpting. The kernel is a **f64 polyhedral B-rep-ish solid modeler**: watertight solids, CSG booleans, fillet/bevel, shell, sheet/procedural engineering parts — i.e., hard-surface procedural CAD-style modeling with polygon-mesh internals. The language/format reference explicitly draws the boundary: "hand off to Blender/companions for rigging, animation, sculpting, texture painting, and final rendering; Sculta targets procedural solids, strict booleans, and engineering exports" [Verified, docs/reference/language-and-formats.md].

Primitives [Verified, language reference + llms.txt]: `box`, `cyl`, `cone`, `sphere`, `icosphere`, `torus`, `pipe`, `tube`, `arc_tube`, `gear` (spur/helical/internal/bevel/worm), `revolve`, `extrude2d`, `loft`, `sweep`, `thread`, `text3d`, `sheet`, `facets`, `hull`, `merge`, `ellipsoid`, `capsule`, `nurbs_surface`, plus 2D sketches (`fillet2d` etc.) and data import `heightfield()`, `load_csv()`, `load_json()`, `load_scene()`.

Operations [Verified]: booleans `add/cut/intersect` (+ SDF-smooth variants), `bevel` (their term for fillet/chamfer; chamfer via `chamfer` per language doc's auto-fix notes), `shell`, `inset`, `solidify`, `mirror`, `array`/`radial` patterns, `inst()`, transforms `mov/rot/scl`, relational placement `on()`, `align`, `bisect`, `remesh` (Surface Nets), `decimate` (QEM), `subsurf` (crease-aware Catmull-Clark), `deform` (bend/twist/taper/**curve/lattice**), `unwrap` (UVs), `repair`, `smooth`/`flat`, `mat`, `vcolor`. Queries: `clearance`, `swing_clear`, `section`, `volume`, `assert`.

Subdivision surfaces: yes (`subsurf(1, crease=true)`). Meshes-as-clay, displacement maps, sculpt brushes: **not found** — explicitly out of scope.

## 2. The language (Sculta-Pipe)

Syntax [Verified, docs/reference/language-and-formats.md + grammar/sculta_pipe.gbnf]:
- **Pipelines**: `flange = box(4, 2, 0.4) | cut(cyl(0.5, 1, at=[2,1,0])) | bevel(top_rim, 0.05)`; multi-line `|` allowed.
- **Variables** persist across stateful `eval` calls; `_`-prefixed are script-local; `del("name")` removes parts. **Macros**: `def name(p1, p2=default) = expr` (Python-style `def ... =`, an expression form, not block bodies).
- **Comprehensions** `[expr for i in range(n)]` with `if` filters and tuple unpacking — **this is the only loop mechanism**; there is no explicit `if`/`for` statement syntax. Conditionals exist as `if/else` ternary expressions; v0.5.0 added comparisons/conditionals.
- **Units**: `units("mm")` (um/mm/cm/m/in/ft); default meters; Z-up right-handed.
- **Comments**: `#` to EOL; `;` also separates statements; no `/* */`. Strings have no escapes.
- **Maths**: `+ - * / // %`, `sqrt`, trig, `atan2`, `clamp`, `pow`, stateless `rand(i, seed=0)` (SplitMix64).

GBNF start rule [Verified, grammar file]: `root ::= ws-nl (stmt (nl stmt)*)? ws-nl ("#" [^\n]*)?`; pipes: `pipe-expr ::= or-expr (ws-nl "|" ws pipe-call)*`; pipe verbs are a **closed vocabulary** ("add|union|cut", "extrude", "bevel", "pattern_linear|pattern_radial", "mat|material|color", "remesh", "unwrap", "group", …).

Typing: dynamically typed expression language over scalars, strings, lists/tuples, and meshes; no static type system documented [Verified by absence in spec; Inferred interpretation]. Determinism: "bit-identical intersection points via the lexicographic-endpoint rule"; zero never `-0`; "platform-lib functions may vary by 1 ULP between native/WASM" [Verified, language reference + architecture doc]. Limits [Verified]: 4,096 statements/eval (1,024 on server/WASM), 512 items per `range()`, 8,192 comprehension steps, 2,048 macro calls, macro nesting 16, parser depth 128 (~63 nested calls), 512 placements, 512 boolean tools per call, 200k faces/part import budget, 32 MB import files.

Error model: errors are strings with **machine-actable auto-fix suggestions** — `; fix: <corrected line>`, `; fix line N:`, `; next:`, produced only if the patched script verifies on a sandboxed copy; error **codes** like `SCULTA_BOOLEAN_APPROXIMATE` are meant to be matched by agents (v0.6.0 release notes) [Verified].

There is also a second compact dialect, Sculta-DSL (`new`, `add`, `sub`, `int`, `bev`, `ext`, `ckpt`, `rb`, …) [Verified].

## 3. Validation

`MeshInvariants::compute` runs after each edit: watertightness (zero boundary edges, every edge shared by exactly two half-edges via counting-sort + Union-Find), zero non-manifold edges, consistent winding, finite vertices, no degenerate faces (area < 1e-12), positive signed volume, compactness ≥ 1e-9. Strict mode (default in MCP) rejects non-manifold/open/inverted/NaN/zero-volume results **with automatic rollback** of geometry, variables, units, and history; `tx checkpoint/rollback/undo/reset` gives O(1) copy-on-write branching [Verified, architecture doc + CONTRIBUTING budget #3]. Self-intersection: fingerprint-keyed certificates (`certify_from_operand`, `face_pairs_self_intersect` in WASM ABI) [Verified]. Zero-thickness: covered by degenerate-face/positive-volume checks; a dedicated "zero-thickness wall" detector is the `lint` command (thin walls, gaps, overlaps) [Verified, README/CLI].

## 4. Output

- **Tessellation controls**: `segs=` (cyl default 32, revolve/pipe 3–128), `rings=` (3–48), icosphere `subdiv` 0–5 (20 → 20,480 tris); `.3mf` export adds facets on curved surfaces to ~0.01 mm; `chord_tol(d)`; shapes under 16 segments stay faceted [Verified, language reference].
- **Normals/UVs**: `smooth(angle)`/`flat()` (auto-smooth 35°), `tangents(...)`, `unwrap(angle, margin)` generating analytic plane/cyl/cone/sphere/torus, cube-sphere, sweep/loft, and LSCM UVs; sRGB→linear color conversion for glTF; `mat(name, color, metallic, roughness, alpha, emissive, transmission, ior, double_sided)`; vertex colors survive booleans [Verified]. Materials are PBR parameters — **no image texture painting**; GLB import copies embedded base-color/emissive images without decoding [Verified].
- **Coordinate system/units**: internal unitless f64, right-handed **Z-up**, meters default; GLB converts to Y-up and scales by `meters_per_unit()`; 3MF carries `model/@unit`; STL/OBJ raw coordinates (OBJ Z-up by default, `yup=true` option) [Verified].
- **Scene**: named parts, `group("path", ...)` with pivots, `--scene`/`scene:true` multi-part export; `_`-locals excluded [Verified].
- **Size/time**: v0.2 verification gate reported median cold-start+eval+export **18.83 ms**, peak RSS **2.16 MB**, 1.1 MB binary; AGENTS.md cites ~15 ms example builds [Verified as self-reported]. Current binaries: ~6–9 MB native (corrected in README commits on Dec 28), 2.96 MB WASM; CI budgets cap ≤7.8 MB native / ≤3.2 MB WASM [Verified].

## 5. Architecture

Crates under `crates/` [Verified, tree + architecture doc]: **sculta-core** (f64 kernel: PolyMesh, selectors, BVH-localized CSG, modifiers, transactional Scene, invariants, software PNG rasterizer, SVG drafter, exporters incl. STEP AP214 and .blend), **sculta-lang** (Sculta-Pipe/DSL evaluator with embedded GBNF), **sculta-cli**, **sculta-mcp** (default members), plus opt-in **sculta-wasm**, **sculta-server** (HTTP/1.1), and domain crates **sculta-cad** (sketch solver, joints; STEP *import*), **sculta-print** (slicing-adjacent DFM, 18 printer profiles), **sculta-sheet** (sheet metal), **sculta-fem** (stress checker).

- **Rust library**: `sculta-core` is the kernel library with a large public facade (`Scene`, `PolyMesh`, `EdgeSelector/FaceSelector`, `convert_bytes`, `repair_mesh`, `MeshInvariants`, `smooth_boolean`, …) [Verified, lib.rs]. **Not published on crates.io** — crates.io API returns 404 for sculta-core and a search finds no "sculta" crates [Verified]; consume via git dependency. No SemVer/stability guarantees are stated [Verified by absence].
- **Dependencies**: core depends only on `serde`, `serde_json`, `thiserror`, `smallvec` (+ optional `cc` for jpeg) [Verified, Cargo.toml] — a hand-rolled TrueType loader, PNG rasterizer, STEP writer, CDT, SIMD. All four are MIT/Apache-2.0 dual-licensed [Inferred from well-known crates; the list itself Verified]. No OCCT, no geometry-kernel dependency — this matters legally and for supply chain.
- **C ABI / FFI**: yes — **sculta-wasm is a hand-rolled `#[no_mangle] extern "C"` bridge, deliberately without wasm-bindgen**: `sculta_alloc/dealloc`, `sculta_result_ptr/len/is_err`, `sculta_session_new/eval/export/...`, ptr+len UTF-8 strings, single global result buffer, `thread_local! RefCell` state (single-threaded per instance), FS import disabled in WASM [Verified, crates/sculta-wasm/src/lib.rs]. This same C-ABI pattern is the natural FFI seam for .NET P/Invoke [Inferred].
- **Python**: `python/sculta_api` (`sculta-api` on PyPI **not found** — PyPI JSON returns 404) is a typed zero-dependency wrapper (Python ≥3.10, setuptools) that **spawns the native `sculta` binary** via subprocess with `eval --json` and parses stdout; `Shape`/`Assembly` classes [Verified, pyproject.toml + __init__.py]. `sandbox/sculta.py` exists for air-gapped sandboxes [Secondary, llms.txt].
- **MCP ↔ core**: fully **in-process** library calls (`sculta_core::Scene`, `sculta_lang::eval_script`); single mutable Scene, one process; no subprocess except .blend via Blender bridge [Verified, crates/sculta-mcp/src/main.rs].
- **Send/Sync**: not documented in core [Verified by absence]. WASM state is `thread_local` [Verified]. sculta-server is explicitly multi-threaded (1–64 workers, bounded queue, per-request `catch_unwind`, `panic="unwind"` kept) with per-request scenes [Verified, architecture doc] — so multiple scripts **can** evaluate concurrently in one process via the server pattern; MCP/CLI use one Scene sequentially [Inferred]. `Arc<PolyMesh>` part storage implies snapshot sharing across threads is intended to be sound [Inferred].
- **Caching/incremental**: a `#[doc(hidden)] op_cache` module with a 32 MiB operation cache (`SCULTA_OP_CACHE=0` disables) and fingerprint-keyed manifold/self-intersection certificates that let strict-mode invariant checks skip whole-mesh recomputation [Verified, architecture doc + MCP main.rs]. Not an incremental *editor* — scripts re-evaluate, results cached.

## 6. MCP server

Four tools, protocol `2024-11-05`, stdio JSON-RPC 2.0 only (no HTTP transport in the MCP binary) [Verified, main.rs]:
- `eval { code (required), strict=true, inline, mode: shaded|section|wire|scale, out: [paths], part, scene, size, view: quad|front|…|iso }` — transactional, ~100-token diff, can export+render in one turn.
- `inspect { lint, part, topic: patterns|deform|curves|uv|normals|remesh|scene|stdlib|limits }` — read-only, progressive specs.
- `tx { action: checkpoint|rollback|undo|reset, tag }`.
- `export { path(s), part, scene, size, view, inline, mode }` — glb/step AP214/3mf/stl/obj/svg/blend + PNG.

Unknown args are rejected against a schema table; wrong types error. Sandbox: `--root DIR` (repeatable) / `SCULTA_MCP_ROOT=DIR[:DIR]` restricts export destinations *and* script `load()` via `set_fs_import_roots`, rejecting `..`, absolute paths outside, symlinks and dangling symlinks pointing outside; blank/invalid root → exit 2; also `--max-faces`, `--max-import-bytes`, `--log`/`SCULTA_MCP_LOG` (JSONL journal), 16 MiB frame cap, `catch_unwind` per call [Verified]. HTTP mode is the separate `sculta-server`: `/health`, `/spec?gbnf=1`, `POST /v1/eval`, `POST /v1/process` (base64 assets only, no host FS), 1,024-statement cap, 16 MiB body, 15 s timeouts, queue-full 503 [Verified, apis.md]. A root `Dockerfile` exists; server ships as ~15 MB musl `FROM scratch` container [Verified, tree + architecture doc]. SECURITY.md: private advisory reporting, `--root`/`--no-fs`/`--fs-root` guidance, SHA-256 checksums, npm `--provenance` attestations [Verified].

## 7. Agent-facing assets

`grammar/sculta_pipe.gbnf` (embedded in sculta-lang; emitted by `sculta spec --gbnf` for llama.cpp/vLLM/XGrammar constrained decoding) [Verified]; `AGENTS.md` (integration guide, modeling loop, gear-meshing and cutter-overlap pitfalls, token economics like `inspect(part)` cutting tokens ~82%) [Verified]; `skills/sculta/SKILL.md` (installable via `npx skills add wrong-nebula/sculta`; two workflow modes — exact-spec 1–2 call CAD vs. multi-pass "hero prop" refinement with an explicit warning against declaring victory after a trivial first pass; recipes; machine-verifiable success criteria `WT=ok NM=0 B=0`) [Verified]; `llms.txt` (repo map, quick commands, language reference, runtimes) [Verified]. Why it works for LLMs: closed pipe vocabulary + GBNF makes syntax enforceable at decode time; named semantic selectors replace fragile indices; text observation channel (~100 tokens) replaces screenshots; deterministic rollback gives hard success/fail signals; progressive disclosure keeps base prompt ~700–1,300 tokens [Verified, AGENTS.md/SKILL.md/architecture doc].

## 8. Benchmarks

The headline: "95.5% of tasks passed within three tries by 12 AI models vs 79.1% for Blender's Python API, using 3.5× fewer tokens" [Verified as a claim in README]. `docs/EXTENDED_BENCHMARK_REPORT.md` details: stock headless **Blender 5.3.0 (bpy)** vs Sculta-Pipe, **6 tasks** (`flange_plate`, `pipe_tee`, `beveled_enclosure`, `hex_nut`, `subdiv_mug`, `pedestal_bowl`), up to 3 turns, **254 paired matrix trials + 144 ablation trials**; aggregate Pass@3 45/64 (95.5%) vs 37/53 (79.1%); mean volumetric IoU 0.768→0.944; per-model token reduction 1.94×–15.47×. The "12 models" (Anthropic claude-opus-5.5/haiku-5.5, Google gemini-4-neon/hydrogen, OpenAI gpt-6.2-astra/sol, Qwen4-max, Z.ai GLM-5.4, xAI grok-4.7, DeepSeek v4.1-flash, Tencent hy4-flash, Mistral Large 4.0) were run through **OpenRouter** (`bench/eval_matrix.py` uses `OPENROUTER_API_KEY`) across 9 labs; Mistral completed only 1 paired task before HTTP 400s. Verification used trimesh 5.2.2 + scipy 1.18.1 (Chamfer, Hausdorff-99, winding-number IoU, watertight checks) [Verified, report]. **Who ran it: not stated** — no author, lab, or external verifier is named; "independent verification" refers to project scripts (`bench/gate_verify.py`, `bench/verify.py`) not using sculta's own assertions, and docs/VERIFICATION_REPORT.md (covering v0.2) confirms this self-verification model [Verified]. **The harness is public**: `bench/` contains `eval_matrix.py`, `tasks.py`, `verify.py`, `token_ledger.py`, and raw logs including `bench/results/matrix_trials.jsonl` [Verified]. Treat numbers as self-published and unaudited; sample sizes per model are small [Inferred assessment].

## 9. Project health

- Latest release **v0.6.0, 2026-12-28**; last commit 2026-12-29 [Verified]. Ten releases between 2026-12-03 and 2026-12-28 (v0.4.2→v0.6.0) — a daily-ish cadence during December [Verified, releases page].
- History: public repo begins Dec 2, 2026 as "Forma v0.4"; v0.4.2 relicensed **GPL-3.0-or-later "matching Blender's license"**; **v0.6.0 relicensed to MIT** with "contributor consent gathered in #362" [Verified]. Pre-v0.4 history (v0.2 gate docs) predates the public repo [Verified, VERIFICATION_REPORT.md].
- Maintainers: effectively **one** — `wrong-nebula` authored 526/766 commits (~69%) and every recent commit, and is the sole npm collaborator (`wrongnebula`); others: tupizz (69), ShuaixinHuang (29), onlinegill (15), **`claude` (14 commits — an AI co-author)**, cykaan (12), plus ~25 minor contributors; AmChuri made the post-#821 doc commit [Verified, contributors API + commits]. **Bus factor ≈ 1** [Inferred].
- Governance [Verified, CONTRIBUTING.md]: **pull requests are disabled**; issues only; maintainers implement changes themselves "to keep the architecture consistent and maintain code quality"; release process is a maintainer-run Monday review cadence with CI-enforced budgets (binary size caps, 4-tool MCP schema <4,200 B compact JSON, strict watertightness default, opt-in domain crates). No foundation, no public decision body [Verified by absence].
- Open issues (87): dominant themes are **GLB export/round-trip fidelity** (#976–980: lost extras, pivots, decal anchors, shading changes), a cluster of **mesh-API validation tasks** (#962–975, many from contributor denisbogatov), MCP/addon bugs (#986), and the pinned **sculta.cc malware issue #821** [Verified].

## 10. Licence and legal

MIT since v0.6.0 (workspace `license = "MIT"`; CONTRIBUTING confirms) [Verified]. Previously GPL-3.0-or-later for ~3.5 weeks [Verified]. **No trademark policy, no CLA found** [not found]. The **sculta.cc incident** [Verified, issue #821]: a fake site distributed "Sculta v0.4.7 for Windows" (~60 MB vs the legitimate 1–2 MB) containing crypto-mining malware; maintainer confirmed non-affiliation on Dec 22, added README/SECURITY warnings, pinned the issue; registrar-abuse reporting template shared. Separately, **sculta.net** is a third-party monetized "online studio built on the open-source Sculta engine" that transparently links upstream (found via a 2-point "Show HN" on Dec 28) [Verified] — it is also not an official channel. Dependency licences: core deps are permissive MIT/Apache-2.0 [Inferred, see §5]; no copyleft geometry kernel is used (all hand-rolled) [Verified by dependency list]. Note the licence switch means older tags (v0.4.2–v0.5.1) are GPL — pin accordingly [Inferred].

## 11. Security

No unsafe-by-default operations; workspace lints warn on `unsafe_op_in_unsafe_fn`, `undocumented_unsafe_blocks`, `unwrap_used` [Verified, Cargo.toml]. Filesystem: CLI `--no-fs`/`--fs-root`; MCP `--root`; server/WASM deny host FS entirely (base64 assets only; `allow_fs_import=false`) [Verified]. Resource limits: statement caps (4,096/1,024), import caps (32 MB/200k faces), 16 MiB frames/bodies, bounded queues, 15 s timeouts, per-call `catch_unwind`, 32 MiB op cache cap [Verified]. Fuzzing: 11,000 ops/1,000 episodes with 0 panics, 360-seed fuzz tests (self-reported) [Verified as claims]. Known vulnerabilities: **none disclosed; not found** in advisories or third-party channels. The only real-world security event is the third-party sculta.cc malware distribution [Verified].

## 12. Related projects and alternatives

Same account (wrong-nebula, 69 repos) [Verified, repos page]: **Clipen** — 637 KB pure-Rust headless 2D/SVG CAD & illustration engine (80★); **Hullyeah** — Rust/WASM 3D-scan mesh conditioning/decimation/collision-hull engine, does Sculta's cross-engine retopology (180★); **BoneDry** — pure-Rust headless rigging/kinematics/procedural animation engine (268★); **Jolteon** — pure-Rust/WASM headless renderer with optional Metal ray tracing (345★); **Planner** — Python parallel cross-engine goal-planner MCP gateway over this stack (21★). Together these form a "wrong.systems 3D creative stack" [Verified, skills repo description].

Alternatives, one line each [Inferred, general knowledge; no direct comparisons found in the repo's docs]: **OpenSCAD** — similar declarative CSG-with-rollback niche in C++, weaker validation, no MCP/agent tooling; **CadQuery/build123d** — Python B-rep on OCCT, true parametric B-rep fillets/booleans but heavier and token-costly; **Blender headless (bpy)** — vastly broader but ~1 GB, index-fragile, silent topology failures (Sculta's explicit foil); **Zoo/KCL** — comparable agent-facing CAD DSL, closed-source cloud; **Manifold** — a fast mesh-boolean library only, no language/validation/exports surface.

## 13. Hardware and platform requirements

CPU-only, no GPU required anywhere (software rasterizer) [Verified, README/architecture]. Footprint: peak RSS 2.16 MB on canonical parts and 18.83 ms eval+export (v0.2 gate, self-reported); binaries 1.1 MB then, ~6–9 MB native now, 2.96 MB WASM [Verified]. Windows: official PowerShell installer (64-bit Intel/AMD), npm distribution, and CI artifacts [Verified]; Windows was also the platform the malware site targeted [Verified]. Determinism: bit-identical geometry and byte-identical GLB replays enforced by parity tests and lexicographic-endpoint intersection math, with the documented caveat of ≤1 ULP variance in platform-lib math functions between native and WASM [Verified]. Concurrency: WASM single-threaded; native server multi-threaded per-request [Verified]. No stated minimum CPU/memory [not found].

---

## Fit and risks for embedding inside a .NET kernel

**Fit.** Sculta is unusually well suited to native embedding: pure Rust, four permissive dependencies, no OCCT/GPU, small binaries, a documented **C ABI already exists** (the wasm crate) whose `alloc/eval/export` pattern ports directly to P/Invoke on `wasm32` or native `extern "C"`. A .NET host could run one native library, many concurrent `Scene` sessions (the server crate demonstrates multi-worker, per-request isolation), with transactional rollback matching a world-editing event loop. Determinism and machine-verifiable invariants (`WT/NM/volume`) give agents hard success signals; millisecond eval fits per-frame agent iterations. MIT licensing (v0.6.0+) permits embedding in a closed platform.

**Risks.** (1) Bus factor ≈1, repo 27 days old, no crates.io publication, no API-stability guarantees — the C ABI you bind is effectively unversioned; pin a commit. (2) Everything except the code is self-reported (benchmarks, determinism, RSS); nothing third-party audited. (3) It is a **polyhedral/CSG** kernel — expect faceted fillets and mesh-level (not exact B-rep) behavior for organic shapes; true STEP import needs the separate `sculta-cad` build. (4) Recent licence churn (GPL→MIT) and GLB export/round-trip bug clusters (#976–980) affect asset pipelines. (5) Brand confusion is active (sculta.cc malware, sculta.net reseller) — verify SHA-256 and build from source. Budget for maintaining the FFI shim in-house.

## Sources

- https://github.com/wrong-nebula/sculta (repo page, crates/, docs/, bench/, python/, skills/ trees)
- https://raw.githubusercontent.com/wrong-nebula/sculta/main/{README.md, AGENTS.md, ROADMAP.md, llms.txt, CONTRIBUTING.md, SECURITY.md, Cargo.toml}
- https://raw.githubusercontent.com/wrong-nebula/sculta/main/docs/{EXTENDED_BENCHMARK_REPORT.md, VERIFICATION_REPORT.md, reference/language-and-formats.md, reference/apis.md, explanation/why-sculta.md, explanation/architecture.md}
- https://raw.githubusercontent.com/wrong-nebula/sculta/main/crates/sculta-core/Cargo.toml, .../crates/sculta-wasm/src/lib.rs, .../crates/sculta-mcp/src/main.rs, .../grammar/sculta_pipe.gbnf, .../python/pyproject.toml, .../python/sculta_api/__init__.py, .../skills/sculta/SKILL.md
- https://github.com/wrong-nebula/sculta/releases, /issues, /issues/821, /graphs/contributors
- https://api.github.com/repos/wrong-nebula/sculta/commits (first/last commits), /contributors
- https://www.npmjs.com/package/sculta-3d
- https://crates.io/api/v1/crates/sculta-core (404) and https://crates.io/api/v1/crates?q=sculta
- https://pypi.org/pypi/sculta-api/json (404)
- https://hn.algolia.com/api/v1/search?query=sculta
- https://github.com/wrong-nebula?tab=repositories
- https://sculta.net/
