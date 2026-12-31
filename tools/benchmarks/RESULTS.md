  tick, idle world (60 Hz budget 16.67 ms)                 286.81 ns median       378.66 ns p95   (60,000 per batch)
  evaluations per idle tick (0 expected)                    0.000 count
  signal chain of 50, one root change                        3.41 us median         4.36 us p95   (50,000 per batch)
  evaluations per chain change (root + 50 nodes, 51 expected)     51.000 count
  fan-out to 1,000 leaves, one root change                  94.23 us median       105.70 us p95   (5,000 per batch)
  evaluations per fan-out change (root + 1,000 leaves, 1,001 expected)   1001.000 count
  render packet build, 2003 draws                            3.78 ms median         4.00 ms p95   (200 per batch)
  chronicle append                                         502.08 ns median       858.85 ns p95   (1,000,000 per batch)
  canonical hash, 2005 entities                             11.67 ms median        14.41 ms p95   (200 per batch)
  World.Commit, one field through the front door             2.53 us median         2.92 us p95   (100,000 per batch)
  replication event encode+decode                          127.27 ns median       155.84 ns p95   (1,000,000 per batch)
  Kindling parse+print, Door vector                         33.46 us median        38.06 us p95   (20,000 per batch)
  compile the Door Ember from Kindling, cold                 1.02 ms median         1.27 ms p95   (1 per batch)
  attach a Door Ember to a new entity                        3.43 ms median         6.05 ms p95   (100 per batch)
  one Door opening then closing, 80 ticks                  574.20 us median       617.10 us p95   (1 per batch)
  evaluations per tick while one Door eases                 3.652 count
  us per tick while one Door eases                          7.178 count
  tick, 2,400 idle Doors attached                          115.74 ns median       129.19 ns p95   (20,000 per batch)
  evaluations per idle tick, Doors attached (0 expected)      0.000 count
  one tick with a handler run: Knock.pressed(alice) toggles the Door       9.31 us median        12.07 us p95   (20,000 per batch)
  us per handler run, with its tick                         9.315 count
  the Door's own test, in a world of its own               247.77 us median       301.49 us p95   (500 per batch)
  us per run of the Door's test                           247.766 count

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
