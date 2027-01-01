# First Light

The first frozen corpus fixture. A room with a floor, a table and a lamp that gives the world its
name. Written by hand in the canonical world format, with fixed identifiers, so the same file loads
to the same hash on every build and every machine.

| File | Holds |
|---|---|
| `world.body.json` | The world, in the canonical format (record format 0). |
| `world.sha256` | The content hash of the canonical form. One line, 64 lowercase hex characters. |
| `meshes.json` | What each mesh costs to draw, its triangles, as the importer would record it. Not part of the hash: `hearth lint` reads it to price the scene. The numbers are the fixture's own, declared by hand, as no mesh file exists behind these addresses. |

Frozen hash: `ed123be6a436586cfd7f8e29d903eff5040c42fd6e38c9d27642530757de4d46`

## Why it exists

Charter commitment 7 says a corpus of worlds must load, and keep loading, as the platform grows.
A fixture nobody can edit without noticing is how that is tested: the kernel tests load this file,
hash it, and compare with the frozen hash. A change to the canonical form, the value encoding, the
field ordering or the loader changes the hash and fails the test, where it is a deliberate decision
rather than an accident found later.

## What it exercises

- Every native schema of Phase 0: `core.entity` fields, `core.mesh` and `core.light`.
- A transform chain three deep: root → Room → Table → Lamp, with scale and translation.
- A relation of cardinality one (`parent`) and an empty relation written as `null`.
- Asset values with real SHA-256 content addresses, colour, enum and boolean values.
- A world name, which is optional in the format.

## Changing it

Don't, casually. If a deliberate change to the canonical form moves the hash, update `world.sha256`
in the same change and say why in the commit. The corpus is the memory of what the format promised.
