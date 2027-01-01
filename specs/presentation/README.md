# Presentation contract, version 1

Status: normative for Phase 0. Changes to this document, or to the golden bytes in
[`vectors/`](vectors/), are protocol changes and a review item.

This is the whole of what the kernel says to a renderer, and the whole of what a renderer says
back. It never carries a component, a schema, a name or a line of logic: a renderer that received a
packet could not reconstruct the world model from it. That separation is what lets the renderer be
replaced, and what lets the same world be rendered by more than one backend at once.

Everything is little-endian and packed (no padding, no alignment). Every multi-byte integer is
unsigned unless stated. Floats are IEEE 754 binary32. A 128-bit identifier is written low 64 bits
first. The JSON vectors spell identifiers as big-endian `0x` hex for readability; the golden `hex`
field is the wire bytes.

## Render packet

The kernel sends one packet per frame per viewer.

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 2 | `version` | `1` for this contract. A renderer refuses any other value. |
| 2 | 8 | `frame` | Frame counter, increases by one per packet. A gap means a dropped frame. |
| 10 | 8 | `tick` | The simulation tick the packet was built at. |
| 18 | 1 | `viewCount` | How many views (eyes, mirrors, cameras) this packet serves. |
| 19 | 2 | `flags` | Packet flags, see below. |
| 21 | 4 | `drawCount` | |
| 25 | 2 | `lightCount` | |
| 27 | 2 | `poseCount` | |
| 29 | 2 | `uiCount` | |
| 31 | 2 | `particleCount` | |
| | 33 | | header |

After the header, in this order: every draw, every light, every pose, every panel, every particle
system.

### Packet flags

| Bit | Name | Meaning |
|---:|---|---|
| 0 | `fullReload` | The packet is a complete scene, not a delta. Sent on the first packet and after a renderer restart. |
| 1 | `posesOnly` | Only poses changed; a renderer may skip every other list. A poses-only frame has the same header with every count but the poses at zero; see *Pose frames*. |
| 2 | `relight` | Lights changed; cached lighting is stale. |

### Draw, 97 bytes

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 16 | `entityId` | |
| 16 | 16 | `meshHash` | Content address of the mesh. |
| 32 | 16 | `materialHash` | Content address of the material, or all zero for none. |
| 48 | 48 | `transform` | Twelve floats, see below. |
| 96 | 1 | `flags` | `castsShadow` = 1, `transparent` = 2, `uiLayer` = 4. |

The transform is a 4×3 matrix in row-vector order: the first nine floats are the three scaled basis
vectors (X, Y, Z, three floats each) and the last three are the translation. A point maps as
`p' = p·B + t`. This is the DirectX convention, so a backend that uses column vectors transposes
once at the boundary.

### Light, 61 bytes

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 16 | `entityId` | |
| 16 | 1 | `kind` | `directional` = 0, `point` = 1, `spot` = 2. |
| 17 | 12 | `position` | Three floats. |
| 29 | 12 | `direction` | Three floats, unit length, the light's local −Z in world space. |
| 41 | 12 | `color` | Three floats, linear, 0 to 1. |
| 53 | 4 | `range` | World units; 0 means unbounded (directional). |
| 57 | 4 | `angle` | Spot half-angle in degrees. |

### Pose, 48 bytes

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 16 | `entityId` | |
| 16 | 4 | `boneId` | Index into the bone list the mesh arrived with. |
| 20 | 16 | `localRotation` | Quaternion, four floats: x, y, z, w. |
| 36 | 12 | `localPosition` | Three floats. |

### Panel, 48 bytes

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 16 | `panelId` | |
| 16 | 16 | `textureHash` | Content address of the raster. |
| 32 | 16 | `rect` | Four floats: x, y, width, height, in the panel's local units. |

### Particle state, 44 bytes

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 16 | `systemId` | |
| 16 | 16 | `stateHash` | Content address of the emitters' state; the renderer rebuilds the system from it. |
| 32 | 12 | `position` | Three floats. |

### Pose frames

A frame of poses is the stream a client reads most often, so it is read into memory the caller
keeps. `BonePose` is the pose of the table above as a 48-byte value with no object of its own,
and `PoseFrame` writes and reads a poses-only packet into buffers the caller has sized. Nothing is
allocated per pose: the kernel's test measures a window of frames after warm-up at zero bytes.
`PoseFrame` also reads the poses of a full packet, skipping its other lists, for a renderer that
keeps its draw list from the last full one.

### Versioning

The version is agreed when a renderer attaches. An added field at the end of a section is a minor
change: a renderer that reads version 1.1 skips the tail it does not know. A removed field, a
changed meaning or a changed order is a major change. A renderer refuses a major version it was not
built for, with a typed error, and never guesses.

## Input batch

The renderer sends one batch per frame.

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 8 | `frame` | The frame the input applies to. |
| 8 | 4 | `eventCount` | |
| | 12 | | header |

### Input event, 14 bytes plus payload

| Offset | Size | Field | Notes |
|---:|---:|---|---|
| 0 | 1 | `device` | `headset` = 0, `leftHand` = 1, `rightHand` = 2, `desktop` = 3. |
| 1 | 2 | `control` | Which control on the device: button index, axis index. |
| 3 | 1 | `kind` | `connected` = 0, `pose` = 1, `button` = 2, `axis` = 3, `text` = 4. |
| 4 | 8 | `timestamp` | Nanoseconds on the renderer's clock. |
| 12 | 2 | `payloadLength` | At most 65,535. |
| 14 | `payloadLength` | `payload` | Shape follows the kind: pose is seven floats (position then rotation); button is one byte (0 released, 1 pressed); axis is one float; text is UTF-8. |

## Hostile input

A renderer treats every packet and batch it reads as hostile, whatever produced it. Before any
field is read:

- the buffer must be at least as long as the header;
- the version must be one the reader was built for;
- the counts, multiplied by their record lengths, must fit in the bytes that arrived.

A failure is a typed error with code `MalformedPacket`, never an exception and never a partial read.
The tests under `presentation/Hearth.Presentation.Tests` pin each of these with a deliberately
broken buffer.

## Bounds

One packet carries at most 2<sup>32</sup>−1 draws and 65,535 each of lights, poses, panels and
particle systems. One input event carries at most 65,535 payload bytes. A larger scene is split
into several packets by the view, not by the contract.

## Vectors

| File | Shows |
|---|---|
| `render-empty.json` | The 33-byte header alone, an empty scene. |
| `render-lamp-room.json` | One of every section in a single packet. |
| `render-many-draws.json` | Ten draws, to check that count and stride agree. |
| `input-hands.json` | Two events with different payload shapes. |
| `input-empty.json` | The 12-byte header alone. |

Each vector names its packet in JSON and carries the golden bytes. A reader in any language passes
the vector when it decodes the golden bytes to the named packet and encodes that packet back to the
same bytes. Set `HEARTH_WRITE_VECTORS=1` to regenerate after a deliberate change; the diff in those
files is the record of the change.
