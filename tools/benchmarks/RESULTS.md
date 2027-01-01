  tick, idle world (60 Hz budget 16.67 ms)                 290.28 ns median       313.54 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        3.60 us median         3.67 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                  76.48 us median        88.55 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            3.04 ms median         3.29 ms p95   (200 per batch)
  chronicle append                                         427.45 ns median       783.85 ns p95   (1,000,000 per batch)
  canonical hash, 2005 entities                              9.49 ms median        12.68 ms p95   (200 per batch)
  World.Commit, one field through the front door             1.93 us median         2.24 us p95   (100,000 per batch)
  replication event encode+decode                           94.96 ns median       118.92 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         21.03 us median        23.81 us p95   (20,000 per batch)
  compile the Door Ember from Kindling, cold               542.30 us median       728.40 us p95   (1 per batch)
  attach a Door Ember to a new entity                        2.49 ms median         5.12 ms p95   (100 per batch)
  one Door opening then closing, 80 ticks                  428.90 us median       568.90 us p95   (1 per batch)
  evaluations per tick while one Door eases                 3.652 count
  us per tick while one Door eases                          5.361 count
  tick, 2,400 idle Doors attached                           70.21 ns median       113.43 ns p95   (20,000 per batch)
  evaluations per idle tick, Doors attached (0 expected)      0.000 count
  one tick with a handler run: Knock.pressed(alice) toggles the Door       8.01 us median         8.48 us p95   (20,000 per batch)
  us per handler run, with its tick                         8.008 count
  the Door's own test, in a world of its own               219.50 us median       251.43 us p95   (500 per batch)
  us per run of the Door's test                           219.504 count
  tick, 2,400 Embers reading a context value, idle          61.26 ns median       110.86 ns p95   (5,000 per batch)
  evaluations per idle tick, context readers attached (0 expected)      0.000 count
  tick after an entity is added elsewhere: one settle pass over the readers       1.71 ms median         2.47 ms p95   (500 per batch)
  us per settle pass over the readers, with its tick     1708.901 count
  tick after a new value under the provided name: one evaluation per reader       6.69 ms median         9.49 ms p95   (500 per batch)
  us per rebind tick, with its commit                    6686.458 count
  evaluations in a rebind tick (one per reader expected)   2400.000 count
  one tick with a handler run: add to a list of 8, or remove its first       9.63 us median        56.58 us p95   (150 per batch)
  us per handler run on a list of 8, with its tick (add or remove)      4.815 count
  World.Commit, one item change on a list of 8               4.71 us median        20.61 us p95   (150 per batch)
  us per item change on a list of 8, through the front door      2.355 count
  one tick with a handler run: add to a list of 64, or remove its first      24.11 us median        39.36 us p95   (150 per batch)
  us per handler run on a list of 64, with its tick (add or remove)     12.053 count
  World.Commit, one item change on a list of 64             10.83 us median        47.73 us p95   (150 per batch)
  us per item change on a list of 64, through the front door      5.416 count

Run on the development laptop on 2027-01-01, local time (the header's date is UTC), with the
machine as it stood after a night of building. The rows this work did not touch read within a few
percent of the 2026-12-31 afternoon run, which was busier than the morning run before it. Compare
rows within one run. The Door rows: a cold compile, an attach, a tick while one Door eases (3.65
evaluations: its smooth node, two signals and the drive), a tick with 2,400 idle Doors attached,
which costs what a tick with none does, a tick with a handler run (the handler on `Knock.pressed`,
two functions, three writes through the front door and the smooth node moving), and the Door's own
test (a world, an attach and a tick). The Door carries handlers, functions and a test, which the
checker reads in several inference passes until every parameter has its type, so a cold compile
costs more than the 130 us it did when the Door held expressions only. The attach is dominated by
the graph deriving its evaluation order again over every attached node; incremental ordering is
work for the entity-model slice.

The context rows: 2,400 Embers each reading one context value, idle (the tick costs what a tick
with 2,400 idle Doors does, and nothing is scanned), a tick after an entity is added and removed
elsewhere in the world (one settle pass over every reader: about 0.7 us per reader including the
two commits, paid only when the world's shape changes), and a tick after a new value lands under
the provided name (exactly one evaluation per reader, about 2.8 us each including the commit).

The collection rows: a handler run that adds to a list or removes its first item, with its tick
(about 4.8 us on a list of 8 and 12 us on a list of 64), and one item change through the front
door (about 2.4 us and 5.4 us). Each grows with the list's length: the built-in gives a new value
and copies the list, the front door plans the whole value again and checks it against the budget,
and the chronicle keeps the whole value before and after. A per-tick arena for collections and a
compact chronicle entry for an item change are the work that brings these down. The run counts
are small because the chronicle keeps every change.
