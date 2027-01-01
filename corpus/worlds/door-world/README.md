# Door World

The second frozen corpus fixture, and the first that runs. A room, a door and its leaf, with the
Door Ember of the Kindling spec attached to the door and a knock beside it. Written by hand in the
canonical world format with fixed identifiers, except the Door component's fields, which the Ember's
compiled schema fixes: their ids are a stable hash of the schema's name and each field's, so they are
copied from what the compiler prints, never chosen.

| File | Holds |
|---|---|
| `world.body.json` | The world, in the canonical format (record format 0): four entities and two components. |
| `world.sha256` | The content hash of the canonical form as loaded, before any tick. One line, 64 lowercase hex characters. |
| `kindling/door.kindling` | The Door Ember, byte for byte the reference vector `specs/kindling/vectors/door.kindling`. |
| `schemas/hearth.doors.Knock.json` | The knock the Door handles: a native schema with one event, `pressed(who)`. |

Frozen hash: `c16a35fe5abb6ee310e8852062422da493cb74cf21b808f92167242ecb26c8d1`

## A world folder

A folder is a world that carries what it needs to run. `hearth host run` reads it in this order:
the Kindling under `kindling/` compiles and its schemas register, the native schemas under
`schemas/` register, and then the body is read, so a component written as `hearth.doors.Door`
resolves. Each Ember then attaches to every entity that carries its component, and **adopts the
component the world saved**: the values it was saved with stand, and only a field the body leaves
out takes its default. A world's parameters are therefore edited in the body, not in the Kindling.

## Running it

```sh
hearth host run corpus/worlds/door-world --ticks 120 --fire Knock.pressed(alice)
```

The first tick settles the world. `--fire` then raises a sibling component's event as a test's
`when` step does: the one component whose schema's short name is `Knock`, its event `pressed`, and
`alice` a resident joined to the world as a visitor. The handler runs on the next tick, the leaf
eases to the open angle over `openTime`, 36 ticks at 60 Hz, and writes nothing more. Without
`--fire` the door stays shut, as it would with nobody there to knock.

## What it exercises

- An Ember component loaded from a file, adopted by its Ember with the saved values: the open
  angle of 95 degrees and the open time of 0.6 seconds are in the body.
- A drive to a child entity by name, `Leaf.rotation`: a turn about the up axis written as a
  quaternion on the entity's own transform.
- A sibling native component with an event, bound when the Ember attaches, and a handler on a
  component that is not there (`Proximity`), which stays dormant while the rest runs.
- The Door's own test, run from the world's copy of the Kindling.

## The gate

The kernel tests load this folder, hash it against `world.sha256`, check that the Kindling is the
reference vector byte for byte, run the Door's test, and knock: the leaf reaches 95 degrees in 36
ticks and the chronicle is still from then to tick 120.

## Changing it

Not casually, and not the hash by itself. The Door's Kindling and the spec's vector are one file in
two places on purpose: change the vector, copy it here, and if a declaration moved a field's id,
regenerate the component's fields with what the compiler prints. If the hash moves for a reason
you can state, update `world.sha256` in the same change and say why in the commit.
