---
title: "Local Neos install: structural study"
description: "DLL inventory, version info, user data layout, record schema, DataTree format, component census"
type: research-report
status: verbatim
research_date: 2026-12-29
---

# Neos VR — Structural Study Report (strictly read-only; no files created/modified; no decompilation — only string-table and metadata inspection)

Note on tooling: PowerShell was blocked by the environment, so PE `VersionInfo` was recovered by reading the binaries' version-resource strings directly (UTF-16 null-stripped). Everything below is from directory listings, `od` byte dumps, `grep`/`tr` text extraction.

---

## PART 1 — Install: `C:\Program Files (x86)\Steam\steamapps\common\NeosVR`

### a. Top-level files and where DLLs live

Top level is a mixed Unity + .NET layout (73 files, ~65 MB of loose binaries). Notable top-level files (bytes):

| File | Size | | File | Size |
|---|---|---|---|---|
| UnityPlayer.dll | 25,954,944 | | NeosLauncher.exe | 2,401,792 |
| onnxruntime.dll | 24,038,776 | | UnityEngine.dll (root copy) | 2,914,816 |
| Assimp64.dll | 5,374,446 | | BaseX.dll (root copy) | 2,112,000 |
| Neos.exe | 650,752 | | UnityCrashHandler64.exe | 1,094,784 |
| Newtonsoft.Json.dll | 675,752 | | System.Reflection.Metadata.dll | 455,560 |
| System.Text.Json.dll | 355,712 | | websocket-sharp.dll | 250,368 |
| vcomp140.dll | 185,128 | | zlib.dll | 85,504 |
| steam_appid.txt (6 B), Config.json (273 B), actions.json (10,305 B), AzureKinectConfig.json (353 B), various .config/.xml/.log/.bat | | | |

**Where DLLs live (four layers):**
1. `Neos_Data\Managed\` — **329 files**, the real payload. **FrooxEngine.dll = 9,026,048 bytes**, plus CloudX.Shared.dll (353,280), BaseX.dll (2,242,560), all Unity module DLLs, and ~200 BCL/System.* assemblies (Mono runtime class libs).
2. Install root — native/host binaries (UnityPlayer, onnxruntime, zlib, vcomp140, WinPixEventRuntime, mikktspace, obs-websocket, LZ4/LZMA copies) + launcher + XML docs.
3. `Libraries\` — 5 plugin/script assemblies: CircuitSimulator.dll (21,504), FPGA_Nodes.dll (12,800), NeosSampleLibrary.dll (8,704), SharpCircuit.dll (81,920), TestNeosLibrary.dll (5,120) + CodeX/CommandX copies.
4. `Tools\` — standalone .NET tools (AdminX, Minecraft2Neos, Mineways, Blender placeholders; ~17 DLLs incl. FreeImage.dll 6.4 MB) — each a self-contained copy of the stack **with PDBs and XML docs**.
5. `RuntimeData\` — helpers: phantomjs.exe (18,587,648), yt-dlp.exe (13,770,642), vhacd.exe (210,432), SetupAssociations.exe, Neosmon\, PreCache\ (2,584 files — default-record asset payloads, hash-named, binary "Hx" magic).
6. `MonoBleedingEdge\` — Mono VM for the Unity player.

Full name list is long; the distinct/interesting Managed members beyond the usual System.*/mscorlib/netstandard (mscorlib.dll 4,072,448; System.dll 2,715,136; System.Xml.dll 3,138,048; System.Core.dll 1,046,016; System.Windows.Forms.dll 2,879,488; System.ServiceModel.dll 1,538,560; System.Data.dll 2,081,280; System.Web.dll 3,154,944; System.Design.dll 282,112; nunit.framework.dll 329,728):

`Assembly-CSharp.dll` (1,587,200), `ArchiteX.dll`, `AssimpNet.dll`, `AsyncIO.dll`, `AsyncLock.dll`, `BaseX.dll`, `Ben.Demystifier.dll`, `BepuPhysics.dll` (737,792), `BepuUtilities.dll` (128,000), `Bhaptics.Tact.dll`, `Boo.Lang.dll`, `BusinessX.dll`, `CSCore.dll` (538,624), `CUETools.Codecs.FLAKE.dll`, `CUETools.Codecs.dll`, `CloudX.Shared.dll`, `CodeX.dll` (283,648), `CommandX.dll`, `Compressonator.NET.dll`, `CortexAccess.dll`, `CortexInterface.dll`, `FreeImageNET.dll`, `FrooxEngine.dll`, `GeneX.dll`, `Google.Protobuf.dll` (363,448), `Google.ProtocolBuffers.dll` (331,776), `Graph3D.Vrml.dll`, `JM.LinqFaster.dll`, `Jeffijoe.MessageFormat.dll`, `LZ4.dll`, `LZMA.dll`, `LinqFasterSIMD.dll`, `LiteDB.dll` (358,912), `LiteNetLib.dll` (102,912), `LogiX.dll` (4,096 — stub, logic lives in FrooxEngine), `Microsoft.AspNetCore.*` (SignalR client stack: Connections.Abstractions, Http.Connections.Client/Common, Http.Features, SignalR.Client.Core/Client/Common, SignalR.Protocols.Json), `Microsoft.CSharp.dll`, `Microsoft.Extensions.*` (DependencyInjection, Logging, Options, Primitives), `Mikktspace.NET.dll`, `MimeDetective.dll`, `MinecraftNeos.dll`, `Mono.Cecil.dll` (+Pdb/Rocks), `Mono.Data.Sqlite.dll`, `Mono.Posix.dll`, `Mono.Security.dll`, `Msdfgen.NET.dll`, `NLayer.dll`, `NVorbis.dll`, `NYoutubeDL.dll`, `NativeGraphics.NET.dll`, `Neosmon.dll`, `NetMQ.dll` (188,856), `Newtonsoft.Json.dll` (656,896), `Newtonsoft.Json.Bson.dll`, `Novell.Directory.Ldap.dll`, `Octokit.dll` (1,001,472), `Oculus.LipSync.dll`, `Oculus.Platform.dll`, `Oculus.VR.dll` (528,896), `OggVorbisEncoder.dll` (894,464), `OggVorbisEncoderFramework.dll`, `Otp.NET.dll`, `POpusCodec.dll`, `PostX.dll`, `QRCoder.dll`, `QuantityX.dll`, `RNNoise.NET.dll`, `SharpDX.dll`/`SharpDX.DXGI`/`SharpDX.Direct3D11`, `SharpFont.dll`, `SignalR.Strong.dll`, `SimpleBase.dll`, `SteamVR.dll` (522,240), `SteamVR_Actions.dll`, `Steamworks.NET.dll` (372,224), `Substrate.dll` (356,352 — Minecraft format lib), `SubtitlesParser.dll`, `SuperSocket.ClientEngine.dll`, `TwitchLib.*` (Api.Core/Enums/Interfaces/Models, Api.Helix, Api.V5, Client.Models/Enums/Client, Communication, PubSub), `Unity.InputSystem.dll` (675,840), `Unity.MemoryProfiler.dll`, `Unity.Postprocessing.Runtime.dll`, `UnityNeos.dll` (251,904), `Valve.Newtonsoft.Json.dll`, `WebSocket4Net.dll`, `WindowsInput.dll`, `crunch.NET.dll`, `laszip.net.dll`, `lib-client-csharp.dll`, `obs-websocket-dotnet.dll`, `websocket-sharp.dll`, plus 45+ `UnityEngine.<X>Module.dll` (AI, AR, Animation, AssetBundle, Audio, Cloth, CoreModule 1,005,568, GridModule, IMGUIModule, ImageConversion, InputLegacy, JSONSerialize, ParticleSystem, Physics/Physics2D, ScreenCapture, SharedInternals, Sprite/SpriteShape, Subsystems, TLS, Terrain(+Physics), TextCore, TextRendering, Tilemap, UI (226,304), UIElementsModule (725,504), UIModule, UNETModule, Umbra, UnityAnalytics/Connect/TestProtocol, UnityWebRequest* (5), VFX, VR, Vehicles, Video, Wind, XRModule), and all `System.*` BCL facade/split assemblies.

### b. Library classification

- **Engine/data model**: `FrooxEngine.dll` (9 MB — the entire engine: sync data model, slots/components, importer, LogiX, UIX), `BaseX.dll` (math/primitives: float2/3/4, floatQ, mattax… + `System.half`, `Microsoft.IO.RecyclableMemoryStream`), `CloudX.Shared.dll` (the cloud client API), `CodeX.dll` (code components host), `*-X.dll` family (ArchiteX, BusinessX, GeneX, PostX, QuantityX, CommandX — feature/asset domains).
- **Unity modules**: standard Unity 2019.4 module split; largely *present but bypassed* — Neos renders through its own pipeline hooks (`UnityNeos.dll`, `NativeGraphics.NET.dll`, SharpDX for D3D11 interop).
- **Networking**: `LiteNetLib` (UDP transport), `websocket-sharp`, `WebSocket4Net`, `NetMQ`, `SignalR` client stack + `SignalR.Strong`, `Microsoft.AspNetCore.Http.Connections.Client`, `SuperSocket.ClientEngine`, `lib-client-csharp`.
- **Platform/SDK**: `Steamworks.NET`, `SteamVR`(+Actions), `Oculus.VR/Platform/LipSync`, `Bhaptics.Tact`, `CortexAccess/CortexInterface` (EMOTIVE EPOC EEG), `TwitchLib.*`, `obs-websocket-dotnet`, `WindowsInput`, `Octokit` (GitHub), `Novell.Directory.Ldap`, `Discord` — **none present** in this build (notable absence).
- **Compression**: LZ4, LZMA, zlib.dll, crunch.NET (texture crunch), Compressonator.NET, `System.IO.Compression*`. **No Brotli lib.**
- **Serialisation**: Newtonsoft.Json + Newtonsoft.Json.Bson (the CloudX REST wire format), System.Text.Json, Google.Protobuf + legacy Google.ProtocolBuffers, LiteDB (BSON database). **No MessagePack** — DataTree assets are raw **BSON** compressed with LZ4/7z.
- **Physics**: **BepuPhysics + BepuUtilities** (pure C# physics — surprising: Neos does physics outside Unity).
- **Audio**: CSCore, NLayer, NVorbis, OggVorbisEncoder(+Framework), POpusCodec (voice), RNNoise.NET (voice denoise), Unity AudioModule.
- **Media/import**: AssimpNet + Assimp64, FreeImageNET + FreeImage.dll, Graph3D.Vrml, Substrate + MinecraftNeos, laszip.net (point clouds), MimeDetective, UniversalImporter inside FrooxEngine.
- **Surprising items**: `onnxruntime.dll` (24 MB — ONNX ML inference in-engine, e.g. gesture/image ML), `phantomjs.exe` + `yt-dlp.exe` (headless web scraping/video ingest), `vhacd.exe` (convex hull decomposition for colliders), `Mono.Cecil` (runtime assembly inspection for code components), `Otp.NET` + QRCoder (2FA login), `nunit.framework.dll` shipped in a game, `JM.LinqFaster`/`LinqFasterSIMD` (SIMD perf), `Boo.Lang.dll`, `Mikktspace.NET`+`mikktspace.dll` (normal maps), `Msdfgen.NET` (SDF fonts), `RecyclableMemoryStream` bundled inside BaseX.

### c. Version info (recovered from PE version resources / logs)

- `Neos.exe`: FileVersion/ProductVersion **2019.4.19.1** (= Unity build version).
- `FrooxEngine.dll`: **2022.1.28.1335** (date-based build scheme, confirms the CloudX `Build.Version` doc comment "corresponds to the UTC time it was built").
- `UnityEngine.CoreModule.dll` (Managed): 0.0.0.0/2.0.0.0 refs; Unity engine version from `Player.log`: **2019.4.19f1 (ca5b14067cec)**.
- `LiteNetLib.dll`: no embedded product version readable (assembly refs 1.0.0.0/2.0.0.0 only).
- `CloudX.Shared.dll`: 2022-era build, file replaced **Apr 19 2023** (launcher hot-patches DLLs in place; install log filenames show original build **2021.11.10.1253**; FrooxEngine/BaseX/CloudX carry later dates than the depot — evidence of in-place self-updating via NeosLauncher.exe).
- `NeosLauncher.exe`: no meaningful embedded version.

### d. `Config.json` — keys and value types only

```
unsafeModeWhiteList : array<string>  (empty)
inputs              : object  { triggerDeadZone : number }
universeId          : null
autoStartWorlds     : array   (empty)
autoJoinSessions    : array   (empty)
noUI                : boolean (false)
disableDesktop      : boolean (false)
pathWhitelist       : null
```
No credentials present. (User-side `Settings.json` in AppData = `{Version: number 8, MachineID: <redacted>}`.)

### e. XML documentation files

- **No `FrooxEngine.xml`, `CloudX.xml`, or engine XML docs ship next to the game DLLs.** Engine-authored docs exist only as `BaseX.xml` (install root, 93,430 bytes, 1,654 lines; a second copy in Tools\AdminX) and `CloudX.Shared.xml` (Tools\AdminX only, 866 lines). All other XMLs are third-party (Newtonsoft.Json.xml 701,978 B / 11,172 lines, websocket-sharp.xml 375,609 B / 7,850 lines, System.Text.Json.xml, Octokit.xml ~1.96 MB in Tools copies, etc.).
- Member-name format — standard .NET doc-ID scheme, ~30-line sample from `BaseX.xml`:

```xml
<?xml version="1.0"?>
<doc>
    <assembly>
        <name>BaseX</name>
    </assembly>
    <members>
        <member name="T:BaseX.RawList`1">
            <summary>
             No-frills list that wraps an accessible array.
            </summary>
            <typeparam name="T">Type of elements contained by the list.</typeparam>
        </member>
        <member name="F:BaseX.RawList`1.Elements">
            <summary>
             Direct access to the elements owned by the raw list. ...
            </summary>
        </member>
        <member name="P:BaseX.RawList`1.Count"> ... </member>
        <member name="M:BaseX.RawList`1.#ctor"> ... </member>
        <member name="M:BaseX.RawList`1.#ctor(System.Int32)"> ... </member>
        <member name="M:BaseX.RawList`1.#ctor(System.Collections.Generic.IList{`0})">
        <member name="M:BaseX.RawList`1.RemoveAt(System.Int32)">
        <member name="M:BaseX.RawList`1.FastRemoveAt(System.Int32)">
        <member name="P:BaseX.RawList`1.Capacity">
        <member name="M:BaseX.RawList`1.AddRange(BaseX.RawList{`0})">
        <member name="P:BaseX.RawList`1.Item(System.Int32)">
```
(`T:`/`F:`/`P:`/`M:` prefixes, backtick arity, `{...}` generic args, `#ctor`.)

- BaseX.xml type list (all 11): `BaseX.RawList`1`, `BaseX.RawList`1.Enumerator`, `BaseX.RawValueList`1`, `BaseX.RawValueList`1.Enumerator`, `System.half`, `System.HalfHelper`, `Microsoft.IO.RecyclableMemoryStream`, `Microsoft.IO.RecyclableMemoryStreamManager` (+ `.EventHandler`, `.StreamLengthReportHandler`, `.UsageReportEventHandler`).
- CloudX.Shared.xml documents only 7 API-facing types: `Build`, `BuildNote`, `InputConfig`, `NeosConfig`, `SessionJoinParameters`, `WorldStartupParameters`, `SessionAccessLevel`.
- **FrooxEngine type-name census** (since no XML exists): recovered at string level from `FrooxEngine.dll` metadata (not decompiled). Fully-qualified namespace strings present: `FrooxEngine.LogiX` with **34 sub-namespaces**: Actions, Assets, Audio, Avatar, Cast, Color, Components, Data, Debug, Display, Experimental, Input, Interaction, Locomotion, Math, Meta, Network, Operators, Physics, Playback, ProgramFlow, Quantity, References, Rendering, String, Tools, Transactions, Transform, Twitch, UI, Undo, Utility, WorldModel, WorldNodes. Other namespaces: `FrooxEngine.UIX`, `FrooxEngine.Undo`, `FrooxEngine.FinalIK`, `FrooxEngine.Tutorials`, `FrooxEngine.Userspace`, `FrooxEngine.LocalDB`. **No `FrooxEngine.ProtoFlux`** (this build predates ProtoFlux; LogiX only). The Sync-family primitives present as identifiers: `Sync`, `SyncArray`, `SyncAssetList`, `SyncBag`, `SyncBagBase`, `SyncDelegate`, `SyncDictionary`, `SyncElement`, `SyncList`, `SyncMember(s)`, `SyncMessage`, `SyncRef`, `SyncRefList`, `SyncRecords`, `SyncedRecord`, `SyncTick` — the world-state vocabulary. Individual type names are stored as separate heap strings and cannot be attributed to a namespace without table parsing (decompilation territory), so a "first 300 alphabetical" list for FrooxEngine root/LogiX/UIX is **not producible from XML docs (which don't exist)**; the practical type inventory is the record-side census in Part 2c.

### f. Other folders

| Folder | Files | Size | Contents |
|---|---|---|---|
| `Neos_Data\` | — | 313 MB | Unity data (level0, resources.assets, globalgamemanagers), `Managed\` 329 DLLs, `Plugins\x86_64\`, `StreamingAssets\SteamVR\` (actions.json + 10 controller binding JSONs + 5 HMD bindings), `boot.config`, `app.info` |
| `RuntimeData\` | 2584+ | 581 MB | `PreCache\` **2,584 hash-named files** (default avatar/world asset payloads, "Hx" binary magic), `phantomjs.exe`, `yt-dlp.exe`, `vhacd.exe`, `Neosmon\` (separate .NET app w/ PDBs), SetupAssociations |
| `Tools\` | ~700 | 135 MB | AdminX (full engine+CloudX copy with PDBs+XMLs), Minecraft2Neos (305 files), Mineways\ and Blender\ = "EXTRACT ... HERE.txt" placeholders, Slices2VolumeTex.exe, FreeImage.dll |
| `Locale\` | 25 | 3 MB | per-language JSON dictionaries (en, en-gb, de, fr, ru, ja, ko, …) + CleanJSON.py, MISSING.md |
| `Logs\` | 26 | 7 MB | `<MACHINE-NAME redacted> - 2021.11.10.1253 - <yyyy-mm-dd hh_mm_ss>.log` |
| `Licenses\` | 3 | 1 MB | license texts |
| `Libraries\` | 8 | 1 MB | plugin/script assemblies (CircuitSimulator, SharpCircuit, FPGA_Nodes, NeosSampleLibrary, TestNeosLibrary) |
| `MonoBleedingEdge\` | — | 7 MB | Mono VM |
| Archives | — | — | **no .7z/.zip/.bundle/.neos archives anywhere in the install**; **no default record JSON files** — defaults ship only as PreCache binary assets |

---

## PART 2 — User data: `C:\Users\Jesst\AppData\LocalLow\Solirax\NeosVR`

### a. Folder tree (depth 3), counts and sizes

```
NeosVR\                          9,033 files, ~2,332 MB
├── Assets\                      9,027 files, 2,260 MB   <-- cached ASSETS (content-addressed)
│     (flat, no subfolders; filename = URL-safe Base64 SHA-256 hash + format extension)
│       .webp     5,912 files   788.4 MB   (textures)
│       .lz4bson  2,510 files   647.4 MB   (world/object DataTrees: LZ4-compressed BSON)
│       .7zbson     503 files   271.3 MB   (DataTrees: 7z-compressed BSON)
│       .meshx       58 files    25.2 MB   (native meshes)
│       .jpg 28 / .png 5 / .hdr 4 / .exr 3 / .ogg 3 / .wav 1
├── Neos.litedb          71,409,664 B    <-- RECORDS (encrypted LiteDB database)
├── NeosInstance.lock             0 B
├── Player.log               9,470 B    (Unity banner: engine 2019.4.19f1)
├── Player-prev.log          6,721 B
└── Settings.json               50 B    {Version: 8, MachineID: <redacted>}
```
**No `Logs` folder in user data.** No record JSONs on disk — records are in the (encrypted) DB; world payloads in `Assets\`.

### b. Record schema and Object payload structure

**No plaintext record JSON exists locally** — a key finding: `Neos.litedb` is an **encrypted LiteDB** (only the header string `** This is a LiteDB file **` and one collection name `AssetMetadata` are readable; everything else is ciphertext). The authoritative Record schema was therefore extracted from `CloudX.Shared.dll`'s `[JsonProperty(PropertyName=...)]` metadata strings (Newtonsoft camelCase JSON — the CloudX REST wire format):

- **Record top-level fields**: `id`, `ownerId`, `recordType`, `name`, `assetUri`, `globalVersion`, `localVersion`, `lastModifyingUserId`, `lastModifyingMachineId`, `description`, `ownerName`, `tags[]`, `path`, `thumbnailUri`, `creationTime`, `lastModificationTime`, `firstPublishTime`, `isPublic`, `isForPatrons`, `isListed`, `visits`, `rating`, `randomOrder`, `neosDBmanifest[]`, `submissions[]`. Related DTOs in the same heap: `AssetInfo` (`assetHash`, `bytes`, `free`, `uploaderUserId`, `countsAgainstMemberQuota`), `Submission` (`targetRecordId`, `submissionTime`, `submittedById`, `submittedByName`, `featured`, `featuredByUserId`, `featuredTimestamp`), plus Session/Message/User/CloudVariable/transaction DTOs (`sessionId`, `accessLevel`, `hostMachineId`, `compatibilityHash`, `recipientId`, `senderId`, `variableType`, `readPermissions`…).
- **Object payload (world/avatar DataTree)**, read from `.lz4bson` assets (LZ4 leaves literals readable). Raw header bytes of one asset decode as a BSON document: doc-length int32, key **`"Object"`** → nested document; keys **`"ID"`** (BSON string type `0x02`, dashed UUID) — references are stored as **dashed UUID strings**, not binary GUIDs. Larger assets add `"Engine"` and a **`"TypeVersions"`** string table up front. Slot documents carry: `ID`, `Name`, `ParentReferenceID`, `Children` (array of slot refs), `Components` (array of component docs) — a plain recursive slot tree. Component ("worker") documents carry: **`"Type"`** = assembly-qualified type name (e.g. `FrooxEngine.MeshRenderer`; generics stored fully: `FrooxEngine.LogiX.RelayNode`1[[System.String, mscorlib, Version=4.0…, PublicKeyToken=b77a5c561934e089]]`), the component's own UUID, sync metadata (`persistent`, `UpdateOrder`, `Enabled`), and **one sub-document per sync field keyed by the C# field name** (e.g. `Mesh`, `Materials`, `PropertyBlock`, `ShadowCastMode`, `_activeVisual`), each field document again owning its own UUID ("sync member identity"), with the value inline (BSON-typed) or a reference as UUID of the target element. Structural sample (non-printables blanked, ids trimmed):

```
"Type"  FrooxEngine.MeshRenderer   <uuid-own>  persistent  <uuid>  UpdateOrder <int>
"Enabled" <uuid>  <value>
"Mesh" <uuid>                      <- reference to mesh element/asset
"Materials" <uuid> <uuid> <uuid>   <- reference list
"PropertyBlock" <uuid>  "ShadowCastMode" <uuid> <value>
...
slot: "ParentReferenceID" <uuid-parent>  "Children" [ <uuid>... ]  "Components" [ <uuid>... ]
```

### c. Component census (across the 2,510 `.lz4bson` cached payloads; `.7zbson` unrecoverable due to 7z; counts are string occurrences — LZ4 back-references truncate some names, e.g. `Permis` = PermissionController, `BoxCollig` = BoxCollider)

`Grabbable` 458 · `Permis(sionController)` 288 · `SettingsManager` 262 · `MeshRenderer` 258 · `StaticTexture2D` 160 · `GrabbableReparentBlock` 132 · `UIX.RectTransform` 118 · `FinalIK.VRIK` 101 · `MaterialTip` 74 · `LogiX.DriverNode` 70 · `LogiX` (generic/logix slots) 65 · `BoxCollider` 63 · `GizmoLink` 61 · `WorldOrb` 60 · `PBS_Metallic` 58 · `DevToolTip` 48 · `VideoTextureProvider` 38 · `SphereMesh` 32 · `CapsuleCollider` 32 · `UIX.Text` 30 · `StaticAudioClip` 30 · `LightTip` 30 · `CommonAvatar.*` 30 · `Object` (worker base) 29 · `UIX.Image` 28 · `HeadHapticPointMapper` 27 · `BoxMesh` 25 · `LogiX.Input.Float` 23 · `UIX.Button` 22 · `CylinderMesh` 20 · `ValueCopy` 19 · `LogiX.RelayNode` 19 · `LogiX.Input.Float3` 19 · `InteractiveCamera` 19 · `Grabby` 18 · `LogiX.Playback` 16 · `ValueField` 14 · `PhysicalLocomotion` 14 · `LogiX.Input.Impulse` 14 · `LogiX.Input.Bool` 14 · `Snapper` 13 · `LogiX.Cast` 13 · `Light` 13 · `PBS_RimMetallic` 11 · `LogiX.ReferenceNode` 11 · `LogiX.Display` 11 · `LogiX.Actions.WriteValueNode` 11 · `UnlitMaterial` 10 · `StaticMesh` 10 · `LogiX.DelayValueNode` 10 · `BoxCollider(frag)` 10 · `LogiX.Math.Quaternions.EulerAngles_floatQ` 9 · `UIX.LayoutElement` 8 · `SphereCollider(frag)` 8 · `MeshCollider` 8 · `LogiX.String.Format` 8 · `LogiX.Operators.Construct_Float3` 8 · `LogiX.ImpulseRelay` 8 · `UIX.TextField` 7 · `TextRenderer` 7 · `LogiX.Operators.Equals_String` 7 · `LogiX.Operators.Deconstruct_Float3` 7 · `LogiX.Interaction(frag)` 7 · `TextUnlit(frag)` 6 · `Projection360Material` 6 · `VolumeUnlitMaterial` 5 · `UIX.ScrollRect` 5 · `TranslateGizmo(frag)` 5 · `SearchBlock` 5 · `QuadMesh` 5 · `PointAnchor` 5 · `PhotoMetadata(frag)` 5 · `MeterTip` 5 · `LogiX.ProgramFlow.TimerNode` 5 · `LogiX.Operators.Mul_Float` 5 · `LogiX.Math.Quaternions.FromEuler_floatQ` 5 · `LogiX.Input.String` 5 · `GeometryLineBrushTip` 5 · `UIX.ButtonRelay(+Color)` 8 · `TorusMesh` 4 · `Spinner` 4 · `Slider` 4 · `ProceduralSkyMaterial` 4 · `ParticleSystem` 4 · `OverlayFresnelMaterial` 4 · `MeshRenderer(frag)` 4 · `MeshCollider(frag)` 4. **Interpretation**: real-world content is dominated by interaction/grab affordances, PBS materials, UIX panels, IK-avatars, and moderate LogiX — logic is a small fraction of stored content.

### d. LogiX node-graph storage (this build: LogiX, not ProtoFlux)

A graph is **not** a separate structure — it is ordinary component data: every LogiX node is a component document whose `"Type"` is the assembly-qualified node class (generic nodes carry full .NET generic instantiation strings, e.g. `FrooxEngine.LogiX.Actions.WriteValueNode`1[[System.String, mscorlib…]]`). Each node document holds its UUID plus per-port sub-documents (`persistent`, `UpdateOrder`, `Enabled`, `_activeVisual`, `Interval`, `Run`, data inputs/outputs…), each port with its own UUID. **Wires have no separate wire table** — a connection is stored on the input port as a reference UUID pointing at the connected output port's element ID; the engine resolves them as normal inter-element references. Node layout/positioning and other visual state ride along as sync fields.

### e. Logs

- User-data folder: **no `Logs` folder** (only `Player.log` 9,470 B and `Player-prev.log` 6,721 B).
- Install `Logs\`: 26 files, 7 MB, all named `<MACHINE-NAME — redacted> - 2021.11.10.1253 - <timestamp>.log` (Nov 2021 – Apr 2023). No content inspected.

---

## What this install reveals about how Neos is put together

Neos is a **C# engine that merely borrows Unity as a graphics shell**: `FrooxEngine.dll` (9 MB) implements the entire scene model itself — `Slot` trees with attached components, a fine-grained **sync data model** (`Sync`/`SyncRef`/`SyncList`/`SyncDictionary`, every field owning a persistent GUID) — while the 45 Unity module DLLs sit mostly unused behind an interop layer (UnityNeos, NativeGraphics.NET, SharpDX/D3D11). Physics is pure C# (Bepu), voice is Opus+RNNoise, and even ML inference (onnxruntime) runs inside the engine. Persistence is a **data-first architecture**: world state serializes to BSON DataTrees compressed with LZ4/7z into a global, content-addressed asset cache keyed by hash (`Assets\<base64-sha256>.<fmt>`), while record metadata lives in an **encrypted local LiteDB** mirroring the CloudX REST API (Newtonsoft camelCase DTOs). Visual scripting (LogiX) is stored as ordinary components; connections are port-to-port reference UUIDs. Extensibility is real: `Libraries\` loads user assemblies (CodeX), tools ship with PDBs. The launcher hot-patches engine DLLs in place, and a global locale system shows localisation is data-driven throughout.
