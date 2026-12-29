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
```

This loads the first corpus fixture, advances the simulation 600 ticks (ten seconds at 60 Hz), and
prints the tick count, the chronicle length, the packet the renderer would receive, and the
content hash. The hash must equal the one in `corpus/worlds/first-light/world.sha256`; the
`hearth hash` command prints it for any record.

## Layout

| Path | Holds |
|---|---|
| `kernel/` | `Hearth.Kernel` and its tests |
| `presentation/` | `Hearth.Presentation` and its tests |
| `host/` | `Hearth.Host`, the `hearth` command line |
| `specs/entity-schema/` | The schema meta-schema (JSON Schema 2020-12) and its vectors |
| `specs/presentation/` | The presentation contract and its golden-byte vectors |
| `corpus/worlds/` | Frozen fixtures. Each holds a world body and its hash |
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

## Specifications

| Spec | Status |
|---|---|
| [Entity schema](specs/entity-schema/) | v0, normative. Meta-schema and 17 vectors |
| [Presentation contract](specs/presentation/README.md) | v1, normative. Layout, five golden-byte vectors |
| Threshold protocol | v0, in progress |
| Replication protocol | v0, in progress |
| Kindling grammar | v0, in progress |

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
