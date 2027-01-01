---
title: "Persistence, records and assets"
volume: architecture
status: draft
version: "0.1"
updated: 2026-12-29
---

# Persistence, records and assets

This document defines what happens when you press save. It gives you the record schema, the signed provenance block, the canonical text form on disk, the asset pipeline from import to render, the derived assets for shape meshes and speech models, the package format, versioning with its conflict policy, and the duties around export and deletion.

## What a saved world is

A saved world is one record plus the assets its tree references. The record body is the canonical form of the entity tree: entities, components, Prototypes, overrides and layer opinions, in the same shape the wire uses. The [content hash](02-entity-schema-and-prototypes.md) hashes that canonical form, with layout, timestamps and view state excluded. Saving projects live state into that form. Loading is the inverse, plus migration.

Neos kept record metadata in an encrypted local LiteDB and world payloads in a flat, content-addressed cache ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]). Resonite saves resrec records with compressed BSON metadata and stores assets behind resdb:// URLs, private by default ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]). Hearth keeps content addressing and the private-by-default posture, and replaces the opaque binary tree with formats you can read, diff and sign.

## The record model

```
record {
  id            permanent, minted by the owner
  owner         resident reference, human or agent
  kind          world | avatar | prototype | module | persona | collection
  name          display name
  description   plain text, indexed
  tags          filterable strings
  contentHash   SHA-256 over the canonical body
  manifest      for modules: imports pinned by hash, exports
  assets        entries: hash, bytes, format, role, variants
  engineRange   accepted engine format versions
  visibility    private | unlisted | public
  licence       SPDX expression
  protection    who may equip, save or copy: owner | contacts | open
  readOnly      blocks saves and edits to this record, used for judged entries
  provenance    signed disclosure, see below
  history       append-only: sequence, hash, author, time, message
  parent        source of a fork or save-as, empty for roots
  thumbnail     asset hash
}
```

### How it compares with the CloudX record

The CloudX.Shared library in the studied Neos install exposes these record fields: id, ownerId, recordType, name, assetUri, globalVersion, localVersion, lastModifyingUserId, lastModifyingMachineId, description, ownerName, tags, path, thumbnailUri, creationTime, lastModificationTime, firstPublishTime, isPublic, isForPatrons, isListed, visits, rating, randomOrder, neosDBmanifest and submissions ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]). Resonite's resrec keeps that shape with compressed BSON metadata ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]).

| Concern | CloudX record | Hearth record |
|---|---|---|
| Versioning | Two counters, global and local | Append-only history of full versions |
| Provenance | Absent | Signed, queryable, per type |
| Licence | Absent | SPDX field on every record |
| Forks | No parent link | parent points at the source record |
| Engine compatibility | Implicit in the build | engineRange declared and checked |
| Assets | One assetUri plus a manifest list | Per-hash entries with roles and tiers |

The gaps show: the Neos to Resonite transition hit format problems with no field declaring what a record expected ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md)). engineRange is the fix, following the Minecraft datapack pattern of a declared format range ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), [Verified]).

## Provenance is a signed field

Resonite ships an AI_GeneratedContent component: a Source string, per-type usage levels for Text, Image, Audio, Video, Model, Scene and Code at None, Concepts, Modifications or Generation, a LiveInteraction flag for content that talks to an AI live, and a Human Made Content counterpart, emitting filterable @-tags on save ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]).

Hearth generalises that component into a signed, queryable record field [Hearth design]:

```
provenance {
  origin          human_made | ai_assisted | ai_generated
  usage           per type: text, image, audio, video, model, scene, code
                  level: none | concepts | modifications | generation
  tools           tool name plus a short description, one entry per tool
  liveInteraction Bool: this content converses with an AI while it runs
  signature       over the whole block, by the publishing key
}
```

Signing makes the claim attributable and tamper-evident, and indexing makes it answerable: list the public worlds with generated code is one query. The live-interaction flag matters most here, because an agent resident is exactly the case it describes. Content Credentials in the style of C2PA are a to-be-validated option for imported media that already carries such manifests. Phase 0 validates before anyone promises it [Inferred].

## Canonical text form on disk

A record body also exists as Kindling text: one file per Prototype or Ember, plus a module manifest at the root. Text is a printer and a parser of one model, checked by the round-trip property test on every save ([03-behaviour-system.md](03-behaviour-system.md)). Layout, timestamps and view state stay out of the content hash, so copies differing only in editor state hash equal ([report 05](../07-appendix/research-reports/05-clean-data-model-prior-art.md), design rule 3).

```
mug-pack/
  hearth.module      manifest: name, version, imports by hash, exports, licence
  text/
    Mug.kindling     one file per Prototype or Ember
    Level.kindling
  assets/
    4f2a9c...e91.glb files named by content hash
    9c07b1...3d1.ktx2
  variants.index     quality and platform tiers, when present
  signatures/        detached signatures over manifest and text
```

**As built, 2027-01-01 (Phase 1, slice 1).** A world folder today holds `world.body.json` in the
canonical format, the Kindling it runs under `kindling/`, the native schemas it needs under
`schemas/`, and `world.sha256`, the frozen content hash of the body as loaded. The host compiles
the Kindling and registers its schemas before it reads the body, so a component written as
`hearth.doors.Door` resolves; each Ember then attaches to the entity that carries its component and
adopts it, keeping the values the body saved. The manifest, variants, signatures and the
content-addressed assets come with the package format in Phase 1's persistence slice.

**As built, 2027-01-01 (Phase 1, slice 3).** Two hashes are taken from a world's canonical form, and
they are no longer the same value. A record's hash and a folder's `world.sha256` are the digest of
the body text: a version is identified by it, a save is checked against it, and a world loaded from
the body must print back to it. The live world keeps its own content hash, the root of a trie over
its state that is updated as the state changes ([Entity, schema and Prototypes](02-entity-schema-and-prototypes.md)).

## The asset pipeline

Every asset is content-addressed by SHA-256: the name on disk, the address on the wire and the integrity check at import, the scheme Neos used for its flat cache of hash-named files ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]).

Source formats enter once and convert to runtime formats:

| Kind | Source formats | Runtime format | Why |
|---|---|---|---|
| Mesh | FBX, OBJ, glTF | glTF buffers processed by meshoptimizer | Smaller GPU memory and faster uploads |
| Texture | PNG, JPEG, WebP, HDR | KTX2 with Basis Universal supercompression | One transcode per platform to the native GPU format |
| Audio | WAV, MP3, FLAC, Ogg | Vorbis or Opus for playback, FLAC for archive | Compressed at rest, decodable everywhere |
| Fonts | TTF, OTF | MSDF atlases | Crisp text at any distance and zoom |
| Shape script (derived mesh) | Sculta-Pipe text inside a Kindling shape block | glTF buffers with normals, UVs and PBR parameters | Generated by Chisel and cached by hash, never imported |
| Speech model (GGUF) | GGUF from the curated catalogue | GGUF as served, verified at download | Served by the gateway's download service, cached locally |

glTF is the spine: models arrive through importers, become glTF structures, and the runtime conversions start there. A record may carry variants of one asset, tiers such as full, reduced and low. Resonite packages carry an optional Variants/ folder ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]), and Hearth makes tiers first-class in the manifest, picked by device class and bandwidth [Hearth design].

Storage has four tiers.

- **Local cache.** A flat store of hash-named files, the same idea as Neos's Assets folder: 9,027 files, about 2.3 GB in the studied install ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]).
- **In-session transfer.** Late joins fetch cache first, then peers, then the store, with resumable transfers ([04-replication-and-sessions.md](04-replication-and-sessions.md)). Resonite moves local:// URLs entirely inside the session ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]).
- **Cloud store and CDN.** The official cloud runs the asset service, and self-hosted hosts point the same interface at any object store, because cloud is optional ([principle 9](../02-vision/01-vision-and-principles.md)).
- **De-duplication and orphans.** One hash counts once against quota, as resdb:// deduplicates ([report 07](../07-appendix/research-reports/07-primary-source-extracts.md), [Verified]). Orphan collection walks the store nightly and deletes hashes no live record version references, after a grace period so a rollback never dangles [Hearth design].

```mermaid
flowchart TB
    S["Source file"] --> W["Import wizard: decode and validate"]
    W --> C["Runtime conversion: meshopt, KTX2, Opus, MSDF"]
    C --> H["SHA-256 content hash"]
    H --> L["Local cache: flat hash-named store"]
    L --> N{"Next hop"}
    N -->|"in session"| T["Peer transfer, resumable"]
    N -->|"on save"| R["Cloud store and CDN"]
    T --> F["Renderer fetch by hash"]
    R --> F
    F --> D["GPU upload and draw"]
```

## Derived assets: shapes

A shape never enters through the import wizard, because its source is text. The script is the source: it lives in the Prototype as canonical Kindling text and round-trips like the rest of the model. The generated mesh is a derived asset, keyed by the script hash, the parameter values and the engine version. The key is the cache: identical shapes deduplicate for free in the content-addressed store, and an engine upgrade regenerates derived meshes as a migration job that reports any mesh that changed [Hearth design]. Previews, the software-rendered PNGs people and agents reason over, cache the same way. Exports for DCC round trips, USD and STEP, are produced from a stored mesh whenever a round trip needs them [Hearth design]. Sculta emits normals, UVs and PBR material parameters but paints no image textures ([report 08](../07-appendix/research-reports/08-sculta-study.md), [Verified]), so textures bind through the usual material path. [Native modelling: Chisel](10-modelling-with-chisel.md) has the language, the tools and the budgets.

## Speech models as assets

Speech models are content-addressed assets like every other asset. The inference gateway's download service serves the curated set with SHA-256 checksums, the local cache keeps them, and the worker verifies a model before it loads [Hearth design]. The first-run download is the Moonshine base model, about 77 MB at Q8 ([report 09](../07-appendix/research-reports/09-handy-study.md), [Verified] for the catalogue sizes); larger models download only when you choose them. [Native speech input: Murmur](11-speech-input-with-murmur.md) covers the modes, the consents and the licences.

## Packages

A Hearth module ships as a zip: manifest, canonical text, assets named by hash, signatures. The comparison case is .resonitepackage: one R-Main.record JSON manifest, uncompressed assets keyed by sha256, an optional Variants/ folder, and the slot tree as compressed BSON behind a FrDT header, re-importable by drag-in ([report 02](../07-appendix/research-reports/02-resonite-study-and-landscape.md), [Verified]).

| Property | .resonitepackage | Hearth package |
|---|---|---|
| Structure | BSON tree, opaque | Kindling text, readable and diffable |
| Assets | sha256-keyed folder | sha256-named files with roles and tiers |
| Integrity | None published | Detached signatures over manifest and text |
| Provenance | Via in-record components | Signed provenance in the manifest |
| Compatibility | No declared range | engineRange checked at import |

Import verifies before it touches the cache: signatures, manifest asset hashes, engine range. A mismatch is a typed error naming the entry.

## Versioning, autosave and conflicts

Every save appends a version to the history: sequence, content hash, author, time, message. Branches are heads over the history, and publishing picks one. Save-as creates a child whose parent field points back. Diffs are text diffs of canonical forms, so a version reads like a commit.

**Autosave** appends to a session journal every second while you build. A crash loses at most one second, a promise the [charter](../02-vision/03-the-ten-x-charter.md) states with chaos tests behind it.

**The conflict policy** is compare-and-swap [Hearth design]. The store accepts a save when its parent content hash matches the current head. Otherwise the save lands as a branch version with its diff, and the owner merges through the layer rules: non-conflicting opinions apply, conflicts surface as a list with reasons, nothing drops silently ([02-entity-schema-and-prototypes.md](02-entity-schema-and-prototypes.md)). Two people saving one world get a merge prompt with two readable diffs.

## Migration on load

A record carries its format version, its engine range and the schema versions it uses. On load the kernel runs the format chain, then the schema chains, then dormancy for anything the build does not know, and re-persists the result under a new content hash. The chains, dormancy and the corpus test live in [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md): a frozen corpus loads in CI on every pull request, and a load failure blocks the merge.

## Importers and the import wizard

Decoding lives in a runtime service behind a kernel interface, never in the model. Planned bindings are SharpAssimp 6.0.5 for FBX, OBJ and the long tail, the maintained AssimpNet fork since May 2025, plus SharpGLTF for glTF structure, VRM through its glTF extensions, ImageSharp for images, and dedicated decoders for Opus, Vorbis and FLAC ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]). Neos shipped AssimpNet and a UniversalImporter inside FrooxEngine, so the work has precedent ([report 03](../07-appendix/research-reports/03-local-neos-install-study.md), [Verified]).

One licence needs a note. ImageSharp uses the Six Labors Split License: free for open-source projects and for closed-source use by organisations under $1M gross revenue, with paid tiers of $799 to $4,999 per year above ([report 04](../07-appendix/research-reports/04-engine-foundation-options.md), [Verified]). The open-source kernel qualifies today, and the choice gets revisited when revenue exists.

The import wizard is one panel [Hearth design]. You drop a file on a world or into Studio, and it shows what arrived, its guesses for colliders and materials, the texture tier, provenance defaults from embedded credentials, and the record it will create. You edit defaults and confirm. Nothing imports without the summary shown.

## Offline, LAN, export and deletion

Cloud is optional by principle 9, so the kernel ships an on-disk record store with the same API as the cloud service. LAN sessions resolve records from a shared folder or a LAN host. Export is one command to a package, for every record you can read. Deletion is immediate locally, and in the cloud it unlists the record and purges uniquely-owned assets after the orphan grace period. Data-protection duties follow the resident rights: your records export, delete and stay yours, the cloud processes them only to serve them, and agent accounts live under the same rules ([Independent AI residents](../04-ai/02-independent-ai-residents.md)).

## Where to read next

- [Entity, schema and Prototypes](02-entity-schema-and-prototypes.md) - content hashes, layers and the migration chain.
- [Replication and sessions](04-replication-and-sessions.md) - asset fetch order and resumable transfer at late join.
- [Runtime services and renderer contract](08-runtime-services-and-renderer-contract.md) - how assets reach the renderer process.
- [Resonite technical study](../07-appendix/research-reports/02-resonite-study-and-landscape.md) - the .resonitepackage and resrec details.
