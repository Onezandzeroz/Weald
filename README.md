# Hearth

Hearth is a social VR platform where humans and AI agents are both residents, with the same
rights and the same accountability. This repository holds its kernel, its specifications and its
planning documents. It is in **Phase 0: Foundations**.

The reasoning behind every decision lives in [`docs/`](docs/README.md). Start with the
[executive brief](docs/00-executive/01-executive-brief.md) and the
[10x charter](docs/02-vision/03-the-ten-x-charter.md). This README is about the code.

## What is here

```
kernel/Hearth.Kernel/        The world model. Ids, values, schemas as data, the entity tree,
                             relations, opinion layers, the one front door, permissions, the
                             chronicle, canonical form and content hash, the reactive core and
                             tick loop, records, and the render-packet builder.
kernel/Hearth.Kernel.Tests/  Unit, property, charter, architecture and corpus tests.
presentation/                The presentation contract: the render packet and input batch codec.
                             Zero kernel types. Any renderer, in any language, implements it.
host/Hearth.Host/            `hearth`: the headless host. No window, no engine.
specs/                       The normative specifications and their test vectors.
corpus/worlds/               Frozen world fixtures with their content hashes.
docs/                        Research, vision, architecture, AI design, roadmap, decisions.
```

Nothing here needs a renderer, a game engine, a cloud account or a model provider. The kernel
references the base class library and the presentation contract, and nothing else. A test fails if
that changes.

## Requirements

- .NET SDK 10 (LTS). The build pins `10.0.100` with `latestFeature` roll-forward in `global.json`.
- No other dependency. The test stack is xUnit; that is the only package the solution adds.

If the SDK is installed per user rather than machine-wide, set `DOTNET_ROOT` to its folder so the
`hearth` executable can find the runtime.

## Build and test

```sh
dotnet build Hearth.slnx
dotnet test Hearth.slnx
```

The tests run headless and take a few seconds. They include a decoder fuzz with a fixed seed, so a
failure is reproducible.

## Run a world headless

```sh
dotnet run --project host/Hearth.Host -- host run corpus/worlds/first-light --ticks 600
dotnet run --project host/Hearth.Host -- host run corpus/worlds/door-world --ticks 120 --fire "Knock.pressed(alice)"
```

This loads the first corpus fixture, advances the simulation 600 ticks (ten seconds at 60 Hz), and
prints the tick count, the chronicle length, the packet the renderer would receive, and the
content hash. The hash must equal the one in `corpus/worlds/first-light/world.sha256`; the
`hearth hash` command prints it for any record.

`hearth lint <world>` prices a scene's frame against the frame budget rule, a quarter of the frame
to spare, with what the renderer spike measured on one machine; a world folder records its meshes'
triangles in `meshes.json`, and a mesh without a cost is named rather than guessed.

The second line runs a world that carries its own behaviour. A world folder holds
`world.body.json`, the Kindling it runs under `kindling/`, the native schemas it needs under
`schemas/`, and its frozen hash. The host compiles the Kindling, attaches each Ember to the entity
that carries its component, and runs it on the values the body saved. `--fire` raises a sibling
component's event after the first tick, as a resident's knock would; the Door's leaf then eases to
95 degrees in 36 ticks and writes nothing more.

## Compile and test Kindling

```sh
dotnet run --project host/Hearth.Host -- kindling test specs/kindling/vectors/door.kindling
dotnet run --project host/Hearth.Host -- kindling test specs/kindling/vectors/context.kindling
dotnet run --project host/Hearth.Host -- kindling test specs/kindling/vectors/collections.kindling
```

The Door is the reference Ember of [`specs/kindling`](specs/kindling/README.md), the Jacket
Trim shows context values: a `provide` an Ember gives what hangs under it, and a `use` that reads
one, and the Tray shows collections: a list, an array, a dictionary and a bag, each with its
merge rule and a budget. `kindling test` runs an Ember's tests headlessly, each in a world of its own, and names the
test, the line and the values when one fails. `kindling check <file>` compiles an Ember and prints the typed error or what it
became; `kindling print <file>` parses and prints canonically; `kindling schema-pack` prints the
catalogue of types, built-ins and schemas that a model reads before it writes Kindling.

## Join a world as an agent

```sh
dotnet run --project host/Hearth.Host -- host run corpus/worlds/first-light --listen 127.0.0.1:42400 --agent scout
```

The host prints one token per agent. An agent presents it over Threshold (NDJSON JSON-RPC on
localhost TCP), lists its tools, reads the scene, writes to its draft and chats. The smoke test
does all of this against a real host and checks every step:

```sh
py -3.10 sdks/python/smoke_threshold.py
```

## Measure

```sh
dotnet run -c Release --project tools/benchmarks
```

Every number is printed with the machine and the runtime, and where the kernel counts its own
work the count is printed beside the time. Results from one machine are in
[docs/05-product/05-phase-0-benchmarks.md](docs/05-product/05-phase-0-benchmarks.md).

## Layout

| Path | Holds |
|---|---|
| `kernel/` | `Hearth.Kernel` and its tests |
| `presentation/` | `Hearth.Presentation` and its tests |
| `host/` | `Hearth.Host`, the `hearth` command line, the Threshold server, the replication loopback, and their tests |
| `replication/` | `Hearth.Replication`: the envelope codec. Links no kernel types |
| `kindling/` | `Hearth.Kindling`: the structure parser and canonical printer. Links no kernel types |
| `specs/entity-schema/` | The schema meta-schema (JSON Schema 2020-12) and its vectors |
| `specs/presentation/` | The presentation contract and its golden-byte vectors |
| `specs/threshold/` | The Threshold protocol wire contract |
| `specs/replication/` | The replication protocol wire contract |
| `specs/kindling/` | The Kindling grammar and its vectors |
| `corpus/worlds/` | Frozen fixtures. Each holds a world body and its hash |
| `sdks/python/` | The Threshold client and the end-to-end smoke test, standard library only |
| `tools/benchmarks/` | The micro-benchmarks and their results from this machine |
| `tools/chisel-spike/` | The scripts that drove the modelling engine, and the grammar it exported |
| `docs/` | The planning documents, by volume |
| `Directory.Build.props` | Shared build properties for every project |
| `global.json` | The SDK version the build expects |

## The commitments the tests pin

The charter makes promises. Each is a test that fails when the promise is broken, not a sentence.

| Commitment | Test |
|---|---|
| 3. Round trip | `CanonicalFormTests`: parse, print, parse again, and the bytes and hash are equal; layout does not matter |
| 4. Evaluation cost | `ReactiveTests`: an idle graph evaluates nothing; each node computes once per change |
| 5. No silent failures | `DecoderFuzzTests`: every decoder fed random, corrupt and truncated input answers with a typed error, never an exception |
| 6. Mixed versions | `CanonicalFormTests`: unknown fields and unknown schemas survive a round trip byte for byte |
| 7. Corpus loads | `CorpusTests`: the fixture loads and hashes to its frozen hash |
| 9. Accountability | `AccountabilityTests`: every agent mutation is in the chronicle and names the agent; a promotion keeps the author and names who approved it |
| Replay | `ChronicleTests`: state at N plus the events after it is state at M |
| Architecture | `ArchitectureTests`: checked against the compiled assemblies, not the source |
| One front door, for agents too | `ThresholdSessionTests`: a scope refusal names the scope and the reason; a tier the policy refuses is refused at authenticate; the rate limit is a typed error with a retry time |
| Replication is lossless | `LoopbackTests`: after snapshot plus batches the participant hashes identically to the Keeper; a malformed batch is refused whole; a replayed batch is a conflict |
| Kindling is its own fixed point | `KindlingVectorTests`: the Door Ember prints byte for byte after a parse; the printer is a fixed point of the parser |

## Specifications

| Spec | Status |
|---|---|
| [Entity schema](specs/entity-schema/) | v0, normative. Meta-schema and 17 vectors |
| [Presentation contract](specs/presentation/README.md) | v1, normative. Layout, five golden-byte vectors |
| [Threshold protocol](specs/threshold/README.md) | v0, normative. Wire contract; 8 session tests and a 34-check end-to-end smoke test |
| [Replication protocol](specs/replication/README.md) | v0, normative. Envelope, frame kinds, event encoding; the loopback proves identical hashes |
| [Kindling grammar](specs/kindling/README.md) | v1, draft until G2. Expressions, statements, tests, context values and collections; the compiler, the VM and the runtime; 13 vectors |

## Conventions

- **Names are Hearth's own.** Nothing in this repository takes a name or convention from another
  VR platform, including the ones Hearth learned from. Where a document names one, it is
  describing that platform.
- **Everything is typed.** A failure is a `HearthError` with a code, a path and details. No
  exceptions cross the kernel's public surface for a condition a caller could handle.
- **Schemas are data.** A field id is never reused. A removed field is reserved. A build that
  does not know a schema keeps the component dormant with its bytes intact.
- **One front door.** Every change to a world goes through `World.Commit`: schema check,
  permission check, layer write, chronicle entry, replication hook, atomically.

## Licence

Not yet chosen. See the risks document in `docs/05-product/` for the considerations.
