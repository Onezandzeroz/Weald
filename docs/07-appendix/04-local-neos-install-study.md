---
title: "Local Neos install study"
volume: appendix
status: draft
version: "0.1"
updated: 2026-12-29
---

# Local Neos install study

This document is a readable account of the structural study of the Neos VR installation on the planning machine, carried out on 2026-12-29 and recorded in full in research report 03. A new team member can read it to learn how Neos is put together on disk: which layer owns which job, how worlds are stored, how much of Unity the engine actually uses, and how logic travels. The closing section draws the design conclusions that fed Hearth's entity model and behaviour system.

## Method and limits

- The study was strictly read-only: directory listings, PE version-resource strings, byte-level dumps and text extraction. No file was created or modified, and nothing was decompiled.
- PowerShell was blocked in the environment, so version info came from reading version resources directly as UTF-16 strings.
- The 7z-compressed assets, 503 files with the .7zbson extension, could not be read.
- Component counts are string occurrences across the readable .lz4bson payloads. LZ4 back-references truncate some names, so "Permis" stands for PermissionController. Treat every count as approximate.
- Personal data was not read. Logs, MachineID values and user settings were redacted or skipped. No plaintext record data exists locally anyway, because the record database is encrypted.
- The install sits at `C:\Program Files (x86)\Steam\steamapps\common\NeosVR`. User data sits at `%USERPROFILE%\AppData\LocalLow\Solirax\NeosVR`.

## Install layout

The install splits into five DLL layers, each with a distinct job.

| Layer | Contents | What it shows |
|---|---|---|
| `Neos_Data\Managed` | 329 DLLs, the real payload. FrooxEngine.dll at 9,026,048 bytes, CloudX.Shared.dll at 353,280, BaseX.dll at 2,242,560, plus about 200 BCL and System assemblies and 45+ Unity module DLLs | The engine is C# and owns the entire scene model itself |
| Install root | Native and host binaries: UnityPlayer.dll at 25,954,944, onnxruntime.dll at 24,038,776, Assimp64.dll, zlib, vcomp140, plus Neos.exe at 650,752 and Config.json | Unity is the graphics shell; the engine's natives sit beside it |
| `Libraries` | 5 plugin and script assemblies: CircuitSimulator, SharpCircuit, FPGA_Nodes, NeosSampleLibrary, TestNeosLibrary | User assemblies load into the running engine |
| `Tools` | About 17 standalone .NET tools with PDBs and XML docs, including FreeImage.dll at 6.4 MB | The stack ships debug symbols for its own tools |
| `RuntimeData` | PreCache with 2,584 hash-named files carrying an "Hx" binary magic, plus phantomjs.exe, yt-dlp.exe and vhacd.exe | Default content arrives as pre-cached, hash-named asset payloads |

`MonoBleedingEdge` carries the Mono VM for the Unity player. `Neos_Data` itself is 313 MB of Unity data with the Managed folder inside. No .7z, .zip or .neos archives exist anywhere in the install, and no default record JSON files exist: defaults ship only as PreCache binary assets. The install's `Logs` folder holds 26 log files named after the original depot build; their contents were not inspected.

## Notable libraries and what they reveal

| Library | What its presence reveals |
|---|---|
| onnxruntime.dll, 24 MB | ONNX model inference runs inside the client on the native side |
| POpusCodec and RNNoise.NET | Voice is Opus-encoded and noise-suppressed before it leaves the machine |
| BepuPhysics and BepuUtilities | Physics is pure C# and runs outside Unity |
| LiteNetLib | Sessions travel over a reliable-UDP library |
| LiteDB | Record metadata lives in a local embedded database |
| Google.Protobuf and Google.ProtocolBuffers | Two protobuf stacks ship together, a mark of protocol history |
| Newtonsoft.Json and Newtonsoft.Json.Bson | The CloudX REST wire format is Newtonsoft camelCase JSON, and BSON carries record metadata. No MessagePack ships |
| Mono.Cecil and CodeX | Runtime assembly inspection powers user code components |
| AssimpNet and Assimp64 | Model import runs through Assimp |
| SteamVR, Steamworks.NET, Oculus.VR, Oculus.Platform, Oculus.LipSync | Both headset SDKs ship in one build |
| SharpDX, NativeGraphics.NET, UnityNeos | Direct D3D11 interop bypasses most of Unity's module DLLs |
| SignalR client stack | The cloud API rides on SignalR connections |
| CSCore, NLayer, NVorbis, OggVorbisEncoder | Audio decode and encode happen in managed code |

One absence is as loud as the presences: no Discord SDK ships in this build. The 45 Unity module DLLs are present but largely bypassed, which is the clearest structural fact in the whole install.

## Version information

| Artifact | Version | Note |
|---|---|---|
| FrooxEngine.dll | 2022.1.28.1335 | Date-based build scheme, matching CloudX's documented rule that Build.Version is the UTC build time |
| Unity, from Player.log | 2019.4.19f1 | Matches Neos.exe FileVersion 2019.4.19.1 |
| Original depot build | 2021.11.10.1253 | Read from install log filenames. This was the last client patch |
| CloudX.Shared.dll | File date 2023-04-19 | The launcher hot-patches engine DLLs in place, so the binaries are newer than the depot |

## Config.json

The file is 273 bytes and holds keys and value types only. No credentials are present.

| Key | Type | Value found |
|---|---|---|
| unsafeModeWhiteList | array of string | empty |
| inputs | object | holds triggerDeadZone, a number |
| universeId | null | null |
| autoStartWorlds | array | empty |
| autoJoinSessions | array | empty |
| noUI | boolean | false |
| disableDesktop | boolean | false |
| pathWhitelist | null | null |

## User data layout

The user folder holds 9,033 files, about 2,332 MB. The `Assets` folder is the interesting part: it is flat, with no subfolders, and every filename is a URL-safe Base64 SHA-256 hash plus a format extension. That is a content-addressed cache.

| Item | Count | Size | Note |
|---|---|---|---|
| Assets, total | 9,027 files | 2,260 MB | Flat, keyed by SHA-256 hash |
| .webp | 5,912 | 788.4 MB | Textures |
| .lz4bson | 2,510 | 647.4 MB | LZ4-compressed BSON DataTrees, the world and object payloads |
| .7zbson | 503 | 271.3 MB | 7z-compressed DataTrees, unreadable in this study |
| .meshx | 58 | 25.2 MB | Native meshes |
| jpg, png, hdr, exr, ogg, wav | 44 | small | 28 jpg, 5 png, 4 hdr, 3 exr, 3 ogg, 1 wav |
| Neos.litedb | 1 | 71,409,664 bytes | Encrypted LiteDB. Only the header string and one collection name, AssetMetadata, are readable |
| Settings.json | 1 | 50 bytes | Version 8, MachineID redacted |

There is no Logs folder in user data, only Player.log at 9,470 bytes. Records exist nowhere as plaintext on disk: the database is encrypted and the world payloads live in the asset cache.

## The CloudX record schema

No plaintext record exists locally, so the schema was recovered from the `[JsonProperty]` attribute strings in CloudX.Shared.dll's metadata. The wire format is Newtonsoft camelCase JSON.

| Group | Fields |
|---|---|
| Identity and ownership | `id`, `ownerId`, `ownerName`, `recordType`, `name`, `path` |
| Content pointers | `assetUri`, `thumbnailUri`, `neosDBmanifest[]` |
| Versioning | `globalVersion`, `localVersion` |
| Modification trail | `lastModifyingUserId`, `lastModifyingMachineId`, `creationTime`, `lastModificationTime`, `firstPublishTime` |
| Discovery and listing | `description`, `tags[]`, `isPublic`, `isForPatrons`, `isListed`, `visits`, `rating`, `randomOrder`, `submissions[]` |
| Related DTOs | AssetInfo: `assetHash`, `bytes`, `free`, `uploaderUserId`, `countsAgainstMemberQuota`. Submission: `targetRecordId`, `submissionTime`, `submittedById`, `submittedByName`, `featured`, `featuredByUserId`, `featuredTimestamp` |
| Session and message DTOs | `sessionId`, `accessLevel`, `hostMachineId`, `compatibilityHash`, `recipientId`, `senderId`, `variableType`, `readPermissions` |

## DataTree payload structure

Each `.lz4bson` asset decodes, once LZ4 is undone, into a BSON document. The root carries a key `"Object"` holding a nested document; references are stored as dashed UUID strings, and larger assets add `"Engine"` and a `"TypeVersions"` string table up front. Slot documents carry `ID`, `Name`, `ParentReferenceID`, `Children` and `Components`, a plain recursive tree. Component documents, called workers, carry `"Type"` as an assembly-qualified name, generics stored in full, plus the component's own UUID and one sub-document per sync field keyed by the C# field name. Each field document owns its own UUID, and its value is either inline BSON or a reference to another element's UUID. A redacted structural sample:

```
"Type"  FrooxEngine.MeshRenderer   <uuid-own>  persistent  <uuid>  UpdateOrder <int>
"Enabled" <uuid>  <value>
"Mesh" <uuid>                      <- reference to the mesh element or asset
"Materials" <uuid> <uuid> <uuid>   <- reference list
"PropertyBlock" <uuid>  "ShadowCastMode" <uuid> <value>

slot: "ParentReferenceID" <uuid-parent>  "Children" [ <uuid>... ]  "Components" [ <uuid>... ]
```

## Component census

The census counts string occurrences across the 2,510 readable .lz4bson payloads. The 503 .7zbson payloads are excluded, so real totals are higher.

| Component | Occurrences | Component | Occurrences |
|---|---|---|---|
| Grabbable | 458 | GizmoLink | 61 |
| PermissionController | 288 | WorldOrb | 60 |
| SettingsManager | 262 | PBS_Metallic | 58 |
| MeshRenderer | 258 | DevToolTip | 48 |
| StaticTexture2D | 160 | VideoTextureProvider | 38 |
| GrabbableReparentBlock | 132 | SphereMesh | 32 |
| UIX.RectTransform | 118 | CapsuleCollider | 32 |
| FinalIK.VRIK | 101 | UIX.Text | 30 |
| MaterialTip | 74 | CommonAvatar.* | 30 |
| LogiX.DriverNode | 70 | PBS_RimMetallic | 11 |
| LogiX, generic slots | 65 | ValueCopy | 19 |
| BoxCollider | 63 | UIX.Button | 22 |

The interpretation: stored content is dominated by interaction affordances, PBS materials, UIX panels and IK avatars. Logic is a small fraction of what a world actually holds, and the heaviest single component type is something a builder grabs.

## How LogiX graphs are stored

A LogiX graph is not a separate structure. Every node is an ordinary component document whose `"Type"` is the assembly-qualified node class, and generic nodes carry the full .NET generic instantiation string, for example `FrooxEngine.LogiX.Actions.WriteValueNode`1[[System.String, mscorlib...]]`. Each node document holds its UUID plus per-port sub-documents, and each port carries its own UUID, exactly like any other sync field. A wire has no table of its own: a connection is stored on the input port as a reference UUID pointing at the connected output port's element ID, and the engine resolves it as a normal inter-element reference. Node layout and other visual state ride along as sync fields. This build predates ProtoFlux; its `LogiX.dll` is a 4,096-byte stub, and the logic lives inside FrooxEngine.dll.

## What this reveals, and why it informed Hearth

1. **The content-addressed cache works at scale.** 9,027 files keyed by SHA-256 hash, deduplicated for free, served from a flat folder. Hearth adopts content hashes as the identity of assets, Prototypes and compiled Embers.
2. **Per-field persistent IDs are the backbone.** Every sync field owns a UUID, which is why references survive reorganisation and why the record format could auto-upgrade. Hearth generalises this into permanent field IDs on the wire and in the saved format.
3. **BSON trees keep structure and state in one model.** The same document shape serves saving, loading and replication, with type versions declared up front. Hearth keeps one canonical form and adds schemas as data, so the shape is documented instead of implicit.
4. **Logic stored as components replicates and persists for free.** LogiX nodes are ordinary component data with port-level references. Hearth keeps that property in Embers and adds Kindling, so logic gains a readable, diffable text form.
5. **An encrypted local database made preservation hard.** Neos.litedb is ciphertext, and the cloud shutdown turned asset URLs into dead links, which is why the Neos Archive project exists. Hearth keeps records exportable in open formats from day one.
6. **Unity was already a shell.** The install shows an engine that treats 45 Unity modules as furniture behind a thin interop layer. Resonite's Splittening made that arrangement official, and Hearth starts from the split instead of arriving at it.

## Where to read next

- [Entity, schema and Prototypes](../03-architecture/02-entity-schema-and-prototypes.md) - the entity model this study informed.
- [Behaviour system: Embers and Kindling](../03-architecture/03-behaviour-system.md) - how Hearth stores and runs logic instead.
- [How FrooxEngine works](../01-research/02-how-frooxengine-works.md) - the documented engine internals behind these files.
- [Structural study report](research-reports/03-local-neos-install-study.md) - the raw findings, unsummarised.
