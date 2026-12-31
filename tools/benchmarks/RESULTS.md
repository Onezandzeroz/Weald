  tick, idle world (60 Hz budget 16.67 ms)                 304.03 ns median       568.87 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        3.58 us median         5.41 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                  72.82 us median        79.82 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            3.19 ms median         3.69 ms p95   (200 per batch)
  chronicle append                                         445.56 ns median       785.43 ns p95   (1,000,000 per batch)
  canonical hash, 2005 entities                              9.68 ms median        12.94 ms p95   (200 per batch)
  World.Commit, one field through the front door             1.82 us median         2.12 us p95   (100,000 per batch)
  replication event encode+decode                           92.46 ns median       104.99 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         19.93 us median        20.88 us p95   (20,000 per batch)
  compile the Door Ember from Kindling, cold               546.60 us median       760.70 us p95   (1 per batch)
  attach a Door Ember to a new entity                        2.62 ms median         4.80 ms p95   (100 per batch)
  one Door opening then closing, 80 ticks                  408.40 us median       470.80 us p95   (1 per batch)
  evaluations per tick while one Door eases                 3.652 count
  us per tick while one Door eases                          5.105 count
  tick, 2,400 idle Doors attached                           72.41 ns median       106.80 ns p95   (20,000 per batch)
  evaluations per idle tick, Doors attached (0 expected)      0.000 count
  one tick with a handler run: Knock.pressed(alice) toggles the Door       7.60 us median         8.47 us p95   (20,000 per batch)
  us per handler run, with its tick                         7.604 count
  the Door's own test, in a world of its own               213.31 us median       243.89 us p95   (500 per batch)
  us per run of the Door's test                           213.306 count
  tick, 2,400 Embers reading a context value, idle          71.94 ns median       115.62 ns p95   (5,000 per batch)
  evaluations per idle tick, context readers attached (0 expected)      0.000 count
  tick after an entity is added elsewhere: one settle pass over the readers       1.44 ms median         1.52 ms p95   (500 per batch)
  us per settle pass over the readers, with its tick     1436.261 count
  tick after a new value under the provided name: one evaluation per reader       6.58 ms median         7.04 ms p95   (500 per batch)
  us per rebind tick, with its commit                    6581.350 count
  evaluations in a rebind tick (one per reader expected)   2400.000 count
Numbers are from this machine only. No charter target is claimed met by them.

Run on the development laptop on 2026-12-31, in the afternoon, with the machine busier than for the
morning run recorded before: the rows this work did not touch (the idle tick, the chain, the packet
build, the parse) read one and a half to two and a half times slower here. Compare rows within one
run. The Door rows: a cold compile, an attach, a tick while one Door eases (3.65 evaluations: its
smooth node, two signals and the drive), a tick with 2,400 idle Doors attached, which costs what a
tick with none does, a tick with a handler run (the handler on `Knock.pressed`, two functions, three
writes through the front door and the smooth node moving), and the Door's own test (a world, an
attach and a tick). The Door now carries handlers, functions and a test, which the checker reads in
several inference passes until every parameter has its type, so a cold compile costs more than the
130 us it did when the Door held expressions only. The attach is dominated by the graph deriving its
evaluation order again over every attached node; incremental ordering is work for the entity-model
slice.

The context rows: 2,400 Embers each reading one context value, idle (the tick costs what a tick with
2,400 idle Doors does, and nothing is scanned), a tick after an entity is added and removed
elsewhere in the world (one settle pass over every reader: about 0.6 us per reader including the
two commits, paid only when the world's shape changes), and a tick after a new value lands under
the provided name (exactly one evaluation per reader, about 2.7 us each including the commit).
