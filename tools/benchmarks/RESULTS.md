  tick, idle world (60 Hz budget 16.67 ms)                 285.12 ns median       310.15 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        3.51 us median         4.11 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                  76.41 us median        90.48 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            2.65 ms median         4.51 ms p95   (200 per batch)
  render packet build alone, 2003 draws                      2.16 ms median         2.91 ms p95   (200 per batch)
  packet from a still scene, 2003 draws kept                15.20 ns median        17.05 ns p95   (1,000,000 per batch)
  chronicle append                                         378.00 ns median       688.94 ns p95   (1,000,000 per batch)
  canonical document digest, 2005 entities                   9.57 ms median        12.53 ms p95   (200 per batch)
  content hash from scratch, 2005 entities                  28.34 ms median        30.70 ms p95   (200 per batch)
  content hash after one field changes                      12.06 us median        14.00 us p95   (100,000 per batch)
  content hash read with nothing changed                    10.25 ns median        12.55 ns p95   (1,000,000 per batch)
  World.Commit, one field through the front door             2.03 us median         2.79 us p95   (100,000 per batch)
  replication event encode+decode                           86.48 ns median       103.69 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         21.97 us median        26.78 us p95   (20,000 per batch)
  compile the Door Ember from Kindling, cold               770.50 us median       799.20 us p95   (1 per batch)
  attach a Door Ember to a new entity                        2.52 ms median         4.66 ms p95   (100 per batch)
  one Door opening then closing, 80 ticks                  480.50 us median       758.80 us p95   (1 per batch)
  evaluations per tick while one Door eases                 3.652 count
  us per tick while one Door eases                          6.006 count
  tick, 2,400 idle Doors attached                          127.52 ns median       146.22 ns p95   (20,000 per batch)
  evaluations per idle tick, Doors attached (0 expected)      0.000 count
  one tick with a handler run: Knock.pressed(alice) toggles the Door       7.71 us median        10.60 us p95   (20,000 per batch)
  us per handler run, with its tick                         7.706 count
  the Door's own test, in a world of its own               193.93 us median       293.35 us p95   (500 per batch)
  us per run of the Door's test                           193.927 count
  tick, 2,400 Embers reading a context value, idle          56.28 ns median       103.00 ns p95   (5,000 per batch)
  evaluations per idle tick, context readers attached (0 expected)      0.000 count
  tick after an entity is added elsewhere: one settle pass over the readers       1.04 ms median         1.35 ms p95   (500 per batch)
  us per settle pass over the readers, with its tick     1036.984 count
  tick after a new value under the provided name: one evaluation per reader       5.79 ms median         6.48 ms p95   (500 per batch)
  us per rebind tick, with its commit                    5785.108 count
  evaluations in a rebind tick (one per reader expected)   2400.000 count
  one tick with a handler run: add to a list of 8, or remove its first       8.66 us median        66.20 us p95   (150 per batch)
  us per handler run on a list of 8, with its tick (add or remove)      4.331 count
  World.Commit, one item change on a list of 8               4.41 us median        19.70 us p95   (150 per batch)
  us per item change on a list of 8, through the front door      2.203 count
  one tick with a handler run: add to a list of 64, or remove its first      25.80 us median        67.79 us p95   (150 per batch)
  us per handler run on a list of 64, with its tick (add or remove)     12.902 count
  World.Commit, one item change on a list of 64             16.74 us median        37.09 us p95   (150 per batch)
  us per item change on a list of 64, through the front door      8.369 count

Run on the development laptop on 2027-01-01, local time (the header's date is UTC), with the
machine as it stood after a day of building, its clock at 4.4 GHz. The rows this work did not
touch read within a few tens of percent of the run before it, most within ten; the Door's cold
compile is the loosest (542 us then, 770 us now). Compare rows within one run. The Door rows: a cold compile, an attach, a tick while one Door eases (3.65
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

The hash rows (Phase 1, slice 3): a world has two hashes now. The digest of its canonical text
costs 9.57 ms for 2,005 entities, as it did, and is what a record costs when it is saved or
loaded. The content hash is a trie kept as the world changes: 12.06 us after one field changes,
commit included, and 10 ns to read again with nothing changed. The first read, which builds the
trie leaf by leaf, costs 28.34 ms, three times the text; it sits off a load's path.

The packet rows: a packet built and encoded costs 2.65 ms for 2,003 draws, and 2.16 ms built
alone. From a still scene, the scene kept while nothing changes, a packet costs 15 ns.
